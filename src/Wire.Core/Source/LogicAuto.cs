using Wire.Gmod;

namespace Wire.Source;

// logicauto.cpp (Source SDK 2013 server)
// Purpose: Fires an output when the map spawns (or respawns if not set to
//			only fire once). It can be set to check a global state before firing.

public class CLogicAuto : CBaseEntity
{
	public const int SF_AUTO_FIREONCE = 0x01;
	public const int SF_AUTO_FIREONRELOAD = 0x02;

	// MapLoadType_t (globalvars_base.h)
	public enum MapLoadType_t { MapLoad_NewGame = 0, MapLoad_LoadGame, MapLoad_Transition, MapLoad_Background }

	/// <summary>gpGlobals->eLoadType: a fresh map load. GAP: no save games or level transitions, so always MapLoad_NewGame.</summary>
	public static MapLoadType_t eLoadType = MapLoadType_t.MapLoad_NewGame;

	/// <summary>g_pGameRules->IsMultiplayer(): GMod's gamerules (CMultiplayRules) answer true; InRoundRestart() is false (no rounds).</summary>
	public static bool IsMultiplayer = true;
	public static bool InRoundRestart = false;

	public override int ObjectCaps() => base.ObjectCaps() & ~FCAP_ACROSS_TRANSITION;

	// fired no matter why the map loaded
	COutputEvent m_OnMapSpawn = new();

	// fired for specified types of map loads
	COutputEvent m_OnNewGame = new();
	COutputEvent m_OnLoadGame = new();
	COutputEvent m_OnMapTransition = new();
	COutputEvent m_OnBackgroundMap = new();
	COutputEvent m_OnMultiNewMap = new();
	COutputEvent m_OnMultiNewRound = new();

	string? m_globalstate;

	static readonly datamap_t s_DataDesc = new( "CLogicAuto", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CLogicAuto>( fieldtype_t.FIELD_STRING, "globalstate", ( e, v ) => e.m_globalstate = v.StringT() ),

		// Outputs
		DataDesc.DEFINE_OUTPUT<CLogicAuto>( e => e.m_OnMapSpawn, "OnMapSpawn" ),
		DataDesc.DEFINE_OUTPUT<CLogicAuto>( e => e.m_OnNewGame, "OnNewGame" ),
		DataDesc.DEFINE_OUTPUT<CLogicAuto>( e => e.m_OnLoadGame, "OnLoadGame" ),
		DataDesc.DEFINE_OUTPUT<CLogicAuto>( e => e.m_OnMapTransition, "OnMapTransition" ),
		DataDesc.DEFINE_OUTPUT<CLogicAuto>( e => e.m_OnBackgroundMap, "OnBackgroundMap" ),
		DataDesc.DEFINE_OUTPUT<CLogicAuto>( e => e.m_OnMultiNewMap, "OnMultiNewMap" ),
		DataDesc.DEFINE_OUTPUT<CLogicAuto>( e => e.m_OnMultiNewRound, "OnMultiNewRound" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	/// <summary>Fire my outputs here if I fire on map reload</summary>
	public override void ActivateSrc()
	{
		base.ActivateSrc();
		SetNextThink( curtime + 0.2f );
	}

	/// <summary>GlobalEntity_GetState( m_globalstate ) == GLOBAL_ON. GAP: no env_global / globalstate.cpp on this map; a named state is never on.</summary>
	static bool GlobalEntity_IsOn( string globalstate ) => false;

	/// <summary>
	/// Called shortly after level spawn. Checks the global state and fires
	/// targets if the global state is set or if there is not global state to check.
	/// </summary>
	public override void ThinkSrc()
	{
		if ( m_globalstate == null || GlobalEntity_IsOn( m_globalstate ) )
		{
			if ( eLoadType == MapLoadType_t.MapLoad_Transition )
			{
				m_OnMapTransition.FireOutput( null, this );
			}
			else if ( eLoadType == MapLoadType_t.MapLoad_NewGame )
			{
				m_OnNewGame.FireOutput( null, this );
			}
			else if ( eLoadType == MapLoadType_t.MapLoad_LoadGame )
			{
				m_OnLoadGame.FireOutput( null, this );
			}
			else if ( eLoadType == MapLoadType_t.MapLoad_Background )
			{
				m_OnBackgroundMap.FireOutput( null, this );
			}

			m_OnMapSpawn.FireOutput( null, this );

			if ( IsMultiplayer )
			{
				// In multiplayer, fire the new map / round events.
				if ( InRoundRestart )
				{
					m_OnMultiNewRound.FireOutput( null, this );
				}
				else
				{
					m_OnMultiNewMap.FireOutput( null, this );
				}
			}

			if ( (m_spawnflags & SF_AUTO_FIREONCE) != 0 )
			{
				UTIL_Remove( this );
			}
		}
	}
}
