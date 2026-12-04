using System;
using Wire.Gmod;

namespace Wire.Source;

// subs.cpp (Source SDK 2013 server): frequently used global functions, the point entities and CBaseToggle (basetoggle.h), the base of
// doors, buttons and func_movelinear.

// Landmark class
public class CPointEntity : CBaseEntity
{
	public override void SpawnSrc()
	{
		SetSolidSrc( SOLID_NONE );
		//	UTIL_SetSize(this, vec3_origin, vec3_origin);
	}
}

public class CNullEntity : CBaseEntity
{
	// Null Entity, remove on startup
	public override void SpawnSrc() => UTIL_Remove( this );
}

public class CBaseDMStart : CPointEntity
{
	public string? m_Master;

	static readonly datamap_t s_DataDesc = new( "CBaseDMStart", CPointEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CBaseDMStart>( fieldtype_t.FIELD_STRING, "master", ( e, v ) => e.m_Master = v.StringT() )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public bool IsTriggeredSrc( Entity? pEntity )
	{
		bool master = UTIL_IsMasterTriggered( m_Master, pEntity );
		return master;
	}
}

/// <summary>TOGGLE_STATE (baseentity.h): things that toggle (buttons/triggers/doors) need this.</summary>
public enum TOGGLE_STATE { TS_AT_TOP, TS_AT_BOTTOM, TS_GOING_UP, TS_GOING_DOWN }

public partial class CBaseEntity
{
	// Convenient way to delay removing oneself
	public void SUB_Remove()
	{
		if ( m_iHealth > 0 )
		{
			// this situation can screw up NPCs who can't tell their entity pointers are invalid.
			m_iHealth = 0;
			g_EventQueue.DevMsg( "SUB_Remove called on entity with health > 0" );
		}
		UTIL_Remove( this );
	}

	// Convenient way to explicitly do nothing (passed to functions that require a method)
	public void SUB_DoNothing() { }
	/// <summary>CBaseEntity::SUB_CallUseToggle (baseentity.h): this->Use( this, this, USE_TOGGLE, 0 ).</summary>
	public void SUB_CallUseToggle() => Use( this, this, USE_TOGGLE, 0 );

	/// <summary>
	/// Finds all active entities with the given targetname and calls their 'Use' function.
	/// </summary>
	public static void FireTargets( CGlobalEntityList gEntList, string? targetName, Entity? pActivator, Entity? pCaller, int useType, float value )
	{
		CBaseEntity? pTarget = null;
		if ( string.IsNullOrEmpty( targetName ) ) return;

		for (; ; )
		{
			var pSearchingEntity = pActivator;
			pTarget = gEntList.FindEntityByName( pTarget, targetName, pSearchingEntity, pActivator, pCaller );
			if ( pTarget == null ) break;

			if ( pTarget.IsValid() ) // Don't use dying ents
				pTarget.Use( pActivator, pCaller, useType, value );
		}
	}
}

public class CBaseToggle : CBaseEntity
{
	// enum togglemovetypes_t
	public const int MOVE_TOGGLE_NONE = 0, MOVE_TOGGLE_LINEAR = 1, MOVE_TOGGLE_ANGULAR = 2;
	// doors.h: the axis flags AxisValue / AxisDir / AxisDelta read
	public const int SF_DOOR_ROTATE_ROLL = 64, SF_DOOR_ROTATE_PITCH = 128;

	public TOGGLE_STATE m_toggle_state;
	public float m_flMoveDistance; // how far a door should slide or rotate
	public float m_flWait;
	public float m_flLip;

	public Vec3 m_vecPosition1;
	public Vec3 m_vecPosition2;

	public Ang m_vecMoveAng;
	public Ang m_vecAngle1;
	public Ang m_vecAngle2;

	public float m_flHeight;
	public Entity? m_hActivator;
	public Vec3 m_vecFinalDest;
	public Ang m_vecFinalAngle;

	public int m_movementType;

	public string? m_sMaster; // If this button has a master switch, this is the targetname.
							  // A master switch must be of the multisource type. If all
							  // of the switches in the multisource have been triggered, then
							  // the button will be allowed to operate. Otherwise, it will be
							  // deactivated.

	// Global Savedata for Toggle: DEFINE_FIELDs only (no keys)
	static readonly datamap_t s_DataDesc = new( "CBaseToggle", CBaseEntity.BaseDataDesc );
	public override datamap_t GetDataDescMap() => s_DataDesc;
	public static datamap_t ToggleDataDesc => s_DataDesc;

	public virtual float GetDelay() => m_flWait;

	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		if ( FStrEq( szKeyName, "lip" ) )
		{
			m_flLip = (float)MapEntities.Atof( szValue );
		}
		else if ( FStrEq( szKeyName, "wait" ) )
		{
			m_flWait = (float)MapEntities.Atof( szValue );
		}
		else if ( FStrEq( szKeyName, "master" ) )
		{
			m_sMaster = szValue;
		}
		else if ( FStrEq( szKeyName, "distance" ) )
		{
			m_flMoveDistance = (float)MapEntities.Atof( szValue );
		}
		else
			return base.KeyValueSrc( szKeyName, szValue );

		return true;
	}

	/// <summary>
	/// Calculate m_vecVelocity and m_flNextThink to reach vecDest from GetOrigin() traveling at flSpeed.
	/// </summary>
	public void LinearMove( Vec3 vecDest, float flSpeed )
	{
		m_vecFinalDest = vecDest;
		m_movementType = MOVE_TOGGLE_LINEAR;

		// Already there?
		if ( vecDest == GetLocalOrigin() )
		{
			MoveDone();
			return;
		}

		// set destdelta to the vector needed to move
		var vecDestDelta = SourceMath.Sub( vecDest, GetLocalOrigin() );

		// divide vector length by speed to get time to reach dest
		float flTravelTime = (float)SourceMath.Length( vecDestDelta ) / flSpeed;

		// set m_flNextThink to trigger a call to LinearMoveDone when dest is reached
		SetMoveDoneTime( flTravelTime );

		// scale the destdelta vector by the time spent traveling to get velocity
		SetLocalVelocity( SourceMath.Div( vecDestDelta, flTravelTime ) );
	}

	public override void MoveDone()
	{
		switch ( m_movementType )
		{
			case MOVE_TOGGLE_LINEAR:
				LinearMoveDone();
				break;
			case MOVE_TOGGLE_ANGULAR:
				AngularMoveDone();
				break;
		}
		m_movementType = MOVE_TOGGLE_NONE;
		base.MoveDone();
	}

	/// <summary>After moving, set origin to exact final destination, call "move done" function.</summary>
	public void LinearMoveDone()
	{
		UTIL_SetOrigin( m_vecFinalDest );
		SetAbsVelocity( Vec3.Zero );
		SetMoveDoneTime( -1 );
	}

	// DVS TODO: obselete, remove?
	public bool IsLockedByMaster()
	{
		if ( !string.IsNullOrEmpty( m_sMaster ) && !UTIL_IsMasterTriggered( m_sMaster, m_hActivator ) )
			return true;
		else
			return false;
	}

	/// <summary>QAngle::Length: sqrt of the sum of the squared components.</summary>
	static float Length( Ang a ) => MathF.Sqrt( (float)a.P * (float)a.P + (float)a.Y * (float)a.Y + (float)a.R * (float)a.R );

	/// <summary>
	/// Calculate m_vecVelocity and m_flNextThink to reach vecDest from GetLocalOrigin() traveling at flSpeed. Just like LinearMove, but rotational.
	/// </summary>
	public void AngularMove( Ang vecDestAngle, float flSpeed )
	{
		m_vecFinalAngle = vecDestAngle;
		m_movementType = MOVE_TOGGLE_ANGULAR;

		// Already there?
		if ( vecDestAngle == GetLocalAngles() )
		{
			MoveDone();
			return;
		}

		// set destdelta to the vector needed to move
		var vecDestDelta = SourceMath.Sub( vecDestAngle, GetLocalAngles() );

		// divide by speed to get time to reach dest
		float flTravelTime = Length( vecDestDelta ) / flSpeed;

		const float MinTravelTime = 0.01f;
		if ( flTravelTime < MinTravelTime )
		{
			// If we only travel for a short time, we can fail WillSimulateGamePhysics()
			flTravelTime = MinTravelTime;
			flSpeed = Length( vecDestDelta ) / flTravelTime;
		}

		// set m_flNextThink to trigger a call to AngularMoveDone when dest is reached
		SetMoveDoneTime( flTravelTime );

		// scale the destdelta vector by the time spent traveling to get velocity
		SetLocalAngularVelocity( SourceMath.Mul( vecDestDelta, 1.0 / flTravelTime ) );
	}

	/// <summary>After rotating, set angle to exact final angle, call "move done" function.</summary>
	public void AngularMoveDone()
	{
		SetLocalAngles( m_vecFinalAngle );
		SetLocalAngularVelocity( Ang.Zero );
		SetMoveDoneTime( -1 );
	}

	public static float AxisValue( int flags, Ang angles )
	{
		if ( (flags & SF_DOOR_ROTATE_ROLL) != 0 ) return (float)angles.R;
		if ( (flags & SF_DOOR_ROTATE_PITCH) != 0 ) return (float)angles.P;
		return (float)angles.Y;
	}

	public void AxisDir()
	{
		if ( (m_spawnflags & SF_DOOR_ROTATE_ROLL) != 0 )
			m_vecMoveAng = new Ang( 0, 0, 1 ); // angles are roll
		else if ( (m_spawnflags & SF_DOOR_ROTATE_PITCH) != 0 )
			m_vecMoveAng = new Ang( 1, 0, 0 ); // angles are pitch
		else
			m_vecMoveAng = new Ang( 0, 1, 0 ); // angles are yaw
	}

	public static float AxisDelta( int flags, Ang angle1, Ang angle2 )
	{
		// UNDONE: Use AngleDistance() here?
		if ( (flags & SF_DOOR_ROTATE_ROLL) != 0 ) return (float)angle1.R - (float)angle2.R;
		if ( (flags & SF_DOOR_ROTATE_PITCH) != 0 ) return (float)angle1.P - (float)angle2.P;
		return (float)angle1.Y - (float)angle2.Y;
	}
}
