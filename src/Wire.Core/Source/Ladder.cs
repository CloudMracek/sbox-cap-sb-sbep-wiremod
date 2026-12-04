using System;
using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Source;

// func_ladder.h / func_ladder.cpp (shared, server build: !CLIENT_DLL, GAME_DLL) of the Source SDK 2013: func_useableladder and info_ladder_dismount.
// GAP: IMPLEMENT_NETWORKCLASS_ALIASED / BEGIN_NETWORK_TABLE (DT_FuncLadder, DT_InfoLadderDismount), CNetworkVector / CNetworkVar and
// UpdateTransmitState (FL_EDICT_PVSCHECK): no DT networking; the C_FuncLadder client class is the same code with CLIENT_DLL and is not separate here.
// GAP: AddEFlags( EFL_FORCE_CHECK_TRANSMIT ): no transmit rules. DrawDebugGeometryOverlays (NDebugOverlay::Box / EntityBounds) and the
// m_debugOverlays bits (sv_showladders, developer): no debug overlays in the port, the method is kept as a no-op with the body in the comment.
// GAP: the player's ladder movement (CGameMovement::LadderMove, CBasePlayer::Use of a ladder) reads CFuncLadder::GetLadder / GetTopPosition /
// GetBottomPosition / ComputeLadderDir / DontGetOnLadder from the player movement; the port's player movement is not the Source movement, so
// nothing calls them: the ladders and dismount points are held and answer the same queries.

public class CInfoLadderDismount : CBaseEntity
{
	public static readonly List<CInfoLadderDismount> s_Dismounts = new();

	public CInfoLadderDismount()
	{
		s_Dismounts.Add( this );
	}

	// ~CInfoLadderDismount
	public override void UpdateOnRemove()
	{
		s_Dismounts.Remove( this );
		base.UpdateOnRemove();
	}

	public virtual void DrawDebugGeometryOverlays()
	{
		// BaseClass::DrawDebugGeometryOverlays(); if ( developer.GetBool() ) NDebugOverlay::Box( GetAbsOrigin(), Vector( -16, -16, 0 ), Vector( 16, 16, 8 ), 127, 127, 127, 127, 0 );
	}

	public override void SpawnSrc()
	{
		base.SpawnSrc();

		// Entity is symbolid
		SetSolidSrc( SOLID_NONE );
		SetMoveTypeSrc( MOVETYPE_NONE );
		SetCollisionGroup( COLLISION_GROUP_NONE );

		//AddFlag( FL_WORLDBRUSH );
		m_ModelName = null;	// SetModelName( NULL_STRING )

		// Make entity invisible
		AddEffects( EF_NODRAW );
		// No model but should still network
		// AddEFlags( EFL_FORCE_CHECK_TRANSMIT ); GAP: no transmit rules
	}

	public static int GetDismountCount()
	{
		return s_Dismounts.Count;
	}

	public static CInfoLadderDismount GetDismount( int index )
	{
		return s_Dismounts[index];
	}
}

// Spawnflags
// SF_LADDER_DONTGETON: Set for ladders that are acting as automount points, but not really ladders

//-----------------------------------------------------------------------------
// Purpose: A player-climbable ladder
//-----------------------------------------------------------------------------
public class CFuncLadder : CBaseEntity
{
	public const int SF_LADDER_DONTGETON = 1;

	// VEC_HULL_MIN / VEC_HULL_MAX (const.h), MAX_COORD_INTEGER, MASK_PLAYERSOLID_BRUSHONLY (CONTENTS_SOLID | MOVEABLE | WINDOW | PLAYERCLIP | GRATE)
	static readonly Vec3 VEC_HULL_MIN = new( -16, -16, 0 ), VEC_HULL_MAX = new( 16, 16, 72 );
	const double MAX_COORD_INTEGER = 16384;
	const int MASK_PLAYERSOLID_BRUSHONLY = 0x1400B;

	public static readonly SrcConVar sv_showladders = new( "sv_showladders", "0" );	// Show bbox and dismount points for all ladders (must be set before level load.)

	public static readonly List<CFuncLadder> s_Ladders = new();

	// Movement vector from "bottom" to "top" of ladder
	public Vec3 m_vecLadderDir;

	// Dismount points near top/bottom of ladder, precomputed
	readonly List<CInfoLadderDismount> m_Dismounts = new();

	// Endpoints for checking for mount/dismount
	public Vec3 m_vecPlayerMountPositionTop;
	public Vec3 m_vecPlayerMountPositionBottom;

	bool m_bDisabled;
	bool m_bFakeLadder;

	string? m_surfacePropName;
	//-----------------------------------------------------
	//	Outputs
	//-----------------------------------------------------
	public COutputEvent m_OnPlayerGotOnLadder = new();
	public COutputEvent m_OnPlayerGotOffLadder = new();

	static readonly datamap_t s_DataDesc = new( "CFuncLadder", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CFuncLadder>( fieldtype_t.FIELD_VECTOR, "point0", ( e, v ) => e.m_vecPlayerMountPositionTop = v.Vector3D() ),
		DataDesc.DEFINE_KEYFIELD<CFuncLadder>( fieldtype_t.FIELD_VECTOR, "point1", ( e, v ) => e.m_vecPlayerMountPositionBottom = v.Vector3D() ),
		DataDesc.DEFINE_KEYFIELD<CFuncLadder>( fieldtype_t.FIELD_BOOLEAN, "StartDisabled", ( e, v ) => e.m_bDisabled = v.Bool() ),

		DataDesc.DEFINE_KEYFIELD<CFuncLadder>( fieldtype_t.FIELD_STRING, "ladderSurfaceProperties", ( e, v ) => e.m_surfacePropName = v.StringT() ),
		DataDesc.DEFINE_INPUTFUNC<CFuncLadder>( fieldtype_t.FIELD_VOID, "Enable", ( e, d ) => e.InputEnable( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncLadder>( fieldtype_t.FIELD_VOID, "Disable", ( e, d ) => e.InputDisable( d ) ),

		DataDesc.DEFINE_OUTPUT<CFuncLadder>( e => e.m_OnPlayerGotOnLadder, "OnPlayerGotOnLadder" ),
		DataDesc.DEFINE_OUTPUT<CFuncLadder>( e => e.m_OnPlayerGotOffLadder, "OnPlayerGotOffLadder" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CFuncLadder()
	{
		m_bDisabled = false;
		s_Ladders.Add( this );
	}

	// ~CFuncLadder
	public override void UpdateOnRemove()
	{
		s_Ladders.Remove( this );
		base.UpdateOnRemove();
	}

	public static int GetLadderCount()
	{
		return s_Ladders.Count;
	}

	public static CFuncLadder? GetLadder( int index )
	{
		if ( index < 0 || index >= s_Ladders.Count )
			return null;

		return s_Ladders[index];
	}

	TraceResult TraceHullAt( Vec3 start, Vec3 end, Vec3 mins, Vec3 maxs )
	{
		// UTIL_TraceHull( start, end, mins, maxs, MASK_PLAYERSOLID_BRUSHONLY, NULL, COLLISION_GROUP_PLAYER_MOVEMENT, &tr )
		return GmodWorld.Current.Game.TraceHull( new TraceData { Start = start, EndPos = end, Mins = mins, Maxs = maxs, Mask = MASK_PLAYERSOLID_BRUSHONLY } );
	}

	public override void SpawnSrc()
	{
		base.SpawnSrc();

		// Entity is symbolid
		SetSolidSrc( SOLID_NONE );
		SetMoveTypeSrc( MOVETYPE_NONE );
		SetCollisionGroup( COLLISION_GROUP_NONE );

		//AddFlag( FL_WORLDBRUSH );
		m_ModelName = null;	// SetModelName( NULL_STRING )

		// Make entity invisible
		AddEffects( EF_NODRAW );
		// No model but should still network
		// AddEFlags( EFL_FORCE_CHECK_TRANSMIT ); GAP: no transmit rules

		Vec3 playerMins = VEC_HULL_MIN;
		Vec3 playerMaxs = VEC_HULL_MAX;

		// This will swap them if they are inverted
		SetEndPoints( m_vecPlayerMountPositionTop, m_vecPlayerMountPositionBottom );

		TraceResult bottomtrace = TraceHullAt( m_vecPlayerMountPositionBottom, m_vecPlayerMountPositionBottom, playerMins, playerMaxs );
		TraceResult toptrace = TraceHullAt( m_vecPlayerMountPositionTop, m_vecPlayerMountPositionTop, playerMins, playerMaxs );

		if ( bottomtrace.StartSolid || toptrace.StartSolid )
		{
			if ( bottomtrace.StartSolid )
			{
				// DevMsg( 1, "Warning, funcladder with blocked bottom point (%.2f %.2f %.2f) stuck in (%s)\n", ... )
				SrcLog.Warning( $"Warning, funcladder with blocked bottom point ({m_vecPlayerMountPositionBottom.X:F2} {m_vecPlayerMountPositionBottom.Y:F2} {m_vecPlayerMountPositionBottom.Z:F2}) stuck in ({(bottomtrace.Entity != null ? "entity" : "NULL")})" );
			}
			if ( toptrace.StartSolid )
			{
				SrcLog.Warning( $"Warning, funcladder with blocked top point ({m_vecPlayerMountPositionTop.X:F2} {m_vecPlayerMountPositionTop.Y:F2} {m_vecPlayerMountPositionTop.Z:F2}) stuck in ({(toptrace.Entity != null ? "entity" : "NULL")})" );
			}

			// Force geometry overlays on, but only if developer 2 is set...
			// if ( developer.GetInt() > 1 ) m_debugOverlays |= OVERLAY_TEXT_BIT; GAP: no debug overlays
		}

		m_vecPlayerMountPositionTop -= GetAbsOrigin();
		m_vecPlayerMountPositionBottom -= GetAbsOrigin();

		// Compute mins, maxs of points
		//
		double[] mins = { MAX_COORD_INTEGER, MAX_COORD_INTEGER, MAX_COORD_INTEGER };
		double[] maxs = { -MAX_COORD_INTEGER, -MAX_COORD_INTEGER, -MAX_COORD_INTEGER };
		double[] bottom = { m_vecPlayerMountPositionBottom.X, m_vecPlayerMountPositionBottom.Y, m_vecPlayerMountPositionBottom.Z };
		double[] top = { m_vecPlayerMountPositionTop.X, m_vecPlayerMountPositionTop.Y, m_vecPlayerMountPositionTop.Z };
		int i;
		for ( i = 0; i < 3; i++ )
		{
			if ( bottom[i] < mins[i] )
			{
				mins[i] = bottom[i];
			}
			if ( bottom[i] > maxs[i] )
			{
				maxs[i] = bottom[i];
			}
			if ( top[i] < mins[i] )
			{
				mins[i] = top[i];
			}
			if ( top[i] > maxs[i] )
			{
				maxs[i] = top[i];
			}
		}

		// Expand mins/maxs by player hull size
		var vmins = new Vec3( mins[0], mins[1], mins[2] ) + playerMins;
		var vmaxs = new Vec3( maxs[0], maxs[1], maxs[2] ) + playerMaxs;

		// UTIL_SetSize( this, mins, maxs )
		m_vecMins = vmins;
		m_vecMaxs = vmaxs;

		m_bFakeLadder = HasSpawnFlags( SF_LADDER_DONTGETON );
	}

	//-----------------------------------------------------------------------------
	// Purpose: Called after all entities have spawned or after reload from .sav file
	//-----------------------------------------------------------------------------
	public override void ActivateSrc()
	{
		// Chain to base class
		base.ActivateSrc();

		// Re-hook up ladder dismount points
		SearchForDismountPoints();

		// Show debugging UI if it's active
		// if ( sv_showladders.GetBool() ) m_debugOverlays |= OVERLAY_TEXT_BIT; GAP: no debug overlays
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	//-----------------------------------------------------------------------------
	public void SearchForDismountPoints()
	{
		Vec3 topPos;
		Vec3 bottomPos;

		GetTopPosition( out topPos );
		GetBottomPosition( out bottomPos );

		float dismount_radius = 100.0f;

		Vec3 vecBottomToTop = topPos - bottomPos;
		float ladderLength = (float)vecBottomToTop.Length;	// VectorNormalize( vecBottomToTop ) returns the length
		vecBottomToTop = ladderLength > 0 ? vecBottomToTop * (1.0 / ladderLength) : vecBottomToTop;

		float recheck = 40.0f;

		// add both sets of nodes
		FindNearbyDismountPoints( topPos, dismount_radius, m_Dismounts );
		FindNearbyDismountPoints( bottomPos, dismount_radius, m_Dismounts );

		while ( true )
		{
			ladderLength -= recheck;
			if ( ladderLength <= 0.0f )
				break;
			bottomPos += recheck * vecBottomToTop;
			FindNearbyDismountPoints( bottomPos, dismount_radius, m_Dismounts );
		}
	}

	public void SetEndPoints( Vec3 p1, Vec3 p2 )
	{
		m_vecPlayerMountPositionTop = p1;
		m_vecPlayerMountPositionBottom = p2;

		if ( m_vecPlayerMountPositionBottom.Z > m_vecPlayerMountPositionTop.Z )
		{
			Vec3 temp = m_vecPlayerMountPositionBottom;
			m_vecPlayerMountPositionBottom = m_vecPlayerMountPositionTop;
			m_vecPlayerMountPositionTop = temp;
		}

		Vec3 playerMins = VEC_HULL_MIN;
		Vec3 playerMaxs = VEC_HULL_MAX;

		TraceResult result = TraceHullAt( m_vecPlayerMountPositionTop + new Vec3( 0, 0, 4 ), m_vecPlayerMountPositionTop, playerMins, playerMaxs );

		if ( !result.StartSolid )
		{
			m_vecPlayerMountPositionTop = result.HitPos;
		}

		result = TraceHullAt( m_vecPlayerMountPositionBottom + new Vec3( 0, 0, 4 ), m_vecPlayerMountPositionBottom, playerMins, playerMaxs );

		if ( !result.StartSolid )
		{
			m_vecPlayerMountPositionBottom = result.HitPos;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	//-----------------------------------------------------------------------------
	public virtual void DrawDebugGeometryOverlays()
	{
		// NDebugOverlay::Box( topPosition, playerMins, playerMaxs, 255,0,0,127, 0 ) and the bottom, dismount point and EntityBounds boxes: GAP, no debug overlays.
	}

	/// <summary>CBaseEntity::ComputeAbsPosition( vecLocalPosition, &amp;absPosition ): through the move parent's entity to world transform.</summary>
	void ComputeAbsPosition( Vec3 vecLocalPosition, out Vec3 pAbsPosition )
	{
		CBaseEntity? pMoveParent = GetParent() as CBaseEntity;
		if ( pMoveParent == null )
		{
			pAbsPosition = vecLocalPosition;
		}
		else
		{
			pAbsPosition = pMoveParent.LocalToWorld( vecLocalPosition );	// VectorTransform( vecLocalPosition, pMoveParent->EntityToWorldTransform(), *pAbsPosition )
		}
	}

	public void GetTopPosition( out Vec3 org )
	{
		ComputeAbsPosition( m_vecPlayerMountPositionTop + GetLocalOrigin(), out org );
	}

	public void GetBottomPosition( out Vec3 org )
	{
		ComputeAbsPosition( m_vecPlayerMountPositionBottom + GetLocalOrigin(), out org );
	}

	public void ComputeLadderDir( out Vec3 bottomToTopVec )
	{
		Vec3 top;
		Vec3 bottom;

		GetTopPosition( out top );
		GetBottomPosition( out bottom );

		bottomToTopVec = top - bottom;
	}

	public int GetDismountCount()
	{
		return m_Dismounts.Count;
	}

	public CInfoLadderDismount? GetDismount( int index_ )
	{
		if ( index_ < 0 || index_ >= m_Dismounts.Count )
			return null;
		return m_Dismounts[index_];
	}

	public void FindNearbyDismountPoints( Vec3 origin, float radius, List<CInfoLadderDismount> list )
	{
		CBaseEntity? pEntity = null;
		while ( (pEntity = gEntList.FindEntityByClassnameWithin( pEntity, "info_ladder_dismount", origin, radius )) != null )
		{
			CInfoLadderDismount landingspot = (CInfoLadderDismount)pEntity;

			// TODO: Tell the client about this.
			// If spot has a target, then if the target is not this ladder, don't add to our list.
			if ( landingspot.m_target != null )
			{
				if ( landingspot.GetNextTarget() != this )
				{
					continue;
				}
			}

			if ( !list.Contains( landingspot ) )
			{
				list.Add( landingspot );
			}
		}
	}

	void InputEnable( inputdata_t inputdata )
	{
		m_bDisabled = false;
	}

	void InputDisable( inputdata_t inputdata )
	{
		m_bDisabled = true;
	}

	public bool IsEnabled() => !m_bDisabled;

	public void PlayerGotOn( CBaseEntity pPlayer )
	{
		m_OnPlayerGotOnLadder.FireOutput( pPlayer, this );
		pPlayer.EmitSoundSrc( "Ladder.StepRight" );
	}

	public void PlayerGotOff( CBaseEntity pPlayer )
	{
		m_OnPlayerGotOffLadder.FireOutput( pPlayer, this );
	}

	public bool DontGetOnLadder() => m_bFakeLadder;

	public string? GetSurfacePropName()
	{
		if ( m_surfacePropName == null )
			return null;
		return m_surfacePropName;
	}

	/// <summary>FuncLadder_GetSurfaceprops( pLadderEntity )</summary>
	public static string FuncLadder_GetSurfaceprops( CBaseEntity pLadderEntity )
	{
		if ( pLadderEntity is CFuncLadder pLadder )
		{
			if ( pLadder.GetSurfacePropName() != null )
				return pLadder.GetSurfacePropName()!;
		}
		return "ladder";
	}
}
