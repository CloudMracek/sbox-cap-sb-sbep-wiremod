using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Sbox;

/// <summary>
/// The client realm of the gates and DHDs on this machine. Every machine holds one <see cref="GateClient"/> (the translated cl_init.lua classes and
/// the props the Lua made: chevrons, ring, event horizon, symbols, DHD buttons ...). The devices tell it their scripted entities
/// (<see cref="CapVisual.PartsText"/>, synced from <see cref="GateHost.Snapshot"/>), the engine places the root entity of each device, and every
/// frame the calls ENT:Draw / ENT:Think made are replayed here: Entity:DrawModel as a ModelRenderer of the model and skin of the entity,
/// render.DrawSprite as a sprite, DynamicLight as a point light, Entity:EmitSound as a sound.
/// render.MaterialOverride / Entity:SetMaterial / the model's own material are drawn as Source draws them when the VMT is one of the originals
/// copied for <see cref="GmodSourceMaterial"/>. GAPS (S&amp;box has no immediate mode drawing): any other material keeps the model's converted vmat;
/// render.DrawBeam is not replayed (no gate Lua draws one); a resized device keeps the unscaled parts.
/// </summary>
public sealed class GateClientSystem : GameObjectSystem<GateClientSystem>
{
	GateClient client;
	readonly Dictionary<int, CapVisual> known = new();
	readonly Dictionary<int, HashSet<int>> idsOf = new();

	public GateClientSystem( Scene scene ) : base( scene ) { Listen( Stage.FinishUpdate, 40, Tick, "GateClient" ); CapNet.Install(); }

	GateClient Make()
	{
		var c = new GateClient( Scene.GetSystem<WireSystem>()?.Game, () => LocalPlayer() );
		GateInput.Install();
		c.Sound += ( e, path, level, pitch ) => CapSound.Play( path, SboxConvert.ToS( e.GetPos() ), 1f, (float)pitch / 100f );
		c.ConCommandToServer += CapNet.ConCommandToServer;
		c.NetToServer += CapNet.NetToServer;
		return c;
	}

	/// <summary>The client realm of this machine (made on first use: a net message may come before any gate is seen).</summary>
	public GateClient Client => client ??= Make();
	/// <summary>The client realm if one was made, else null (the engine layers that only draw what the Lua did).</summary>
	public GateClient Existing => client;

	IGameEntity LocalPlayer()
	{
		var p = Scene.GetAll<Player>().FirstOrDefault( x => !x.IsProxy );
		return p == null ? null : Scene.GetSystem<WireSystem>()?.Game.Wrap( p.GameObject );
	}

	static int RootOf( string parts )
	{
		var tab = parts.IndexOf( '\t' );
		return tab > 0 && int.TryParse( parts.AsSpan( 0, tab ), out var id ) ? id : 0;
	}

	void Tick()
	{
		var visuals = Scene.GetAll<CapVisual>().Where( v => v.PartsText.Length > 0 ).ToList();
		if ( visuals.Count == 0 && client == null ) return;
		client ??= Make();
		foreach ( var root in known.Keys.ToArray() )
			if ( !visuals.Any( v => v.RootId == root ) ) { client.Remove( root ); known.Remove( root ); idsOf.Remove( root ); }
		foreach ( var v in visuals )
		{
			if ( v.AppliedParts != v.PartsText )
			{
				client.Apply( v.PartsText, v.RollsText );
				v.AppliedParts = v.PartsText;
				v.RootId = RootOf( v.PartsText );
				known[v.RootId] = v;
				idsOf[v.RootId] = new HashSet<int>( client.IdsOf( v.RootId ) );
			}
			else client.SetRolls( v.RollsText );
			// the engine places the root entity of the device on every machine
			var t = SboxConvert.Unscaled( v.GameObject );
			client.SetRootPose( v.RootId, SboxConvert.ToW( t.Position ), SboxConvert.ToW( t.Rotation ) );
		}
		client.Frame( Time.Now, Time.Delta );
		DermaHost.Frame(); // the vgui panels of the client Lua, inside the client world client.Frame entered
		foreach ( var v in visuals ) Root( v );
		Replay();
		Hud();
	}

	CapHudPanel hud;

	/// <summary>GAMEMODE:HUDPaint of the client Lua: the rectangles its hooks drew this frame.</summary>
	void Hud()
	{
		if ( client.HudCalls.Count > 0 && !hud.IsValid() ) hud = CapHudPanel.Create( Scene );
		if ( hud.IsValid() ) hud.Set( client.HudCalls );
	}

	// ---- the root entity: the model the engine draws for the device takes the skin and colour of the Lua entity ----

	void Root( CapVisual v )
	{
		var e = client.Get( v.RootId );
		if ( e == null || v.GetComponent<ModelRenderer>() is not { } mr || mr.Model is not { IsError: false } m || !m.ResourcePath.Contains( "gmod/models" ) ) return;
		var skin = e.GetSkin();
		var group = CapVisual.Group( skin );
		if ( mr.MaterialGroup != group && ( skin == 0 || skin < m.MaterialGroupCount ) ) mr.MaterialGroup = group;
		var c = e.GetColor();
		mr.Tint = new Color( (float)(c.R / 255), (float)(c.G / 255), (float)(c.B / 255), 1f );
		// ENT:SetColor alpha 1 / SetNoDraw / RENDERMODE_NONE: the Lua entity does not show (a prop child draws the gate)
		mr.Enabled = !( e.NoDraw || e.GetRenderMode() == 10 || c.A <= 1 );
	}

	// ---- replay of the render calls ----

	sealed class ModelPart
	{
		public GameObject Go; public ModelRenderer Mr; public string Model = ""; public Sandbox.Model Mdl; public int Seq = -1;
	}
	sealed class LightPart { public GameObject Go; public PointLight Light; public float Born, DieAt, Size, Decay; }

	readonly Dictionary<Entity, ModelPart> models = new();
	readonly List<SpriteRenderer> sprites = new();
	readonly Dictionary<int, LightPart> lights = new();
	readonly Dictionary<string, (Texture Tex, bool NoZ)> spriteTex = new();
	readonly List<(Texture Tex, Vertex V)> glow = new();
	(Texture Tex, Vertex V)[] glowFrame = Array.Empty<(Texture, Vertex)>();
	SceneCustomObject glowSo;
	static Material glowMat;

	public override void Dispose()
	{
		glowSo?.Delete();
		glowSo = null;
		base.Dispose();
	}

	GameObject NewGo( string name ) => new GameObject( true, name ) { Flags = GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked };

	void Replay()
	{
		var shown = new HashSet<Entity>();
		int sprite = 0;
		text = 0;
		glow.Clear();
		foreach ( var c in client.RenderCalls )
		{
			switch ( c.Name )
			{
				case "DrawModel":
					// the root is the entity the engine draws itself (Root above)
					if ( c.Entity is { } e && !client.IsRoot( e ) && e.GetModel().Length > 0 && shown.Add( e ) ) ShowModel( e, c.Color, c.Override );
					break;
				case "DrawSprite":
					var sm = SpriteMaterial( c.Material );
					if ( sm.NoZ ) Glow( c, sm.Tex );
					else ShowSprite( sprite++, c, sm.Tex );
					break;
				case "Start3D2D": plane = c; break;
				case "End3D2D": plane = null; break;
				case "SimpleText":
					if ( plane != null ) Text3D2D( plane, c );
					break;
			}
		}
		for ( int i = sprite; i < sprites.Count; i++ ) if ( sprites[i].IsValid() ) sprites[i].GameObject.Enabled = false;
		for ( int i = text; i < texts.Count; i++ ) if ( texts[i].IsValid() ) texts[i].GameObject.Enabled = false;
		ShowGlow();
		foreach ( var (e, p) in models.ToArray() )
			if ( !shown.Contains( e ) || !e.IsValid() ) { if ( p.Go.IsValid() ) p.Go.Destroy(); models.Remove( e ); }
		foreach ( var (root, v) in known )
			v.RealHorizon = idsOf.TryGetValue( root, out var ids ) && ids.Any( id => client.Get( id ) is { } p && p.GetClass() == "event_horizon" && models.TryGetValue( p, out var m ) && m.Mr.Model != null );
		Lights();
	}

	void ShowModel( Entity e, WireColor color, MaterialRef over )
	{
		if ( !models.TryGetValue( e, out var p ) || !p.Go.IsValid() )
		{
			p = new ModelPart { Go = NewGo( e.GetClass() ) };
			models[e] = p;
		}
		var model = e.GetModel();
		if ( p.Model != model )
		{
			p.Model = model;
			var path = Wire.Menu.AssetManifest.Resolve( model );
			var m = path != null ? Model.Load( path ) : null;
			p.Mdl = m != null && !m.IsError ? m : null;
			if ( p.Mr.IsValid() ) p.Mr.Model = p.Mdl;
			p.Seq = -1;
		}
		// a model with sequences (tools/assets/build.py SKINNED: skeleton + every sequence) is drawn skinned so Fire("SetAnimation") can play them.
		// Decided on the model as it is now, not once per path: a resource recompiled with its skeleton in a running session is hot-reloaded under
		// the same path, and a plain ModelRenderer draws a skinned model in its bind pose (chevron.mdl Bone01 -90 deg about z, measured 2026-12-05)
		p.Mdl ??= p.Mr.IsValid() ? p.Mr.Model : null; // a part made before ModelPart.Mdl existed (code hotload) holds its model on the renderer only
		var skinned = p.Mdl != null && p.Mdl.AnimationCount > 0;
		if ( p.Mr.IsValid() && ( p.Mr is SkinnedModelRenderer ) != skinned ) { p.Mr.Destroy(); p.Mr = null; }
		if ( !p.Mr.IsValid() )
		{
			p.Mr = skinned ? p.Go.AddComponent<SkinnedModelRenderer>() : p.Go.AddComponent<ModelRenderer>();
			if ( p.Mr is SkinnedModelRenderer sk ) { sk.UseAnimGraph = false; sk.Sequence.Looping = false; }
			p.Mr.Model = p.Mdl;
			p.Seq = -1;
		}
		if ( p.Mr.Model == null ) { p.Go.Enabled = false; return; }
		p.Go.Enabled = true;
		p.Go.WorldPosition = SboxConvert.ToS( e.GetPos() );
		p.Go.WorldRotation = SboxConvert.Rot( e.GetAngles() );
		// Fire("SetAnimation", name) on the prop_dynamic: the model plays that sequence once and holds its last frame (no DefaultAnim keyvalue);
		// before any, the prop plays sequence 0 (idle)
		if ( p.Mr is SkinnedModelRenderer r && p.Seq != e.AnimSeq )
		{
			p.Seq = e.AnimSeq;
			r.Sequence.Name = e.AnimName.Length > 0 ? e.AnimName : r.Model.GetAnimationName( 0 );
			r.Sequence.Looping = false; // after the name: the native SetSequence turns looping back on (measured 2026-12-05)
			if ( r.SceneModel.IsValid() ) r.Sequence.Time = 0;
		}
		p.Mr.MaterialGroup = CapVisual.Group( e.GetSkin() );
		// render.MaterialOverride(mat) of the drawing Lua, else Entity:SetMaterial(name), else the model's own material: as Source draws it when its VMT
		// is one of the originals (GmodSourceMaterial), the converted vmat of the model otherwise. Source modulates the colour and, outside
		// RENDERMODE_NORMAL, the alpha of the entity; an alpha below 255 draws the model translucent (the back of the event horizon, alpha 150)
		var name = over?.Name ?? ( e.GetMaterial() is { Length: > 0 } own ? own : ModelMaterial( p.Mr.Model ) );
		var modulateAlpha = e.GetRenderMode() != 0 && color.A < 255;
		var mat = name != null ? GmodSourceMaterial.Get( name, -1, modulateAlpha ) : null;
		if ( p.Mr.MaterialOverride != mat ) p.Mr.MaterialOverride = mat;
		p.Mr.Tint = new Color( (float)(color.R / 255), (float)(color.G / 255), (float)(color.B / 255), mat != null && modulateAlpha ? (float)(color.A / 255) : 1f );
	}

	/// <summary>The material of a single-material model as its GMod name (gmod/materials/&lt;name&gt;.vmat of the converted model), null for several.</summary>
	static string ModelMaterial( Model m )
	{
		var mats = m?.Materials.ToArray();
		if ( mats == null || mats.Length != 1 || mats[0]?.ResourcePath is not { } path ) return null;
		var i = path.IndexOf( "materials/", StringComparison.OrdinalIgnoreCase );
		if ( i < 0 ) return null;
		path = path[(i + 10)..];
		return path.EndsWith( ".vmat", StringComparison.OrdinalIgnoreCase ) ? path[..^5] : path;
	}

	/// <summary>
	/// render.SetMaterial(Material(name)) of a sprite: the texture is gmod/materials/&lt;name&gt;.png (its $basetexture, tools/assets/sprites.py) and the
	/// original &lt;name&gt;.vmt next to it gives $spriterendermode / $ignorez. kRenderGlow (5) and kRenderWorldGlow (9) are "src*a+dest -- No Z buffer
	/// checks" (public/const.h), which is why CAP tests StarGate.LOSVector itself before it draws; S&amp;box's SpriteRenderer has no depth-test switch, so a
	/// sprite without Z goes to <see cref="Glow"/> (shaders/gmod_sprite_glow.shader, depth test off) instead. GAP: a sprite material not converted yet
	/// falls back to the soft generated glow on a depth-tested SpriteRenderer.
	/// </summary>
	(Texture Tex, bool NoZ) SpriteMaterial( MaterialRef m )
	{
		var name = m?.Name ?? "";
		if ( spriteTex.TryGetValue( name, out var t ) ) return t;
		Texture tex = null;
		var noz = false;
		try
		{
			tex = Texture.Load( FileSystem.Mounted, "gmod/materials/" + name + ".png", false );
			if ( tex != null && !tex.IsValid() ) tex = null;
			var vmt = "gmod/materials/" + name + ".vmt";
			if ( FileSystem.Mounted.FileExists( vmt ) )
			{
				var text = FileSystem.Mounted.ReadAllText( vmt );
				string Key( string k ) => System.Text.RegularExpressions.Regex.Match( text, "\"?\\" + k + "\"?\\s+\"?([^\"\\s]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase ) is { Success: true } mt ? mt.Groups[1].Value : null;
				noz = Key( "$spriterendermode" ) is "5" or "9" || Key( "$ignorez" ) == "1";
			}
		}
		catch ( Exception ) { tex = null; }
		return spriteTex[name] = (tex ?? CapVisual.Glow(), tex != null && noz);
	}

	void ShowSprite( int i, RenderCall c, Texture tex )
	{
		// render.SetMaterial(mat) + render.DrawSprite(pos, w, h, color)
		while ( sprites.Count <= i )
		{
			var go = NewGo( "gate sprite" );
			var s = go.AddComponent<SpriteRenderer>();
			s.Lighting = false; s.Shadows = false; s.IsSorted = true; s.Additive = true; s.Billboard = SpriteRenderer.BillboardMode.Always;
			sprites.Add( s );
		}
		var sp = sprites[i];
		if ( !sp.IsValid() ) { sprites.RemoveAt( i ); ShowSprite( i, c, tex ); return; }
		sp.GameObject.Enabled = true;
		sp.GameObject.WorldPosition = SboxConvert.ToS( c.A );
		sp.Sprite = Sprite.FromTexture( tex );
		sp.Size = new Vector2( (float)c.W, (float)c.H );
		sp.Color = new Color( (float)( c.Color.R / 255 ), (float)( c.Color.G / 255 ), (float)( c.Color.B / 255 ), (float)( c.Color.A / 255 ) );
	}

	/// <summary>
	/// render.SetMaterial(mat) + render.DrawSprite(pos, w, h, color) of a kRenderGlow / kRenderWorldGlow material: Source draws it "src*a+dest -- No Z
	/// buffer checks" (public/const.h), so the chevron glow shows through the chevron model. SpriteRenderer has no depth-test switch (its Overlay layer is
	/// OverlayWithDepth, measured still hidden by the chevron), so the frame's glow sprites are points of one SceneCustomObject drawn with
	/// shaders/gmod_sprite_glow.shader: a w x h world quad parallel to the view plane, texture * color, additive, depth test and write off.
	/// </summary>
	void Glow( RenderCall c, Texture tex )
	{
		var col = new Color32( (byte)Math.Clamp( c.Color.R, 0, 255 ), (byte)Math.Clamp( c.Color.G, 0, 255 ), (byte)Math.Clamp( c.Color.B, 0, 255 ), (byte)Math.Clamp( c.Color.A, 0, 255 ) );
		glow.Add( (tex, new Vertex( SboxConvert.ToS( c.A ), new Vector4( (float)c.W, (float)c.H, 0, 0 ), col )) );
	}

	void ShowGlow()
	{
		glowFrame = glow.ToArray();
		if ( glowFrame.Length == 0 ) { if ( glowSo != null ) glowSo.RenderingEnabled = false; return; }
		if ( glowSo == null || !glowSo.IsValid() )
		{
			glowMat ??= Material.FromShader( "shaders/gmod_sprite_glow.shader" );
			glowSo = new SceneCustomObject( Scene.SceneWorld ) { RenderOverride = DrawGlow };
			glowSo.Flags.IsTranslucent = true;
			glowSo.Flags.IsOpaque = false;
			glowSo.Flags.CastShadows = false;
		}
		var box = BBox.FromPositionAndSize( glowFrame[0].V.Position, 1 );
		foreach ( var (_, v) in glowFrame ) box = box.AddBBox( BBox.FromPositionAndSize( v.Position, Math.Max( v.TexCoord0.x, v.TexCoord0.y ) ) );
		glowSo.Bounds = box;
		glowSo.RenderingEnabled = true;
	}

	void DrawGlow( SceneObject so )
	{
		var frame = glowFrame;
		foreach ( var g in frame.GroupBy( x => x.Tex ) )
		{
			var v = g.Select( x => x.V ).ToArray();
			var ra = new RenderAttributes();
			ra.Set( "TextureColor", g.Key );
			Graphics.Draw( v.AsSpan(), v.Length, glowMat, ra, Graphics.PrimitiveType.Points );
		}
	}

	RenderCall plane;
	readonly List<TextRenderer> texts = new();
	int text;

	/// <summary>
	/// draw.SimpleText(text, font, x, y, color, xalign, yalign) inside cam.Start3D2D(pos, ang, scale) (the DHD glyphs of dhd_base/cl_init.lua ENT:Draw):
	/// the text lies on the plane through pos, x along ang:Forward, y (down) along ang:Right, readable from the side ang:Up points to, one font pixel
	/// = scale units. A TextRenderer draws its text in the local Y-Z plane, readable from -X, width along -Y and down along -Z, so its rotation is
	/// LookAt(-ang:Up, -ang:Right). The font's additive flag is BlendMode.Lighten (src*alpha + dest).
	/// GAP: the font face is the font's "font" name handed to the S&amp;box text renderer (Calibri for DHD_font); weight and antialias are not applied.
	/// </summary>
	void Text3D2D( RenderCall plane, RenderCall c )
	{
		var rot = SboxConvert.Rot( new Ang( plane.B.X, plane.B.Y, plane.B.Z ) );
		var scale = (float)plane.W;
		var p = SboxConvert.ToS( plane.A ) + rot.Forward * (float)c.A.X * scale + rot.Right * (float)c.A.Y * scale;
		var f = surface.Fonts.TryGetValue( c.Font ?? "", out var ff ) ? ff : null;
		if ( text >= texts.Count ) texts.Add( null );
		var tr = texts[text];
		if ( !tr.IsValid() ) { tr = NewGo( "gate text" ).AddComponent<TextRenderer>(); texts[text] = tr; }
		text++;
		tr.GameObject.Enabled = true;
		tr.GameObject.WorldPosition = p;
		tr.GameObject.WorldRotation = Rotation.LookAt( -rot.Up, -rot.Right );
		tr.Billboard = TextRenderer.BillboardMode.None;
		tr.Scale = scale;
		if ( f != null && f.TryGetValue( "font", out var face ) && face is string s ) tr.FontFamily = s;
		tr.FontSize = (float)( surface.FontNumber( f, "size" ) ?? 16 );
		tr.BlendMode = surface.FontFlag( f, "additive" ) ? BlendMode.Lighten : BlendMode.Normal; // Lighten is SrcAlpha + One (sbox/blend_mode.slangh)
		// TEXT_ALIGN_LEFT 0, CENTER 1, RIGHT 2, TOP 3, BOTTOM 4
		tr.HorizontalAlignment = c.W == 1 ? TextRenderer.HAlignment.Center : c.W == 2 ? TextRenderer.HAlignment.Right : TextRenderer.HAlignment.Left;
		tr.VerticalAlignment = c.H == 1 ? TextRenderer.VAlignment.Center : c.H == 4 ? TextRenderer.VAlignment.Bottom : TextRenderer.VAlignment.Top;
		tr.Color = new Color( (float)( c.Color.R / 255 ), (float)( c.Color.G / 255 ), (float)( c.Color.B / 255 ), (float)( c.Color.A / 255 ) );
		tr.Text = c.Text ?? "";
	}

	/// <summary>DynamicLight(index): a point light per index that lives to its DieTime and shrinks by Decay per second.</summary>
	void Lights()
	{
		var now = Time.Now;
		foreach ( var d in client.DynamicLights )
		{
			if ( !lights.TryGetValue( d.Index, out var l ) || !l.Go.IsValid() )
			{
				var go = NewGo( "gate light" );
				l = new LightPart { Go = go, Light = go.AddComponent<PointLight>() };
				l.Light.Attenuation = 1f;
				lights[d.Index] = l;
			}
			l.Go.WorldPosition = SboxConvert.ToS( d.Pos );
			l.Light.LightColor = new Color( (float)d.R / 255f, (float)d.G / 255f, (float)d.B / 255f ) * (float)d.Brightness;
			l.Born = now; l.DieAt = (float)d.DieTime; l.Size = (float)d.Size; l.Decay = (float)d.Decay;
		}
		foreach ( var (k, l) in lights.ToArray() )
		{
			if ( !l.Go.IsValid() ) { lights.Remove( k ); continue; }
			var radius = l.Size - l.Decay * ( now - l.Born );
			var on = now <= l.DieAt && radius > 0;
			l.Go.Enabled = on;
			if ( on ) l.Light.Radius = radius;
		}
	}
}
