using System;
using System.Collections.Generic;
using Wire.Gmod;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// view_beams.cpp (CViewRenderBeams, Beam_t, Noise, SineNoise, ComputeBeamEntPosition) and the client half of beam_shared.cpp (C_Beam::DrawModel) of the
// Source SDK 2013 (src/game/client). The drawing itself is beamdraw.cpp, see BeamDraw.cs.
// GAP: ClientLeafSystem()->AddRenderable( pBeam, RENDER_GROUP_TRANSLUCENT_ENTITY ) / RenderableChanged / RemoveRenderable: no leaf system, the renderer
// does not call Beam_t::DrawModel; ViewBeams.DrawAll (called by ClientEffects.Frame after the frame's mesh reset) draws every active beam, which is what the
// leaf system's translucent pass does.
// GAP: the overloads that take entity indexes ( cl_entitylist->GetEnt( BEAMENT_ENTITY( startEnt ) ) ) are not translated, there is no client entity list;
// the BeamInfo_t forms are, and the ones that take points.
// GAP: ComputeBeamEntPosition: pEnt->GetAttachment (studio attachments) and the hitbox path (modelinfo->GetStudiomodel, HitboxToWorldTransforms) are not
// available, GetAttachment answers false and the code falls to the end of the function exactly as it does for a model without that attachment.
// GAP: pEnt->GetModel() == NULL (CreateBeamEnts / CreateBeamEntPoint / CreateBeamRing): every entity has a model here.
// GAP: debugoverlay->ScreenPosition (CViewRenderBeams::DrawBeamFollow): BeamDraw.ScreenTransform stands for it (the same direction in the x/y plane,
// the y axis is not flipped), the ribbon's two edges can be swapped.
// GAP: PixelVisibility_FractionVisible( params, pbeam->m_queryHandleHalo ) (c_pixel_visibility.cpp, occlusion queries): the fraction is 1.
// GAP: engine->IsBoxVisible / engine->CullBox: always visible, CullBeam answers 1.
// GAP: g_bRenderingScreenshot / r_drawviewmodel / C_BaseViewModel (Beam_t::DrawModel), CurrentViewID() == VIEW_REFLECTION (DrawBeam( C_Beam* )): no
// viewmodel, no reflection views. CurrentViewAngles() (DrawLaser) is the view basis built from the forward vector, see ViewBeams.CurrentViewForward.
// GAP: C_Beam::ShouldDraw ( m_nMinDXLevel ), IgnoresZBuffer (the particle shader of the client glue is depth tested), C_Beam::ComputeBounds.
// GAP: PORTAL code paths (#ifdef PORTAL): not compiled in the SDK 2013 mod either.

/// <summary>CUniformRandomStream of vstdlib: RandomFloat( min, max ) with SetSeed( seed ).</summary>
public class CUniformRandomStream
{
	Random m_Random = new( 0 );

	public void SetSeed( int iSeed ) => m_Random = new Random( iSeed );

	public float RandomFloat( float flMinVal = 0.0f, float flMaxVal = 1.0f ) => flMinVal + (float)m_Random.NextDouble() * (flMaxVal - flMinVal);
}

/// <summary>gpGlobals of the client for the beams.</summary>
public static class ViewBeams
{
	public static float curtime => GmodWorld.Current != null ? (float)GmodWorld.Current.CurTime : 0.0f;
	public static float frametime => ClientEffects.FrameTime;

	/// <summary>r_DrawBeams: 0=Off, 1=Normal, 2=Wireframe</summary>
	public static readonly SrcConVar r_DrawBeams = new( "r_DrawBeams", "1" );

	/// <summary>`beams` (IViewRenderBeams *) = &s_ViewRenderBeams</summary>
	public static readonly CViewRenderBeams s_ViewRenderBeams = new();

	public static Vector V( Vec3 v ) => new( (float)v.X, (float)v.Y, (float)v.Z );

	/// <summary>The renderer's translucent pass for the beams: temp entity beams ( UpdateTempEntBeams ), then every active Beam_t and every C_Beam.</summary>
	public static void DrawAll()
	{
		s_ViewRenderBeams.UpdateTempEntBeams();
		s_ViewRenderBeams.DrawActiveBeams();
		foreach ( var b in C_Beam.s_Beams.ToArray() )
			b.DrawModel( 0 );
	}
}

public class Beam_t
{
	public Beam_t()
	{
		Reset();
	}

	public Vector m_Mins;
	public Vector m_Maxs;
	public bool m_queryHandleHalo;	// pixelvis_handle_t *: GAP, see the header
	public float m_haloProxySize;

	// Data is below.

	// Next beam in list
	public Beam_t? next;

	// Type of beam
	public int type;
	public int flags;

	// Control points for the beam
	public int numAttachments;
	public Vector[] attachment = new Vector[BeamDraw.MAX_BEAM_ENTS];
	public Vector delta;

	// 0 .. 1 over lifetime of beam
	public float t;
	public float freq;

	// Time when beam should die
	public float die;
	public float width;
	public float endWidth;
	public float fadeLength;
	public float amplitude;
	public float life;

	// Color
	public float r, g, b;
	public float brightness;

	// Speed
	public float speed;

	// Animation
	public float frameRate;
	public float frame;
	public int segments;

	// Attachment entities for the beam
	public CBaseEntity?[] entity = new CBaseEntity?[BeamDraw.MAX_BEAM_ENTS];
	public int[] attachmentIndex = new int[BeamDraw.MAX_BEAM_ENTS];

	// Model info
	public int modelIndex;
	public int haloIndex;

	public float haloScale;
	public int frameCount;

	public float[] rgNoise = new float[BeamDraw.NOISE_DIVISIONS + 1];

	// Popcorn trail for beam follows to use
	public BeamTrail_t? trail;

	// for TE_BEAMRINGPOINT
	public float start_radius;
	public float end_radius;

	// for FBEAM_ONLYNOISEONCE
	public bool m_bCalculatedNoise;

	public float m_flHDRColorScale;

	public void Reset()
	{
		m_Mins = Vector.Zero;
		m_Maxs = Vector.Zero;
		type = 0;
		flags = 0;
		trail = null;
		m_bCalculatedNoise = false;
		m_queryHandleHalo = false;
		m_flHDRColorScale = 1.0f;
	}

	//-----------------------------------------------------------------------------
	// Methods of IClientRenderable
	//-----------------------------------------------------------------------------
	public Vector GetRenderOrigin()
	{
		if ( (type == BeamDraw.TE_BEAMRING) || (type == BeamDraw.TE_BEAMRINGPOINT) )
		{
			return attachment[0] + 0.5f * delta;
		}
		return attachment[0];
	}

	public void GetRenderBounds( out Vector mins, out Vector maxs )
	{
		mins = m_Mins;
		maxs = m_Maxs;
	}

	//-----------------------------------------------------------------------------
	// Compute the bounds of the beam
	//-----------------------------------------------------------------------------
	public void ComputeBounds()
	{
		switch ( type )
		{
		case BeamDraw.TE_BEAMSPLINE:
			{
				Vector attachmentDelta;
				m_Mins = Vector.Zero;
				m_Maxs = Vector.Zero;
				for ( int i = 1; i < numAttachments; i++ )
				{
					attachmentDelta = attachment[i] - attachment[0];
					m_Mins = Vector.Min( m_Mins, attachmentDelta );
					m_Maxs = Vector.Max( m_Maxs, attachmentDelta );
				}
			}
			break;

		case BeamDraw.TE_BEAMDISK:
		case BeamDraw.TE_BEAMCYLINDER:
			{
				int radius = (int)delta.Z;
				m_Mins = new Vector( -radius, -radius, -radius );
				m_Maxs = new Vector( radius, radius, radius );
			}
			break;

		case BeamDraw.TE_BEAMRING:
		case BeamDraw.TE_BEAMRINGPOINT:
			{
				int radius = (int)(delta.Length() * 0.5f);
				m_Mins = new Vector( -radius, -radius, -radius );
				m_Maxs = new Vector( radius, radius, radius );
			}
			break;

		case BeamDraw.TE_BEAMPOINTS:
		default:
			{
				var mins = m_Mins;
				var maxs = m_Maxs;
				for ( int i = 0; i < 3; ++i )
				{
					if ( Comp( delta, i ) > 0.0f )
					{
						mins = Set( mins, i, 0.0f );
						maxs = Set( maxs, i, Comp( delta, i ) );
					}
					else
					{
						mins = Set( mins, i, Comp( delta, i ) );
						maxs = Set( maxs, i, 0.0f );
					}
				}
				m_Mins = mins;
				m_Maxs = maxs;
			}
			break;
		}

		// Deal with beam follow...
		Vector org = GetRenderOrigin();
		Vector followDelta;
		BeamTrail_t? pFollow = trail;
		while ( pFollow != null )
		{
			followDelta = pFollow.org - org;
			m_Mins = Vector.Min( m_Mins, followDelta );
			m_Maxs = Vector.Max( m_Maxs, followDelta );
			pFollow = pFollow.next;
		}
	}

	static float Comp( Vector v, int i ) => i == 0 ? v.X : i == 1 ? v.Y : v.Z;
	static Vector Set( Vector v, int i, float f ) => i == 0 ? new Vector( f, v.Y, v.Z ) : i == 1 ? new Vector( v.X, f, v.Z ) : new Vector( v.X, v.Y, f );

	public bool ShouldDraw() => true;

	public bool IsTransparent() => true;

	public int GetFxBlend() => 255;

	//-----------------------------------------------------------------------------
	// Draws the beam
	//-----------------------------------------------------------------------------
	public int DrawModel( int ignored )
	{
		// GAP: if ( g_bRenderingScreenshot || !r_drawviewmodel.GetBool() ) { for entity[i]: dynamic_cast<C_BaseViewModel *>: return 0; }, see the header
		ViewBeams.s_ViewRenderBeams.DrawBeam( this );
		return 0;
	}
}

public class CViewRenderBeams
{
	const int DEFAULT_PARTICLES = 2048, MIN_PARTICLES = 512, BEAM_FREELIST_MAX = 32;

	Beam_t? m_pActiveBeams;
	Beam_t? m_pFreeBeams;
	int m_nBeamFreeListLength;
	BeamTrail_t[]? m_pBeamTrails;
	BeamTrail_t? m_pActiveTrails;
	BeamTrail_t? m_pFreeTrails;
	int m_nNumBeamTrails;

	static readonly CUniformRandomStream beamRandom = new();

	public CViewRenderBeams()
	{
		m_pBeamTrails = null;
		m_pFreeBeams = null;
		m_pActiveBeams = null;
		m_nBeamFreeListLength = 0;
	}

	public IEnumerable<Beam_t> ActiveBeams()
	{
		for ( var b = m_pActiveBeams; b != null; b = b.next )
			yield return b;
	}

	/// <summary>The renderer's translucent pass for the active temp entity beams: Beam_t::DrawModel of each.</summary>
	public void DrawActiveBeams()
	{
		foreach ( var b in new List<Beam_t>( ActiveBeams() ) )
			b.DrawModel( 0 );
	}

	//-----------------------------------------------------------------------------
	// Noise: recursive midpoint displacement of the noise waveform
	//-----------------------------------------------------------------------------
	static void Noise( float[] noise, int offset, int divs, float scale )
	{
		int div2;

		div2 = divs >> 1;

		if ( divs < 2 )
			return;

		// Midpoint displacement
		noise[offset + div2] = (noise[offset + 0] + noise[offset + divs]) * 0.5f + scale * beamRandom.RandomFloat( -1, 1 );
		if ( div2 > 1 )
		{
			Noise( noise, offset + div2, div2, scale * 0.5f );
			Noise( noise, offset, div2, scale * 0.5f );
		}
	}

	/// <summary>The Noise( float *noise, int divs, float scale ) of the function pointer DrawRing takes.</summary>
	static void NoiseFn( float[] noise, int divs, float scale ) => Noise( noise, 0, divs, scale );

	static void SineNoise( float[] noise, int divs )
	{
		int i;
		float freq;
		float step = (float)Math.PI / (float)divs;

		freq = 0;
		for ( i = 0; i < divs; i++ )
		{
			noise[i] = MathF.Sin( freq );
			freq += step;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Gets the position of the beam end on an entity
	//-----------------------------------------------------------------------------
	static bool ComputeBeamEntPosition( CBaseEntity? pEnt, int nAttachment, bool bInterpretAttachmentIndexAsHitboxIndex, out Vector pt )
	{
		pt = default;
		if ( pEnt == null )
			return false;

		if ( !bInterpretAttachmentIndexAsHitboxIndex )
		{
			// QAngle angles; if ( pEnt->GetAttachment( nAttachment, pt, angles ) ) return true;   GAP, see the header
		}
		else
		{
			// the hitbox path (modelinfo->GetStudiomodel / HitboxToWorldTransforms / CalcClosestPointOnAABB): GAP, see the header
		}

		// Fall back to the origin
		if ( pEnt.IsPlayer() )
		{
			pt = ViewBeams.V( pEnt.WorldSpaceCenter() );
		}
		else
		{
			pt = ViewBeams.V( pEnt.GetAbsOrigin() );	// VectorCopy( pEnt->GetRenderOrigin(), pt );
		}
		return true;
	}

	//-----------------------------------------------------------------------------
	// Init / Shutdown / Clear
	//-----------------------------------------------------------------------------
	public void InitBeams()
	{
		m_nNumBeamTrails = DEFAULT_PARTICLES;	// CommandLine()->ParmValue("-particles"): no command line
		m_pBeamTrails = new BeamTrail_t[m_nNumBeamTrails];
		for ( int i = 0; i < m_nNumBeamTrails; i++ ) m_pBeamTrails[i] = new BeamTrail_t();

		ClearBeams();
	}

	public void ClearBeams()
	{
		Beam_t? next = null;
		for ( ; m_pActiveBeams != null; m_pActiveBeams = next )
		{
			next = m_pActiveBeams.next;
		}

		for ( ; m_pFreeBeams != null; m_pFreeBeams = next )
		{
			next = m_pFreeBeams.next;
		}
		m_nBeamFreeListLength = 0;

		if ( m_nNumBeamTrails != 0 && m_pBeamTrails != null )
		{
			m_pFreeTrails = m_pBeamTrails[0];
			m_pActiveTrails = null;

			for ( int i = 0; i < m_nNumBeamTrails - 1; i++ )
			{
				m_pBeamTrails[i].next = m_pBeamTrails[i + 1];
			}
			m_pBeamTrails[m_nNumBeamTrails - 1].next = null;
		}
	}

	public void ShutdownBeams()
	{
		if ( m_pBeamTrails != null )
		{
			m_pActiveTrails = null;
			m_pBeamTrails = null;
			m_pFreeTrails = null;
			m_nNumBeamTrails = 0;
		}
	}

	//-----------------------------------------------------------------------------
	// Allocate / free a beam
	//-----------------------------------------------------------------------------
	Beam_t BeamAlloc( bool bRenderable )
	{
		if ( m_pBeamTrails == null ) InitBeams();	// the engine calls InitBeams at level init

		Beam_t pBeam;
		if ( m_pFreeBeams != null )
		{
			pBeam = m_pFreeBeams;
			m_pFreeBeams = pBeam.next;
			m_nBeamFreeListLength--;
		}
		else
		{
			pBeam = new Beam_t();
		}

		pBeam.next = m_pActiveBeams;
		m_pActiveBeams = pBeam;

		// ClientLeafSystem()->AddRenderable( pBeam, RENDER_GROUP_TRANSLUCENT_ENTITY ) / m_hRenderHandle = INVALID_CLIENT_RENDER_HANDLE: GAP, see the header
		return pBeam;
	}

	void BeamFree( Beam_t pBeam )
	{
		// Free particles that have died off.
		FreeDeadTrails( ref pBeam.trail );

		// ClientLeafSystem()->RemoveRenderable( pBeam->m_hRenderHandle ): GAP, see the header

		// Clear us out
		pBeam.Reset();

		// Now link into free list;
		if ( m_nBeamFreeListLength < BEAM_FREELIST_MAX )
		{
			m_nBeamFreeListLength++;
			pBeam.next = m_pFreeBeams;
			m_pFreeBeams = pBeam;
		}
	}

	public void FreeBeam( Beam_t pBeam ) => BeamFree( pBeam );

	//-----------------------------------------------------------------------------
	// Purpose: Iterates through active list and kills beams associated with deadEntity
	//-----------------------------------------------------------------------------
	public void KillDeadBeams( CBaseEntity pDeadEntity )
	{
		Beam_t? pbeam;
		Beam_t? pnewlist;
		Beam_t? pnext;
		BeamTrail_t? pHead;  // Build a new list to replace m_pActiveBeams.

		pbeam = m_pActiveBeams;  // Old list.
		pnewlist = null;           // New list.

		while ( pbeam != null )
		{
			pnext = pbeam.next;
			if ( pbeam.entity[0] != pDeadEntity )   // Link into new list.
			{
				pbeam.next = pnewlist;
				pnewlist = pbeam;

				pbeam = pnext;
				continue;
			}

			pbeam.flags &= ~(FBEAM.STARTENTITY | FBEAM.ENDENTITY);
			if ( pbeam.type != BeamDraw.TE_BEAMFOLLOW )
			{
				// Die Die Die!
				pbeam.die = ViewBeams.curtime - 0.1f;

				// Kill off trail
				pHead = pbeam.trail;
				while ( pHead != null )
				{
					pHead.die = ViewBeams.curtime - 0.1f;
					pHead = pHead.next;
				}

				// Free the beam
				BeamFree( pbeam );
			}
			else
			{
				// Stay active
				pbeam.next = pnewlist;
				pnewlist = pbeam;
			}
			pbeam = pnext;
		}

		// We now have a new list, reset the active list.
		m_pActiveBeams = pnewlist;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Sets up beam data from a BeamInfo_t
	//-----------------------------------------------------------------------------
	public void SetupBeam( Beam_t pBeam, BeamInfo_t beamInfo )
	{
		string? pSprite = modelinfo.GetModel( beamInfo.m_nModelIndex );
		if ( pSprite == null )
			return;

		pBeam.type = (beamInfo.m_nType < 0) ? BeamDraw.TE_BEAMPOINTS : beamInfo.m_nType;
		pBeam.modelIndex = beamInfo.m_nModelIndex;
		pBeam.haloIndex = beamInfo.m_nHaloIndex;
		pBeam.haloScale = beamInfo.m_flHaloScale;
		pBeam.frame = 0;
		pBeam.frameRate = 0;
		pBeam.frameCount = modelinfo.GetModelFrameCount( pSprite );
		pBeam.freq = ViewBeams.curtime * beamInfo.m_flSpeed;
		pBeam.die = ViewBeams.curtime + beamInfo.m_flLife;
		pBeam.width = beamInfo.m_flWidth;
		pBeam.endWidth = beamInfo.m_flEndWidth;
		pBeam.fadeLength = beamInfo.m_flFadeLength;
		pBeam.amplitude = beamInfo.m_flAmplitude;
		pBeam.brightness = beamInfo.m_flBrightness;
		pBeam.speed = beamInfo.m_flSpeed;
		pBeam.life = beamInfo.m_flLife;
		pBeam.flags = 0;

		pBeam.attachment[0] = beamInfo.m_vecStart;
		pBeam.attachment[1] = beamInfo.m_vecEnd;
		pBeam.delta = beamInfo.m_vecEnd - beamInfo.m_vecStart;

		if ( beamInfo.m_nSegments == -1 )
		{
			if ( pBeam.amplitude >= 0.50 )
			{
				pBeam.segments = (int)(pBeam.delta.Length() * 0.25 + 3); // one per 4 pixels
			}
			else
			{
				pBeam.segments = (int)(pBeam.delta.Length() * 0.075 + 3); // one per 16 pixels
			}
		}
		else
		{
			pBeam.segments = beamInfo.m_nSegments;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Sets the attributes of a beam from a BeamInfo_t
	//-----------------------------------------------------------------------------
	public void SetBeamAttributes( Beam_t pBeam, BeamInfo_t beamInfo )
	{
		pBeam.frame = (float)beamInfo.m_nStartFrame;
		pBeam.frameRate = beamInfo.m_flFrameRate;
		pBeam.flags |= beamInfo.m_nFlags;

		pBeam.r = beamInfo.m_flRed;
		pBeam.g = beamInfo.m_flGreen;
		pBeam.b = beamInfo.m_flBlue;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Cull beam against the view
	//-----------------------------------------------------------------------------
	int CullBeam( Vector start, Vector end, int pvsOnly )
	{
		Vector mins, maxs;
		var mn = new float[3];
		var mx = new float[3];
		float[] s = { start.X, start.Y, start.Z };
		float[] e = { end.X, end.Y, end.Z };

		for ( int i = 0; i < 3; i++ )
		{
			if ( s[i] < e[i] )
			{
				mn[i] = s[i];
				mx[i] = e[i];
			}
			else
			{
				mn[i] = e[i];
				mx[i] = s[i];
			}

			// Don't let it be zero sized
			if ( mn[i] == mx[i] )
			{
				mx[i] += 1;
			}
		}
		mins = new Vector( mn[0], mn[1], mn[2] );
		maxs = new Vector( mx[0], mx[1], mx[2] );

		// GAP: if ( engine->IsBoxVisible( mins, maxs ) ) { if ( pvsOnly || !engine->CullBox( mins, maxs ) ) return 1; } return 0;
		return 1;
	}

	Beam_t? CreateGenericBeam( BeamInfo_t beamInfo )
	{
		// Don't create beams we can't draw
		// (#if 0 BeamCreationAllowed in the SDK)

		// Allocate a beam
		Beam_t pBeam = BeamAlloc( beamInfo.m_bRenderable );
		if ( pBeam == null )
			return null;

		// In case we fail.
		pBeam.die = ViewBeams.curtime;

		// Need a valid model.
		if ( beamInfo.m_nModelIndex < 0 )
			return null;

		// Set it up
		SetupBeam( pBeam, beamInfo );

		return pBeam;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Creates a beam between two entities
	//-----------------------------------------------------------------------------
	public Beam_t? CreateBeamEnts( BeamInfo_t beamInfo )
	{
		// Don't start temporary beams out of the PVS
		if ( beamInfo.m_flLife != 0 && (beamInfo.m_pStartEnt == null || beamInfo.m_pEndEnt == null) )	// pEnt->GetModel() == NULL: GAP, see the header
		{
			return null;
		}

		beamInfo.m_vecStart = Vector.Zero;
		beamInfo.m_vecEnd = Vector.Zero;
		Beam_t? pBeam = CreateGenericBeam( beamInfo );
		if ( pBeam == null )
			return null;

		pBeam.type = (beamInfo.m_nType < 0) ? BeamDraw.TE_BEAMPOINTS : beamInfo.m_nType;
		pBeam.flags = FBEAM.STARTENTITY | FBEAM.ENDENTITY;

		pBeam.entity[0] = beamInfo.m_pStartEnt;
		pBeam.attachmentIndex[0] = beamInfo.m_nStartAttachment;
		pBeam.entity[1] = beamInfo.m_pEndEnt;
		pBeam.attachmentIndex[1] = beamInfo.m_nEndAttachment;

		// Set beam attributes
		SetBeamAttributes( pBeam, beamInfo );
		if ( beamInfo.m_flLife == 0 )
		{
			pBeam.flags |= FBEAM.FOREVER;
		}

		UpdateBeam( pBeam, 0 );
		return pBeam;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Creates a beam between an entity and a point
	//-----------------------------------------------------------------------------
	public Beam_t? CreateBeamEntPoint( BeamInfo_t beamInfo )
	{
		// Don't start temporary beams out of the PVS
		// ( pEnt->GetModel() == NULL: GAP, see the header )

		// Model index.
		if ( (beamInfo.m_pszModelName != null) && (beamInfo.m_nModelIndex == -1) )
		{
			beamInfo.m_nModelIndex = ModelStringTable.Precache( beamInfo.m_pszModelName );	// modelinfo->GetModelIndex( name )
		}

		// Halo index.
		if ( (beamInfo.m_pszHaloName != null) && (beamInfo.m_nHaloIndex == -1) )
		{
			beamInfo.m_nHaloIndex = ModelStringTable.Precache( beamInfo.m_pszHaloName );
		}

		// Create the new beam.
		Beam_t? pBeam = CreateGenericBeam( beamInfo );
		if ( pBeam == null )
			return null;

		pBeam.type = BeamDraw.TE_BEAMPOINTS;
		pBeam.flags = 0;

		if ( beamInfo.m_pStartEnt != null )
		{
			pBeam.flags |= FBEAM.STARTENTITY;
			pBeam.entity[0] = beamInfo.m_pStartEnt;
			pBeam.attachmentIndex[0] = beamInfo.m_nStartAttachment;
			beamInfo.m_vecStart = Vector.Zero;
		}
		if ( beamInfo.m_pEndEnt != null )
		{
			pBeam.flags |= FBEAM.ENDENTITY;
			pBeam.entity[1] = beamInfo.m_pEndEnt;
			pBeam.attachmentIndex[1] = beamInfo.m_nEndAttachment;
			beamInfo.m_vecEnd = Vector.Zero;
		}

		SetBeamAttributes( pBeam, beamInfo );
		if ( beamInfo.m_flLife == 0 )
		{
			pBeam.flags |= FBEAM.FOREVER;
		}

		UpdateBeam( pBeam, 0 );
		return pBeam;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Creates a beam between two points
	//-----------------------------------------------------------------------------
	public void CreateBeamPoints( Vector start, Vector end, int modelIndex, int haloIndex, float haloScale, float life, float width,
		float endWidth, float fadeLength, float amplitude, float brightness, float speed, int startFrame,
		float framerate, float r, float g, float b )
	{
		BeamInfo_t beamInfo = new();

		beamInfo.m_vecStart = start;
		beamInfo.m_vecEnd = end;
		beamInfo.m_nModelIndex = modelIndex;
		beamInfo.m_nHaloIndex = haloIndex;
		beamInfo.m_flHaloScale = haloScale;
		beamInfo.m_flLife = life;
		beamInfo.m_flWidth = width;
		beamInfo.m_flEndWidth = endWidth;
		beamInfo.m_flFadeLength = fadeLength;
		beamInfo.m_flAmplitude = amplitude;
		beamInfo.m_flBrightness = brightness;
		beamInfo.m_flSpeed = speed;
		beamInfo.m_nStartFrame = startFrame;
		beamInfo.m_flFrameRate = framerate;
		beamInfo.m_flRed = r;
		beamInfo.m_flGreen = g;
		beamInfo.m_flBlue = b;

		CreateBeamPoints( beamInfo );
	}

	public Beam_t? CreateBeamPoints( BeamInfo_t beamInfo )
	{
		// Don't start temporary beams out of the PVS
		if ( beamInfo.m_flLife != 0 && CullBeam( beamInfo.m_vecStart, beamInfo.m_vecEnd, 1 ) == 0 )
			return null;

		// Model index.
		if ( (beamInfo.m_pszModelName != null) && (beamInfo.m_nModelIndex == -1) )
		{
			beamInfo.m_nModelIndex = ModelStringTable.Precache( beamInfo.m_pszModelName );
		}

		// Halo index
		if ( (beamInfo.m_pszHaloName != null) && (beamInfo.m_nHaloIndex == -1) )
		{
			beamInfo.m_nHaloIndex = ModelStringTable.Precache( beamInfo.m_pszHaloName );
		}

		// Create the new beam.
		Beam_t? pBeam = CreateGenericBeam( beamInfo );
		if ( pBeam == null )
			return null;

		// Set beam initial state.
		SetBeamAttributes( pBeam, beamInfo );
		if ( beamInfo.m_flLife == 0 )
		{
			pBeam.flags |= FBEAM.FOREVER;
		}

		return pBeam;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Creates a circle of beam points
	//-----------------------------------------------------------------------------
	public void CreateBeamCirclePoints( int type, Vector start, Vector end, int modelIndex, int haloIndex, float haloScale, float life, float width,
		float endWidth, float fadeLength, float amplitude, float brightness, float speed, int startFrame,
		float framerate, float r, float g, float b )
	{
		BeamInfo_t beamInfo = new();

		beamInfo.m_nType = type;
		beamInfo.m_vecStart = start;
		beamInfo.m_vecEnd = end;
		beamInfo.m_nModelIndex = modelIndex;
		beamInfo.m_nHaloIndex = haloIndex;
		beamInfo.m_flHaloScale = haloScale;
		beamInfo.m_flLife = life;
		beamInfo.m_flWidth = width;
		beamInfo.m_flEndWidth = endWidth;
		beamInfo.m_flFadeLength = fadeLength;
		beamInfo.m_flAmplitude = amplitude;
		beamInfo.m_flBrightness = brightness;
		beamInfo.m_flSpeed = speed;
		beamInfo.m_nStartFrame = startFrame;
		beamInfo.m_flFrameRate = framerate;
		beamInfo.m_flRed = r;
		beamInfo.m_flGreen = g;
		beamInfo.m_flBlue = b;

		CreateBeamCirclePoints( beamInfo );
	}

	public Beam_t? CreateBeamCirclePoints( BeamInfo_t beamInfo )
	{
		Beam_t? pBeam = CreateGenericBeam( beamInfo );
		if ( pBeam == null )
			return null;

		pBeam.type = beamInfo.m_nType;
		SetBeamAttributes( pBeam, beamInfo );
		if ( beamInfo.m_flLife == 0 )
		{
			pBeam.flags |= FBEAM.FOREVER;
		}

		return pBeam;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Creates a follow beam (trail behind an entity)
	//-----------------------------------------------------------------------------
	public Beam_t? CreateBeamFollow( BeamInfo_t beamInfo )
	{
		beamInfo.m_vecStart = Vector.Zero;
		beamInfo.m_vecEnd = Vector.Zero;
		beamInfo.m_flSpeed = 1.0f;
		Beam_t? pBeam = CreateGenericBeam( beamInfo );
		if ( pBeam == null )
			return null;

		pBeam.type = BeamDraw.TE_BEAMFOLLOW;
		pBeam.flags = FBEAM.STARTENTITY;

		pBeam.entity[0] = beamInfo.m_pStartEnt;
		pBeam.attachmentIndex[0] = beamInfo.m_nStartAttachment;

		beamInfo.m_flFrameRate = 1.0f;
		beamInfo.m_nStartFrame = 0;
		SetBeamAttributes( pBeam, beamInfo );

		UpdateBeam( pBeam, 0 );
		return pBeam;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Creates a ring that grows from a point
	//-----------------------------------------------------------------------------
	public void CreateBeamRingPoint( Vector center, float start_radius, float end_radius,
		int modelIndex, int haloIndex, float haloScale, float life, float width, float endWidth,
		float fadeLength, float amplitude, float brightness, float speed, int startFrame, float framerate,
		float r, float g, float b, int nFlags )
	{
		BeamInfo_t beamInfo = new();

		beamInfo.m_nModelIndex = modelIndex;
		beamInfo.m_nHaloIndex = haloIndex;
		beamInfo.m_flHaloScale = haloScale;
		beamInfo.m_flLife = life;
		beamInfo.m_flWidth = width;
		beamInfo.m_flEndWidth = endWidth;
		beamInfo.m_flFadeLength = fadeLength;
		beamInfo.m_flAmplitude = amplitude;
		beamInfo.m_flBrightness = brightness;
		beamInfo.m_flSpeed = speed;
		beamInfo.m_nStartFrame = startFrame;
		beamInfo.m_flFrameRate = framerate;
		beamInfo.m_flRed = r;
		beamInfo.m_flGreen = g;
		beamInfo.m_flBlue = b;
		beamInfo.m_vecCenter = center;
		beamInfo.m_flStartRadius = start_radius;
		beamInfo.m_flEndRadius = end_radius;
		beamInfo.m_nFlags = nFlags;

		CreateBeamRingPoint( beamInfo );
	}

	public Beam_t? CreateBeamRingPoint( BeamInfo_t beamInfo )
	{
		Vector endpos = beamInfo.m_vecCenter;
		beamInfo.m_vecStart = beamInfo.m_vecCenter;
		beamInfo.m_vecEnd = beamInfo.m_vecCenter;

		Beam_t? pBeam = CreateGenericBeam( beamInfo );
		if ( pBeam == null )
			return null;

		pBeam.type = BeamDraw.TE_BEAMRINGPOINT;
		pBeam.start_radius = beamInfo.m_flStartRadius;
		pBeam.end_radius = beamInfo.m_flEndRadius;
		pBeam.attachment[2] = beamInfo.m_vecCenter;

		SetBeamAttributes( pBeam, beamInfo );
		if ( beamInfo.m_flLife == 0 )
		{
			pBeam.flags |= FBEAM.FOREVER;
		}

		return pBeam;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Creates a ring between two entities
	//-----------------------------------------------------------------------------
	public Beam_t? CreateBeamRing( BeamInfo_t beamInfo )
	{
		// Don't start temporary beams out of the PVS
		if ( beamInfo.m_flLife != 0 && (beamInfo.m_pStartEnt == null || beamInfo.m_pEndEnt == null) )	// GetModel() == NULL: GAP, see the header
		{
			return null;
		}

		beamInfo.m_vecStart = Vector.Zero;
		beamInfo.m_vecEnd = Vector.Zero;
		Beam_t? pBeam = CreateGenericBeam( beamInfo );
		if ( pBeam == null )
			return null;

		pBeam.type = BeamDraw.TE_BEAMRING;
		// set entities
		pBeam.flags = FBEAM.STARTENTITY | FBEAM.ENDENTITY;
		pBeam.entity[0] = beamInfo.m_pStartEnt;
		pBeam.attachmentIndex[0] = beamInfo.m_nStartAttachment;
		pBeam.entity[1] = beamInfo.m_pEndEnt;
		pBeam.attachmentIndex[1] = beamInfo.m_nEndAttachment;

		SetBeamAttributes( pBeam, beamInfo );
		if ( beamInfo.m_flLife == 0 )
		{
			pBeam.flags |= FBEAM.FOREVER;
		}

		UpdateBeam( pBeam, 0 );
		return pBeam;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Free the trail particles that have died
	//-----------------------------------------------------------------------------
	void FreeDeadTrails( ref BeamTrail_t? trail )
	{
		BeamTrail_t? kill;
		BeamTrail_t? p;

		// kill all the ones hanging direcly off the base pointer
		for ( ; ; )
		{
			kill = trail;
			if ( kill != null && kill.die < ViewBeams.curtime )
			{
				trail = kill.next;
				kill.next = m_pFreeTrails;
				m_pFreeTrails = kill;
				continue;
			}
			break;
		}

		// kill off all the others
		for ( p = trail; p != null; p = p.next )
		{
			for ( ; ; )
			{
				kill = p.next;
				if ( kill != null && kill.die < ViewBeams.curtime )
				{
					p.next = kill.next;
					kill.next = m_pFreeTrails;
					m_pFreeTrails = kill;
					continue;
				}
				break;
			}
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Update beam (noise, endpoints, t)
	//-----------------------------------------------------------------------------
	void UpdateBeam( Beam_t pbeam, float frametime )
	{
		if ( pbeam.modelIndex < 0 )
		{
			pbeam.die = ViewBeams.curtime;
			return;
		}

		// If FBEAM_ONLYNOISEONCE is set, we don't want to move once we've first calculated noise
		if ( frametime == 0.0f )
		{
			beamRandom.SetSeed( (int)ViewBeams.curtime );
		}

		// Update beam
		if ( (pbeam.flags & FBEAM.ONLYNOISEONCE) == 0 )
		{
			pbeam.freq += frametime;
		}
		else
		{
			pbeam.freq += frametime * beamRandom.RandomFloat( 1, 2 );
		}

		// OPTIMIZE: Do this every frame?
		// UNDONE: Do this differentially somehow?
		// Generate fractal noise
		pbeam.rgNoise[0] = 0;
		pbeam.rgNoise[BeamDraw.NOISE_DIVISIONS] = 0;
		if ( pbeam.amplitude != 0 )
		{
			if ( (pbeam.flags & FBEAM.ONLYNOISEONCE) == 0 || !pbeam.m_bCalculatedNoise )
			{
				if ( (pbeam.flags & FBEAM.SINENOISE) != 0 )
				{
					SineNoise( pbeam.rgNoise, BeamDraw.NOISE_DIVISIONS );
				}
				else
				{
					Noise( pbeam.rgNoise, 0, BeamDraw.NOISE_DIVISIONS, 1.0f );
				}
				pbeam.m_bCalculatedNoise = true;
			}
		}

		// update end points
		if ( (pbeam.flags & (FBEAM.STARTENTITY | FBEAM.ENDENTITY)) != 0 )
		{
			// Makes sure attachment[0] + attachment[1] are valid
			if ( !RecomputeBeamEndpoints( pbeam ) )
				return;

			// Compute segments from the new endpoints
			pbeam.delta = pbeam.attachment[1] - pbeam.attachment[0];
			if ( pbeam.amplitude >= 0.50 )
				pbeam.segments = (int)(pbeam.delta.Length() * 0.25 + 3); // one per 4 pixels
			else
				pbeam.segments = (int)(pbeam.delta.Length() * 0.075 + 3); // one per 16 pixels
		}

		// Get position data for spline beam types
		switch ( pbeam.type )
		{
		case BeamDraw.TE_BEAMSPLINE:
			{
				// Get position data from the attachment entities
				for ( int i = 1; i < pbeam.numAttachments; i++ )
				{
					if ( !ComputeBeamEntPosition( pbeam.entity[i], pbeam.attachmentIndex[i], (pbeam.flags & FBEAM.USE_HITBOXES) != 0, out pbeam.attachment[i] ) )
					{
						pbeam.attachment[i] = pbeam.attachment[i - 1];
					}
				}
			}
			break;

		case BeamDraw.TE_BEAMRINGPOINT:
			{
				float dr = pbeam.end_radius - pbeam.start_radius;
				if ( dr != 0.0f )
				{
					float frac = 1.0f;
					float remaining = pbeam.die - ViewBeams.curtime;
					if ( remaining < pbeam.life && pbeam.life > 0.0f )
					{
						frac = remaining / pbeam.life;
					}
					frac = MathF.Min( 1.0f, frac );
					frac = MathF.Max( 0.0f, frac );

					frac = 1.0f - frac;

					Vector endpos = pbeam.attachment[2];
					endpos.X += (pbeam.start_radius + frac * dr) / 2.0f;

					Vector startpos = pbeam.attachment[2];
					startpos.X -= (pbeam.start_radius + frac * dr) / 2.0f;

					pbeam.attachment[0] = startpos;
					pbeam.attachment[1] = endpos;

					pbeam.delta = pbeam.attachment[1] - pbeam.attachment[0];
					if ( pbeam.amplitude >= 0.50 )
						pbeam.segments = (int)(pbeam.delta.Length() * 0.25 + 3); // one per 4 pixels
					else
						pbeam.segments = (int)(pbeam.delta.Length() * 0.075 + 3); // one per 16 pixels
				}
			}
			break;

		case BeamDraw.TE_BEAMPOINTS:
			// UNDONE: Build culling volumes for other types of beams
			if ( CullBeam( pbeam.attachment[0], pbeam.attachment[1], 0 ) == 0 )
				return;
			break;
		}

		// update life cycle
		pbeam.t = pbeam.freq + (pbeam.die - ViewBeams.curtime);
		if ( pbeam.t != 0 )
		{
			pbeam.t = pbeam.freq / pbeam.t;
		}
		else
		{
			pbeam.t = 1.0f;
		}

		if ( pbeam.fadeLength == 0 )
		{
			pbeam.fadeLength = pbeam.delta.Length();
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Update the temp entity beams
	//-----------------------------------------------------------------------------
	public void UpdateTempEntBeams()
	{
		if ( m_pActiveBeams == null )
			return;

		// Get frame time
		float frametime = ViewBeams.frametime;
		if ( frametime == 0.0f )
			return;

		Beam_t? pPrev = null;
		Beam_t? pNext;
		for ( Beam_t? pBeam = m_pActiveBeams; pBeam != null; pBeam = pNext )
		{
			// Need to store the next one since we may delete this one
			pNext = pBeam.next;

			// Retire old beams
			if ( (pBeam.flags & FBEAM.FOREVER) == 0 && pBeam.die <= ViewBeams.curtime )
			{
				// Reset links
				if ( pPrev != null )
				{
					pPrev.next = pNext;
				}
				else
				{
					m_pActiveBeams = pNext;
				}

				// Free the beam
				BeamFree( pBeam );

				pBeam = null;
				continue;
			}

			// Update beam state
			UpdateBeam( pBeam, frametime );

			// Compute bounds for the beam
			pBeam.ComputeBounds();

			// ClientLeafSystem()->RenderableChanged( pBeam->m_hRenderHandle ): GAP, see the header

			// Next beam
			pPrev = pBeam;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw the trail of a follow beam
	//-----------------------------------------------------------------------------
	void DrawBeamFollow( string? pSprite, Beam_t pbeam, int frame, int rendermode, float frametime, float[] color, float flHDRColorScale = 1.0f )
	{
		BeamTrail_t? particles;
		BeamTrail_t? pnew;
		float div;
		Vector delta;

		Vector screenLast;
		Vector screen;

		// Free dead trails
		FreeDeadTrails( ref pbeam.trail );
		particles = pbeam.trail;
		pnew = null;

		div = 0;
		delta = default;
		screenLast = default;
		screen = default;
		if ( (pbeam.flags & FBEAM.STARTENTITY) != 0 )
		{
			if ( particles != null )
			{
				delta = particles.org - pbeam.attachment[0];
				div = delta.Length();
				if ( div >= 32 && m_pFreeTrails != null )
				{
					pnew = m_pFreeTrails;
					m_pFreeTrails = pnew.next;
				}
			}
			else if ( m_pFreeTrails != null )
			{
				pnew = m_pFreeTrails;
				m_pFreeTrails = pnew.next;
				div = 0;
			}
		}

		if ( pnew != null )
		{
			pnew.org = pbeam.attachment[0];
			pnew.die = ViewBeams.curtime + pbeam.amplitude;
			pnew.vel = Vector.Zero;

			pbeam.die = ViewBeams.curtime + pbeam.amplitude;

			pnew.next = particles;
			pbeam.trail = pnew;
			particles = pnew;
		}

		if ( particles == null )
		{
			return;
		}

		if ( pnew == null && div != 0 )
		{
			// if ( debugoverlay ) { VectorCopy( pbeam->attachment[0], delta ); debugoverlay->ScreenPosition( ... ) }: GAP, see the header
			delta = pbeam.attachment[0];
			BeamDraw.ScreenTransform( pbeam.attachment[0], out screenLast );
			BeamDraw.ScreenTransform( particles.org, out screen );
		}
		else if ( particles != null && particles.next != null )
		{
			delta = particles.org;
			BeamDraw.ScreenTransform( particles.org, out screenLast );
			BeamDraw.ScreenTransform( particles.next.org, out screen );
			particles = particles.next;
		}
		else
		{
			return;
		}

		// Draw it
		BeamDraw.DrawBeamFollow( pSprite, pbeam.trail, frame, rendermode, delta, screen, screenLast,
			pbeam.die, pbeam.attachment[0], pbeam.flags, pbeam.width,
			pbeam.amplitude, pbeam.freq, color, flHDRColorScale );

		// Drift the trail particles
		particles = pbeam.trail;
		while ( particles != null )
		{
			particles.org = particles.org + frametime * particles.vel;
			particles = particles.next;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a beam with a halo at its start
	//-----------------------------------------------------------------------------
	void DrawBeamWithHalo( Beam_t pbeam, int frame, int rendermode, float[] color, float[] srcColor, string? sprite, string? halosprite, float flHDRColorScale )
	{
		// Draw the beam
		Vector beamDir = pbeam.attachment[1] - pbeam.attachment[0];
		beamDir = Vector.Normalize( beamDir );

		Vector localDir = BeamDraw.CBeamViewOrigin - pbeam.attachment[0];
		localDir = Vector.Normalize( localDir );

		float dotpr = Vector.Dot( beamDir, localDir );
		float fade;

		if ( dotpr < 0.0f )
		{
			fade = 0;
		}
		else
		{
			fade = dotpr * 2.0f;
		}

		// Find the closest point on the line to the viewer
		float distToLine;
		Vector @out;
		CalcClosestPointOnLine( BeamDraw.CBeamViewOrigin, pbeam.attachment[0], pbeam.attachment[0] + (beamDir * 2), out @out );
		distToLine = (BeamDraw.CBeamViewOrigin - @out).Length();

		float[] scaleColor = new float[3];
		float dotScale = 1.0f;
		float distThreshold = pbeam.width * 4.0f;
		if ( distToLine < distThreshold )
		{
			dotScale = CClient_Precipitation.RemapVal( distToLine, distThreshold, pbeam.width, 1.0f, 0.0f );
			dotScale = Math.Clamp( dotScale, 0.0f, 1.0f );
		}

		scaleColor[0] = color[0] * dotScale;
		scaleColor[1] = color[1] * dotScale;
		scaleColor[2] = color[2] * dotScale;

		// Draw the beam
		if ( (pbeam.flags & FBEAM.HALOBEAM) != 0 )
		{
			BeamDraw.DrawSegs( BeamDraw.NOISE_DIVISIONS, pbeam.rgNoise, sprite, frame, rendermode, pbeam.attachment[0],
				pbeam.delta, pbeam.width, pbeam.endWidth, pbeam.amplitude, pbeam.freq, pbeam.speed,
				pbeam.segments, pbeam.flags, scaleColor, pbeam.fadeLength, flHDRColorScale );
		}
		else
		{
			BeamDraw.DrawSegs( BeamDraw.NOISE_DIVISIONS, pbeam.rgNoise, sprite, frame, rendermode, pbeam.attachment[0],
				pbeam.delta, pbeam.width, pbeam.width, pbeam.amplitude, pbeam.freq, pbeam.speed,
				2, pbeam.flags, scaleColor, pbeam.fadeLength, flHDRColorScale );
		}

		// Draw the halo
		Vector vSource = pbeam.attachment[0];

		// pixelvis_queryparams_t params; params.Init( vSource, pbeam->m_haloProxySize ); PixelVisibility_FractionVisible(...): GAP, see the header
		float haloFractionVisible = 1.0f;

		if ( fade != 0 && haloFractionVisible > 0.0f )
		{
			float haloScale = CClient_Precipitation.RemapVal( distToLine, distThreshold, pbeam.width * 0.5f, 1.0f, 2.0f );
			haloScale = Math.Clamp( haloScale, 1.0f, 2.0f );
			haloScale *= pbeam.haloScale;

			float colorFade = fade * fade;
			colorFade = Math.Clamp( colorFade, 0.0f, 1.0f );

			float[] haloColor = new float[3];
			haloColor[0] = srcColor[0] * colorFade * haloFractionVisible;
			haloColor[1] = srcColor[1] * colorFade * haloFractionVisible;
			haloColor[2] = srcColor[2] * colorFade * haloFractionVisible;

			BeamDraw.BeamDrawHalo( halosprite, frame, RenderMode.kRenderGlow, vSource, haloScale, haloColor, flHDRColorScale );
		}
	}

	/// <summary>CalcClosestPointOnLine( P, vLineA, vLineB, vClosest ) of mathlib.</summary>
	static float CalcClosestPointOnLine( Vector P, Vector vLineA, Vector vLineB, out Vector vClosest )
	{
		Vector vDir = vLineB - vLineA;
		float t = Vector.Dot( P - vLineA, vDir ) / Vector.Dot( vDir, vDir );
		vClosest = vLineA + vDir * t;
		return t;
	}

	void DrawLaser( Beam_t pbeam, int frame, int rendermode, float[] color, string? sprite, string? halosprite, float flHDRColorScale = 1.0f )
	{
		float[] color2 = { color[0], color[1], color[2] };
		Vector vecForward;
		Vector beamDir = pbeam.attachment[1] - pbeam.attachment[0];
		beamDir = Vector.Normalize( beamDir );

		vecForward = BeamDraw.CBeamViewForward;	// AngleVectors( CurrentViewAngles(), &vecForward )

		// Determine the fade
		float flDot = Vector.Dot( beamDir, vecForward );
		if ( flDot > 0 )
		{
			return;
		}
		else
		{
			float flFade = MathF.Pow( flDot, 10 );

			Vector localDir = BeamDraw.CBeamViewOrigin - pbeam.attachment[0];
			flDot = Vector.Dot( beamDir, localDir );
			Vector vecProjection = flDot * beamDir;
			float flDistance = (localDir - vecProjection).Length();

			if ( flDistance > 30 )
			{
				flDistance = 1 - ((flDistance - 30) / 64);
				if ( flDistance <= 0 )
				{
					flFade = 0;
				}
				else
				{
					flFade *= MathF.Pow( flDistance, 3 );
				}
			}

			if ( flFade < (1.0f / 255.0f) )
				return;

			// Fade the beam
			color2[0] *= flFade;
			color2[1] *= flFade;
			color2[2] *= flFade;
		}

		BeamDraw.DrawSegs( BeamDraw.NOISE_DIVISIONS, pbeam.rgNoise, sprite, frame, rendermode, pbeam.attachment[0], pbeam.delta, pbeam.width, pbeam.endWidth, pbeam.amplitude, pbeam.freq, pbeam.speed, pbeam.segments, pbeam.flags, color2, pbeam.fadeLength );
	}

	void DrawTesla( Beam_t pbeam, int frame, int rendermode, float[] color, string? sprite, float flHDRColorScale = 1.0f )
	{
		BeamDraw.DrawTeslaSegs( BeamDraw.NOISE_DIVISIONS, pbeam.rgNoise, sprite, frame, rendermode, pbeam.attachment[0], pbeam.delta, pbeam.width, pbeam.endWidth, pbeam.amplitude, pbeam.freq, pbeam.speed, pbeam.segments, pbeam.flags, color, pbeam.fadeLength, flHDRColorScale );
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a beam
	//-----------------------------------------------------------------------------
	public void DrawBeam( Beam_t pbeam )
	{
		if ( ViewBeams.r_DrawBeams.GetInt() == 0 )
			return;

		// Don't draw really short beams
		if ( pbeam.delta.Length() < 0.1 )
		{
			return;
		}

		string? sprite;
		string? halosprite = null;

		if ( pbeam.modelIndex < 0 )
		{
			pbeam.die = ViewBeams.curtime;
			return;
		}

		sprite = modelinfo.GetModel( pbeam.modelIndex );
		if ( sprite == null )
		{
			return;
		}

		halosprite = modelinfo.GetModel( pbeam.haloIndex );

		int frame = (int)(pbeam.frame + ViewBeams.curtime * pbeam.frameRate) % pbeam.frameCount;
		int rendermode = (pbeam.flags & FBEAM.SOLID) != 0 ? RenderMode.kRenderNormal : RenderMode.kRenderTransAdd;

		// set color
		float[] srcColor = new float[3];
		float[] color = new float[3];
		srcColor[0] = pbeam.r;
		srcColor[1] = pbeam.g;
		srcColor[2] = pbeam.b;

		if ( (pbeam.flags & FBEAM.FADEIN) != 0 )
		{
			color[0] = srcColor[0] * pbeam.t;
			color[1] = srcColor[1] * pbeam.t;
			color[2] = srcColor[2] * pbeam.t;
		}
		else if ( (pbeam.flags & FBEAM.FADEOUT) != 0 )
		{
			color[0] = srcColor[0] * (1.0f - pbeam.t);
			color[1] = srcColor[1] * (1.0f - pbeam.t);
			color[2] = srcColor[2] * (1.0f - pbeam.t);
		}
		else
		{
			color[0] = srcColor[0];
			color[1] = srcColor[1];
			color[2] = srcColor[2];
		}
		for ( int i = 0; i < 3; i++ ) color[i] *= (float)(1 / 255.0);

		for ( int i = 0; i < 3; i++ ) srcColor[i] = color[i];
		for ( int i = 0; i < 3; i++ ) color[i] *= pbeam.brightness / 255.0f;

		switch ( pbeam.type )
		{
		case BeamDraw.TE_BEAMDISK:
			BeamDraw.DrawDisk( BeamDraw.NOISE_DIVISIONS, pbeam.rgNoise, sprite, frame, rendermode,
				pbeam.attachment[0], pbeam.delta, pbeam.width, pbeam.amplitude,
				pbeam.freq, pbeam.speed, pbeam.segments, color, pbeam.m_flHDRColorScale );
			break;

		case BeamDraw.TE_BEAMCYLINDER:
			BeamDraw.DrawCylinder( BeamDraw.NOISE_DIVISIONS, pbeam.rgNoise, sprite, frame, rendermode,
				pbeam.attachment[0], pbeam.delta, pbeam.width, pbeam.amplitude,
				pbeam.freq, pbeam.speed, pbeam.segments, color, pbeam.m_flHDRColorScale );
			break;

		case BeamDraw.TE_BEAMPOINTS:
			if ( halosprite != null )
			{
				DrawBeamWithHalo( pbeam, frame, rendermode, color, srcColor, sprite, halosprite, pbeam.m_flHDRColorScale );
			}
			else
			{
				BeamDraw.DrawSegs( BeamDraw.NOISE_DIVISIONS, pbeam.rgNoise, sprite, frame, rendermode,
					pbeam.attachment[0], pbeam.delta, pbeam.width, pbeam.endWidth,
					pbeam.amplitude, pbeam.freq, pbeam.speed, pbeam.segments,
					pbeam.flags, color, pbeam.fadeLength, pbeam.m_flHDRColorScale );
			}
			break;

		case BeamDraw.TE_BEAMFOLLOW:
			DrawBeamFollow( sprite, pbeam, frame, rendermode, ViewBeams.frametime, color, pbeam.m_flHDRColorScale );
			break;

		case BeamDraw.TE_BEAMRING:
		case BeamDraw.TE_BEAMRINGPOINT:
			BeamDraw.DrawRing( BeamDraw.NOISE_DIVISIONS, pbeam.rgNoise, NoiseFn, sprite, frame, rendermode,
				pbeam.attachment[0], pbeam.delta, pbeam.width, pbeam.amplitude,
				pbeam.freq, pbeam.speed, pbeam.segments, color, pbeam.m_flHDRColorScale );
			break;

		case BeamDraw.TE_BEAMSPLINE:
			BeamDraw.DrawSplineSegs( BeamDraw.NOISE_DIVISIONS, pbeam.rgNoise, sprite, halosprite,
				pbeam.haloScale, frame, rendermode, pbeam.numAttachments,
				pbeam.attachment, pbeam.width, pbeam.endWidth, pbeam.amplitude,
				pbeam.freq, pbeam.speed, pbeam.segments, pbeam.flags, color, pbeam.fadeLength, pbeam.m_flHDRColorScale );
			break;

		case BeamDraw.TE_BEAMLASER:
			DrawLaser( pbeam, frame, rendermode, color, sprite, halosprite, pbeam.m_flHDRColorScale );
			break;

		case BeamDraw.TE_BEAMTESLA:
			DrawTesla( pbeam, frame, rendermode, color, sprite, pbeam.m_flHDRColorScale );
			break;

		default:
			SrcLog.Warning( $"CViewRenderBeams::DrawBeam:  Unknown beam type {pbeam.type}" );
			break;
		}
	}

	public void UpdateBeamInfo( Beam_t pBeam, BeamInfo_t beamInfo )
	{
		pBeam.attachment[0] = beamInfo.m_vecStart;
		pBeam.attachment[1] = beamInfo.m_vecEnd;
		pBeam.delta = beamInfo.m_vecEnd - beamInfo.m_vecStart;

		SetBeamAttributes( pBeam, beamInfo );
	}

	//-----------------------------------------------------------------------------
	// Purpose: Recompute the endpoints of an entity beam
	//-----------------------------------------------------------------------------
	bool RecomputeBeamEndpoints( Beam_t pbeam )
	{
		if ( (pbeam.flags & FBEAM.STARTENTITY) != 0 )
		{
			if ( ComputeBeamEntPosition( pbeam.entity[0], pbeam.attachmentIndex[0], (pbeam.flags & FBEAM.USE_HITBOXES) != 0, out pbeam.attachment[0] ) )
			{
				pbeam.flags |= FBEAM.STARTVISIBLE;
			}
			else if ( (pbeam.flags & FBEAM.FOREVER) == 0 )
			{
				pbeam.flags &= ~(FBEAM.STARTENTITY);
			}
			else
			{
				// Beam is dead, don't draw (the entity is not visible)
			}

			// If we've never seen the start entity, don't draw
			if ( (pbeam.flags & FBEAM.STARTVISIBLE) == 0 )
				return false;
		}

		if ( (pbeam.flags & FBEAM.ENDENTITY) != 0 )
		{
			if ( ComputeBeamEntPosition( pbeam.entity[1], pbeam.attachmentIndex[1], (pbeam.flags & FBEAM.USE_HITBOXES) != 0, out pbeam.attachment[1] ) )
			{
				pbeam.flags |= FBEAM.ENDVISIBLE;
			}
			else if ( (pbeam.flags & FBEAM.FOREVER) == 0 )
			{
				pbeam.flags &= ~(FBEAM.ENDENTITY);
				pbeam.die = ViewBeams.curtime;
				return false;
			}
			else
			{
				return false;
			}

			// If we've never seen the end entity, don't draw
			if ( (pbeam.flags & FBEAM.ENDVISIBLE) == 0 )
				return false;
		}

		return true;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a server beam entity (C_Beam)
	//-----------------------------------------------------------------------------
	public void DrawBeam( C_Beam pbeam )
	{
		Beam_t beam = new();

		int beamType = pbeam.GetType();

		BeamInfo_t beamInfo = new();
		beamInfo.m_vecStart = ViewBeams.V( pbeam.GetAbsStartPos() );
		beamInfo.m_vecEnd = ViewBeams.V( pbeam.GetAbsEndPos() );
		beamInfo.m_pStartEnt = beamInfo.m_pEndEnt = null;
		beamInfo.m_nModelIndex = pbeam.GetModelIndex();
		beamInfo.m_nHaloIndex = pbeam.m_nHaloIndex;
		beamInfo.m_flHaloScale = pbeam.m_fHaloScale;
		beamInfo.m_flLife = 0;
		beamInfo.m_flWidth = pbeam.GetWidth();
		beamInfo.m_flEndWidth = pbeam.GetEndWidth();
		beamInfo.m_flFadeLength = pbeam.GetFadeLength();
		beamInfo.m_flAmplitude = pbeam.GetNoise();
		beamInfo.m_flBrightness = pbeam.GetFxBlend();
		beamInfo.m_flSpeed = pbeam.GetScrollRate();

		// (the PORTAL block of the SDK is not compiled here, see the header)

		SetupBeam( beam, beamInfo );

		beamInfo.m_nStartFrame = (int)pbeam.m_fStartFrame;
		beamInfo.m_flFrameRate = pbeam.m_flFrameRate;
		beamInfo.m_flRed = pbeam.GetRenderColor().r;
		beamInfo.m_flGreen = pbeam.GetRenderColor().g;
		beamInfo.m_flBlue = pbeam.GetRenderColor().b;

		SetBeamAttributes( beam, beamInfo );

		if ( pbeam.m_nHaloIndex > 0 )
		{
			float size = 1.0f + (pbeam.m_fHaloScale * pbeam.m_fWidth / pbeam.m_fEndWidth);
			size = Math.Clamp( size, 1.0f, 8.0f );

			beam.m_queryHandleHalo = true;	// &pbeam->m_queryHandleHalo: GAP, see the header
			beam.m_haloProxySize = size;
		}
		else
		{
			beam.m_queryHandleHalo = false;
		}

		// Handle the beam type
		switch ( beamType )
		{
		case CBeam.BEAM_ENTS:
			{
				beam.type = BeamDraw.TE_BEAMPOINTS;
				beam.flags = FBEAM.STARTENTITY | FBEAM.ENDENTITY;
				beam.entity[0] = pbeam.m_hAttachEntity[0];
				beam.attachmentIndex[0] = pbeam.m_nAttachIndex[0];
				beam.entity[1] = pbeam.m_hAttachEntity[1];
				beam.attachmentIndex[1] = pbeam.m_nAttachIndex[1];
				beam.numAttachments = pbeam.m_nNumBeamEnts;
				break;
			}

		case CBeam.BEAM_LASER:
			{
				beam.type = BeamDraw.TE_BEAMLASER;
				beam.flags = FBEAM.STARTENTITY | FBEAM.ENDENTITY;
				beam.entity[0] = pbeam.m_hAttachEntity[0];
				beam.attachmentIndex[0] = pbeam.m_nAttachIndex[0];
				beam.entity[1] = pbeam.m_hAttachEntity[1];
				beam.attachmentIndex[1] = pbeam.m_nAttachIndex[1];
				beam.numAttachments = pbeam.m_nNumBeamEnts;
				break;
			}

		case CBeam.BEAM_SPLINE:
			{
				beam.type = BeamDraw.TE_BEAMSPLINE;
				beam.flags = FBEAM.STARTENTITY | FBEAM.ENDENTITY;
				beam.numAttachments = pbeam.m_nNumBeamEnts;
				for ( int i = 0; i < beam.numAttachments; i++ )
				{
					beam.entity[i] = pbeam.m_hAttachEntity[i];
					beam.attachmentIndex[i] = pbeam.m_nAttachIndex[i];
				}
				break;
			}

		case CBeam.BEAM_ENTPOINT:
			{
				beam.type = BeamDraw.TE_BEAMPOINTS;
				beam.flags = 0;
				beam.entity[0] = pbeam.m_hAttachEntity[0];
				beam.attachmentIndex[0] = pbeam.m_nAttachIndex[0];
				beam.entity[1] = pbeam.m_hAttachEntity[1];
				beam.attachmentIndex[1] = pbeam.m_nAttachIndex[1];

				if ( beam.entity[0] != null )
				{
					beam.flags |= FBEAM.STARTENTITY;
				}
				if ( beam.entity[1] != null )
				{
					beam.flags |= FBEAM.ENDENTITY;
				}
				beam.numAttachments = pbeam.m_nNumBeamEnts;
				break;
			}

		case CBeam.BEAM_POINTS:
			// Already set up
			break;
		}

		beam.flags |= pbeam.GetBeamFlags() & (FBEAM.SINENOISE | FBEAM.SOLID | FBEAM.SHADEIN | FBEAM.SHADEOUT | FBEAM.NOTILE);

		// CurrentViewID() == VIEW_REFLECTION: GAP, see the header

		beam.m_flHDRColorScale = pbeam.GetHDRColorScale();

		// Draw it
		UpdateBeam( beam, ViewBeams.frametime );
		DrawBeam( beam );
	}
}

/// <summary>C_Beam (c_beam.h): the client half of a CBeam, DrawModel is C_Beam::DrawModel of beam_shared.cpp (CLIENT_DLL).</summary>
public class C_Beam
{
	public static readonly List<C_Beam> s_Beams = new();

	readonly CBeam m_pServer;

	public C_Beam( CBeam server )
	{
		m_pServer = server;
		s_Beams.Add( this );
	}

	public CBeam ServerEntity => m_pServer;

	// the recv table fields (DT_Beam) read from the server entity
	public int m_nHaloIndex => m_pServer.GetHaloIndex();
	public float m_fHaloScale => m_pServer.GetHaloScale();
	public float m_fWidth => m_pServer.GetWidth();
	public float m_fEndWidth => m_pServer.GetEndWidth();
	public float m_fStartFrame => m_pServer.GetFrame();
	public float m_flFrameRate => m_pServer.GetFrameRate();
	public int m_nNumBeamEnts => m_pServer.GetNumBeamEnts();
	public CBaseEntity?[] m_hAttachEntity => Enumerable_Attach( m_pServer, false );
	public int[] m_nAttachIndex => AttachIndex( m_pServer );

	static CBaseEntity?[] Enumerable_Attach( CBeam b, bool _ )
	{
		var a = new CBaseEntity?[BeamDraw.MAX_BEAM_ENTS];
		for ( int i = 0; i < a.Length; i++ ) a[i] = b.GetAttachEntity( i );
		return a;
	}

	static int[] AttachIndex( CBeam b )
	{
		var a = new int[BeamDraw.MAX_BEAM_ENTS];
		for ( int i = 0; i < a.Length; i++ ) a[i] = b.GetAttachIndex( i );
		return a;
	}

	public new int GetType() => m_pServer.GetType();
	public int GetModelIndex() => m_pServer.GetModelIndex();
	public Vec3 GetAbsStartPos() => m_pServer.GetAbsStartPos();
	public Vec3 GetAbsEndPos() => m_pServer.GetAbsEndPos();
	public float GetWidth() => m_pServer.GetWidth();
	public float GetEndWidth() => m_pServer.GetEndWidth();
	public float GetFadeLength() => m_pServer.GetFadeLength();
	public float GetNoise() => m_pServer.GetNoise();
	public int GetFxBlend() => m_pServer.GetBrightness();
	public float GetScrollRate() => m_pServer.GetScrollRate();
	public color32 GetRenderColor() => m_pServer.GetRenderColor();
	public int GetBeamFlags() => m_pServer.GetBeamFlags();
	public float GetHDRColorScale() => m_pServer.GetHDRColorScale();

	/// <summary>C_Beam::DrawModel( int flags )</summary>
	public int DrawModel( int flags )
	{
		// Tracker 20358 / dx level: C_Beam::ShouldDraw, GAP, see the header
		ViewBeams.s_ViewRenderBeams.DrawBeam( this );
		return 1;
	}

	public void Release() => s_Beams.Remove( this );
}
