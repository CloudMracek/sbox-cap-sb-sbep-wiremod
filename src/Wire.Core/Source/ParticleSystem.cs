using System;
using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Source;

// particle_system.cpp / particle_system.h (server) and c_particle_system.cpp (client) of the Source SDK 2013: info_particle_system.
// GAP: DECLARE_SERVERCLASS / IMPLEMENT_SERVERCLASS_ST_NOBASE( DT_ParticleSystem ) / CNetworkVar and UpdateTransmitState (FL_EDICT_ALWAYS): no DT
// networking, the client class reads the server entity's fields (ReceiveTable, the same recv table properties).
// GAP: PrecacheParticleSystem / GetParticleSystemIndex / GetParticleSystemNameFromIndex (the engine's "ParticleSystems" string table of the
// precached .pcf files): ParticleSystemStringTable stands in for the table, the .pcf content itself is not loaded.
// GAP: ParticleProp()->Create( pszName, PATTACH_ABSORIGIN_FOLLOW ), AddControlPoint, CNewParticleEffect (SetControlPointParent, SkipToTime),
// ParticleProp()->StopEmission, OnParticleSystemUpdated: the engine's data driven particle system (particles.lib, .pcf operators) is not in S&box
// content here. C_ParticleSystem below keeps the original client logic and calls ParticleProp through the IParticleProp stand-in, whose
// Create returns null: "Particle system couldn't make %s" of the original (an AssertMsg1), nothing is simulated or drawn.
// GAP: GameRules()->AllowMapParticleEffect / AllowWeatherParticles: the base game rules allow both.
// The map's two effects are "[4]electric_beam" and "[8]magic_portal" (Garry's Mod pcf), neither is in the content addon.
// Checked 2026-12-04: the SDK 2013 has only src/public/particles/particles.h (src/particles/particles.cpp is a 404 on raw.githubusercontent.com, the operators live in
// the closed particles.lib) and no .pcf anywhere in our sources or the content holds "electric_beam" / "magic_portal", so there is nothing to translate 1:1 or to load.

/// <summary>Warning( ... ) / DevMsg of the engine: the world's log.</summary>
public static class SrcLog
{
	public static void Warning( string text ) => GmodWorld.CurrentOrNull?.Wire.Log?.Invoke( text );
}

public static class ParticleSystemStringTable
{
	static readonly List<string> s_Names = new();

	/// <summary>PrecacheParticleSystem( name )</summary>
	public static void PrecacheParticleSystem( string? name ) => GetParticleSystemIndex( name, true );

	/// <summary>GetParticleSystemIndex( name ): the index in the string table, -1 when it was not precached (add makes it precached).</summary>
	public static int GetParticleSystemIndex( string? name, bool add = false )
	{
		if ( string.IsNullOrEmpty( name ) )
			return -1;
		for ( int i = 0; i < s_Names.Count; i++ )
			if ( string.Equals( s_Names[i], name, StringComparison.OrdinalIgnoreCase ) )
				return i;
		if ( !add )
			return -1;
		s_Names.Add( name );
		return s_Names.Count - 1;
	}

	/// <summary>GetParticleSystemNameFromIndex( index )</summary>
	public static string? GetParticleSystemNameFromIndex( int i ) => i >= 0 && i < s_Names.Count ? s_Names[i] : null;
}

/// <summary>An entity that spawns and controls a particle system</summary>
public class CParticleSystem : CBaseEntity
{
	public const int kMAXCONTROLPOINTS = 63;	///< actually one less than the total number of cpoints since 0 is assumed to be me

	/// <summary>The entity appearing on / leaving the client (DATA_UPDATE_CREATED / the client entity's destructor).</summary>
	public static event Action<CParticleSystem>? OnNetworkCreated, OnNetworkRemoved;

	public bool m_bStartActive;
	public string? m_iszEffectName;

	public bool m_bActive;
	public int m_iEffectIndex;
	public float m_flStartTime;	// Time at which this effect was started.  This is used after restoring an active effect.

	public string?[] m_iszControlPointNames = new string?[kMAXCONTROLPOINTS];
	public CBaseEntity?[] m_hControlPointEnts = new CBaseEntity?[kMAXCONTROLPOINTS];
	public byte[] m_iControlPointParents = new byte[kMAXCONTROLPOINTS];
	public bool m_bWeatherEffect;

	static readonly datamap_t s_DataDesc = MakeDataDesc();

	static datamap_t MakeDataDesc()
	{
		var d = new List<typedescription_t>
		{
			DataDesc.DEFINE_KEYFIELD<CParticleSystem>( fieldtype_t.FIELD_BOOLEAN, "start_active", ( e, v ) => e.m_bStartActive = v.Bool() ),
			DataDesc.DEFINE_KEYFIELD<CParticleSystem>( fieldtype_t.FIELD_BOOLEAN, "flag_as_weather", ( e, v ) => e.m_bWeatherEffect = v.Bool() ),
			DataDesc.DEFINE_KEYFIELD<CParticleSystem>( fieldtype_t.FIELD_STRING, "effect_name", ( e, v ) => e.m_iszEffectName = v.StringT() ),
		};
		// DEFINE_KEYFIELD( m_iszControlPointNames[i], FIELD_STRING, "cpoint<i+1>" ), i = 0..62
		for ( int i = 0; i < kMAXCONTROLPOINTS; i++ )
		{
			int n = i;
			d.Add( DataDesc.DEFINE_KEYFIELD<CParticleSystem>( fieldtype_t.FIELD_STRING, "cpoint" + (n + 1), ( e, v ) => e.m_iszControlPointNames[n] = v.StringT() ) );
		}
		// DEFINE_KEYFIELD( m_iControlPointParents[i], FIELD_CHARACTER, "cpoint<i+1>_parent" ), i = 0..6
		for ( int i = 0; i < 7; i++ )
		{
			int n = i;
			d.Add( DataDesc.DEFINE_KEYFIELD<CParticleSystem>( fieldtype_t.FIELD_CHARACTER, "cpoint" + (n + 1) + "_parent", ( e, v ) => e.m_iControlPointParents[n] = (byte)v.Int() ) );
		}
		d.Add( DataDesc.DEFINE_INPUTFUNC<CParticleSystem>( fieldtype_t.FIELD_VOID, "Start", ( e, dd ) => e.InputStart( dd ) ) );
		d.Add( DataDesc.DEFINE_INPUTFUNC<CParticleSystem>( fieldtype_t.FIELD_VOID, "Stop", ( e, dd ) => e.InputStop( dd ) ) );
		return new datamap_t( "CParticleSystem", BaseDataDesc, d.ToArray() );
	}
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CParticleSystem()
	{
		m_bWeatherEffect = false;
	}

	//-----------------------------------------------------------------------------
	// Precache
	//-----------------------------------------------------------------------------
	public override void Precache()
	{
		string? pParticleSystemName = m_iszEffectName;
		if ( pParticleSystemName == null || pParticleSystemName.Length == 0 )
		{
			SrcLog.Warning( $"info_particle_system ({GetEntityName()}) has no particle system name specified!" );	// Warning( ... )
		}

		ParticleSystemStringTable.PrecacheParticleSystem( pParticleSystemName );
	}

	public override void SpawnSrc()
	{
		base.SpawnSrc();

		Precache();
		m_iEffectIndex = -1;

		OnNetworkCreated?.Invoke( this );	// FL_EDICT_ALWAYS: always transmitted to clients
	}

	public override void UpdateOnRemove()
	{
		OnNetworkRemoved?.Invoke( this );
		base.UpdateOnRemove();
	}

	public override void ActivateSrc()
	{
		base.ActivateSrc();

		// Find our particle effect index
		m_iEffectIndex = ParticleSystemStringTable.GetParticleSystemIndex( m_iszEffectName );

		if ( m_bStartActive )
		{
			m_bStartActive = false;
			StartParticleSystem();
		}
	}

	void StartParticleSystemThink()
	{
		StartParticleSystem();
	}

	public void StartParticleSystem()
	{
		if ( m_bActive == false )
		{
			m_flStartTime = curtime;
			m_bActive = true;

			// Setup our control points at this time (in case our targets weren't around at spawn time)
			ReadControlPointEnts();
		}
	}

	public void StopParticleSystem()
	{
		m_bActive = false;
	}

	void InputStart( inputdata_t inputdata )
	{
		StartParticleSystem();
	}

	void InputStop( inputdata_t inputdata )
	{
		StopParticleSystem();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Find each entity referred to by m_iszControlPointNames and
	// resolve it into the corresponding slot in m_hControlPointEnts
	//-----------------------------------------------------------------------------
	void ReadControlPointEnts()
	{
		for ( int i = 0; i < kMAXCONTROLPOINTS; ++i )
		{
			if ( m_iszControlPointNames[i] == null )
				continue;

			CBaseEntity? pPointEnt = gEntList.FindEntityGeneric( null, m_iszControlPointNames[i]!, this );
			if ( pPointEnt == null )
			{
				SrcLog.Warning( $"Particle system {GetEntityName()} could not find control point entity ({m_iszControlPointNames[i]})" );	// Warning( ... )
				continue;
			}

			m_hControlPointEnts[i] = pPointEnt;
		}
	}
}

/// <summary>ParticleProp() of the client entity: GAP, see the header.</summary>
public class IParticleProp
{
	/// <summary>The calls made on the stand-in, as the C++ text, in order.</summary>
	public readonly List<string> Calls = new();

	/// <summary>ParticleProp()->Create( pszName, PATTACH_ABSORIGIN_FOLLOW ): no pcf system, null.</summary>
	public object? Create( string pszName ) { Calls.Add( $"Create( \"{pszName}\", PATTACH_ABSORIGIN_FOLLOW )" ); return null; }

	/// <summary>ParticleProp()->Create( pszName, iAttachType ): no pcf system, null.</summary>
	public object? Create( string pszName, string iAttachType ) { Calls.Add( $"Create( \"{pszName}\", {iAttachType} )" ); return null; }

	/// <summary>ParticleProp()->StopEmission()</summary>
	public void StopEmission() => Calls.Add( "StopEmission()" );

	/// <summary>ParticleProp()->StopEmission( pEffect, bWakeOnStop, bDestroyAsleepSystems, bForceRemoveInstantly ): see C_FireSmoke::~C_FireSmoke.</summary>
	public void StopEmission( object? pEffect, bool bWakeOnStop, bool bDestroyAsleepSystems, bool bForceRemoveInstantly )
		=> Calls.Add( $"StopEmission( pEffect, {(bWakeOnStop ? "true" : "false")}, {(bDestroyAsleepSystems ? "true" : "false")}, {(bForceRemoveInstantly ? "true" : "false")} )" );
}

/// <summary>C_ParticleSystem: CParticleSystem on the client.</summary>
public class C_ParticleSystem : IClientEntity
{
	public readonly CParticleSystem Server;
	public CBaseEntity ServerEntity => Server;
	public readonly IParticleProp m_ParticleProp = new();
	public IParticleProp ParticleProp() => m_ParticleProp;

	const int kMAXCONTROLPOINTS = CParticleSystem.kMAXCONTROLPOINTS;

	int m_iEffectIndex;
	bool m_bActive;
	bool m_bOldActive;
	float m_flStartTime;	// Time at which the effect started
	readonly CBaseEntity?[] m_hControlPointEnts = new CBaseEntity?[kMAXCONTROLPOINTS];
	readonly byte[] m_iControlPointParents = new byte[kMAXCONTROLPOINTS];
	bool m_bWeatherEffect;

	float m_flNextClientThink = -1;	// SetNextClientThink: CLIENT_THINK_NEVER = -1 (the const is not a time)
	bool m_bCreated;

	public C_ParticleSystem( CParticleSystem server )
	{
		Server = server;
		m_bWeatherEffect = false;
	}

	/// <summary>The recv table: the networked properties copied from the server entity, then PreDataUpdate / PostDataUpdate around it.</summary>
	void ReceiveTable()
	{
		var updateType = m_bCreated ? 1 : 0;	// DATA_UPDATE_CREATED = 0, DATA_UPDATE_DATATABLE_CHANGED = 1
		PreDataUpdate( updateType );
		m_iEffectIndex = Server.m_iEffectIndex;
		m_bActive = Server.m_bActive;
		m_flStartTime = Server.m_flStartTime;
		Array.Copy( Server.m_hControlPointEnts, m_hControlPointEnts, kMAXCONTROLPOINTS );
		Array.Copy( Server.m_iControlPointParents, m_iControlPointParents, kMAXCONTROLPOINTS );
		m_bWeatherEffect = Server.m_bWeatherEffect;
		PostDataUpdate( updateType );
		m_bCreated = true;
	}

	void PreDataUpdate( int updateType )
	{
		m_bOldActive = m_bActive;
	}

	void PostDataUpdate( int updateType )
	{
		float curtime = Server.curtime;

		// Always restart if just created and updated
		// FIXME: Does this play fairly with PVS?
		if ( updateType == 0 )
		{
			if ( m_bActive )
			{
				// Delayed here so that we don't get invalid abs queries on level init with active particle systems
				m_flNextClientThink = curtime;	// SetNextClientThink( gpGlobals->curtime )
			}
		}
		else
		{
			if ( m_bOldActive != m_bActive )
			{
				if ( m_bActive )
				{
					// Delayed here so that we don't get invalid abs queries on level init with active particle systems
					m_flNextClientThink = curtime;
				}
				else
				{
					ParticleProp().StopEmission();
				}
			}
		}
	}

	/// <summary>Every client frame: the data table update, then the C_BaseEntity client think when its time is due.</summary>
	public void ClientThink( float frametime )
	{
		ReceiveTable();
		if ( m_flNextClientThink < 0 || Server.curtime < m_flNextClientThink )
			return;
		m_flNextClientThink = -1;	// the think runs once, then the entity must ask again
		ClientThink();
	}

	void ClientThink()
	{
		if ( m_bActive )
		{
			string? pszName = ParticleSystemStringTable.GetParticleSystemNameFromIndex( m_iEffectIndex );
			if ( pszName != null && pszName.Length > 0 )
			{
				// GameRules()->AllowMapParticleEffect( pszName ), AllowWeatherParticles(): the base rules allow both.

				object? pEffect = ParticleProp().Create( pszName );	// CNewParticleEffect *
				if ( pEffect != null )
				{
					// for each control point: ParticleProp()->AddControlPoint( pEffect, i + 1, pOnEntity, PATTACH_ABSORIGIN_FOLLOW ),
					// pEffect->SetControlPointParent( i+1, m_iControlPointParents[i] ), ParticleProp()->OnParticleSystemUpdated( pEffect, 0.0f ),
					// pEffect->SkipToTime( gpGlobals->curtime - m_flStartTime ): there is no CNewParticleEffect to call them on.
				}
			}
		}
	}

	public void Release() => m_ParticleProp.StopEmission();
}
