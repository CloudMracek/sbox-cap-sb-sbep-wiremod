using System;
using System.Collections.Generic;
using Wire.Gmod;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// smokestack.cpp / smokestack.h, particle_light.cpp / particle_light.h (server), c_smokestack.cpp, particlesphererenderer.cpp / .h (client) of the
// Source SDK 2013, and TableCos / TableSin (mathlib.h, SinCosTable of mathlib_base.cpp).
// env_smokestack: CSmokeStack on the server, C_SmokeStack on the client. env_particlelight: CParticleLight, a server only point entity the stack reads
// its ambient and directional light from. The client is the non episodic one (HL2_EPISODIC is not defined in the SDK 2013 build: one material,
// SMOKESTACK_MAX_MATERIALS 1, the #ifndef HL2_EPISODIC branches).
// GAP: DECLARE_SERVERCLASS / IMPLEMENT_SERVERCLASS_ST( DT_SmokeStack ), IMPLEMENT_NETWORKVAR_CHAIN: no DT networking, the client class reads the server
// entity's fields each client frame (C_SmokeStack.ReceiveTable, the same 19 properties) and calls OnDataChanged when one changed.
// GAP: EXPOSE_PROTOTYPE_EFFECT / IPrototypeAppEffect / GetPropEditInfo (the particle prototype app): not in the game.
// GAP: DetectInSkybox (needs the BSP's 3D skybox areas of the engine).
// GAP: modelinfo / PrecacheModel (the engine's model string table): ModelStringTable below holds the names, PrecacheModel gives the index.
// GAP: the material "particle/SmokeStack" is Half-Life 2 base content, not in the gmod content addon, so the quads are made, lit and sorted but
// the client glue has no texture to draw them with (see CParticleSphereRenderer.Init for the IMaterial that is missing).

/// <summary>The engine's model string table (PrecacheModel / modelinfo->GetModelName( modelinfo->GetModel( i ) )): the names precached so far.</summary>
public static class ModelStringTable
{
	static readonly List<string> s_Names = new();

	/// <summary>PrecacheModel: the index of the name in the string table, adding it first; -1 for an empty name.</summary>
	public static int Precache( string? name )
	{
		if ( string.IsNullOrEmpty( name ) )
			return -1;
		for ( int i = 0; i < s_Names.Count; i++ )
			if ( string.Equals( s_Names[i], name, StringComparison.OrdinalIgnoreCase ) )
				return i;
		s_Names.Add( name );
		return s_Names.Count - 1;
	}

	/// <summary>modelinfo->GetModelName( modelinfo->GetModel( i ) ): null when there is no such model.</summary>
	public static string? GetModelName( int i ) => i >= 0 && i < s_Names.Count ? s_Names[i] : null;
}

public partial class CBaseEntity
{
	/// <summary>PrecacheModel( name ) of the engine: the model string table index.</summary>
	public static int PrecacheModel( string? name ) => ModelStringTable.Precache( name );

	/// <summary>
	/// CBaseEntity::DetectInSkybox (baseentity.cpp): sets or clears EFL_IN_SKYBOX by asking the engine whether the point is in a 3D skybox area.
	/// GAP: no BSP area data here, the flag is never set.
	/// C++: if ( engine->IsInSkybox... ) AddEFlags( EFL_IN_SKYBOX ) else RemoveEFlags( EFL_IN_SKYBOX )
	/// </summary>
	public void DetectInSkybox() { }
}

/// <summary>mathlib.h: the sine table and TableCos / TableSin.</summary>
public static class MathLibTable
{
	public const int SIN_TABLE_SIZE = 256;
	public const float FTOIBIAS = 12582912.0f;

	public static readonly float[] SinCosTable = BuildSinCosTable();

	// InitSinCosTable (mathlib_base.cpp)
	static float[] BuildSinCosTable()
	{
		var t = new float[SIN_TABLE_SIZE];
		for ( int i = 0; i < SIN_TABLE_SIZE; i++ )
		{
			t[i] = (float)Math.Sin( i * 2.0 * Math.PI / SIN_TABLE_SIZE );
		}
		return t;
	}

	public static float TableCos( float theta )
	{
		// the union { int i; float f; }: ftmp.f = theta * ( float )( SIN_TABLE_SIZE / ( 2.0f * M_PI ) ) + ( FTOIBIAS + ( SIN_TABLE_SIZE / 4 ) );
		float f = theta * (float)(SIN_TABLE_SIZE / (2.0f * Math.PI)) + (FTOIBIAS + (SIN_TABLE_SIZE / 4));
		return SinCosTable[BitConverter.SingleToInt32Bits( f ) & (SIN_TABLE_SIZE - 1)];
	}

	public static float TableSin( float theta )
	{
		float f = theta * (float)(SIN_TABLE_SIZE / (2.0f * Math.PI)) + FTOIBIAS;
		return SinCosTable[BitConverter.SingleToInt32Bits( f ) & (SIN_TABLE_SIZE - 1)];
	}
}

//==================================================
// CParticleLight (particle_light.cpp)
//==================================================

public class CParticleLight : CServerOnlyPointEntity
{
	public const string PARTICLELIGHT_ENTNAME = "env_particlelight";

	public float m_flIntensity;
	public Vector m_vColor;	// Color of the light (0-255).
	public string? m_PSName;	// Name of the particle system entity we're lighting.
	public bool m_bDirectional;

	//Save/restore
	static readonly datamap_t s_DataDesc = new( "CParticleLight", CServerOnlyPointEntity.BaseDataDesc,
		//Keyvalue fields
		DataDesc.DEFINE_KEYFIELD<CParticleLight>( fieldtype_t.FIELD_FLOAT, "Intensity", ( e, v ) => e.m_flIntensity = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CParticleLight>( fieldtype_t.FIELD_VECTOR, "Color", ( e, v ) => e.m_vColor = ClientView.V( v.Vector3D() ) ),
		DataDesc.DEFINE_KEYFIELD<CParticleLight>( fieldtype_t.FIELD_STRING, "PSName", ( e, v ) => e.m_PSName = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CParticleLight>( fieldtype_t.FIELD_BOOLEAN, "Directional", ( e, v ) => e.m_bDirectional = v.Bool() )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	//-----------------------------------------------------------------------------
	// Purpose: Called before spawning, after key values have been set.
	//-----------------------------------------------------------------------------
	public CParticleLight()
	{
		m_flIntensity = 5000;
		m_vColor = new Vector( 1, 0, 0 );
		m_PSName = null;
		m_bDirectional = false;
	}
}

//==================================================
// CSmokeStack (smokestack.cpp)
//==================================================

/// <summary>CSmokeStackLightInfo (smokestack.h)</summary>
public class CSmokeStackLightInfo
{
	public Vector m_vPos;
	public Vector m_vColor;
	public float m_flIntensity;
}

public class CSmokeStack : CBaseParticleEntity
{
	// Stuff from the datatable.
	public float m_SpreadSpeed;
	public float m_Speed;
	public float m_StartSize;
	public float m_EndSize;
	public float m_Rate;
	public float m_JetLength;	// Length of the jet. Lifetime is derived from this.
	public bool m_bEmit;		// Emit particles?
	public bool m_InitialState;
	public float m_flBaseSpread;
	public float m_flTwist;		// Twist velocity (degrees/sec).
	public float m_flRollSpeed;

	// Note: the base color is specified in the smokestack entity, but the directional
	// and ambient light must come from env_particlelight entities.
	public CSmokeStackLightInfo m_AmbientLight = new();
	public CSmokeStackLightInfo m_DirLight = new();

	public Vector m_vWind;
	int m_WindAngle;
	int m_WindSpeed;

	public string? m_strMaterialModel;
	public int m_iMaterialModel;

	//Save/restore
	static readonly datamap_t s_DataDesc = new( "CSmokeStack", CBaseParticleEntity.BaseDataDesc,
		//Keyvalue fields
		DataDesc.DEFINE_KEYFIELD<CSmokeStack>( fieldtype_t.FIELD_FLOAT, "StartSize", ( e, v ) => e.m_StartSize = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CSmokeStack>( fieldtype_t.FIELD_FLOAT, "EndSize", ( e, v ) => e.m_EndSize = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CSmokeStack>( fieldtype_t.FIELD_BOOLEAN, "InitialState", ( e, v ) => e.m_InitialState = v.Bool() ),
		DataDesc.DEFINE_KEYFIELD<CSmokeStack>( fieldtype_t.FIELD_FLOAT, "BaseSpread", ( e, v ) => e.m_flBaseSpread = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CSmokeStack>( fieldtype_t.FIELD_FLOAT, "Twist", ( e, v ) => e.m_flTwist = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CSmokeStack>( fieldtype_t.FIELD_FLOAT, "Roll", ( e, v ) => e.m_flRollSpeed = v.Float() ),

		DataDesc.DEFINE_KEYFIELD<CSmokeStack>( fieldtype_t.FIELD_INTEGER, "WindAngle", ( e, v ) => e.m_WindAngle = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CSmokeStack>( fieldtype_t.FIELD_INTEGER, "WindSpeed", ( e, v ) => e.m_WindSpeed = v.Int() ),

		// Inputs
		DataDesc.DEFINE_INPUT<CSmokeStack>( fieldtype_t.FIELD_FLOAT, "JetLength", ( e, v ) => e.m_JetLength = v.Float() ),
		DataDesc.DEFINE_INPUT<CSmokeStack>( fieldtype_t.FIELD_FLOAT, "SpreadSpeed", ( e, v ) => e.m_SpreadSpeed = v.Float() ),
		DataDesc.DEFINE_INPUT<CSmokeStack>( fieldtype_t.FIELD_FLOAT, "Speed", ( e, v ) => e.m_Speed = v.Float() ),
		DataDesc.DEFINE_INPUT<CSmokeStack>( fieldtype_t.FIELD_FLOAT, "Rate", ( e, v ) => e.m_Rate = v.Float() ),

		DataDesc.DEFINE_INPUTFUNC<CSmokeStack>( fieldtype_t.FIELD_VOID, "TurnOn", ( e, d ) => e.InputTurnOn( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CSmokeStack>( fieldtype_t.FIELD_VOID, "TurnOff", ( e, d ) => e.InputTurnOff( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CSmokeStack>( fieldtype_t.FIELD_VOID, "Toggle", ( e, d ) => e.InputToggle( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	//-----------------------------------------------------------------------------
	// Purpose: Called before spawning, after key values have been set.
	//-----------------------------------------------------------------------------
	public CSmokeStack()
	{
		m_flTwist = 0;
		SetRenderColor( 0, 0, 0 );
		SetRenderColorA( 255 );
		m_vWind = Vector.Zero;
		m_WindAngle = m_WindSpeed = 0;
		m_iMaterialModel = -1;
		m_flRollSpeed = 0.0f;
	}

	public override void SpawnSrc()
	{
		if ( m_InitialState )
		{
			m_bEmit = true;
		}

		NetworkCreated();
	}

	public override void ActivateSrc()
	{
		DetectInSkybox();

		bool bGotDirLight = false;

		// Find local lights.
		CBaseEntity? pTestEnt = null;
		while ( true )
		{
			pTestEnt = gEntList.FindEntityByClassname( pTestEnt, CParticleLight.PARTICLELIGHT_ENTNAME );
			if ( pTestEnt == null )
				break;

			var pLight = (CParticleLight)pTestEnt;
			if ( !FStrEq( GetEntityName(), pLight.m_PSName ?? "" ) )
				continue;

			CSmokeStackLightInfo pInfo = m_AmbientLight;
			if ( pLight.m_bDirectional )
			{
				bGotDirLight = true;
				pInfo = m_DirLight;
			}

			pInfo.m_flIntensity = pLight.m_flIntensity;
			pInfo.m_vColor = pLight.m_vColor;
			pInfo.m_vPos = ClientView.V( pLight.GetAbsOrigin() );
		}

		// Put our light colors in 0-1 space.
		m_AmbientLight.m_vColor /= 255.0f;
		m_DirLight.m_vColor /= 255.0f;

		base.ActivateSrc();

		// Legacy support..
		if ( m_iMaterialModel == -1 )
			m_iMaterialModel = PrecacheModel( "particle/SmokeStack.vmt" );
	}

	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		if ( string.Equals( szKeyName, "Wind", StringComparison.OrdinalIgnoreCase ) )
		{
			// sscanf( szValue, "%f %f %f", &m_vWind.x, &m_vWind.y, &m_vWind.z ): the fields it reaches keep their value
			var f = szValue.Split( ' ', StringSplitOptions.RemoveEmptyEntries );
			var w = m_vWind;
			if ( f.Length > 0 && TryScanf( f[0], out var x ) ) { w.X = x; if ( f.Length > 1 && TryScanf( f[1], out var y ) ) { w.Y = y; if ( f.Length > 2 && TryScanf( f[2], out var z ) ) w.Z = z; } }
			m_vWind = w;
			return true;
		}
		else if ( string.Equals( szKeyName, "WindAngle", StringComparison.OrdinalIgnoreCase ) )
		{
			m_WindAngle = MapEntities.Atoi( szValue );
			RecalcWindVector();
			return true;
		}
		else if ( string.Equals( szKeyName, "WindSpeed", StringComparison.OrdinalIgnoreCase ) )
		{
			m_WindSpeed = MapEntities.Atoi( szValue );
			RecalcWindVector();
			return true;
		}
		else if ( string.Equals( szKeyName, "SmokeMaterial", StringComparison.OrdinalIgnoreCase ) )
		{
			// Make sure we have a vmt extension.
			if ( szValue.Contains( ".vmt", StringComparison.OrdinalIgnoreCase ) )
			{
				m_strMaterialModel = szValue;
			}
			else
			{
				m_strMaterialModel = $"{szValue}.vmt";
			}

			string pName = m_strMaterialModel;

			m_iMaterialModel = PrecacheModel( pName );
			string szStrippedName = StripExtension( pName );	// Q_StripExtension

			int iLength = szStrippedName.Length;
			szStrippedName = szStrippedName[..Math.Max( iLength - 1, 0 )];	// szStrippedName[iLength-1] = '\0'

			int iCount = 1;
			string str = $"{szStrippedName}{iCount}.vmt";

			while ( World.FileExists?.Invoke( $"materials/{str}" ) ?? false )	// filesystem->FileExists( UTIL_VarArgs( "materials/%s", str ) )
			{
				PrecacheModel( str );
				iCount++;

				str = $"{szStrippedName}{iCount}.vmt";
			}

			return true;
		}
		else
		{
			return base.KeyValueSrc( szKeyName, szValue );
		}
	}

	static bool TryScanf( string s, out float f ) => float.TryParse( s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f );

	/// <summary>Q_StripExtension (strtools.cpp): the name without its last ".ext" (only when the dot is after the last slash).</summary>
	static string StripExtension( string path )
	{
		int end = path.Length;
		int i = end;
		while ( --i >= 0 )
		{
			char c = path[i];
			if ( c == '/' || c == '\\' )
				return path;
			if ( c == '.' )
				return path[..i];
		}
		return path;
	}

	public override void Precache()
	{
		m_iMaterialModel = PrecacheModel( m_strMaterialModel );

		base.Precache();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Input handler for toggling the steam jet on/off.
	//-----------------------------------------------------------------------------
	void InputToggle( inputdata_t inputdata )
	{
		m_bEmit = !m_bEmit;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Input handler for turning on the steam jet.
	//-----------------------------------------------------------------------------
	void InputTurnOn( inputdata_t inputdata )
	{
		m_bEmit = true;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Input handler for turning off the steam jet.
	//-----------------------------------------------------------------------------
	void InputTurnOff( inputdata_t inputdata )
	{
		m_bEmit = false;
	}

	void RecalcWindVector()
	{
		const float DEG2RAD = MathF.PI / 180.0f;	// #define DEG2RAD( x ) ( (float)(x) * (float)(M_PI_F / 180.f) )
		m_vWind = new Vector(
			MathF.Cos( m_WindAngle * DEG2RAD ) * m_WindSpeed,
			MathF.Sin( m_WindAngle * DEG2RAD ) * m_WindSpeed,
			0 );
	}
}

//==================================================
// CParticleSphereRenderer (particlesphererenderer.cpp / .h)
//==================================================

public class CParticleSphereRenderer
{
	int m_iLastTickStartRenderCalled;	// Used for debugging.

	CParticleMgr? m_pParticleMgr;

	Vector m_vBaseColor;
	readonly CParticleLightInfo m_AmbientLight = new();
	readonly CParticleLightInfo m_DirectionalLight = new();
	bool m_bUsingPixelShaders;

	public CParticleSphereRenderer()
	{
		m_vBaseColor = Vector.Zero;
		m_bUsingPixelShaders = false;
		m_iLastTickStartRenderCalled = -1;
		m_pParticleMgr = null;
	}

	// Initialize and tell it the material you'll be using.
	public void Init( CParticleMgr pParticleMgr, IMaterial pMaterial )
	{
		m_pParticleMgr = pParticleMgr;

		// Figure out how we need to draw.
		int? pVar = pMaterial.FindVarInt( "$USINGPIXELSHADER" );
		if ( pVar.HasValue && pVar.Value != 0 )
			m_bUsingPixelShaders = true;
		else
			m_bUsingPixelShaders = false;
	}

	// Pass this call through from your particle system too.
	public void StartRender()
	{
		// We're about to be rendered.. set our directional lighting parameters for this particle system.
		if ( m_pParticleMgr != null )
		{
			m_pParticleMgr.SetDirectionalLightInfo( m_DirectionalLight );
		}

		m_iLastTickStartRenderCalled = ClientEffects.TickCount;
	}

	// Lighting is (base color) + (ambient / dist^2) + bump(directional / dist^2)
	public Vector GetBaseColor() => m_vBaseColor;	// Specified as 0-1
	public void SetBaseColor( Vector vColor ) { m_vBaseColor = vColor; }

	public CParticleLightInfo GetAmbientLight() => m_AmbientLight;
	public void SetAmbientLight( CParticleLightInfo info ) { Copy( info, m_AmbientLight ); }

	public CParticleLightInfo GetDirectionalLight() => m_DirectionalLight;
	public void SetDirectionalLight( CParticleLightInfo info ) { Copy( info, m_DirectionalLight ); }

	static void Copy( CParticleLightInfo from, CParticleLightInfo to ) { to.m_vPos = from.m_vPos; to.m_vColor = from.m_vColor; to.m_flIntensity = from.m_flIntensity; }

	static void AddLightColor( Vector pPos, Vector pLightPos, Vector pLightColor, float flLightIntensity, ref Vector pOutColor )
	{
		if ( flLightIntensity != 0 )
		{
			float fDist = Vector.DistanceSquared( pPos, pLightPos );
			float fAmt;
			if ( fDist > 0.0001f )
				fAmt = flLightIntensity / fDist;
			else
				fAmt = 1000.0f;

			pOutColor += pLightColor * fAmt;
		}
	}

	static void ClampColor( ref Vector vColor )
	{
		float flMax = MathF.Max( vColor.X, MathF.Max( vColor.Y, vColor.Z ) );
		if ( flMax > 1 )
		{
			vColor *= 255.0f / flMax;
		}
		else
		{
			vColor *= 255.0f;
		}
	}

	// Call this to	render a spherical particle.
	public void RenderParticle( ParticleDraw pDraw, Vector vOriginalPos, Vector vTransformedPos, float flAlpha, float flParticleSize, float flAngle = 0.0f )
	{
		Vector vColor = m_vBaseColor;
		AddLightColor( vOriginalPos, m_AmbientLight.m_vPos, m_AmbientLight.m_vColor, m_AmbientLight.m_flIntensity, ref vColor );

		// If the DX8 shader isn't going to handle the directional light color, then add its contribution here.
		if ( !m_bUsingPixelShaders )
		{
			AddLightColor( vOriginalPos, m_DirectionalLight.m_vPos, m_DirectionalLight.m_vColor, m_DirectionalLight.m_flIntensity, ref vColor );
		}

		ClampColor( ref vColor );

		ParticleUtil.RenderParticle_Color255SizeNormalAngle(
			pDraw,
			vTransformedPos,
			vColor,			// ambient color
			flAlpha,		// alpha
			flParticleSize,
			Vector.Zero,
			flAngle );
	}

	public void RenderParticle_AddColor( ParticleDraw pDraw, Vector vOriginalPos, Vector vTransformedPos, float flAlpha, float flParticleSize, Vector vToAdd0to1 )
	{
		Vector vColor = m_vBaseColor + vToAdd0to1;
		AddLightColor( vOriginalPos, m_AmbientLight.m_vPos, m_AmbientLight.m_vColor, m_AmbientLight.m_flIntensity, ref vColor );

		// If the DX8 shader isn't going to handle the directional light color, then add its contribution here.
		if ( !m_bUsingPixelShaders )
		{
			AddLightColor( vOriginalPos, m_DirectionalLight.m_vPos, m_DirectionalLight.m_vColor, m_DirectionalLight.m_flIntensity, ref vColor );
		}

		ClampColor( ref vColor );

		ParticleUtil.RenderParticle_Color255Size(
			pDraw,
			vTransformedPos,
			vColor,			// ambient color
			flAlpha,		// alpha
			flParticleSize );
	}
}

// particle_util.h
public static partial class ParticleUtil
{
	static byte[] Color255( Vector color, float alpha ) => new[]
	{
		(byte)(int)MathF.Round( color.X ), (byte)(int)MathF.Round( color.Y ), (byte)(int)MathF.Round( color.Z ), (byte)(int)MathF.Round( alpha )
	};

	// Render a quad on the screen where you pass in color and size.
	// Color and alpha range is 0 to 254.9
	public static void RenderParticle_Color255Size( ParticleDraw pDraw, Vector pos, Vector color, float alpha, float size )
	{
		// Don't render totally transparent particles.
		if ( alpha < 0.5f )
			return;

		CMeshBuilder pBuilder = pDraw.GetMeshBuilder();
		if ( pBuilder == null )
			return;

		byte[] ubColor = Color255( color, alpha );

		// Add the 4 corner vertices.
		pBuilder.Position3f( pos.X - size, pos.Y - size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMins[0], pDraw.m_pSubTexture.m_tCoordMaxs[1] );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X - size, pos.Y + size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMins[0], pDraw.m_pSubTexture.m_tCoordMins[1] );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + size, pos.Y + size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMaxs[0], pDraw.m_pSubTexture.m_tCoordMins[1] );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + size, pos.Y - size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMaxs[0], pDraw.m_pSubTexture.m_tCoordMaxs[1] );
		pBuilder.AdvanceVertex();
	}

	// Render a quad on the screen where you pass in color, size, normal and angle.
	// Color and alpha range is 0 to 254.9
	public static void RenderParticle_Color255SizeNormalAngle( ParticleDraw pDraw, Vector pos, Vector color, float alpha, float size, Vector vNormal, float angle )
	{
		// Don't render totally transparent particles.
		if ( alpha < 0.5f )
			return;

		CMeshBuilder pBuilder = pDraw.GetMeshBuilder();
		if ( pBuilder == null )
			return;

		byte[] ubColor = Color255( color, alpha );

		float ca = MathF.Cos( angle );
		float sa = MathF.Sin( angle );

		// Add the 4 corner vertices.
		pBuilder.Position3f( pos.X + (-ca + sa) * size, pos.Y + (-sa - ca) * size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMins[0], pDraw.m_pSubTexture.m_tCoordMaxs[1] );
		pBuilder.Normal3fv( vNormal );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + (-ca - sa) * size, pos.Y + (-sa + ca) * size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMins[0], pDraw.m_pSubTexture.m_tCoordMins[1] );
		pBuilder.Normal3fv( vNormal );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + (ca - sa) * size, pos.Y + (sa + ca) * size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMaxs[0], pDraw.m_pSubTexture.m_tCoordMins[1] );
		pBuilder.Normal3fv( vNormal );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + (ca + sa) * size, pos.Y + (sa - ca) * size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMaxs[0], pDraw.m_pSubTexture.m_tCoordMaxs[1] );
		pBuilder.Normal3fv( vNormal );
		pBuilder.AdvanceVertex();
	}
}

//==================================================
// C_SmokeStack (c_smokestack.cpp)
//==================================================

public class C_SmokeStack : C_BaseParticleEntity
{
	const int SMOKESTACK_MAX_MATERIALS = 1;	// 8 with HL2_EPISODIC

	public class SmokeStackParticle : Particle
	{
		public Vector m_Velocity;
		public Vector m_vAccel;
		public float m_Lifetime;
		public float m_flAngle;
		public float m_flRollDelta;
		public float m_flSortPos;
	}

	//Stuff from the datatable
	public CParticleSphereRenderer m_Renderer = new();

	public float m_SpreadSpeed;
	public float m_Speed;
	public float m_StartSize;
	public float m_EndSize;
	public float m_Rate;
	public float m_JetLength;	// Length of the jet. Lifetime is derived from this.

	public int m_bEmit;			// Emit particles?
	public float m_flBaseSpread;

	// Note: there are two ways the directional light can be specified. The default is to use
	// DirLightColor and a default dirlight source (from above or below).
	//		In this case, m_DirLight.m_vPos and m_DirLight.m_flIntensity are ignored.
	//
	// The other is to attach a directional env_particlelight to us.
	//		In this case, m_DirLightSource is ignored and all the m_DirLight parameters are used.
	public CParticleLightInfo m_AmbientLight = new();
	public CParticleLightInfo m_DirLight = new();

	public Vector m_vBaseColor;

	public Vector m_vWind;
	public float m_flTwist;
	public int m_iMaterialModel;

	color32 m_clrRender;

	readonly float[,] m_TwistMat = new float[2, 2];
	bool m_bTwist;

	float m_flAlphaScale;
	float m_InvLifetime;		// Calculated from m_JetLength / m_Speed;

	CParticleMgr? m_pParticleMgr;
	readonly PMaterialHandle?[] m_MaterialHandle = new PMaterialHandle?[SMOKESTACK_MAX_MATERIALS];
	readonly TimedEvent m_ParticleSpawn = new();
	int m_iMaxFrames;
	bool m_bInView;
	float m_flRollSpeed;

	float m_flNextClientThink;	// SetNextClientThink: CLIENT_THINK_NEVER (-1293) is "not set"
	const float CLIENT_THINK_NEVER = -1293.0f;
	bool m_bReceived;

	// ------------------------------------------------------------------------- //
	// C_SmokeStack implementation.
	// ------------------------------------------------------------------------- //
	public C_SmokeStack( CSmokeStack server ) : base( server )
	{
		m_pParticleMgr = null;
		m_MaterialHandle[0] = null;	// INVALID_MATERIAL_HANDLE
		m_iMaterialModel = -1;

		m_SpreadSpeed = 15;
		m_Speed = 30;
		m_StartSize = 10;
		m_EndSize = 15;
		m_Rate = 80;
		m_JetLength = 180;
		m_bEmit = 1;

		m_flBaseSpread = 20;
		m_bInView = false;
		m_flNextClientThink = CLIENT_THINK_NEVER;

		// Lighting is (base color) + (ambient / dist^2) + bump(directional / dist^2)
		// By default, we use bottom-up lighting for the directional.
		m_clrRender = new color32( 0, 0, 0, 255 );

		m_AmbientLight.m_vPos = new Vector( 0, 0, -100 );
		m_AmbientLight.m_vColor = new Vector( 40, 40, 40 );
		m_AmbientLight.m_flIntensity = 8000;

		m_DirLight.m_vColor = new Vector( 255, 128, 0 );

		m_vWind = Vector.Zero;

		m_flTwist = 0;
	}

	public override void Release()
	{
		if ( m_pParticleMgr != null )
			m_pParticleMgr.RemoveEffect( m_ParticleEffect );
		m_pParticleMgr = null;
	}

	CSmokeStack Server => (CSmokeStack)m_pServer;

	Vector GetAbsOrigin() => ClientView.V( m_pServer.GetAbsOrigin() );
	Ang GetAbsAngles() => m_pServer.GetAbsAngles();

	/// <summary>The recv table of DT_SmokeStack: the server's values land in the client's fields, OnDataChanged follows (DATA_UPDATE_CREATED the first time).</summary>
	bool ReceiveTable()
	{
		var s = Server;
		int bEmit = s.m_bEmit ? 1 : 0;
		bool changed = !m_bReceived
			|| m_SpreadSpeed != s.m_SpreadSpeed || m_Speed != s.m_Speed || m_StartSize != s.m_StartSize || m_EndSize != s.m_EndSize
			|| m_Rate != s.m_Rate || m_JetLength != s.m_JetLength || m_bEmit != bEmit || m_flBaseSpread != s.m_flBaseSpread
			|| m_flTwist != s.m_flTwist || m_flRollSpeed != s.m_flRollSpeed || m_iMaterialModel != s.m_iMaterialModel
			|| !LightEquals( m_AmbientLight, s.m_AmbientLight ) || !LightEquals( m_DirLight, s.m_DirLight ) || m_vWind != s.m_vWind;

		m_SpreadSpeed = s.m_SpreadSpeed;
		m_Speed = s.m_Speed;
		m_StartSize = s.m_StartSize;
		m_EndSize = s.m_EndSize;
		m_Rate = s.m_Rate;
		m_JetLength = s.m_JetLength;
		m_bEmit = bEmit;
		m_flBaseSpread = s.m_flBaseSpread;
		m_flTwist = s.m_flTwist;
		m_flRollSpeed = s.m_flRollSpeed;
		m_iMaterialModel = s.m_iMaterialModel;
		LightCopy( s.m_AmbientLight, m_AmbientLight );
		LightCopy( s.m_DirLight, m_DirLight );
		m_vWind = s.m_vWind;
		m_clrRender = s.m_clrRender;	// the entity's networked render colour (m_clrRender, DT_BaseEntity)
		return changed;
	}

	static bool LightEquals( CParticleLightInfo a, CSmokeStackLightInfo b ) => a.m_vPos == b.m_vPos && a.m_vColor == b.m_vColor && a.m_flIntensity == b.m_flIntensity;
	static void LightCopy( CSmokeStackLightInfo from, CParticleLightInfo to ) { to.m_vPos = from.m_vPos; to.m_vColor = from.m_vColor; to.m_flIntensity = from.m_flIntensity; }

	public override void ClientThink( float frametime )
	{
		if ( ReceiveTable() )
		{
			OnDataChanged( !m_bReceived );
			m_bReceived = true;
		}

		// SetNextClientThink( curtime + 5 ) came due: C_BaseEntity::ClientThink
		if ( m_flNextClientThink != CLIENT_THINK_NEVER && m_pServer.curtime >= m_flNextClientThink )
		{
			m_flNextClientThink = CLIENT_THINK_NEVER;
			ClientThinkSrc();
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Called after a data update has occured
	// Input  : bnewentity -
	//-----------------------------------------------------------------------------
	public void OnDataChanged( bool created )
	{
		if ( created )
		{
			Start( CParticleMgr.ParticleMgr() );
		}

		// Recalulate lifetime in case length or speed changed.
		m_InvLifetime = m_Speed / m_JetLength;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Starts the effect
	// Input  : *pParticleMgr -
	//			*pArgs -
	//-----------------------------------------------------------------------------
	void Start( CParticleMgr pParticleMgr )
	{
		pParticleMgr.AddEffect( m_ParticleEffect, this );

		// Figure out the material name.
		string str = "unset_material";
		string? pModel = ModelStringTable.GetModelName( m_iMaterialModel );	// modelinfo->GetModel( m_iMaterialModel ) / GetModelName
		if ( pModel != null )
		{
			str = pModel;

			// Get rid of the extension because the material system doesn't want it.
			int pExt = str.IndexOf( ".vmt", StringComparison.OrdinalIgnoreCase );
			if ( pExt >= 0 )
				str = str[..pExt];
		}

		m_MaterialHandle[0] = m_ParticleEffect.FindOrAddMaterial( str );

		m_ParticleSpawn.Init( m_Rate );

		m_InvLifetime = m_Speed / m_JetLength;

		m_pParticleMgr = pParticleMgr;

		// Figure out how we need to draw.
		IMaterial pMaterial = pParticleMgr.PMaterialToIMaterial( m_MaterialHandle[0] );
		if ( pMaterial != null )
		{
			m_Renderer.Init( pParticleMgr, pMaterial );
		}

		QueueLightParametersInRenderer();

		// For the first N seconds, always simulate so it can build up the smokestack.
		// Afterwards, we set it to freeze when it's not being rendered.
		m_ParticleEffect.SetAlwaysSimulate( true );
		m_flNextClientThink = m_pServer.curtime + 5;	// SetNextClientThink( gpGlobals->curtime + 5 )
	}

	void ClientThinkSrc()
	{
		m_ParticleEffect.SetAlwaysSimulate( false );
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : fTimeDelta -
	//-----------------------------------------------------------------------------
	public override void Update( float fTimeDelta )
	{
		if ( m_pParticleMgr == null )
		{
			throw new InvalidOperationException( "assert(false)" );
		}

		// Don't spawn particles unless we're visible.
		if ( m_bEmit != 0 && (m_ParticleEffect.WasDrawnPrevFrame() || m_ParticleEffect.GetAlwaysSimulate()) )
		{
			// Add new particles.
			var (f, r, u) = SourceMath.AngleVectors( GetAbsAngles() );
			Vector forward = ClientView.V( f ), right = ClientView.V( r ), up = ClientView.V( u );

			float tempDelta = fTimeDelta;
			while ( m_ParticleSpawn.NextEvent( ref tempDelta ) )
			{
				int iRandomFrame = ClientRandom.RandomInt( 0, m_iMaxFrames );

				iRandomFrame = 0;	// #ifndef HL2_EPISODIC

				// Make a new particle.
				if ( m_ParticleEffect.AddParticle( CParticleMgr.PARTICLE_SIZE, m_MaterialHandle[iRandomFrame], () => new SmokeStackParticle() ) is SmokeStackParticle pParticle )
				{
					float angle = FRand( 0, 2.0f * MathF.PI );

					pParticle.m_Pos = GetAbsOrigin() +
						right * (MathF.Cos( angle ) * m_flBaseSpread) +
						forward * (MathF.Sin( angle ) * m_flBaseSpread);

					pParticle.m_Velocity =
						FRand( -m_SpreadSpeed, m_SpreadSpeed ) * right +
						FRand( -m_SpreadSpeed, m_SpreadSpeed ) * forward +
						m_Speed * up;

					pParticle.m_vAccel = m_vWind;
					pParticle.m_Lifetime = 0;
					pParticle.m_flAngle = 0.0f;

					pParticle.m_flRollDelta = ClientRandom.RandomFloat( -m_flRollSpeed, m_flRollSpeed );
					pParticle.m_flSortPos = pParticle.m_Pos.Z;
				}
			}
		}

		// Setup the twist matrix.
		float flTwist = (m_flTwist * (MathF.PI * 2.0f) / 360.0f) * ClientEffects.Helper_GetFrameTime();
		if ( (m_bTwist = flTwist != 0) )
		{
			m_TwistMat[0, 0] = MathF.Cos( flTwist );
			m_TwistMat[0, 1] = MathF.Sin( flTwist );
			m_TwistMat[1, 0] = -MathF.Sin( flTwist );
			m_TwistMat[1, 1] = MathF.Cos( flTwist );
		}

		QueueLightParametersInRenderer();
	}

	// FRand (mathlib.h): a random float in [min, max]
	static float FRand( float min, float max ) => ClientRandom.RandomFloat( min, max );

	public override void StartRender()
	{
		m_Renderer.StartRender();
	}

	void QueueLightParametersInRenderer()
	{
		m_Renderer.SetBaseColor( new Vector( m_clrRender.r / 255.0f, m_clrRender.g / 255.0f, m_clrRender.b / 255.0f ) );
		m_Renderer.SetAmbientLight( m_AmbientLight );
		m_Renderer.SetDirectionalLight( m_DirLight );
		m_flAlphaScale = (float)m_clrRender.a;
	}

	static float FLerp( float minVal, float maxVal, float t ) => minVal + (maxVal - minVal) * t;	// particle_util.h

	public override void RenderParticles( CParticleRenderIterator pIterator )
	{
		var pParticle = (SmokeStackParticle)pIterator.GetFirst();
		while ( pParticle != null )
		{
			// Transform.
			ParticleUtil.TransformParticle( m_pParticleMgr, pParticle.m_Pos, out Vector tPos );

			// Figure out its alpha. Squaring it after it gets halfway through its lifetime
			// makes it get translucent and fade out for a longer time.
			//float alpha = cosf( -M_PI_F + tLifetime * M_PI_F * 2.f ) * 0.5f + 0.5f;
			float tLifetime = pParticle.m_Lifetime * m_InvLifetime;
			float alpha = MathLibTable.TableCos( -MathF.PI + tLifetime * MathF.PI * 2.0f ) * 0.5f + 0.5f;
			if ( tLifetime > 0.5f )
				alpha *= alpha;

			m_Renderer.RenderParticle(
				pIterator.GetParticleDraw(),
				pParticle.m_Pos,
				tPos,
				alpha * m_flAlphaScale,
				FLerp( m_StartSize, m_EndSize, tLifetime ),
				pParticle.m_flAngle * (MathF.PI / 180.0f)	// DEG2RAD
			);

			pParticle = (SmokeStackParticle)pIterator.GetNext( pParticle.m_flSortPos );
		}
	}

	public override void SimulateParticles( CParticleSimulateIterator pIterator )
	{
		bool bSortNow = true; // Change this to false if we see sorting issues.
		bool bQuickTest = false;

		bool bDrawn = m_ParticleEffect.WasDrawnPrevFrame();

		if ( bDrawn == true && m_bInView == false )
		{
			bSortNow = true;
		}

		if ( bDrawn == false && m_bInView == true )
		{
			bQuickTest = true;
		}

		bQuickTest = false;	// #ifndef HL2_EPISODIC
		bSortNow = true;

		if ( bQuickTest == false && m_bEmit != 0 && (!m_ParticleEffect.WasDrawnPrevFrame() && !m_ParticleEffect.GetAlwaysSimulate()) )
			return;

		var pParticle = (SmokeStackParticle)pIterator.GetFirst();
		while ( pParticle != null )
		{
			// Should this particle die?
			pParticle.m_Lifetime += pIterator.GetTimeDelta();

			float tLifetime = pParticle.m_Lifetime * m_InvLifetime;
			if ( tLifetime >= 1 )
			{
				pIterator.RemoveParticle( pParticle );
			}
			else
			{
				// Transform.
				if ( m_bTwist )
				{
					Vector vTwist = new(
						pParticle.m_Pos.X - GetAbsOrigin().X,
						pParticle.m_Pos.Y - GetAbsOrigin().Y,
						0 );

					pParticle.m_Pos.X = vTwist.X * m_TwistMat[0, 0] + vTwist.Y * m_TwistMat[0, 1] + GetAbsOrigin().X;
					pParticle.m_Pos.Y = vTwist.X * m_TwistMat[1, 0] + vTwist.Y * m_TwistMat[1, 1] + GetAbsOrigin().Y;
				}

				pParticle.m_Pos = pParticle.m_Pos +
					pParticle.m_Velocity * pIterator.GetTimeDelta() +
					pParticle.m_vAccel * (0.5f * pIterator.GetTimeDelta() * pIterator.GetTimeDelta());

				pParticle.m_Velocity += pParticle.m_vAccel * pIterator.GetTimeDelta();

				pParticle.m_flAngle += pParticle.m_flRollDelta * pIterator.GetTimeDelta();

				if ( bSortNow == true )
				{
					ParticleUtil.TransformParticle( m_pParticleMgr, pParticle.m_Pos, out Vector tPos );
					pParticle.m_flSortPos = tPos.Z;
				}
			}

			pParticle = (SmokeStackParticle)pIterator.GetNext();
		}

		m_bInView = bDrawn;
	}
}
