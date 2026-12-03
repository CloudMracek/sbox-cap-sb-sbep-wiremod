using System;
using Wire.Gmod;
using DamageInfo = Wire.Gmod.DamageInfo;

namespace Wire.Source;

// buttons.cpp / buttons.h (Source SDK 2013 server): implements buttons. Translated: CBaseButton (func_button) and CRotButton (func_rot_button).
// Not translated (no instance on sb_caexian): CMomentaryRotButton (momentary_rot_button), CEnvSpark is spark.cpp's.
// GAP: VPhysicsInitShadow (CreateVPhysics) is the engine layer's collider; DrawDebugTextOverlays (ent_text) has no counterpart.

public class CBaseButton : CBaseToggle
{
	public const int SF_BUTTON_DONTMOVE = 1;
	public const int SF_ROTBUTTON_NOTSOLID = 1;
	public const int SF_BUTTON_TOGGLE = 32;                // button stays pushed until reactivated
	public const int SF_BUTTON_TOUCH_ACTIVATES = 256;      // Button fires when touched.
	public const int SF_BUTTON_DAMAGE_ACTIVATES = 512;     // Button fires when damaged.
	public const int SF_BUTTON_USE_ACTIVATES = 1024;       // Button fires when used.
	public const int SF_BUTTON_LOCKED = 2048;              // Whether the button is initially locked.
	public const int SF_BUTTON_SPARK_IF_OFF = 4096;        // button sparks in OFF state
	public const int SF_BUTTON_JIGGLE_ON_USE_LOCKED = 8192; // whether to jiggle if someone uses us when we're locked

	public enum BUTTON_CODE { BUTTON_NOTHING, BUTTON_ACTIVATE, BUTTON_RETURN, BUTTON_PRESS }

	public Vec3 m_vecMoveDir;

	public bool m_fStayPushed; // button stays pushed in until touched again?
	public bool m_fRotating;   // a rotating button?  default is a sliding button.

	public locksound_t m_ls = new(); // door lock sounds

	public byte m_bLockedSound; // ordinals from entity selection
	public byte m_bLockedSentence;
	public byte m_bUnlockedSound;
	public byte m_bUnlockedSentence;
	public bool m_bLocked;
	public int m_sounds;
	public float m_flUseLockedTime; // Controls how often we fire the OnUseLocked output.

	public bool m_bSolidBsp;

	public string? m_sNoise; // The actual WAV file name of the sound.

	public COutputEvent m_OnDamaged = new();
	public COutputEvent m_OnPressed = new();
	public COutputEvent m_OnUseLocked = new();
	public COutputEvent m_OnIn = new();
	public COutputEvent m_OnOut = new();

	public int m_nState;

	static readonly datamap_t s_DataDesc = new( "CBaseButton", ToggleDataDesc,
		DataDesc.DEFINE_KEYFIELD<CBaseButton>( fieldtype_t.FIELD_VECTOR, "movedir", ( e, v ) => e.m_vecMoveDir = v.Vector3D() ),
		DataDesc.DEFINE_KEYFIELD<CBaseButton>( fieldtype_t.FIELD_INTEGER, "sounds", ( e, v ) => e.m_sounds = v.Int() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CBaseButton>( fieldtype_t.FIELD_VOID, "Lock", ( e, d ) => e.InputLock( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseButton>( fieldtype_t.FIELD_VOID, "Unlock", ( e, d ) => e.InputUnlock( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseButton>( fieldtype_t.FIELD_VOID, "Press", ( e, d ) => e.InputPress( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseButton>( fieldtype_t.FIELD_VOID, "PressIn", ( e, d ) => e.InputPressIn( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseButton>( fieldtype_t.FIELD_VOID, "PressOut", ( e, d ) => e.InputPressOut( d ) ),

		// Outputs
		DataDesc.DEFINE_OUTPUT<CBaseButton>( e => e.m_OnDamaged, "OnDamaged" ),
		DataDesc.DEFINE_OUTPUT<CBaseButton>( e => e.m_OnPressed, "OnPressed" ),
		DataDesc.DEFINE_OUTPUT<CBaseButton>( e => e.m_OnUseLocked, "OnUseLocked" ),
		DataDesc.DEFINE_OUTPUT<CBaseButton>( e => e.m_OnIn, "OnIn" ),
		DataDesc.DEFINE_OUTPUT<CBaseButton>( e => e.m_OnOut, "OnOut" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;
	public static datamap_t ButtonDataDesc => s_DataDesc;

	public override void Precache()
	{
		// get door button sounds, for doors which require buttons to open
		if ( m_bLockedSound != 0 )
		{
			m_ls.sLockedSound = MakeButtonSound( m_bLockedSound );
			PrecacheScriptSound( m_ls.sLockedSound );
		}

		if ( m_bUnlockedSound != 0 )
		{
			m_ls.sUnlockedSound = MakeButtonSound( m_bUnlockedSound );
			PrecacheScriptSound( m_ls.sUnlockedSound );
		}

		// get sentence group names, for doors which are directly 'touched' to open

		switch ( m_bLockedSentence )
		{
			case 1: m_ls.sLockedSentence = "NA"; break; // access denied
			case 2: m_ls.sLockedSentence = "ND"; break; // security lockout
			case 3: m_ls.sLockedSentence = "NF"; break; // blast door
			case 4: m_ls.sLockedSentence = "NFIRE"; break; // fire door
			case 5: m_ls.sLockedSentence = "NCHEM"; break; // chemical door
			case 6: m_ls.sLockedSentence = "NRAD"; break; // radiation door
			case 7: m_ls.sLockedSentence = "NCON"; break; // gen containment
			case 8: m_ls.sLockedSentence = "NH"; break; // maintenance door
			case 9: m_ls.sLockedSentence = "NG"; break; // broken door

			default: m_ls.sLockedSentence = null; break;
		}

		switch ( m_bUnlockedSentence )
		{
			case 1: m_ls.sUnlockedSentence = "EA"; break; // access granted
			case 2: m_ls.sUnlockedSentence = "ED"; break; // security door
			case 3: m_ls.sUnlockedSentence = "EF"; break; // blast door
			case 4: m_ls.sUnlockedSentence = "EFIRE"; break; // fire door
			case 5: m_ls.sUnlockedSentence = "ECHEM"; break; // chemical door
			case 6: m_ls.sUnlockedSentence = "ERAD"; break; // radiation door
			case 7: m_ls.sUnlockedSentence = "ECON"; break; // gen containment
			case 8: m_ls.sUnlockedSentence = "EH"; break; // maintenance door

			default: m_ls.sUnlockedSentence = null; break;
		}

		if ( m_sNoise != null )
		{
			PrecacheScriptSound( m_sNoise );
		}
	}

	/// <summary>Cache user-entity-field values until spawn is called.</summary>
	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		if ( FStrEq( szKeyName, "locked_sound" ) )
		{
			m_bLockedSound = (byte)(int)MapEntities.Atof( szValue );
		}
		else if ( FStrEq( szKeyName, "locked_sentence" ) )
		{
			m_bLockedSentence = (byte)(int)MapEntities.Atof( szValue );
		}
		else if ( FStrEq( szKeyName, "unlocked_sound" ) )
		{
			m_bUnlockedSound = (byte)(int)MapEntities.Atof( szValue );
		}
		else if ( FStrEq( szKeyName, "unlocked_sentence" ) )
		{
			m_bUnlockedSentence = (byte)(int)MapEntities.Atof( szValue );
		}
		else
		{
			return base.KeyValueSrc( szKeyName, szValue );
		}

		return true;
	}

	/// <summary>Locks the button. If locked, the button will play the locked sound when the player tries to use it.</summary>
	public virtual void Lock() => m_bLocked = true;

	/// <summary>Unlocks the button, making it able to be pressed again.</summary>
	public virtual void Unlock() => m_bLocked = false;

	public void InputLock( inputdata_t inputdata ) => Lock();

	public void InputUnlock( inputdata_t inputdata ) => Unlock();

	void EmitNoise()
	{
		EmitSound( new EmitSound_t { m_nChannel = EmitSound_t.CHAN_VOICE, m_pSoundName = m_sNoise!, m_flVolume = 1, m_SoundLevel = EmitSound_t.SNDLVL_NORM } );
	}

	/// <summary>Presses or unpresses the button.</summary>
	public void Press( Entity? pActivator, BUTTON_CODE eCode )
	{
		if ( (eCode == BUTTON_CODE.BUTTON_PRESS) && (m_toggle_state == TOGGLE_STATE.TS_GOING_UP || m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN) )
		{
			return;
		}

		if ( (eCode == BUTTON_CODE.BUTTON_ACTIVATE) && (m_toggle_state == TOGGLE_STATE.TS_GOING_UP || m_toggle_state == TOGGLE_STATE.TS_AT_TOP) )
		{
			return;
		}

		if ( (eCode == BUTTON_CODE.BUTTON_RETURN) && (m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN || m_toggle_state == TOGGLE_STATE.TS_AT_BOTTOM) )
		{
			return;
		}

		// FIXME: consolidate all the button press code into one place!
		if ( m_bLocked )
		{
			// play button locked sound
			CBaseDoor.PlayLockSounds( this, m_ls, true, true );
			return;
		}

		// Temporarily disable the touch function, until movement is finished.
		SetTouch( null );

		if ( ((eCode == BUTTON_CODE.BUTTON_PRESS) && (m_toggle_state == TOGGLE_STATE.TS_AT_TOP)) ||
			 ((eCode == BUTTON_CODE.BUTTON_RETURN) && (m_toggle_state == TOGGLE_STATE.TS_AT_TOP || m_toggle_state == TOGGLE_STATE.TS_GOING_UP)) )
		{
			if ( m_sNoise != null )
			{
				EmitNoise();
			}

			m_OnPressed.FireOutput( pActivator, this );
			ButtonReturn();
		}
		else if ( (eCode == BUTTON_CODE.BUTTON_PRESS) ||
				  ((eCode == BUTTON_CODE.BUTTON_ACTIVATE) && (m_toggle_state == TOGGLE_STATE.TS_AT_BOTTOM || m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN)) )
		{
			m_OnPressed.FireOutput( pActivator, this );
			ButtonActivate();
		}
	}

	/// <summary>Presses the button.</summary>
	public void InputPress( inputdata_t inputdata ) => Press( inputdata.pActivator, BUTTON_CODE.BUTTON_PRESS );

	/// <summary>Presses the button, sending it to the top/pressed position.</summary>
	public void InputPressIn( inputdata_t inputdata ) => Press( inputdata.pActivator, BUTTON_CODE.BUTTON_ACTIVATE );

	/// <summary>Unpresses the button, sending it to the unpressed/bottom position.</summary>
	public void InputPressOut( inputdata_t inputdata ) => Press( inputdata.pActivator, BUTTON_CODE.BUTTON_RETURN );

	/// <summary>We have been damaged. Possibly activate, depending on our flags.</summary>
	public override int OnTakeDamageSrc( DamageInfo info )
	{
		m_OnDamaged.FireOutput( m_hActivator, this );

		// dvsents2: remove obselete health keyvalue from func_button
		if ( !HasSpawnFlags( SF_BUTTON_DAMAGE_ACTIVATES ) && (m_iHealth == 0) )
		{
			return 0;
		}

		BUTTON_CODE code = ButtonResponseToTouch();

		if ( code == BUTTON_CODE.BUTTON_NOTHING )
			return 0;

		m_hActivator = info.GetAttacker();

		// dvsents2: why would activator be NULL here?
		if ( m_hActivator == null )
			return 0;

		if ( m_bLocked )
		{
			return 0;
		}

		// Temporarily disable the touch function, until movement is finished.
		SetTouch( null );

		if ( code == BUTTON_CODE.BUTTON_RETURN )
		{
			if ( m_sNoise != null )
			{
				EmitNoise();
			}

			m_OnPressed.FireOutput( m_hActivator, this );
			ButtonReturn();
		}
		else
		{
			// code == BUTTON_ACTIVATE
			m_OnPressed.FireOutput( m_hActivator, this );
			ButtonActivate();
		}

		return 0;
	}

	public override void SpawnSrc()
	{
		//----------------------------------------------------
		//determine sounds for buttons
		//a sound of 0 should not make a sound
		//----------------------------------------------------
		if ( m_sounds != 0 )
		{
			m_sNoise = MakeButtonSound( m_sounds );
			PrecacheScriptSound( m_sNoise );
		}
		else
		{
			m_sNoise = null;
		}

		Precache();

		if ( HasSpawnFlags( SF_BUTTON_SPARK_IF_OFF ) )// this button should spark in OFF state
		{
			SetThink( ButtonSpark );
			SetNextThink( curtime + 0.5f );// no hurry, make sure everything else spawns
		}

		// Convert movedir from angles to a vector
		var angMoveDir = new Ang( (float)m_vecMoveDir.X, (float)m_vecMoveDir.Y, (float)m_vecMoveDir.Z );
		m_vecMoveDir = SourceMath.AngleVectors( angMoveDir ).Forward;

		SetMoveTypeSrc( MOVETYPE_PUSH );
		SetSolidSrc( SOLID_BSP );
		SetModel( GetModelName() );

		if ( m_flSpeed == 0 )
		{
			m_flSpeed = 40;
		}

		m_takedamage = DAMAGE_YES;

		if ( m_flWait == 0 )
		{
			m_flWait = 1;
		}

		if ( m_flLip == 0 )
		{
			m_flLip = 4;
		}

		m_toggle_state = TOGGLE_STATE.TS_AT_BOTTOM;
		m_vecPosition1 = GetLocalOrigin();

		// Subtract 2 from size because the engine expands bboxes by 1 in all directions making the size too big
		var vecButtonOBB = OBBSize();
		vecButtonOBB = SourceMath.Sub( vecButtonOBB, new Vec3( 2, 2, 2 ) );
		m_vecPosition2 = SourceMath.Add( m_vecPosition1, SourceMath.Mul( m_vecMoveDir, DotProductAbs( m_vecMoveDir, vecButtonOBB ) - m_flLip ) );

		// Is this a non-moving button?
		if ( (SourceMath.Length( SourceMath.Sub( m_vecPosition2, m_vecPosition1 ) ) < 1) || HasSpawnFlags( SF_BUTTON_DONTMOVE ) )
		{
			m_vecPosition2 = m_vecPosition1;
		}

		m_fStayPushed = m_flWait == -1;
		m_fRotating = false;

		if ( HasSpawnFlags( SF_BUTTON_LOCKED ) )
		{
			m_bLocked = true;
		}

		//
		// If using activates the button, set its use function.
		//
		if ( HasSpawnFlags( SF_BUTTON_USE_ACTIVATES ) )
		{
			SetUse( ButtonUse );
		}
		else
		{
			SetUse( null );
		}

		//
		// If touching activates the button, set its touch function.
		//
		if ( HasSpawnFlags( SF_BUTTON_TOUCH_ACTIVATES ) )
		{
			SetTouch( ButtonTouch );
		}
		else
		{
			SetTouch( null );
		}

		CreateVPhysics();
	}

	/// <summary>DotProductAbs( in1, in2 ): the sum of the absolute products.</summary>
	protected static float DotProductAbs( Vec3 a, Vec3 b ) => MathF.Abs( (float)a.X * (float)b.X ) + MathF.Abs( (float)a.Y * (float)b.Y ) + MathF.Abs( (float)a.Z * (float)b.Z );

	public virtual bool CreateVPhysics()
	{
		// VPhysicsInitShadow( false, false ); GAP: the engine layer's collider follows the pose
		return true;
	}

	/// <summary>Button sound table. Also used by CBaseDoor to get 'touched' door lock/unlock sounds.</summary>
	public static string MakeButtonSound( int sound ) => $"Buttons.snd{sound}";

	/// <summary>Think function that emits sparks at random intervals.</summary>
	public void ButtonSpark()
	{
		SetThink( ButtonSpark );
		SetNextThink( curtime + 0.1f + g_EventQueue.RandomFloat( 0, 1.5f ) );// spark again at random interval

		g_EventQueue.DoSpark( this, WorldSpaceCenter(), 1, 1, true, Vec3.Zero );
	}

	/// <summary>Called when someone uses us whilst we are locked.</summary>
	public bool OnUseLocked( Entity? pActivator )
	{
		CBaseDoor.PlayLockSounds( this, m_ls, true, true );

		if ( curtime > m_flUseLockedTime )
		{
			m_OnUseLocked.FireOutput( pActivator, this );
			m_flUseLockedTime = curtime + 0.5f;
			return true;
		}

		return false;
	}

	/// <summary>Use function that starts the button moving.</summary>
	public void ButtonUse( Entity? pActivator, Entity? pCaller, int useType, float value )
	{
		// Ignore touches if button is moving, or pushed-in and waiting to auto-come-out.
		// UNDONE: Should this use ButtonResponseToTouch() too?
		if ( m_toggle_state == TOGGLE_STATE.TS_GOING_UP || m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN )
			return;

		if ( m_bLocked )
		{
			OnUseLocked( pActivator );
			return;
		}

		m_hActivator = pActivator;

		if ( m_toggle_state == TOGGLE_STATE.TS_AT_TOP )
		{
			//
			// If it's a toggle button it can return now. Otherwise, it will either
			// return on its own or will stay pressed indefinitely.
			//
			if ( HasSpawnFlags( SF_BUTTON_TOGGLE ) )
			{
				if ( m_sNoise != null )
				{
					EmitNoise();
				}

				m_OnPressed.FireOutput( m_hActivator, this );
				ButtonReturn();
			}
		}
		else
		{
			m_OnPressed.FireOutput( m_hActivator, this );
			ButtonActivate();
		}
	}

	/// <summary>
	/// Returns a code indicating how the button should respond to being touched:
	/// BUTTON_NOTHING - do nothing, BUTTON_RETURN, BUTTON_ACTIVATE - act as if pressed.
	/// </summary>
	public BUTTON_CODE ButtonResponseToTouch()
	{
		// Ignore touches if button is moving, or pushed-in and waiting to auto-come-out.
		if ( m_toggle_state == TOGGLE_STATE.TS_GOING_UP ||
			m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN ||
			(m_toggle_state == TOGGLE_STATE.TS_AT_TOP && !m_fStayPushed && !HasSpawnFlags( SF_BUTTON_TOGGLE )) )
			return BUTTON_CODE.BUTTON_NOTHING;

		if ( m_toggle_state == TOGGLE_STATE.TS_AT_TOP )
		{
			if ( HasSpawnFlags( SF_BUTTON_TOGGLE ) && !m_fStayPushed )
			{
				return BUTTON_CODE.BUTTON_RETURN;
			}
		}
		else
			return BUTTON_CODE.BUTTON_ACTIVATE;

		return BUTTON_CODE.BUTTON_NOTHING;
	}

	/// <summary>Touch function that activates the button if it responds to touch.</summary>
	public void ButtonTouch( Entity pOther )
	{
		// Ignore touches by anything but players
		if ( !pOther.IsPlayer() )
			return;

		m_hActivator = pOther;

		BUTTON_CODE code = ButtonResponseToTouch();

		if ( code == BUTTON_CODE.BUTTON_NOTHING )
			return;

		if ( !UTIL_IsMasterTriggered( m_sMaster, pOther ) || m_bLocked )
		{
			// play button locked sound
			CBaseDoor.PlayLockSounds( this, m_ls, true, true );
			return;
		}

		// Temporarily disable the touch function, until movement is finished.
		SetTouch( null );

		if ( code == BUTTON_CODE.BUTTON_RETURN )
		{
			if ( m_sNoise != null )
			{
				EmitNoise();
			}

			m_OnPressed.FireOutput( m_hActivator, this );
			ButtonReturn();
		}
		else
		{
			// code == BUTTON_ACTIVATE
			m_OnPressed.FireOutput( m_hActivator, this );
			ButtonActivate();
		}
	}

	/// <summary>Starts the button moving "in/up".</summary>
	public void ButtonActivate()
	{
		if ( m_sNoise != null )
		{
			EmitNoise();
		}

		if ( !UTIL_IsMasterTriggered( m_sMaster, m_hActivator ) || m_bLocked )
		{
			// button is locked, play locked sound
			CBaseDoor.PlayLockSounds( this, m_ls, true, true );
			return;
		}
		else
		{
			// button is unlocked, play unlocked sound
			CBaseDoor.PlayLockSounds( this, m_ls, false, true );
		}

		// ASSERT(m_toggle_state == TS_AT_BOTTOM);
		m_toggle_state = TOGGLE_STATE.TS_GOING_UP;

		SetMoveDone( TriggerAndWait );
		if ( !m_fRotating )
			LinearMove( m_vecPosition2, m_flSpeed );
		else
			AngularMove( m_vecAngle2, m_flSpeed );
	}

	/// <summary>Enables or disables the use capability based on our spawnflags.</summary>
	public override int ObjectCaps()
	{
		return (base.ObjectCaps() & ~FCAP_ACROSS_TRANSITION) |
				(HasSpawnFlags( SF_BUTTON_USE_ACTIVATES ) ? (FCAP_IMPULSE_USE | FCAP_USE_IN_RADIUS) : 0);
	}

	/// <summary>Button has reached the "pressed/top" position. Fire its OnIn output, and pause before returning to "unpressed/bottom".</summary>
	public void TriggerAndWait()
	{
		// ASSERT(m_toggle_state == TS_GOING_UP);

		if ( !UTIL_IsMasterTriggered( m_sMaster, m_hActivator ) || m_bLocked )
		{
			return;
		}

		m_toggle_state = TOGGLE_STATE.TS_AT_TOP;

		//
		// Re-instate touches if the button is of the toggle variety.
		//
		if ( m_fStayPushed || HasSpawnFlags( SF_BUTTON_TOGGLE ) )
		{
			if ( HasSpawnFlags( SF_BUTTON_TOUCH_ACTIVATES ) )
			{
				SetTouch( ButtonTouch );
			}
			else
			{
				// BUGBUG: ALL buttons no longer respond to touch
				SetTouch( null );
			}
		}

		//
		// If button automatically comes back out, start it moving out.
		//
		else
		{
			SetNextThink( curtime + m_flWait );
			SetThink( ButtonReturn );
		}

		m_nState = 1;			// use alternate textures

		m_OnIn.FireOutput( m_hActivator, this );
	}

	/// <summary>Starts the button moving "out/down".</summary>
	public void ButtonReturn()
	{
		// ASSERT(m_toggle_state == TS_AT_TOP);
		m_toggle_state = TOGGLE_STATE.TS_GOING_DOWN;

		SetMoveDone( ButtonBackHome );
		if ( !m_fRotating )
			LinearMove( m_vecPosition1, m_flSpeed );
		else
			AngularMove( m_vecAngle1, m_flSpeed );

		m_nState = 0;			// use normal textures
	}

	/// <summary>Button has returned to the "unpressed/bottom" position. Fire its OnOut output and stop moving.</summary>
	public void ButtonBackHome()
	{
		// ASSERT(m_toggle_state == TS_GOING_DOWN);
		m_toggle_state = TOGGLE_STATE.TS_AT_BOTTOM;

		m_OnOut.FireOutput( m_hActivator, this );

		//
		// Re-instate touch method, movement cycle is complete.
		//
		if ( HasSpawnFlags( SF_BUTTON_TOUCH_ACTIVATES ) )
		{
			SetTouch( ButtonTouch );
		}
		else
		{
			// BUGBUG: ALL buttons no longer respond to touch
			SetTouch( null );
		}

		// reset think for a sparking button
		if ( HasSpawnFlags( SF_BUTTON_SPARK_IF_OFF ) )
		{
			SetThink( ButtonSpark );
			SetNextThink( curtime + 0.5f );// no hurry
		}
	}
}

//
// Rotating button (aka "lever")
//
public class CRotButton : CBaseButton
{
	public override void SpawnSrc()
	{
		//----------------------------------------------------
		//determine sounds for buttons
		//a sound of 0 should not make a sound
		//----------------------------------------------------
		if ( m_sounds != 0 )
		{
			m_sNoise = MakeButtonSound( m_sounds );
			PrecacheScriptSound( m_sNoise );
		}
		else
		{
			m_sNoise = null;
		}

		// set the axis of rotation
		AxisDir();

		// check for clockwise rotation
		if ( HasSpawnFlags( CBaseDoor.SF_DOOR_ROTATE_BACKWARDS ) )
		{
			m_vecMoveAng = SourceMath.Mul( m_vecMoveAng, -1 );
		}

		SetMoveTypeSrc( MOVETYPE_PUSH );

		// #ifdef HL1_DLL SetSolid( SOLID_BSP ) #else
		SetSolidSrc( SOLID_VPHYSICS );
		if ( HasSpawnFlags( SF_ROTBUTTON_NOTSOLID ) )
		{
			// AddEFlags( EFL_USE_PARTITION_WHEN_NOT_SOLID );
			AddSolidFlags( FSOLID_NOT_SOLID );
		}

		SetModel( GetModelName() );

		if ( m_flSpeed == 0 )
			m_flSpeed = 40;

		if ( m_flWait == 0 )
			m_flWait = 1;

		if ( m_iHealth > 0 )
		{
			m_takedamage = DAMAGE_YES;
		}

		m_toggle_state = TOGGLE_STATE.TS_AT_BOTTOM;
		m_vecAngle1 = GetLocalAngles();
		m_vecAngle2 = SourceMath.Add( GetLocalAngles(), SourceMath.Mul( m_vecMoveAng, m_flMoveDistance ) );
		// ASSERTSZ(m_vecAngle1 != m_vecAngle2, "rotating button start/end positions are equal\n");

		m_fStayPushed = m_flWait == -1;
		m_fRotating = true;

		SetUse( ButtonUse );

		//
		// If touching activates the button, set its touch function.
		//
		if ( !HasSpawnFlags( SF_BUTTON_TOUCH_ACTIVATES ) )
		{
			SetTouch( null );
		}
		else
		{
			SetTouch( ButtonTouch );
		}

		CreateVPhysics();
	}
}
