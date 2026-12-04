using System;
using System.Collections.Generic;
using Wire.Gmod;
using Vector = System.Numerics.Vector3;
using static Wire.Source.RopeShared;

namespace Wire.Source;

// c_rope.cpp / c_rope.h (client) of the Source SDK 2013: the client half of move_rope and keyframe_rope. The simulation (CPhysicsDelegate, ClientThink,
// DetectRestingState, InitRopePhysics, ConstrainNodesBetweenEndpoints), the wind gusts, ShakeRope, ShakeRopesCallback, GetRopesIntersectingAABB and BuildRope
// (the Catmull-Rom subdivision that fills RopeSegData_t) are translated.
// GAP: IMPLEMENT_CLIENTCLASS_DT_NOBASE( C_RopeKeyframe, DT_RopeKeyframe ) and entity messages: no DT networking. Receive() reads the recv table fields from the
// server entity (the same fields, m_iRopeMaterialModelIndex .. m_iParentAttachment), RecvProxy_RecomputeSprings runs for m_Slack and m_RopeLength, and the
// CRopeKeyframe.OnForceMessage floats are read by ReceiveMessage.
// GAP: CRopeManager::DrawRenderCache runs without the call queue (r_queued_ropes, m_RopeQueuedRenderCaches, the queued call memory): the non-queued path. The
// strips are built by CBeamSegDraw / CMeshBuilder, which are shims (BeamSegDraw.cs) that hand the triangle lists to MeshSink. GetSolidMaterial / GetBackMaterial:
// materials->FindMaterial( "cable/cable" ) is not available, the material names are held (m_pMaterial, m_pBackMaterial) and m_TextureHeight stays 1
// (m_pMaterial->GetMappingHeight()), so the texture coordinates use 1; the renderer glue resolves the name to the .vmt's $basetexture.
// GAP: engine->ComputeLighting( vPos, NULL, true, m_LightValues[i], boxColors ) (CalcLightValues): no lightmap sampling, the values are the full-bright (1, 1, 1).
// GAP: UTIL_TraceHull( ..., Vector(-2,-2,-2), Vector(2,2,2), MASK_SOLID_BRUSHONLY ): the shim traces the hull as a line and returns no plane, so the plane
// normal is the trace's HitNormal and plane.dist is normal.Dot( HitPos ).
// GAP: C_BaseEntity::GetAttachment( iAttachment, ... ) (studio attachments), ROPE_PLAYER_WPN_ATTACH (C_BasePlayer::GetRenderedWeaponModel / "buff_attach"): not
// available, an attachment index falls through to WorldSpaceCenter() exactly like the SDK's failed GetAttachment.
// GAP: MainViewOrigin() (view.cpp): the eye position of the local player, or the origin when there is none.
// GAP: DispatchEffect( "TF_HolidayLight" ): TF2 only (IsHolidayLightMode is false: USES_ECON_ITEMS is not defined in the SDK 2013 base), not translated.
// GAP: mat_fullbright, r_drawropes, r_queued_ropes, ScreenWidth, engine->GetDXSupportLevel() > 70 and IsAAEnabled: the convars hold their defaults; the fake
// AA branch of BuildRope runs when a "_back" material exists, which the material lookup cannot say, so it is the no-smoothing branch.
// GAP: m_bReadyToDraw, IsDormant(), SetCollisionBounds, UpdateVisibility, SetNextClientThink: the client entity has no engine render state; they are fields.

public class BeamSeg_t
{
	public Vector m_vPos;
	public Vector m_vColor;
	public float m_flTexCoord;
	public float m_flWidth;
	public float m_flAlpha;
}

public class RopeSegData_t
{
	public const int MAX_ROPE_SEGMENTS = ROPE_MAX_SEGMENTS + (ROPE_MAX_SEGMENTS - 1) * C_RopeKeyframe.MAX_ROPE_SUBDIVS;

	public int m_nSegmentCount;
	public BeamSeg_t[] m_Segments = MakeSegs();
	public float[] m_BackWidths = new float[MAX_ROPE_SEGMENTS];

	// If this is less than rope_solid_minwidth and rope_solid_minalpha is 0, then we can avoid drawing..
	public float m_flMaxBackWidth;

	static BeamSeg_t[] MakeSegs()
	{
		var a = new BeamSeg_t[MAX_ROPE_SEGMENTS];
		for ( int i = 0; i < a.Length; i++ ) a[i] = new BeamSeg_t();
		return a;
	}
}

public class CRopeManager
{
	public class RopeRenderData_t
	{
		public string? m_pSolidMaterial;
		public string? m_pBackMaterial;
		public List<C_RopeKeyframe> m_aCache = new();
	}

	public const int MAX_ROPE_RENDERCACHE = 128;
	public readonly List<RopeRenderData_t> m_aRenderCache = new();

	public void ResetRenderCache()
	{
		foreach ( var c in m_aRenderCache )
			c.m_aCache.Clear();
	}

	public void AddToRenderCache( C_RopeKeyframe pRope )
	{
		if ( pRope.GetSolidMaterial() == null )
		{
			return;
		}

		// Find the current rope list.
		RopeRenderData_t? cache = null;
		foreach ( var c in m_aRenderCache )
			if ( pRope.GetSolidMaterial() == c.m_pSolidMaterial && pRope.GetBackMaterial() == c.m_pBackMaterial ) { cache = c; break; }

		// If we didn't find one, then allocate the mofo.
		if ( cache == null )
		{
			cache = new RopeRenderData_t { m_pSolidMaterial = pRope.GetSolidMaterial(), m_pBackMaterial = pRope.GetBackMaterial() };
			m_aRenderCache.Add( cache );
		}

		if ( cache.m_aCache.Count >= MAX_ROPE_RENDERCACHE )
		{
			SrcLog.Warning( "CRopeManager::AddToRenderCache count to large for cache!\n" );
			return;
		}

		cache.m_aCache.Add( pRope );
	}

	public void RemoveRopeFromQueuedRenderCaches( C_RopeKeyframe pRope )
	{
		foreach ( var c in m_aRenderCache )
			c.m_aCache.Remove( pRope );
	}

	static readonly SrcConVar rope_rendersolid = new( "rope_rendersolid", "1" );
	static readonly SrcConVar rope_solid_minwidth = new( "rope_solid_minwidth", "0.3" );
	static readonly SrcConVar rope_solid_maxwidth = new( "rope_solid_maxwidth", "1" );
	static readonly SrcConVar rope_solid_minalpha = new( "rope_solid_minalpha", "0.0" );
	static readonly SrcConVar rope_solid_maxalpha = new( "rope_solid_maxalpha", "1" );
	static readonly SrcConVar r_drawropes = new( "r_drawropes", "1" );

	int m_nSegmentCacheCount;
	readonly List<RopeSegData_t> m_aSegmentCache = new();
	string? m_pDepthWriteMaterial;

	/// <summary>CurrentViewForward() / CurrentViewOrigin() of view.cpp: set by the renderer glue (ClientEffectsSystem) before DrawRenderCache.</summary>
	public Vector m_ViewForward, m_ViewOrigin;

	// ShouldUseFakeAA( pBackMaterial ): pBackMaterial && rope_smooth && engine->GetDXSupportLevel() > 70 && !IsAAEnabled(): the back material is null (GAP, header).
	static bool ShouldUseFakeAA( string? pBackMaterial ) => pBackMaterial != null;

	public void DrawRenderCache( bool bShadowDepth )
	{
		int iRenderCacheCount = m_aRenderCache.Count;

		if ( iRenderCacheCount == 0 )
			return;

		Vector vForward = m_ViewForward;
		Vector vOrigin = m_ViewOrigin;

		// r_queued_ropes / the material queue's call queue: GAP, no queue, the non-queued branch
		DrawRenderCache_NonQueued( bShadowDepth, m_aRenderCache, iRenderCacheCount, vForward, vOrigin, null );
	}

	public void DrawRenderCache_NonQueued( bool bShadowDepth, List<RopeRenderData_t> pRenderCache, int nRenderCacheCount, Vector vCurrentViewForward, Vector vCurrentViewOrigin, C_RopeKeyframe.BuildRopeQueuedData_t[]? pBuildRopeQueuedData )
	{
		// Check to see if we want to render the ropes.
		if ( !r_drawropes.GetBool() )
		{
			return;
		}

		if ( bShadowDepth && m_pDepthWriteMaterial == null )
		{
			// FindProceduralMaterial( "__DepthWrite01", ... ) with $no_fullbright 1, $alphatest 0, $nocull 1: GAP, no shadow depth pass runs here
			m_pDepthWriteMaterial = "__DepthWrite01";
		}

		var pRenderContext = new IMatRenderContext();	// CMatRenderContextPtr pRenderContext( materials )

		for ( int iRenderCache = 0; iRenderCache < nRenderCacheCount; ++iRenderCache )
		{
			int nCacheCount = pRenderCache[iRenderCache].m_aCache.Count;

			if ( nCacheCount == 0 )
				continue;

			ResetSegmentCache( nCacheCount );

			for ( int iCache = 0; iCache < nCacheCount; ++iCache )
			{
				C_RopeKeyframe? pRope = pRenderCache[iRenderCache].m_aCache[iCache];
				if ( pRope != null )
				{
					RopeSegData_t? pRopeSegment = GetNextSegmentFromCache();

					//to unify the BuildRope code, emulate the queued data
					var stackQueuedData = pRope.MakeQueuedData();
					pRope.BuildRope( pRopeSegment, vCurrentViewForward, vCurrentViewOrigin, stackQueuedData, false );
				}
			}

			int nVertCount = 0;
			int nIndexCount = 0;
			for ( int iSegmentCache = 0; iSegmentCache < m_nSegmentCacheCount; ++iSegmentCache )
			{
				nVertCount += ( m_aSegmentCache[iSegmentCache].m_nSegmentCount * 2 );
				nIndexCount += ( ( m_aSegmentCache[iSegmentCache].m_nSegmentCount - 1 ) * 6 );
			}

			// Render the non-solid portion of the ropes.
			bool bRenderNonSolid = !bShadowDepth && ShouldUseFakeAA( pRenderCache[iRenderCache].m_pBackMaterial );
			if ( bRenderNonSolid )
			{
				RenderNonSolidRopes( pRenderContext, pRenderCache[iRenderCache].m_pBackMaterial, nVertCount, nIndexCount );
			}

			// Render the solid portion of the ropes.
			if ( rope_rendersolid.GetInt() != 0 )
			{
				if ( bShadowDepth )
					RenderSolidRopes( pRenderContext, m_pDepthWriteMaterial, nVertCount, nIndexCount, bRenderNonSolid );
				else
					RenderSolidRopes( pRenderContext, pRenderCache[iRenderCache].m_pSolidMaterial, nVertCount, nIndexCount, bRenderNonSolid );
			}
		}
		ResetSegmentCache( 0 );
	}

	void RenderNonSolidRopes( IMatRenderContext pRenderContext, string? pMaterial, int nVertCount, int nIndexCount )
	{
		// Render the solid portion of the ropes.
		var meshBuilder = new CMeshBuilder();
		IMesh pMesh = pRenderContext.GetDynamicMesh( true, null, null, pMaterial );
		meshBuilder.Begin( pMesh, CMeshBuilder.MATERIAL_TRIANGLES, nVertCount, nIndexCount );

		var beamSegment = new CBeamSegDraw();

		int nVerts = 0;
		for ( int iSegmentCache = 0; iSegmentCache < m_nSegmentCacheCount; ++iSegmentCache )
		{
			int nSegmentCount = m_aSegmentCache[iSegmentCache].m_nSegmentCount;
			beamSegment.Start( pRenderContext, nSegmentCount, pMaterial, meshBuilder, nVerts );
			for ( int iSegment = 0; iSegment < nSegmentCount; ++iSegment )
			{
				beamSegment.NextSeg( m_aSegmentCache[iSegmentCache].m_Segments[iSegment] );
			}
			beamSegment.End();
			nVerts += ( m_aSegmentCache[iSegmentCache].m_nSegmentCount * 2 );
		}

		meshBuilder.End();
		pMesh.Draw();
	}

	void RenderSolidRopes( IMatRenderContext pRenderContext, string? pMaterial, int nVertCount, int nIndexCount, bool bRenderNonSolid )
	{
		// Render the solid portion of the ropes.
		var meshBuilder = new CMeshBuilder();
		IMesh pMesh = pRenderContext.GetDynamicMesh( true, null, null, pMaterial );
		meshBuilder.Begin( pMesh, CMeshBuilder.MATERIAL_TRIANGLES, nVertCount, nIndexCount );

		var beamSegment = new CBeamSegDraw();

		if ( bRenderNonSolid )
		{
			int nVerts = 0;
			for ( int iSegmentCache = 0; iSegmentCache < m_nSegmentCacheCount; ++iSegmentCache )
			{
				RopeSegData_t pSegData = m_aSegmentCache[iSegmentCache];

				// If it's all going to be 0 alpha, then just skip drawing this one.
				if ( rope_solid_minalpha.GetFloat() == 0.0 && pSegData.m_flMaxBackWidth <= rope_solid_minwidth.GetFloat() )
					continue;

				int nSegmentCount = m_aSegmentCache[iSegmentCache].m_nSegmentCount;
				beamSegment.Start( pRenderContext, nSegmentCount, pMaterial, meshBuilder, nVerts );
				for ( int iSegment = 0; iSegment < nSegmentCount; ++iSegment )
				{
					BeamSeg_t pSeg = m_aSegmentCache[iSegmentCache].m_Segments[iSegment];
					pSeg.m_flWidth = m_aSegmentCache[iSegmentCache].m_BackWidths[iSegment];

					// To avoid aliasing, the "solid" version of the rope on xbox is just "more solid",
					// and it has its own values controlling its alpha.
					pSeg.m_flAlpha = CClient_Precipitation.RemapVal( pSeg.m_flWidth,
						rope_solid_minwidth.GetFloat(),
						rope_solid_maxwidth.GetFloat(),
						rope_solid_minalpha.GetFloat(),
						rope_solid_maxalpha.GetFloat() );

					pSeg.m_flAlpha = Math.Clamp( pSeg.m_flAlpha, 0.0f, 1.0f );

					beamSegment.NextSeg( m_aSegmentCache[iSegmentCache].m_Segments[iSegment] );
				}
				beamSegment.End();
				nVerts += ( m_aSegmentCache[iSegmentCache].m_nSegmentCount * 2 );
			}
		}
		else
		{
			int nVerts = 0;
			for ( int iSegmentCache = 0; iSegmentCache < m_nSegmentCacheCount; ++iSegmentCache )
			{
				int nSegmentCount = m_aSegmentCache[iSegmentCache].m_nSegmentCount;
				beamSegment.Start( pRenderContext, nSegmentCount, pMaterial, meshBuilder, nVerts );
				for ( int iSegment = 0; iSegment < nSegmentCount; ++iSegment )
				{
					beamSegment.NextSeg( m_aSegmentCache[iSegmentCache].m_Segments[iSegment] );
				}
				beamSegment.End();
				nVerts += ( m_aSegmentCache[iSegmentCache].m_nSegmentCount * 2 );
			}
		}

		meshBuilder.End();
		pMesh.Draw();
	}

	void ResetSegmentCache( int nMaxSegments )
	{
		m_nSegmentCacheCount = 0;
		if ( nMaxSegments != 0 )
		{
			// m_aSegmentCache.EnsureCount( nMaxSegments )
			while ( m_aSegmentCache.Count < nMaxSegments ) m_aSegmentCache.Add( new RopeSegData_t() );
		}
		else
			m_aSegmentCache.Clear();	// Purge
	}

	RopeSegData_t? GetNextSegmentFromCache()
	{
		if ( m_nSegmentCacheCount >= m_aSegmentCache.Count )
		{
			SrcLog.Warning( "CRopeManager::GetNextSegmentFromCache too many segments for cache!\n" );
			return null;
		}

		++m_nSegmentCacheCount;
		return m_aSegmentCache[m_nSegmentCacheCount - 1];
	}

	public bool IsHolidayLightMode() => false;	// see the GAP above
	public int GetHolidayLightStyle() => 0;
}

public class C_RopeKeyframe : IClientEntity
{
	public const int MAX_ROPE_SUBDIVS = 8;

	// ConVars
	static readonly SrcConVar rope_shake = new( "rope_shake", "0" );
	static readonly SrcConVar rope_subdiv = new( "rope_subdiv", "2" );			// Rope subdivision amount, 0 .. MAX_ROPE_SUBDIVS
	static readonly SrcConVar rope_collide = new( "rope_collide", "1" );		// Collide rope with the world
	static readonly SrcConVar mat_fullbright = new( "mat_fullbright", "0" );
	static readonly SrcConVar r_drawropes = new( "r_drawropes", "1" );
	static readonly SrcConVar r_ropetranslucent = new( "r_ropetranslucent", "1" );
	static readonly SrcConVar rope_wind_dist = new( "rope_wind_dist", "1000" );	// Don't use CPU applying small wind gusts to ropes when they're past this distance.
	static readonly SrcConVar rope_averagelight = new( "rope_averagelight", "1" );

	const float ROPE_IMPULSE_DECAY = 0.95f;
	const int ROPE_IMPULSE_SCALE = 20;
	const int WIND_FORCE_FACTOR = 10;

	// Active ropes.
	static readonly List<C_RopeKeyframe> g_Ropes = new();

	static readonly Vector[] g_FullBright_LightValues = MakeFullBright();
	static Vector[] MakeFullBright() { var a = new Vector[ROPE_MAX_SEGMENTS]; for ( int i = 0; i < a.Length; i++ ) a[i] = new Vector( 1, 1, 1 ); return a; }

	// Precalculated info for rope subdivision.
	static readonly Vector[][] g_RopeSubdivs = MakeSubdivs();
	static Vector[][] MakeSubdivs()
	{
		var a = new Vector[MAX_ROPE_SUBDIVS][];
		for ( int iSubdiv = 0; iSubdiv < MAX_ROPE_SUBDIVS; iSubdiv++ )
		{
			a[iSubdiv] = new Vector[MAX_ROPE_SUBDIVS];
			for ( int i = 0; i <= iSubdiv; i++ )
			{
				float t = (float)(i + 1) / (iSubdiv + 1);
				a[iSubdiv][i] = new Vector( t, t * t, t * t * t );
			}
		}
		return a;
	}

	//interesting barbed-wire-looking effect
	static readonly int g_nBarbedSubdivs = 3;
	static readonly Vector[] g_BarbedSubdivs = {	new Vector( 1.5f,	1.5f * 1.5f,	1.5f * 1.5f * 1.5f ),
													new Vector( -0.5f,	-0.5f * -0.5f,	-0.5f * -0.5f * -0.5f ),
													new Vector( 0.5f,	0.5f * 0.5f,	0.5f * 0.5f * 0.5f ) };

	// This can be exposed through the entity if we ever care.
	static readonly float g_flLockAmount = 0.1f;
	static readonly float g_flLockFalloff = 0.3f;

	public static readonly CRopeManager s_RopeManager = new();
	public static CRopeManager RopeManager() => s_RopeManager;

	class CPhysicsDelegate : CSimplePhysics.IHelper
	{
		public C_RopeKeyframe m_pKeyframe = null!;

		public void GetNodeForces( CSimplePhysics.CNode[] pNodes, int iNode, out Vector pAccel )
		{
			// Gravity.
			pAccel = Vector.Zero;
			if ( (m_pKeyframe.GetRopeFlags() & ROPE_NO_GRAVITY) == 0 )
			{
				pAccel = ROPE_GRAVITY;
			}

			if ( !m_pKeyframe.m_LinksTouchingSomething[iNode] && m_pKeyframe.m_bApplyWind )
			{
				EnvWindShared.GetWindspeedAtTime( (float)GmodWorld.Current.CurTime, out Vector vecWindVel );
				if ( vecWindVel.LengthSquared() > 0 )
				{
					pAccel += WIND_FORCE_FACTOR * vecWindVel;	// VectorMA( *pAccel, WIND_FORCE_FACTOR, vecWindVel, *pAccel )
				}
				else
				{
					if ( m_pKeyframe.m_flCurrentGustTimer < m_pKeyframe.m_flCurrentGustLifetime )
					{
						float div = m_pKeyframe.m_flCurrentGustTimer / m_pKeyframe.m_flCurrentGustLifetime;
						float scale = 1 - (float)Math.Cos( div * Math.PI );

						pAccel += m_pKeyframe.m_vWindDir * scale;
					}
				}
			}

			// HACK.. shake the rope around.
			const float scale2 = 15000;
			if ( rope_shake.GetInt() != 0 )
			{
				pAccel += RandomVector( -scale2, scale2 );
			}

			// Apply any instananeous forces and reset
			pAccel += ROPE_IMPULSE_SCALE * m_pKeyframe.m_flImpulse;
			m_pKeyframe.m_flImpulse *= ROPE_IMPULSE_DECAY;
		}

		public void ApplyConstraints( CSimplePhysics.CNode[] pNodes, int nNodes )
		{
			// Collide with the world.
			if ( ((m_pKeyframe.m_RopeFlags & ROPE_COLLIDE) != 0 && rope_collide.GetInt() != 0) || rope_collide.GetInt() == 2 )
			{
				for ( int i = 0; i < nNodes; i++ )
				{
					CSimplePhysics.CNode pNode = pNodes[i];

					int iIteration;
					int nIterations = 10;
					for ( iIteration = 0; iIteration < nIterations; iIteration++ )
					{
						// UTIL_TraceHull( pNode->m_vPrevPos, pNode->m_vPos, Vector(-2,-2,-2), Vector(2,2,2), MASK_SOLID_BRUSHONLY, &traceFilter, &trace ): GAP, see the header
						var trace = GmodWorld.Current.Game.TraceHull( new TraceData
						{
							Start = ClientView.V( pNode.m_vPrevPos ),
							EndPos = ClientView.V( pNode.m_vPos ),
							Mins = new Vec3( -2, -2, -2 ),
							Maxs = new Vec3( 2, 2, 2 ),
							Mask = ClientView.MASK_SOLID_BRUSHONLY,
						} );

						if ( trace.Fraction == 1 )
							break;

						if ( trace.Fraction == 0 || trace.AllSolid || trace.StartSolid )
						{
							m_pKeyframe.m_LinksTouchingSomething[i] = true;
							pNode.m_vPos = pNode.m_vPrevPos;
							break;
						}

						// Apply some friction.
						const float flSlowFactor = 0.3f;
						pNode.m_vPos -= (pNode.m_vPos - pNode.m_vPrevPos) * flSlowFactor;

						// Move it out along the face normal.
						Vector normal = ClientView.V( trace.HitNormal );
						float planeDist = Vector.Dot( normal, ClientView.V( trace.HitPos ) );	// trace.plane.dist: GAP, see the header
						float distBehind = Vector.Dot( normal, pNode.m_vPos ) - planeDist;
						pNode.m_vPos += normal * (-distBehind + 2.2f);
						m_pKeyframe.m_LinksTouchingSomething[i] = true;
					}

					if ( iIteration == nIterations )
						pNodes[i].m_vPos = pNodes[i].m_vPrevPos;
				}
			}

			// Lock the endpoints.
			Ang angles;
			if ( (m_pKeyframe.m_fLockedPoints & ROPE_LOCK_START_POINT) != 0 )
			{
				m_pKeyframe.GetEndPointAttachment( 0, out pNodes[0].m_vPos, out angles );
				if ( (m_pKeyframe.m_fLockedPoints & ROPE_LOCK_START_DIRECTION) != 0 && (nNodes > 3) )
				{
					Vector forward = ClientView.V( SourceMath.AngleVectors( angles ).Forward );

					int parity = 1;
					int nFalloffNodes = Math.Min( 2, nNodes - 2 );
					LockNodeDirection( pNodes, 0, parity, nFalloffNodes, g_flLockAmount, g_flLockFalloff, forward );
				}
			}

			if ( (m_pKeyframe.m_fLockedPoints & ROPE_LOCK_END_POINT) != 0 )
			{
				m_pKeyframe.GetEndPointAttachment( 1, out pNodes[nNodes - 1].m_vPos, out angles );
				if ( (m_pKeyframe.m_fLockedPoints & ROPE_LOCK_END_DIRECTION) != 0 && (nNodes > 3) )
				{
					Vector forward = ClientView.V( SourceMath.AngleVectors( angles ).Forward );

					int parity = -1;
					int nFalloffNodes = Math.Min( 2, nNodes - 2 );
					LockNodeDirection( pNodes, nNodes - 1, parity, nFalloffNodes, g_flLockAmount, g_flLockFalloff, forward );
				}
			}
		}
	}

	/// <summary>LockNodeDirection( pNodes, ... ): pNodes is &amp;pNodes[iBase] here (the SDK passes &amp;pNodes[nNodes-1] for the end).</summary>
	static void LockNodeDirection( CSimplePhysics.CNode[] pNodes, int iBase, int parity, int nFalloffNodes, float flLockAmount, float flLockFalloff, Vector vIdealDir )
	{
		for ( int i = 0; i < nFalloffNodes; i++ )
		{
			CSimplePhysics.CNode n0 = pNodes[iBase + i * parity];
			CSimplePhysics.CNode n1 = pNodes[iBase + (i + 1) * parity];

			Vector vDir = n1.m_vPos - n0.m_vPos;
			float len = vDir.Length();
			if ( len > 0.0001f )
			{
				vDir /= len;

				Vector vActual = VectorLerp( vDir, vIdealDir, flLockAmount );
				n1.m_vPos = n0.m_vPos + vActual * len;

				flLockAmount *= flLockFalloff;
			}
		}
	}

	static Vector RandomVector( float minVal, float maxVal )
		=> new( ClientRandom.RandomFloat( minVal, maxVal ), ClientRandom.RandomFloat( minVal, maxVal ), ClientRandom.RandomFloat( minVal, maxVal ) );

	// Track which links touched something last frame. Used to prevent wind from gusting on them.
	readonly bool[] m_LinksTouchingSomething = new bool[ROPE_MAX_SEGMENTS];
	int m_nLinksTouchingSomething;
	bool m_bApplyWind;
	int m_fPrevLockedPoints;	// Which points are locked down.
	int m_iForcePointMoveCounter;

	// Used to control resting state.
	readonly bool[] m_bPrevEndPointPos = new bool[2];
	readonly Vector[] m_vPrevEndPointPos = new Vector[2];

	float m_flCurScroll;		// for scrolling texture.
	public float m_flScrollSpeed;

	public int m_RopeFlags;				// Combo of ROPE_ flags.
	public int m_iRopeMaterialModelIndex;	// Index of sprite model with the rope's material.

	public CRopePhysics m_RopePhysics = new( ROPE_MAX_SEGMENTS );
	public Vector[] m_LightValues = MakeFullBright();	// light info when the rope is created.

	public int m_nSegments;		// Number of segments.

	public CBaseEntity? m_hStartPoint;	// StartPoint/EndPoint are entities
	public CBaseEntity? m_hEndPoint;
	public short m_iStartAttachment;	// StartAttachment/EndAttachment are attachment points.
	public short m_iEndAttachment;

	public byte m_Subdiv;			// Number of subdivions in between segments.

	public int m_RopeLength;		// Length of the rope, used for tension.
	public int m_Slack;			// Extra length the rope is given.
	public float m_TextureScale;	// pixels per inch

	public int m_fLockedPoints;	// Which points are locked down.

	public float m_Width;

	readonly CPhysicsDelegate m_PhysicsDelegate = new();

	public string? m_pMaterial;
	public string? m_pBackMaterial;		// Optional translucent background material for the rope to help reduce aliasing.

	public int m_TextureHeight;	// Texture height, for texture scale calculations.

	// Instantaneous force
	Vector m_flImpulse;
	Vector m_flPreviousImpulse;

	// Simulated wind gusts.
	float m_flCurrentGustTimer;
	float m_flCurrentGustLifetime;	// How long will the current gust last?

	float m_flTimeToNextGust;		// When will the next wind gust be?
	Vector m_vWindDir;				// What direction does the current gust go in?

	public Vector m_vColorMod;		// Color modulation on all verts?

	readonly Vector[] m_vCachedEndPointAttachmentPos = new Vector[2];
	readonly Ang[] m_vCachedEndPointAttachmentAngle = new Ang[2];

	// In network table, can't bit-compress
	public bool m_bConstrainBetweenEndpoints;	// Simulated segment points won't stretch beyond the endpoints

	bool m_bEndPointAttachmentPositionsDirty;
	bool m_bEndPointAttachmentAnglesDirty;
	bool m_bNewDataThisFrame;		// Set to true in OnDataChanged so that we simulate that frame
	bool m_bPhysicsInitted;		// It waits until all required entities are present to start simulating and rendering.
	public bool m_bReadyToDraw = true;

	static int s_nLastRopeIndex;
	public int m_nRopeIndex;

	/// <summary>SetCollisionBounds</summary>
	public Vector m_vecMins, m_vecMaxs;

	public CRopeKeyframe? Server { get; private set; }
	public CBaseEntity ServerEntity => Server!;

	// ---- the recv table of the server entity, to detect DATA_UPDATE_CHANGED ----
	int m_recvSlack = int.MinValue, m_recvLength = int.MinValue, m_recvFlags = int.MinValue, m_recvLocked = int.MinValue;

	public C_RopeKeyframe()
	{
		m_bEndPointAttachmentPositionsDirty = true;
		m_bEndPointAttachmentAnglesDirty = true;
		m_PhysicsDelegate.m_pKeyframe = this;
		m_pMaterial = null;
		m_bPhysicsInitted = false;
		m_RopeFlags = 0;
		m_TextureHeight = 1;
		m_hStartPoint = m_hEndPoint = null;
		m_iStartAttachment = m_iEndAttachment = 0;
		m_vColorMod = new Vector( 1, 1, 1 );
		m_nLinksTouchingSomething = 0;
		m_Subdiv = 255; // default to using the cvar

		m_fLockedPoints = 0;
		m_fPrevLockedPoints = 0;

		m_iForcePointMoveCounter = 0;
		m_flCurScroll = m_flScrollSpeed = 0;
		m_TextureScale = 4;	// 4:1
		m_flImpulse = Vector.Zero;

		m_nRopeIndex = s_nLastRopeIndex++;

		g_Ropes.Add( this );
	}

	/// <summary>DATA_UPDATE_CREATED of a C_RopeKeyframe on the client.</summary>
	public C_RopeKeyframe( CRopeKeyframe server ) : this()
	{
		Server = server;
		server.OnForceMessage += ReceiveMessage;
		Receive( true );
	}

	// ~C_RopeKeyframe
	public void Release()
	{
		if ( Server != null ) Server.OnForceMessage -= ReceiveMessage;
		s_RopeManager.RemoveRopeFromQueuedRenderCaches( this );
		g_Ropes.Remove( this );

		m_pBackMaterial = null;	// m_pBackMaterial->DecrementReferenceCount()
	}

	/// <summary>The recv table: the server entity's fields into the client ones (RecvProxy_RecomputeSprings for m_Slack and m_RopeLength).</summary>
	void Receive( bool created )
	{
		var s = Server!;
		bool changed = created;
		m_iRopeMaterialModelIndex = s.m_iRopeMaterialModelIndex;
		m_hStartPoint = s.m_hStartPoint;
		m_hEndPoint = s.m_hEndPoint;
		m_iStartAttachment = s.m_iStartAttachment;
		m_iEndAttachment = s.m_iEndAttachment;
		m_TextureScale = s.m_TextureScale;
		m_nSegments = s.m_nSegments;
		m_bConstrainBetweenEndpoints = s.m_bConstrainBetweenEndpoints;
		m_Subdiv = (byte)s.m_Subdiv;
		m_Width = s.m_Width;
		m_flScrollSpeed = s.m_flScrollSpeed;

		if ( m_recvLocked != s.m_fLockedPoints ) { m_recvLocked = s.m_fLockedPoints; m_fLockedPoints = s.m_fLockedPoints; changed = true; }
		if ( m_recvFlags != s.m_RopeFlags ) { m_recvFlags = s.m_RopeFlags; m_RopeFlags = s.m_RopeFlags; changed = true; }
		if ( m_recvSlack != s.m_Slack ) { m_recvSlack = s.m_Slack; m_Slack = s.m_Slack; RecomputeSprings(); changed = true; }
		if ( m_recvLength != s.m_RopeLength ) { m_recvLength = s.m_RopeLength; m_RopeLength = s.m_RopeLength; RecomputeSprings(); changed = true; }

		if ( changed )
			OnDataChanged( created );
	}

	// This can be used for client-only ropes.
	public static C_RopeKeyframe Create(
		CBaseEntity? pStartEnt,
		CBaseEntity? pEndEnt,
		int iStartAttachment = 0,
		int iEndAttachment = 0,
		float ropeWidth = 2,
		string pMaterialName = "cable/cable",		// Note: whoever creates the rope must use PrecacheModel for whatever material it specifies here.
		int numSegments = 5,
		int ropeFlags = ROPE_SIMULATE )
	{
		C_RopeKeyframe pRope = new();

		// pRope->InitializeAsClientEntity( NULL, RENDER_GROUP_OPAQUE_ENTITY );

		if ( pStartEnt != null )
		{
			pRope.m_hStartPoint = pStartEnt;
			pRope.m_fLockedPoints |= ROPE_LOCK_START_POINT;
		}

		if ( pEndEnt != null )
		{
			pRope.m_hEndPoint = pEndEnt;
			pRope.m_fLockedPoints |= ROPE_LOCK_END_POINT;
		}

		pRope.m_iStartAttachment = (short)iStartAttachment;
		pRope.m_iEndAttachment = (short)iEndAttachment;
		pRope.m_Width = ropeWidth;
		pRope.m_nSegments = Math.Clamp( numSegments, 2, ROPE_MAX_SEGMENTS );
		pRope.m_RopeFlags = ropeFlags;

		pRope.FinishInit( pMaterialName );
		return pRope;
	}

	// Find ropes (with both endpoints connected) that intersect this AABB. This is just an approximation.
	public static int GetRopesIntersectingAABB( C_RopeKeyframe[] pRopes, int nMaxRopes, Vector vAbsMin, Vector vAbsMax )
	{
		if ( nMaxRopes == 0 )
			return 0;

		int nRopes = 0;
		foreach ( var pRope in g_Ropes )
		{
			if ( pRope.GetEndPointPos( 0, out Vector v1 ) && pRope.GetEndPointPos( 1, out Vector v2 ) )
			{
				if ( IsBoxIntersectingRay( v1, v2 - v1, vAbsMin, vAbsMax, 0.1f ) )
				{
					pRopes[nRopes++] = pRope;
					if ( nRopes == nMaxRopes )
						break;
				}
			}
		}

		return nRopes;
	}

	/// <summary>collisionutils.cpp IsBoxIntersectingRay( boxMin, boxMax, origin, vecDelta, flTolerance ) (slab test).</summary>
	static bool IsBoxIntersectingRay( Vector origin, Vector vecDelta, Vector boxMin, Vector boxMax, float flTolerance )
	{
		float tmin = float.NegativeInfinity, tmax = float.PositiveInfinity;
		for ( int i = 0; i < 3; i++ )
		{
			float o = i == 0 ? origin.X : i == 1 ? origin.Y : origin.Z;
			float d = i == 0 ? vecDelta.X : i == 1 ? vecDelta.Y : vecDelta.Z;
			float lo = (i == 0 ? boxMin.X : i == 1 ? boxMin.Y : boxMin.Z) - flTolerance;
			float hi = (i == 0 ? boxMax.X : i == 1 ? boxMax.Y : boxMax.Z) + flTolerance;
			if ( Math.Abs( d ) < 1e-6f )
			{
				if ( o < lo || o > hi ) return false;
			}
			else
			{
				float t1 = (lo - o) / d, t2 = (hi - o) / d;
				if ( t1 > t2 ) (t1, t2) = (t2, t1);
				tmin = Math.Max( tmin, t1 );
				tmax = Math.Min( tmax, t2 );
				if ( tmin > tmax ) return false;
			}
		}
		return tmax >= 0 && tmin <= 1;
	}

	// Set the slack.
	public void SetSlack( int slack )
	{
		m_Slack = slack;
		RecomputeSprings();
	}

	public void SetRopeFlags( int flags )
	{
		m_RopeFlags = flags;
		// UpdateVisibility(): GAP, see the header
	}

	public int GetRopeFlags() => m_RopeFlags;

	public void SetupHangDistance( float flHangDist )
	{
		CBaseEntity? pEnt1 = m_hStartPoint;
		CBaseEntity? pEnt2 = m_hEndPoint;
		if ( pEnt1 == null || pEnt2 == null )
			return;

		// Calculate starting conditions so we can force it to hang down N inches.
		Vector v1 = ClientView.V( pEnt1.GetAbsOrigin() );
		// pEnt1->GetAttachment( m_iStartAttachment, v1, dummyAngles ): GAP, see the header

		Vector v2 = ClientView.V( pEnt2.GetAbsOrigin() );
		// pEnt2->GetAttachment( m_iEndAttachment, v2, dummyAngles ): GAP, see the header

		RopeHelpers.CalcRopeStartingConditions( v1, v2, ROPE_MAX_SEGMENTS, flHangDist, out float flLen, out float flSlack );

		m_RopeLength = (int)flLen;
		m_Slack = (int)flSlack;

		RecomputeSprings();
	}

	// Change which entities the rope is connected to.
	public void SetStartEntity( CBaseEntity? pEnt ) { m_hStartPoint = pEnt; }
	public void SetEndEntity( CBaseEntity? pEnt ) { m_hEndPoint = pEnt; }
	public CBaseEntity? GetStartEntity() => m_hStartPoint;
	public CBaseEntity? GetEndEntity() => m_hEndPoint;

	// Hook the physics. Pass in your own implementation of CSimplePhysics::IHelper. The default implementation is returned so you can call through to it if you want.
	public CSimplePhysics.IHelper HookPhysics( CSimplePhysics.IHelper pHook )
	{
		m_RopePhysics.SetDelegate( pHook );
		return m_PhysicsDelegate;
	}

	// Client-only right now. This could be moved to the server if there was a good reason.
	public void SetColorMod( Vector vColorMod ) { m_vColorMod = vColorMod; }

	// Use this when rope length and slack change to recompute the spring length.
	public void RecomputeSprings()
	{
		m_RopePhysics.ResetSpringLength( (m_RopeLength + m_Slack + ROPESLACK_FUDGEFACTOR) / (float)(m_RopePhysics.NumNodes() - 1) );
	}

	public void ShakeRope( Vector vCenter, float flRadius, float flMagnitude )
	{
		// Sum up whatever it would apply to all of our points.
		for ( int i = 0; i < m_nSegments; i++ )
		{
			CSimplePhysics.CNode pNode = m_RopePhysics.GetNode( i );

			float flDist = (pNode.m_vPos - vCenter).Length();

			float flShakeAmount = 1.0f - flDist / flRadius;
			if ( flShakeAmount >= 0 )
			{
				m_flImpulse.Z += flShakeAmount * flMagnitude;
			}
		}
	}

	/// <summary>ShakeRopesCallback( const CEffectData &amp;data ): every rope of g_Ropes shakes.</summary>
	public static void ShakeRopesCallback( Vector vCenter, float flRadius, float flMagnitude )
	{
		// Now find any nearby ropes and shake them.
		foreach ( var pRope in g_Ropes.ToArray() )
		{
			pRope.ShakeRope( vCenter, flRadius, flMagnitude );
		}
	}

	/// <summary>The ropes of the client (g_Ropes).</summary>
	public static IReadOnlyList<C_RopeKeyframe> Ropes => g_Ropes;

	void OnDataChanged( bool created )
	{
		m_bNewDataThisFrame = true;

		if ( !created )
			return;

		// Figure out the material name.
		string str;
		string? model = ModelStringTable.GetModelName( m_iRopeMaterialModelIndex );	// modelinfo->GetModelName( modelinfo->GetModel( m_iRopeMaterialModelIndex ) )
		if ( model != null )
		{
			str = model;

			// Get rid of the extension because the material system doesn't want it.
			int pExt = str.IndexOf( ".vmt", StringComparison.OrdinalIgnoreCase );
			if ( pExt >= 0 )
				str = str.Substring( 0, pExt );
		}
		else
		{
			str = "asdf";
		}

		FinishInit( str );
	}

	void FinishInit( string pMaterialName )
	{
		// Get the material from the material system.
		m_pMaterial = pMaterialName;	// materials->FindMaterial( pMaterialName, TEXTURE_GROUP_OTHER ): GAP, see the header
		m_TextureHeight = 1;			// m_pMaterial->GetMappingHeight()

		string backName = $"{pMaterialName}_back";
		m_pBackMaterial = null;		// materials->FindMaterial( backName, TEXTURE_GROUP_OTHER, false ), IsErrorMaterial: GAP, there is no material lookup
		_ = backName;

		// Init rope physics.
		m_nSegments = Math.Clamp( m_nSegments, 2, ROPE_MAX_SEGMENTS );
		m_RopePhysics.SetNumNodes( m_nSegments );

		m_vecMins = new Vector( -10, -10, -10 );	// SetCollisionBounds( Vector( -10, -10, -10 ), Vector( 10, 10, 10 ) )
		m_vecMaxs = new Vector( 10, 10, 10 );

		// We want to think every frame.
		// SetNextClientThink( CLIENT_THINK_ALWAYS ): ClientThink is called every frame by the client system.
	}

	void RunRopeSimulation( float flSeconds )
	{
		// First, forget about links touching things.
		for ( int i = 0; i < m_nSegments; i++ )
			m_LinksTouchingSomething[i] = false;

		// Simulate, and it will mark which links touched things.
		m_RopePhysics.Simulate( flSeconds );

		// Now count how many links touched something.
		m_nLinksTouchingSomething = 0;
		for ( int i = 0; i < m_nSegments; i++ )
		{
			if ( m_LinksTouchingSomething[i] )
				++m_nLinksTouchingSomething;
		}
	}

	static Vector ConstrainNode( Vector vNormal, Vector vNodePosition, Vector vMidpiont, float fNormalLength )
	{
		// Get triangle edges formed
		Vector vMidpointToNode = vNodePosition - vMidpiont;
		Vector vMidpointToNodeProjected = Vector.Dot( vMidpointToNode, vNormal ) * vNormal;
		float fMidpointToNodeLengh = VectorNormalize( ref vMidpointToNode );
		float fMidpointToNodeProjectedLengh = VectorNormalize( ref vMidpointToNodeProjected );

		// See if it's past an endpoint
		if ( fMidpointToNodeProjectedLengh < fNormalLength + 1.0f )
			return vNodePosition;

		// Apply the ratio between the triangles
		return vMidpiont + vMidpointToNode * fMidpointToNodeLengh * (fNormalLength / fMidpointToNodeProjectedLengh);
	}

	/// <summary>VectorNormalize( v ): v becomes the unit vector, the old length is returned (v is left unchanged for a zero vector, like the SDK's).</summary>
	static float VectorNormalize( ref Vector v )
	{
		float radius = v.Length();
		float iradius = 1.0f / (radius + 1.192092896e-07f);	// FLT_EPSILON
		v *= iradius;
		return radius;
	}

	void ConstrainNodesBetweenEndpoints()
	{
		if ( !m_bConstrainBetweenEndpoints )
			return;

		// Get midpoint and normals
		Vector vMidpiont = (m_vCachedEndPointAttachmentPos[0] + m_vCachedEndPointAttachmentPos[1]) / 2.0f;
		Vector vNormal = vMidpiont - m_vCachedEndPointAttachmentPos[0];
		float fNormalLength = VectorNormalize( ref vNormal );

		// Loop through all the middle segments and ensure their positions are constrained between the endpoints
		for ( int i = 1; i < m_RopePhysics.NumNodes() - 1; ++i )
		{
			// Fix the current position
			m_RopePhysics.GetNode( i ).m_vPos = ConstrainNode( vNormal, m_RopePhysics.GetNode( i ).m_vPos, vMidpiont, fNormalLength );

			// Fix the predicted position
			m_RopePhysics.GetNode( i ).m_vPredicted = ConstrainNode( vNormal, m_RopePhysics.GetNode( i ).m_vPredicted, vMidpiont, fNormalLength );
		}
	}

	public void ClientThink( float frametime )
	{
		if ( Server != null )
		{
			Receive( false );	// the next snapshot
			if ( !Server.IsValid() ) return;
		}

		// Only recalculate the endpoint attachments once per frame.
		m_bEndPointAttachmentPositionsDirty = true;
		m_bEndPointAttachmentAnglesDirty = true;

		if ( !r_drawropes.GetBool() )
			return;

		if ( !InitRopePhysics() ) // init if not already
			return;

		if ( !DetectRestingState( out m_bApplyWind ) )
		{
			// Update the simulation.
			RunRopeSimulation( frametime );

			m_bNewDataThisFrame = false;

			// Setup a new wind gust?
			m_flCurrentGustTimer += frametime;
			m_flTimeToNextGust -= frametime;
			if ( m_flTimeToNextGust <= 0 )
			{
				m_vWindDir = RandomVector( -1, 1 );
				VectorNormalize( ref m_vWindDir );

				const float basicScale = 50;
				m_vWindDir *= basicScale;
				m_vWindDir *= ClientRandom.RandomFloat( -1.0f, 1.0f );

				m_flCurrentGustTimer = 0;
				m_flCurrentGustLifetime = ClientRandom.RandomFloat( 2.0f, 3.0f );

				m_flTimeToNextGust = ClientRandom.RandomFloat( 3.0f, 4.0f );
			}

			UpdateBBox();
		}

		// The renderer's pass: the rope draws when it is visible (ShouldDraw), the cache is rebuilt every frame.
		if ( ShouldDraw() )
			DrawModel( 0 );
	}

	/// <summary>DrawModel( flags ): 1 when the rope was added to the render cache.</summary>
	public int DrawModel( int flags )
	{
		if ( !InitRopePhysics() )
			return 0;

		if ( !m_bReadyToDraw )
			return 0;

		// Resize the rope
		if ( (m_RopeFlags & ROPE_RESIZE) != 0 )
		{
			RecomputeSprings();
		}

		// If our start & end entities have models, but are nodraw, then we don't draw
		// m_hStartPoint->IsDormant() / GetModelIndex(): GAP, see the header (no dormancy, no engine model index)

		ConstrainNodesBetweenEndpoints();

		RopeManager().AddToRenderCache( this );
		return 1;
	}

	public bool ShouldDraw()
	{
		if ( !r_ropetranslucent.GetBool() )
			return false;

		if ( (m_RopeFlags & ROPE_SIMULATE) == 0 )
			return false;

		return true;
	}

	Vector GetAbsOrigin() => Server != null ? ClientView.V( Server.GetAbsOrigin() ) : Vector.Zero;
	public Vector WorldSpaceCenter() => GetAbsOrigin();

	// Specify ROPE_ATTACHMENT_START_POINT or ROPE_ATTACHMENT_END_POINT for the attachment.
	public bool GetAttachment( int number, out Vector origin, out Ang angles )
	{
		origin = Vector.Zero; angles = new Ang( 0, 0, 0 );
		int nNodes = m_RopePhysics.NumNodes();
		if ( (number == ROPE_ATTACHMENT_START_POINT || number == ROPE_ATTACHMENT_END_POINT) && nNodes >= 2 )
		{
			// Now setup the orientation based on the last segment.
			Vector vForward;
			if ( number == ROPE_ATTACHMENT_START_POINT )
			{
				origin = m_RopePhysics.GetNode( 0 ).m_vPredicted;
				vForward = m_RopePhysics.GetNode( 0 ).m_vPredicted - m_RopePhysics.GetNode( 1 ).m_vPredicted;
			}
			else
			{
				origin = m_RopePhysics.GetNode( nNodes - 1 ).m_vPredicted;
				vForward = m_RopePhysics.GetNode( nNodes - 1 ).m_vPredicted - m_RopePhysics.GetNode( nNodes - 2 ).m_vPredicted;
			}
			angles = SourceMath.VectorAngles( ClientView.V( vForward ) );

			return true;
		}

		return false;
	}

	public bool GetAttachment( int number, out Vector origin )
	{
		origin = Vector.Zero;
		int nNodes = m_RopePhysics.NumNodes();
		if ( (number != ROPE_ATTACHMENT_START_POINT && number != ROPE_ATTACHMENT_END_POINT) || nNodes < 2 )
			return false;

		// Now setup the orientation based on the last segment.
		if ( number == ROPE_ATTACHMENT_START_POINT )
		{
			origin = m_RopePhysics.GetNode( 0 ).m_vPredicted;
		}
		else
		{
			origin = m_RopePhysics.GetNode( nNodes - 1 ).m_vPredicted;
		}
		return true;
	}

	bool AnyPointsMoved()
	{
		for ( int i = 0; i < m_RopePhysics.NumNodes(); i++ )
		{
			CSimplePhysics.CNode pNode = m_RopePhysics.GetNode( i );
			float flMoveDistSqr = (pNode.m_vPos - pNode.m_vPrevPos).LengthSquared();
			if ( flMoveDistSqr > 0.03f )
				return true;
		}

		if ( --m_iForcePointMoveCounter > 0 )
			return true;

		return false;
	}

	bool DidEndPointMove( int iPt )
	{
		// If this point isn't locked anyway, just break out.
		if ( (m_fLockedPoints & (1 << iPt)) == 0 )
			return false;

		bool bOld = m_bPrevEndPointPos[iPt];
		Vector vOld = m_vPrevEndPointPos[iPt];

		m_bPrevEndPointPos[iPt] = GetEndPointPos( iPt, out m_vPrevEndPointPos[iPt] );

		// If it wasn't and isn't attached to anything, don't register a change.
		if ( !bOld && !m_bPrevEndPointPos[iPt] )
			return true;

		// Register a change if the endpoint moves.
		if ( !VectorsAreEqual( vOld, m_vPrevEndPointPos[iPt], 0.1f ) )
			return true;

		return false;
	}

	static bool VectorsAreEqual( Vector a, Vector b, float tolerance )
		=> Math.Abs( a.X - b.X ) <= tolerance && Math.Abs( a.Y - b.Y ) <= tolerance && Math.Abs( a.Z - b.Z ) <= tolerance;

	/// <summary>MainViewOrigin(): GAP, see the header.</summary>
	static Vector MainViewOrigin()
	{
		var p = ClientView.GetLocalPlayer();
		return p != null ? ClientView.EyePosition( p ) : Vector.Zero;
	}

	/// <summary>CalcDistanceToLineSegment( P, vLineA, vLineB ) of mathlib.</summary>
	static float CalcDistanceToLineSegment( Vector P, Vector vLineA, Vector vLineB )
	{
		Vector vDir = vLineB - vLineA;
		float len2 = vDir.LengthSquared();
		if ( len2 < 1e-12f ) return (P - vLineA).Length();
		float t = Math.Clamp( Vector.Dot( P - vLineA, vDir ) / len2, 0, 1 );
		return (P - (vLineA + vDir * t)).Length();
	}

	bool DetectRestingState( out bool bApplyWind )
	{
		bApplyWind = false;

		if ( m_fPrevLockedPoints != m_fLockedPoints )
		{
			// Force it to move the points for some number of frames when they get detached or
			// after we get new data. This allows them to accelerate from gravity.
			m_iForcePointMoveCounter = 10;
			m_fPrevLockedPoints = m_fLockedPoints;
			return false;
		}

		if ( m_bNewDataThisFrame )
		{
			// Simulate if anything about us changed this frame, such as our position due to hierarchy.
			// FIXME: this won't work when hierarchy is client side
			return false;
		}

		// Make sure our attachment points haven't moved.
		if ( DidEndPointMove( 0 ) || DidEndPointMove( 1 ) )
			return false;

		// See how close we are to the line.
		Vector vEnd1 = m_RopePhysics.GetFirstNode().m_vPos;
		Vector vEnd2 = m_RopePhysics.GetLastNode().m_vPos;

		if ( (m_RopeFlags & ROPE_NO_WIND) == 0 )
		{
			// Don't apply wind if more than half of the nodes are touching something.
			float flDist1 = CalcDistanceToLineSegment( MainViewOrigin(), vEnd1, vEnd2 );
			if ( m_nLinksTouchingSomething < (m_RopePhysics.NumNodes() >> 1) )
				bApplyWind = flDist1 < rope_wind_dist.GetFloat();
		}

		if ( m_flPreviousImpulse != m_flImpulse )
		{
			m_flPreviousImpulse = m_flImpulse;
			return false;
		}

		return !AnyPointsMoved() && !bApplyWind && rope_shake.GetInt() == 0;
	}

	// simple struct to precompute basis for catmull rom splines for faster evaluation
	struct catmull_t
	{
		public Vector t3;
		public Vector t2;
		public Vector t;
		public Vector c;
	}

	// bake out the terms of the catmull rom spline
	static void Catmull_Rom_Spline_Matrix( Vector vecP1, Vector vecP2, Vector vecP3, Vector vecP4, out catmull_t output )
	{
		output.t3 = 0.5f * ((-1 * vecP1) + (3 * vecP2) + (-3 * vecP3) + vecP4);	// 0.5 t^3 * [ (-1*p1) + ( 3*p2) + (-3*p3) + p4 ]
		output.t2 = 0.5f * ((2 * vecP1) + (-5 * vecP2) + (4 * vecP3) - vecP4);		// 0.5 t^2 * [ ( 2*p1) + (-5*p2) + ( 4*p3) - p4 ]
		output.t = 0.5f * ((-1 * vecP1) + vecP3);						// 0.5 t * [ (-1*p1) + p3 ]
		output.c = vecP2;											// p2
	}

	// evaluate one point on the spline, t is a vector of (t, t^2, t^3)
	static void Catmull_Rom_Eval( in catmull_t spline, Vector t, out Vector output )
	{
		output = spline.c + (t.X * spline.t) + (t.Y * spline.t2) + (t.Z * spline.t3);
	}

	/// <summary>BuildRopeQueuedData_t</summary>
	public class BuildRopeQueuedData_t
	{
		public Vector[] m_pPredictedPositions = null!;
		public Vector[] m_pLightValues = null!;
		public int m_iNodeCount;
		public Vector m_vColorMod;
		public float m_RopeLength;
		public float m_Slack;
	}

	/// <summary>The emulated queued data of CRopeManager::DrawRenderCache_NonQueued (no queued call memory).</summary>
	public BuildRopeQueuedData_t MakeQueuedData()
	{
		var d = new BuildRopeQueuedData_t
		{
			m_iNodeCount = m_RopePhysics.NumNodes(),
			m_pLightValues = m_LightValues,
			m_vColorMod = m_vColorMod,
			m_pPredictedPositions = new Vector[ROPE_MAX_SEGMENTS],
			m_RopeLength = m_RopeLength,
			m_Slack = m_Slack,
		};
		for ( int i = 0; i != d.m_iNodeCount; ++i )
		{
			d.m_pPredictedPositions[i] = m_RopePhysics.GetNode( i ).m_vPredicted;
		}
		return d;
	}

	public void BuildRope( RopeSegData_t? pSegmentData, Vector vCurrentViewForward, Vector vCurrentViewOrigin, BuildRopeQueuedData_t pQueuedData, bool bQueued )
	{
		if ( pSegmentData == null )
			return;

		// Get the lighting values.
		Vector[] pLightValues = (mat_fullbright.GetInt() == 1) ? g_FullBright_LightValues : pQueuedData.m_pLightValues;

		// Update the rope subdivisions if necessary.
		Vector[] pSubdivVecList = GetRopeSubdivVectors( out int nSubdivCount );

		int nSegmentCount = 0;
		int iPrevNode = 0;
		float subdivScale = 1.0f / (nSubdivCount + 1);
		int nodeCount = pQueuedData.m_iNodeCount;
		int lastNode = nodeCount - 1;

		Vector[] pPredictedPositions = pQueuedData.m_pPredictedPositions;
		Vector vColorMod = pQueuedData.m_vColorMod;

		for ( int iNode = 0; iNode < nodeCount; ++iNode )
		{
			pSegmentData.m_Segments[nSegmentCount].m_vPos = pPredictedPositions[iNode];
			pSegmentData.m_Segments[nSegmentCount].m_vColor = pLightValues[iNode] * vColorMod;

			// TF_HolidayLight: IsHolidayLightMode() is false, see the GAP in the header

			++nSegmentCount;

			if ( iNode < lastNode )
			{
				// Draw a midpoint to the next segment.
				int iNext = iNode + 1;
				int iNextNext = iNode + 2;
				if ( iNext >= nodeCount )
				{
					iNext = iNextNext = lastNode;
				}
				else if ( iNextNext >= nodeCount )
				{
					iNextNext = lastNode;
				}

				Vector vecColorInc = subdivScale * ((pLightValues[iNode + 1] - pLightValues[iNode]) * vColorMod);
				// precompute spline basis
				Catmull_Rom_Spline_Matrix( pPredictedPositions[iPrevNode], pPredictedPositions[iNode],
					pPredictedPositions[iNext], pPredictedPositions[iNextNext], out catmull_t spline );
				for ( int iSubdiv = 0; iSubdiv < nSubdivCount; ++iSubdiv )
				{
					pSegmentData.m_Segments[nSegmentCount].m_vColor = pSegmentData.m_Segments[nSegmentCount - 1].m_vColor + vecColorInc;
					// simple eval using precomputed basis
					Catmull_Rom_Eval( spline, pSubdivVecList[iSubdiv], out pSegmentData.m_Segments[nSegmentCount].m_vPos );

					++nSegmentCount;
				}

				iPrevNode = iNode;
			}
		}
		pSegmentData.m_nSegmentCount = nSegmentCount;
		pSegmentData.m_flMaxBackWidth = 0;

		// Figure out texture scale.
		float flPixelsPerInch = 4.0f / m_TextureScale;
		float flTotalTexCoord = flPixelsPerInch * (pQueuedData.m_RopeLength + pQueuedData.m_Slack + ROPESLACK_FUDGEFACTOR);
		int nTotalPoints = (nodeCount - 1) * nSubdivCount + 1;
		float flActualInc = (flTotalTexCoord / nTotalPoints) / (float)m_TextureHeight;

		// ShouldUseFakeAA( m_pBackMaterial ): the back material is null (GAP), so only the branch without smoothing runs.
		{
			float flTexCoord = m_flCurScroll;

			// Build the data with no smoothing.
			for ( int iSegment = 0; iSegment < nSegmentCount; ++iSegment )
			{
				pSegmentData.m_Segments[iSegment].m_flTexCoord = flTexCoord;
				pSegmentData.m_Segments[iSegment].m_flAlpha = 0.3f;
				pSegmentData.m_Segments[iSegment].m_flWidth = m_Width;
				pSegmentData.m_BackWidths[iSegment] = -1.0f;

				// Get the next texture coordinate.
				flTexCoord += flActualInc;
			}
		}
	}

	void UpdateBBox()
	{
		Vector vStart = m_RopePhysics.GetFirstNode().m_vPos;
		Vector vEnd = m_RopePhysics.GetLastNode().m_vPos;

		Vector mins = Vector.Min( vStart, vEnd );
		Vector maxs = Vector.Max( vStart, vEnd );

		for ( int i = 1; i < m_RopePhysics.NumNodes() - 1; i++ )
		{
			Vector vPos = m_RopePhysics.GetNode( i ).m_vPos;
			mins = Vector.Min( mins, vPos );	// AddPointToBounds( vPos, mins, maxs )
			maxs = Vector.Max( maxs, vPos );
		}

		mins -= GetAbsOrigin();
		maxs -= GetAbsOrigin();
		m_vecMins = mins; m_vecMaxs = maxs;	// SetCollisionBounds( mins, maxs )
	}

	bool InitRopePhysics()
	{
		if ( (m_RopeFlags & ROPE_SIMULATE) == 0 )
			return false;

		if ( m_bPhysicsInitted )
		{
			return true;
		}

		// Must have both entities to work.
		m_bPrevEndPointPos[0] = GetEndPointPos( 0, out m_vPrevEndPointPos[0] );
		if ( !m_bPrevEndPointPos[0] )
			return false;

		// They're allowed to not have an end attachment point so the rope can dangle.
		m_bPrevEndPointPos[1] = GetEndPointPos( 1, out m_vPrevEndPointPos[1] );
		if ( !m_bPrevEndPointPos[1] )
			m_vPrevEndPointPos[1] = m_vPrevEndPointPos[0];

		Vector vStart = m_vPrevEndPointPos[0];
		Vector vAttached = m_vPrevEndPointPos[1];

		m_RopePhysics.SetupSimulation( 0, m_PhysicsDelegate );
		RecomputeSprings();
		m_RopePhysics.Restart();

		// Initialize the positions of the nodes.
		for ( int i = 0; i < m_RopePhysics.NumNodes(); i++ )
		{
			CSimplePhysics.CNode pNode = m_RopePhysics.GetNode( i );
			float t = (float)i / (m_RopePhysics.NumNodes() - 1);

			pNode.m_vPos = VectorLerp( vStart, vAttached, t );
			pNode.m_vPrevPos = pNode.m_vPos;
		}

		// Simulate for a bit to let it sag.
		if ( (m_RopeFlags & ROPE_INITIAL_HANG) != 0 )
		{
			RunRopeSimulation( 5 );
		}

		CalcLightValues();

		// Set our bounds for visibility.
		UpdateBBox();

		m_flTimeToNextGust = ClientRandom.RandomFloat( 1.0f, 3.0f );
		m_bPhysicsInitted = true;

		return true;
	}

	bool CalculateEndPointAttachment( CBaseEntity? pEnt, int iAttachment, out Vector vPos, out Ang pAngles )
	{
		vPos = Vector.Zero; pAngles = new Ang( 0, 0, 0 );
		if ( pEnt == null )
			return false;

		// ROPE_PLAYER_WPN_ATTACH: GAP, see the header

		// iAttachment > 0: pEnt->GetAttachment( iAttachment, vPos, *pAngles ): GAP, see the header; the SDK falls through when it fails.

		// C_RopeKeyframe::WorldSpaceCenter() is its origin, the server entity's is the center of its endpoint bounds.
		vPos = pEnt is CRopeKeyframe ? ClientView.V( pEnt.GetAbsOrigin() ) : ClientView.V( pEnt.WorldSpaceCenter() );
		pAngles = pEnt.GetAbsAngles();
		return true;
	}

	public bool GetEndPointPos( int iPt, out Vector vPos )
	{
		// By caching the results here, we avoid doing this a bunch of times per frame.
		if ( m_bEndPointAttachmentPositionsDirty )
		{
			CalculateEndPointAttachment( m_hStartPoint, m_iStartAttachment, out m_vCachedEndPointAttachmentPos[0], out _ );
			CalculateEndPointAttachment( m_hEndPoint, m_iEndAttachment, out m_vCachedEndPointAttachmentPos[1], out _ );
			m_bEndPointAttachmentPositionsDirty = false;
		}

		vPos = m_vCachedEndPointAttachmentPos[iPt];
		return true;
	}

	/// <summary>GetSolidMaterial: the material name (the IMaterial lookup is a GAP).</summary>
	public string? GetSolidMaterial() => m_pMaterial;
	public string? GetBackMaterial() => m_pBackMaterial;

	bool GetEndPointAttachment( int iPt, out Vector vPos, out Ang angle )
	{
		// By caching the results here, we avoid doing this a bunch of times per frame.
		if ( m_bEndPointAttachmentPositionsDirty || m_bEndPointAttachmentAnglesDirty )
		{
			CalculateEndPointAttachment( m_hStartPoint, m_iStartAttachment, out m_vCachedEndPointAttachmentPos[0], out m_vCachedEndPointAttachmentAngle[0] );
			CalculateEndPointAttachment( m_hEndPoint, m_iEndAttachment, out m_vCachedEndPointAttachmentPos[1], out m_vCachedEndPointAttachmentAngle[1] );
			m_bEndPointAttachmentPositionsDirty = false;
			m_bEndPointAttachmentAnglesDirty = false;
		}

		vPos = m_vCachedEndPointAttachmentPos[iPt];
		angle = m_vCachedEndPointAttachmentAngle[iPt];
		return true;
	}

	// Look at the global cvar and recalculate rope subdivision data if necessary.
	Vector[] GetRopeSubdivVectors( out int nSubdivs )
	{
		if ( (m_RopeFlags & ROPE_BARBED) != 0 )
		{
			nSubdivs = g_nBarbedSubdivs;
			return g_BarbedSubdivs;
		}
		else
		{
			int subdiv = m_Subdiv;
			if ( subdiv == 255 )
			{
				subdiv = rope_subdiv.GetInt();
			}

			if ( subdiv >= MAX_ROPE_SUBDIVS )
				subdiv = MAX_ROPE_SUBDIVS - 1;

			nSubdivs = subdiv;
			return g_RopeSubdivs[subdiv];
		}
	}

	void CalcLightValues()
	{
		for ( int i = 0; i < m_RopePhysics.NumNodes(); i++ )
		{
			Vector vPos = m_RopePhysics.GetNode( i ).m_vPredicted;
			_ = vPos;
			// engine->ComputeLighting( vPos, NULL, true, m_LightValues[i], boxColors ): GAP, see the header
			m_LightValues[i] = new Vector( 1, 1, 1 );

			if ( rope_averagelight.GetInt() == 0 )
			{
				// The engine averages the lighting across the 6 box faces, but we would rather just get the MAX intensity
				// since we do our own half-lambert lighting in the rope shader to simulate directionality.
				// With no box colors there is nothing to take the maximum of: the engine call above is the GAP.
			}
		}
	}

	//------------------------------------------------------------------------------
	// Read instantaneous fore data
	//------------------------------------------------------------------------------
	void ReceiveMessage( float x, float y, float z )
	{
		m_flImpulse.X = x;
		m_flImpulse.Y = y;
		m_flImpulse.Z = z;
	}
}
