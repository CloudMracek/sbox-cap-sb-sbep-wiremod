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

	static readonly datamap_t s_DataDesc = new( "CWaterLODControl", BaseDataDesc,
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

	static readonly datamap_t s_DataDesc = new( "CFuncOccluder", BaseDataDesc,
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
