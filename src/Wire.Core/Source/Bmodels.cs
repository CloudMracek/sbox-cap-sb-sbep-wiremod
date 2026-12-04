using System;
using Wire.Gmod;
using DamageInfo = Wire.Gmod.DamageInfo;

namespace Wire.Source;

// bmodels.cpp (Source SDK 2013 server): spawn, think, and use functions for common brush entities.
// Translated: CFuncRotating (func_rotating, 28 on sb_caexian). Not translated (no instance on the map): func_wall, func_wall_toggle,
// func_vehicleclip, func_conveyor, func_illusionary, func_clip_vphysics.
// CFUNCROTATING_CLIENTSIDE_SUPPORT is not defined in the SDK; the send proxies (networking) have no counterpart, the engine layer
// reads the pose. GAP: VPhysicsInitShadow (CreateVPhysics) is the engine layer's collider; DrawDebugTextOverlays has no counterpart.

public class CFuncRotating : CBaseEntity
{
	public const int SF_BRUSH_ACCDCC = 16;          // brush should accelerate and decelerate when toggled
	public const int SF_BRUSH_HURT = 32;            // rotating brush that inflicts pain based on rotation speed
	public const int SF_ROTATING_NOT_SOLID = 64;    // some special rotating objects are not solid.

	// util.h
	public const int SF_BRUSH_ROTATE_Y_AXIS = 0;
	public const int SF_BRUSH_ROTATE_START_ON = 1;
	public const int SF_BRUSH_ROTATE_BACKWARDS = 2;
	public const int SF_BRUSH_ROTATE_Z_AXIS = 4;
	public const int SF_BRUSH_ROTATE_X_AXIS = 8;
	public const int SF_BRUSH_ROTATE_CLIENTSIDE = 16;
	public const int SF_BRUSH_ROTATE_SMALLRADIUS = 128;
	public const int SF_BRUSH_ROTATE_MEDIUMRADIUS = 256;
	public const int SF_BRUSH_ROTATE_LARGERADIUS = 512;

	// soundflags.h
	public const float ATTN_NORM = 0.8f, ATTN_IDLE = 2.0f, ATTN_STATIC = 1.25f;
	static int ATTN_TO_SNDLVL( float a ) => (int)(a != 0 ? (50 + 20 / a) : 0);

	protected Ang m_vecMoveAng;

	protected float m_flFanFriction;
	protected float m_flAttenuation;
	protected float m_flVolume;
	protected float m_flTargetSpeed;   // Target value for m_flSpeed, used for spinning up and down.
	protected float m_flMaxSpeed;      // Maximum value for m_flSpeed, used for ramping sound effects.
	protected float m_flBlockDamage;   // Damage inflicted when blocked.
	protected string? m_NoiseRunning;
	protected bool m_bReversed;

	protected Ang m_angStart;
	protected bool m_bStopAtStartPos;

	protected bool m_bSolidBsp;        // Brush is SOLID_BSP

	static readonly datamap_t s_DataDesc = new( "CFuncRotating", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CFuncRotating>( fieldtype_t.FIELD_FLOAT, "maxspeed", ( e, v ) => e.m_flMaxSpeed = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CFuncRotating>( fieldtype_t.FIELD_FLOAT, "dmg", ( e, v ) => e.m_flBlockDamage = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CFuncRotating>( fieldtype_t.FIELD_SOUNDNAME, "message", ( e, v ) => e.m_NoiseRunning = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CFuncRotating>( fieldtype_t.FIELD_BOOLEAN, "solidbsp", ( e, v ) => e.m_bSolidBsp = v.Bool() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CFuncRotating>( fieldtype_t.FIELD_FLOAT, "SetSpeed", ( e, d ) => e.InputSetSpeed( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncRotating>( fieldtype_t.FIELD_VOID, "Start", ( e, d ) => e.InputStart( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncRotating>( fieldtype_t.FIELD_VOID, "Stop", ( e, d ) => e.InputStop( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncRotating>( fieldtype_t.FIELD_VOID, "Toggle", ( e, d ) => e.InputToggle( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncRotating>( fieldtype_t.FIELD_VOID, "Reverse", ( e, d ) => e.InputReverse( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncRotating>( fieldtype_t.FIELD_VOID, "StartForward", ( e, d ) => e.InputStartForward( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncRotating>( fieldtype_t.FIELD_VOID, "StartBackward", ( e, d ) => e.InputStartBackward( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncRotating>( fieldtype_t.FIELD_VOID, "StopAtStartPos", ( e, d ) => e.InputStopAtStartPos( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	/// <summary>QAngle::operator[]: 0 pitch, 1 yaw, 2 roll.</summary>
	static float Axis( Ang a, int i ) => (float)(i == 0 ? a.P : i == 1 ? a.Y : a.R);

	/// <summary>anglemod (mathlib.h): a = (360.f/65536) * ((int)(a*(65536.f/360.0f)) &amp; 65535).</summary>
	static float anglemod( float a ) => (360.0f / 65536) * ((int)(a * (65536.0f / 360.0f)) & 65535);

	/// <summary>FastFloatToSmallInt: the FPU's round to nearest (even).</summary>
	static int FastFloatToSmallInt( float f ) => (int)MathF.Round( f, MidpointRounding.ToEven );

	/// <summary>Handles keyvalues from the BSP. Called before spawning.</summary>
	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		if ( FStrEq( szKeyName, "fanfriction" ) )
		{
			m_flFanFriction = (float)(MapEntities.Atof( szValue ) / 100);
		}
		else if ( FStrEq( szKeyName, "Volume" ) )
		{
			m_flVolume = (float)(MapEntities.Atof( szValue ) / 10.0);
			m_flVolume = Math.Clamp( m_flVolume, 0.0f, 1.0f );
		}
		else
		{
			return base.KeyValueSrc( szKeyName, szValue );
		}

		return true;
	}

	/// <summary>Called when spawning, after keyvalues have been set.</summary>
	public override void SpawnSrc()
	{
		//
		// Maintain compatibility with previous maps.
		//
		if ( m_flVolume == 0.0 )
		{
			m_flVolume = 1.0f;
		}

		//
		// If the designer didn't set a sound attenuation, default to one.
		//
		if ( HasSpawnFlags( SF_BRUSH_ROTATE_SMALLRADIUS ) )
		{
			m_flAttenuation = ATTN_IDLE;
		}
		else if ( HasSpawnFlags( SF_BRUSH_ROTATE_MEDIUMRADIUS ) )
		{
			m_flAttenuation = ATTN_STATIC;
		}
		else if ( HasSpawnFlags( SF_BRUSH_ROTATE_LARGERADIUS ) )
		{
			m_flAttenuation = ATTN_NORM;
		}
		else
		{
			m_flAttenuation = ATTN_NORM;
		}

		//
		// Prevent divide by zero if level designer forgets friction!
		//
		if ( m_flFanFriction == 0 )
		{
			m_flFanFriction = 1;
		}

		//
		// Build the axis of rotation based on spawnflags.
		//
		if ( HasSpawnFlags( SF_BRUSH_ROTATE_Z_AXIS ) )
		{
			m_vecMoveAng = new Ang( 0, 0, 1 );
		}
		else if ( HasSpawnFlags( SF_BRUSH_ROTATE_X_AXIS ) )
		{
			m_vecMoveAng = new Ang( 1, 0, 0 );
		}
		else
		{
			m_vecMoveAng = new Ang( 0, 1, 0 );   // y-axis
		}

		//
		// Check for reverse rotation.
		//
		if ( HasSpawnFlags( SF_BRUSH_ROTATE_BACKWARDS ) )
		{
			m_vecMoveAng = SourceMath.Mul( m_vecMoveAng, -1 );
		}

		SetSolidSrc( SOLID_VPHYSICS );

		//
		// Some rotating objects like fake volumetric lights will not be solid.
		//
		if ( HasSpawnFlags( SF_ROTATING_NOT_SOLID ) )
		{
			AddSolidFlags( FSOLID_NOT_SOLID );
			SetMoveTypeSrc( MOVETYPE_PUSH );
		}
		else
		{
			RemoveSolidFlags( FSOLID_NOT_SOLID );
			SetMoveTypeSrc( MOVETYPE_PUSH );
		}

		SetModel( GetModelName() );

		SetUse( RotatingUse );

		//
		// Did level designer forget to assign a maximum speed? Prevent a divide by
		// zero in RampPitchVol as well as allowing the rotator to work.
		//
		m_flMaxSpeed = MathF.Abs( m_flMaxSpeed );
		if ( m_flMaxSpeed == 0 )
		{
			m_flMaxSpeed = 100;
		}

		//
		// If the brush should be initially rotating, use it in a little while.
		//
		if ( HasSpawnFlags( SF_BRUSH_ROTATE_START_ON ) )
		{
			SetThink( SUB_CallUseToggle );
			SetNextThink( curtime + .2f );   // leave a magic delay for client to start up
		}

		//
		// Can this brush inflict pain?
		//
		if ( HasSpawnFlags( SF_BRUSH_HURT ) )
		{
			SetTouch( HurtTouch );
		}

		//
		// Set speed to 0 in case there's an old "speed" key lying around.
		//
		m_flSpeed = 0;

		Precache();
		CreateVPhysics();

		m_angStart = GetLocalAngles();

		// Slam the object back to solid - if we really want it to be solid.
		if ( m_bSolidBsp )
		{
			SetSolidSrc( SOLID_BSP );
		}
	}

	public bool CreateVPhysics()
	{
		if ( !IsSolidFlagSet( FSOLID_NOT_SOLID ) )
		{
			// VPhysicsInitShadow( false, false ); GAP: the engine layer's collider follows the pose
		}
		return true;
	}

	public void Precache()
	{
		//
		// Set up rotation sound.
		//
		var szSoundFile = m_NoiseRunning;
		if ( m_NoiseRunning == null || szSoundFile!.Length == 0 )
		{
			// No sound set up, use the null sound.
			m_NoiseRunning = "DoorSound.Null";
		}
		PrecacheScriptSound( m_NoiseRunning );

		if ( GetLocalAngularVelocity() != Ang.Zero )
		{
			//
			// If fan was spinning, and we went through transition or save/restore,
			// make sure we restart the sound.  1.5 sec delay is a magic number.
			//
			SetMoveDone( SpinUpMove );
			SetMoveDoneTime( 1.5f );
		}
	}

	/// <summary>Will hurt others based on how fast the brush is spinning.</summary>
	public void HurtTouch( Entity pOther )
	{
		// we can't hurt this thing, so we're not concerned with it
		if ( pOther is CBaseEntity be && be.m_takedamage == DAMAGE_NO )
			return;

		// calculate damage based on rotation speed
		var av = GetLocalAngularVelocity();
		m_flBlockDamage = MathF.Sqrt( (float)(av.P * av.P + av.Y * av.Y + av.R * av.R) ) / 10;

		{
			TakeDamageInfoFrom( pOther, m_flBlockDamage, DMG_CRUSH );

			var vecNewVelocity = SourceMath.Sub( pOther.GetPos(), WorldSpaceCenter() );
			vecNewVelocity = SourceMath.Normalized( vecNewVelocity );
			vecNewVelocity = SourceMath.Mul( vecNewVelocity, m_flBlockDamage );
			if ( pOther is CBaseEntity bo ) bo.SetAbsVelocity( vecNewVelocity );
			else pOther.SetVelocity( vecNewVelocity );
		}
	}

	const int FANPITCHMIN = 30;
	const int FANPITCHMAX = 100;

	/// <summary>Ramp pitch and volume up to maximum values, based on the difference between how fast we're going vs how fast we can go.</summary>
	public void RampPitchVol()
	{
		//
		// Calc volume and pitch as % of maximum vol and pitch.
		//
		float fpct = MathF.Abs( m_flSpeed ) / m_flMaxSpeed;
		float fvol = Math.Clamp( m_flVolume * fpct, 0f, 1f );          // slowdown volume ramps down to 0

		float fpitch = FANPITCHMIN + (FANPITCHMAX - FANPITCHMIN) * fpct;

		int pitch = Math.Clamp( FastFloatToSmallInt( fpitch ), 0, 255 );
		if ( pitch == EmitSound_t.PITCH_NORM )
		{
			pitch = EmitSound_t.PITCH_NORM - 1;
		}

		//
		// Update the fan's volume and pitch.
		//
		// CPASAttenuationFilter filter( GetAbsOrigin(), m_flAttenuation ); filter.MakeReliable(); (the engine layer plays to everyone)

		var ep = new EmitSound_t();
		ep.m_nChannel = EmitSound_t.CHAN_STATIC;
		ep.m_pSoundName = m_NoiseRunning ?? "";
		ep.m_flVolume = fvol;
		ep.m_SoundLevel = ATTN_TO_SNDLVL( m_flAttenuation );
		ep.m_nFlags = EmitSound_t.SND_CHANGE_PITCH | EmitSound_t.SND_CHANGE_VOL;
		ep.m_nPitch = pitch;

		EmitSound( ep );
	}

	protected float GetNextMoveInterval()
	{
		if ( m_bStopAtStartPos )
		{
			return TICK_INTERVAL;
		}
		return 0.1f;
	}

	/// <summary>Sets the current speed to the given value and manages the sound effects. flNewSpeed - New speed in degrees per second.</summary>
	public void UpdateSpeed( float flNewSpeed )
	{
		float flOldSpeed = m_flSpeed;
		m_flSpeed = Math.Clamp( flNewSpeed, -m_flMaxSpeed, m_flMaxSpeed );

		if ( m_bStopAtStartPos )
		{
			int checkAxis = 2;
			// See if we got close to the starting orientation
			if ( m_vecMoveAng.P != 0 )
			{
				checkAxis = 0;
			}
			else if ( m_vecMoveAng.Y != 0 )
			{
				checkAxis = 1;
			}

			float angDelta = anglemod( Axis( GetLocalAngles(), checkAxis ) - Axis( m_angStart, checkAxis ) );
			if ( angDelta > 180.0f )
			{
				angDelta -= 360.0f;
			}

			if ( flNewSpeed < 100 )
			{
				if ( flNewSpeed <= 25 && MathF.Abs( angDelta ) < 1.0f )
				{
					m_flTargetSpeed = 0;
					m_bStopAtStartPos = false;
					m_flSpeed = 0.0f;

					SetLocalAngles( m_angStart );
				}
				else if ( MathF.Abs( angDelta ) > 90.0f )
				{
					// Keep rotating at same speed for now
					m_flSpeed = flOldSpeed;
				}
				else
				{
					float minSpeed = MathF.Abs( angDelta );
					if ( minSpeed < 20 )
						minSpeed = 20;

					m_flSpeed = flOldSpeed > 0.0f ? minSpeed : -minSpeed;
				}
			}
		}

		if ( (flOldSpeed == 0) && (m_flSpeed != 0) )
		{
			// Starting to move - emit the sound.
			// CPASAttenuationFilter filter( GetAbsOrigin(), m_flAttenuation ); filter.MakeReliable();

			var ep = new EmitSound_t();
			ep.m_nChannel = EmitSound_t.CHAN_STATIC;
			ep.m_pSoundName = m_NoiseRunning ?? "";
			ep.m_flVolume = 0.01f;
			ep.m_SoundLevel = ATTN_TO_SNDLVL( m_flAttenuation );
			ep.m_nPitch = FANPITCHMIN;

			EmitSound( ep );
			RampPitchVol();
		}
		else if ( (flOldSpeed != 0) && (m_flSpeed == 0) )
		{
			// Stopping - stop the sound.
			StopSound( EmitSound_t.CHAN_STATIC, m_NoiseRunning );
		}
		else
		{
			// Changing speed - adjust the pitch and volume.
			RampPitchVol();
		}

		SetLocalAngularVelocity( SourceMath.Mul( m_vecMoveAng, m_flSpeed ) );
	}

	/// <summary>Think function. Accelerates a func_rotating to a higher angular velocity.</summary>
	public void SpinUpMove()
	{
		//
		// Calculate our new speed.
		//
		bool bSpinUpDone = false;
		float flNewSpeed = (float)(MathF.Abs( m_flSpeed ) + 0.2 * m_flMaxSpeed * m_flFanFriction);
		if ( MathF.Abs( flNewSpeed ) >= MathF.Abs( m_flTargetSpeed ) )
		{
			// Reached our target speed.
			flNewSpeed = m_flTargetSpeed;
			bSpinUpDone = !m_bStopAtStartPos;
		}
		else if ( m_flTargetSpeed < 0 )
		{
			// Spinning up in reverse - negate the speed.
			flNewSpeed *= -1;
		}

		//
		// Apply the new speed, adjust sound pitch and volume.
		//
		UpdateSpeed( flNewSpeed );

		//
		// If we've met or exceeded target speed, stop spinning up.
		//
		if ( bSpinUpDone )
		{
			SetMoveDone( RotateMove );
			RotateMove();
		}

		SetMoveDoneTime( GetNextMoveInterval() );
	}

	/// <summary>Decelerates the rotator from a higher speed to a lower one. Returns true if we reached the target speed, false otherwise.</summary>
	protected bool SpinDown( float flTargetSpeed )
	{
		//
		// Bleed off a little speed due to friction.
		//
		bool bSpinDownDone = false;
		float flNewSpeed = (float)(MathF.Abs( m_flSpeed ) - 0.1 * m_flMaxSpeed * m_flFanFriction);
		if ( flNewSpeed < 0 )
		{
			flNewSpeed = 0;
		}

		if ( MathF.Abs( flNewSpeed ) <= MathF.Abs( flTargetSpeed ) )
		{
			// Reached our target speed.
			flNewSpeed = flTargetSpeed;
			bSpinDownDone = !m_bStopAtStartPos;
		}
		else if ( m_flSpeed < 0 )
		{
			// Spinning down in reverse - negate the speed.
			flNewSpeed *= -1;
		}

		//
		// Apply the new speed, adjust sound pitch and volume.
		//
		UpdateSpeed( flNewSpeed );

		//
		// If we've met or exceeded target speed, stop spinning down.
		//
		return bSpinDownDone;
	}

	/// <summary>Think function. Decelerates a func_rotating to a lower angular velocity.</summary>
	public void SpinDownMove()
	{
		//
		// If we've met or exceeded target speed, stop spinning down.
		//
		if ( SpinDown( m_flTargetSpeed ) )
		{
			SetMoveDone( RotateMove );
			RotateMove();
		}
		else
		{
			SetMoveDoneTime( GetNextMoveInterval() );
		}
	}

	/// <summary>Think function for reversing directions. Spins down to zero, then starts spinning up to the target speed.</summary>
	public void ReverseMove()
	{
		if ( SpinDown( 0 ) )
		{
			// We've reached zero - spin back up to the target speed.
			SetTargetSpeed( m_flTargetSpeed );
		}
		else
		{
			SetMoveDoneTime( GetNextMoveInterval() );
		}
	}

	/// <summary>Think function. Called while rotating at a constant angular velocity.</summary>
	public void RotateMove()
	{
		SetMoveDoneTime( 10 );

		if ( m_bStopAtStartPos )
		{
			SetMoveDoneTime( GetNextMoveInterval() );
			int checkAxis = 2;

			// See if we got close to the starting orientation
			if ( m_vecMoveAng.P != 0 )
			{
				checkAxis = 0;
			}
			else if ( m_vecMoveAng.Y != 0 )
			{
				checkAxis = 1;
			}

			float angDelta = anglemod( Axis( GetLocalAngles(), checkAxis ) - Axis( m_angStart, checkAxis ) );
			if ( angDelta > 180.0f )
				angDelta -= 360.0f;

			var avel = GetLocalAngularVelocity();
			// Delta per tick
			var avelpertick = SourceMath.Mul( avel, TICK_INTERVAL );

			if ( MathF.Abs( angDelta ) < MathF.Abs( Axis( avelpertick, checkAxis ) ) )
			{
				SetTargetSpeed( 0 );
				SetLocalAngles( m_angStart );
				m_bStopAtStartPos = false;
			}
		}
	}

	/// <summary>
	/// Used for debug output. Returns the given speed considering our current direction of rotation, so that positive values are
	/// forward and negative values are backward. flSpeed - Angular speed in degrees per second.
	/// </summary>
	protected float GetMoveSpeed( float flSpeed )
	{
		if ( m_vecMoveAng.P != 0 )
		{
			return flSpeed * (float)m_vecMoveAng.P;
		}

		if ( m_vecMoveAng.Y != 0 )
		{
			return flSpeed * (float)m_vecMoveAng.Y;
		}

		return flSpeed * (float)m_vecMoveAng.R;
	}

	/// <summary>Sets a new angular velocity to achieve. flSpeed - Target angular velocity in degrees per second.</summary>
	public void SetTargetSpeed( float flSpeed )
	{
		//
		// Make sure the sign is correct - positive for forward rotation,
		// negative for reverse rotation.
		//
		flSpeed = MathF.Abs( flSpeed );
		if ( m_bReversed )
		{
			flSpeed *= -1;
		}

		m_flTargetSpeed = flSpeed;

		//
		// If we don't accelerate, change to the new speed instantly.
		//
		if ( !HasSpawnFlags( SF_BRUSH_ACCDCC ) )
		{
			UpdateSpeed( m_flTargetSpeed );
			SetMoveDone( RotateMove );
		}
		//
		// Otherwise deal with acceleration/deceleration:
		//
		else
		{
			//
			// Check for reversing directions.
			//
			if ( ((m_flSpeed > 0) && (m_flTargetSpeed < 0)) ||
				((m_flSpeed < 0) && (m_flTargetSpeed > 0)) )
			{
				SetMoveDone( ReverseMove );
			}
			//
			// If we are below the new target speed, spin up to the target speed.
			//
			else if ( MathF.Abs( m_flSpeed ) < MathF.Abs( m_flTargetSpeed ) )
			{
				SetMoveDone( SpinUpMove );
			}
			//
			// If we are above the new target speed, spin down to the target speed.
			//
			else if ( MathF.Abs( m_flSpeed ) > MathF.Abs( m_flTargetSpeed ) )
			{
				SetMoveDone( SpinDownMove );
			}
			//
			// We are already at the new target speed. Just keep rotating.
			//
			else
			{
				SetMoveDone( RotateMove );
			}
		}

		SetMoveDoneTime( GetNextMoveInterval() );
	}

	/// <summary>Called when a rotating brush is used by the player.</summary>
	public void RotatingUse( Entity? pActivator, Entity? pCaller, int useType, float value )
	{
		//
		// If the rotator is spinning, stop it.
		//
		if ( m_flSpeed != 0 )
		{
			SetTargetSpeed( 0 );
		}
		//
		// Rotator is not moving, so start it.
		//
		else
		{
			SetTargetSpeed( m_flMaxSpeed );
		}
	}

	/// <summary>Input handler that reverses the direction of rotation.</summary>
	public void InputReverse( inputdata_t inputdata )
	{
		m_bStopAtStartPos = false;
		m_bReversed = !m_bReversed;
		SetTargetSpeed( m_flSpeed );
	}

	/// <summary>Input handler for setting the speed of the rotator. Float target angular velocity as a ratio of maximum speed [0, 1].</summary>
	public void InputSetSpeed( inputdata_t inputdata )
	{
		m_bStopAtStartPos = false;
		float flSpeed = inputdata.value.Float();
		m_bReversed = flSpeed < 0 ? true : false;
		flSpeed = MathF.Abs( flSpeed );
		SetTargetSpeed( Math.Clamp( flSpeed, 0f, 1f ) * m_flMaxSpeed );
	}

	/// <summary>Input handler to start the rotator spinning.</summary>
	public void InputStart( inputdata_t inputdata )
	{
		m_bStopAtStartPos = false;
		SetTargetSpeed( m_flMaxSpeed );
	}

	/// <summary>Input handler to start the rotator spinning.</summary>
	public void InputStartForward( inputdata_t inputdata )
	{
		m_bReversed = false;
		SetTargetSpeed( m_flMaxSpeed );
	}

	/// <summary>Input handler to start the rotator spinning.</summary>
	public void InputStartBackward( inputdata_t inputdata )
	{
		m_bStopAtStartPos = false;
		m_bReversed = true;
		SetTargetSpeed( m_flMaxSpeed );
	}

	/// <summary>Input handler to stop the rotator from spinning.</summary>
	public void InputStop( inputdata_t inputdata )
	{
		m_bStopAtStartPos = false;
		SetTargetSpeed( 0 );
	}

	public void InputStopAtStartPos( inputdata_t inputdata )
	{
		m_bStopAtStartPos = true;
		SetTargetSpeed( 0 );
		SetMoveDoneTime( GetNextMoveInterval() );
	}

	/// <summary>Starts the rotator if it is still, stops it if it is spinning.</summary>
	public void InputToggle( inputdata_t inputdata )
	{
		if ( m_flSpeed > 0 )
		{
			SetTargetSpeed( 0 );
		}
		else
		{
			SetTargetSpeed( m_flMaxSpeed );
		}
	}

	/// <summary>An entity has blocked the brush.</summary>
	public override void Blocked( Entity pOther )
	{
		TakeDamageInfoFrom( pOther, m_flBlockDamage, DMG_CRUSH );
	}
}
