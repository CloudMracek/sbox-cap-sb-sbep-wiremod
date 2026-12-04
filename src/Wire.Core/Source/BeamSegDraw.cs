using System;
using System.Collections.Generic;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// tier2 beamsegdraw.cpp / imesh.h (CMeshBuilder, IMesh) behind src/public/tier2/beamsegdraw.h.
// GAP: src/tier2/beamsegdraw.cpp is not part of the Source SDK 2013 repository (the path returns 404 on raw.githubusercontent.com), so CBeamSegDraw::Start,
// NextSeg, End, SpecifySeg and ComputeNormal are reconstructed from the header's contract and the call sites in c_rope.cpp and beamdraw.cpp: the strip is
// a camera-facing ribbon, the normal of a segment is cross( dir to camera, tangent ), averaged with the previous segment's, two vertices per segment
// (+normal * width with u = 0, -normal * width with u = 1) and v = m_flTexCoord, six indices per quad.
// GAP: CMeshBuilder (ParticlesSimple.cs) / IMesh / IMatRenderContext::GetDynamicMesh: no material system. CMeshBuilder collects the vertices and indices of the mesh and
// IMesh::Draw() hands them to MeshSink, which ClientEffectsSystem draws with Graphics.Draw( triangles ).

/// <summary>One IMesh::Draw() of a dynamic mesh: the material name and its triangle list.</summary>
public class DrawnMesh
{
	public string? m_pMaterial;
	/// <summary>The sprite's render mode was kRenderTransAdd / kRenderGlow: the engine's sprite material adds (GAP, see CEngineSprite in BeamDraw.cs).</summary>
	public bool m_bAdditive;
	public readonly List<ParticleVertex> m_Verts = new();
	public readonly List<int> m_Indices = new();
}

public static class MeshSink
{
	/// <summary>The meshes drawn since the last Reset (the renderer's frame).</summary>
	public static readonly List<DrawnMesh> Drawn = new();
	public static void Reset() => Drawn.Clear();
}

/// <summary>IMesh from IMatRenderContext::GetDynamicMesh( true, NULL, NULL, pMaterial ).</summary>
public class IMesh
{
	public readonly DrawnMesh m_Mesh = new();
	public IMesh( string? pMaterial, bool bAdditive = false ) { m_Mesh.m_pMaterial = pMaterial; m_Mesh.m_bAdditive = bAdditive; }
	public void Draw() => MeshSink.Drawn.Add( m_Mesh );
}

/// <summary>BeamMaterial of a sprite: the material name and whether its blend adds (the engine sprite material of the render mode, see CEngineSprite in BeamDraw.cs).</summary>
public class BeamMaterial : IMaterial
{
	public int? FindVarInt( string name ) => null;
	public string Name = "";
	public bool Additive;
}

/// <summary>IMatRenderContext, GetDynamicMesh and Bind.</summary>
public class IMatRenderContext
{
	/// <summary>pRenderContext->Bind( material ): the material of the next dynamic mesh (CEngineSprite material of Draw_SetSpriteTexture).</summary>
	public static string? s_Bound;
	public static bool s_BoundAdditive;
	public void Bind( string? pMaterial, bool bAdditive = false ) { s_Bound = pMaterial; s_BoundAdditive = bAdditive; }
	public void Bind( BeamMaterial? pMaterial ) { s_Bound = pMaterial?.Name; s_BoundAdditive = pMaterial?.Additive ?? false; }

	public IMesh GetDynamicMesh( bool buffered = true, IMesh? pVertexOverride = null, IMesh? pIndexOverride = null, string? pAutoBind = null )
		=> pAutoBind != null ? new( pAutoBind, pAutoBind == s_Bound && s_BoundAdditive ) : new( s_Bound, s_BoundAdditive );
}

public class CBeamSegDraw
{
	/// <summary>CurrentViewOrigin() of view.cpp: set by the renderer glue before the frame is drawn.</summary>
	public static Vector s_CurrentViewOrigin;
	public static Vector s_CurrentViewForward = Vector.UnitY, s_CurrentViewRight = Vector.UnitX, s_CurrentViewUp = Vector.UnitZ;

	protected CMeshBuilder? m_pMeshBuilder;
	protected readonly CMeshBuilder m_Mesh = new();
	IMesh? m_pOwnMesh;
	protected int m_nMeshVertCount;

	protected BeamSeg_t m_Seg = new();

	protected int m_nTotalSegs;
	protected int m_nSegsDrawn;

	protected Vector m_vNormalLast;
	protected IMatRenderContext? m_pRenderContext;

	// Pass null for pMaterial if you have already set the material you want.
	public void Start( IMatRenderContext? pRenderContext, int nSegs, string? pMaterial = null, CMeshBuilder? pMeshBuilder = null, int nMeshVertCount = 0 )
	{
		m_pRenderContext = pRenderContext;
		m_pMeshBuilder = pMeshBuilder;
		m_nMeshVertCount = nMeshVertCount;

		m_nTotalSegs = nSegs;
		m_nSegsDrawn = 0;

		if ( m_pMeshBuilder == null )
		{
			// no builder given: the segments go to a dynamic mesh of the material that is already bound
			m_pOwnMesh = m_pRenderContext!.GetDynamicMesh( true, null, null, pMaterial );
			m_Mesh.Begin( m_pOwnMesh, CMeshBuilder.MATERIAL_TRIANGLES, nSegs * 2, (nSegs - 1) * 6 );
			m_pMeshBuilder = m_Mesh;
			m_nMeshVertCount = 0;
		}
		else
		{
			m_pOwnMesh = null;
		}
	}

	public virtual void NextSeg( BeamSeg_t pSeg )
	{
		if ( m_nSegsDrawn > 0 )
		{
			// Get the current seg's position vector
			Vector vecCameraPos = s_CurrentViewOrigin;

			ComputeNormal( vecCameraPos, m_Seg.m_vPos, pSeg.m_vPos, out Vector vNormal );

			Vector vAveNormal;
			if ( m_nSegsDrawn > 1 )
			{
				// Average this with the previous normal
				vAveNormal = Vector.Normalize( (vNormal + m_vNormalLast) * 0.5f );
			}
			else
			{
				vAveNormal = vNormal;
			}

			m_vNormalLast = vNormal;

			// Draw this seg
			SpecifySeg( vAveNormal );
		}

		CopySeg( pSeg );
		++m_nSegsDrawn;

		if ( m_nSegsDrawn == m_nTotalSegs )
		{
			SpecifySeg( m_vNormalLast );
		}
	}

	public void End()
	{
		if ( m_pOwnMesh != null )
		{
			m_Mesh.End();
			m_pOwnMesh.Draw();
			m_pOwnMesh = null;
		}
		m_pMeshBuilder = null;
	}

	void CopySeg( BeamSeg_t s )
	{
		m_Seg.m_vPos = s.m_vPos;
		m_Seg.m_vColor = s.m_vColor;
		m_Seg.m_flTexCoord = s.m_flTexCoord;
		m_Seg.m_flWidth = s.m_flWidth;
		m_Seg.m_flAlpha = s.m_flAlpha;
	}

	protected void SpecifySeg( Vector vNormal )
	{
		// Specify the two vertices of this segment, one on each side of the ribbon
		Vector vPoint = m_Seg.m_vPos + vNormal * m_Seg.m_flWidth;
		m_pMeshBuilder!.Position3fv( vPoint );
		m_pMeshBuilder.Color4f( m_Seg.m_vColor.X, m_Seg.m_vColor.Y, m_Seg.m_vColor.Z, m_Seg.m_flAlpha );
		m_pMeshBuilder.TexCoord2f( 0, 0, m_Seg.m_flTexCoord );
		m_pMeshBuilder.AdvanceVertex();

		vPoint = m_Seg.m_vPos - vNormal * m_Seg.m_flWidth;
		m_pMeshBuilder.Position3fv( vPoint );
		m_pMeshBuilder.Color4f( m_Seg.m_vColor.X, m_Seg.m_vColor.Y, m_Seg.m_vColor.Z, m_Seg.m_flAlpha );
		m_pMeshBuilder.TexCoord2f( 0, 1, m_Seg.m_flTexCoord );
		m_pMeshBuilder.AdvanceVertex();

		// The quad between the previous pair of vertices and this pair
		if ( m_nSegsDrawn > 1 )
		{
			int i = m_nMeshVertCount + (m_nSegsDrawn - 2) * 2;
			m_pMeshBuilder.FastIndex( i );
			m_pMeshBuilder.FastIndex( i + 1 );
			m_pMeshBuilder.FastIndex( i + 2 );
			m_pMeshBuilder.FastIndex( i + 1 );
			m_pMeshBuilder.FastIndex( i + 3 );
			m_pMeshBuilder.FastIndex( i + 2 );
		}
	}

	protected void ComputeNormal( Vector vecCameraPos, Vector vStartPos, Vector vNextPos, out Vector pNormal )
	{
		// vTangentY = vNextPos - vStartPos, vDirToBeam = vStartPos - vecCameraPos
		Vector vTangentY = vNextPos - vStartPos;
		Vector vDirToBeam = vStartPos - vecCameraPos;
		Vector n = Vector.Cross( vDirToBeam, vTangentY );
		pNormal = n.LengthSquared() > 0 ? Vector.Normalize( n ) : n;
	}
}
