using System;
using System.Collections.Generic;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// particlemgr.h / particlemgr.cpp / particle_iterators.h / particle_util.h / particles_simple.h / particles_simple.cpp (Source SDK 2013 client)
// The old-style particle system: CParticleMgr owns the effect bindings, each binding holds one intrusive particle list per material,
// the effects (CSimpleEmitter and subclasses) simulate and render through iterators.
// GAPs (each isolated, the C++ written beside it):
//  - the leaf system (DetectChanges / bbox leaves / m_DrawThruLeafSystem): effects are drawn every frame, none is culled by PVS.
//  - the sub-texture atlas (CParticleSubTextureGroup of a page material): every material is its own group, tcoords 0..1.
//  - CMeshBuilder: the quads of RenderParticle_ColorSizeAngle go to ParticleDraw.Quads (view space), the client glue draws them.
//  - r_DrawParticles, g_pClientMode->ShouldDrawParticles, stats, tool framework, UpdateNewEffects (CNewParticleEffect): none exist here.

/// <summary>random->RandomFloat / RandomInt (vstdlib uniform stream) for the client code.</summary>
public static class ClientRandom
{
	public static float RandomFloat( float flMinVal, float flMaxVal ) => flMinVal + (float)Random.Shared.NextDouble() * (flMaxVal - flMinVal);
	public static int RandomInt( int iMinVal, int iMaxVal ) => Random.Shared.Next( iMinVal, iMaxVal + 1 );
}

public class Particle
{
	public Particle m_pPrev, m_pNext;
	public CParticleSubTexture m_pSubTexture;
	public Vector m_Pos;
}

public class CParticleSubTextureGroup { public string m_pPageMaterial; }

public class CParticleSubTexture
{
	public float[] m_tCoordMins = { 0, 0 };
	public float[] m_tCoordMaxs = { 1, 1 };
	public CParticleSubTextureGroup m_pGroup = new();
}

public class CEffectMaterial
{
	public Particle m_Particles = new();	// list head
	public CParticleSubTextureGroup m_pGroup;
	public CEffectMaterial() { m_Particles.m_pPrev = m_Particles.m_pNext = m_Particles; }
}

/// <summary>One vertex of a quad in view space (x right, y up, -z forward) as pBuilder->Position3f/Color4ubv/TexCoord2f writes it.</summary>
public struct ParticleVertex { public Vector pos, normal; public byte r, g, b, a; public float u, v; }

public class ParticleDraw
{
	public CParticleSubTexture m_pSubTexture;
	public List<ParticleVertex> m_Builder;	// CMeshBuilder
	public CMeshBuilder GetMeshBuilder() => new CMeshBuilder( m_Builder );
}

/// <summary>The CMeshBuilder calls RenderParticle_ColorSizeAngle and Tracer_Draw use; Begin / End / FastIndex / Position3fv / Color4f are the ones CRopeManager's strips use (BeamSegDraw.cs).</summary>
public sealed class CMeshBuilder
{
	List<ParticleVertex> v;
	List<int>? idx;
	ParticleVertex cur;
	public const int MATERIAL_TRIANGLES = 3, MATERIAL_TRIANGLE_STRIP = 4, MATERIAL_QUADS = 7;
	int type, firstVert;
	public CMeshBuilder() { v = null!; cur = default; }
	public CMeshBuilder( List<ParticleVertex> l ) { v = l; cur = default; }
	public void Begin( IMesh pMesh, int type, int nVertexCount, int nIndexCount ) { v = pMesh.m_Mesh.m_Verts; idx = pMesh.m_Mesh.m_Indices; cur = default; this.type = type; firstVert = v.Count; }
	public void End()
	{
		// MATERIAL_QUADS: every 4 vertices are one quad (perimeter order) -> two triangles
		if ( type == MATERIAL_QUADS )
			for ( int q = firstVert; q + 3 < v.Count; q += 4 ) { idx!.Add( q ); idx.Add( q + 1 ); idx.Add( q + 2 ); idx.Add( q ); idx.Add( q + 2 ); idx.Add( q + 3 ); }
		// MATERIAL_TRIANGLE_STRIP: triangle i is (i, i+1, i+2), every second one with the winding flipped
		if ( type == MATERIAL_TRIANGLE_STRIP )
			for ( int q = firstVert; q + 2 < v.Count; q++ ) { bool odd = ((q - firstVert) & 1) != 0; idx!.Add( q ); idx.Add( odd ? q + 2 : q + 1 ); idx.Add( odd ? q + 1 : q + 2 ); }
		type = 0;
	}
	public void Color3ubv( byte[] c ) => Color4ub( c[0], c[1], c[2], 255 );
	public void Color3f( float r, float g, float b ) => Color4f( r, g, b, 1.0f );
	public void Color3fv( float[] c ) => Color4f( c[0], c[1], c[2], 1.0f );
	public void FastIndex( int nIndex ) { idx!.Add( nIndex ); }
	public void Position3fv( Vector p ) { cur.pos = p; }
	public void Color4f( float r, float g, float b, float a ) { cur.r = ToByte( r ); cur.g = ToByte( g ); cur.b = ToByte( b ); cur.a = ToByte( a ); }
	static byte ToByte( float f ) => (byte)System.Math.Clamp( (int)(f * 255.0f + 0.5f), 0, 255 );
	public void Position3f( float x, float y, float z ) { cur.pos = new Vector( x, y, z ); }
	public void Color4ubv( byte[] c ) { cur.r = c[0]; cur.g = c[1]; cur.b = c[2]; cur.a = c[3]; }
	public void Normal3fv( Vector n ) { cur.normal = n; }
	public void Color4ub( byte r, byte g, byte b, byte a ) { cur.r = r; cur.g = g; cur.b = b; cur.a = a; }
	public void TexCoord2f( int stage, float s, float t ) { cur.u = s; cur.v = t; }
	public void AdvanceVertex() { v.Add( cur ); }
}

public interface IParticleEffect
{
	void Update( float flTimeDelta );
	void SimulateParticles( CParticleSimulateIterator pIterator );
	void RenderParticles( CParticleRenderIterator pIterator );
	void NotifyRemove();
	void NotifyDestroyParticle( Particle pParticle );
	bool ShouldSimulate() => true;
	Vector GetSortOrigin();
	/// <summary>StartRender( VMatrix &effectMatrix ): called from RenderStart before the particles of the effect draw. The matrix is not passed: the manager's view is mgr.TransformToView.</summary>
	void StartRender() { }
}

public class CParticleSimulateIterator
{
	public CParticleEffectBinding m_pEffectBinding;
	public CEffectMaterial m_pMaterial;
	public float m_flTimeDelta;
	Particle m_pNextParticle;

	public Particle GetFirst()
	{
		Particle pRet = m_pMaterial.m_Particles.m_pNext;
		if ( pRet == m_pMaterial.m_Particles )
			return null;
		m_pNextParticle = pRet.m_pNext;
		return pRet;
	}

	public Particle GetNext()
	{
		Particle pRet = m_pNextParticle;
		if ( pRet == m_pMaterial.m_Particles )
			return null;
		m_pNextParticle = pRet.m_pNext;
		return pRet;
	}

	public float GetTimeDelta() => m_flTimeDelta;
	public void RemoveParticle( Particle pParticle ) { m_pEffectBinding.RemoveParticle( pParticle ); }
	public void RemoveAllParticles()
	{
		Particle pParticle = GetFirst();
		while ( pParticle != null )
		{
			RemoveParticle( pParticle );
			pParticle = GetNext();
		}
	}
}

public class CParticleRenderIterator
{
	public CParticleEffectBinding m_pEffectBinding;
	public CEffectMaterial m_pMaterial;
	public ParticleDraw m_pParticleDraw;
	public bool m_bBucketSort;

	// Output after rendering.
	public float m_MinZ = 1e24f;
	public float m_MaxZ = -1e24f;
	public float[] m_zCoords = new float[CParticleMgr.MAX_TOTAL_PARTICLES];
	public int m_nZCoords;

	Particle m_pCur;
	bool m_bGotFirst;
	float m_flPrevZ;

	public Particle GetFirst()
	{
		m_bGotFirst = true;
		m_pCur = m_pMaterial.m_Particles.m_pNext;
		if ( m_pCur == m_pMaterial.m_Particles )
			return null;
		m_pParticleDraw.m_pSubTexture = m_pCur.m_pSubTexture;
		return m_pCur;
	}

	// (TestFlushBatch: the 200-quad CMeshBuilder batches are one vertex list here.)
	public Particle GetNext( float sortKey )
	{
		Particle pNext = m_pCur.m_pNext;

		// Update the incremental sort.
		if ( m_bBucketSort )
		{
			m_MinZ = Math.Min( sortKey, m_MinZ );
			m_MaxZ = Math.Max( sortKey, m_MaxZ );

			m_zCoords[m_nZCoords] = sortKey;
			++m_nZCoords;
		}
		else
		{
			// Swap with the previous particle (incremental sort)?
			if ( m_pCur != m_pMaterial.m_Particles.m_pNext && m_flPrevZ > sortKey )
			{
				CParticleMgr.SwapParticles( m_pCur.m_pPrev, m_pCur );
			}
			else
			{
				m_flPrevZ = sortKey;
			}
		}

		m_pCur = pNext;
		if ( m_pCur == m_pMaterial.m_Particles )
			return null;

		m_pParticleDraw.m_pSubTexture = m_pCur.m_pSubTexture;
		return m_pCur;
	}

	public ParticleDraw GetParticleDraw() => m_pParticleDraw;
}

public class CParticleEffectBinding
{
	const int BUCKET_SORT_EVERY_N = 8;	// It does a bucket sort for each material approximately every N times.
	const int BBOX_UPDATE_EVERY_N = 8;

	public IParticleEffect m_pSim;
	public CParticleMgr m_pParticleMgr;
	public List<CEffectMaterial> m_Materials = new();
	readonly Dictionary<CParticleSubTextureGroup, CEffectMaterial> m_EffectMaterialHash = new();
	public int m_nActiveParticles;
	public Vector m_Min = new Vector( -50, -50, -50 ), m_Max = new Vector( 50, 50, 50 );
	int m_FrameCode;
	bool m_bRemove, m_bAutoUpdateBBox = true, m_bFirstFrame = true, m_bNeedsBBoxUpdate = true;
	public bool m_bAlwaysSimulate = true, m_bCameraSpace = true;
	bool m_bDrawn, m_bDrawnPrevFrame;

	public void Init( CParticleMgr pMgr, IParticleEffect pSim ) { m_pSim = pSim; m_pParticleMgr = pMgr; }

	public bool GetRemoveFlag() => m_bRemove;
	public void SetRemoveFlag() { m_bRemove = true; }
	public bool GetAutoUpdateBBox() => m_bAutoUpdateBBox;
	public void SetAutoUpdateBBox( bool b ) { m_bAutoUpdateBBox = b; }
	public bool GetNeedsBBoxUpdate() => m_bNeedsBBoxUpdate;
	public void SetNeedsBBoxUpdate( bool b ) { m_bNeedsBBoxUpdate = b; }
	public bool GetFirstFrameFlag() => m_bFirstFrame;
	public void SetFirstFrameFlag( bool b ) { m_bFirstFrame = b; }
	public void SetDrawn( bool b ) { m_bDrawn = b; }
	public bool WasDrawn() => m_bDrawn;
	public bool WasDrawnPrevFrame() => m_bDrawnPrevFrame;
	public void SetWasDrawnPrevFrame( bool b ) { m_bDrawnPrevFrame = b; }
	public void SetAlwaysSimulate( bool b ) { m_bAlwaysSimulate = b; }
	public bool GetAlwaysSimulate() => m_bAlwaysSimulate;
	public int GetNumActiveParticles() => m_nActiveParticles;

	public PMaterialHandle FindOrAddMaterial( string pMaterialName )
	{
		if ( m_pParticleMgr == null )
			return null;

		return m_pParticleMgr.GetPMaterial( pMaterialName );
	}

	public Particle AddParticle( int sizeInBytes, PMaterialHandle hMaterial, Func<Particle> make = null )
	{
		// We've currently clamped the particle size to PARTICLE_SIZE,
		// we may need to change this algorithm if we get particles with
		// widely varying size
		if ( sizeInBytes > CParticleMgr.PARTICLE_SIZE )
			return null;

		// Allocate the puppy. We are actually allocating space for the
		// internals + the actual data
		Particle pParticle = m_pParticleMgr.AllocParticle( sizeInBytes, make );
		if ( pParticle == null )
			return null;

		// Link it in
		CEffectMaterial pEffectMat = GetEffectMaterial( hMaterial );
		CParticleMgr.InsertParticleAfter( pParticle, pEffectMat.m_Particles );

		if ( hMaterial != null )
			pParticle.m_pSubTexture = hMaterial;
		else
			pParticle.m_pSubTexture = m_pParticleMgr.m_DefaultInvalidSubTexture;

		++m_nActiveParticles;
		return pParticle;
	}

	public void SetBBox( Vector bbMin, Vector bbMax, bool bDisableAutoUpdate )
	{
		m_Min = bbMin;
		m_Max = bbMax;

		if ( bDisableAutoUpdate )
			SetAutoUpdateBBox( false );
	}

	public bool EnlargeBBoxToContain( Vector pt )
	{
		bool bChanged = false;
		if ( pt.X < m_Min.X ) { m_Min.X = pt.X; bChanged = true; }
		if ( pt.Y < m_Min.Y ) { m_Min.Y = pt.Y; bChanged = true; }
		if ( pt.Z < m_Min.Z ) { m_Min.Z = pt.Z; bChanged = true; }
		if ( pt.X > m_Max.X ) { m_Max.X = pt.X; bChanged = true; }
		if ( pt.Y > m_Max.Y ) { m_Max.Y = pt.Y; bChanged = true; }
		if ( pt.Z > m_Max.Z ) { m_Max.Z = pt.Z; bChanged = true; }
		return bChanged;
	}

	public void SetParticleCullRadius( float radius ) { }

	public bool RecalculateBoundingBox()
	{
		if ( m_nActiveParticles == 0 )
		{
			m_Max = m_Min = m_pSim.GetSortOrigin();
			return false;
		}

		Vector bbMin = new Vector( 1e28f ), bbMax = new Vector( -1e28f );

		foreach ( var pMaterial in m_Materials )
		{
			for ( Particle pCur = pMaterial.m_Particles.m_pNext; pCur != pMaterial.m_Particles; pCur = pCur.m_pNext )
			{
				bbMin = Vector.Min( bbMin, pCur.m_Pos );
				bbMax = Vector.Max( bbMax, pCur.m_Pos );
			}
		}

		m_Min = bbMin;
		m_Max = bbMax;
		return true;
	}

	public void SimulateParticles( float flTimeDelta )
	{
		if ( !m_pSim.ShouldSimulate() )
			return;

		// (the bbox watchdog, m_UpdateBBoxCounter / GrowBBoxFromParticlePositions, only feeds the leaf system: not translated.)
		foreach ( var pMaterial in m_Materials )
		{
			var simulateIterator = new CParticleSimulateIterator
			{
				m_pEffectBinding = this,
				m_pMaterial = pMaterial,
				m_flTimeDelta = flTimeDelta,
			};

			m_pSim.SimulateParticles( simulateIterator );
		}
	}

	public int DrawModel( List<ParticleVertex> output, Func<CParticleSubTextureGroup, List<ParticleVertex>> sink )
	{
		SetDrawn( true );

		// Don't do anything if there are no particles.
		if ( m_nActiveParticles == 0 )
			return 1;

		// RenderStart: the camera-space effect gets the view matrix as m_mModelView (set by the client glue).
		m_pSim.StartRender();	// RenderStart: m_pSim->StartRender( m_pParticleMgr->m_mModelView )

		bool bBucketSort = ClientRandom.RandomInt( 0, BUCKET_SORT_EVERY_N ) == 0;

		// For each material, render...
		// This does an incremental bubble sort. It only does one pass every frame, and it will shuffle
		// unsorted particles one step towards where they should be.
		foreach ( var pMaterial in m_Materials )
		{
			DrawMaterialParticles( bBucketSort, pMaterial, sink( pMaterial.m_pGroup ) );
		}
		return 1;
	}

	int DrawMaterialParticles( bool bBucketSort, CEffectMaterial pMaterial, List<ParticleVertex> builder )
	{
		var particleDraw = new ParticleDraw { m_Builder = builder };

		if ( m_nActiveParticles > CParticleMgr.MAX_TOTAL_PARTICLES )
			throw new InvalidOperationException( "CParticleEffectBinding::DrawMaterialParticles: too many particles (" + m_nActiveParticles + " should be less than " + CParticleMgr.MAX_TOTAL_PARTICLES + ")" );

		// Simluate and render all the particles.
		var renderIterator = new CParticleRenderIterator
		{
			m_pEffectBinding = this,
			m_pMaterial = pMaterial,
			m_pParticleDraw = particleDraw,
			m_bBucketSort = bBucketSort,
		};

		m_pSim.RenderParticles( renderIterator );

		if ( bBucketSort )
		{
			DoBucketSort( pMaterial, renderIterator.m_zCoords, renderIterator.m_nZCoords, renderIterator.m_MinZ, renderIterator.m_MaxZ );
		}

		return m_nActiveParticles;
	}

	void DoBucketSort( CEffectMaterial pMaterial, float[] zCoords, int nZCoords, float minZ, float maxZ )
	{
		// Do an O(N) bucket sort. This helps the sort when there are lots of particles.
		const int NUM_BUCKETS = 32;
		Particle[] buckets = new Particle[NUM_BUCKETS];
		for ( int iBucket = 0; iBucket < NUM_BUCKETS; iBucket++ )
		{
			buckets[iBucket] = new Particle();
			buckets[iBucket].m_pPrev = buckets[iBucket].m_pNext = buckets[iBucket];
		}

		// Sort into buckets.
		int iCurParticle = 0;
		Particle pNext, pCur;
		for ( pCur = pMaterial.m_Particles.m_pNext; pCur != pMaterial.m_Particles; pCur = pNext )
		{
			pNext = pCur.m_pNext;
			if ( iCurParticle >= nZCoords )
				break;

			// Remove it..
			CParticleMgr.UnlinkParticle( pCur );

			// Add it to the appropriate bucket.
			float flPercent;
			if ( maxZ == minZ )
				flPercent = 0;
			else
				flPercent = (zCoords[iCurParticle] - minZ) / (maxZ - minZ);

			int iAddBucket = (int)(flPercent * (NUM_BUCKETS - 0.0001f));
			iAddBucket = NUM_BUCKETS - iAddBucket - 1;

			CParticleMgr.InsertParticleAfter( pCur, buckets[iAddBucket] );

			++iCurParticle;
		}

		// Put the buckets back into the main list.
		for ( int iReAddBucket = 0; iReAddBucket < NUM_BUCKETS; iReAddBucket++ )
		{
			Particle pListHead = buckets[iReAddBucket];
			for ( pCur = pListHead.m_pNext; pCur != pListHead; pCur = pNext )
			{
				pNext = pCur.m_pNext;
				CParticleMgr.InsertParticleAfter( pCur, pMaterial.m_Particles );
				--iCurParticle;
			}
		}
	}

	public void Term()
	{
		if ( m_pParticleMgr == null )
			return;

		// Free materials.
		foreach ( var pMaterial in m_Materials )
		{
			// Remove all particles tied to this effect.
			Particle pNext = null;
			for ( Particle pCur = pMaterial.m_Particles.m_pNext; pCur != pMaterial.m_Particles; pCur = pNext )
			{
				pNext = pCur.m_pNext;

				RemoveParticle( pCur );
			}
		}
		m_Materials.Clear();
		m_EffectMaterialHash.Clear();
	}

	public void RemoveParticle( Particle pParticle )
	{
		CParticleMgr.UnlinkParticle( pParticle );

		// Important that this is updated BEFORE NotifyDestroyParticle is called.
		--m_nActiveParticles;

		// Let the effect do any necessary cleanup
		m_pSim.NotifyDestroyParticle( pParticle );

		// Remove it from the list of particles and deallocate
		m_pParticleMgr.FreeParticle( pParticle );
	}

	CEffectMaterial GetEffectMaterial( CParticleSubTexture pSubTexture )
	{
		if ( m_EffectMaterialHash.TryGetValue( pSubTexture.m_pGroup, out var pCur ) )
			return pCur;

		CEffectMaterial pEffectMat = new CEffectMaterial { m_pGroup = pSubTexture.m_pGroup };
		m_EffectMaterialHash[pSubTexture.m_pGroup] = pEffectMat;

		m_Materials.Add( pEffectMat );
		return pEffectMat;
	}
}

/// <summary>PMaterialHandle is a CParticleSubTexture* in the C++.</summary>
/// <summary>particlemgr.h: CParticleLightInfo (a light an effect asks the shader for).</summary>
public class CParticleLightInfo
{
	public Vector m_vPos;
	public Vector m_vColor;	// 0-1
	public float m_flIntensity;
}

/// <summary>
/// IMaterial (materialsystem): GAP. The engine material system is closed and the .vmt files of the HL2 base content are not in the content
/// addon, so there is no object behind a PMaterialHandle: PMaterialToIMaterial gives null until the glue can supply one.
/// C++: IMaterialVar *pVar = pMaterial->FindVar( "$USINGPIXELSHADER", &bFound, false );
/// </summary>
public interface IMaterial
{
	/// <summary>FindVar( name, &bFound, false ) -> GetIntValue(); null when the material has no such var.</summary>
	int? FindVarInt( string name );
}

public class PMaterialHandle
{
	public CParticleSubTexture sub;
	public static implicit operator CParticleSubTexture( PMaterialHandle h ) => h?.sub;
	public static implicit operator PMaterialHandle( CParticleSubTexture s ) => s == null ? null : new PMaterialHandle { sub = s };
}

public class CParticleMgr
{
	public const int PARTICLE_SIZE = 96;
	public const int MAX_TOTAL_PARTICLES = 2048;	// Max particles in the world

	public static readonly CParticleMgr Instance = new();
	public static CParticleMgr ParticleMgr() => Instance;

	/// <summary>PMaterialToIMaterial: GAP, see IMaterial. Null when the material system has no material for the handle.</summary>
	public IMaterial PMaterialToIMaterial( PMaterialHandle hMaterial ) => null;

	// The directional light the shader of the next effect draws with. GAP: no shader consumes it.
	CParticleLightInfo m_DirectionalLight = new();
	public void GetDirectionalLightInfo( CParticleLightInfo info ) { info.m_vPos = m_DirectionalLight.m_vPos; info.m_vColor = m_DirectionalLight.m_vColor; info.m_flIntensity = m_DirectionalLight.m_flIntensity; }
	public void SetDirectionalLightInfo( CParticleLightInfo info ) { m_DirectionalLight = new CParticleLightInfo { m_vPos = info.m_vPos, m_vColor = info.m_vColor, m_flIntensity = info.m_flIntensity }; }

	public readonly List<CParticleEffectBinding> m_Effects = new();
	public CParticleSubTexture m_DefaultInvalidSubTexture = new();
	readonly Dictionary<string, CParticleSubTexture> m_SubTextures = new();
	int m_nCurrentParticlesAllocated;
	public int m_FrameCode = 1;
	bool m_bUpdatingEffects;

	/// <summary>World to view (camera space): x right, y up, -z forward. Set by the client glue each frame (m_mModelView).</summary>
	public Vector m_ViewOrigin, m_ViewRight = Vector.UnitX, m_ViewUp = Vector.UnitZ, m_ViewForward = Vector.UnitY;

	public CParticleMgr() { m_DefaultInvalidSubTexture.m_pGroup = new CParticleSubTextureGroup { m_pPageMaterial = "" }; }

	public Vector TransformToView( Vector p )
	{
		Vector d = p - m_ViewOrigin;
		return new Vector( Vector.Dot( d, m_ViewRight ), Vector.Dot( d, m_ViewUp ), -Vector.Dot( d, m_ViewForward ) );
	}

	public static void UnlinkParticle( Particle p )
	{
		p.m_pPrev.m_pNext = p.m_pNext;
		p.m_pNext.m_pPrev = p.m_pPrev;
	}

	public static void InsertParticleAfter( Particle pInsert, Particle pPrev )
	{
		pInsert.m_pNext = pPrev.m_pNext;
		pInsert.m_pPrev = pPrev;
		pInsert.m_pNext.m_pPrev = pInsert;
		pInsert.m_pPrev.m_pNext = pInsert;
	}

	public static void InsertParticleBefore( Particle pInsert, Particle pNext )
	{
		pInsert.m_pPrev = pNext.m_pPrev;
		pInsert.m_pNext = pNext;
		pInsert.m_pPrev.m_pNext = pInsert;
		pInsert.m_pNext.m_pPrev = pInsert;
	}

	public static void SwapParticles( Particle pPrev, Particle pCur )
	{
		// unlink pCur
		UnlinkParticle( pCur );
		InsertParticleBefore( pCur, pPrev );
	}

	public Particle AllocParticle( int size, Func<Particle> make = null )
	{
		// Enforce max particle limit.
		if ( m_nCurrentParticlesAllocated >= MAX_TOTAL_PARTICLES )
			return null;

		Particle pRet = make != null ? make() : new Particle();
		++m_nCurrentParticlesAllocated;
		return pRet;
	}

	public void FreeParticle( Particle pParticle )
	{
		if ( pParticle != null )
			--m_nCurrentParticlesAllocated;
	}

	public int CurrentParticlesAllocated => m_nCurrentParticlesAllocated;

	public bool AddEffect( CParticleEffectBinding pEffect, IParticleEffect pSim )
	{
		pEffect.Init( this, pSim );
		m_Effects.Add( pEffect );
		return true;
	}

	public void RemoveEffect( CParticleEffectBinding pEffect )
	{
		pEffect.m_pSim.NotifyRemove();
		pEffect.Term();
		m_Effects.Remove( pEffect );
	}

	/// <summary>CParticleMgr::Term: every effect leaves the manager and its particles are freed (the client shutting down, here a scene going away).</summary>
	public void Term()
	{
		foreach ( var pEffect in m_Effects.ToArray() )
			RemoveEffect( pEffect );
	}

	public PMaterialHandle GetPMaterial( string pMaterialName )
	{
		if ( !m_SubTextures.TryGetValue( pMaterialName, out var sub ) )
		{
			// GAP: FindOrAddSubTextureGroup / the atlas lookup; one group per material, the whole texture.
			sub = new CParticleSubTexture { m_pGroup = new CParticleSubTextureGroup { m_pPageMaterial = pMaterialName } };
			m_SubTextures[pMaterialName] = sub;
		}
		return sub;
	}

	public Vector TransformDirToView( Vector d )
	{
		return new Vector( Vector.Dot( d, m_ViewRight ), Vector.Dot( d, m_ViewUp ), -Vector.Dot( d, m_ViewForward ) );
	}

	public void IncrementFrameCode() { ++m_FrameCode; }

	/// <summary>CParticleMgr::PostRender: tell each effect whether it was drawn, then clear its first-frame flag.</summary>
	public void PostRender()
	{
		foreach ( var pEffect in m_Effects )
		{
			pEffect.SetWasDrawnPrevFrame( pEffect.WasDrawn() );
			pEffect.SetFirstFrameFlag( false );
		}
	}

	public void UpdateAllEffects( float flTimeDelta )
	{
		m_bUpdatingEffects = true;

		if ( flTimeDelta > 0.1f )
			flTimeDelta = 0.1f;

		foreach ( var pEffect in m_Effects.ToArray() )
		{
			// Don't update this effect if it will be removed.
			if ( pEffect.GetRemoveFlag() )
				continue;

			bool bFirstUpdate = pEffect.GetNeedsBBoxUpdate();
			if ( bFirstUpdate )
			{
				if ( !pEffect.GetAutoUpdateBBox() || pEffect.RecalculateBoundingBox() )
				{
					pEffect.SetNeedsBBoxUpdate( false );
				}
			}

			// This flag will get set to true if the effect is drawn through the leaf system.
			pEffect.SetDrawn( false );

			// Update the effect.
			pEffect.m_pSim.Update( flTimeDelta );

			if ( pEffect.GetFirstFrameFlag() )
				pEffect.SetFirstFrameFlag( false );
			else
				pEffect.SimulateParticles( flTimeDelta );
		}

		m_bUpdatingEffects = false;

		// Remove any effects that were flagged to be removed.
		foreach ( var pEffect in m_Effects.ToArray() )
		{
			if ( pEffect.GetRemoveFlag() )
			{
				RemoveEffect( pEffect );
			}
		}
	}

	/// <summary>CParticleEffectBinding::DrawModel for every effect (the leaf system's per-frame draw): one vertex list per material group.</summary>
	public Dictionary<string, List<ParticleVertex>> DrawAllEffects()
	{
		var perMaterial = new Dictionary<string, List<ParticleVertex>>();
		IncrementFrameCode();
		foreach ( var pEffect in m_Effects.ToArray() )
		{
			pEffect.DrawModel( null, g =>
			{
				if ( !perMaterial.TryGetValue( g.m_pPageMaterial, out var l ) )
					perMaterial[g.m_pPageMaterial] = l = new List<ParticleVertex>();
				return l;
			} );
		}
		return perMaterial;
	}
}

// --- particle_util.h -------------------------------------------------------------------------------------

public static partial class ParticleUtil
{
	public static void TransformParticle( CParticleMgr mgr, Vector vParticlePosition, out Vector vTransformed )
	{
		vTransformed = mgr.TransformToView( vParticlePosition );
	}

	public static void RenderParticle_ColorSizeAngle( ParticleDraw pDraw, Vector pos, Vector color, float alpha, float size, float angle )
	{
		// Don't render totally transparent particles.
		if ( alpha < 0.001f )
			return;

		CMeshBuilder pBuilder = pDraw.GetMeshBuilder();

		byte[] ubColor = new byte[4];
		ubColor[0] = (byte)(int)MathF.Round( color.X * 254.9f );
		ubColor[1] = (byte)(int)MathF.Round( color.Y * 254.9f );
		ubColor[2] = (byte)(int)MathF.Round( color.Z * 254.9f );
		ubColor[3] = (byte)(int)MathF.Round( alpha * 254.9f );

		float sa = MathF.Sin( angle ), ca = MathF.Cos( angle );

		pBuilder.Position3f( pos.X + (-ca + sa) * size, pos.Y + (-sa - ca) * size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMins[0], pDraw.m_pSubTexture.m_tCoordMaxs[1] );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + (-ca - sa) * size, pos.Y + (-sa + ca) * size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMins[0], pDraw.m_pSubTexture.m_tCoordMins[1] );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + (ca - sa) * size, pos.Y + (sa + ca) * size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMaxs[0], pDraw.m_pSubTexture.m_tCoordMins[1] );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + (ca + sa) * size, pos.Y + (sa - ca) * size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.TexCoord2f( 0, pDraw.m_pSubTexture.m_tCoordMaxs[0], pDraw.m_pSubTexture.m_tCoordMaxs[1] );
		pBuilder.AdvanceVertex();
	}

	public static float GetAlphaDistanceFade( Vector pos, float fadeNearDist, float fadeFarDist )
	{
		if ( -pos.Z > fadeFarDist )
		{
			return 1;
		}
		else if ( -pos.Z > fadeNearDist )
		{
			return (-pos.Z - fadeNearDist) / (fadeFarDist - fadeNearDist);
		}
		else
		{
			return 0;
		}
	}
}

// --- particles_simple.h / .cpp ---------------------------------------------------------------------------

public enum SimpleParticleFlag_t
{
	SIMPLE_PARTICLE_FLAG_WINDBLOWN = 0x1,
	SIMPLE_PARTICLE_FLAG_NO_VEL_DECAY = 0x2,	// Used by the blood spray emitter. By default, it decays the particle velocity.
}

public class SimpleParticle : Particle
{
	// AddSimpleParticle automatically initializes these fields.
	public Vector m_vecVelocity;
	public float m_flRoll;
	public float m_flDieTime;	// How long it lives for.
	public float m_flLifetime;	// How long it has been alive for so far.
	public byte[] m_uchColor = new byte[3];
	public byte m_uchStartAlpha;
	public byte m_uchEndAlpha;
	public byte m_uchStartSize;
	public byte m_uchEndSize;
	public byte m_iFlags;	// See SimpleParticleFlag_t above
	public float m_flRollDelta;
}

public class CParticleEffect : IParticleEffect
{
	protected const int FLAG_ALLOCATED = 0x1, FLAG_DONT_REMOVE = 0x2;

	public string m_pDebugName;
	protected Vector m_vSortOrigin;
	protected int m_Flags;
	int m_RefCount;
	bool m_bSimulate;
	public CParticleEffectBinding m_ParticleEffect = new();

	public CParticleEffect( string pName )
	{
		m_pDebugName = pName;
		m_vSortOrigin = Vector.Zero;
		m_Flags = FLAG_ALLOCATED;
		m_RefCount = 0;
		m_bSimulate = true;
		CParticleMgr.ParticleMgr().AddEffect( m_ParticleEffect, this );
	}

	public CParticleEffectBinding GetBinding() => m_ParticleEffect;

	public void SetDynamicallyAllocated( bool bDynamic )
	{
		if ( bDynamic )
			m_Flags |= FLAG_ALLOCATED;
		else
			m_Flags &= ~FLAG_ALLOCATED;
	}

	public bool IsReleased() => m_RefCount == 0;
	public void AddRef() { ++m_RefCount; }

	public void Release()
	{
		--m_RefCount;

		// If all the particles are already gone, delete ourselves now.
		// If there are still particles, wait for the last NotifyDestroyParticle.
		if ( m_RefCount == 0 )
		{
			if ( (m_Flags & FLAG_ALLOCATED) != 0 )
			{
				if ( m_ParticleEffect.GetNumActiveParticles() == 0 )
				{
					m_ParticleEffect.SetRemoveFlag();
				}
			}
		}
	}

	public Vector GetSortOrigin() => m_vSortOrigin;
	public string GetEffectName() => m_pDebugName;

	public virtual void NotifyDestroyParticle( Particle pParticle )
	{
		// Go away if we're released and there are no more particles.
		if ( m_ParticleEffect.GetNumActiveParticles() == 0 && IsReleased() && (m_Flags & FLAG_ALLOCATED) != 0 && (m_Flags & FLAG_DONT_REMOVE) == 0 )
		{
			m_ParticleEffect.SetRemoveFlag();
		}
	}

	public virtual void Update( float flTimeDelta ) { }

	public virtual void NotifyRemove()
	{
		// (delete this: the GC owns it once the binding is dropped.)
	}

	public virtual void SimulateParticles( CParticleSimulateIterator pIterator ) { }
	public virtual void RenderParticles( CParticleRenderIterator pIterator ) { }

	public void SetSortOrigin( Vector vSortOrigin )
	{
		if ( GetBinding().GetAutoUpdateBBox() )
		{
			if ( m_ParticleEffect.EnlargeBBoxToContain( vSortOrigin ) )
			{
				m_vSortOrigin = vSortOrigin;
			}
		}
		else
		{
			// If not auto-updating bbox, don't change the bbox, just set the sort origin.
			m_vSortOrigin = vSortOrigin;
		}
	}

	public void SetParticleCullRadius( float radius ) { m_ParticleEffect.SetParticleCullRadius( radius ); }

	public PMaterialHandle GetPMaterial( string name ) => m_ParticleEffect.FindOrAddMaterial( name );

	public Particle AddParticle( int particleSize, PMaterialHandle material, Vector origin, Func<Particle> make = null )
	{
		Particle pParticle = m_ParticleEffect.AddParticle( particleSize, material, make );

		if ( pParticle == null )
			return null;

		pParticle.m_Pos = origin;
		return pParticle;
	}
}

public class CSimpleEmitter : CParticleEffect
{
	const int WIND_ACCEL = 50;

	protected float m_flNearClipMin;
	protected float m_flNearClipMax;

	protected CSimpleEmitter( string pDebugName = null ) : base( pDebugName )
	{
		m_flNearClipMin = 16.0f;
		m_flNearClipMax = 64.0f;
	}

	public static CSimpleEmitter Create( string pDebugName )
	{
		CSimpleEmitter pRet = new CSimpleEmitter( pDebugName );
		pRet.SetDynamicallyAllocated( true );
		return pRet;
	}

	// Set the internal near clip range for this particle system
	public void SetNearClip( float nearClipMin, float nearClipMax )
	{
		m_flNearClipMin = nearClipMin;
		m_flNearClipMax = nearClipMax;
	}

	public SimpleParticle AddSimpleParticle( PMaterialHandle hMaterial, Vector vOrigin, float flDieTime = 3, byte uchSize = 10 )
	{
		SimpleParticle pRet = (SimpleParticle)AddParticle( CParticleMgr.PARTICLE_SIZE, hMaterial, vOrigin, () => new SimpleParticle() );
		if ( pRet != null )
		{
			pRet.m_Pos = vOrigin;
			pRet.m_vecVelocity = Vector.Zero;
			pRet.m_flRoll = 0;
			pRet.m_flRollDelta = 0;
			pRet.m_flLifetime = 0;
			pRet.m_flDieTime = flDieTime;
			pRet.m_uchColor[0] = pRet.m_uchColor[1] = pRet.m_uchColor[2] = 0;
			pRet.m_uchStartAlpha = pRet.m_uchEndAlpha = 255;
			pRet.m_uchStartSize = pRet.m_uchEndSize = uchSize;
			pRet.m_iFlags = 0;
		}

		return pRet;
	}

	protected virtual float UpdateAlpha( SimpleParticle pParticle )
	{
		return (pParticle.m_uchStartAlpha / 255.0f) + ((float)(pParticle.m_uchEndAlpha / 255.0f) - (float)(pParticle.m_uchStartAlpha / 255.0f)) * (pParticle.m_flLifetime / pParticle.m_flDieTime);
	}

	protected virtual float UpdateScale( SimpleParticle pParticle )
	{
		return (float)pParticle.m_uchStartSize + ((float)pParticle.m_uchEndSize - (float)pParticle.m_uchStartSize) * (pParticle.m_flLifetime / pParticle.m_flDieTime);
	}

	protected virtual void UpdateVelocity( SimpleParticle pParticle, float timeDelta )
	{
		if ( (pParticle.m_iFlags & (int)SimpleParticleFlag_t.SIMPLE_PARTICLE_FLAG_WINDBLOWN) != 0 )
		{
			EnvWindShared.GetWindspeedAtTime( (float)Wire.Gmod.GmodWorld.Current.CurTime, out Vector vecWind );

			for ( int i = 0; i < 2; i++ )
			{
				float vel = i == 0 ? pParticle.m_vecVelocity.X : pParticle.m_vecVelocity.Y;
				float wind = i == 0 ? vecWind.X : vecWind.Y;
				if ( vel < wind )
				{
					vel += timeDelta * WIND_ACCEL;

					// clamp
					if ( vel > wind )
						vel = wind;
				}
				else if ( vel > wind )
				{
					vel -= timeDelta * WIND_ACCEL;

					// clamp.
					if ( vel < wind )
						vel = wind;
				}
				if ( i == 0 ) pParticle.m_vecVelocity.X = vel; else pParticle.m_vecVelocity.Y = vel;
			}
		}
	}

	protected virtual float UpdateRoll( SimpleParticle pParticle, float timeDelta )
	{
		pParticle.m_flRoll += pParticle.m_flRollDelta * timeDelta;

		return pParticle.m_flRoll;
	}

	protected virtual Vector UpdateColor( SimpleParticle pParticle )
	{
		return new Vector( pParticle.m_uchColor[0] / 255.0f, pParticle.m_uchColor[1] / 255.0f, pParticle.m_uchColor[2] / 255.0f );
	}

	public override void SimulateParticles( CParticleSimulateIterator pIterator )
	{
		float timeDelta = pIterator.GetTimeDelta();

		SimpleParticle pParticle = (SimpleParticle)pIterator.GetFirst();
		while ( pParticle != null )
		{
			//Update velocity
			UpdateVelocity( pParticle, timeDelta );
			pParticle.m_Pos += pParticle.m_vecVelocity * timeDelta;

			//Should this particle die?
			pParticle.m_flLifetime += timeDelta;
			UpdateRoll( pParticle, timeDelta );

			if ( pParticle.m_flLifetime >= pParticle.m_flDieTime )
				pIterator.RemoveParticle( pParticle );

			pParticle = (SimpleParticle)pIterator.GetNext();
		}
	}

	public override void RenderParticles( CParticleRenderIterator pIterator )
	{
		SimpleParticle pParticle = (SimpleParticle)pIterator.GetFirst();
		while ( pParticle != null )
		{
			//Render
			ParticleUtil.TransformParticle( CParticleMgr.ParticleMgr(), pParticle.m_Pos, out Vector tPos );
			float sortKey = (int)tPos.Z;

			//Render it
			ParticleUtil.RenderParticle_ColorSizeAngle(
				pIterator.GetParticleDraw(),
				tPos,
				UpdateColor( pParticle ),
				UpdateAlpha( pParticle ) * ParticleUtil.GetAlphaDistanceFade( tPos, m_flNearClipMin, m_flNearClipMax ),
				UpdateScale( pParticle ),
				pParticle.m_flRoll
			);

			pParticle = (SimpleParticle)pIterator.GetNext( sortKey );
		}
	}
}
