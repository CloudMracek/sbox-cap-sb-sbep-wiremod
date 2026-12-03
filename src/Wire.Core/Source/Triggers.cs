using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using DamageInfo = Wire.Gmod.DamageInfo;

namespace Wire.Source;

// triggers.cpp / triggers.h (Source SDK 2013 server): spawn and use functions for editor-placed triggers.
// Translated: CBaseTrigger (trigger), CTriggerHurt (trigger_hurt), CTriggerMultiple (trigger_multiple), CTriggerOnce (trigger_once),
// CTriggerTeleport (trigger_teleport) and info_teleport_destination; CTriggerPhysicsTrap (trigger_physics_trap) is hl2/hl2_triggers.cpp's.
// Not translated (no instance on sb_caexian): trigger_remove, trigger_look, trigger_transition, trigger_changelevel, trigger_push,
// trigger_teleport_relative, trigger_togglesave, trigger_autosave, trigger_gravity, ai_change*, point_viewcontrol, trigger_cdaudio,
// trigger_proximity, trigger_wind, trigger_impact, trigger_playermovement, trigger_vphysics_motion, trigger_serverragdoll,
// trigger_apply_impulse, func_friction; filters.cpp (no filter entity on the map: the one filtername, gion_laser_filter, names nothing).
// GAP: the touch links are the shim's touch probe (Entity.ProbeTouch), one tick late after a trigger is re-enabled; showtriggers,
// DrawDebugTextOverlays and PointIsWithin (enginetrace->ClipRayToCollideable) have no counterpart.

/// <summary>CBaseFilter (filters.h): not translated, see above; FindEntityByName never yields one on this map.</summary>
public abstract class CBaseFilter : CBaseEntity
{
	public abstract bool PassesFilter( CBaseEntity pCaller, Entity pEntity );
}

public class CBaseTrigger : CBaseToggle
{
	// spawnflags (triggers.h)
	public const int SF_TRIGGER_ALLOW_CLIENTS = 0x01;                 // Players can fire this trigger
	public const int SF_TRIGGER_ALLOW_NPCS = 0x02;                    // NPCS can fire this trigger
	public const int SF_TRIGGER_ALLOW_PUSHABLES = 0x04;               // Pushables can fire this trigger
	public const int SF_TRIGGER_ALLOW_PHYSICS = 0x08;                 // Physics objects can fire this trigger
	public const int SF_TRIGGER_ONLY_PLAYER_ALLY_NPCS = 0x10;         // *if* NPCs can fire this trigger, this flag means only player allies do so
	public const int SF_TRIGGER_ONLY_CLIENTS_IN_VEHICLES = 0x20;      // *if* Players can fire this trigger, this flag means only players inside vehicles can
	public const int SF_TRIGGER_ALLOW_ALL = 0x40;                     // Everything can fire this trigger EXCEPT DEBRIS!
	public const int SF_TRIGGER_ONLY_CLIENTS_OUT_OF_VEHICLES = 0x200; // *if* Players can fire this trigger, this flag means only players outside vehicles can
	public const int SF_TRIG_PUSH_ONCE = 0x80;                        // trigger_push removes itself after firing once
	public const int SF_TRIG_PUSH_AFFECT_PLAYER_ON_LADDER = 0x100;    // if pushed object is player on a ladder, then this disengages them from the ladder (HL2only)
	public const int SF_TRIG_TOUCH_DEBRIS = 0x400;                    // Will touch physics debris objects
	public const int SF_TRIGGER_ONLY_NPCS_IN_VEHICLES = 0X800;        // *if* NPCs can fire this trigger, only NPCs in vehicles do so (respects player ally flag too)
	public const int SF_TRIGGER_DISALLOW_BOTS = 0x1000;               // Bots are not allowed to fire this trigger

	public const int MOVETYPE_VPHYSICS = 6;

	public bool m_bDisabled;
	public string? m_iFilterName;
	public CBaseFilter? m_hFilter;

	// Outputs
	protected COutputEvent m_OnStartTouch = new();
	protected COutputEvent m_OnStartTouchAll = new();
	protected COutputEvent m_OnEndTouch = new();
	protected COutputEvent m_OnEndTouchAll = new();
	protected COutputEvent m_OnTouching = new();
	protected COutputEvent m_OnNotTouching = new();

	// Entities currently being touched by this trigger
	protected List<Entity> m_hTouchingEntities = new();

	// Global Savedata for base trigger
	static readonly datamap_t s_DataDesc = new( "CBaseTrigger", ToggleDataDesc,
		// Keyfields
		DataDesc.DEFINE_KEYFIELD<CBaseTrigger>( fieldtype_t.FIELD_STRING, "filtername", ( e, v ) => e.m_iFilterName = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseTrigger>( fieldtype_t.FIELD_BOOLEAN, "StartDisabled", ( e, v ) => e.m_bDisabled = v.Bool() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CBaseTrigger>( fieldtype_t.FIELD_VOID, "Enable", ( e, d ) => e.InputEnable( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseTrigger>( fieldtype_t.FIELD_VOID, "Disable", ( e, d ) => e.InputDisable( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseTrigger>( fieldtype_t.FIELD_VOID, "DisableAndEndTouch", ( e, d ) => e.InputDisableAndEndTouch( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseTrigger>( fieldtype_t.FIELD_VOID, "Toggle", ( e, d ) => e.InputToggle( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseTrigger>( fieldtype_t.FIELD_VOID, "TouchTest", ( e, d ) => e.InputTouchTest( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseTrigger>( fieldtype_t.FIELD_VOID, "StartTouch", ( e, d ) => e.InputStartTouch( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseTrigger>( fieldtype_t.FIELD_VOID, "EndTouch", ( e, d ) => e.InputEndTouch( d ) ),

		// Outputs
		DataDesc.DEFINE_OUTPUT<CBaseTrigger>( e => e.m_OnStartTouch, "OnStartTouch" ),
		DataDesc.DEFINE_OUTPUT<CBaseTrigger>( e => e.m_OnStartTouchAll, "OnStartTouchAll" ),
		DataDesc.DEFINE_OUTPUT<CBaseTrigger>( e => e.m_OnEndTouch, "OnEndTouch" ),
		DataDesc.DEFINE_OUTPUT<CBaseTrigger>( e => e.m_OnEndTouchAll, "OnEndTouchAll" ),
		DataDesc.DEFINE_OUTPUT<CBaseTrigger>( e => e.m_OnTouching, "OnTouching" ),
		DataDesc.DEFINE_OUTPUT<CBaseTrigger>( e => e.m_OnNotTouching, "OnNotTouching" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;
	public static datamap_t TriggerDataDesc => s_DataDesc;

	// CBaseTrigger::CBaseTrigger(): AddEFlags( EFL_USE_PARTITION_WHEN_NOT_SOLID ) (spatial partition flag, no counterpart)

	/// <summary>Input handler to turn on this trigger.</summary>
	public virtual void InputEnable( inputdata_t inputdata ) => Enable();

	/// <summary>Input handler to turn off this trigger.</summary>
	public virtual void InputDisable( inputdata_t inputdata ) => Disable();

	/// <summary>Input handler to call EndTouch on all touching entities, and then turn off this trigger</summary>
	public virtual void InputDisableAndEndTouch( inputdata_t inputdata )
	{
		// EndTouch may delete an arbitrary number of entities from the touch list
		for ( int i = m_hTouchingEntities.Count - 1; i >= 0; i = m_hTouchingEntities.Count - 1 )
		{
			if ( m_hTouchingEntities[i] is { } h && h.IsValid() )
			{
				EndTouch( h );
				// Assert( i > m_hTouchingEntities.Count() - 1 );
			}
			else
			{
				m_hTouchingEntities.RemoveAt( i );
			}
		}

		Disable();
	}

	public virtual void InputTouchTest( inputdata_t inputdata ) => TouchTest();

	public override void SpawnSrc()
	{
		if ( HasSpawnFlags( SF_TRIGGER_ONLY_PLAYER_ALLY_NPCS ) || HasSpawnFlags( SF_TRIGGER_ONLY_NPCS_IN_VEHICLES ) )
		{
			// Automatically set this trigger to work with NPC's.
			AddSpawnFlags( SF_TRIGGER_ALLOW_NPCS );
		}

		if ( HasSpawnFlags( SF_TRIGGER_ONLY_CLIENTS_IN_VEHICLES ) )
		{
			AddSpawnFlags( SF_TRIGGER_ALLOW_CLIENTS );
		}

		if ( HasSpawnFlags( SF_TRIGGER_ONLY_CLIENTS_OUT_OF_VEHICLES ) )
		{
			AddSpawnFlags( SF_TRIGGER_ALLOW_CLIENTS );
		}

		base.SpawnSrc();
	}

	void AddSpawnFlags( int nFlags ) => m_spawnflags |= nFlags;

	/// <summary>Turns on this trigger.</summary>
	public void Enable()
	{
		m_bDisabled = false;

		// VPhysicsGetObject()->EnableCollisions( true ): no trigger vphysics object here

		if ( !IsSolidFlagSet( FSOLID_TRIGGER ) )
		{
			AddSolidFlags( FSOLID_TRIGGER );
			PhysicsTouchTriggers();
		}
	}

	public override void ActivateSrc()
	{
		// Get a handle to my filter entity if there is one
		if ( m_iFilterName != null )
		{
			m_hFilter = gEntList.FindEntityByName( null, m_iFilterName, null ) as CBaseFilter;
		}

		base.ActivateSrc();
	}

	/// <summary>Turns off this trigger.</summary>
	public void Disable()
	{
		m_bDisabled = true;

		// VPhysicsGetObject()->EnableCollisions( false ): no trigger vphysics object here

		if ( IsSolidFlagSet( FSOLID_TRIGGER ) )
		{
			RemoveSolidFlags( FSOLID_TRIGGER );
			PhysicsTouchTriggers();
		}
	}

	/// <summary>Tests to see if anything is touching this trigger.</summary>
	public void TouchTest()
	{
		// If the trigger is disabled don't test to see if anything is touching it.
		if ( !m_bDisabled )
		{
			if ( m_hTouchingEntities.Count != 0 )
			{
				m_OnTouching.FireOutput( this, this );
			}
			else
			{
				m_OnNotTouching.FireOutput( this, this );
			}
		}
	}

	public void InitTrigger()
	{
		SetSolidSrc( GetParent() != null ? SOLID_VPHYSICS : SOLID_BSP );
		AddSolidFlags( FSOLID_NOT_SOLID );
		if ( m_bDisabled )
		{
			RemoveSolidFlags( FSOLID_TRIGGER );
		}
		else
		{
			AddSolidFlags( FSOLID_TRIGGER );
		}

		SetMoveTypeSrc( MOVETYPE_NONE );
		SetModel( GetModelName() );    // set size and link into world
		// if ( showtriggers.GetInt() == 0 )
		{
			AddEffects( EF_NODRAW );
		}

		m_hTouchingEntities.Clear();

		if ( HasSpawnFlags( SF_TRIG_TOUCH_DEBRIS ) )
		{
			AddSolidFlags( FSOLID_TRIGGER_TOUCH_DEBRIS );
		}
	}

	/// <summary>FL_CLIENT / FL_NPC of GetFlags(), and the move type: from the shim for engine entities, the Source fields for map entities.</summary>
	static int OtherMoveType( Entity pOther ) => pOther is CBaseEntity be ? be.GetMoveTypeSrc() : pOther.GetMoveType();

	/// <summary>Returns true if this entity passes the filter criteria, false if not.</summary>
	public virtual bool PassesTriggerFilters( Entity pOther )
	{
		// First test spawn flag filters
		if ( HasSpawnFlags( SF_TRIGGER_ALLOW_ALL ) ||
			(HasSpawnFlags( SF_TRIGGER_ALLOW_CLIENTS ) && pOther.IsPlayer()) ||
			(HasSpawnFlags( SF_TRIGGER_ALLOW_NPCS ) && pOther.IsNPC()) ||
			(HasSpawnFlags( SF_TRIGGER_ALLOW_PUSHABLES ) && pOther is CBaseEntity pe && FClassnameIs( pe, "func_pushable" )) ||
			(HasSpawnFlags( SF_TRIGGER_ALLOW_PHYSICS ) && OtherMoveType( pOther ) == MOVETYPE_VPHYSICS)
			// #if defined( HL2_EPISODIC ) || defined( TF_DLL ): SF_TRIG_TOUCH_DEBRIS with the debris collision groups (not in GMod's server)
			)
		{
			if ( pOther.IsNPC() )
			{
				// GAP: CAI_BaseNPC::IsPlayerAlly / IsInAVehicle; the shim has no NPC relationships
				if ( HasSpawnFlags( SF_TRIGGER_ONLY_PLAYER_ALLY_NPCS ) )
				{
					return false;
				}

				if ( HasSpawnFlags( SF_TRIGGER_ONLY_NPCS_IN_VEHICLES ) )
				{
					return false;
				}
			}

			bool bOtherIsPlayer = pOther.IsPlayer();

			if ( bOtherIsPlayer )
			{
				if ( !pOther.Alive() )
					return false;

				if ( HasSpawnFlags( SF_TRIGGER_ONLY_CLIENTS_IN_VEHICLES ) )
				{
					if ( !pOther.InVehicle() )
						return false;

					// Make sure we're also not exiting the vehicle at the moment
					// GAP: IServerVehicle::IsPassengerExiting
				}

				if ( HasSpawnFlags( SF_TRIGGER_ONLY_CLIENTS_OUT_OF_VEHICLES ) )
				{
					if ( pOther.InVehicle() )
						return false;
				}

				if ( HasSpawnFlags( SF_TRIGGER_DISALLOW_BOTS ) )
				{
					// GAP: IsFakeClient; the shim does not tell bots apart
				}
			}

			var pFilter = m_hFilter;
			return (pFilter == null) ? true : pFilter.PassesFilter( this, pOther );
		}
		return false;
	}

	/// <summary>Called to simulate what happens when an entity touches the trigger.</summary>
	public virtual void InputStartTouch( inputdata_t inputdata )
	{
		//Pretend we just touched the trigger.
		if ( inputdata.pCaller != null ) StartTouch( inputdata.pCaller );
	}

	/// <summary>Called to simulate what happens when an entity leaves the trigger.</summary>
	public virtual void InputEndTouch( inputdata_t inputdata )
	{
		//And... pretend we left the trigger.
		if ( inputdata.pCaller != null ) EndTouch( inputdata.pCaller );
	}

	/// <summary>Called when an entity starts touching us.</summary>
	public override void StartTouch( Entity pOther )
	{
		if ( PassesTriggerFilters( pOther ) )
		{
			var hOther = pOther;
			bool bAdded = false;
			if ( !m_hTouchingEntities.Contains( hOther ) )
			{
				m_hTouchingEntities.Add( hOther );
				bAdded = true;
			}

			m_OnStartTouch.FireOutput( pOther, this );

			if ( bAdded && (m_hTouchingEntities.Count == 1) )
			{
				// First entity to touch us that passes our filters
				m_OnStartTouchAll.FireOutput( pOther, this );
				StartTouchAll();
			}
		}
	}

	public virtual void StartTouchAll() { }
	public virtual void EndTouchAll() { }

	/// <summary>Called when an entity stops touching us.</summary>
	public override void EndTouch( Entity pOther )
	{
		if ( IsTouching( pOther ) )
		{
			var hOther = pOther;
			m_hTouchingEntities.Remove( hOther );

			//FIXME: Without this, triggers fire their EndTouch outputs when they are disabled!
			//if ( !m_bDisabled )
			//{
			m_OnEndTouch.FireOutput( pOther, this );
			//}

			// If there are no more entities touching this trigger, fire the lost all touches
			// Loop through the touching entities backwards. Clean out old ones, and look for existing
			bool bFoundOtherTouchee = false;
			int iSize = m_hTouchingEntities.Count;
			for ( int i = iSize - 1; i >= 0; i-- )
			{
				var h = m_hTouchingEntities[i];

				if ( h == null || !h.IsValid() )
				{
					m_hTouchingEntities.RemoveAt( i );
				}
				else if ( h.IsPlayer() && !h.Alive() )
				{
					m_hTouchingEntities.RemoveAt( i );
				}
				else
				{
					bFoundOtherTouchee = true;
				}
			}

			//FIXME: Without this, triggers fire their EndTouch outputs when they are disabled!
			// Didn't find one?
			if ( !bFoundOtherTouchee /*&& !m_bDisabled*/ )
			{
				m_OnEndTouchAll.FireOutput( pOther, this );
				EndTouchAll();
			}
		}
	}

	/// <summary>Return true if the specified entity is touching us</summary>
	public virtual bool IsTouching( Entity pOther ) => m_hTouchingEntities.Contains( pOther );

	/// <summary>Return a pointer to the first entity of the specified type being touched by this trigger</summary>
	public Entity? GetTouchedEntityOfType( string sClassName )
	{
		int iCount = m_hTouchingEntities.Count;
		for ( int i = 0; i < iCount; i++ )
		{
			var pEntity = m_hTouchingEntities[i];
			if ( FStrEq( pEntity.GetClass(), sClassName ) )
				return pEntity;
		}

		return null;
	}

	/// <summary>Toggles this trigger between enabled and disabled.</summary>
	public virtual void InputToggle( inputdata_t inputdata )
	{
		if ( IsSolidFlagSet( FSOLID_TRIGGER ) )
		{
			RemoveSolidFlags( FSOLID_TRIGGER );
		}
		else
		{
			AddSolidFlags( FSOLID_TRIGGER );
		}

		PhysicsTouchTriggers();
	}
}

public class CTriggerHurt : CBaseTrigger
{
	// shareddefs.h
	public const int DMG_RADIATION = 1 << 18;

	public float m_flOriginalDamage; // Damage as specified by the level designer.
	public float m_flDamage;         // Damage per second.
	public float m_flDamageCap;      // Maximum damage per second.
	public float m_flLastDmgTime;    // Time that we last applied damage.
	public float m_flDmgResetTime;   // For forgiveness, the time to reset the counter that accumulates damage.
	public int m_bitsDamageInflict;  // DMG_ damage type that the door or tigger does
	public int m_damageModel;
	public bool m_bNoDmgForce;       // Should damage from this trigger impart force on what it's hurting

	public const int DAMAGEMODEL_NORMAL = 0, DAMAGEMODEL_DOUBLE_FORGIVENESS = 1;

	// Outputs
	public COutputEvent m_OnHurt = new();
	public COutputEvent m_OnHurtPlayer = new();

	public List<Entity> m_hurtEntities = new();

	public CTriggerHurt()
	{
		// This field came along after levels were built so the field defaults to 20 here in the constructor.
		m_flDamageCap = 20.0f;
	}

	static readonly datamap_t s_DataDesc = new( "CTriggerHurt", TriggerDataDesc,
		// Fields
		DataDesc.DEFINE_KEYFIELD<CTriggerHurt>( fieldtype_t.FIELD_FLOAT, "damage", ( e, v ) => e.m_flDamage = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CTriggerHurt>( fieldtype_t.FIELD_FLOAT, "damagecap", ( e, v ) => e.m_flDamageCap = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CTriggerHurt>( fieldtype_t.FIELD_INTEGER, "damagetype", ( e, v ) => e.m_bitsDamageInflict = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CTriggerHurt>( fieldtype_t.FIELD_INTEGER, "damagemodel", ( e, v ) => e.m_damageModel = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CTriggerHurt>( fieldtype_t.FIELD_BOOLEAN, "nodmgforce", ( e, v ) => e.m_bNoDmgForce = v.Bool() ),

		// Inputs
		DataDesc.DEFINE_INPUT<CTriggerHurt>( fieldtype_t.FIELD_FLOAT, "SetDamage", ( e, v ) => e.m_flDamage = v.Float() ),

		// Outputs
		DataDesc.DEFINE_OUTPUT<CTriggerHurt>( e => e.m_OnHurt, "OnHurt" ),
		DataDesc.DEFINE_OUTPUT<CTriggerHurt>( e => e.m_OnHurtPlayer, "OnHurtPlayer" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	/// <summary>Called when spawning, after keyvalues have been handled.</summary>
	public override void SpawnSrc()
	{
		base.SpawnSrc();

		InitTrigger();

		m_flOriginalDamage = m_flDamage;

		SetNextThink( TICK_NEVER_THINK );
		SetThink( null );
		if ( (m_bitsDamageInflict & DMG_RADIATION) != 0 )
		{
			SetThink( RadiationThink );
			SetNextThink( curtime + g_EventQueue.RandomFloat( 0.0f, 0.5f ) );
		}
	}

	/// <summary>
	/// Trigger hurt that causes radiation will do a radius check and set the player's geiger counter level according to distance from center of trigger.
	/// GAP: UTIL_FindClientInPVS and CBasePlayer::NotifyNearbyRadiationSource (the geiger counter) have no counterpart; the damage half runs.
	/// </summary>
	public void RadiationThink()
	{
		float dt = curtime - m_flLastDmgTime;
		if ( dt >= 0.5f )
		{
			HurtAllTouchers( dt );
		}

		SetNextThink( curtime + 0.25f );
	}

	/// <summary>When touched, a hurt trigger does m_flDamage points of damage each half-second.</summary>
	public bool HurtEntity( Entity pOther, float damage )
	{
		if ( (pOther is CBaseEntity be && be.m_takedamage == DAMAGE_NO) || !PassesTriggerFilters( pOther ) )
			return false;

		// If player is disconnected, we're probably in this routine via the
		//  PhysicsRemoveTouchedList() function to make sure all Untouch()'s are called for the
		//  player. Calling TakeDamage() in this case can get into the speaking criteria, which
		//  will then loop through the control points and the touched list again. We shouldn't
		//  need to hurt players that are disconnected, so skip all of this...
		bool bPlayerDisconnected = pOther.IsPlayer() && !pOther.IsValid();
		if ( bPlayerDisconnected )
			return false;

		if ( damage < 0 )
		{
			// pOther->TakeHealth( -damage, m_bitsDamageInflict ); GAP: the shim has no TakeHealth; no trigger_hurt on this map heals
			g_EventQueue.DevMsg( $"trigger_hurt {GetDebugName()}: TakeHealth( {-damage} ) not translated" );
		}
		else
		{
			// The damage position is the nearest point on the damaged entity
			// to the trigger's center. Not perfect, but better than nothing.
			var vecCenter = WorldSpaceCenter();
			var vecDamagePos = pOther is CBaseEntity bo ? NearestPointOf( bo, vecCenter ) : pOther.GetPos();

			var info = new DamageInfo { Damage = damage, Attacker = this, Inflictor = this, DamageType = m_bitsDamageInflict, Position = vecDamagePos };
			if ( !m_bNoDmgForce )
			{
				// GuessDamageForce( &info, ( vecDamagePos - vecCenter ), vecDamagePos ); GAP: the engine's damage call takes no force (Entity.TakeDamage)
			}
			else
			{
				info.Force = Vec3.Zero;
			}
			if ( pOther.Backing == null ) pOther.OnTakeDamage( info );
			else pOther.TakeDamage( info.Damage, this, this );
		}

		if ( pOther.IsPlayer() )
		{
			m_OnHurtPlayer.FireOutput( pOther, this );
		}
		else
		{
			m_OnHurt.FireOutput( pOther, this );
		}
		m_hurtEntities.Add( pOther );
		//NDebugOverlay::Box( pOther->GetAbsOrigin(), pOther->WorldAlignMins(), pOther->WorldAlignMaxs(), 255,0,0,0,0.5 );
		return true;
	}

	static Vec3 NearestPointOf( CBaseEntity e, Vec3 p ) { e.CalcNearestPoint( p, out var r ); return r; }

	public void HurtThink()
	{
		// if I hurt anyone, think again
		if ( HurtAllTouchers( 0.5f ) <= 0 )
		{
			SetThink( null );
		}
		else
		{
			SetNextThink( curtime + 0.5f );
		}
	}

	public override void EndTouch( Entity pOther )
	{
		if ( PassesTriggerFilters( pOther ) )
		{
			var hOther = pOther;

			// if this guy has never taken damage, hurt him now
			if ( !m_hurtEntities.Contains( hOther ) )
			{
				HurtEntity( pOther, m_flDamage * 0.5f );
			}
		}

		base.EndTouch( pOther );
	}

	const float TRIGGER_HURT_FORGIVE_TIME = 3.0f; // time in seconds

	/// <summary>
	/// called from RadiationThink() as well as HurtThink(). This function applies damage to any entities currently touching the trigger.
	/// Input: dt - time since last call. Output: int - number of entities actually hurt
	/// </summary>
	public int HurtAllTouchers( float dt )
	{
		int hurtCount = 0;
		// half second worth of damage
		float fldmg = m_flDamage * dt;
		m_flLastDmgTime = curtime;

		m_hurtEntities.Clear();

		// touchlink_t *root = ( touchlink_t * )GetDataObject( TOUCHLINK ): the shim's touch list
		foreach ( var pTouch in Touching.ToArray() )
		{
			if ( pTouch != null )
			{
				if ( HurtEntity( pTouch, fldmg ) )
				{
					hurtCount++;
				}
			}
		}

		if ( m_damageModel == DAMAGEMODEL_DOUBLE_FORGIVENESS )
		{
			if ( hurtCount == 0 )
			{
				if ( curtime > m_flDmgResetTime )
				{
					// Didn't hurt anyone. Reset the damage if it's time. (hence, the forgiveness)
					m_flDamage = m_flOriginalDamage;
				}
			}
			else
			{
				// Hurt someone! double the damage
				m_flDamage *= 2.0f;

				if ( m_flDamage > m_flDamageCap )
				{
					// Clamp
					m_flDamage = m_flDamageCap;
				}

				// Now, put the damage reset time into the future. The forgive time is how long the trigger
				// must go without harming anyone in order that its accumulated damage be reset to the amount
				// set by the level designer. This is a stop-gap for an exploit where players could hop through
				// slime and barely take any damage because the trigger would reset damage anytime there was no
				// one in the trigger when this function was called. (sjb)
				m_flDmgResetTime = curtime + TRIGGER_HURT_FORGIVE_TIME;
			}
		}

		return hurtCount;
	}

	public override void Touch( Entity pOther )
	{
		if ( m_pfnThink == null )
		{
			SetThink( HurtThink );
			SetNextThink( curtime );
		}
	}
}

// ##################################################################################
//	>> TriggerMultiple
// ##################################################################################
public class CTriggerMultiple : CBaseTrigger
{
	// Outputs
	public COutputEvent m_OnTrigger = new();

	static readonly datamap_t s_DataDesc = new( "CTriggerMultiple", TriggerDataDesc,
		// Outputs
		DataDesc.DEFINE_OUTPUT<CTriggerMultiple>( e => e.m_OnTrigger, "OnTrigger" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;
	public static datamap_t MultipleDataDesc => s_DataDesc;

	/// <summary>Called when spawning, after keyvalues have been handled.</summary>
	public override void SpawnSrc()
	{
		base.SpawnSrc();

		InitTrigger();

		if ( m_flWait == 0 )
		{
			m_flWait = 0.2f;
		}

		// ASSERTSZ(m_iHealth == 0, "trigger_multiple with health");
		SetTouch( MultiTouch );
	}

	/// <summary>Touch function. Activates the trigger.</summary>
	public void MultiTouch( Entity pOther )
	{
		if ( PassesTriggerFilters( pOther ) )
		{
			ActivateMultiTrigger( pOther );
		}
	}

	public void ActivateMultiTrigger( Entity pActivator )
	{
		if ( GetNextThink() > curtime )
			return;         // still waiting for reset time

		m_hActivator = pActivator;

		m_OnTrigger.FireOutput( m_hActivator, this );

		if ( m_flWait > 0 )
		{
			SetThink( MultiWaitOver );
			SetNextThink( curtime + m_flWait );
		}
		else
		{
			// we can't just remove (self) here, because this is a touch function
			// called while C code is looping through area links...
			SetTouch( null );
			SetNextThink( curtime + 0.1f );
			SetThink( SUB_Remove );
		}
	}

	/// <summary>The wait time has passed, so set back up for another activation</summary>
	public void MultiWaitOver() => SetThink( null );
}

// ##################################################################################
//	>> TriggerOnce
// ##################################################################################
public class CTriggerOnce : CTriggerMultiple
{
	public override void SpawnSrc()
	{
		base.SpawnSrc();

		m_flWait = -1;
	}
}

//-----------------------------------------------------------------------------
// Teleport trigger
//-----------------------------------------------------------------------------
public class CTriggerTeleport : CBaseTrigger
{
	public const int SF_TELEPORT_PRESERVE_ANGLES = 0x20; // Preserve angles even when a local landmark is not specified

	public string? m_iLandmark;

	static readonly datamap_t s_DataDesc = new( "CTriggerTeleport", TriggerDataDesc,
		DataDesc.DEFINE_KEYFIELD<CTriggerTeleport>( fieldtype_t.FIELD_STRING, "landmark", ( e, v ) => e.m_iLandmark = v.StringT() )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public override void SpawnSrc()
	{
		InitTrigger();
	}

	/// <summary>
	/// Teleports the entity that touched us to the location of our target, setting the toucher's angles to our target's angles if they are a player.
	/// If a landmark was specified, the toucher is offset from the target by their initial offset from the landmark and their angles are left alone.
	/// </summary>
	public override void Touch( Entity pOther )
	{
		CBaseEntity? pentTarget = null;

		if ( !PassesTriggerFilters( pOther ) )
		{
			return;
		}

		// The activator and caller are the same
		var pTarget = gEntList.FindEntityByName( pentTarget, m_target, null, pOther, pOther );
		if ( pTarget == null )
		{
			return;
		}

		//
		// If a landmark was specified, offset the player relative to the landmark.
		//
		Entity? pentLandmark = null;
		var vecLandmarkOffset = new Vec3( 0, 0, 0 );
		if ( m_iLandmark != null )
		{
			// The activator and caller are the same
			pentLandmark = gEntList.FindEntityByName( null, m_iLandmark, null, pOther, pOther );
			if ( pentLandmark != null )
			{
				vecLandmarkOffset = SourceMath.Sub( pOther.GetPos(), pentLandmark.GetPos() );
			}
		}

		// pOther->SetGroundEntity( NULL ); GAP: the S&box controller owns its ground state

		var tmp = pTarget.GetPos();

		if ( pentLandmark == null && pOther.IsPlayer() )
		{
			// make origin adjustments in case the teleportee is a player. (origin in center, not at feet)
			tmp = tmp with { Z = tmp.Z - pOther.OBBMins().Z };
		}

		//
		// Only modify the toucher's angles and zero their velocity if no landmark was specified.
		//
		Ang? pAngles = null;
		Vec3? pVelocity = null;

		if ( pentLandmark == null && !HasSpawnFlags( SF_TELEPORT_PRESERVE_ANGLES ) )
		{
			pAngles = pTarget.GetAngles();

			pVelocity = null;	//BUGBUG - This does not set the player's velocity to zero!!!
		}

		tmp = SourceMath.Add( tmp, vecLandmarkOffset );
		TeleportOther( pOther, tmp, pAngles, pVelocity );
	}

	/// <summary>pOther->Teleport( &amp;tmp, pAngles, pVelocity ): a map entity teleports itself; a player gets the angles as view angles
	/// (CBasePlayer::Teleport → SnapEyeAngles), anything else as its angles.</summary>
	static void TeleportOther( Entity pOther, Vec3 tmp, Ang? pAngles, Vec3? pVelocity )
	{
		if ( pOther is CBaseEntity be ) { be.Teleport( tmp, pAngles, pVelocity ); return; }
		pOther.SetPos( tmp );
		if ( pAngles is { } a )
		{
			if ( pOther.IsPlayer() ) pOther.SetEyeAngles( a );
			else pOther.SetAngles( a );
		}
		if ( pVelocity is { } v ) pOther.SetVelocity( v );
	}
}

// hl2/hl2_triggers.cpp
//-----------------------------------------------------------------------------
// Purpose: Physics trap
//-----------------------------------------------------------------------------
public class CTriggerPhysicsTrap : CTriggerMultiple
{
	public int m_nDissolveType;

	static readonly datamap_t s_DataDesc = new( "CTriggerPhysicsTrap", MultipleDataDesc,
		DataDesc.DEFINE_KEYFIELD<CTriggerPhysicsTrap>( fieldtype_t.FIELD_INTEGER, "dissolvetype", ( e, v ) => e.m_nDissolveType = v.Int() ),

		DataDesc.DEFINE_INPUTFUNC<CTriggerPhysicsTrap>( fieldtype_t.FIELD_VOID, "Enable", ( e, d ) => e.InputEnable( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CTriggerPhysicsTrap>( fieldtype_t.FIELD_VOID, "Disable", ( e, d ) => e.InputDisable( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CTriggerPhysicsTrap>( fieldtype_t.FIELD_VOID, "Toggle", ( e, d ) => e.InputToggle( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	//------------------------------------------------------------------------------
	// Inputs
	//------------------------------------------------------------------------------
	public override void InputToggle( inputdata_t inputdata )
	{
		if ( m_bDisabled )
		{
			InputEnable( inputdata );
		}
		else
		{
			InputDisable( inputdata );
		}
	}

	public override void InputEnable( inputdata_t inputdata )
	{
		if ( m_bDisabled )
		{
			Enable();
		}
	}

	public override void InputDisable( inputdata_t inputdata )
	{
		if ( !m_bDisabled )
		{
			Disable();
		}
	}

	//-----------------------------------------------------------------------------
	// Traps the entities
	//-----------------------------------------------------------------------------
	const int JOINTS_TO_CONSTRAIN = 1;

	public override void Touch( Entity pOther )
	{
		if ( !PassesTriggerFilters( pOther ) )
			return;

		// CBaseAnimating *pAnim = pOther->GetBaseAnimating(): the map's own entities here are brushes, not animating
		if ( pOther is CBaseEntity )
			return;

		// #ifdef HL2_DLL weapon_physcannon upgrade: GMod's server is not HL2_DLL's physcannon upgrade path

		// pAnim->Dissolve( NULL, gpGlobals->curtime, false, m_nDissolveType ); GAP: the engine layer dissolves (env_entity_dissolver)
		g_EventQueue.Dissolve( pOther, curtime, false, m_nDissolveType );
	}
}
