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
	public IMesh( string? pMaterial ) { m_Mesh.m_pMaterial = pMaterial; }
	public void Draw() => MeshSink.Drawn.Add( m_Mesh );
}

/// <summary>IMatRenderContext, only GetDynamicMesh.</summary>
public class IMatRenderContext
{
	public IMesh GetDynamicMesh( bool buffered, IMesh? pVertexOverride, IMesh? pIndexOverride, string? pAutoBind ) => new( pAutoBind );
}

public class CBeamSegDraw
{
	/// <summary>CurrentViewOrigin() of view.cpp: set by the renderer glue before the frame is drawn.</summary>
	public static Vector s_CurrentViewOrigin;

	protected CMeshBuilder? m_pMeshBuilder;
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
