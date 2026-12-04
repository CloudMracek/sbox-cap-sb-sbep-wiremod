using System;
using System.Collections.Generic;
using Wire.Gmod;
using Vector = System.Numerics.Vector3;
using static Wire.Source.RopeShared;

namespace Wire.Source;

// rope.cpp / rope.h (server), positionwatcher.h and ShakeRopes of the Source SDK 2013: move_rope and keyframe_rope.
// GAP: DECLARE_SERVERCLASS / DT_RopeKeyframe and the transmit-state calls (SetTransmitState FL_EDICT_ALWAYS, Increment/DecrementTransmitStateOwnedCounter,
// DispatchUpdateTransmitState, SetTransmit, UpdateTransmitState, EFL_FORCE_CHECK_TRANSMIT): no DT networking and no PVS, the client class reads the server entity
// (see C_RopeKeyframe.Receive). CRopeKeyframe::SetParent is a virtual of the SDK's CBaseEntity that only keeps those transmit counters, then calls
// BaseClass::SetParent: the shim's Entity.SetParent is not virtual and Activate's SetParent( GetParent(), GetParentAttachment() ) re-sets the same
// parent, so it is not called.
// GAP: ReportPositionChanged is called by CBaseEntity::SetAbsOrigin and friends in baseentity.cpp (the origin-changed hook of the SDK); the shim's setters do not call it,
// so a rope whose endpoint entity moves is not told (NotifyPositionChanged runs when somebody calls PositionWatcher.ReportPositionChanged).
// GAP: CBaseAnimating::GetAttachment( iAttachment, vPos ) (studio attachments): not available, GetEndPointPos2 answers false for an attachment index > 0.
// GAP: EntityMessageBegin( this, true ) / WRITE_FLOAT / MessageEnd (PropagateForce): raised as CRopeKeyframe.OnForceMessage with the three floats the client reads.
// GAP: DispatchEffect( "ShakeRopes", shakeData ): raised straight to C_RopeKeyframe.ShakeRopesCallback.

// positionwatcher.h
public interface IPositionWatcher
{
	void NotifyPositionChanged( CBaseEntity pEntity );
}

public static class PositionWatcher
{
	// NOTE: The table of watchers is NOT saved/loaded!  Recreate these links on restore
	static readonly Dictionary<CBaseEntity, List<IPositionWatcher>> s_watchers = new();

	public static void ReportPositionChanged( CBaseEntity pMovedEntity )
	{
		if ( s_watchers.TryGetValue( pMovedEntity, out var list ) )
			foreach ( var w in list.ToArray() )
				w.NotifyPositionChanged( pMovedEntity );
	}

	public static void WatchPositionChanges( CBaseEntity pWatcher, CBaseEntity pMovingEntity )
	{
		if ( pWatcher is not IPositionWatcher w ) return;
		if ( !s_watchers.TryGetValue( pMovingEntity, out var list ) ) s_watchers[pMovingEntity] = list = new();
		if ( !list.Contains( w ) ) list.Add( w );
	}

	public static void RemovePositionWatcher( CBaseEntity pWatcher, CBaseEntity pMovingEntity )
	{
		if ( pWatcher is IPositionWatcher w && s_watchers.TryGetValue( pMovingEntity, out var list ) )
		{
			list.Remove( w );
			if ( list.Count == 0 ) s_watchers.Remove( pMovingEntity );
		}
	}
}

public class CRopeKeyframe : CBaseEntity, IPositionWatcher
{
	//--------------------------------------------
	// Rope Spawn Flags
	//--------------------------------------------
	const int SF_ROPE_RESIZE = 1;		// Automatically resize the rope

	public static event Action<CRopeKeyframe>? OnNetworkCreated, OnNetworkRemoved;
	/// <summary>EntityMessageBegin( this, true ): x, y, z of PropagateForce.</summary>
	public event Action<float, float, float>? OnForceMessage;
	bool m_bNetworked;
	/// <summary>gEntList.NextEntByClass: the ropes of the world.</summary>
	static readonly List<CRopeKeyframe> s_Ropes = new();

	// -------------------------------------------------------------------------------- //
	// Fun With Tables.
	// -------------------------------------------------------------------------------- //

	static readonly datamap_t s_DataDesc = new( "CRopeKeyframe", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CRopeKeyframe>( fieldtype_t.FIELD_STRING, "NextKey", ( e, v ) => e.m_iNextLinkName = v.String() ),
		DataDesc.DEFINE_KEYFIELD<CRopeKeyframe>( fieldtype_t.FIELD_INTEGER, "Slack", ( e, v ) => e.m_Slack = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CRopeKeyframe>( fieldtype_t.FIELD_FLOAT, "Width", ( e, v ) => e.m_Width = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CRopeKeyframe>( fieldtype_t.FIELD_FLOAT, "TextureScale", ( e, v ) => e.m_TextureScale = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CRopeKeyframe>( fieldtype_t.FIELD_INTEGER, "Subdiv", ( e, v ) => e.m_Subdiv = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CRopeKeyframe>( fieldtype_t.FIELD_FLOAT, "ScrollSpeed", ( e, v ) => e.m_flScrollSpeed = v.Float() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CRopeKeyframe>( fieldtype_t.FIELD_FLOAT, "SetScrollSpeed", ( e, d ) => e.InputSetScrollSpeed( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CRopeKeyframe>( fieldtype_t.FIELD_VECTOR, "SetForce", ( e, d ) => e.InputSetForce( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CRopeKeyframe>( fieldtype_t.FIELD_VOID, "Break", ( e, d ) => e.InputBreak( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	// -------------------------------------------------------------------------------- //
	// CRopeKeyframe implementation.
	// -------------------------------------------------------------------------------- //

	public int m_RopeFlags;			// Combination of ROPE_ defines in rope_shared.h

	public string m_iNextLinkName = "";
	public int m_Slack;
	public float m_Width;
	public float m_TextureScale;
	public int m_nSegments;			// Number of segments.
	public bool m_bConstrainBetweenEndpoints;

	public string m_strRopeMaterialModel = "";
	public int m_iRopeMaterialModelIndex;	// Index of sprite model with the rope's material.

	// Number of subdivisions in between segments.
	public int m_Subdiv;

	public int m_RopeLength;		// Rope length at startup, used to calculate tension.

	public int m_fLockedPoints;

	public bool m_bCreatedFromMapFile;	// set to false when creating at runtime

	public float m_flScrollSpeed;

	// Used to detect changes.
	bool m_bStartPointValid;
	bool m_bEndPointValid;

	public CBaseEntity? m_hStartPoint;		// StartPoint/EndPoint are entities
	public CBaseEntity? m_hEndPoint;
	public short m_iStartAttachment;		// StartAttachment/EndAttachment are attachment points.
	public short m_iEndAttachment;

	public CRopeKeyframe()
	{
		// AddEFlags( EFL_FORCE_CHECK_TRANSMIT ); GAP: no transmit rules

		m_takedamage = DAMAGE_YES;

		m_iStartAttachment = m_iEndAttachment = 0;

		m_Slack = 0;
		m_Width = 2;
		m_TextureScale = 4;	// 4:1
		m_nSegments = 5;
		m_RopeLength = 20;
		m_fLockedPoints = (int)(ROPE_LOCK_START_POINT | ROPE_LOCK_END_POINT); // by default, both points are locked
		m_flScrollSpeed = 0;
		m_RopeFlags = ROPE_SIMULATE | ROPE_INITIAL_HANG;
		m_iRopeMaterialModelIndex = -1;
		m_Subdiv = 2;

		m_bCreatedFromMapFile = true;

		s_Ropes.Add( this );
	}

	// ~CRopeKeyframe
	public override void UpdateOnRemove()
	{
		// Release transmit state ownership.
		SetStartPoint( null, 0 );
		SetEndPoint( null, 0 );
		// SetParent( NULL, 0 ); GAP: see the header
		s_Ropes.Remove( this );
		if ( m_bNetworked ) { m_bNetworked = false; OnNetworkRemoved?.Invoke( this ); }
		base.UpdateOnRemove();
	}

	// don't cross transitions
	public override int ObjectCaps() { return base.ObjectCaps() & ~FCAP_ACROSS_TRANSITION; }

	void SetAttachmentPoint( ref CBaseEntity? hOutEnt, ref short iOutAttachment, CBaseEntity? pEnt, int iAttachment )
	{
		// Unforce our previously attached entity from transmitting.
		// pCurEnt->DecrementTransmitStateOwnedCounter(); pCurEnt->DispatchUpdateTransmitState(); GAP: see the header

		hOutEnt = pEnt;
		iOutAttachment = (short)iAttachment;

		// Force this entity to transmit.
		// pEnt->SetTransmitState( FL_EDICT_ALWAYS ); pEnt->IncrementTransmitStateOwnedCounter(); GAP: see the header

		EndpointsChanged();
	}

	public void SetStartPoint( CBaseEntity? pStartPoint, int attachment = 0 )
	{
		SetAttachmentPoint( ref m_hStartPoint, ref m_iStartAttachment, pStartPoint, attachment );
	}

	public void SetEndPoint( CBaseEntity? pEndPoint, int attachment = 0 )
	{
		SetAttachmentPoint( ref m_hEndPoint, ref m_iEndAttachment, pEndPoint, attachment );
	}

	public void EnablePlayerWeaponAttach( bool bAttach )
	{
		int newFlags = m_RopeFlags;
		if ( bAttach )
			newFlags |= ROPE_PLAYER_WPN_ATTACH;
		else
			newFlags &= ~ROPE_PLAYER_WPN_ATTACH;

		if ( newFlags != m_RopeFlags )
		{
			m_RopeFlags = newFlags;
		}
	}

	static CRopeKeyframe? CreateRope()
	{
		var e = MapEntitiesSrc.CreateEntityByName( "keyframe_rope" ) as CRopeKeyframe;
		return e;
	}

	public static CRopeKeyframe? Create( CBaseEntity? pStartEnt, CBaseEntity? pEndEnt, int iStartAttachment = 0, int iEndAttachment = 0, int ropeWidth = 2,
		string pMaterialName = "cable/cable.vmt",	// Note: whoever creates the rope must use PrecacheModel for whatever material it specifies here.
		int numSegments = 5 )
	{
		CRopeKeyframe? pRet = CreateRope();
		if ( pRet == null )
			return null;

		pRet.SetStartPoint( pStartEnt, iStartAttachment );
		pRet.SetEndPoint( pEndEnt, iEndAttachment );
		pRet.m_bCreatedFromMapFile = false;
		pRet.m_RopeFlags &= ~ROPE_INITIAL_HANG;

		pRet.Init();

		pRet.SetMaterial( pMaterialName );
		pRet.m_Width = ropeWidth;
		pRet.m_nSegments = Math.Clamp( numSegments, 2, ROPE_MAX_SEGMENTS );

		pRet.Networked();
		return pRet;
	}

	public static CRopeKeyframe? CreateWithSecondPointDetached( CBaseEntity? pStartEnt, int iStartAttachment = 0,	// must be 0 if you don't want to use a specific model attachment.
		int ropeLength = 20, int ropeWidth = 2, string pMaterialName = "cable/cable.vmt", int numSegments = 5, bool bInitialHang = false )
	{
		CRopeKeyframe? pRet = CreateRope();
		if ( pRet == null )
			return null;

		pRet.SetStartPoint( pStartEnt, iStartAttachment );
		pRet.SetEndPoint( null, 0 );
		pRet.m_bCreatedFromMapFile = false;
		pRet.m_fLockedPoints = ROPE_LOCK_START_POINT; // Only attach the first point.

		if ( !bInitialHang )
		{
			pRet.m_RopeFlags &= ~ROPE_INITIAL_HANG;
		}

		pRet.Init();

		pRet.SetMaterial( pMaterialName );
		pRet.m_RopeLength = ropeLength;
		pRet.m_Width = ropeWidth;
		pRet.m_nSegments = Math.Clamp( numSegments, 2, ROPE_MAX_SEGMENTS );

		pRet.Networked();
		return pRet;
	}

	/// <summary>The entity becomes known to the client (the first snapshot that carries it).</summary>
	void Networked()
	{
		if ( m_bNetworked ) return;
		m_bNetworked = true;
		OnNetworkCreated?.Invoke( this );
	}

	public void ActivateStartDirectionConstraints( bool bEnable )
	{
		if ( bEnable )
		{
			m_fLockedPoints = m_fLockedPoints | ROPE_LOCK_START_DIRECTION;
		}
		else
		{
			m_fLockedPoints &= ~((int)ROPE_LOCK_START_DIRECTION);
		}
	}

	public void ActivateEndDirectionConstraints( bool bEnable )
	{
		if ( bEnable )
		{
			m_fLockedPoints = m_fLockedPoints | ROPE_LOCK_END_DIRECTION;
		}
		else
		{
			m_fLockedPoints &= ~((int)ROPE_LOCK_END_DIRECTION);
		}
	}

	public static void ShakeRopes( Vec3 vCenter, float flRadius, float flMagnitude )
	{
		// CEffectData shakeData; DispatchEffect( "ShakeRopes", shakeData ); GAP: see the header
		C_RopeKeyframe.ShakeRopesCallback( ClientView.V( vCenter ), flRadius, flMagnitude );
	}

	public bool SetupHangDistance( float flHangDist )
	{
		CBaseEntity? pEnt1 = m_hStartPoint;
		CBaseEntity? pEnt2 = m_hEndPoint;
		if ( pEnt1 == null || pEnt2 == null )
			return false;

		// Calculate starting conditions so we can force it to hang down N inches.
		Vector v1 = ClientView.V( pEnt1.GetAbsOrigin() );
		// if ( pEnt1->GetBaseAnimating() ) pEnt1->GetBaseAnimating()->GetAttachment( m_iStartAttachment, v1 ); GAP: see the header

		Vector v2 = ClientView.V( pEnt2.GetAbsOrigin() );
		// if ( pEnt2->GetBaseAnimating() ) pEnt2->GetBaseAnimating()->GetAttachment( m_iEndAttachment, v2 ); GAP: see the header

		RopeHelpers.CalcRopeStartingConditions( v1, v2, ROPE_MAX_SEGMENTS, flHangDist, out float flLen, out float flSlack );

		m_RopeLength = (int)flLen;
		m_Slack = (int)flSlack;
		return true;
	}

	void Init()
	{
		SetLocalAngles( new Ang( 0, 0, 0 ) );	// vec3_angle
		RecalculateLength();

		m_nSegments = Math.Clamp( (int)m_nSegments, 2, ROPE_MAX_SEGMENTS );

		UpdateBBox( true );

		m_bStartPointValid = (m_hStartPoint != null);
		m_bEndPointValid = (m_hEndPoint != null);
	}

	public override void ActivateSrc()
	{
		base.ActivateSrc();

		if ( !m_bCreatedFromMapFile )
			return;

		// Legacy support..
		if ( m_iRopeMaterialModelIndex == -1 )
			m_iRopeMaterialModelIndex = PrecacheModel( "cable/cable.vmt" );

		// Find the next entity in our chain.
		CBaseEntity? pEnt = gEntList.FindEntityByName( null, m_iNextLinkName );
		if ( pEnt != null )
		{
			SetEndPoint( pEnt );

			if ( (m_spawnflags & SF_ROPE_RESIZE) != 0 )
				m_RopeFlags |= ROPE_RESIZE;
		}
		else
		{
			// If we're from the map file, and we don't have a target ent, and
			// "Start Dangling" wasn't set, then this rope keyframe doesn't have
			// any rope coming out of it.
			if ( (m_fLockedPoints & (int)ROPE_LOCK_END_POINT) != 0 )
			{
				m_RopeFlags &= ~ROPE_SIMULATE;
			}
		}

		// By default, our start point is our own entity.
		SetStartPoint( this );

		// If we don't do this here, then when we save/load, we won't "own" the transmit
		// state of our parent, so the client might get our entity without our parent entity.
		// SetParent( GetParent(), GetParentAttachment() ); GAP: see the header

		EndpointsChanged();

		Init();

		Networked();
	}

	void EndpointsChanged()
	{
		CBaseEntity? pStartEnt = m_hStartPoint;
		if ( pStartEnt != null )
		{
			if ( (pStartEnt != this) || GetMoveParent() != null )
			{
				PositionWatcher.WatchPositionChanges( this, pStartEnt );
			}
		}
		CBaseEntity? pEndEnt = m_hEndPoint;
		if ( pEndEnt != null )
		{
			if ( (pEndEnt != this) || GetMoveParent() != null )
			{
				PositionWatcher.WatchPositionChanges( this, pEndEnt );
			}
		}
	}

	CBaseEntity? GetMoveParent() => GetParent() as CBaseEntity;

	//-----------------------------------------------------------------------------
	// Purpose: Calculate the length of the rope
	//-----------------------------------------------------------------------------
	public void RecalculateLength()
	{
		// Get my entities
		if ( m_hEndPoint != null )
		{
			CBaseEntity pStartEnt = m_hStartPoint!;
			CBaseEntity pEndEnt = m_hEndPoint;

			// Set the length
			m_RopeLength = (int)(pStartEnt.GetAbsOrigin() - pEndEnt.GetAbsOrigin()).Length;
		}
		else
		{
			m_RopeLength = 0;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: This should remove the rope next time it reaches a resting state.
	//			Right now only the client knows when it reaches a resting state, so
	//			for now it just removes itself after a short time.
	//-----------------------------------------------------------------------------
	public void DieAtNextRest()
	{
		SetThink( SUB_Remove );
		SetNextThink( curtime + 1.0f );
	}

	bool GetEndPointPos2( CBaseEntity? pAttached, int iAttachment, out Vec3 vPos )
	{
		vPos = Vec3.Zero;
		if ( pAttached == null )
			return false;

		if ( iAttachment > 0 )
		{
			// CBaseAnimating *pAnim = pAttached->GetBaseAnimating(); pAnim->GetAttachment( iAttachment, vPos ): GAP, see the header
			return false;
		}
		else
		{
			vPos = pAttached.GetAbsOrigin();
		}

		return true;
	}

	bool GetEndPointPos( int iPt, out Vec3 v )
	{
		if ( iPt == 0 )
			return GetEndPointPos2( m_hStartPoint, m_iStartAttachment, out v );
		else
			return GetEndPointPos2( m_hEndPoint, m_iEndAttachment, out v );
	}

	void UpdateBBox( bool bForceRelink )
	{
		Vec3 vMin, vMax;
		if ( GetEndPointPos( 0, out Vec3 v1 ) )
		{
			if ( GetEndPointPos( 1, out Vec3 v2 ) )
			{
				vMin = new Vec3( Math.Min( v1.X, v2.X ), Math.Min( v1.Y, v2.Y ), Math.Min( v1.Z, v2.Z ) );		// VectorMin( v1, v2, vMin )
				vMax = new Vec3( Math.Max( v1.X, v2.X ), Math.Max( v1.Y, v2.Y ), Math.Max( v1.Z, v2.Z ) );		// VectorMax( v1, v2, vMax )

				// Set our bounds to enclose both endpoints and relink.
				vMin -= GetAbsOrigin();
				vMax -= GetAbsOrigin();
			}
			else
			{
				vMin = vMax = v1 - GetAbsOrigin();
			}
		}
		else
		{
			vMin = vMax = new Vec3( 0, 0, 0 );
		}

		if ( m_vecMins != vMin || m_vecMaxs != vMax )
		{
			m_vecMins = vMin; m_vecMaxs = vMax;		// UTIL_SetSize( this, vMin, vMax )
		}
	}

	//------------------------------------------------------------------------------
	// Purpose : Propagate force to each link in the rope.  Check for loops
	//------------------------------------------------------------------------------
	void PropagateForce( CBaseEntity? pActivator, CBaseEntity? pCaller, CBaseEntity pFirstLink, float x, float y, float z )
	{
		// EntityMessageBegin( this, true ); WRITE_FLOAT( x ); WRITE_FLOAT( y ); WRITE_FLOAT( z ); MessageEnd(); GAP: see the header
		OnForceMessage?.Invoke( x, y, z );

		// UNDONE: Doesn't deal with intermediate loops
		// Propagate to next segment
		CRopeKeyframe? pNextLink = m_hEndPoint as CRopeKeyframe;
		if ( pNextLink != null && pNextLink != pFirstLink )
		{
			pNextLink.PropagateForce( pActivator, pCaller, pFirstLink, x, y, z );
		}
	}

	//------------------------------------------------------------------------------
	// Purpose: Set an instaneous force on the rope.
	// Input  : Force vector.
	//------------------------------------------------------------------------------
	void InputSetForce( inputdata_t inputdata )
	{
		Vec3 vecForce = inputdata.value.Vector3D();
		PropagateForce( inputdata.pActivator as CBaseEntity, inputdata.pCaller as CBaseEntity, this, (float)vecForce.X, (float)vecForce.Y, (float)vecForce.Z );
	}

	//-----------------------------------------------------------------------------
	// Purpose: Breaks the rope if able
	//-----------------------------------------------------------------------------
	void InputBreak( inputdata_t inputdata )
	{
		//Route through the damage code
		Break();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Breaks the rope
	// Output : Returns true on success, false on failure.
	//-----------------------------------------------------------------------------
	public bool Break()
	{
		DetachPoint( 0 );

		// Find whoever references us and detach us from them.
		// UNDONE: PERFORMANCE: This is very slow!!!
		foreach ( var pTest in s_Ropes.ToArray() )
		{
			if ( pTest.World == World && string.Equals( pTest.m_iNextLinkName, GetEntityName(), StringComparison.OrdinalIgnoreCase ) )
			{
				pTest.DetachPoint( 1 );
			}
		}

		return true;
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	//-----------------------------------------------------------------------------
	public void NotifyPositionChanged( CBaseEntity pEntity )
	{
		// Update our bbox?
		UpdateBBox( false );

		CBaseEntity?[] ents = { m_hStartPoint, m_hEndPoint };
		if ( (m_RopeFlags & ROPE_RESIZE) != 0 && ents[0] != null && ents[1] != null )
		{
			int len = (int)(ents[0]!.GetAbsOrigin() - ents[1]!.GetAbsOrigin()).Length + m_Slack;
			if ( len != m_RopeLength )
			{
				m_RopeLength = len;
			}
		}

		// Figure out if our attachment points have gone away and make sure to update the client if they have.
		bool[] pValid = { m_bStartPointValid, m_bEndPointValid };
		for ( int i = 0; i < 2; i++ )
		{
			bool bCurrentlyValid = (ents[i] != null);
			if ( pValid[i] != bCurrentlyValid )
			{
				pValid[i] = bCurrentlyValid;
			}
		}
		m_bStartPointValid = pValid[0];
		m_bEndPointValid = pValid[1];
	}

	//-----------------------------------------------------------------------------
	// Purpose: Take damage will break the rope
	//-----------------------------------------------------------------------------
	public override int OnTakeDamageSrc( Wire.Gmod.DamageInfo info )
	{
		// Only allow this if it's been marked
		if ( (m_RopeFlags & ROPE_BREAKABLE) == 0 )
			return 0;	// return false

		Break();
		return 0;
	}

	public virtual void Precache()
	{
		m_iRopeMaterialModelIndex = PrecacheModel( m_strRopeMaterialModel );
	}

	void DetachPoint( int iPoint )
	{
		m_fLockedPoints &= ~(1 << iPoint);
	}

	public void EnableCollision()
	{
		if ( (m_RopeFlags & ROPE_COLLIDE) == 0 )
		{
			m_RopeFlags |= ROPE_COLLIDE;
		}
	}

	public void EnableWind( bool bEnable )
	{
		int flag = 0;
		if ( !bEnable )
			flag |= ROPE_NO_WIND;

		if ( (m_RopeFlags & ROPE_NO_WIND) != flag )
		{
			m_RopeFlags |= flag;
		}
	}

	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		if ( FStrEq( szKeyName, "Breakable" ) )
		{
			if ( Atoi( szValue ) == 1 )
				m_RopeFlags |= ROPE_BREAKABLE;
		}
		else if ( FStrEq( szKeyName, "Collide" ) )
		{
			if ( Atoi( szValue ) == 1 )
				m_RopeFlags |= ROPE_COLLIDE;
		}
		else if ( FStrEq( szKeyName, "Barbed" ) )
		{
			if ( Atoi( szValue ) == 1 )
				m_RopeFlags |= ROPE_BARBED;
		}
		else if ( FStrEq( szKeyName, "Dangling" ) )
		{
			if ( Atoi( szValue ) == 1 )
				m_fLockedPoints &= ~ROPE_LOCK_END_POINT; // detach our dest point

			return true;
		}
		else if ( FStrEq( szKeyName, "Type" ) )
		{
			int iType = Atoi( szValue );
			if ( iType == 0 )
				m_nSegments = ROPE_MAX_SEGMENTS;
			else if ( iType == 1 )
				m_nSegments = ROPE_TYPE1_NUMSEGMENTS;
			else
				m_nSegments = ROPE_TYPE2_NUMSEGMENTS;
		}
		else if ( FStrEq( szKeyName, "RopeShader" ) )
		{
			// Legacy support for the RopeShader parameter.
			int iShader = Atoi( szValue );
			if ( iShader == 0 )
			{
				m_iRopeMaterialModelIndex = PrecacheModel( "cable/cable.vmt" );
			}
			else if ( iShader == 1 )
			{
				m_iRopeMaterialModelIndex = PrecacheModel( "cable/rope.vmt" );
			}
			else
			{
				m_iRopeMaterialModelIndex = PrecacheModel( "cable/chain.vmt" );
			}
		}
		else if ( FStrEq( szKeyName, "RopeMaterial" ) )
		{
			// Make sure we have a vmt extension.
			if ( szValue.Contains( ".vmt", StringComparison.OrdinalIgnoreCase ) )
			{
				SetMaterial( szValue );
			}
			else
			{
				string str = $"{szValue}.vmt";
				SetMaterial( str );
			}
		}
		else if ( FStrEq( szKeyName, "NoWind" ) )
		{
			if ( Atoi( szValue ) == 1 )
			{
				m_RopeFlags |= ROPE_NO_WIND;
			}
		}

		return base.KeyValueSrc( szKeyName, szValue );
	}

	/// <summary>atoi: leading integer, 0 when there is none.</summary>
	static int Atoi( string s )
	{
		s = s.TrimStart();
		int i = 0, sign = 1;
		if ( i < s.Length && (s[i] == '-' || s[i] == '+') ) { if ( s[i] == '-' ) sign = -1; i++; }
		long n = 0;
		for ( ; i < s.Length && s[i] >= '0' && s[i] <= '9'; i++ ) n = n * 10 + (s[i] - '0');
		return (int)(sign * n);
	}

	//-----------------------------------------------------------------------------
	// Purpose: Input handler that sets the scroll speed.
	//-----------------------------------------------------------------------------
	void InputSetScrollSpeed( inputdata_t inputdata )
	{
		m_flScrollSpeed = inputdata.value.Float();
	}

	public void SetMaterial( string pName )
	{
		m_strRopeMaterialModel = pName;	// AllocPooledString( pName )
		m_iRopeMaterialModelIndex = PrecacheModel( m_strRopeMaterialModel );
	}
}
