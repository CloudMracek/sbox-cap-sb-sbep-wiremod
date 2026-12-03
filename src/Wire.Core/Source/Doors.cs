using System;
using Wire.Gmod;
using DamageInfo = Wire.Gmod.DamageInfo;

namespace Wire.Source;

// doors.cpp / doors.h (Source SDK 2013 server): implements two types of doors: linear and rotating.
// GAP: VPhysicsInitShadow (CreateVPhysics) and the collision groups (SF_DOOR_NONSOLID_TO_PLAYER, ignoredebris) are the engine layer's;
// the door keeps the flags and the solid type it would set. SENTENCEG_PlaySequentialSz (the HL2 sentence groups of locked_sentence /
// unlocked_sentence) has no S&box counterpart and is not played; the map sets both to 0. Area portals (UpdateAreaPortals) are looked
// up and Used as the original does; the map has no func_areaportal. func_water's fluid controller is not translated.

/// <summary>locksound_t (locksounds.h): sounds that doors and buttons make when locked/unlocked.</summary>
public sealed class locksound_t
{
	public string? sLockedSound;      // sound a door makes when it's locked
	public string? sLockedSentence;   // sentence group played when door is locked
	public string? sUnlockedSound;    // sound a door makes when it's unlocked
	public string? sUnlockedSentence; // sentence group played when door is unlocked

	public int iLockedSentence;   // which sentence in sentence group to play next
	public int iUnlockedSentence; // which sentence in sentence group to play next

	public float flwaitSound;    // time delay between playing consecutive 'locked/unlocked' sounds
	public float flwaitSentence; // time delay between playing consecutive sentences
	public bool bEOFLocked;      // true if hit end of list of locked sentences
	public bool bEOFUnlocked;    // true if hit end of list of unlocked sentences
}

public class CBaseDoor : CBaseToggle
{
	//Since I'm here, might as well explain how these work.  Base.fgd is the file that connects
	//flags to entities.  It is full of lines with this number, a label, and a default value.
	//Voila, dynamicly generated checkboxes on the Flags tab of Entity Properties.

	// doors
	public const int SF_DOOR_ROTATE_YAW = 0;            // yaw by default
	public const int SF_DOOR_START_OPEN_OBSOLETE = 1;
	public const int SF_DOOR_ROTATE_BACKWARDS = 2;
	public const int SF_DOOR_NONSOLID_TO_PLAYER = 4;
	public const int SF_DOOR_PASSABLE = 8;
	public const int SF_DOOR_ONEWAY = 16;
	public const int SF_DOOR_NO_AUTO_RETURN = 32;
	// SF_DOOR_ROTATE_ROLL 64, SF_DOOR_ROTATE_PITCH 128: CBaseToggle
	public const int SF_DOOR_PUSE = 256;                // door can be opened by player's use button.
	public const int SF_DOOR_NONPCS = 512;              // NPC can't open
	public const int SF_DOOR_PTOUCH = 1024;             // player touch opens
	public const int SF_DOOR_LOCKED = 2048;             // Door is initially locked
	public const int SF_DOOR_SILENT = 4096;             // Door plays no audible sound, and does not alert NPCs when opened
	public const int SF_DOOR_USE_CLOSES = 8192;         // Door can be +used to close before its autoreturn delay has expired.
	public const int SF_DOOR_SILENT_TO_NPCS = 16384;    // Does not alert NPC's when opened.
	public const int SF_DOOR_IGNORE_USE = 32768;        // Completely ignores player +use commands.
	public const int SF_DOOR_NEW_USE_RULES = 65536;     // For func_door entities, behave more like prop_door_rotating with respect to +USE (changelist 242482)

	// enum FuncDoorSpawnPos_t
	public const int FUNC_DOOR_SPAWN_CLOSED = 0, FUNC_DOOR_SPAWN_OPEN = 1;

	const string CLOSE_AREAPORTAL_THINK_CONTEXT = "CloseAreaportalThink";

	public Vec3 m_vecMoveDir;       // The direction of motion for linear moving doors.
	public locksound_t m_ls = new(); // door lock sounds
	public byte m_bLockedSentence;
	public byte m_bUnlockedSentence;
	public bool m_bForceClosed;     // If set, always close, even if we're blocked.
	public bool m_bDoorGroup;
	public bool m_bLocked;          // Whether the door is locked
	public bool m_bIgnoreDebris;
	public bool m_bIgnoreNonPlayerEntsOnBlock; // Non-player entities should never block.  This variable needs more letters.
	public int m_eSpawnPosition;
	public float m_flBlockDamage;   // Damage inflicted when blocked.
	public string? m_NoiseMoving;   //Start/Looping sound
	public string? m_NoiseArrived;  //End sound
	public string? m_NoiseMovingClosed;  //Start/Looping sound
	public string? m_NoiseArrivedClosed; //End sound
	public string? m_ChainTarget;   ///< Entity name to pass Touch and Use events to
	public float m_flWaveHeight;

	// Outputs
	public COutputEvent m_OnBlockedClosing = new();   // Triggered when the door becomes blocked while closing.
	public COutputEvent m_OnBlockedOpening = new();   // Triggered when the door becomes blocked while opening.
	public COutputEvent m_OnUnblockedClosing = new(); // Triggered when the door becomes unblocked while closing.
	public COutputEvent m_OnUnblockedOpening = new(); // Triggered when the door becomes unblocked while opening.
	public COutputEvent m_OnFullyClosed = new();      // Triggered when the door reaches the fully closed position.
	public COutputEvent m_OnFullyOpen = new();        // Triggered when the door reaches the fully open position.
	public COutputEvent m_OnClose = new();            // Triggered when the door is told to close.
	public COutputEvent m_OnOpen = new();             // Triggered when the door is told to open.
	public COutputEvent m_OnLockedUse = new();        // Triggered when the user tries to open a locked door.

	public bool m_bLoopMoveSound; // Move sound loops until stopped
	bool m_isChaining;

	static readonly datamap_t s_DataDesc = new( "CBaseDoor", ToggleDataDesc,
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_VECTOR, "movedir", ( e, v ) => e.m_vecMoveDir = v.Vector3D() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_SOUNDNAME, "noise1", ( e, v ) => e.m_NoiseMoving = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_SOUNDNAME, "noise2", ( e, v ) => e.m_NoiseArrived = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_SOUNDNAME, "startclosesound", ( e, v ) => e.m_NoiseMovingClosed = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_SOUNDNAME, "closesound", ( e, v ) => e.m_NoiseArrivedClosed = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_STRING, "chainstodoor", ( e, v ) => e.m_ChainTarget = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_SOUNDNAME, "locked_sound", ( e, v ) => e.m_ls.sLockedSound = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_SOUNDNAME, "unlocked_sound", ( e, v ) => e.m_ls.sUnlockedSound = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_FLOAT, "WaveHeight", ( e, v ) => e.m_flWaveHeight = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_FLOAT, "dmg", ( e, v ) => e.m_flBlockDamage = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_INTEGER, "spawnpos", ( e, v ) => e.m_eSpawnPosition = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_BOOLEAN, "forceclosed", ( e, v ) => e.m_bForceClosed = v.Bool() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_BOOLEAN, "loopmovesound", ( e, v ) => e.m_bLoopMoveSound = v.Bool() ),
		DataDesc.DEFINE_KEYFIELD<CBaseDoor>( fieldtype_t.FIELD_BOOLEAN, "ignoredebris", ( e, v ) => e.m_bIgnoreDebris = v.Bool() ),

		DataDesc.DEFINE_INPUTFUNC<CBaseDoor>( fieldtype_t.FIELD_VOID, "Open", ( e, d ) => e.InputOpen( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseDoor>( fieldtype_t.FIELD_VOID, "Close", ( e, d ) => e.InputClose( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseDoor>( fieldtype_t.FIELD_VOID, "Toggle", ( e, d ) => e.InputToggle( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseDoor>( fieldtype_t.FIELD_VOID, "Lock", ( e, d ) => e.InputLock( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseDoor>( fieldtype_t.FIELD_VOID, "Unlock", ( e, d ) => e.InputUnlock( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseDoor>( fieldtype_t.FIELD_FLOAT, "SetSpeed", ( e, d ) => e.InputSetSpeed( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseDoor>( fieldtype_t.FIELD_FLOAT, "SetToggleState", ( e, d ) => e.InputSetToggleState( d ) ),

		DataDesc.DEFINE_OUTPUT<CBaseDoor>( e => e.m_OnBlockedOpening, "OnBlockedOpening" ),
		DataDesc.DEFINE_OUTPUT<CBaseDoor>( e => e.m_OnBlockedClosing, "OnBlockedClosing" ),
		DataDesc.DEFINE_OUTPUT<CBaseDoor>( e => e.m_OnUnblockedOpening, "OnUnblockedOpening" ),
		DataDesc.DEFINE_OUTPUT<CBaseDoor>( e => e.m_OnUnblockedClosing, "OnUnblockedClosing" ),
		DataDesc.DEFINE_OUTPUT<CBaseDoor>( e => e.m_OnFullyClosed, "OnFullyClosed" ),
		DataDesc.DEFINE_OUTPUT<CBaseDoor>( e => e.m_OnFullyOpen, "OnFullyOpen" ),
		DataDesc.DEFINE_OUTPUT<CBaseDoor>( e => e.m_OnClose, "OnClose" ),
		DataDesc.DEFINE_OUTPUT<CBaseDoor>( e => e.m_OnOpen, "OnOpen" ),
		DataDesc.DEFINE_OUTPUT<CBaseDoor>( e => e.m_OnLockedUse, "OnLockedUse" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;
	public static datamap_t DoorDataDesc => s_DataDesc;

	const float DOOR_SENTENCEWAIT = 6;
	const float DOOR_SOUNDWAIT = 1;
	const float BUTTON_SOUNDWAIT = 0.5f;

	public override int ObjectCaps()
	{
		int flags = base.ObjectCaps();
		if ( HasSpawnFlags( SF_DOOR_PUSE ) ) return flags | FCAP_IMPULSE_USE | FCAP_USE_IN_RADIUS;
		return flags;
	}

	public virtual bool IsRotatingDoor() => false;
	public bool ShouldLoopMoveSound() => m_bLoopMoveSound;

	/// <summary>
	/// play door or button locked or unlocked sounds.
	/// NOTE: this routine is shared by doors and buttons
	/// flocked - if true, play 'door is locked' sound, otherwise play 'door is unlocked' sound.
	/// </summary>
	public static void PlayLockSounds( CBaseEntity pEdict, locksound_t pls, bool flocked, bool fbutton )
	{
		if ( pEdict.HasSpawnFlags( SF_DOOR_SILENT ) ) return;

		float flsoundwait = fbutton ? BUTTON_SOUNDWAIT : DOOR_SOUNDWAIT;
		float curtime = pEdict.curtime;

		if ( flocked )
		{
			bool fplaysound = (!string.IsNullOrEmpty( pls.sLockedSound ) && curtime > pls.flwaitSound);
			bool fplaysentence = (!string.IsNullOrEmpty( pls.sLockedSentence ) && !pls.bEOFLocked && curtime > pls.flwaitSentence);
			float fvol = (fplaysound && fplaysentence) ? 0.25f : 1.0f;

			// if there is a locked sound, and we've debounced, play sound
			if ( fplaysound )
			{
				// play 'door locked' sound
				pEdict.EmitSound( new EmitSound_t { m_nChannel = EmitSound_t.CHAN_ITEM, m_pSoundName = pls.sLockedSound!, m_flVolume = fvol, m_SoundLevel = EmitSound_t.SNDLVL_NORM } );
				pls.flwaitSound = curtime + flsoundwait;
			}

			// if there is a sentence, we've not played all in list, and we've debounced, play sound
			if ( fplaysentence )
			{
				// play next 'door locked' sentence in group
				int iprev = pls.iLockedSentence;
				pls.iLockedSentence = SENTENCEG_PlaySequentialSz( pEdict, pls.sLockedSentence!, pls.iLockedSentence );
				pls.iUnlockedSentence = 0;

				// make sure we don't keep calling last sentence in list
				pls.bEOFLocked = (iprev == pls.iLockedSentence);
				pls.flwaitSentence = curtime + DOOR_SENTENCEWAIT;
			}
		}
		else
		{
			// UNLOCKED SOUND
			bool fplaysound = (!string.IsNullOrEmpty( pls.sUnlockedSound ) && curtime > pls.flwaitSound);
			bool fplaysentence = (!string.IsNullOrEmpty( pls.sUnlockedSentence ) && !pls.bEOFUnlocked && curtime > pls.flwaitSentence);
			float fvol;

			// if playing both sentence and sound, lower sound volume so we hear sentence
			fvol = (fplaysound && fplaysentence) ? 0.25f : 1.0f;

			// play 'door unlocked' sound if set
			if ( fplaysound )
			{
				pEdict.EmitSound( new EmitSound_t { m_nChannel = EmitSound_t.CHAN_ITEM, m_pSoundName = pls.sUnlockedSound!, m_flVolume = fvol, m_SoundLevel = EmitSound_t.SNDLVL_NORM } );
				pls.flwaitSound = curtime + flsoundwait;
			}

			// play next 'door unlocked' sentence in group
			if ( fplaysentence )
			{
				int iprev = pls.iUnlockedSentence;
				pls.iUnlockedSentence = SENTENCEG_PlaySequentialSz( pEdict, pls.sUnlockedSentence!, pls.iUnlockedSentence );
				pls.iLockedSentence = 0;

				// make sure we don't keep calling last sentence in list
				pls.bEOFUnlocked = (iprev == pls.iUnlockedSentence);
				pls.flwaitSentence = curtime + DOOR_SENTENCEWAIT;
			}
		}
	}

	/// <summary>SENTENCEG_PlaySequentialSz( edict, group, 0.85, SNDLVL_NORM, 0, 100, ipick, FALSE ). GAP: no sentence groups in S&amp;box;
	/// returns ipick unchanged (as the engine does when the group is not found), so the EOF latch stops further tries.</summary>
	static int SENTENCEG_PlaySequentialSz( CBaseEntity e, string szgroupname, int ipick ) => ipick;

	/// <summary>Cache user-entity-field values until spawn is called.</summary>
	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		if ( FStrEq( szKeyName, "locked_sentence" ) )
		{
			m_bLockedSentence = (byte)(int)MapEntities.Atof( szValue );
		}
		else if ( FStrEq( szKeyName, "unlocked_sentence" ) )
		{
			m_bUnlockedSentence = (byte)(int)MapEntities.Atof( szValue );
		}
		else
			return base.KeyValueSrc( szKeyName, szValue );

		return true;
	}

	public override void SpawnSrc()
	{
		Precache();

		if ( GetParent() != null && GetRootMoveParent().GetSolid() == SOLID_BSP )
		{
			SetSolidSrc( SOLID_BSP );
		}
		else
		{
			SetSolidSrc( SOLID_VPHYSICS );
		}

		// Convert movedir from angles to a vector
		var angMoveDir = new Ang( (float)m_vecMoveDir.X, (float)m_vecMoveDir.Y, (float)m_vecMoveDir.Z );
		m_vecMoveDir = SourceMath.AngleVectors( angMoveDir ).Forward;

		SetModel( GetModelName() );

		m_vecPosition1 = GetLocalOrigin();

		// Subtract 2 from size because the engine expands bboxes by 1 in all directions making the size too big
		var vecOBB = OBBSize();
		vecOBB = SourceMath.Sub( vecOBB, new Vec3( 2, 2, 2 ) );
		m_vecPosition2 = SourceMath.Add( m_vecPosition1, SourceMath.Mul( m_vecMoveDir, DotProductAbs( m_vecMoveDir, vecOBB ) - m_flLip ) );

		if ( !IsRotatingDoor() )
		{
			if ( (m_eSpawnPosition == FUNC_DOOR_SPAWN_OPEN) || HasSpawnFlags( SF_DOOR_START_OPEN_OBSOLETE ) )
			{   // swap pos1 and pos2, put door at pos2
				UTIL_SetOrigin( m_vecPosition2 );
				m_toggle_state = TOGGLE_STATE.TS_AT_TOP;
			}
			else
			{
				m_toggle_state = TOGGLE_STATE.TS_AT_BOTTOM;
			}
		}

		if ( HasSpawnFlags( SF_DOOR_LOCKED ) )
		{
			m_bLocked = true;
		}

		SetMoveTypeSrc( MOVETYPE_PUSH );

		if ( m_flSpeed == 0 )
		{
			m_flSpeed = 100;
		}

		SetTouch( DoorTouch );

		if ( !FClassnameIs( this, "func_water" ) )
		{
			if ( HasSpawnFlags( SF_DOOR_PASSABLE ) )
			{
				//normal door
				AddSolidFlags( FSOLID_NOT_SOLID ); // AddEFlags( EFL_USE_PARTITION_WHEN_NOT_SOLID )
			}

			if ( HasSpawnFlags( SF_DOOR_NONSOLID_TO_PLAYER ) )
			{
				SetCollisionGroup( COLLISION_GROUP_PASSABLE_DOOR );
				// HACKHACK: Set this hoping that any children of the door that get blocked by the player
				// will get fixed up by vphysics
				// NOTE: We could decouple this as a separate behavior, but managing player collisions is already complex enough.
				// NOTE: This is necessary to prevent the player from blocking the wrecked train car in ep2_outland_01
				// AddFlag( FL_UNBLOCKABLE_BY_PLAYER ); GAP: no blocking, see BaseEntity.cs
			}
			if ( m_bIgnoreDebris )
			{
				// both of these flags want to set the collision group and
				// there isn't a combo group
				if ( HasSpawnFlags( SF_DOOR_NONSOLID_TO_PLAYER ) )
				{
					g_EventQueue.DevMsg( $"Door {GetDebugName()} with conflicting collision settings, removing ignoredebris" );
				}
				else
				{
					SetCollisionGroup( COLLISION_GROUP_INTERACTIVE );
				}
			}
		}

		if ( (m_eSpawnPosition == FUNC_DOOR_SPAWN_OPEN) && HasSpawnFlags( SF_DOOR_START_OPEN_OBSOLETE ) )
		{
			g_EventQueue.DevMsg( $"Door {GetDebugName()} using obsolete 'Start Open' spawnflag with 'Spawn Position' set to 'Open'. Reverting to old behavior." );
		}

		CreateVPhysics();

		m_bIgnoreNonPlayerEntsOnBlock = false;
	}

	/// <summary>DotProductAbs( in1, in2 ): the sum of the absolute products.</summary>
	static float DotProductAbs( Vec3 a, Vec3 b ) => MathF.Abs( (float)a.X * (float)b.X ) + MathF.Abs( (float)a.Y * (float)b.Y ) + MathF.Abs( (float)a.Z * (float)b.Z );

	public void MovingSoundThink()
	{
		var ep = new EmitSound_t { m_nChannel = EmitSound_t.CHAN_STATIC };
		if ( string.IsNullOrEmpty( m_NoiseMovingClosed ) || m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN || m_toggle_state == TOGGLE_STATE.TS_AT_BOTTOM )
		{
			ep.m_pSoundName = m_NoiseMoving ?? "";
		}
		else
		{
			ep.m_pSoundName = m_NoiseMovingClosed!;
		}
		ep.m_flVolume = 1;
		ep.m_SoundLevel = EmitSound_t.SNDLVL_NORM;

		EmitSound( ep );

		//Only loop sounds in HL1 to maintain HL2 behavior
		if ( ShouldLoopMoveSound() )
		{
			float duration = g_EventQueue.GetSoundDuration( ep.m_pSoundName );
			SetContextThink( MovingSoundThink, curtime + duration, "MovingSound" );
		}
	}

	public void StartMovingSound() => MovingSoundThink();

	public virtual void StopMovingSound()
	{
		SetContextThink( null, curtime, "MovingSound" );
		string? pSoundName;
		if ( string.IsNullOrEmpty( m_NoiseMovingClosed ) || m_toggle_state == TOGGLE_STATE.TS_GOING_UP || m_toggle_state == TOGGLE_STATE.TS_AT_TOP )
		{
			pSoundName = m_NoiseMoving;
		}
		else
		{
			pSoundName = m_NoiseMovingClosed;
		}
		StopSound( EmitSound_t.CHAN_STATIC, pSoundName );
	}

	public virtual bool ShouldSavePhysics() => !FClassnameIs( this, "func_water" ); // don't save physics if you're func_water

	public virtual bool CreateVPhysics()
	{
		if ( !FClassnameIs( this, "func_water" ) )
		{
			//normal door
			// NOTE: Create this even when the door is not solid to support constraints.
			// VPhysicsInitShadow( false, false ); GAP: the engine layer's collider follows the pose
		}
		else
		{
			// special contents
			SetSpawnFlagsBits( SF_DOOR_SILENT ); // water is silent for now
			// GAP: AddSolidFlags( FSOLID_VOLUME_CONTENTS ), VPhysicsInitShadow and physenv->CreateFluidController (CONTENTS_WATER)
		}
		return true;
	}

	void SetSpawnFlagsBits( int bits ) => m_spawnflags |= bits;

	public override void ActivateSrc()
	{
		base.ActivateSrc();

		var pDoorList = new CBaseDoor[64];
		m_bDoorGroup = true;

		// force movement groups to sync!!!
		int doorCount = GetDoorMovementGroup( pDoorList, pDoorList.Length );
		for ( int i = 0; i < doorCount; i++ )
		{
			if ( pDoorList[i].m_vecMoveDir == m_vecMoveDir )
			{
				bool error = false;
				if ( pDoorList[i].IsRotatingDoor() )
				{
					error = pDoorList[i].GetLocalAngles() != GetLocalAngles();
				}
				else
				{
					error = pDoorList[i].GetLocalOrigin() != GetLocalOrigin();
				}
				if ( error )
				{
					// don't do group blocking
					m_bDoorGroup = false;
				}
			}
		}

		switch ( m_toggle_state )
		{
			case TOGGLE_STATE.TS_AT_TOP:
				UpdateAreaPortals( true );
				break;
			case TOGGLE_STATE.TS_AT_BOTTOM:
				UpdateAreaPortals( false );
				break;
		}
	}

	// This is ONLY used by the node graph to test movement through a door
	public void InputSetToggleState( inputdata_t inputdata ) => SetToggleState( inputdata.value.Int() );

	public virtual void SetToggleState( int state )
	{
		if ( state == (int)TOGGLE_STATE.TS_AT_TOP )
			UTIL_SetOrigin( m_vecPosition2 );
		else
			UTIL_SetOrigin( m_vecPosition1 );
	}

	public override void Precache()
	{
		//Fill in a default value if necessary
		if ( IsRotatingDoor() )
		{
			UTIL_ValidateSoundName( ref m_NoiseMoving, "RotDoorSound.DefaultMove" );
			UTIL_ValidateSoundName( ref m_NoiseArrived, "RotDoorSound.DefaultArrive" );
			UTIL_ValidateSoundName( ref m_ls.sLockedSound, "RotDoorSound.DefaultLocked" );
			UTIL_ValidateSoundName( ref m_ls.sUnlockedSound, "DoorSound.Null" );
		}
		else
		{
			UTIL_ValidateSoundName( ref m_NoiseMoving, "DoorSound.DefaultMove" );
			UTIL_ValidateSoundName( ref m_NoiseArrived, "DoorSound.DefaultArrive" );
			UTIL_ValidateSoundName( ref m_ls.sLockedSound, "DoorSound.DefaultLocked" );
			UTIL_ValidateSoundName( ref m_ls.sUnlockedSound, "DoorSound.Null" );
		}

		//Precache them all
		PrecacheScriptSound( m_NoiseMoving );
		PrecacheScriptSound( m_NoiseArrived );
		PrecacheScriptSound( m_NoiseMovingClosed );
		PrecacheScriptSound( m_NoiseArrivedClosed );
		PrecacheScriptSound( m_ls.sLockedSound );
		PrecacheScriptSound( m_ls.sUnlockedSound );

		//Get sentence group names, for doors which are directly 'touched' to open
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
	}

	/// <summary>Doors not tied to anything (e.g. button, another door) can be touched, to make them activate.</summary>
	public void DoorTouch( Entity pOther )
	{
		if ( !string.IsNullOrEmpty( m_ChainTarget ) ) ChainTouch( pOther );

		// Ignore touches by anything but players.
		if ( !pOther.IsPlayer() ) return;

		// If door is not opened by touch, do nothing.
		if ( !HasSpawnFlags( SF_DOOR_PTOUCH ) ) return;

		// If door has master, and it's not ready to trigger,
		// play 'locked' sound.
		if ( !string.IsNullOrEmpty( m_sMaster ) && !UTIL_IsMasterTriggered( m_sMaster, pOther ) )
		{
			PlayLockSounds( this, m_ls, true, false );
		}

		if ( m_bLocked )
		{
			m_OnLockedUse.FireOutput( pOther, pOther );
			PlayLockSounds( this, m_ls, true, false );
			return;
		}

		// Remember who activated the door.
		m_hActivator = pOther;

		if ( DoorActivate() != 0 )
		{
			// Temporarily disable the touch function, until movement is finished.
			SetTouch( null );
		}
	}

	/// <summary>Delays turning off area portals when closing doors to prevent visual artifacts</summary>
	void CloseAreaPortalsThink()
	{
		UpdateAreaPortals( false );
		SetContextThink( null, curtime, CLOSE_AREAPORTAL_THINK_CONTEXT );
	}

	public void UpdateAreaPortals( bool isOpen )
	{
		// cancel pending close
		SetContextThink( null, curtime, CLOSE_AREAPORTAL_THINK_CONTEXT );

		if ( IsRotatingDoor() && HasSpawnFlags( SF_DOOR_START_OPEN_OBSOLETE ) ) // logic inverted when using rot doors that start open
			isOpen = !isOpen;

		var name = GetEntityName();
		if ( name.Length == 0 ) return;

		CBaseEntity? pPortal = null;
		while ( (pPortal = gEntList.FindEntityByClassname( pPortal, "func_areaportal" )) != null )
		{
			if ( pPortal.HasTarget( name ) )
			{
				// USE_ON means open the portal, off means close it
				pPortal.Use( this, this, isOpen ? USE_ON : USE_OFF, 0 );
			}
		}
	}

	/// <summary>Called when the player uses the door.</summary>
	public override void Use( Entity? pActivator, Entity? pCaller, int useType, float value )
	{
		m_hActivator = pActivator;

		if ( !string.IsNullOrEmpty( m_ChainTarget ) ) ChainUse();

		// We can't +use this if it can't be +used
		if ( m_hActivator != null && m_hActivator.IsPlayer() && HasSpawnFlags( SF_DOOR_PUSE ) == false )
		{
			PlayLockSounds( this, m_ls, true, false );
			return;
		}

		bool bAllowUse = false;

		// if not ready to be used, ignore "use" command.
		if ( HasSpawnFlags( SF_DOOR_NEW_USE_RULES ) )
		{
			//New behavior:
			// If not ready to be used, ignore "use" command.
			// Allow use in these cases:
			//		- when the door is closed/closing
			//		- when the door is open/opening and can be manually closed
			if ( (m_toggle_state == TOGGLE_STATE.TS_AT_BOTTOM || m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN) || (HasSpawnFlags( SF_DOOR_NO_AUTO_RETURN ) && (m_toggle_state == TOGGLE_STATE.TS_AT_TOP || m_toggle_state == TOGGLE_STATE.TS_GOING_UP)) )
				bAllowUse = true;
		}
		else
		{
			// Legacy behavior:
			if ( m_toggle_state == TOGGLE_STATE.TS_AT_BOTTOM || (HasSpawnFlags( SF_DOOR_NO_AUTO_RETURN ) && m_toggle_state == TOGGLE_STATE.TS_AT_TOP) )
				bAllowUse = true;
		}

		if ( bAllowUse )
		{
			if ( m_bLocked )
			{
				m_OnLockedUse.FireOutput( pActivator, pCaller );
				PlayLockSounds( this, m_ls, true, false );
			}
			else
			{
				DoorActivate();
			}
		}
	}

	/// <summary>Passes Use along to certain named doors.</summary>
	void ChainUse()
	{
		if ( m_isChaining ) return;

		CBaseEntity? ent = null;
		while ( (ent = gEntList.FindEntityByName( ent, m_ChainTarget, null )) != null )
		{
			if ( ent == this ) continue;

			if ( ent is CBaseDoor door )
			{
				door.m_isChaining = true;
				door.Use( m_hActivator, null, USE_TOGGLE, 0.0f ); // only the first param is used
				door.m_isChaining = false;
			}
		}
	}

	/// <summary>Passes Touch along to certain named doors.</summary>
	void ChainTouch( Entity pOther )
	{
		if ( m_isChaining ) return;

		CBaseEntity? ent = null;
		while ( (ent = gEntList.FindEntityByName( ent, m_ChainTarget, null )) != null )
		{
			if ( ent == this ) continue;

			if ( ent is CBaseDoor door )
			{
				door.m_isChaining = true;
				door.Touch( pOther );
				door.m_isChaining = false;
			}
		}
	}

	/// <summary>Closes the door if it is not already closed.</summary>
	public void InputClose( inputdata_t inputdata )
	{
		if ( m_toggle_state != TOGGLE_STATE.TS_AT_BOTTOM )
		{
			DoorGoDown();
		}
	}

	/// <summary>Input handler that locks the door.</summary>
	public void InputLock( inputdata_t inputdata ) => Lock();

	/// <summary>Opens the door if it is not already open.</summary>
	public void InputOpen( inputdata_t inputdata )
	{
		if ( m_toggle_state != TOGGLE_STATE.TS_AT_TOP && m_toggle_state != TOGGLE_STATE.TS_GOING_UP )
		{
			// I'm locked, can't open
			if ( m_bLocked ) return;

			// Play door unlock sounds.
			PlayLockSounds( this, m_ls, false, false );
			DoorGoUp();
		}
	}

	/// <summary>Opens the door if it is not already open.</summary>
	public void InputToggle( inputdata_t inputdata )
	{
		// I'm locked, can't open
		if ( m_bLocked ) return;

		if ( m_toggle_state == TOGGLE_STATE.TS_AT_BOTTOM )
		{
			DoorGoUp();
		}
		else if ( m_toggle_state == TOGGLE_STATE.TS_AT_TOP )
		{
			DoorGoDown();
		}
	}

	/// <summary>Input handler that unlocks the door.</summary>
	public void InputUnlock( inputdata_t inputdata ) => Unlock();

	public void InputSetSpeed( inputdata_t inputdata ) => m_flSpeed = inputdata.value.Float();

	/// <summary>Locks the door so that it cannot be opened.</summary>
	public void Lock() => m_bLocked = true;

	/// <summary>Unlocks the door so that it can be opened.</summary>
	public void Unlock() => m_bLocked = false;

	/// <summary>Causes the door to "do its thing", i.e. start moving, and cascade activation.</summary>
	public int DoorActivate()
	{
		if ( !UTIL_IsMasterTriggered( m_sMaster, m_hActivator ) ) return 0;

		if ( HasSpawnFlags( SF_DOOR_NO_AUTO_RETURN ) && m_toggle_state == TOGGLE_STATE.TS_AT_TOP )
		{
			// door should close
			DoorGoDown();
		}
		else
		{
			// door should open
			// play door unlock sounds
			PlayLockSounds( this, m_ls, false, false );

			if ( m_toggle_state != TOGGLE_STATE.TS_AT_TOP && m_toggle_state != TOGGLE_STATE.TS_GOING_UP )
			{
				DoorGoUp();
			}
		}

		return 1;
	}

	/// <summary>Starts the door going to its "up" position (simply ToggleData->vecPosition2).</summary>
	public void DoorGoUp()
	{
		UpdateAreaPortals( true );
		// It could be going-down, if blocked.

		// emit door moving and stop sounds on CHAN_STATIC so that the multicast doesn't
		// filter them out and leave a client stuck with looping door sounds!
		if ( !HasSpawnFlags( SF_DOOR_SILENT ) )
		{
			// If we're not moving already, start the moving noise
			if ( m_toggle_state != TOGGLE_STATE.TS_GOING_UP && m_toggle_state != TOGGLE_STATE.TS_GOING_DOWN )
			{
				StartMovingSound();
			}
		}

		m_toggle_state = TOGGLE_STATE.TS_GOING_UP;

		SetMoveDone( DoorHitTop );
		if ( IsRotatingDoor() ) // !!! BUGBUG Triggered doors don't work with this yet
		{
			float sign = 1.0f;

			if ( m_hActivator != null )
			{
				if ( !HasSpawnFlags( SF_DOOR_ONEWAY ) && m_vecMoveAng.Y != 0 ) // Y axis rotation, move away from the player
				{
					// Positive is CCW, negative is CW, so make 'sign' 1 or -1 based on which way we want to open.
					// Important note:  All doors face East at all times, and twist their local angle to open.
					//					So you can't look at the door's facing to determine which way to open.

					CalcNearestPoint( m_hActivator.GetPos(), out var nearestPoint );
					var activatorToNearestPoint = nearestPoint - m_hActivator.GetPos();
					activatorToNearestPoint = activatorToNearestPoint with { Z = 0 };

					var activatorToOrigin = GetAbsOrigin() - m_hActivator.GetPos();
					activatorToOrigin = activatorToOrigin with { Z = 0 };

					// Point right hand at door hinge, curl hand towards closest spot on door, if thumb
					// is up, open door CW.  -- Department of Basic Cross Product Understanding for Noobs
					var cross = SourceMath.Cross( activatorToOrigin, activatorToNearestPoint );

					if ( cross.Z > 0.0f )
					{
						sign = -1.0f;
					}
				}
			}
			AngularMove( SourceMath.Mul( m_vecAngle2, sign ), m_flSpeed );
		}
		else
		{
			LinearMove( m_vecPosition2, m_flSpeed );
		}

		//Fire our open ouput
		m_OnOpen.FireOutput( this, this );
	}

	/// <summary>The door has reached the "up" position.  Either go back down, or wait for another activation.</summary>
	public void DoorHitTop()
	{
		if ( !HasSpawnFlags( SF_DOOR_SILENT ) )
		{
			StopMovingSound();

			EmitSound( new EmitSound_t { m_nChannel = EmitSound_t.CHAN_STATIC, m_pSoundName = m_NoiseArrived ?? "", m_flVolume = 1, m_SoundLevel = EmitSound_t.SNDLVL_NORM } );
		}

		m_toggle_state = TOGGLE_STATE.TS_AT_TOP;

		// toggle-doors don't come down automatically, they wait for refire.
		if ( HasSpawnFlags( SF_DOOR_NO_AUTO_RETURN ) )
		{
			// Re-instate touch method, movement is complete
			SetTouch( DoorTouch );
		}
		else
		{
			// In flWait seconds, DoorGoDown will fire, unless wait is -1, then door stays open
			SetMoveDoneTime( m_flWait );
			SetMoveDone( DoorGoDown );

			if ( m_flWait == -1 )
			{
				SetNextThink( TICK_NEVER_THINK );
			}
		}

		if ( HasSpawnFlags( SF_DOOR_START_OPEN_OBSOLETE ) )
		{
			m_OnFullyClosed.FireOutput( this, this );
		}
		else
		{
			m_OnFullyOpen.FireOutput( this, this );
		}
	}

	/// <summary>Starts the door going to its "down" position (simply ToggleData->vecPosition1).</summary>
	public void DoorGoDown()
	{
		if ( !HasSpawnFlags( SF_DOOR_SILENT ) )
		{
			// If we're not moving already, start the moving noise
			if ( m_toggle_state != TOGGLE_STATE.TS_GOING_UP && m_toggle_state != TOGGLE_STATE.TS_GOING_DOWN )
			{
				StartMovingSound();
			}
		}

		m_toggle_state = TOGGLE_STATE.TS_GOING_DOWN;

		SetMoveDone( DoorHitBottom );
		if ( IsRotatingDoor() ) //rotating door
			AngularMove( m_vecAngle1, m_flSpeed );
		else
			LinearMove( m_vecPosition1, m_flSpeed );

		//Fire our closed output
		m_OnClose.FireOutput( this, this );
	}

	/// <summary>The door has reached the "down" position.  Back to quiescence.</summary>
	public void DoorHitBottom()
	{
		if ( !HasSpawnFlags( SF_DOOR_SILENT ) )
		{
			StopMovingSound();

			var ep = new EmitSound_t { m_nChannel = EmitSound_t.CHAN_STATIC };
			if ( string.IsNullOrEmpty( m_NoiseArrivedClosed ) )
				ep.m_pSoundName = m_NoiseArrived ?? "";
			else
				ep.m_pSoundName = m_NoiseArrivedClosed!;
			ep.m_flVolume = 1;
			ep.m_SoundLevel = EmitSound_t.SNDLVL_NORM;

			EmitSound( ep );
		}

		m_toggle_state = TOGGLE_STATE.TS_AT_BOTTOM;

		// Re-instate touch method, cycle is complete
		SetTouch( DoorTouch );

		if ( HasSpawnFlags( SF_DOOR_START_OPEN_OBSOLETE ) )
		{
			m_OnFullyOpen.FireOutput( m_hActivator, this );
		}
		else
		{
			m_OnFullyClosed.FireOutput( m_hActivator, this );
		}

		// Close the area portals just after the door closes, to prevent visual artifacts in multiplayer games
		SetContextThink( CloseAreaPortalsThink, curtime + 0.5f, CLOSE_AREAPORTAL_THINK_CONTEXT );
	}

	// Lists all doors in the same movement group as this one
	public int GetDoorMovementGroup( CBaseDoor[] pDoorList, int listMax )
	{
		int count = 0;
		CBaseEntity? pTarget = null;

		// Block all door pieces with the same targetname here.
		if ( GetEntityName().Length > 0 )
		{
			for (; ; )
			{
				pTarget = gEntList.FindEntityByName( pTarget, GetEntityName(), null );

				if ( pTarget != this )
				{
					if ( pTarget == null ) break;

					if ( pTarget is CBaseDoor pDoor && count < listMax )
					{
						pDoorList[count] = pDoor;
						count++;
					}
				}
			}
		}

		return count;
	}

	/// <summary>Called the first frame that the door is blocked while opening or closing.</summary>
	public override void StartBlocked( Entity pOther )
	{
		//
		// Fire whatever events we need to due to our blocked state.
		//
		if ( m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN )
		{
			m_OnBlockedClosing.FireOutput( pOther, this );
		}
		else
		{
			m_OnBlockedOpening.FireOutput( pOther, this );
		}
	}

	/// <summary>Called every frame when the door is blocked while opening or closing. GAP: PerformPush finds no blockers (BaseEntity.cs).</summary>
	public override void Blocked( Entity pOther )
	{
		// Hurt the blocker a little.
		if ( m_flBlockDamage != 0 )
		{
			// GAP: the EntityPhysics_CreateSolver branch (force closed / negative wait against an undamageable vphysics prop) and
			// pOther->TakeDamage( CTakeDamageInfo( this, this, m_flBlockDamage, DMG_CRUSH ) ) belong to the blocking the engine layer lacks
			TakeDamageInfoFrom( pOther, m_flBlockDamage, DMG_CRUSH );
		}
		// If set, ignore non-player ents that block us.  Mainly of use in multiplayer to prevent exploits.
		else if ( !pOther.IsPlayer() && m_bIgnoreNonPlayerEntsOnBlock )
		{
			return;
		}

		// If we're set to force ourselves closed, keep going
		if ( m_bForceClosed ) return;

		// if a door has a negative wait, it would never come back if blocked,
		// so let it just squash the object to death real fast
		if ( m_flWait >= 0 )
		{
			if ( m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN )
			{
				DoorGoUp();
			}
			else
			{
				DoorGoDown();
			}
		}

		// Block all door pieces with the same targetname here.
		if ( GetEntityName().Length > 0 )
		{
			var pDoorList = new CBaseDoor[64];
			int doorCount = GetDoorMovementGroup( pDoorList, pDoorList.Length );

			for ( int i = 0; i < doorCount; i++ )
			{
				var pDoor = pDoorList[i];

				if ( pDoor.m_flWait >= 0 )
				{
					if ( m_bDoorGroup && pDoor.m_vecMoveDir == m_vecMoveDir && pDoor.GetLocalVelocity() == GetLocalVelocity() && pDoor.GetLocalAngularVelocity() == GetLocalAngularVelocity() )
					{
						// this is the most hacked, evil, bastardized thing I've ever seen. kjb
						if ( !pDoor.IsRotatingDoor() )
						{// set origin to realign normal doors
							pDoor.SetLocalOrigin( GetLocalOrigin() );
							pDoor.SetAbsVelocity( Vec3.Zero );// stop!
						}
						else
						{// set angles to realign rotating doors
							pDoor.SetLocalAngles( GetLocalAngles() );
							pDoor.SetLocalAngularVelocity( Ang.Zero );
						}
					}

					if ( pDoor.m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN )
						pDoor.DoorGoUp();
					else
						pDoor.DoorGoDown();
				}
			}
		}
	}

	/// <summary>Called the first frame that the door is unblocked while opening or closing.</summary>
	public override void EndBlocked()
	{
		//
		// Fire whatever events we need to due to our unblocked state.
		//
		if ( m_toggle_state == TOGGLE_STATE.TS_GOING_DOWN )
		{
			m_OnUnblockedClosing.FireOutput( this, this );
		}
		else
		{
			m_OnUnblockedOpening.FireOutput( this, this );
		}
	}
}

/*func_door_rotating

TOGGLE causes the door to wait in both the start and end states for
a trigger event.

START_OPEN causes the door to move to its destination when spawned,
and operate in reverse.  It is used to temporarily or permanently
close off an area when triggered (not usefull for touch or
takedamage doors).

You need to have an origin brush as part of this entity.  The
center of that brush will be
the point around which it is rotated. It will rotate around the Z
axis by default.  You can
check either the X_AXIS or Y_AXIS box to change that.

"distance" is how many degrees the door will be rotated.
"speed" determines how fast the door moves; default value is 100.

REVERSE will cause the door to rotate in the opposite direction.

"angle"		determines the opening direction
"targetname" if set, no touch field will be spawned and a remote
button or trigger field activates the door.
"health"	if set, door must be shot open
"speed"		movement speed (100 default)
"wait"		wait before returning (3 default, -1 = never return)
"dmg"		damage to inflict when blocked (2 default)
*/

//==================================================
// CRotDoor
//==================================================
public class CRotDoor : CBaseDoor
{
	public bool m_bSolidBsp;

	static readonly datamap_t s_DataDesc = new( "CRotDoor", DoorDataDesc,
		DataDesc.DEFINE_KEYFIELD<CRotDoor>( fieldtype_t.FIELD_BOOLEAN, "solidbsp", ( e, v ) => e.m_bSolidBsp = v.Bool() )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public override bool IsRotatingDoor() => true;

	public override void SpawnSrc()
	{
		base.SpawnSrc();

		// set the axis of rotation
		AxisDir();

		// check for clockwise rotation
		if ( HasSpawnFlags( SF_DOOR_ROTATE_BACKWARDS ) )
			m_vecMoveAng = SourceMath.Mul( m_vecMoveAng, -1 );

		//m_flWait			= 2; who did this? (sjb)
		m_vecAngle1 = GetLocalAngles();
		m_vecAngle2 = SourceMath.Add( GetLocalAngles(), SourceMath.Mul( m_vecMoveAng, m_flMoveDistance ) );

		// Starting open allows a func_door to be lighted in the closed position but
		// spawn in the open position
		//
		// SF_DOOR_START_OPEN_OBSOLETE is an old broken way of spawning open that has
		// been deprecated.
		if ( HasSpawnFlags( SF_DOOR_START_OPEN_OBSOLETE ) )
		{
			// swap pos1 and pos2, put door at pos2, invert movement direction
			var vecNewAngles = m_vecAngle2;
			m_vecAngle2 = m_vecAngle1;
			m_vecAngle1 = vecNewAngles;
			m_vecMoveAng = SourceMath.Neg( m_vecMoveAng );

			// We've already had our physics setup in BaseClass::Spawn, so teleport to our
			// current position. If we don't do this, our vphysics shadow will not update.
			Teleport( null, m_vecAngle1, null );

			m_toggle_state = TOGGLE_STATE.TS_AT_BOTTOM;
		}
		else if ( m_eSpawnPosition == FUNC_DOOR_SPAWN_OPEN )
		{
			// We've already had our physics setup in BaseClass::Spawn, so teleport to our
			// current position. If we don't do this, our vphysics shadow will not update.
			Teleport( null, m_vecAngle2, null );
			m_toggle_state = TOGGLE_STATE.TS_AT_TOP;
		}
		else
		{
			m_toggle_state = TOGGLE_STATE.TS_AT_BOTTOM;
		}

		// Slam the object back to solid - if we really want it to be solid.
		if ( m_bSolidBsp )
		{
			SetSolidSrc( SOLID_BSP );
		}
	}

	public override bool CreateVPhysics()
	{
		if ( !IsSolidFlagSet( FSOLID_NOT_SOLID ) )
		{
			// VPhysicsInitShadow( false, false ); GAP: the engine layer's collider follows the pose
		}
		return true;
	}

	// This is ONLY used by the node graph to test movement through a door
	public override void SetToggleState( int state )
	{
		if ( state == (int)TOGGLE_STATE.TS_AT_TOP )
			SetLocalAngles( m_vecAngle2 );
		else
			SetLocalAngles( m_vecAngle1 );
	}
}
