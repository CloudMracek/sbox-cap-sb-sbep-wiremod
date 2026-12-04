using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;

namespace Wire.Source;

// fire.cpp, fire.h, fire_smoke.cpp, fire_smoke.h, plasma.cpp, plasma.h (server) of the Source SDK 2013: env_fire, env_firesource, env_firesensor,
// _firesmoke and _plasma. The client class of _firesmoke (c_fire_smoke.cpp) is in FireSmokeClient.cs.
// GAP: DECLARE_SERVERCLASS / IMPLEMENT_SERVERCLASS_ST( DT_FireSmoke / DT_Plasma ), CNetworkVar and EFL_FORCE_CHECK_TRANSMIT / UpdateTransmitState
// (FL_EDICT_ALWAYS): no DT networking. The client class reads the server entity's fields; CBaseFire.Networked() stands for the first transmit
// (DATA_UPDATE_CREATED) and is called once the server has set the entity up (CFire.SpawnEffect), as the engine sends it after the server frame.
// GAP: ::partition->EnumerateElementsInSphere / UTIL_EntitiesInBox (the spatial partition, EFL_USE_PARTITION_WHEN_NOT_SOLID): the world's entity list is
// scanned instead; an entity counts when it is solid (or an env_fire, which has the partition flag) and its world bounds overlap the box.
// GAP: AddEFlags( EFL_USE_PARTITION_WHEN_NOT_SOLID ) is that flag (see above), the CFire constructor's line is a comment.
// GAP: UTIL_PrecacheOther( "_firesmoke" / "_plasma" ) creates, Precache()s and removes the entity: Precache of both only precaches models and
// sounds, which PrecacheModel / PrecacheScriptSound of the shim do not need, so the call is a no-op (UTIL_PrecacheOther below).
// GAP: PrecacheParticleSystem( "env_fire_*" ): the string table stands in, the .pcf files themselves are not loaded (see ParticleSystem.cs).
// GAP: NDebugOverlay / DrawDebugTextOverlays / DrawDebugGeometryOverlays / EntityText of CFire: no debug overlay in the shim, not translated.
// GAP: CBaseEntity::TakeDamage( CTakeDamageInfo( this, this, outputDamage, damageFlags ) ): CBaseEntity.TakeDamageSrc, or the engine call for an engine-backed
// entity (TakeDamageInfoFrom), which carries no Source damage type.
// GAP: env_firesource and env_firesensor: CEnvFireSource::Think / CEnvFireSensor::Think are never registered with SetThink in the SDK (no
// DEFINE_FUNCTION, no SetThink in Spawn / TurnOn), so a think only runs when the base class think is the one that is called: as in the SDK, they
// are plain methods the entity's SetNextThink does not reach. The map has neither entity.
// _plasma has no client class in the SDK 2013 (no c_plasma.cpp): the server entity is ported, nothing draws it.

public static class fire_h
{
	public const int SF_FIRE_INFINITE = 0x00000001;
	public const int SF_FIRE_SMOKELESS = 0x00000002;
	public const int SF_FIRE_START_ON = 0x00000004;
	public const int SF_FIRE_START_FULL = 0x00000008;
	public const int SF_FIRE_DONT_DROP = 0x00000010;
	public const int SF_FIRE_NO_GLOW = 0x00000020;
	public const int SF_FIRE_DIE_PERMANENT = 0x00000080;
	public const int SF_FIRE_VISIBLE_FROM_ABOVE = 0x00000100;

	/// <summary>MASK_FIRE_SOLID ( MASK_SOLID &amp; (~(CONTENTS_MONSTER|CONTENTS_GRATE)) ): MASK_SOLID 0x200400B without CONTENTS_MONSTER 0x2000000 and CONTENTS_GRATE 8.</summary>
	public const int MASK_FIRE_SOLID = 0x200400B & ~(0x2000000 | 0x8);
}

public enum fireType_e
{
	FIRE_NATURAL = 0,
	FIRE_PLASMA,
}

//==================================================
// CBaseFire
//==================================================

//NOTENOTE: Reserved for all descendants
public static class fire_smoke_h
{
	public const int bitsFIRE_NONE = 0x00000000;
	public const int bitsFIRE_ACTIVE = 0x00000001;

	//NOTENOTE: Mirrored in cl_dll/c_fire_smoke.cpp
	public const int bitsFIRESMOKE_SMOKE = 0x00000002;
	public const int bitsFIRESMOKE_SMOKE_COLLISION = 0x00000004;
	public const int bitsFIRESMOKE_GLOW = 0x00000008;
	public const int bitsFIRESMOKE_VISIBLE_FROM_ABOVE = 0x00000010;

	public const int bitsPLASMA_FREE = 0x00000002;
}

public class CBaseFire : CBaseEntity
{
	//DEFINE_FIELD( m_flStartScale ... m_nFlags ): save/restore only, no DataDesc entry is made for a DEFINE_FIELD
	internal static readonly datamap_t s_DataDescBaseFire = new( "CBaseFire", CBaseEntity.BaseDataDesc );
	public override datamap_t GetDataDescMap() => s_DataDescBaseFire;

	//Client-side
	public float m_flStartScale;
	public float m_flScale;
	public float m_flScaleTime;
	public int m_nFlags;

	public CBaseFire()
	{
		m_flStartScale = 0.0f;
		m_flScale = 0.0f;
		m_flScaleTime = 0.0f;
		m_nFlags = fire_smoke_h.bitsFIRE_NONE;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Take the current scale of the flame and move it towards a destination
	// Input  : size - destination size
	//			time - time to scale across
	//-----------------------------------------------------------------------------
	public virtual void Scale( float size, float time )
	{
		//Send to the client
		m_flScale = size;
		m_flScaleTime = time;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Overloaded Scale() function to set size
	// Input  : start - beginning sizek
	//			size - destination size
	//			time - time to scale across
	//-----------------------------------------------------------------------------
	public virtual void Scale( float start, float size, float time )
	{
		//Send to the client
		m_flStartScale = start;
		m_flScale = size;
		m_flScaleTime = time;
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : state -
	//-----------------------------------------------------------------------------
	public virtual void Enable( int state = 1 )
	{
		if ( state != 0 )
		{
			m_nFlags |= fire_smoke_h.bitsFIRE_ACTIVE;
		}
		else
		{
			m_nFlags &= ~fire_smoke_h.bitsFIRE_ACTIVE;
		}
	}
}

//==================================================
// CFireSmoke
//==================================================

public class CFireSmoke : CBaseFire
{
	/// <summary>The entity appearing on / leaving the client (DATA_UPDATE_CREATED / the client entity's destructor).</summary>
	public static event Action<CFireSmoke>? OnNetworkCreated, OnNetworkRemoved;

	static readonly datamap_t s_DataDesc = new( "CFireSmoke", s_DataDescBaseFire );
	public override datamap_t GetDataDescMap() => s_DataDesc;

	//Client-side
	public int m_nFlameModelIndex;
	public int m_nFlameFromAboveModelIndex;

	bool m_bNetworked;

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : *name -
	//-----------------------------------------------------------------------------
	public CFireSmoke()
	{
		//Client-side
		m_flScale = 0.0f;
		m_flScaleTime = 0.0f;
		m_nFlags = fire_smoke_h.bitsFIRE_NONE;

		//Server-side
		// AddEFlags( EFL_FORCE_CHECK_TRANSMIT ); GAP: no transmit rules
	}

	/// <summary>The first transmit to the client: the client entity is created from the fields as they are now.</summary>
	public void Networked()
	{
		if ( m_bNetworked )
			return;
		m_bNetworked = true;
		OnNetworkCreated?.Invoke( this );
	}

	public override void UpdateOnRemove()
	{
		if ( m_bNetworked )
		{
			m_bNetworked = false;
			OnNetworkRemoved?.Invoke( this );
		}
		base.UpdateOnRemove();
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	//-----------------------------------------------------------------------------
	public override void Precache()
	{
		base.Precache();
	}

	public override void SpawnSrc()
	{
		Precache();
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : state -
	//-----------------------------------------------------------------------------
	public void EnableSmoke( int state = 1 )
	{
		if ( state != 0 )
		{
			m_nFlags |= fire_smoke_h.bitsFIRESMOKE_SMOKE;
		}
		else
		{
			m_nFlags &= ~fire_smoke_h.bitsFIRESMOKE_SMOKE;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : state -
	//-----------------------------------------------------------------------------
	public void EnableGlow( int state = 1 )
	{
		if ( state != 0 )
		{
			m_nFlags |= fire_smoke_h.bitsFIRESMOKE_GLOW;
		}
		else
		{
			m_nFlags &= ~fire_smoke_h.bitsFIRESMOKE_GLOW;
		}
	}

	public void EnableVisibleFromAbove( int state = 1 )
	{
		if ( state != 0 )
		{
			m_nFlags |= fire_smoke_h.bitsFIRESMOKE_VISIBLE_FROM_ABOVE;
		}
		else
		{
			m_nFlags &= ~fire_smoke_h.bitsFIRESMOKE_VISIBLE_FROM_ABOVE;
		}
	}
}

//==================================================
// CPlasma
//==================================================

public class CPlasma : CBaseFire
{
	static readonly datamap_t s_DataDesc = new( "CPlasma", s_DataDescBaseFire );
	public override datamap_t GetDataDescMap() => s_DataDesc;

	//Client-side
	public int m_nPlasmaModelIndex;
	public int m_nPlasmaModelIndex2;
	public int m_nGlowModelIndex;

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : *name -
	//-----------------------------------------------------------------------------
	public CPlasma()
	{
		//Client-side
		m_flScale = 0.0f;
		m_flScaleTime = 0.0f;
		m_nFlags = fire_smoke_h.bitsFIRE_NONE;
		m_nPlasmaModelIndex = PrecacheModel( "sprites/plasma1.vmt" );
		m_nPlasmaModelIndex2 = PrecacheModel( "sprites/plasma1.vmt" );//<<TEMP>>
		m_nGlowModelIndex = PrecacheModel( "sprites/fire_floor.vmt" );
		//Server-side
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : state -
	//-----------------------------------------------------------------------------
	public void EnableSmoke( int state )
	{
		if ( state != 0 )
		{
			m_nFlags |= fire_smoke_h.bitsFIRESMOKE_SMOKE;
		}
		else
		{
			m_nFlags &= ~fire_smoke_h.bitsFIRESMOKE_SMOKE;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	//-----------------------------------------------------------------------------
	public override void Precache()
	{
		PrecacheModel( "sprites/plasma1.vmt" );
		PrecacheModel( "sprites/fire_floor.vmt" );
	}
}

//==================================================
// CFire
//==================================================

public class CFire : CBaseEntity
{
	const int DMG_BURN = 1 << 3, DMG_PLASMA = 1 << 24;	// shareddefs.h

	const float FIRE_HEIGHT = 256.0f;
	static float FIRE_SCALE_FROM_SIZE( float firesize ) => firesize * (1 / FIRE_HEIGHT);

	const float FIRE_MAX_GROUND_OFFSET = 24.0f;	//(2 feet)

	const float DEFAULT_ATTACK_TIME = 4.0f;
	const float DEFAULT_DECAY_TIME = 8.0f;

	// UNDONE: This shouldn't be constant but depend on specific fire
	const int FIRE_WIDTH = 128;
	static readonly Vec3 FIRE_MINS = new( -20, -20, 0 );	// Sould be FIRE_WIDTH in size
	static readonly Vec3 FIRE_MAXS = new( 20, 20, 20 );	// Sould be FIRE_WIDTH in size
	const double FIRE_SPREAD_DAMAGE_MULTIPLIER = 2.0;

	const float FIRE_MAX_HEAT_LEVEL = 64.0f;
	const float FIRE_NORMAL_ATTACK_TIME = 20.0f;
	const double FIRE_THINK_INTERVAL = 0.1;

	static readonly SrcConVar fire_maxabsorb = new( "fire_maxabsorb", "50" );
	static readonly SrcConVar fire_absorbrate = new( "fire_absorbrate", "3" );
	static readonly SrcConVar fire_extscale = new( "fire_extscale", "12" );
	static readonly SrcConVar fire_extabsorb = new( "fire_extabsorb", "5" );
	static readonly SrcConVar fire_heatscale = new( "fire_heatscale", "1.0" );
	static readonly SrcConVar fire_incomingheatscale = new( "fire_incomingheatscale", "0.1" );
	static readonly SrcConVar fire_dmgscale = new( "fire_dmgscale", "0.1" );
	static readonly SrcConVar fire_dmgbase = new( "fire_dmgbase", "1" );
	static readonly SrcConVar fire_growthrate = new( "fire_growthrate", "1.0" );
	static readonly SrcConVar fire_dmginterval = new( "fire_dmginterval", "1.0" );

	static readonly datamap_t s_DataDesc = new( "CFire", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CFire>( fieldtype_t.FIELD_INTEGER, "firetype", ( e, v ) => e.m_nFireType = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CFire>( fieldtype_t.FIELD_FLOAT, "firesize", ( e, v ) => e.m_flFireSize = v.Float() ),

		DataDesc.DEFINE_KEYFIELD<CFire>( fieldtype_t.FIELD_FLOAT, "ignitionpoint", ( e, v ) => e.m_flHeatLevel = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CFire>( fieldtype_t.FIELD_FLOAT, "damagescale", ( e, v ) => e.m_flDamageScale = v.Float() ),

		DataDesc.DEFINE_KEYFIELD<CFire>( fieldtype_t.FIELD_FLOAT, "fireattack", ( e, v ) => e.m_flAttackTime = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CFire>( fieldtype_t.FIELD_BOOLEAN, "StartDisabled", ( e, v ) => e.m_bStartDisabled = v.Bool() ),

		DataDesc.DEFINE_INPUTFUNC<CFire>( fieldtype_t.FIELD_VOID, "StartFire", ( e, d ) => e.InputStartFire( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFire>( fieldtype_t.FIELD_FLOAT, "Extinguish", ( e, d ) => e.InputExtinguish( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFire>( fieldtype_t.FIELD_FLOAT, "ExtinguishTemporary", ( e, d ) => e.InputExtinguishTemporary( d ) ),

		DataDesc.DEFINE_INPUTFUNC<CFire>( fieldtype_t.FIELD_VOID, "Enable", ( e, d ) => e.InputEnable( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFire>( fieldtype_t.FIELD_VOID, "Disable", ( e, d ) => e.InputDisable( d ) ),

		DataDesc.DEFINE_OUTPUT<CFire>( e => e.m_OnIgnited, "OnIgnited" ),
		DataDesc.DEFINE_OUTPUT<CFire>( e => e.m_OnExtinguished, "OnExtinguished" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	CBaseFire? m_hEffectHandle;
	CBaseEntity? m_hOwnerHandle;

	/// <summary>CHandle&lt;CBaseFire&gt; m_hEffect: null once the entity is removed.</summary>
	CBaseFire? m_hEffect
	{
		get => m_hEffectHandle is { } e && e.IsValid() ? e : null;
		set => m_hEffectHandle = value;
	}

	/// <summary>EHANDLE m_hOwner</summary>
	CBaseEntity? m_hOwner
	{
		get => m_hOwnerHandle is { } e && e.IsValid() ? e : null;
		set => m_hOwnerHandle = value;
	}

	int m_nFireType;

	float m_flFuel;
	float m_flDamageTime;
	float m_lastDamage;
	float m_flFireSize;	// size of the fire in world units

	float m_flHeatLevel;	// Used as a "health" for the fire.  > 0 means the fire is burning
	float m_flHeatAbsorb;	// This much heat must be "absorbed" before it gets transferred to the flame size
	float m_flDamageScale;

	float m_flMaxHeat;
	float m_flLastHeatLevel;

	//NOTENOTE: Lifetime is an expression of the sum total of these amounts plus the global time when started
	float m_flAttackTime;	//Amount of time to scale up

	bool m_bEnabled;
	bool m_bStartDisabled;
	bool m_bDidActivate;

	public COutputEvent m_OnIgnited = new();
	public COutputEvent m_OnExtinguished = new();

	//==================================================
	// CFire
	//==================================================

	public CFire()
	{
		m_flFuel = 0.0f;
		m_flAttackTime = 0.0f;
		m_flDamageTime = 0.0f;
		m_lastDamage = 0;
		m_nFireType = (int)fireType_e.FIRE_NATURAL;

		//Spreading
		m_flHeatAbsorb = 8.0f;
		m_flHeatLevel = 0;

		// Must be in the constructor!
		// AddEFlags( EFL_USE_PARTITION_WHEN_NOT_SOLID ); GAP: see the header, UTIL_EntitiesInBox takes env_fire as in the partition
	}

	//-----------------------------------------------------------------------------
	// UpdateOnRemove
	//-----------------------------------------------------------------------------
	public override void UpdateOnRemove()
	{
		//Stop any looping sounds that might be playing
		StopSoundSrc( "Fire.Plasma" );

		DestroyEffect();

		// Chain at end to mimic destructor unwind order
		base.UpdateOnRemove();
	}

	/// <summary>UTIL_PrecacheOther( className ): see the header.</summary>
	static void UTIL_PrecacheOther( string className ) { }

	//-----------------------------------------------------------------------------
	// Purpose:
	//-----------------------------------------------------------------------------
	public override void Precache()
	{
		if ( m_nFireType == (int)fireType_e.FIRE_NATURAL )
		{
			UTIL_PrecacheOther( "_firesmoke" );

			if ( (m_spawnflags & fire_h.SF_FIRE_SMOKELESS) != 0 )
			{
				ParticleSystemStringTable.PrecacheParticleSystem( "env_fire_tiny" );
				ParticleSystemStringTable.PrecacheParticleSystem( "env_fire_small" );
				ParticleSystemStringTable.PrecacheParticleSystem( "env_fire_medium" );
				ParticleSystemStringTable.PrecacheParticleSystem( "env_fire_large" );
			}
			else
			{
				ParticleSystemStringTable.PrecacheParticleSystem( "env_fire_tiny_smoke" );
				ParticleSystemStringTable.PrecacheParticleSystem( "env_fire_small_smoke" );
				ParticleSystemStringTable.PrecacheParticleSystem( "env_fire_medium_smoke" );
				ParticleSystemStringTable.PrecacheParticleSystem( "env_fire_large_smoke" );
			}
		}

		if ( m_nFireType == (int)fireType_e.FIRE_PLASMA )
		{
			UTIL_PrecacheOther( "_plasma" );
		}

		PrecacheScriptSound( "Fire.Plasma" );
	}

	//------------------------------------------------------------------------------
	// Purpose : Input handler for starting the fire.
	//------------------------------------------------------------------------------
	void InputStartFire( inputdata_t inputdata )
	{
		if ( !m_bEnabled )
			return;

		StartFire();
	}

	void InputEnable( inputdata_t inputdata )
	{
		m_bEnabled = true;
	}

	void InputDisable( inputdata_t inputdata )
	{
		Disable();
	}

	void Disable()
	{
		m_bEnabled = false;
		if ( IsBurning() )
		{
			GoOut();
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : &inputdata -
	//-----------------------------------------------------------------------------
	void InputExtinguish( inputdata_t inputdata )
	{
		m_spawnflags &= ~fire_h.SF_FIRE_INFINITE;
		GoOutInSeconds( inputdata.value.Float() );
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : &inputdata -
	//-----------------------------------------------------------------------------
	void InputExtinguishTemporary( inputdata_t inputdata )
	{
		GoOutInSeconds( inputdata.value.Float() );
	}

	//-----------------------------------------------------------------------------
	// Purpose: Starts burning.
	//-----------------------------------------------------------------------------
	void StartFire()
	{
		if ( m_hEffect != null )
			return;

		// Trace down and start a fire there. Nothing fancy yet.
		Vec3 vFirePos;
		if ( (m_spawnflags & fire_h.SF_FIRE_DONT_DROP) != 0 )
		{
			vFirePos = GetAbsOrigin();
		}
		else
		{
			var tr = FireSystem.UTIL_TraceLine( GetAbsOrigin(), GetAbsOrigin() - new Vec3( 0, 0, 1024 ), fire_h.MASK_FIRE_SOLID, this );
			vFirePos = tr.HitPos;
		}

		int spawnflags = m_spawnflags;
		m_spawnflags |= fire_h.SF_FIRE_START_ON;
		Init( vFirePos, m_flFireSize, m_flAttackTime, m_iHealth, m_spawnflags, (fireType_e)m_nFireType );
		Start();
		m_spawnflags = spawnflags;
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	//-----------------------------------------------------------------------------
	public override void SpawnSrc()
	{
		base.SpawnSrc();

		Precache();

		m_takedamage = DAMAGE_NO;

		SetSolidSrc( SOLID_NONE );
		AddEffects( EF_NODRAW );
		SetToOutSize();

		// set up the ignition point
		m_flHeatAbsorb = (float)(m_flHeatLevel * 0.05);
		m_flHeatLevel = 0;
		Init( GetAbsOrigin(), m_flFireSize, m_flAttackTime, m_flFuel, m_spawnflags, (fireType_e)m_nFireType );

		if ( m_bStartDisabled )
		{
			Disable();
		}
		else
		{
			m_bEnabled = true;
		}
	}

	// UpdateTransmitState(): SetTransmitState( FL_EDICT_ALWAYS ); GAP: no transmit rules

	//-----------------------------------------------------------------------------
	// Purpose:
	//-----------------------------------------------------------------------------
	public override void ActivateSrc()
	{
		base.ActivateSrc();

		//See if we should start active
		if ( !m_bDidActivate && (m_spawnflags & fire_h.SF_FIRE_START_ON) != 0 )
		{
			m_flHeatLevel = m_flMaxHeat;

			StartFire();
		}

		m_bDidActivate = true;
	}

	void SetToOutSize()
	{
		m_vecMins = new Vec3( -8, -8, 0 );	// UTIL_SetSize( this, Vector(-8,-8,0), Vector(8,8,8) )
		m_vecMaxs = new Vec3( 8, 8, 8 );
	}

	public float GetHeatLevel() => m_flHeatLevel;

	public void SetOwner( CBaseEntity? hOwner ) { m_hOwner = hOwner; }

	//-----------------------------------------------------------------------------
	// Purpose:
	//-----------------------------------------------------------------------------
	void SpawnEffect( fireType_e type, float scale )
	{
		CBaseFire? pEffect = null;
		switch ( type )
		{
		default:
		case fireType_e.FIRE_NATURAL:
			{
				var fireSmoke = (CFireSmoke)MapEntitiesSrc.CreateEntityByName( "_firesmoke" )!;
				fireSmoke.EnableSmoke( (m_spawnflags & fire_h.SF_FIRE_SMOKELESS) == 0 ? 1 : 0 );
				fireSmoke.EnableGlow( (m_spawnflags & fire_h.SF_FIRE_NO_GLOW) == 0 ? 1 : 0 );
				fireSmoke.EnableVisibleFromAbove( (m_spawnflags & fire_h.SF_FIRE_VISIBLE_FROM_ABOVE) != 0 ? 1 : 0 );

				pEffect = fireSmoke;
				m_nFireType = (int)fireType_e.FIRE_NATURAL;
				m_takedamage = DAMAGE_YES;
			}
			break;

		case fireType_e.FIRE_PLASMA:
			{
				var plasma = (CPlasma)MapEntitiesSrc.CreateEntityByName( "_plasma" )!;
				plasma.EnableSmoke( 1 );

				pEffect = plasma;
				m_nFireType = (int)fireType_e.FIRE_PLASMA;
				m_takedamage = DAMAGE_YES;

				// Start burn sound
				EmitSoundSrc( "Fire.Plasma" );
			}
			break;
		}

		pEffect.UTIL_SetOrigin( GetAbsOrigin() );
		pEffect.SpawnSrc();
		pEffect.SetParent( this );
		pEffect.Scale( m_flFireSize, m_flFireSize, 0 );
		//Start it going
		pEffect.Enable( (m_spawnflags & fire_h.SF_FIRE_START_ON) != 0 ? 1 : 0 );
		m_hEffect = pEffect;
		(pEffect as CFireSmoke)?.Networked();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Spawn and initialize the fire
	// Input  : &position - where the fire resides
	//			lifetime -
	//-----------------------------------------------------------------------------
	public void Init( Vec3 position, float scale, float attackTime, float fuel, int flags, fireType_e fireType )
	{
		m_flAttackTime = attackTime;

		m_spawnflags = flags;
		m_nFireType = (int)fireType;

		if ( (flags & fire_h.SF_FIRE_INFINITE) != 0 )
		{
			fuel = 0;
		}
		m_flFuel = fuel;
		if ( m_flFuel != 0 )
		{
			m_spawnflags |= fire_h.SF_FIRE_DIE_PERMANENT;
		}

		Vec3 localOrigin = position;
		if ( (GetParent() as CBaseEntity) is { } pMoveParent )
		{
			// EntityMatrix parentMatrix; parentMatrix.InitFromEntity( GetMoveParent() ); parentMatrix.WorldToLocal( position )
			localOrigin = pMoveParent.WorldToLocal( position );
		}
		UTIL_SetOrigin( localOrigin );

		SetSolidSrc( SOLID_NONE );
		m_flFireSize = scale;
		m_flMaxHeat = FIRE_MAX_HEAT_LEVEL * FIRE_SCALE_FROM_SIZE( scale );
		//See if we should start on
		if ( (m_spawnflags & fire_h.SF_FIRE_START_FULL) != 0 )
		{
			m_flHeatLevel = m_flMaxHeat;
		}
		m_flLastHeatLevel = 0;
	}

	public void Start()
	{
		float boxWidth = (m_flFireSize * (FIRE_WIDTH / FIRE_HEIGHT)) * 0.5f;
		m_vecMins = new Vec3( -boxWidth, -boxWidth, 0 );	// UTIL_SetSize( this, Vector(-boxWidth,-boxWidth,0),Vector(boxWidth,boxWidth,m_flFireSize) )
		m_vecMaxs = new Vec3( boxWidth, boxWidth, m_flFireSize );

		//Spawn the client-side effect
		SpawnEffect( (fireType_e)m_nFireType, FIRE_SCALE_FROM_SIZE( m_flFireSize ) );
		m_OnIgnited.FireOutput( this, this );
		SetThink( BurnThink );
		m_flDamageTime = 0;
		// think right now
		BurnThink();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Determines whether or not the fire is still active
	// Output : Returns true on success, false on failure.
	//-----------------------------------------------------------------------------
	public bool IsBurning()
	{
		if ( m_flHeatLevel > 0 )
			return true;

		return false;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Get the damage box of the fire
	//-----------------------------------------------------------------------------
	public bool GetFireDimensions( out Vec3 pFireMins, out Vec3 pFireMaxs )
	{
		if ( m_flHeatLevel <= 0 )
		{
			pFireMins = new Vec3( 0, 0, 0 );	// Init()
			pFireMaxs = new Vec3( 0, 0, 0 );
			return false;
		}

		float scale = m_flHeatLevel / m_flMaxHeat;
		float damageRadius = (float)(scale * m_flFireSize * FIRE_WIDTH / FIRE_HEIGHT * 0.5);

		damageRadius *= (float)FIRE_SPREAD_DAMAGE_MULTIPLIER; //FIXME: Trying slightly larger radius for burning

		if ( damageRadius < 16 )
		{
			damageRadius = 16;
		}

		pFireMins = new Vec3( -damageRadius, -damageRadius, 0 );
		pFireMaxs = new Vec3( damageRadius, damageRadius, m_flFireSize * scale );

		return true;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Update the fire and its children
	//-----------------------------------------------------------------------------
	void Update( float simTime )
	{
		if ( m_flFuel != 0 )
		{
			m_flFuel -= simTime;
			if ( m_flFuel <= 0 )
			{
				GoOutInSeconds( 1 );
				return;
			}
		}

		float strength = m_flHeatLevel / FIRE_MAX_HEAT_LEVEL;
		if ( m_flHeatLevel != m_flLastHeatLevel )
		{
			m_flLastHeatLevel = m_flHeatLevel;
			// Make the effect the appropriate size given the heat level
			m_hEffect!.Scale( strength, 0.5f );
		}
		// add heat to myself (grow)
		float addedHeat = (m_flAttackTime > 0) ? m_flMaxHeat / m_flAttackTime : m_flMaxHeat;
		addedHeat *= simTime * fire_growthrate.GetFloat();
		AddHeat( addedHeat, true );

		// add heat to nearby fires
		float outputHeat = strength * m_flHeatLevel;

		Vec3 fireMins;
		Vec3 fireMaxs;
		Vec3 fireEntityDamageMins = default;
		Vec3 fireEntityDamageMaxs = default;

		GetFireDimensions( out fireMins, out fireMaxs );

		if ( FIRE_SPREAD_DAMAGE_MULTIPLIER != 1.0 ) // if set to 1.0, optimizer will remove this code
		{
			fireEntityDamageMins = fireMins / FIRE_SPREAD_DAMAGE_MULTIPLIER;
			fireEntityDamageMaxs = fireMaxs / FIRE_SPREAD_DAMAGE_MULTIPLIER;
		}

		//NDebugOverlay::Box( GetAbsOrigin(), fireMins, fireMaxs, 255, 255, 255, 0, fire_dmginterval.GetFloat() );
		fireMins += GetAbsOrigin();
		fireMaxs += GetAbsOrigin();

		if ( FIRE_SPREAD_DAMAGE_MULTIPLIER != 1.0 )
		{
			fireEntityDamageMins += GetAbsOrigin();
			fireEntityDamageMaxs += GetAbsOrigin();
		}

		var pNearby = new Entity?[256];
		var pFires = new CFire?[16];
		int nearbyCount = FireSystem.UTIL_EntitiesInBox( pNearby, pNearby.Length, fireMins, fireMaxs, 0 );
		int fireCount = 0;
		int i;

		// is it time to do damage?
		bool damage = false;
		int outputDamage = 0;
		if ( m_flDamageTime <= curtime )
		{
			m_flDamageTime = curtime + fire_dmginterval.GetFloat();
			outputDamage = (int)((fire_dmgbase.GetFloat() + outputHeat * fire_dmgscale.GetFloat() * m_flDamageScale) * fire_dmginterval.GetFloat());
			if ( outputDamage != 0 )
			{
				damage = true;
			}
		}
		int damageFlags = (m_nFireType == (int)fireType_e.FIRE_NATURAL) ? DMG_BURN : DMG_PLASMA;
		for ( i = 0; i < nearbyCount; i++ )
		{
			Entity pOther = pNearby[i]!;

			if ( pOther == this )
			{
				continue;
			}
			else if ( pOther is CBaseEntity pOtherBase && FClassnameIs( pOtherBase, "env_fire" ) )
			{
				if ( fireCount < pFires.Length )
				{
					pFires[fireCount] = (CFire)pOther;
					fireCount++;
				}
				continue;
			}
			else if ( pOther is CBaseEntity pOtherDmg && pOtherDmg.m_takedamage == DAMAGE_NO )
			{
				pNearby[i] = null;
			}
			else if ( damage )
			{
				bool bDoDamage;

				if ( FIRE_SPREAD_DAMAGE_MULTIPLIER != 1.0 && !pOther.IsPlayer() ) // if set to 1.0, optimizer will remove this code
				{
					var (otherMins, otherMaxs) = FireSystem.WorldSpaceAABB( pOther );
					bDoDamage = FireSystem.IsBoxIntersectingBox( otherMins, otherMaxs,
													  fireEntityDamageMins, fireEntityDamageMaxs );
				}
				else
					bDoDamage = true;

				if ( bDoDamage )
				{
					// Make sure can actually see entity (don't damage through walls)
					var tr = FireSystem.UTIL_TraceLine( this.WorldSpaceCenter(), FireSystem.WorldSpaceCenter( pOther ), fire_h.MASK_FIRE_SOLID, pOther );

					if ( tr.Fraction == 1.0 && !tr.StartSolid )
					{
						// pOther->TakeDamage( CTakeDamageInfo( this, this, outputDamage, damageFlags ) )
						TakeDamageInfoFrom( pOther, outputDamage, damageFlags );
					}
				}
			}
		}

		outputHeat *= fire_heatscale.GetFloat() * simTime;

		if ( fireCount > 0 )
		{
			outputHeat /= fireCount;
			for ( i = 0; i < fireCount; i++ )
			{
				pFires[i]!.AddHeat( outputHeat, false );
			}
		}
	}

	// Destroy any effect I have
	void DestroyEffect()
	{
		CBaseFire? pEffect = m_hEffect;
		if ( pEffect != null )
		{
			//disable the graphics and remove the entity
			pEffect.Enable( 0 );
			UTIL_Remove( pEffect );
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Think
	//-----------------------------------------------------------------------------
	void BurnThink()
	{
		SetNextThink( curtime + (float)FIRE_THINK_INTERVAL );

		Update( (float)FIRE_THINK_INTERVAL );
	}

	void GoOutThink()
	{
		GoOut();
	}

	void GoOutInSeconds( float seconds )
	{
		Scale( 0.0f, seconds );

		SetThink( GoOutThink );
		SetNextThink( curtime + seconds );
	}

	//------------------------------------------------------------------------------
	// Purpose : Blasts of significant size blow out fires that take damage
	// Input   :
	// Output  :
	//------------------------------------------------------------------------------
	public override int OnTakeDamageSrc( Wire.Gmod.DamageInfo info )
	{
		return 0;
	}

	public void AddHeat( float heat, bool selfHeat = false )
	{
		if ( m_bEnabled )
		{
			if ( !selfHeat )
			{
				if ( IsBurning() )
				{
					// scale back the incoming heat from surrounding fires
					// if I've already ignited
					heat *= fire_incomingheatscale.GetFloat();
				}
			}
			m_lastDamage = (float)(curtime + 0.5);
			bool start = m_flHeatLevel <= 0 ? true : false;
			if ( m_flHeatAbsorb > 0 )
			{
				float absorbDamage = heat * fire_absorbrate.GetFloat();
				if ( absorbDamage > m_flHeatAbsorb )
				{
					heat -= m_flHeatAbsorb / fire_absorbrate.GetFloat();
					m_flHeatAbsorb = 0;
				}
				else
				{
					m_flHeatAbsorb -= absorbDamage;
					heat = 0;
				}
			}

			m_flHeatLevel += heat;
			if ( start && m_flHeatLevel > 0 && m_hEffect == null )
			{
				StartFire();
			}
			if ( m_flHeatLevel > m_flMaxHeat )
				m_flHeatLevel = m_flMaxHeat;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : end -
	//			time -
	//-----------------------------------------------------------------------------
	void Scale( float end, float time )
	{
		CBaseFire? pEffect = m_hEffect;
		if ( pEffect != null )
		{
			pEffect.Scale( end, time );
		}
	}

	/// <summary>mathlib Approach( target, value, speed )</summary>
	static float MathlibApproach( float target, float value, float speed )
	{
		float delta = target - value;

		if ( delta > speed )
			value += speed;
		else if ( delta < -speed )
			value -= speed;
		else
			value = target;

		return value;
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : time -
	//-----------------------------------------------------------------------------
	public void Extinguish( float heat )
	{
		if ( !m_bEnabled )
			return;

		m_lastDamage = (float)(curtime + 0.5);
		bool out_ = m_flHeatLevel > 0 ? true : false;

		m_flHeatLevel -= heat;
		m_flHeatAbsorb += fire_extabsorb.GetFloat() * heat;
		if ( m_flHeatAbsorb > fire_maxabsorb.GetFloat() )
		{
			m_flHeatAbsorb = fire_maxabsorb.GetFloat();
		}

		// drift toward the average attack time after being sprayed
		// some fires are heavily scripted so their attack looks weird
		// once interacted with.  Basically, this blends out the scripting
		// as the fire is sprayed with the extinguisher.
		float averageAttackTime = m_flMaxHeat * (FIRE_NORMAL_ATTACK_TIME / FIRE_MAX_HEAT_LEVEL);
		m_flAttackTime = MathlibApproach( averageAttackTime, m_flAttackTime, 2 * frametime );

		if ( m_flHeatLevel <= 0 )
		{
			m_flHeatLevel = 0;
			if ( out_ )
			{
				GoOut();
			}
		}
	}

	bool GoOut()
	{
		//Signal death
		m_OnExtinguished.FireOutput( this, this );

		DestroyEffect();
		m_flHeatLevel -= 20;
		if ( m_flHeatLevel > 0 )
			m_flHeatLevel = 0;

		m_flLastHeatLevel = m_flHeatLevel;
		SetThink( null );
		SetNextThink( TICK_NEVER_THINK );
		if ( (m_spawnflags & fire_h.SF_FIRE_DIE_PERMANENT) != 0 )
		{
			UTIL_Remove( this );
			return true;
		}
		SetToOutSize();

		return false;
	}
}

/// <summary>The free FireSystem_* functions of fire.cpp, and the engine helpers they call.</summary>
public static class FireSystem
{
	const float FIRE_MAX_GROUND_OFFSET = 24.0f;	//(2 feet)
	const double FIRE_SPREAD_DAMAGE_MULTIPLIER = 2.0;
	static readonly Vec3 FIRE_MINS = new( -20, -20, 0 );	// Sould be FIRE_WIDTH in size
	static readonly Vec3 FIRE_MAXS = new( 20, 20, 20 );	// Sould be FIRE_WIDTH in size
	static readonly SrcConVar fire_extscale = new( "fire_extscale", "12" );

	static IEnumerable<Entity> World() => GmodWorld.Current.All;

	/// <summary>UTIL_TraceLine( start, end, mask, pIgnore, COLLISION_GROUP_NONE, &tr )</summary>
	internal static TraceResult UTIL_TraceLine( Vec3 start, Vec3 end, int mask, Entity? pIgnore )
	{
		return GmodWorld.Current.Game.TraceLine( new TraceData
		{
			Start = start,
			EndPos = end,
			Mask = mask,
			Filter = pIgnore?.Backing != null ? new[] { pIgnore.Backing } : null,
		} );
	}

	/// <summary>UTIL_TraceHull( start, end, mins, maxs, mask, NULL, COLLISION_GROUP_NONE, &tr ). GAP: the hull is traced as a line in the shim.</summary>
	static TraceResult UTIL_TraceHull( Vec3 start, Vec3 end, Vec3 mins, Vec3 maxs, int mask )
	{
		return GmodWorld.Current.Game.TraceHull( new TraceData { Start = start, EndPos = end, Mins = mins, Maxs = maxs, Mask = mask } );
	}

	/// <summary>CCollisionProperty::WorldSpaceAABB of an entity: the box around its rotated collision box (an engine entity: its world AABB).</summary>
	internal static (Vec3 Min, Vec3 Max) WorldSpaceAABB( Entity e )
	{
		if ( e is CBaseEntity b )
		{
			Vec3 lo = new( double.MaxValue, double.MaxValue, double.MaxValue ), hi = new( double.MinValue, double.MinValue, double.MinValue );
			for ( int i = 0; i < 8; i++ )
			{
				var c = b.CollisionToWorldSpace( new Vec3( (i & 1) != 0 ? b.m_vecMaxs.X : b.m_vecMins.X, (i & 2) != 0 ? b.m_vecMaxs.Y : b.m_vecMins.Y, (i & 4) != 0 ? b.m_vecMaxs.Z : b.m_vecMins.Z ) );
				lo = new Vec3( Math.Min( lo.X, c.X ), Math.Min( lo.Y, c.Y ), Math.Min( lo.Z, c.Z ) );
				hi = new Vec3( Math.Max( hi.X, c.X ), Math.Max( hi.Y, c.Y ), Math.Max( hi.Z, c.Z ) );
			}
			return (lo, hi);
		}
		return e.Backing?.WorldSpaceAABB() ?? (e.GetPos(), e.GetPos());
	}

	/// <summary>pEntity->WorldSpaceCenter()</summary>
	internal static Vec3 WorldSpaceCenter( Entity e )
	{
		if ( e is CBaseEntity b )
			return b.WorldSpaceCenter();
		var (lo, hi) = WorldSpaceAABB( e );
		return (lo + hi) * 0.5;
	}

	/// <summary>IsBoxIntersectingBox( boxMin1, boxMax1, boxMin2, boxMax2 ) (collisionutils.cpp)</summary>
	internal static bool IsBoxIntersectingBox( Vec3 boxMin1, Vec3 boxMax1, Vec3 boxMin2, Vec3 boxMax2 )
	{
		if ( (boxMin1.X > boxMax2.X) || (boxMax1.X < boxMin2.X) )
			return false;
		if ( (boxMin1.Y > boxMax2.Y) || (boxMax1.Y < boxMin2.Y) )
			return false;
		if ( (boxMin1.Z > boxMax2.Z) || (boxMax1.Z < boxMin2.Z) )
			return false;
		return true;
	}

	/// <summary>UTIL_EntitiesInBox( pList, listMax, mins, maxs, flagMask ): see the header (no spatial partition). flagMask is a FL_* mask, 0 takes all.</summary>
	internal static int UTIL_EntitiesInBox( Entity?[] pList, int listMax, Vec3 mins, Vec3 maxs, int flagMask )
	{
		int count = 0;
		foreach ( var e in World() )
		{
			if ( !e.IsValid() )
				continue;
			if ( e is CBaseEntity b && !(b.IsSolid() || b is CFire) )
				continue;
			var (lo, hi) = WorldSpaceAABB( e );
			if ( !IsBoxIntersectingBox( lo, hi, mins, maxs ) )
				continue;
			if ( count >= listMax )
				break;
			pList[count++] = e;
		}
		return count;
	}

	static int FireSystem_GetFiresInSphereList( CFire?[] pList, int listMax, bool onlyActiveFires, Vec3 origin, float radius )
	{
		// CFireSphere( pList, listMax, onlyActiveFires, origin, radius ) and its EnumElement over the partition
		int m_count = 0;
		double m_radiusSqr = radius * radius;
		foreach ( var e in World().ToArray() )
		{
			if ( e is not CBaseEntity pEntity || !pEntity.IsValid() )
				continue;
			// UNDONE: Measure which of these is faster
			//		CFire *pFire = dynamic_cast<CFire *>(pEntity);
			if ( !CBaseEntity.FClassnameIs( pEntity, "env_fire" ) )
				continue;

			var pFire = (CFire)pEntity;
			if ( !onlyActiveFires || pFire.IsBurning() )
			{
				if ( SourceMath.DistToSqr( origin, pFire.GetAbsOrigin() ) < m_radiusSqr )
				{
					if ( m_count >= listMax )	// AddToList
						break;	// ITERATION_STOP
					pList[m_count] = pFire;
					m_count++;
				}
			}
		}

		return m_count;
	}

	public static int FireSystem_GetFiresInSphere( CFire?[] pList, int listMax, bool onlyActiveFires, Vec3 origin, float radius )
		=> FireSystem_GetFiresInSphereList( pList, listMax, onlyActiveFires, origin, radius );

	public static bool FireSystem_IsValidFirePosition( Vec3 position, float testRadius )
	{
		var pList = new CFire?[1];
		int count = FireSystem_GetFiresInSphere( pList, pList.Length, true, position, testRadius );
		if ( count > 0 )
			return false;
		return true;
	}

	//------------------------------------------------------------------------------
	// Purpose :
	// Input   :
	// Output  :
	//------------------------------------------------------------------------------
	public static bool FireSystem_IsFireInWall( Vec3 position, fireType_e type )
	{
		// Don't check natural fire against walls
		if ( type == fireType_e.FIRE_NATURAL )
			return false;

		var tr = UTIL_TraceHull( position, position + new Vec3( 0, 0, 0.1 ), FIRE_MINS, FIRE_MAXS, 0x200400B /* MASK_SOLID */ );
		if ( tr.Fraction != 1.0 || tr.StartSolid )
		{
			//NDebugOverlay::Box(position,FIRE_MINS,FIRE_MAXS,255,0,0,50,10);
			return true;
		}
		//NDebugOverlay::Box(position,FIRE_MINS,FIRE_MAXS,0,255,0,50,10);

		return false;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Determines whether or not a new fire may be placed at a given location
	// Input  : &position - where we are trying to put the new fire
	//			separationRadius - the maximum distance fires must be apart from one another
	// Output : Returns true on success, false on failure.
	//-----------------------------------------------------------------------------
	public static bool FireSystem_CanAddFire( ref Vec3 position, float separationRadius, fireType_e type, int flags )
	{
		//See if we found a fire inside the sphere
		if ( !FireSystem_IsValidFirePosition( position, separationRadius ) )
			return false;

		// Unless our fire is floating, make sure were not too high
		if ( (flags & fire_h.SF_FIRE_DONT_DROP) == 0 )
		{
			Vec3 startpos = position;
			Vec3 endpos = position;

			startpos = startpos with { Z = startpos.Z + 1 };
			endpos = endpos with { Z = endpos.Z - FIRE_MAX_GROUND_OFFSET };

			var tr = UTIL_TraceLine( startpos, endpos, 0x200400B /* MASK_SOLID */, null );

			//See if we're floating too high
			if ( tr.AllSolid || tr.StartSolid || tr.Fraction == 1.0f )
			{
				return false;
			}

			//TODO: If we've hit an entity here, start it on fire
			if ( tr.HitNonWorld )	// ENTINDEX( pEntity->edict() ) != 0
			{
				return false;
			}
		}

		// Check if fire is in a wall, if so try shifting around a bit
		if ( FireSystem_IsFireInWall( position, type ) )
		{
			Vec3 vTestPos = position;
			vTestPos = vTestPos with { X = vTestPos.X + 10 };
			if ( FireSystem_IsValidFirePosition( vTestPos, separationRadius ) && !FireSystem_IsFireInWall( vTestPos, type ) )
			{
				position = vTestPos;
				return true;
			}
			vTestPos = vTestPos with { Y = vTestPos.Y + 10 };
			if ( FireSystem_IsValidFirePosition( vTestPos, separationRadius ) && !FireSystem_IsFireInWall( vTestPos, type ) )
			{
				position = vTestPos;
				return true;
			}
			vTestPos = vTestPos with { Y = vTestPos.Y - 20 };
			if ( FireSystem_IsValidFirePosition( vTestPos, separationRadius ) && !FireSystem_IsFireInWall( vTestPos, type ) )
			{
				position = vTestPos;
				return true;
			}
			vTestPos = vTestPos with { X = vTestPos.X - 20 };
			if ( FireSystem_IsValidFirePosition( vTestPos, separationRadius ) && !FireSystem_IsFireInWall( vTestPos, type ) )
			{
				position = vTestPos;
				return true;
			}
			return false;
		}

		//Able to add here
		return true;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Starts a fire at a specified location
	// Input  : &position - position to start the fire at
	//			flags - any special modifiers
	//-----------------------------------------------------------------------------
	public static bool FireSystem_StartFire( Vec3 position, float fireHeight, float attack, float fuel, int flags, CBaseEntity? owner, fireType_e type = fireType_e.FIRE_NATURAL )
	{
		Vec3 testPos = position;
		//Must be okay to add fire here
		if ( FireSystem_CanAddFire( ref testPos, 16.0f, type, flags ) == false )
		{
			var pFires = new CFire?[16];
			int fireCount = FireSystem_GetFiresInSphere( pFires, pFires.Length, true, position, 16.0f );
			for ( int i = 0; i < fireCount; i++ )
			{
				// add to this fire
				pFires[i]!.AddHeat( fireHeight, false );
			}

			return false;
		}

		//Create a new fire entity
		var fire = (CFire?)MapEntitiesSrc.CreateEntityByName( "env_fire" );

		if ( fire == null )
			return false;

		//Spawn the fire
		// Fires not placed by a designer should be cleaned up automatically (not catch fire again)
		fire.AddSpawnFlags( fire_h.SF_FIRE_DIE_PERMANENT );
		fire.SpawnSrc();
		fire.Init( testPos, fireHeight, attack, fuel, flags, type );
		fire.Start();
		fire.SetOwner( owner );

		return true;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Starts a fire on a specified model.
	// Input  : pEntity - The model entity to catch on fire.
	//			fireHeight -
	//			attack -
	//			fuel -
	//			flags -
	//			owner -
	//			type -
	// Output : Returns true on success, false on failure.
	//-----------------------------------------------------------------------------
	public static bool FireSystem_StartFire( CBaseEntity pEntity, float fireHeight, float attack, float fuel, int flags, CBaseEntity? owner, fireType_e type = fireType_e.FIRE_NATURAL )
	{
		Vec3 position = pEntity.GetAbsOrigin();
		Vec3 testPos = position;

		// Make sure its a valid position for fire (not in a wall, etc)
		if ( FireSystem_CanAddFire( ref testPos, 16.0f, type, flags ) == false )
		{
			// Contribute heat to all fires within 16 units of this fire.
			var pFires = new CFire?[16];
			int fireCount = FireSystem_GetFiresInSphere( pFires, pFires.Length, true, position, 16.0f );
			for ( int i = 0; i < fireCount; i++ )
			{
				pFires[i]!.AddHeat( fireHeight, false );
			}

			return false;
		}

		// Create a new fire entity
		var fire = (CFire?)MapEntitiesSrc.CreateEntityByName( "env_fire" );
		if ( fire == null )
		{
			return false;
		}

		// Spawn the fire.
		// Fires not placed by a designer should be cleaned up automatically (not catch fire again).
		fire.AddSpawnFlags( fire_h.SF_FIRE_DIE_PERMANENT );
		fire.SpawnSrc();
		fire.Init( testPos, fireHeight, attack, fuel, flags, type );
		fire.Start();
		fire.SetOwner( owner );

		return true;
	}

	public static void FireSystem_ExtinguishInRadius( Vec3 origin, float radius, float rate )
	{
		// UNDONE: pass this instead of percent
		float heat = (1 - rate) * fire_extscale.GetFloat();

		var pFires = new CFire?[32];
		int fireCount = FireSystem_GetFiresInSphere( pFires, pFires.Length, false, origin, radius );
		for ( int i = 0; i < fireCount; i++ )
		{
			pFires[i]!.Extinguish( heat );
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : &origin -
	//			radius -
	//			heat -
	//-----------------------------------------------------------------------------
	public static void FireSystem_AddHeatInRadius( Vec3 origin, float radius, float heat )
	{
		var pFires = new CFire?[32];

		int fireCount = FireSystem_GetFiresInSphere( pFires, pFires.Length, false, origin, radius );
		for ( int i = 0; i < fireCount; i++ )
		{
			pFires[i]!.AddHeat( heat );
		}
	}

	//-----------------------------------------------------------------------------

	public static bool FireSystem_GetFireDamageDimensions( CBaseEntity pEntity, out Vec3 pFireMins, out Vec3 pFireMaxs )
	{
		var pFire = pEntity as CFire;

		if ( pFire != null && pFire.GetFireDimensions( out pFireMins, out pFireMaxs ) )
		{
			pFireMins /= FIRE_SPREAD_DAMAGE_MULTIPLIER;
			pFireMaxs /= FIRE_SPREAD_DAMAGE_MULTIPLIER;
			return true;
		}
		pFireMins = new Vec3( 0, 0, 0 );
		pFireMaxs = new Vec3( 0, 0, 0 );
		return false;
	}
}

//==================================================
// CEnvFireSource is a source of heat that the player
// cannot put out
//==================================================

public class CEnvFireSource : CBaseEntity
{
	const double FIRESOURCE_THINK_TIME = 0.25;		// seconds to

	const int SF_FIRESOURCE_START_ON = 0x0001;

	static readonly datamap_t s_DataDesc = new( "CEnvFireSource", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CEnvFireSource>( fieldtype_t.FIELD_FLOAT, "fireradius", ( e, v ) => e.m_radius = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CEnvFireSource>( fieldtype_t.FIELD_FLOAT, "firedamage", ( e, v ) => e.m_damage = v.Float() ),

		DataDesc.DEFINE_INPUTFUNC<CEnvFireSource>( fieldtype_t.FIELD_VOID, "Enable", ( e, d ) => e.TurnOn() ),
		DataDesc.DEFINE_INPUTFUNC<CEnvFireSource>( fieldtype_t.FIELD_VOID, "Disable", ( e, d ) => e.TurnOff() )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	bool m_bEnabled;
	float m_radius;
	float m_damage;

	public override void SpawnSrc()
	{
		if ( (m_spawnflags & SF_FIRESOURCE_START_ON) != 0 )
		{
			TurnOn();
		}
		else
		{
			TurnOff();
		}
	}

	public void Think()
	{
		if ( !m_bEnabled )
			return;
		SetNextThink( (float)(curtime + FIRESOURCE_THINK_TIME) );

		var pFires = new CFire?[128];
		int fireCount = FireSystem.FireSystem_GetFiresInSphere( pFires, pFires.Length, false, GetAbsOrigin(), m_radius );

		for ( int i = 0; i < fireCount; i++ )
		{
			pFires[i]!.AddHeat( (float)(m_damage * FIRESOURCE_THINK_TIME) );
		}
	}

	void TurnOn()
	{
		if ( m_bEnabled )
			return;

		m_bEnabled = true;
		SetNextThink( curtime );
	}

	void TurnOff()
	{
		if ( !m_bEnabled )
			return;

		m_bEnabled = false;
		SetNextThink( TICK_NEVER_THINK );
	}
}

//==================================================
// CEnvFireSensor detects changes in heat
//==================================================

public class CEnvFireSensor : CBaseEntity
{
	const int SF_FIRESENSOR_START_ON = 1;

	static readonly datamap_t s_DataDesc = new( "CEnvFireSensor", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CEnvFireSensor>( fieldtype_t.FIELD_FLOAT, "fireradius", ( e, v ) => e.m_radius = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CEnvFireSensor>( fieldtype_t.FIELD_FLOAT, "heatlevel", ( e, v ) => e.m_targetLevel = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CEnvFireSensor>( fieldtype_t.FIELD_FLOAT, "heattime", ( e, v ) => e.m_targetTime = v.Float() ),

		DataDesc.DEFINE_INPUTFUNC<CEnvFireSensor>( fieldtype_t.FIELD_VOID, "Enable", ( e, d ) => e.TurnOn() ),
		DataDesc.DEFINE_INPUTFUNC<CEnvFireSensor>( fieldtype_t.FIELD_VOID, "Disable", ( e, d ) => e.TurnOff() ),

		DataDesc.DEFINE_OUTPUT<CEnvFireSensor>( e => e.m_OnHeatLevelStart, "OnHeatLevelStart" ),
		DataDesc.DEFINE_OUTPUT<CEnvFireSensor>( e => e.m_OnHeatLevelEnd, "OnHeatLevelEnd" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	bool m_bEnabled;
	bool m_bHeatAtLevel;
	float m_radius;
	float m_targetLevel;
	float m_targetTime;
	float m_levelTime;

	public COutputEvent m_OnHeatLevelStart = new();
	public COutputEvent m_OnHeatLevelEnd = new();

	public override void SpawnSrc()
	{
		if ( (m_spawnflags & SF_FIRESENSOR_START_ON) != 0 )
		{
			TurnOn();
		}
		else
		{
			TurnOff();
		}
	}

	public void Think()
	{
		if ( !m_bEnabled )
			return;

		float time = (float)(m_targetTime * 0.25);
		if ( time < 0.1 )
		{
			time = 0.1f;
		}
		SetNextThink( curtime + time );

		float heat = 0;
		var pFires = new CFire?[128];
		int fireCount = FireSystem.FireSystem_GetFiresInSphere( pFires, pFires.Length, true, GetAbsOrigin(), m_radius );
		for ( int i = 0; i < fireCount; i++ )
		{
			heat += pFires[i]!.GetHeatLevel();
		}

		if ( heat >= m_targetLevel )
		{
			m_levelTime += time;
			if ( m_levelTime >= m_targetTime )
			{
				if ( !m_bHeatAtLevel )
				{
					m_bHeatAtLevel = true;
					m_OnHeatLevelStart.FireOutput( this, this );
				}
			}
		}
		else
		{
			m_levelTime = 0;
			if ( m_bHeatAtLevel )
			{
				m_bHeatAtLevel = false;
				m_OnHeatLevelEnd.FireOutput( this, this );
			}
		}
	}

	void TurnOn()
	{
		if ( m_bEnabled )
			return;

		m_bEnabled = true;
		SetNextThink( curtime );
		m_bHeatAtLevel = false;
		m_levelTime = 0;
	}

	void TurnOff()
	{
		if ( !m_bEnabled )
			return;

		m_bEnabled = false;
		SetNextThink( TICK_NEVER_THINK );
		if ( m_bHeatAtLevel )
		{
			m_bHeatAtLevel = false;
			m_OnHeatLevelEnd.FireOutput( this, this );
		}
	}
}
