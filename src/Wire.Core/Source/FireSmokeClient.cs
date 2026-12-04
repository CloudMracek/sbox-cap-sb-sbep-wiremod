using System;
using Wire.Gmod;

namespace Wire.Source;

// c_fire_smoke.cpp / c_fire_smoke.h (client) of the Source SDK 2013: C_FireSmoke, the client class of _firesmoke (the effect of env_fire).
// The SDK class only does real work in Start(): Simulate, AddFlames, UpdateEffects, UpdateAnimation, UpdateFlames, UpdateScale, Update, FindClipPlane and
// SpawnSmoke are empty bodies there, and ShouldDraw returns true. Translated as they are.
// GAP: IMPLEMENT_CLIENTCLASS_DT( C_FireSmoke, DT_FireSmoke ), RecvProxy_Scale / RecvProxy_ScaleTime: no DT networking; Receive() runs the two proxies on
// the server entity's fields when they differ from the last received values.
// GAP: ParticleProp()->Create( name, PATTACH_ABSORIGIN ): no pcf system (IParticleProp), the call is recorded and returns null.
// GAP: C_EntityFlame (env_entity_flame, the same file) and the unused header classes C_FireSprite, C_FireFromAboveSprite, CFireOverlay: not used by any
// entity of the map and by no code of the SDK .cpp, not translated.

public class C_FireSmoke : IClientEntity
{
	public readonly CFireSmoke Server;
	public CBaseEntity ServerEntity => Server;
	public readonly IParticleProp m_ParticleProp = new();
	public IParticleProp ParticleProp() => m_ParticleProp;

	public object? m_hEffect;
	/// <summary>The name given to the last Create() (for the editor and tests): the particle system the SDK would have started.</summary>
	public string? m_EffectName;

	bool m_bFirstUpdate;

	// Client-side
	float m_flScaleRegister;
	float m_flScaleStart;
	float m_flScaleEnd;
	float m_flScaleTimeStart;
	float m_flScaleTimeEnd;
	public float m_flScale;
	public float m_flScaleTime;
	public float m_flStartScale;
	public int m_nFlags;
	public int m_nFlameModelIndex;
	public int m_nFlameFromAboveModelIndex;

	// last received values, for the recv proxies
	float m_flLastScale = float.NaN;
	float m_flLastScaleTime = float.NaN;

	//-----------------------------------------------------------------------------
	// Purpose: 
	//-----------------------------------------------------------------------------
	public C_FireSmoke( CFireSmoke server )
	{
		Server = server;
		m_flScaleRegister = 0;
		m_flScaleStart = 0;
		m_flScaleEnd = 0;
		m_flScaleTimeStart = 0;
		m_flScaleTimeEnd = 0;
		m_flScale = 0;
		m_flScaleTime = 0;
		m_flStartScale = 0;
		m_nFlags = 0;
		m_nFlameModelIndex = 0;
		m_nFlameFromAboveModelIndex = 0;
		m_hEffect = null;
		Receive( true );
	}

	/// <summary>Helper_GetTime(): gpGlobals->curtime on the client.</summary>
	float Helper_GetTime() => Server.curtime;

	/// <summary>RecvProxy_Scale</summary>
	void RecvProxy_Scale( float scale )
	{
		// C_FireSmoke *pFireSmoke = (C_FireSmoke *) pStruct;
		if ( scale != m_flScaleEnd )
		{
			m_flScaleStart = m_flScaleRegister;
			m_flScaleEnd = scale;
		}
		m_flScale = scale;
	}

	/// <summary>RecvProxy_ScaleTime</summary>
	void RecvProxy_ScaleTime( float time )
	{
		if ( time == -1.0f )
		{
			m_flScaleTimeStart = Helper_GetTime() - 1.0f;
			m_flScaleTimeEnd = m_flScaleTimeStart;
		}
		else
		{
			m_flScaleTimeStart = Helper_GetTime();
			m_flScaleTimeEnd = Helper_GetTime() + time;
		}
		m_flScaleTime = time;
	}

	/// <summary>The recv table: m_flStartScale, m_flScale (proxy), m_flScaleTime (proxy), m_nFlags, m_nFlameModelIndex, m_nFlameFromAboveModelIndex, then OnDataChanged.</summary>
	void Receive( bool created )
	{
		m_flStartScale = Server.m_flStartScale;
		if ( Server.m_flScale != m_flLastScale )
		{
			m_flLastScale = Server.m_flScale;
			RecvProxy_Scale( Server.m_flScale );
		}
		if ( Server.m_flScaleTime != m_flLastScaleTime )
		{
			m_flLastScaleTime = Server.m_flScaleTime;
			RecvProxy_ScaleTime( Server.m_flScaleTime );
		}
		m_nFlags = Server.m_nFlags;
		m_nFlameModelIndex = Server.m_nFlameModelIndex;
		m_nFlameFromAboveModelIndex = Server.m_nFlameFromAboveModelIndex;

		OnDataChanged( created ? 0 : 1 );
	}

	//-----------------------------------------------------------------------------
	// Purpose: 
	//-----------------------------------------------------------------------------
	void OnDataChanged( int updateType )
	{
		// DATA_UPDATE_CREATED = 0
		if ( updateType == 0 )
		{
			m_flScaleStart = m_flScaleRegister;
			Start();
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: 
	//-----------------------------------------------------------------------------
	void Start()
	{
		// (ParticleProp()->Create( ... ) of each size)
		int nSize = (int)Math.Floor( m_flStartScale / 36.0f );
		string pEffectName;
		bool smoke = (m_nFlags & fire_smoke_h.bitsFIRESMOKE_SMOKE) != 0;
		switch ( nSize )
		{
		case 0:
			pEffectName = smoke ? "env_fire_tiny_smoke" : "env_fire_tiny";
			break;
		case 1:
			pEffectName = smoke ? "env_fire_small_smoke" : "env_fire_small";
			break;
		case 2:
			pEffectName = smoke ? "env_fire_medium_smoke" : "env_fire_medium";
			break;
		default:
			pEffectName = smoke ? "env_fire_large_smoke" : "env_fire_large";
			break;
		}
		m_EffectName = pEffectName;
		m_hEffect = ParticleProp().Create( pEffectName, "PATTACH_ABSORIGIN" );
	}

	//-----------------------------------------------------------------------------
	// Purpose: 
	//-----------------------------------------------------------------------------
	public void ClientThink( float frametime )
	{
		if ( !Server.IsValid() )
			return;
		Receive( false );
	}

	public bool ShouldDraw() => true;

	//-----------------------------------------------------------------------------
	// Purpose: Empty in the SDK
	//-----------------------------------------------------------------------------
	void Simulate() { }
	void AddFlames() { }
	void UpdateEffects() { }
	void UpdateAnimation() { }
	void UpdateFlames() { }
	void UpdateScale() { }
	void Update() { }
	void FindClipPlane() { }
	void SpawnSmoke() { }

	//-----------------------------------------------------------------------------
	// Purpose: ~C_FireSmoke
	//-----------------------------------------------------------------------------
	public void Release()
	{
		// ParticleProp()->StopEmission( m_hEffect, false, false, true )
		ParticleProp().StopEmission( m_hEffect, false, false, true );
	}
}
