using System;
using Wire.Gmod;
using DamageInfo = Wire.Gmod.DamageInfo;

namespace Wire.Source;

// func_movelinear.cpp / func_movelinear.h (Source SDK 2013 server): implements a brush model entity that moves along a linear path.
// Water whose level can be changed is implemented using the same entity.
// GAP: VPhysicsInitShadow and func_water_analog's fluid controller (physenv->CreateFluidController) are the engine layer's;
// DrawDebugTextOverlays has no counterpart.

public class CFuncMoveLinear : CBaseToggle
{
	// -------------------------------
	//  SPAWN_FLAGS
	// -------------------------------
	public const int SF_MOVELINEAR_NOTSOLID = 8;

	public Vec3 m_vecMoveDir;         // Move direction.

	public string? m_soundStart;      // start and looping sound
	public string? m_soundStop;       // stop sound
	public string? m_currentSound;    // sound I'm playing

	public float m_flBlockDamage;     // Damage inflicted when blocked.
	public float m_flStartPosition;   // Position of brush when spawned
	public new float m_flMoveDistance; // Total distance the brush can move

	public object? m_pFluidController; // IPhysicsFluidController: GAP, never created

	// Outputs
	public COutputEvent m_OnFullyOpen = new();
	public COutputEvent m_OnFullyClosed = new();

	static readonly datamap_t s_DataDesc = new( "CFuncMoveLinear", ToggleDataDesc,
		DataDesc.DEFINE_KEYFIELD<CFuncMoveLinear>( fieldtype_t.FIELD_VECTOR, "movedir", ( e, v ) => e.m_vecMoveDir = v.Vector3D() ),
		DataDesc.DEFINE_KEYFIELD<CFuncMoveLinear>( fieldtype_t.FIELD_SOUNDNAME, "StartSound", ( e, v ) => e.m_soundStart = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CFuncMoveLinear>( fieldtype_t.FIELD_SOUNDNAME, "StopSound", ( e, v ) => e.m_soundStop = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CFuncMoveLinear>( fieldtype_t.FIELD_FLOAT, "BlockDamage", ( e, v ) => e.m_flBlockDamage = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CFuncMoveLinear>( fieldtype_t.FIELD_FLOAT, "StartPosition", ( e, v ) => e.m_flStartPosition = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CFuncMoveLinear>( fieldtype_t.FIELD_FLOAT, "MoveDistance", ( e, v ) => e.m_flMoveDistance = v.Float() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CFuncMoveLinear>( fieldtype_t.FIELD_VOID, "Open", ( e, d ) => e.InputOpen( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncMoveLinear>( fieldtype_t.FIELD_VOID, "Close", ( e, d ) => e.InputClose( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncMoveLinear>( fieldtype_t.FIELD_FLOAT, "SetPosition", ( e, d ) => e.InputSetPosition( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncMoveLinear>( fieldtype_t.FIELD_FLOAT, "SetSpeed", ( e, d ) => e.InputSetSpeed( d ) ),

		// Outputs
		DataDesc.DEFINE_OUTPUT<CFuncMoveLinear>( e => e.m_OnFullyOpen, "OnFullyOpen" ),
		DataDesc.DEFINE_OUTPUT<CFuncMoveLinear>( e => e.m_OnFullyClosed, "OnFullyClosed" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	/// <summary>DotProductAbs( in1, in2 ): the sum of the absolute products.</summary>
	const float FLT_EPSILON = 1.192092896e-07F; // smallest such that 1.0+FLT_EPSILON != 1.0

	static float DotProductAbs( Vec3 a, Vec3 b ) => MathF.Abs( (float)a.X * (float)b.X ) + MathF.Abs( (float)a.Y * (float)b.Y ) + MathF.Abs( (float)a.Z * (float)b.Z );

	/// <summary>Called before spawning, after keyvalues have been parsed.</summary>
	public override void SpawnSrc()
	{
		// Convert movedir from angles to a vector
		var angMoveDir = new Ang( (float)m_vecMoveDir.X, (float)m_vecMoveDir.Y, (float)m_vecMoveDir.Z );
		m_vecMoveDir = SourceMath.AngleVectors( angMoveDir ).Forward;

		SetMoveTypeSrc( MOVETYPE_PUSH );
		SetModel( GetModelName() );

		// Don't allow zero or negative speeds
		if ( m_flSpeed <= 0 )
		{
			m_flSpeed = 100;
		}

		// If move distance is set to zero, use with width of the
		// brush to determine the size of the move distance
		if ( m_flMoveDistance <= 0 )
		{
			var vecOBB = OBBSize();
			vecOBB = SourceMath.Sub( vecOBB, new Vec3( 2, 2, 2 ) );
			m_flMoveDistance = DotProductAbs( m_vecMoveDir, vecOBB ) - m_flLip;
		}

		m_vecPosition1 = SourceMath.Sub( GetAbsOrigin(), SourceMath.Mul( m_vecMoveDir, m_flMoveDistance * m_flStartPosition ) );
		m_vecPosition2 = SourceMath.Add( m_vecPosition1, SourceMath.Mul( m_vecMoveDir, m_flMoveDistance ) );
		m_vecFinalDest = GetAbsOrigin();

		SetTouch( null );

		Precache();

		// It is solid?
		SetSolidSrc( SOLID_VPHYSICS );

		if ( FClassnameIs( this, "func_water_analog" ) )
		{
			AddSolidFlags( FSOLID_VOLUME_CONTENTS );
		}

		if ( !FClassnameIs( this, "func_water_analog" ) && (m_spawnflags & SF_MOVELINEAR_NOTSOLID) != 0 )
		{
			AddSolidFlags( FSOLID_NOT_SOLID );
		}

		CreateVPhysics();
	}

	public bool ShouldSavePhysics()
	{
		// don't save physics for func_water_analog, regen
		return !FClassnameIs( this, "func_water_analog" );
	}

	public bool CreateVPhysics()
	{
		if ( !FClassnameIs( this, "func_water_analog" ) )
		{
			//normal door
			if ( !IsSolidFlagSet( FSOLID_NOT_SOLID ) )
			{
				// VPhysicsInitShadow( false, false ); GAP: the engine layer's collider follows the pose
			}
		}
		else
		{
			// special contents
			AddSolidFlags( FSOLID_VOLUME_CONTENTS );
			//SETBITS( m_spawnflags, SF_DOOR_SILENT );	// water is silent for now
			// GAP: VPhysicsInitShadow, fluidparams_t (damping 0.01, surface plane z = collision origin z + OBBMaxs z - 1, torque 0.1,
			// viscosity 0.01, CONTENTS_WATER) and m_pFluidController = physenv->CreateFluidController( pPhysics, &fluid )
		}

		return true;
	}

	public override void Precache()
	{
		if ( m_soundStart != null )
		{
			PrecacheScriptSound( m_soundStart );
		}
		if ( m_soundStop != null )
		{
			PrecacheScriptSound( m_soundStop );
		}
		m_currentSound = null;
	}

	public void MoveTo( Vec3 vPosition, float flSpeed )
	{
		if ( flSpeed != 0 )
		{
			if ( m_soundStart != null )
			{
				if ( m_currentSound == m_soundStart )
				{
					StopSound( EmitSound_t.CHAN_BODY, m_soundStop );
				}
				else
				{
					m_currentSound = m_soundStart;
					EmitSound( new EmitSound_t { m_nChannel = EmitSound_t.CHAN_BODY, m_pSoundName = m_soundStart, m_flVolume = 1, m_SoundLevel = EmitSound_t.SNDLVL_NORM } );
				}
			}

			LinearMove( vPosition, flSpeed );

			if ( m_pFluidController != null )
			{
				// m_pFluidController->WakeAllSleepingObjects(); GAP: no fluid controller
			}

			// Clear think (that stops sounds)
			SetThink( null );
		}
	}

	public void StopMoveSound()
	{
		if ( m_soundStart != null && (m_currentSound == m_soundStart) )
		{
			StopSound( EmitSound_t.CHAN_BODY, m_soundStart );
		}

		if ( m_soundStop != null && (m_currentSound != m_soundStop) )
		{
			m_currentSound = m_soundStop;
			EmitSound( new EmitSound_t { m_nChannel = EmitSound_t.CHAN_BODY, m_pSoundName = m_soundStop, m_flVolume = 1, m_SoundLevel = EmitSound_t.SNDLVL_NORM } );
		}

		SetThink( null );
	}

	public override void MoveDone()
	{
		// Stop sounds at the next think, rather than here as another
		// SetPosition call might immediately follow the end of this move
		SetThink( StopMoveSound );
		SetNextThink( curtime + 0.1f );
		base.MoveDone();

		if ( GetAbsOrigin() == m_vecPosition2 )
		{
			m_OnFullyOpen.FireOutput( this, this );
		}
		else if ( GetAbsOrigin() == m_vecPosition1 )
		{
			m_OnFullyClosed.FireOutput( this, this );
		}
	}

	public override void Use( Entity? pActivator, Entity? pCaller, int useType, float value )
	{
		if ( useType != USE_SET )		// Momentary buttons will pass down a float in here
			return;

		if ( value > 1.0f )
			value = 1.0f;
		var move = SourceMath.Add( m_vecPosition1, SourceMath.Mul( SourceMath.Sub( m_vecPosition2, m_vecPosition1 ), value ) );
		var delta = SourceMath.Sub( move, GetLocalOrigin() );
		float speed = (float)SourceMath.Length( delta ) * 10;

		MoveTo( move, speed );
	}

	/// <summary>Sets the position as a value from [0..1].</summary>
	public void SetPosition( float flPosition )
	{
		var vTargetPos = SourceMath.Add( m_vecPosition1, SourceMath.Mul( SourceMath.Sub( m_vecPosition2, m_vecPosition1 ), flPosition ) );
		if ( SourceMath.Length( SourceMath.Sub( vTargetPos, GetLocalOrigin() ) ) > 0.001f )
		{
			MoveTo( vTargetPos, m_flSpeed );
		}
	}

	public void InputOpen( inputdata_t inputdata )
	{
		if ( GetLocalOrigin() != m_vecPosition2 )
		{
			MoveTo( m_vecPosition2, m_flSpeed );
		}
	}

	public void InputClose( inputdata_t inputdata )
	{
		if ( GetLocalOrigin() != m_vecPosition1 )
		{
			MoveTo( m_vecPosition1, m_flSpeed );
		}
	}

	/// <summary>Input handler for setting the position from [0..1].</summary>
	public void InputSetPosition( inputdata_t inputdata ) => SetPosition( inputdata.value.Float() );

	/// <summary>Called every frame when the bruch is blocked while moving. GAP: PerformPush finds no blockers (BaseEntity.cs).</summary>
	public override void Blocked( Entity pOther )
	{
		// Hurt the blocker
		if ( m_flBlockDamage != 0 )
		{
			if ( pOther is CBaseEntity be && be.m_takedamage == DAMAGE_EVENTS_ONLY )
			{
				if ( FClassnameIs( be, "gib" ) )
					UTIL_Remove( be );
			}
			else
				TakeDamageInfoFrom( pOther, m_flBlockDamage, DMG_CRUSH );
		}
	}

	public void InputSetSpeed( inputdata_t inputdata )
	{
		// Set the new speed
		m_flSpeed = inputdata.value.Float();

		// FIXME: This is a little questionable.  Do we want to fix the speed, or let it continue on at the old speed?
		var d = SourceMath.Sub( m_vecFinalDest, GetAbsOrigin() );
		float flDistToGoalSqr = (float)(d.X * d.X + d.Y * d.Y + d.Z * d.Z);
		if ( flDistToGoalSqr > FLT_EPSILON * FLT_EPSILON )
		{
			// NOTE: We do NOT want to call sound functions here, just vanilla position changes
			LinearMove( m_vecFinalDest, m_flSpeed );
		}
	}
}
