using Wire.Gmod;

namespace Wire.Source;

// WaterLODControl.cpp and func_occluder.cpp (Source SDK 2013 server), and the spawn point links of subs.cpp.
// GAP: DECLARE_SERVERCLASS / CNetworkVar / UpdateTransmitState (FL_EDICT_ALWAYS): the port has no DT networking, the fields are read by
// the S&box client side directly. GAP: the engine reads m_flCheapWaterStartDistance / EndDistance (DT_WaterLODControl, view setup of the
// water shader) and m_bActive / m_nOccluderIndex (DT_FuncOccluder, engine occlusion of the map's occluder polygons): S&box has no
// counterpart for either, so the values are held and nothing draws from them.

public class CWaterLODControl : CBaseEntity
{
	public float m_flCheapWaterStartDistance;
	public float m_flCheapWaterEndDistance;

	static readonly datamap_t s_DataDesc = new( "CWaterLODControl", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CWaterLODControl>( fieldtype_t.FIELD_FLOAT, "cheapwaterstartdistance", ( e, v ) => e.m_flCheapWaterStartDistance = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CWaterLODControl>( fieldtype_t.FIELD_FLOAT, "cheapwaterenddistance", ( e, v ) => e.m_flCheapWaterEndDistance = v.Float() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CWaterLODControl>( fieldtype_t.FIELD_FLOAT, "SetCheapWaterStartDistance", ( e, d ) => e.SetCheapWaterStartDistance( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CWaterLODControl>( fieldtype_t.FIELD_FLOAT, "SetCheapWaterEndDistance", ( e, d ) => e.SetCheapWaterEndDistance( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CWaterLODControl()
	{
		m_flCheapWaterStartDistance = 1000.0f;
		m_flCheapWaterEndDistance = 2000.0f;
	}

	// CWaterLODControl::KeyValue answers the two keys itself with atof; the datadesc keyfields above set the same fields.
	public override void SpawnSrc()
	{
		Precache();
		SetSolidSrc( SOLID_NONE );
	}

	void SetCheapWaterStartDistance( inputdata_t inputdata )
	{
		m_flCheapWaterStartDistance = (float)MapEntities.Atof( inputdata.value.String() );
	}

	void SetCheapWaterEndDistance( inputdata_t inputdata )
	{
		m_flCheapWaterEndDistance = (float)MapEntities.Atof( inputdata.value.String() );
	}
}

public class CFuncOccluder : CBaseEntity
{
	public bool m_bActive;
	public int m_nOccluderIndex;

	static readonly datamap_t s_DataDesc = new( "CFuncOccluder", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CFuncOccluder>( fieldtype_t.FIELD_BOOLEAN, "StartActive", ( e, v ) => e.m_bActive = v.Bool() ),

		// NOTE: This keyfield is computed + inserted by VBSP
		DataDesc.DEFINE_KEYFIELD<CFuncOccluder>( fieldtype_t.FIELD_INTEGER, "occludernumber", ( e, v ) => e.m_nOccluderIndex = v.Int() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CFuncOccluder>( fieldtype_t.FIELD_VOID, "Deactivate", ( e, d ) => e.InputDeactivate( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncOccluder>( fieldtype_t.FIELD_VOID, "Activate", ( e, d ) => e.InputActivate( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncOccluder>( fieldtype_t.FIELD_VOID, "Toggle", ( e, d ) => e.InputToggle( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CFuncOccluder()
	{
		m_bActive = true;
	}

	public override void SpawnSrc()
	{
		Precache();

		m_takedamage = DAMAGE_NO;
		SetSolidSrc( SOLID_NONE );
		SetMoveTypeSrc( MOVETYPE_NONE );

		// set size and link into world.
		SetModel( GetModelName() );
	}

	void InputDeactivate( inputdata_t inputdata )
	{
		m_bActive = false;
	}

	void InputActivate( inputdata_t inputdata )
	{
		m_bActive = true;
	}

	void InputToggle( inputdata_t inputdata )
	{
		m_bActive = !m_bActive;
	}
}

// tesla.cpp (Source SDK 2013 server). The message EntityMessageBegin / MessageEnd writes is raised as the DoSparkMessage event with the same
// fields in the same order; its receiver is C_Tesla (ClientTesla.cs, c_tesla.cpp), see there for the GAPs of the client half.

public class CTesla : CPointEntity
{
	public string? m_SourceEntityName;
	public string? m_SoundName;
	public string? m_iszSpriteName;
	public color32 m_Color;
	public float m_flRadius;
	public float[] m_flThickness = new float[2];
	public float[] m_flTimeVisible = new float[2];
	public float[] m_flArcInterval = new float[2];
	public int[] m_NumBeams = new int[2];
	public bool m_bOn;

	/// <summary>The DoSpark entity message: the origin of the source entity, its entindex stand-in (the entity), radius, colour, beam count, thickness, time visible.</summary>
	public sealed record DoSparkMessage( CTesla Tesla, Vec3 Origin, CBaseEntity Source, float Radius, color32 Color, int NumBeams, float Thickness, float TimeVisible );
	public static event System.Action<DoSparkMessage>? OnDoSpark;
	public static event System.Action<CTesla>? OnNetworkCreated, OnNetworkRemoved;

	public override void UpdateOnRemove()
	{
		OnNetworkRemoved?.Invoke( this );
		base.UpdateOnRemove();
	}

	static readonly datamap_t s_DataDesc = new( "CTesla", CPointEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_STRING, "m_SourceEntityName", ( e, v ) => e.m_SourceEntityName = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_STRING, "m_SoundName", ( e, v ) => e.m_SoundName = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_STRING, "texture", ( e, v ) => e.m_iszSpriteName = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_COLOR32, "m_Color", ( e, v ) => e.m_Color = v.Color32() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_FLOAT, "m_flRadius", ( e, v ) => e.m_flRadius = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_FLOAT, "thick_min", ( e, v ) => e.m_flThickness[0] = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_FLOAT, "thick_max", ( e, v ) => e.m_flThickness[1] = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_FLOAT, "lifetime_min", ( e, v ) => e.m_flTimeVisible[0] = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_FLOAT, "lifetime_max", ( e, v ) => e.m_flTimeVisible[1] = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_FLOAT, "interval_min", ( e, v ) => e.m_flArcInterval[0] = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_FLOAT, "interval_max", ( e, v ) => e.m_flArcInterval[1] = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_INTEGER, "beamcount_min", ( e, v ) => e.m_NumBeams[0] = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_INTEGER, "beamcount_max", ( e, v ) => e.m_NumBeams[1] = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CTesla>( fieldtype_t.FIELD_BOOLEAN, "m_bOn", ( e, v ) => e.m_bOn = v.Bool() ),
		DataDesc.DEFINE_INPUTFUNC<CTesla>( fieldtype_t.FIELD_VOID, "TurnOn", ( e, d ) => e.InputTurnOn( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CTesla>( fieldtype_t.FIELD_VOID, "TurnOff", ( e, d ) => e.InputTurnOff( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CTesla>( fieldtype_t.FIELD_VOID, "DoSpark", ( e, d ) => e.InputDoSpark( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CTesla()
	{
		m_SourceEntityName = null;
		m_SoundName = null;
		m_iszSpriteName = null;
		m_NumBeams[0] = m_NumBeams[1] = 6;
		m_flRadius = 200;
		m_flThickness[0] = m_flThickness[1] = 5;
		m_flTimeVisible[0] = 0.3f;
		m_flTimeVisible[1] = 0.55f;
		m_flArcInterval[0] = m_flArcInterval[1] = 0.5f;

		// AddEFlags( EFL_FORCE_CHECK_TRANSMIT ): no transmit in the port
	}

	public override void SpawnSrc()
	{
		if ( m_iszSpriteName == null )
		{
			m_iszSpriteName = "sprites/physbeam.vmt";
		}

		Precache();
		base.SpawnSrc();
		OnNetworkCreated?.Invoke( this );	// DATA_UPDATE_CREATED of C_Tesla
	}

	public override void ActivateSrc()
	{
		base.ActivateSrc();

		SetThink( ShootArcThink );
		SetupForNextArc();
	}

	// CTesla::Precache: PrecacheModel( m_iszSpriteName ) has no counterpart, the client system loads the material on first draw.
	public override void Precache()
	{
		base.Precache();

		PrecacheScriptSound( m_SoundName );
	}

	void SetupForNextArc()
	{
		if ( m_bOn )
		{
			float flTimeToNext = g_EventQueue.RandomFloat( m_flArcInterval[0], m_flArcInterval[1] );
			SetNextThink( curtime + flTimeToNext );
		}
		else
		{
			SetNextThink( TICK_NEVER_THINK );
		}
	}

	CBaseEntity GetSourceEntity()
	{
		if ( !string.IsNullOrEmpty( m_SourceEntityName ) )
		{
			CBaseEntity? pRet = gEntList.FindEntityByName( null, m_SourceEntityName );
			if ( pRet != null )
				return pRet;
		}

		return this;
	}

	void ShootArcThink()
	{
		DoSpark();
		SetupForNextArc();
	}

	void DoSpark()
	{
		// Shoot out an arc.
		CBaseEntity pEnt = GetSourceEntity();

		OnDoSpark?.Invoke( new DoSparkMessage( this, pEnt.GetAbsOrigin(), pEnt, m_flRadius, m_Color,
			g_EventQueue.RandomInt( m_NumBeams[0], m_NumBeams[1] ),
			g_EventQueue.RandomFloat( m_flThickness[0], m_flThickness[1] ),
			g_EventQueue.RandomFloat( m_flTimeVisible[0], m_flTimeVisible[1] ) ) );
	}

	void InputDoSpark( inputdata_t inputdata )
	{
		DoSpark();
	}

	void InputTurnOn( inputdata_t inputdata )
	{
		m_bOn = true;
		SetupForNextArc();
	}

	void InputTurnOff( inputdata_t inputdata )
	{
		m_bOn = false;
		SetupForNextArc();
	}
}
