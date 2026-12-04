using System;
using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Source;

// util.cpp / util.h (Source SDK 2013 server): the entity creation factory. LINK_ENTITY_TO_CLASS is a static CEntityFactory<T> per .cpp that
// installs itself in the dictionary before main; C# has no such static initializer across files, so the lines stand here in one table, each
// with the file it is in. Only the classes translated so far are linked; any other class answers NULL ("Attempted to create unknown entity type").

/// <summary>IEntityFactory: makes an entity of one class.</summary>
public interface IEntityFactory
{
	CBaseEntity Create( string pClassName );
}

/// <summary>CEntityFactory&lt;T&gt;: LINK_ENTITY_TO_CLASS( mapClassName, DLLClassName ).</summary>
public sealed class CEntityFactory<T> : IEntityFactory where T : CBaseEntity, new()
{
	public CEntityFactory( string pClassName )
	{
		CEntityFactoryDictionary.EntityFactoryDictionary().InstallFactory( this, pClassName );
	}

	public CBaseEntity Create( string pClassName )
	{
		// _CreateEntityTemplate: new T, PostConstructor( pClassName ); the world's list is the edict list
		var pEnt = (T)GmodWorld.Current.Create( pClassName, () => new T() );
		pEnt.PostConstructor( pClassName );
		return pEnt;
	}
}

/// <summary>CEntityFactoryDictionary: the classname -> factory table (CUtlDict, case-insensitive like m_Factories( true, 0, 128 )).</summary>
public sealed class CEntityFactoryDictionary
{
	public readonly Dictionary<string, IEntityFactory> m_Factories = new( StringComparer.OrdinalIgnoreCase );

	static CEntityFactoryDictionary? s_EntityFactory;

	/// <summary>Singleton accessor</summary>
	public static CEntityFactoryDictionary EntityFactoryDictionary()
	{
		if ( s_EntityFactory == null )
		{
			s_EntityFactory = new CEntityFactoryDictionary();
			LinkEntitiesToClasses();
		}
		return s_EntityFactory;
	}

	/// <summary>Finds a new factory</summary>
	public IEntityFactory? FindFactory( string pClassName )
		=> m_Factories.TryGetValue( pClassName, out var f ) ? f : null;

	/// <summary>Install a new factory</summary>
	public void InstallFactory( IEntityFactory pFactory, string pClassName )
	{
		// Assert( FindFactory( pClassName ) == NULL ); (tier0 dbg.h: compiled out of a release build)
		m_Factories[pClassName] = pFactory;
	}

	/// <summary>Instantiate something using a factory</summary>
	public CBaseEntity? Create( string pClassName )
	{
		var pFactory = FindFactory( pClassName );
		if ( pFactory == null )
		{
			GmodWorld.Current.Wire.Log?.Invoke( $"Attempted to create unknown entity type {pClassName}!" );
			return null;
		}
		return pFactory.Create( pClassName );
	}

	public static bool CanCreateEntityClass( string pszClassname )
		=> EntityFactoryDictionary().FindFactory( pszClassname ) != null;

	/// <summary>The LINK_ENTITY_TO_CLASS lines of the translated .cpp files.</summary>
	static void LinkEntitiesToClasses()
	{
		// rope.cpp
		_ = new CEntityFactory<CRopeKeyframe>( "move_rope" );
		_ = new CEntityFactory<CRopeKeyframe>( "keyframe_rope" );
		// point_spotlight.cpp, spotlightend.cpp
		_ = new CEntityFactory<CPointSpotlight>( "point_spotlight" );
		_ = new CEntityFactory<CFire>( "env_fire" );
		_ = new CEntityFactory<CFireSmoke>( "_firesmoke" );
		_ = new CEntityFactory<CPlasma>( "_plasma" );
		_ = new CEntityFactory<CEnvFireSource>( "env_firesource" );
		_ = new CEntityFactory<CEnvFireSensor>( "env_firesensor" );
		_ = new CEntityFactory<CSpotlightEnd>( "spotlight_end" );
		// beam_shared.cpp
		_ = new CEntityFactory<CBeam>( "beam" );
		// props.cpp
		_ = new CEntityFactory<CDynamicProp>( "dynamic_prop" );
		_ = new CEntityFactory<CDynamicProp>( "prop_dynamic" );
		_ = new CEntityFactory<CDynamicProp>( "prop_dynamic_override" );
		// doors.cpp
		_ = new CEntityFactory<CBaseDoor>( "func_door" );
		_ = new CEntityFactory<CBaseDoor>( "func_water" );
		_ = new CEntityFactory<CRotDoor>( "func_door_rotating" );
		// buttons.cpp
		_ = new CEntityFactory<CBaseButton>( "func_button" );
		_ = new CEntityFactory<CRotButton>( "func_rot_button" );
		// func_movelinear.cpp
		_ = new CEntityFactory<CFuncMoveLinear>( "func_movelinear" );
		// bmodels.cpp
		_ = new CEntityFactory<CFuncRotating>( "func_rotating" );
		// modelentities.cpp
		_ = new CEntityFactory<CFuncBrush>( "func_brush" );
		// triggers.cpp
		_ = new CEntityFactory<CTriggerHurt>( "trigger_hurt" );
		_ = new CEntityFactory<CTriggerMultiple>( "trigger_multiple" );
		_ = new CEntityFactory<CTriggerOnce>( "trigger_once" );
		_ = new CEntityFactory<CTriggerTeleport>( "trigger_teleport" );
		_ = new CEntityFactory<CPointEntity>( "info_teleport_destination" );
		// hl2/hl2_triggers.cpp
		_ = new CEntityFactory<CTriggerPhysicsTrap>( "trigger_physics_trap" );
		// logicrelay.cpp
		_ = new CEntityFactory<CLogicRelay>( "logic_relay" );
		// logicauto.cpp
		_ = new CEntityFactory<CLogicAuto>( "logic_auto" );
		// logicentities.cpp
		_ = new CEntityFactory<CLogicCase>( "logic_case" );
		// sound.cpp
		_ = new CEntityFactory<CAmbientGeneric>( "ambient_generic" );
		// subs.cpp
		_ = new CEntityFactory<CNullEntity>( "info_null" );
		_ = new CEntityFactory<CBaseDMStart>( "info_player_deathmatch" );
		_ = new CEntityFactory<CPointEntity>( "info_player_start" );
		_ = new CEntityFactory<CPointEntity>( "info_landmark" );
		// WaterLODControl.cpp
		_ = new CEntityFactory<CWaterLODControl>( "water_lod_control" );
		// tesla.cpp
		_ = new CEntityFactory<CTesla>( "point_tesla" );
		// steamjet.cpp
		_ = new CEntityFactory<CSteamJet>( "env_steam" );
		_ = new CEntityFactory<CSteamJet>( "env_steamjet" ); // For support of legacy env_steamjet, which faced left instead of forward.
		// smokestack.cpp
		_ = new CEntityFactory<CSmokeStack>( "env_smokestack" );
		// particle_light.cpp
		_ = new CEntityFactory<CParticleLight>( "env_particlelight" );
		// func_occluder.cpp
		_ = new CEntityFactory<CFuncOccluder>( "func_occluder" );
		// func_ladder.cpp
		_ = new CEntityFactory<CFuncLadder>( "func_useableladder" );
		_ = new CEntityFactory<CInfoLadderDismount>( "info_ladder_dismount" );
		// particle_system.cpp
		_ = new CEntityFactory<CParticleSystem>( "info_particle_system" );
		// func_areaportalwindow.cpp
		_ = new CEntityFactory<CFuncAreaPortalWindow>( "func_areaportalwindow" );
		// beam_shared.cpp
		_ = new CEntityFactory<CInfoTarget>( "info_target" );
		// effects.cpp
		_ = new CEntityFactory<CPrecipitation>( "func_precipitation" );
	}
}
