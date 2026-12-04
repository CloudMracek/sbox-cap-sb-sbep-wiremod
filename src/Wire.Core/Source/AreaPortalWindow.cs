using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Source;

// func_areaportalbase.cpp / .h and func_areaportalwindow.cpp / .h (Source SDK 2013 server).
// GAP: DECLARE_SERVERCLASS / CNetworkVar (DT_FuncAreaPortalWindow): no DT networking, the S&box client side reads the fields.
// GAP: engine->SetAreaPortalState( m_portalNumber, 1 ) and engine->GetAreaPortalPlane( vOrigin, m_portalNumber, &plane ): the engine's area portal
// table (the map's dareaportal_t lump) has no counterpart. SetAreaPortalState is recorded in AreaPortalState, GetAreaPortalPlane reports failure,
// which the original answers with "leave it open if there's an error here for some reason" (UpdateVisibility returns true).
// GAP: the window's fade by distance (the client's C_FuncAreaPortalWindow, c_func_areaportalwindow.cpp draws the background model with the fade)
// is a client entity with the refracting translucent bmodel; the server half below only holds and answers for the fade distances.

public static class AreaPortalEngine
{
	/// <summary>engine->SetAreaPortalState( portalNumber, isOpen ): the state set per portal number.</summary>
	public static readonly Dictionary<int, int> AreaPortalState = new();

	public static void SetAreaPortalState( int portalNumber, int isOpen ) => AreaPortalState[portalNumber] = isOpen;

	/// <summary>engine->GetAreaPortalPlane( vViewOrigin, portalKey, pPlane ): false, the lump has no counterpart.</summary>
	public static bool GetAreaPortalPlane( Vec3 vViewOrigin, int portalKey ) => false;
}

// Shared stuff between door portals and window portals.
public class CFuncAreaPortalBase : CBaseEntity
{
	// A sphere around the player used for backface culling of areaportals.
	const int VIEWER_PADDING = 80;

	public static readonly List<CFuncAreaPortalBase> g_AreaPortals = new();

	public int m_portalNumber;
	public int m_iPortalVersion;

	static readonly datamap_t s_DataDesc = new( "CFuncAreaPortalBase", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CFuncAreaPortalBase>( fieldtype_t.FIELD_INTEGER, "PortalVersion", ( e, v ) => e.m_iPortalVersion = v.Int() )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CFuncAreaPortalBase()
	{
		m_portalNumber = -1;
		g_AreaPortals.Add( this );
		m_iPortalVersion = 0;
	}

	// ~CFuncAreaPortalBase
	public override void UpdateOnRemove()
	{
		g_AreaPortals.Remove( this );
		base.UpdateOnRemove();
	}

	// Areaportals must be placed in each map for preprocess, they can't use transitions
	public override int ObjectCaps() => base.ObjectCaps() & ~FCAP_ACROSS_TRANSITION;

	public virtual bool UpdateVisibility( Vec3 vOrigin, float fovDistanceAdjustFactor, ref bool bIsOpenOnClient )
	{
		// NOTE: We leave bIsOpenOnClient alone on purpose here. See the header for a description of why.

		if ( m_portalNumber == -1 )
			return false;

		// See if the viewer is on the backside.
		if ( !AreaPortalEngine.GetAreaPortalPlane( vOrigin, m_portalNumber ) )
			return true; // leave it open if there's an error here for some reason

		bool bOpen = false;
		// if( plane.DistTo( vOrigin ) + VIEWER_PADDING > 0 ) bOpen = true; (unreachable until the plane exists)
		return bOpen;
	}
}

public class CFuncAreaPortalWindow : CFuncAreaPortalBase
{
	// The server will still send entities through a window even after it opaque
	// to allow for net lag.
	const int FADE_DIST_BUFFER = 10;

	public float m_flFadeStartDist;		// Distance at which it starts fading (when <= this, alpha=m_flTranslucencyLimit).
	public float m_flFadeDist;			// Distance at which it becomes solid.

	// 0-1 value - minimum translucency it's allowed to get to.
	public float m_flTranslucencyLimit;

	public string? m_iBackgroundBModelName;	// string name of background bmodel
	public int m_iBackgroundModelIndex;

	static readonly datamap_t s_DataDesc = new( "CFuncAreaPortalWindow", CFuncAreaPortalBase.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CFuncAreaPortalWindow>( fieldtype_t.FIELD_INTEGER, "portalnumber", ( e, v ) => e.m_portalNumber = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CFuncAreaPortalWindow>( fieldtype_t.FIELD_FLOAT, "FadeStartDist", ( e, v ) => e.m_flFadeStartDist = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CFuncAreaPortalWindow>( fieldtype_t.FIELD_FLOAT, "FadeDist", ( e, v ) => e.m_flFadeDist = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CFuncAreaPortalWindow>( fieldtype_t.FIELD_FLOAT, "TranslucencyLimit", ( e, v ) => e.m_flTranslucencyLimit = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CFuncAreaPortalWindow>( fieldtype_t.FIELD_STRING, "BackgroundBModel", ( e, v ) => e.m_iBackgroundBModelName = v.StringT() ),

		DataDesc.DEFINE_INPUTFUNC<CFuncAreaPortalWindow>( fieldtype_t.FIELD_FLOAT, "SetFadeStartDistance", ( e, d ) => e.InputSetFadeStartDistance( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncAreaPortalWindow>( fieldtype_t.FIELD_FLOAT, "SetFadeEndDistance", ( e, d ) => e.InputSetFadeEndDistance( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CFuncAreaPortalWindow()
	{
		m_iBackgroundModelIndex = -1;
	}

	public override void SpawnSrc()
	{
		Precache();

		AreaPortalEngine.SetAreaPortalState( m_portalNumber, 1 );
	}

	public override void ActivateSrc()
	{
		base.ActivateSrc();

		// Find our background model.
		CBaseEntity? pBackground = gEntList.FindEntityByName( null, m_iBackgroundBModelName );
		if ( pBackground != null )
		{
			m_iBackgroundModelIndex = PrecacheModel( pBackground.GetModelName() );	// modelinfo->GetModelIndex( STRING( pBackground->GetModelName() ) )
			pBackground.AddEffects( EF_NODRAW ); // we will draw for it.
		}

		// Find our target and steal its bmodel.
		CBaseEntity? pTarget = gEntList.FindEntityByName( null, m_target );
		if ( pTarget != null )
		{
			SetModel( pTarget.GetModelName() );
			SetAbsOrigin( pTarget.GetAbsOrigin() );
			pTarget.AddEffects( EF_NODRAW ); // we will draw for it.
		}
	}

	public bool IsWindowOpen( Vec3 vOrigin, float fovDistanceAdjustFactor )
	{
		CalcNearestPoint( vOrigin, out var vNearest );
		float flDist = (float)(vOrigin - vNearest).Length;	// CollisionProp()->CalcDistanceFromPoint( vOrigin )
		flDist *= fovDistanceAdjustFactor;
		return (flDist <= (m_flFadeDist + FADE_DIST_BUFFER));
	}

	public override bool UpdateVisibility( Vec3 vOrigin, float fovDistanceAdjustFactor, ref bool bIsOpenOnClient )
	{
		if ( IsWindowOpen( vOrigin, fovDistanceAdjustFactor ) )
		{
			return base.UpdateVisibility( vOrigin, fovDistanceAdjustFactor, ref bIsOpenOnClient );
		}
		else
		{
			bIsOpenOnClient = false;
			return false;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Changes the fade start distance
	// Input: float distance in inches
	//-----------------------------------------------------------------------------
	void InputSetFadeStartDistance( inputdata_t inputdata )
	{
		m_flFadeStartDist = inputdata.value.Float();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Changes the fade end distance
	// Input: float distance in inches
	//-----------------------------------------------------------------------------
	void InputSetFadeEndDistance( inputdata_t inputdata )
	{
		m_flFadeDist = inputdata.value.Float();
	}
}
