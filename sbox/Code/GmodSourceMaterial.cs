using System;
using System.Collections.Generic;
using System.Globalization;
using Sandbox;
using Sandbox.Rendering;
using Wire.Gmod;

namespace Wire.Sbox;

/// <summary>
/// A GMod material (materials/&lt;name&gt;.vmt) as the Source engine draws it: the VMT and its VTFs read as they are and built into a material of the
/// Source 1 shaders (shaders/gmod_source1, copied from Facepunch sbox-public game/mount/source1, MIT). The builder is the subset of Facepunch's own
/// Source 1 mount (engine/Mounting/Sandbox.Mounting.Source1/Resource: Material.Surface.cs CreateSurface, Material.Refract.cs CreateRefract,
/// Material.Proxies.cs, Material.Transforms.cs, Material.Textures.cs, Texture.Pixels.cs) the CAP gate materials use, kept in its order and names.
/// GAP: that mount is internal to the engine and scans only the GMod install (garrysmod/addons and Workshop content are not mounted), so CAP's
/// materials cannot come through it; tools/cap/cap-assets.py copies the originals to Assets/cap/materials and this reads them from there.
/// Differences from Facepunch's builder, each toward Source: UnlitGeneric binds no $bumpmap (Source's UnlitGeneric has no bump parameter; the
/// mount samples it for the environment reflection), and a material can be asked for at a $frame (IMaterial:SetInt("$frame", n) of the Lua) and as
/// the translucent variant Source draws for an entity with RENDERMODE_TRANSALPHA and alpha below 255.
/// </summary>
public static class GmodSourceMaterial
{
	const string Root = "cap/materials/";

	static readonly Dictionary<(string Name, int Frame, bool Translucent), Material> cache = new();
	static readonly Dictionary<(string Path, int Frame, bool Animated), SurfaceTexture> textures = new();
	static readonly HashSet<string> missing = new();

	/// <summary>Whether materials/&lt;name&gt;.vmt is one of the originals copied to Assets/cap/materials.</summary>
	public static bool Has( string name ) => FileSystem.Mounted.FileExists( Root + Normalize( name ) + ".vmt" );

	/// <summary>
	/// Material(name) as Source draws it, null when the VMT is not there or uses what this builder does not port. frame &gt;= 0 is the $frame the Lua
	/// set with IMaterial:SetInt (only for a material without AnimatedTexture); translucent is the entity-alpha variant (F_TRANSLUCENT).
	/// </summary>
	public static Material Get( string name, int frame = -1, bool translucent = false )
	{
		name = Normalize( name );
		var key = (name, frame, translucent);
		if ( cache.TryGetValue( key, out var m ) && m != null && m.IsValid() ) return m;
		if ( missing.Contains( name ) ) return null;
		try
		{
			var path = Root + name + ".vmt";
			if ( !FileSystem.Mounted.FileExists( path ) ) { missing.Add( name ); return null; }
			var vmt = new Builder( name, FileSystem.Mounted.ReadAllText( path ) );
			m = vmt.CreateMaterial( frame, translucent );
		}
		catch ( Exception ex )
		{
			Log.Warning( $"GmodSourceMaterial {name}: {ex.Message}" );
			missing.Add( name );
			m = null;
		}
		return cache[key] = m;
	}

	static string Normalize( string name )
	{
		name = name.Trim().Replace( '\\', '/' ).ToLowerInvariant();
		if ( name.StartsWith( "materials/" ) ) name = name[10..];
		if ( name.EndsWith( ".vmt" ) ) name = name[..^4];
		return name;
	}

	// ---- Material.cs ----

	sealed class Builder
	{
		readonly string FullPath;
		readonly Dictionary<string, object> parameters;
		readonly string shaderName;
		readonly TextureTransforms transforms;
		readonly MaterialAlpha alpha;
		readonly TextureAnimation? animation;

		public Builder( string name, string text )
		{
			FullPath = name;
			// VmtFile: the shader name is the root key, the parameters its children (util.KeyValuesToTable drops the root name, so it is read first)
			var shaderEnd = text.IndexOf( '{' );
			shaderName = text[..Math.Max( 0, shaderEnd )].Trim().Trim( '"' ).Trim().ToLowerInvariant();
			parameters = util.KeyValuesToTable( text );
			(transforms, alpha, animation) = GetMaterialProxies( shaderName );
		}

		public Material CreateMaterial( int frame, bool translucent )
		{
			var material = shaderName switch
			{
				"refract" => CreateRefract( frame, translucent ),
				"unlitgeneric" => CreateSurface( frame, translucent ),
				_ => throw new NotSupportedException( $"unsupported Source material shader '{shaderName}'" )
			};
			material.Set( "g_bFogEnabled", !Boolean( "$nofog" ) );
			return material;
		}

		Material CreateShaderMaterial( string shader, int frame, bool translucent )
			=> Material.Create( $"gmod_source1/{FullPath}{(frame >= 0 ? $".frame_{frame}" : "")}{(translucent ? ".translucent" : "")}.vmat", shader, false )
				?? throw new InvalidOperationException( $"Could not create '{FullPath}' using {shader}." );

		// ---- Material.Surface.cs (CreateSurface, the unlitgeneric case) ----

		Material CreateSurface( int frameOverride, bool entityTranslucent )
		{
			var framebuffer = IsFramebufferTexture( Str( "$basetexture" ) );
			// Source's UnlitGeneric has no $bumpmap: the bump of effect_02 (sgs/horizon_normal) is not sampled
			var color = framebuffer ? null : Load( "$basetexture", "$frame" );
			var environmentPath = Str( "$envmap" );
			var environment = !string.IsNullOrWhiteSpace( environmentPath );
			var sceneEnvironment = environment && environmentPath.Trim().Equals( "env_cubemap", StringComparison.OrdinalIgnoreCase );
			if ( environment && !sceneEnvironment ) throw new NotSupportedException( $"$envmap '{environmentPath}' (a cube texture) is not ported" );
			var envMaskMode = 0;
			var selfIllum = Boolean( "$selfillum" ) && color?.HasAlpha == true;
			if ( Boolean( "$selfillum" ) && !selfIllum )
				Log.Trace( $"{FullPath}: $selfillum has neither a mask nor authored base alpha; disabling self illumination." );
			var blendTint = Boolean( "$blendtintbybasealpha" );
			var ownsAlpha = selfIllum || (environment && envMaskMode == 1);
			var additive = Boolean( "$additive" );
			var hasOpacity = !ownsAlpha && !blendTint && (color?.HasAlpha == true);
			var vertexAlpha = Boolean( "$vertexalpha" );
			var alphaTest = Boolean( "$alphatest" ) && !ownsAlpha;
			var translucent = framebuffer || additive || alpha.CanBeTranslucent || vertexAlpha
				|| (Boolean( "$translucent" ) && hasOpacity) || entityTranslucent;

			var material = CreateShaderMaterial( "shaders/gmod_source1/unlitgeneric.shader", frameOverride, entityTranslucent );
			material.Set( "g_flSourceReceiveDecals", !Boolean( "$nodecal" ) );
			material.Set( "g_flSourceSeamlessScale", 0f );
			animation.GetValueOrDefault().Bind( material, color );
			material.SetFeature( "F_TRANSLUCENT", translucent ? 1 : 0 );
			material.SetFeature( "F_ADDITIVE_BLEND", additive ? 1 : 0 );
			material.SetFeature( "F_ALPHA_TEST", alphaTest ? 1 : 0 );
			material.SetFeature( "F_RENDER_BACKFACES", Boolean( "$nocull" ) ? 1 : 0 );
			material.SetFeature( "F_SOURCE_FRAMEBUFFER", framebuffer ? 1 : 0 );

			Bind( color, "g_tColor" );
			material.Set( "g_flSourceHasNormal", false );
			material.Set( "g_vSourceTextureAlphaPresence", new Vector4( alphaTest ? 1 : Alpha( color ), 0, 0, 0 ) );
			alpha.Bind( material );
			material.Set( "g_flSourceAlphaTestReference", Math.Clamp( Float( "$alphatestreference", 0.5f ), 0, 1 ) );
			material.Set( "g_flSourceUseBaseAlpha", !ownsAlpha && !blendTint );
			material.Set( "g_flSourceBlendTintByBaseAlpha", blendTint );
			material.Set( "g_flSourceBlendTintColorOverBase", Float( "$blendtintcoloroverbase", 0 ) );
			material.Set( "g_flSourceVertexColor", Boolean( "$vertexcolor" ) );
			material.Set( "g_flSourceVertexAlpha", vertexAlpha );
			material.Set( "g_flSourceLightmappedGeneric", false );
			material.Set( "g_flSourceSelfIllum", selfIllum );
			material.Set( "g_vSourceSelfIllumTint", Vector( "$selfillumtint", Vector3.One ) );
			material.Set( "g_flSourceEnvMap", environment );
			material.Set( "g_nSourceEnvMask", envMaskMode );
			material.Set( "g_vSourceEnvTint", ToLinear( Vector( "$envmaptint", Vector3.One ) ) );
			// "$envmapconstrast" of the CAP VMTs is a typo Source ignores: $envmapcontrast stays 0
			material.Set( "g_vSourceEnvContrast", Vector( "$envmapcontrast", Vector3.Zero ) );
			material.Set( "g_vSourceEnvSaturation", Vector( "$envmapsaturation", Vector3.One ) );
			material.Set( "g_vSourceColorTint", ToLinear( Vector( "$color", Vector3.One ) * Vector( "$color2", Vector3.One ), preserveHdr: true ) );

			var baseTransform = transforms.Get( "$basetexturetransform" );
			baseTransform.Bind( material, "Base" );
			transforms.Get( "$bumptransform", baseTransform ).Bind( material, "Normal" );
			transforms.Get( "$detailtexturetransform", baseTransform ).Bind( material, "Detail", Float( "$detailscale", 4 ) );
			transforms.Get( "$envmapmasktransform", baseTransform ).Bind( material, "EnvMask" );
			return material;

			SurfaceTexture Load( string key, string frameKey )
			{
				var path = Str( key );
				if ( string.IsNullOrWhiteSpace( path ) ) return null;
				var frame = frameOverride >= 0 ? frameOverride : Integer( frameKey );
				return LoadSurfaceTexture( path, frame, key == "$basetexture" ? animation : null );
			}

			void Bind( SurfaceTexture texture, string input ) => texture?.Bind( material, input );
		}

		// ---- Material.Refract.cs (CreateRefract) ----

		Material CreateRefract( int frameOverride, bool entityTranslucent )
		{
			var material = CreateShaderMaterial( "shaders/gmod_source1/refract.shader", frameOverride, entityTranslucent );
			material.SetFeature( "F_SOURCE_DEPTH_WRITE", !Boolean( "$nowritez" ) ? 1 : 0 );
			material.SetFeature( "F_RENDER_BACKFACES", Boolean( "$nocull" ) ? 1 : 0 );
			var normalPath = Str( "$normalmap", Str( "$bumpmap" ) );
			var normal = Load( normalPath, "$bumpframe", animation );
			normal?.Bind( material, "g_tNormal" );
			animation.GetValueOrDefault().Bind( material, normal );
			material.Set( "g_flSourceNormalAlpha", normal?.HasAlpha == true );
			material.Set( "g_nSourceNormalEncoding", 0 );
			material.Set( "g_flSourceHasNormal2", false );
			material.Set( "g_flSourceHasTint", false );
			material.Set( "g_flSourceHasFlow", false );
			material.Set( "g_flSourceHasCoreColor", false );
			var basePath = Str( "$basetexture" );
			if ( !string.IsNullOrWhiteSpace( basePath ) && !IsFramebufferTexture( basePath ) && !Boolean( "$localrefract" ) )
			{
				var color = Load( basePath, "$frame" );
				color?.Bind( material, "g_tColor" );
				material.Set( "g_flSourceHasBase", color != null );
			}
			var environment = Str( "$envmap" );
			var sceneReflection = environment?.Trim().Equals( "env_cubemap", StringComparison.OrdinalIgnoreCase ) == true;
			if ( !string.IsNullOrWhiteSpace( environment ) && !sceneReflection ) throw new NotSupportedException( $"$envmap '{environment}' (a cube texture) is not ported" );
			material.Set( "g_flSourceSceneReflection", sceneReflection );
			material.Set( "g_vSourceRefractTint", Vector( "$refracttint", Vector3.One ) );
			material.Set( "g_vSourceEnvTint", Vector( "$envmaptint", Vector3.One ) );
			material.Set( "g_vSourceEnvContrast", Vector( "$envmapcontrast", Vector3.Zero ) );
			material.Set( "g_vSourceEnvSaturation", Vector( "$envmapsaturation", Vector3.One ) );
			material.Set( "g_flSourceRefractAmount", Float( "$refractamount", 2 ) );
			material.Set( "g_flSourceBlur", (float)Math.Clamp( Integer( "$bluramount" ), 0, 1 ) );
			material.Set( "g_flSourceFadeSilhouette", Boolean( "$fadeoutonsilhouette" ) );
			material.Set( "g_flSourceVertexColor", Boolean( "$vertexcolormodulate" ) );
			alpha.Bind( material );
			transforms.Get( transforms.Contains( "$bumptransform" ) ? "$bumptransform" : "$normalmaptransform" ).Bind( material, "Normal" );
			transforms.Get( "$bumptransform2" ).Bind( material, "Normal2" );
			return material;

			SurfaceTexture Load( string path, string frameKey, TextureAnimation? playback = null )
			{
				if ( string.IsNullOrWhiteSpace( path ) ) return null;
				return LoadSurfaceTexture( path, frameOverride >= 0 ? frameOverride : Integer( frameKey ), playback );
			}
		}

		// ---- Material.Proxies.cs (GetMaterialProxies: TextureScroll, Sine on $alpha, AnimatedTexture) ----

		(TextureTransforms Transforms, MaterialAlpha Alpha, TextureAnimation? Animation) GetMaterialProxies( string shader )
		{
			var alpha = new MaterialAlpha( Math.Clamp( Float( "$alpha", 1 ), 0, 1 ) );
			TextureAnimation? animation = null;
			var unchanged = (new TextureTransforms( this, null ), alpha, animation);
			if ( parameters.GetValueOrDefault( "proxies" ) is not Dictionary<string, object> proxies || proxies.Count == 0 )
				return unchanged;

			foreach ( var name in proxies.Keys )
			{
				if ( !(name is "texturescroll" or "sine" or "animatedtexture") )
				{
					Log.Trace( $"{FullPath}: proxy '{name}' is not implemented; using static parameters for the entire proxy block to avoid partial proxy dependencies." );
					return unchanged;
				}
			}

			Dictionary<string, TextureTransform> scrolls = null;
			foreach ( var (name, value) in proxies )
			{
				if ( value is not Dictionary<string, object> inputs ) continue;
				if ( name == "texturescroll" )
				{
					var target = (inputs.GetValueOrDefault( "texturescrollvar" ) as string)?.ToLowerInvariant();
					if ( !SupportsTextureTransform( shader, target ) )
						return unchanged;
					var rate = InputFloat( inputs, "texturescrollrate", 1 );
					var angle = InputFloat( inputs, "texturescrollangle", 0 ) * (Math.PI / 180);
					var scale = InputFloat( inputs, "texturescale", 1 );
					var velocity = new Vector2( (float)(Math.Cos( angle ) * rate), (float)(Math.Sin( angle ) * rate) );
					scrolls ??= new Dictionary<string, TextureTransform>( StringComparer.OrdinalIgnoreCase );
					scrolls[target] = new TextureTransform( Matrix.CreateScale( new Vector3( scale, scale, 1 ) ), velocity );
				}
				else if ( name == "sine" )
				{
					if ( !string.Equals( inputs.GetValueOrDefault( "resultvar" ) as string, "$alpha", StringComparison.OrdinalIgnoreCase ) )
						return unchanged;
					var period = InputFloat( inputs, "sineperiod", 1 );
					var min = InputFloat( inputs, "sinemin", 0 );
					var max = InputFloat( inputs, "sinemax", 1 );
					var clampedMin = Math.Clamp( min, 0, 1 );
					if ( clampedMin == Math.Clamp( max, 0, 1 ) ) alpha = new MaterialAlpha( clampedMin );
					else alpha = new MaterialAlpha( 1, new Vector4( period == 0 ? 1 : period, InputFloat( inputs, "timeoffset", 0 ), min, max ) );
				}
				else
				{
					var effect = shader is "refract";
					var textureKey = effect ? "$normalmap" : "$basetexture";
					var frameKey = effect ? "$bumpframe" : "$frame";
					if ( !string.Equals( inputs.GetValueOrDefault( "animatedtexturevar" ) as string, textureKey, StringComparison.OrdinalIgnoreCase )
						|| !string.Equals( inputs.GetValueOrDefault( "animatedtextureframenumvar" ) as string, frameKey, StringComparison.OrdinalIgnoreCase ) )
						return unchanged;
					var rate = InputFloat( inputs, "animatedtextureframerate", 15 );
					if ( rate < 0 || InputFloat( inputs, "animationnowrap", 0 ) != 0 )
						return unchanged;
					animation = new TextureAnimation( rate );
				}
			}
			return (new TextureTransforms( this, scrolls ), alpha, animation);
		}

		static float InputFloat( Dictionary<string, object> inputs, string key, float fallback )
			=> inputs.GetValueOrDefault( key ) is string s && float.TryParse( s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f ) ? f : fallback;

		static bool SupportsTextureTransform( string shader, string key ) => shader switch
		{
			"refract" => key is "$bumptransform" or "$normalmaptransform" or "$bumptransform2",
			"unlitgeneric" => key is "$basetexturetransform" or "$basetexturetransform2" or "$bumptransform" or "$bumptransform2"
				or "$detailtexturetransform" or "$envmapmasktransform" or "$blendmasktransform",
			_ => false
		};

		// ---- Material.Textures.cs ----

		SurfaceTexture LoadSurfaceTexture( string path, int frame, TextureAnimation? animation )
		{
			path = path.Trim().Replace( '\\', '/' ).ToLowerInvariant();
			if ( path.EndsWith( ".vtf" ) ) path = path[..^4];
			var animated = animation is { FrameRate: > 0 };
			var key = (path, animated ? 0 : frame, animated);
			if ( textures.TryGetValue( key, out var cached ) && cached.Texture is { IsValid: true, IsError: false } ) return cached;
			var bytes = FileSystem.Mounted.ReadAllBytes( Root + path + ".vtf" ).ToArray();
			var vtf = new Vtf( bytes, path );
			if ( !animated && (frame < 0 || frame >= vtf.Frames) ) frame = 0;
			return textures[key] = new SurfaceTexture( vtf.CreateTexture( animated ? null : frame ), vtf.Flags, vtf.Format, vtf.Frames );
		}

		static bool IsFramebufferTexture( string path ) => path?.Trim().Equals( "_rt_fullframefb", StringComparison.OrdinalIgnoreCase ) == true;

		// ---- VmtParameters ----

		internal string Str( string key, string fallback = null ) => parameters.GetValueOrDefault( key ) as string ?? fallback;
		internal bool Contains( string key ) => parameters.ContainsKey( key );
		bool Boolean( string key ) => Str( key ) is { } s && (float.TryParse( s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f ) ? f != 0 : s.Trim().Length > 0);
		int Integer( string key ) => Str( key ) is { } s && float.TryParse( s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f ) ? (int)f : 0;
		float Float( string key, float fallback = 0 ) => Str( key ) is { } s && float.TryParse( s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f ) ? f : fallback;

		/// <summary>A VMT vector: "[x y z]" (or "{r g b}" in 0..255), a single number for all three.</summary>
		Vector3 Vector( string key, Vector3 fallback )
		{
			if ( Str( key ) is not { } s ) return fallback;
			var braces = s.TrimStart().StartsWith( "{" );
			var parts = s.Trim().Trim( '[', ']', '{', '}' ).Split( (char[])null, StringSplitOptions.RemoveEmptyEntries );
			float P( int i ) => float.TryParse( parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var f ) ? (braces ? f / 255f : f) : 0;
			if ( parts.Length >= 3 ) return new Vector3( P( 0 ), P( 1 ), P( 2 ) );
			if ( parts.Length == 1 ) { var v = P( 0 ); return new Vector3( v, v, v ); }
			return fallback;
		}

		static Vector3 ToLinear( Vector3 c, bool preserveHdr = false )
		{
			static float L( float x, bool hdr ) => x > 1 && hdr ? x : MathF.Pow( Math.Clamp( x, 0, 1 ), 2.2f );
			return new Vector3( L( c.x, preserveHdr ), L( c.y, preserveHdr ), L( c.z, preserveHdr ) );
		}

		static float Alpha( SurfaceTexture texture ) => texture?.HasAlpha == true ? 1 : 0;
	}

	// ---- Material.Proxies.cs records ----

	readonly record struct TextureAnimation( float FrameRate )
	{
		public void Bind( Material material, SurfaceTexture texture )
		{
			var enabled = FrameRate > 0 && texture?.Frames > 1;
			material.SetFeature( "F_SOURCE_TEXTURE_ANIMATION", enabled ? 1 : 0 );
			if ( enabled )
				material.Set( "g_vSourceTextureAnimation", new Vector4( FrameRate, texture.Frames, 0, 0 ) );
		}
	}

	readonly record struct MaterialAlpha( float Value, Vector4? Sine = null )
	{
		public bool CanBeTranslucent => Sine is { } wave ? Math.Min( wave.z, wave.w ) < 1 : Value < 1;

		public void Bind( Material material )
		{
			material.Set( "g_flSourceAlpha", Value );
			material.SetFeature( "F_SOURCE_ALPHA_SINE", Sine.HasValue ? 1 : 0 );
			if ( Sine is { } wave )
				material.Set( "g_vSourceAlphaSine", wave );
		}
	}

	// ---- Material.Transforms.cs ----

	readonly record struct TextureTransform( Matrix Transform, Vector2 Scroll )
	{
		public void Bind( Material material, string slot, float scale = 1 )
		{
			var matrix = Transform * Matrix.CreateScale( new Vector3( scale, scale, 1 ) );
			material.Set( $"g_vSource{slot}TransformU", new Vector3( matrix.M11, matrix.M21, matrix.M41 ) );
			material.Set( $"g_vSource{slot}TransformV", new Vector3( matrix.M12, matrix.M22, matrix.M42 ) );
			material.Set( $"g_vSource{slot}Scroll", new Vector3( Scroll.x, Scroll.y, scale ) );
		}
	}

	sealed class TextureTransforms( Builder parameters, IReadOnlyDictionary<string, TextureTransform> scrolls )
	{
		public bool Contains( string key ) => parameters.Contains( key ) || scrolls?.ContainsKey( key ) == true;

		public TextureTransform Get( string key, TextureTransform? fallback = null )
		{
			if ( scrolls != null && scrolls.TryGetValue( key, out var scroll ) )
				return scroll;
			// GAP: a static "center .5 .5 scale 1 1 rotate 0 translate 0 0" transform in the VMT is not parsed (no CAP gate material has one)
			return fallback ?? new TextureTransform( Matrix.Identity, Vector2.Zero );
		}
	}

	// ---- Material.Textures.cs SurfaceTexture ----

	const uint POINTSAMPLE = 0x1, TRILINEAR = 0x2, CLAMPS = 0x4, CLAMPT = 0x8, ANISOTROPIC = 0x10, ONEBITALPHA = 0x1000, EIGHTBITALPHA = 0x2000,
		ENVMAP = 0x4000, CLAMPU = 0x2000000, BORDER = 0x20000000;

	sealed record SurfaceTexture( Texture Texture, uint Flags, int Format, int Frames )
	{
		public bool HasAlpha => (Flags & (ONEBITALPHA | EIGHTBITALPHA)) != 0 || Format == 20; // DXT1_ONEBITALPHA

		SamplerState Sampler()
		{
			var flags = Flags;
			return new SamplerState
			{
				Filter = (flags & POINTSAMPLE) != 0 ? FilterMode.Point
					: (flags & ANISOTROPIC) != 0 ? FilterMode.Anisotropic
					: (flags & TRILINEAR) != 0 ? FilterMode.Trilinear
					: FilterMode.Anisotropic,
				AddressModeU = Address( CLAMPS ),
				AddressModeV = Address( CLAMPT ),
				AddressModeW = Address( CLAMPU )
			};
			TextureAddressMode Address( uint axis ) => (flags & BORDER) != 0
				? TextureAddressMode.Border
				: (flags & axis) != 0 ? TextureAddressMode.Clamp : TextureAddressMode.Wrap;
		}

		public void Bind( Material material, string input )
		{
			material.Set( input, Texture );
			material.Attributes.Set( $"{input}Sampler", Sampler() );
		}
	}

	// ---- VtfFile + Texture.cs / Texture.Pixels.cs (TextureLoader.CreateTexture, ReadTextureData) ----

	/// <summary>A .vtf (7.0 .. 7.5): the high-res images, smallest mip first, every frame per mip (which is also the layout the texture builders take).</summary>
	sealed class Vtf
	{
		public readonly int Width, Height, Frames, Format, Mips;
		public readonly uint Flags;
		readonly byte[] data;
		readonly int highResOffset;
		readonly string name;

		public Vtf( byte[] d, string name )
		{
			this.name = name;
			data = d;
			if ( d.Length < 64 || d[0] != 'V' || d[1] != 'T' || d[2] != 'F' ) throw new InvalidOperationException( $"{name}: not a VTF" );
			var minor = BitConverter.ToInt32( d, 8 );
			var headerSize = BitConverter.ToInt32( d, 12 );
			Width = BitConverter.ToUInt16( d, 16 );
			Height = BitConverter.ToUInt16( d, 18 );
			Flags = BitConverter.ToUInt32( d, 20 );
			Frames = Math.Max( (int)BitConverter.ToUInt16( d, 24 ), 1 );
			Format = BitConverter.ToInt32( d, 52 );
			Mips = Math.Max( (int)d[56], 1 );
			var lowFormat = BitConverter.ToInt32( d, 57 );
			int lowW = d[61], lowH = d[62];
			var depth = minor >= 2 ? BitConverter.ToUInt16( d, 63 ) : 1;
			if ( depth > 1 ) throw new NotSupportedException( $"{name}: volume VTF" );
			if ( (Flags & ENVMAP) != 0 ) throw new NotSupportedException( $"{name}: cube VTF" );
			if ( minor >= 3 )
			{
				// 7.3+: the resource directory after the header gives the offset of the high-res image data (tag 0x30)
				var count = BitConverter.ToInt32( d, 68 );
				highResOffset = -1;
				for ( int i = 0; i < count; i++ )
				{
					var at = 80 + i * 8;
					if ( d[at] == 0x30 && d[at + 1] == 0 && d[at + 2] == 0 ) highResOffset = BitConverter.ToInt32( d, at + 4 );
				}
				if ( highResOffset < 0 ) throw new InvalidOperationException( $"{name}: no high-res resource" );
			}
			else highResOffset = headerSize + (lowFormat >= 0 && lowW > 0 && lowH > 0 ? Size( lowFormat, lowW, lowH ) : 0);
		}

		public static int Size( int format, int w, int h ) => format switch
		{
			13 or 20 => Math.Max( 1, (w + 3) / 4 ) * Math.Max( 1, (h + 3) / 4 ) * 8,
			14 or 15 => Math.Max( 1, (w + 3) / 4 ) * Math.Max( 1, (h + 3) / 4 ) * 16,
			0 or 1 or 11 or 12 or 16 or 23 => w * h * 4,
			2 or 3 or 9 or 10 => w * h * 3,
			4 or 17 or 18 or 19 or 21 or 6 or 22 => w * h * 2,
			5 or 8 => w * h,
			_ => throw new NotSupportedException( $"VTF format {format}" )
		};

		/// <summary>TextureLoader.GetImageFormat: the DXT formats go through as they are, the 8-bit ones are converted to RGBA8888.</summary>
		static (ImageFormat Format, bool Convert) ImageFormatOf( int f ) => f switch
		{
			13 or 20 => (ImageFormat.DXT1, false),
			14 => (ImageFormat.DXT3, false),
			15 => (ImageFormat.DXT5, false),
			0 => (ImageFormat.RGBA8888, false),
			1 or 2 or 3 or 11 or 12 or 16 or 5 or 6 or 8 => (ImageFormat.RGBA8888, true),
			_ => (ImageFormat.None, false)
		};

		/// <summary>TextureLoader.CreateTexture: frame null is every frame as a texture array (AnimatedTexture), a number is that frame alone.</summary>
		public Texture CreateTexture( int? frame )
		{
			var (format, convert) = ImageFormatOf( Format );
			if ( format == ImageFormat.None ) throw new NotSupportedException( $"{name}: VTF format {Format}" );
			var frameCount = frame.HasValue ? 1 : Frames;
			// smallest mip first (the VTF order), every image of the mip in a row
			var output = new List<byte>();
			var offset = highResOffset;
			for ( var mip = Mips - 1; mip >= 0; mip-- )
			{
				int mw = Math.Max( 1, Width >> mip ), mh = Math.Max( 1, Height >> mip );
				var length = Size( Format, mw, mh );
				for ( var image = 0; image < Frames; image++ )
				{
					if ( frame == null || frame == image )
					{
						var src = new ReadOnlySpan<byte>( data, offset, length );
						if ( convert ) output.AddRange( ConvertPixels( src, Format, mw * mh ) );
						else output.AddRange( src.ToArray() );
					}
					offset += length;
				}
			}
			var bytes = output.ToArray();
			if ( frameCount > 1 )
				return new TextureArrayBuilder().WithFormat( format ).WithSize( Width, Height ).WithCount( frameCount ).WithData( bytes ).WithMips( Mips ).WithStaticUsage().Finish();
			return Texture.Create( Width, Height, format ).WithData( bytes ).WithMips( Mips ).WithStaticUsage().Finish();
		}

		/// <summary>VtfFile.ConvertPixels: one 8-bit image to RGBA8888.</summary>
		static byte[] ConvertPixels( ReadOnlySpan<byte> s, int format, int pixels )
		{
			var o = new byte[pixels * 4];
			for ( int i = 0; i < pixels; i++ )
			{
				byte r, g, b, a = 255;
				switch ( format )
				{
					case 1: a = s[i * 4]; b = s[i * 4 + 1]; g = s[i * 4 + 2]; r = s[i * 4 + 3]; break; // ABGR8888
					case 2: r = s[i * 3]; g = s[i * 3 + 1]; b = s[i * 3 + 2]; break; // RGB888
					case 3: b = s[i * 3]; g = s[i * 3 + 1]; r = s[i * 3 + 2]; break; // BGR888
					case 11: a = s[i * 4]; r = s[i * 4 + 1]; g = s[i * 4 + 2]; b = s[i * 4 + 3]; break; // ARGB8888
					case 12: b = s[i * 4]; g = s[i * 4 + 1]; r = s[i * 4 + 2]; a = s[i * 4 + 3]; break; // BGRA8888
					case 16: b = s[i * 4]; g = s[i * 4 + 1]; r = s[i * 4 + 2]; break; // BGRX8888
					case 5: r = g = b = s[i]; break; // I8
					case 6: r = g = b = s[i * 2]; a = s[i * 2 + 1]; break; // IA88
					case 8: r = g = b = 0; a = s[i]; break; // A8
					default: throw new NotSupportedException( $"VTF format {format}" );
				}
				o[i * 4] = r; o[i * 4 + 1] = g; o[i * 4 + 2] = b; o[i * 4 + 3] = a;
			}
			return o;
		}
	}
}
