using System;
using System.Collections.Generic;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// beamdraw.cpp / beamdraw.h of the Source SDK 2013 (src/game/client): Draw_SetSpriteTexture, DrawHalo, DrawSprite, DrawSegs, CalcSegOrigin, DrawTeslaSegs,
// DrawSplineSegs, BeamDrawHalo, DrawDisk, DrawCylinder, DrawRing, DrawBeamFollow, DrawBeamQuadratic.
// GAP: model_t / CEngineSprite / modelinfo->GetModelExtraData (enginesprite.h): a sprite model is the name of its material (ModelStringTable); the engine builds
// one BeamMaterial per RenderMode_t of the sprite's vmt, here the material is the vmt name and its blend adds for the render modes the Sprite shader adds for
// (kRenderGlow, kRenderTransAdd, kRenderTransAddFrameBlend, kRenderTransAlphaAdd, kRenderWorldGlow). modelinfo->GetModelFrameCount is 1 (no .spr frames).
// GAP: IMaterialVar $hdrcolorscale ( pMaterial->FindVarFast( "$hdrcolorscale", &cache )->SetFloatValue( flHDRColorScale ) ): no material variables, the call is
// kept beside the line it stands for, the scale is not applied (the client glue has no HDR).
// GAP: ShouldDrawInWireFrameMode() / r_DrawBeams 2 (shadertest/wireframevertexcolor): not drawn in wireframe.
// GAP: engine->IsBoxVisible / engine->CullBox (DrawRing) are always visible (no BSP / frustum query); ScreenTransform uses BeamDraw.s_WorldToScreen, which the
// renderer glue sets from the main camera ( engine->WorldToScreenMatrix() ).
// GAP: Catmull_Rom_Spline (mathlib, the source is not in the SDK repository): the Catmull-Rom basis of mathlib.h's declaration, the same terms c_rope.cpp's
// Catmull_Rom_Spline_Matrix bakes.

/// <summary>RenderMode_t of const.h.</summary>
public static class RenderMode
{
	public const int kRenderNormal = 0, kRenderTransColor = 1, kRenderTransTexture = 2, kRenderGlow = 3, kRenderTransAlpha = 4, kRenderTransAdd = 5,
		kRenderEnvironmental = 6, kRenderTransAddFrameBlend = 7, kRenderTransAlphaAdd = 8, kRenderWorldGlow = 9, kRenderNone = 10;
}

/// <summary>CEngineSprite (enginesprite.h): GetMaterial( rendermode, frame ).</summary>
public class CEngineSprite
{
	readonly string m_Name;
	public CEngineSprite( string name ) { m_Name = name; }

	public BeamMaterial? GetMaterial( int nRenderMode, int nFrame = 0 )
	{
		bool additive = nRenderMode is RenderMode.kRenderGlow or RenderMode.kRenderTransAdd or RenderMode.kRenderTransAddFrameBlend or RenderMode.kRenderTransAlphaAdd or RenderMode.kRenderWorldGlow;
		return new BeamMaterial { Name = m_Name, Additive = additive };
	}
}

/// <summary>modelinfo (IVModelInfoClient): the model_t of a model index is its name.</summary>
public static class modelinfo
{
	/// <summary>modelinfo->GetModel( index ): the sprite name without the extension ("sprites/glow_test02"), null when there is none.</summary>
	public static string? GetModel( int index )
	{
		var name = ModelStringTable.GetModelName( index );
		if ( name == null ) return null;
		if ( name.EndsWith( ".vmt", StringComparison.OrdinalIgnoreCase ) || name.EndsWith( ".spr", StringComparison.OrdinalIgnoreCase ) ) name = name.Substring( 0, name.Length - 4 );
		return name;
	}

	/// <summary>modelinfo->GetModelFrameCount( pModel ): GAP, see the header.</summary>
	public static int GetModelFrameCount( string pModel ) => 1;

	public static CEngineSprite? GetModelExtraData( string? pModel ) => pModel == null ? null : new CEngineSprite( pModel );
}

public class BeamTrail_t
{
	// NOTE:  Don't add user defined fields except after the last piece of data
	public BeamTrail_t? next;
	public float die;
	public Vector org;
	public Vector vel;
}

public static class BeamDraw
{
	public const int NOISE_DIVISIONS = 128;
	public const int MAX_BEAM_ENTS = 10;

	// tempentity.h
	public const int TE_BEAMPOINTS = 0, TE_BEAMDISK = 2, TE_BEAMCYLINDER = 3, TE_BEAMFOLLOW = 4, TE_BEAMRING = 5, TE_BEAMSPLINE = 6, TE_BEAMRINGPOINT = 7,
		TE_BEAMLASER = 8, TE_BEAMTESLA = 9;

	public static Vector CBeamViewOrigin => CBeamSegDraw.s_CurrentViewOrigin;
	public static Vector CBeamViewForward => CBeamSegDraw.s_CurrentViewForward;

	/// <summary>engine->WorldToScreenMatrix(): row-major 4x4, set by the renderer glue.</summary>
	public static readonly float[,] s_WorldToScreen = { { 1, 0, 0, 0 }, { 0, 1, 0, 0 }, { 0, 0, 1, 0 }, { 0, 0, 0, 1 } };

	static Vector CurrentViewOrigin() => CBeamSegDraw.s_CurrentViewOrigin;
	static Vector CurrentViewForward() => CBeamSegDraw.s_CurrentViewForward;
	static Vector CurrentViewRight() => CBeamSegDraw.s_CurrentViewRight;
	static Vector CurrentViewUp() => CBeamSegDraw.s_CurrentViewUp;
	static Vector MainViewRight() => CBeamSegDraw.s_CurrentViewRight;
	static Vector MainViewUp() => CBeamSegDraw.s_CurrentViewUp;

	static Vector VectorMA( Vector start, float scale, Vector direction ) => start + scale * direction;

	static void SinCos( float radians, out float s, out float c ) { s = MathF.Sin( radians ); c = MathF.Cos( radians ); }

	static float clamp( float v, float lo, float hi ) => v < lo ? lo : v > hi ? hi : v;

	static Vector VectorNormalize( Vector v )
	{
		float l = v.Length();
		return l > 0 ? v / l : v;
	}

	/// <summary>FrustumTransform( engine->WorldToScreenMatrix(), point, screen ) of view_scene.cpp: returns true when the point is behind the view.</summary>
	public static bool ScreenTransform( Vector point, out Vector screen )
	{
		var m = s_WorldToScreen;
		float x = m[0, 0] * point.X + m[0, 1] * point.Y + m[0, 2] * point.Z + m[0, 3];
		float y = m[1, 0] * point.X + m[1, 1] * point.Y + m[1, 2] * point.Z + m[1, 3];
		float w = m[3, 0] * point.X + m[3, 1] * point.Y + m[3, 2] * point.Z + m[3, 3];
		bool behind;
		if ( w < 0.001f )
		{
			behind = true;
			x *= 100000;
			y *= 100000;
		}
		else
		{
			behind = false;
			float invw = 1.0f / w;
			x *= invw;
			y *= invw;
		}
		screen = new Vector( x, y, 0.0f );
		return behind;
	}

	/// <summary>Catmull_Rom_Spline( p1, p2, p3, p4, t, output ) of mathlib: t in [0,1] interpolates between p2 and p3.</summary>
	public static void Catmull_Rom_Spline( Vector p1, Vector p2, Vector p3, Vector p4, float t, out Vector output )
	{
		float tSqr = t * t * 0.5f;
		float tSqrSqr = t * tSqr;
		t *= 0.5f;
		output = -tSqrSqr * p1 + tSqr * 2 * p1 - t * p1;
		output += tSqrSqr * 3 * p2 - tSqr * 5 * p2 + p2;
		output += tSqrSqr * -3 * p3 + tSqr * 4 * p3 + t * p3;
		output += tSqrSqr * p4 - tSqr * p4;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Set the sprite texture and return the sprite
	//-----------------------------------------------------------------------------
	public static CEngineSprite? Draw_SetSpriteTexture( string? pSpriteModel, int frame, int rendermode )
	{
		CEngineSprite? psprite = modelinfo.GetModelExtraData( pSpriteModel );
		// Assert( psprite );
		BeamMaterial? material = psprite?.GetMaterial( rendermode, frame );
		if ( material == null )
			return null;

		var pRenderContext = new IMatRenderContext();
		// if ( ShouldDrawInWireFrameMode() || r_DrawBeams.GetInt() == 2 ): GAP, see the header
		pRenderContext.Bind( material );
		return psprite;
	}

	/// <summary>pMaterial->FindVarFast( "$hdrcolorscale" )->SetFloatValue( flHDRColorScale ): GAP, see the header.</summary>
	static void SetHDRColorScale( BeamMaterial? pMaterial, float flHDRColorScale ) { }

	//-----------------------------------------------------------------------------
	// Purpose: Draw a halo sprite at the given position
	//-----------------------------------------------------------------------------
	public static void DrawHalo( BeamMaterial? pMaterial, Vector source, float scale, float[] color, float flHDRColorScale )
	{
		Vector point;

		if ( pMaterial != null )
			SetHDRColorScale( pMaterial, flHDRColorScale );

		var pRenderContext = new IMatRenderContext();
		IMesh pMesh = pRenderContext.GetDynamicMesh();
		var meshBuilder = new CMeshBuilder();
		meshBuilder.Begin( pMesh, CMeshBuilder.MATERIAL_QUADS, 1, 0 );

		// ScreenTransform( source, screen );   (screen is not used afterwards)
		ScreenTransform( source, out _ );

		meshBuilder.Color3fv( color );
		meshBuilder.TexCoord2f( 0, 0, 1 );
		point = VectorMA( source, -scale, CurrentViewUp() );
		point = VectorMA( point, -scale, CurrentViewRight() );
		meshBuilder.Position3fv( point );
		meshBuilder.AdvanceVertex();

		meshBuilder.Color3fv( color );
		meshBuilder.TexCoord2f( 0, 0, 0 );
		point = VectorMA( source, scale, CurrentViewUp() );
		point = VectorMA( point, -scale, CurrentViewRight() );
		meshBuilder.Position3fv( point );
		meshBuilder.AdvanceVertex();

		meshBuilder.Color3fv( color );
		meshBuilder.TexCoord2f( 0, 1, 0 );
		point = VectorMA( source, scale, CurrentViewUp() );
		point = VectorMA( point, scale, CurrentViewRight() );
		meshBuilder.Position3fv( point );
		meshBuilder.AdvanceVertex();

		meshBuilder.Color3fv( color );
		meshBuilder.TexCoord2f( 0, 1, 1 );
		point = VectorMA( source, -scale, CurrentViewUp() );
		point = VectorMA( point, scale, CurrentViewRight() );
		meshBuilder.Position3fv( point );
		meshBuilder.AdvanceVertex();

		meshBuilder.End();
		pMesh.Draw();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a sprite (billboard) at the given position
	//-----------------------------------------------------------------------------
	public static void DrawSprite( Vector vecOrigin, float flWidth, float flHeight, color32 color )
	{
		byte[] pColor = { color.r, color.g, color.b, color.a };

		flWidth *= 0.5f;
		flHeight *= 0.5f;

		// Generate the vectors
		Vector right = new( 1, 0, 0 ), up = new( 0, 1, 0 );
		Vector fwd = CurrentViewOrigin() - vecOrigin;
		float flDist = fwd.Length();
		fwd = VectorNormalize( fwd );
		if ( flDist >= 1e-3 )
		{
			right = Vector.Cross( CurrentViewUp(), fwd );
			flDist = right.Length();
			right = VectorNormalize( right );
			if ( flDist >= 1e-3 )
			{
				up = Vector.Cross( fwd, right );
			}
			else
			{
				// Beam is looking straight up or down..
				up = Vector.Cross( fwd, CurrentViewRight() );
				up = VectorNormalize( up );
				right = Vector.Cross( up, fwd );
			}
		}

		var meshBuilder = new CMeshBuilder();
		Vector point;
		var pRenderContext = new IMatRenderContext();
		IMesh pMesh = pRenderContext.GetDynamicMesh();
		meshBuilder.Begin( pMesh, CMeshBuilder.MATERIAL_QUADS, 1, 0 );

		meshBuilder.Color4ubv( pColor );
		meshBuilder.TexCoord2f( 0, 0, 1 );
		point = VectorMA( vecOrigin, -flHeight, up );
		point = VectorMA( point, -flWidth, right );
		meshBuilder.Position3fv( point );
		meshBuilder.AdvanceVertex();

		meshBuilder.Color4ubv( pColor );
		meshBuilder.TexCoord2f( 0, 0, 0 );
		point = VectorMA( vecOrigin, flHeight, up );
		point = VectorMA( point, -flWidth, right );
		meshBuilder.Position3fv( point );
		meshBuilder.AdvanceVertex();

		meshBuilder.Color4ubv( pColor );
		meshBuilder.TexCoord2f( 0, 1, 0 );
		point = VectorMA( vecOrigin, flHeight, up );
		point = VectorMA( point, flWidth, right );
		meshBuilder.Position3fv( point );
		meshBuilder.AdvanceVertex();

		meshBuilder.Color4ubv( pColor );
		meshBuilder.TexCoord2f( 0, 1, 1 );
		point = VectorMA( vecOrigin, -flHeight, up );
		point = VectorMA( point, flWidth, right );
		meshBuilder.Position3fv( point );
		meshBuilder.AdvanceVertex();

		meshBuilder.End();
		pMesh.Draw();
	}

	//-----------------------------------------------------------------------------
	// Compute the perpendicular of a beam's direction relative to the view
	//-----------------------------------------------------------------------------
	static Vector ComputeBeamPerpendicular( Vector vecBeamDelta )
	{
		// Direction in screen space of the beam
		Vector vecBeamCenter = vecBeamDelta;
		vecBeamCenter = VectorNormalize( vecBeamCenter );

		// Get the perpendicular
		return VectorNormalize( Vector.Cross( CurrentViewForward(), vecBeamCenter ) );
	}

	static float BeamBrightness( int flags, float fraction, float fadeFraction, float brightness )
	{
		if ( (flags & FBEAM.SHADEIN) != 0 && (flags & FBEAM.SHADEOUT) != 0 )
		{
			if ( fraction < 0.5 )
			{
				brightness = 2 * (fraction / fadeFraction);
			}
			else
			{
				brightness = 2 * (1.0f - (fraction / fadeFraction));
			}
		}
		else if ( (flags & FBEAM.SHADEIN) != 0 )
		{
			brightness = fraction / fadeFraction;
		}
		else if ( (flags & FBEAM.SHADEOUT) != 0 )
		{
			brightness = 1.0f - (fraction / fadeFraction);
		}

		// clamps
		if ( brightness < 0 )
		{
			brightness = 0;
		}
		else if ( brightness > 1 )
		{
			brightness = 1;
		}
		return brightness;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a beam as a ribbon of segments
	//-----------------------------------------------------------------------------
	public static void DrawSegs( int noise_divisions, float[] prgNoise, string? spritemodel,
					float frame, int rendermode, Vector source, Vector delta,
					float startWidth, float endWidth, float scale, float freq, float speed, int segments,
					int flags, float[] color, float fadeLength, float flHDRColorScale = 1.0f )
	{
		int i, noiseIndex, noiseStep;
		float div, length, fraction, factor, vLast, vStep, brightness;

		// Assert( fadeLength >= 0.0f );
		CEngineSprite? pSprite = Draw_SetSpriteTexture( spritemodel, (int)frame, rendermode );
		if ( pSprite == null )
			return;

		if ( segments < 2 )
			return;

		BeamMaterial? pMaterial = pSprite.GetMaterial( rendermode );
		if ( pMaterial != null )
			SetHDRColorScale( pMaterial, flHDRColorScale );

		length = delta.Length();
		float flMaxWidth = MathF.Max( startWidth, endWidth ) * 0.5f;
		div = 1.0f / (segments - 1);

		if ( length * div < flMaxWidth * 1.414 )
		{
			// Here, we have too many segments; we could get overlap... so lets have less segments
			segments = (int)(length / (flMaxWidth * 1.414)) + 1;
			if ( segments < 2 )
			{
				segments = 2;
			}
		}

		if ( segments > noise_divisions )		// UNDONE: Allow more segments?
		{
			segments = noise_divisions;
		}

		div = 1.0f / (segments - 1);
		length *= 0.01f;

		// UNDONE: Expose texture length scale factor to control "fuzziness"

		if ( (flags & FBEAM.NOTILE) != 0 )
		{
			// Don't tile
			vStep = div;
		}
		else
		{
			// Texture length texels per space pixel
			vStep = length * div;
		}

		// UNDONE: Expose this paramter as well(3.5)?  Texture scroll rate along beam
		vLast = (freq * speed) % 1;	// Scroll speed 3.5 -- initial texture position, scrolls 3.5/sec (1.0 is entire texture)

		if ( (flags & FBEAM.SINENOISE) != 0 )
		{
			if ( segments < 16 )
			{
				segments = 16;
				div = 1.0f / (segments - 1);
			}
			scale *= 100;
			length = segments * (1.0f / 10);
		}
		else
		{
			scale *= length;
		}

		// Iterator to resample noise waveform (it needs to be generated in powers of 2)
		noiseStep = (int)((float)(noise_divisions - 1) * div * 65536.0f);
		noiseIndex = 0;

		if ( (flags & FBEAM.SINENOISE) != 0 )
		{
			noiseIndex = 0;
		}

		brightness = 1.0f;
		if ( (flags & FBEAM.SHADEIN) != 0 )
		{
			brightness = 0;
		}

		// Choose two vectors that are perpendicular to the beam
		// Assert( fadeLength >= 0.0f );
		float fadeFraction = fadeLength / delta.Length();

		// BUGBUG: This code generates NANs when fadeFraction is zero! REVIEW!
		fadeFraction = clamp( fadeFraction, 1.0e-6f, 1.0f );

		// Iterator to resample noise waveform (it needs to be generated in powers of 2)
		Vector perp1 = ComputeBeamPerpendicular( delta );

		// Specify all the segments.
		var pRenderContext = new IMatRenderContext();
		var segDraw = new CBeamSegDraw();
		segDraw.Start( pRenderContext, segments, null );

		for ( i = 0; i < segments; i++ )
		{
			// Assert( noiseIndex < (noise_divisions<<16) );
			var curSeg = new BeamSeg_t();
			curSeg.m_flAlpha = 1;

			fraction = i * div;

			// Fade in our out beam to fadeLength
			brightness = BeamBrightness( flags, fraction, fadeFraction, brightness );

			curSeg.m_vColor = new Vector( color[0], color[1], color[2] ) * brightness;

			// Vector sourceToPos... position along the beam
			curSeg.m_vPos = VectorMA( source, fraction, delta );

			// Distort using noise
			if ( scale != 0 )
			{
				factor = prgNoise[noiseIndex >> 16] * scale;
				if ( (flags & FBEAM.SINENOISE) != 0 )
				{
					float s, c;
					SinCos( (float)(fraction * Math.PI * length + freq), out s, out c );

					curSeg.m_vPos = VectorMA( curSeg.m_vPos, factor * s, CurrentViewUp() );
					// Rotate the noise along the perpendicluar axis a bit to keep the bolt from looking diagonal
					curSeg.m_vPos = VectorMA( curSeg.m_vPos, factor * c, CurrentViewRight() );
				}
				else
				{
					curSeg.m_vPos = VectorMA( curSeg.m_vPos, factor, perp1 );
				}
			}

			// Specify the next segment.
			if ( endWidth == startWidth )
			{
				curSeg.m_flWidth = startWidth * 2;
			}
			else
			{
				curSeg.m_flWidth = ((fraction * (endWidth - startWidth)) + startWidth) * 2;
			}

			curSeg.m_flTexCoord = vLast;
			segDraw.NextSeg( curSeg );

			vLast += vStep;	// Advance texture scroll (v axis only)
			noiseIndex += noiseStep;
		}

		segDraw.End();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Calculate the origin of a segment of a noise beam
	//-----------------------------------------------------------------------------
	public static void CalcSegOrigin( out Vector vecOut, int iPoint, int noise_divisions, float[] prgNoise,
		Vector source, Vector delta, Vector perp, int segments,
		float freq, float scale, float fraction, int flags )
	{
		// Assert( segments > 1 );

		float factor;
		float length = delta.Length() * 0.01f;
		float div = 1.0f / (segments - 1);
		int noiseStep = (int)((float)(noise_divisions - 1) * div * 65536.0f);
		int noiseIndex = (iPoint) * noiseStep;

		if ( (flags & FBEAM.SINENOISE) != 0 )
		{
			length = segments * (1.0f / 10);
			noiseIndex = 0;
		}

		vecOut = VectorMA( source, fraction, delta );

		// Distort using noise
		if ( scale != 0 )
		{
			factor = prgNoise[noiseIndex >> 16] * scale;
			if ( (flags & FBEAM.SINENOISE) != 0 )
			{
				float s, c;
				SinCos( (float)(fraction * Math.PI * length + freq), out s, out c );

				vecOut = VectorMA( vecOut, factor * s, MainViewUp() );
				// Rotate the noise along the perpendicluar axis a bit to keep the bolt from looking diagonal
				vecOut = VectorMA( vecOut, factor * c, MainViewRight() );
			}
			else
			{
				vecOut = VectorMA( vecOut, factor, perp );
			}
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a tesla (branching lightning) beam
	//-----------------------------------------------------------------------------
	public static void DrawTeslaSegs( int noise_divisions, float[] prgNoise, string? spritemodel,
					float frame, int rendermode, Vector source, Vector delta,
					float startWidth, float endWidth, float scale, float freq, float speed, int segments,
					int flags, float[] color, float fadeLength, float flHDRColorScale = 1.0f )
	{
		int i;
		float div, length, fraction, vLast, vStep, brightness;

		// Assert( fadeLength >= 0.0f );
		CEngineSprite? pSprite = Draw_SetSpriteTexture( spritemodel, (int)frame, rendermode );
		if ( pSprite == null )
			return;

		if ( segments < 2 )
			return;

		BeamMaterial? pMaterial = pSprite.GetMaterial( rendermode );
		if ( pMaterial != null )
			SetHDRColorScale( pMaterial, flHDRColorScale );

		if ( segments > noise_divisions )		// UNDONE: Allow more segments?
			segments = noise_divisions;

		length = delta.Length() * 0.01f;
		div = 1.0f / (segments - 1);

		// Texture length texels per space pixel
		vStep = length * div;

		// UNDONE: Expose this paramter as well(3.5)?  Texture scroll rate along beam
		vLast = (freq * speed) % 1;	// Scroll speed 3.5 -- initial texture position, scrolls 3.5/sec (1.0 is entire texture)

		brightness = 1.0f;
		if ( (flags & FBEAM.SHADEIN) != 0 )
			brightness = 0;

		// Assert( fadeLength >= 0.0f );
		float fadeFraction = fadeLength / delta.Length();

		// BUGBUG: This code generates NANs when fadeFraction is zero! REVIEW!
		fadeFraction = clamp( fadeFraction, 1.0e-6f, 1.0f );

		// Choose two vectors that are perpendicular to the beam
		Vector perp = ComputeBeamPerpendicular( delta );

		// Specify all the segments.
		var pRenderContext = new IMatRenderContext();
		var segDraw = new CBeamSegDraw();
		segDraw.Start( pRenderContext, segments, null );

		// Keep track of how many times we've branched
		int iBranches = 0;
		Vector vecStart = default, vecEnd = default;
		float flWidth = 0;
		float flEndWidth = 0;

		for ( i = 0; i < segments; i++ )
		{
			var curSeg = new BeamSeg_t();
			curSeg.m_flAlpha = 1;

			fraction = i * div;

			// Fade in our out beam to fadeLength
			brightness = BeamBrightness( flags, fraction, fadeFraction, brightness );

			curSeg.m_vColor = new Vector( color[0], color[1], color[2] ) * brightness;

			// Vector sourceToPos... position along the beam
			CalcSegOrigin( out curSeg.m_vPos, i, noise_divisions, prgNoise, source, delta, perp, segments, freq, scale, fraction, flags );

			// Specify the next segment.
			if ( endWidth == startWidth )
				curSeg.m_flWidth = startWidth * 2;
			else
				curSeg.m_flWidth = ((fraction * (endWidth - startWidth)) + startWidth) * 2;

			// Reduce the width by the number of branches we've had
			for ( int j = 0; j < iBranches; j++ )
			{
				curSeg.m_flWidth *= 0.5f;
			}

			curSeg.m_flTexCoord = vLast;
			segDraw.NextSeg( curSeg );

			vLast += vStep;	// Advance texture scroll (v axis only)

			// Small chance of branching
			if ( i == (int)(segments * 0.5) || (float)i == segments * 0.5f )
			{
				// Branch this segment
				flWidth = curSeg.m_flWidth * 0.25f;
				if ( flWidth > 1 )
				{
					iBranches++;

					vecStart = curSeg.m_vPos;
					vecEnd = source + delta + (MainViewUp() * 32) + (MainViewRight() * 32);
					vecEnd -= vecStart;

					flEndWidth = endWidth;
					for ( int j = 0; j < iBranches; j++ )
					{
						flEndWidth *= 0.5f;
					}
				}
			}
		}

		segDraw.End();

		// Draw the branch (recursively)
		if ( iBranches != 0 )
		{
			DrawTeslaSegs( noise_divisions, prgNoise, spritemodel, frame, rendermode,
				vecStart, vecEnd, flWidth, flEndWidth, scale, freq, speed, segments,
				flags, color, fadeLength, flHDRColorScale );
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a spline beam through its attachments
	//-----------------------------------------------------------------------------
	public static void DrawSplineSegs( int noise_divisions, float[] prgNoise,
					string? beammodel, string? halomodel, float flHaloScale,
					float frame, int rendermode, int numAttachments, Vector[] attachment,
					float startWidth, float endWidth, float scale, float freq, float speed, int segments,
					int flags, float[] color, float fadeLength, float flHDRColorScale = 1.0f )
	{
		int noiseIndex, noiseStep;
		float div, length, fraction, factor, vLast, vStep, brightness;
		float[] scaledColor = new float[3];

		string? beamsprite = beammodel;
		string? halosprite = halomodel;

		CEngineSprite? pBeamSprite = Draw_SetSpriteTexture( beamsprite, (int)frame, rendermode );
		if ( pBeamSprite == null )
			return;

		if ( segments < 2 )
			return;

		BeamMaterial? pMaterial = pBeamSprite.GetMaterial( rendermode );
		if ( pMaterial != null )
			SetHDRColorScale( pMaterial, flHDRColorScale );

		if ( segments > noise_divisions )		// UNDONE: Allow more segments?
			segments = noise_divisions;

		if ( (flags & FBEAM.SINENOISE) != 0 )
		{
			if ( segments < 16 )
				segments = 16;
		}

		BeamMaterial? pBeamMaterial = pBeamSprite.GetMaterial( rendermode );
		var pRenderContext = new IMatRenderContext();
		var segDraw = new CBeamSegDraw();
		segDraw.Start( pRenderContext, (segments - 1) * (numAttachments - 1), pBeamMaterial?.Name );

		CEngineSprite? pHaloSprite = modelinfo.GetModelExtraData( halosprite );
		BeamMaterial? pHaloMaterial = null;
		if ( pHaloSprite != null )
		{
			pHaloMaterial = pHaloSprite.GetMaterial( RenderMode.kRenderGlow );
		}

		// Calculate widthStep if start and end width are different
		float widthStep;
		if ( startWidth != endWidth )
		{
			widthStep = (endWidth - startWidth) / numAttachments;
		}
		else
		{
			widthStep = 0;
		}

		// Calculate total length of beam
		float flBeamLength = (attachment[0] - attachment[numAttachments - 1]).Length();

		// What fraction of beam should be faded
		float fadeFraction = fadeLength / flBeamLength;
		if ( fadeFraction > 1 )
		{
			fadeFraction = 1;
		}

		// Go through each attachment drawing spline beams between them
		Vector vLastPoint = new( 0, 0, 0 );
		Vector pPre;	// attachment point before the current beam
		Vector pStart;	// start of current beam
		Vector pEnd = default;	// end of current beam
		Vector pNext;	// attachment point after the current beam

		for ( int j = 0; j < numAttachments - 1; j++ )
		{
			if ( j == 0 )
			{
				pPre = attachment[0];
				vLastPoint = pPre;
			}
			else
			{
				pPre = attachment[j - 1];
			}

			pStart = attachment[j];
			pEnd = attachment[j + 1];

			if ( j + 2 >= numAttachments - 1 )
			{
				pNext = attachment[j + 1];
			}
			else
			{
				pNext = attachment[j + 2];
			}

			Vector vDelta = pEnd - pStart;
			length = vDelta.Length() * 0.01f;
			if ( length < 0.5 )	// Don't lose all of the noise/texture on short beams
				length = 0.5f;
			div = 1.0f / (segments - 1);

			// UNDONE: Expose texture length scale factor to control "fuzziness"
			vStep = length * div;	// Texture length texels per space pixel

			// UNDONE: Expose this paramter as well(3.5)?  Texture scroll rate along beam
			vLast = (freq * speed) % 1;	// Scroll speed 3.5 -- initial texture position, scrolls 3.5/sec (1.0 is entire texture)

			if ( (flags & FBEAM.SINENOISE) != 0 )
			{
				scale = scale * 100;
				length = segments * (1.0f / 10);
			}
			else
				scale = scale * length;

			// Iterator to resample noise waveform (it needs to be generated in powers of 2)
			noiseStep = (int)((float)(noise_divisions - 1) * div * 65536.0f);
			noiseIndex = noiseStep;

			if ( (flags & FBEAM.SINENOISE) != 0 )
				noiseIndex = 0;

			brightness = 1.0f;
			if ( (flags & FBEAM.SHADEIN) != 0 )
				brightness = 0;

			var seg = new BeamSeg_t();
			seg.m_flAlpha = 1;

			scaledColor[0] = color[0] * brightness;
			scaledColor[1] = color[1] * brightness;
			scaledColor[2] = color[2] * brightness;
			seg.m_vColor = new Vector( scaledColor[0], scaledColor[1], scaledColor[2] );

			// Calc start and end widths for this segment
			float startSegWidth = startWidth + (widthStep * j);
			float endSegWidth = startWidth + (widthStep * (j + 1));

			// Now draw each segment
			float fBestFraction = -1;
			float bestDot = 0;
			for ( int i = 1; i < segments; i++ )
			{
				fraction = i * div;

				// Fade in our out beam to fadeLength
				// BUG BUG: should be based on total lengh of beam not this particular fraction
				if ( (flags & FBEAM.SHADEIN) != 0 )
				{
					brightness = fraction / fadeFraction;
					if ( brightness > 1 )
					{
						brightness = 1;
					}
				}
				else if ( (flags & FBEAM.SHADEOUT) != 0 )
				{
					float fadeFractionOut = fadeLength / length;
					brightness = 1.0f - (fraction / fadeFractionOut);
					if ( brightness < 0 )
					{
						brightness = 0;
					}
				}

				// Calculate spline position
				Catmull_Rom_Spline( pPre, pStart, pEnd, pNext, fraction, out Vector vTarget );

				seg.m_vPos = vTarget;

				// Keep track of segment most facing the player for halo effect
				if ( pHaloMaterial != null )
				{
					Vector vBeamDir1 = VectorNormalize( seg.m_vPos - vLastPoint );
					Vector vLookDir = VectorNormalize( CurrentViewOrigin() - seg.m_vPos );

					float dotpr = MathF.Abs( Vector.Dot( vBeamDir1, vLookDir ) );
					const float thresh = 0.85f;
					if ( dotpr > thresh && dotpr > bestDot )
					{
						bestDot = dotpr;
						fBestFraction = fraction;
					}
					vLastPoint = seg.m_vPos;
				}

				// Distort using noise
				if ( scale != 0 )
				{
					factor = prgNoise[noiseIndex >> 16] * scale;
					if ( (flags & FBEAM.SINENOISE) != 0 )
					{
						float s, c;
						SinCos( (float)(fraction * Math.PI * length + freq), out s, out c );

						seg.m_vPos = VectorMA( seg.m_vPos, factor * s, CurrentViewUp() );
						// Rotate the noise along the perpendicluar axis a bit to keep the bolt from looking diagonal
						seg.m_vPos = VectorMA( seg.m_vPos, factor * c, CurrentViewRight() );
					}
					else
					{
						seg.m_vPos = VectorMA( seg.m_vPos, factor, CurrentViewUp() );
						// Rotate the noise along the perpendicluar axis a bit to keep the bolt from looking diagonal
						factor = (float)(prgNoise[noiseIndex >> 16] * scale * Math.Cos( fraction * Math.PI * 3 + freq ));
						seg.m_vPos = VectorMA( seg.m_vPos, factor, CurrentViewRight() );
					}
				}

				// Scale width if non-zero spread
				if ( startWidth != endWidth )
					seg.m_flWidth = ((fraction * (endSegWidth - startSegWidth)) + startSegWidth) * 2;
				else
					seg.m_flWidth = startWidth * 2;

				seg.m_flTexCoord = vLast;
				segDraw.NextSeg( seg );

				vLast += vStep;	// Advance texture scroll (v axis only)
				noiseIndex += noiseStep;
			}

			// Draw halo on segment most facing the player
			if ( false && pHaloMaterial != null )	// the SDK has `if (false&&pHaloMaterial)` here
			{
				Vector vHaloPos = new( 0, 0, 0 );
				if ( bestDot != 0 )
				{
					Catmull_Rom_Spline( pPre, pStart, pEnd, pNext, fBestFraction, out vHaloPos );
				}
				else
				{
					Vector vBeamDir1 = VectorNormalize( pStart - pEnd );
					Vector vLookDir = VectorNormalize( CurrentViewOrigin() - pStart );

					bestDot = MathF.Abs( Vector.Dot( vBeamDir1, vLookDir ) );
					const float thresh = 0.85f;
					if ( bestDot > thresh )
					{
						fBestFraction = 0.5f;
						vHaloPos = (pStart + pEnd) * 0.5f;
					}
				}
				if ( fBestFraction > 0 )
				{
					float fade = MathF.Pow( bestDot, 60 );
					if ( fade > 1.0 ) fade = 1.0f;
					float[] haloColor = { color[0] * fade, color[1] * fade, color[2] * fade };
					pRenderContext.Bind( pHaloMaterial );
					float curWidth = (fBestFraction * (endSegWidth - startSegWidth)) + startSegWidth;
					DrawHalo( pHaloMaterial, vHaloPos, flHaloScale * curWidth / endWidth, haloColor, flHDRColorScale );
				}
			}
		}

		segDraw.End();

		// Draw halo at end of beam
		if ( pHaloMaterial != null )
		{
			pRenderContext.Bind( pHaloMaterial );
			DrawHalo( pHaloMaterial, pEnd, flHaloScale, scaledColor, flHDRColorScale );
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a halo sprite of a sprite model
	//-----------------------------------------------------------------------------
	public static void BeamDrawHalo( string? spritemodel, float frame, int rendermode,
					  Vector source, float scale, float[] color, float flHDRColorScale )
	{
		CEngineSprite? pSprite = Draw_SetSpriteTexture( spritemodel, (int)frame, rendermode );
		if ( pSprite == null )
			return;

		DrawHalo( pSprite.GetMaterial( rendermode ), source, scale, color, flHDRColorScale );
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a disk
	//-----------------------------------------------------------------------------
	public static void DrawDisk( int noise_divisions, float[] prgNoise, string? spritemodel,
				  float frame, int rendermode, Vector source, Vector delta,
				  float width, float scale, float freq, float speed, int segments, float[] color, float flHDRColorScale )
	{
		int i;
		float div, length, fraction, vLast, vStep;
		Vector point;
		float w;

		CEngineSprite? pSprite = Draw_SetSpriteTexture( spritemodel, (int)frame, rendermode );
		if ( pSprite == null )
			return;

		if ( segments < 2 )
			return;

		BeamMaterial? pMaterial = pSprite.GetMaterial( rendermode );
		if ( pMaterial != null )
			SetHDRColorScale( pMaterial, flHDRColorScale );

		if ( segments > noise_divisions )		// UNDONE: Allow more segments?
			segments = noise_divisions;

		length = delta.Length() * 0.01f;
		if ( length < 0.5 )	// Don't lose all of the noise/texture on short beams
			length = 0.5f;

		div = 1.0f / (segments - 1);

		vStep = length * div;	// Texture length texels per space pixel
		vLast = (freq * speed) % 1;	// Scroll speed 3.5 -- initial texture position, scrolls 3.5/sec (1.0 is entire texture)
		scale = scale * length;

		w = freq * delta.Z;

		var pRenderContext = new IMatRenderContext();
		IMesh pMesh = pRenderContext.GetDynamicMesh();
		var meshBuilder = new CMeshBuilder();
		meshBuilder.Begin( pMesh, CMeshBuilder.MATERIAL_TRIANGLE_STRIP, (segments - 1) * 2, 0 );

		for ( i = 0; i < segments; i++ )
		{
			float s, c;
			fraction = i * div;
			point = source;

			meshBuilder.Color3fv( color );
			meshBuilder.TexCoord2f( 0, 1.0f, vLast );
			meshBuilder.Position3fv( point );
			meshBuilder.AdvanceVertex();

			SinCos( (float)(fraction * 2 * Math.PI), out s, out c );
			point = new Vector( s * w + source.X, c * w + source.Y, source.Z );

			meshBuilder.Color3fv( color );
			meshBuilder.TexCoord2f( 0, 0.0f, vLast );
			meshBuilder.Position3fv( point );
			meshBuilder.AdvanceVertex();

			vLast += vStep;	// Advance texture scroll (v axis only)
		}

		meshBuilder.End();
		pMesh.Draw();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a cylinder
	//-----------------------------------------------------------------------------
	public static void DrawCylinder( int noise_divisions, float[] prgNoise, string? spritemodel,
				  float frame, int rendermode, Vector source, Vector delta,
				  float width, float scale, float freq, float speed, int segments,
				  float[] color, float flHDRColorScale )
	{
		int i;
		float div, length, fraction, vLast, vStep;
		Vector point;

		CEngineSprite? pSprite = Draw_SetSpriteTexture( spritemodel, (int)frame, rendermode );
		if ( pSprite == null )
			return;

		if ( segments < 2 )
			return;

		BeamMaterial? pMaterial = pSprite.GetMaterial( rendermode );
		if ( pMaterial != null )
			SetHDRColorScale( pMaterial, flHDRColorScale );

		if ( segments > noise_divisions )		// UNDONE: Allow more segments?
			segments = noise_divisions;

		length = delta.Length() * 0.01f;
		if ( length < 0.5 )	// Don't lose all of the noise/texture on short beams
			length = 0.5f;

		div = 1.0f / (segments - 1);

		vStep = length * div;	// Texture length texels per space pixel
		vLast = (freq * speed) % 1;	// Scroll speed 3.5 -- initial texture position, scrolls 3.5/sec (1.0 is entire texture)
		scale = scale * length;

		var pRenderContext = new IMatRenderContext();
		IMesh pMesh = pRenderContext.GetDynamicMesh();
		var meshBuilder = new CMeshBuilder();
		meshBuilder.Begin( pMesh, CMeshBuilder.MATERIAL_TRIANGLE_STRIP, (segments - 1) * 2, 0 );

		float radius = delta.Z;
		for ( i = 0; i < segments; i++ )
		{
			float s, c;
			fraction = i * div;
			SinCos( (float)(fraction * 2 * Math.PI), out s, out c );

			point = new Vector( s * freq * radius + source.X, c * freq * radius + source.Y, source.Z + width );

			meshBuilder.Color3f( 0.0f, 0.0f, 0.0f );
			meshBuilder.TexCoord2f( 0, 1.0f, vLast );
			meshBuilder.Position3fv( point );
			meshBuilder.AdvanceVertex();

			point = new Vector( s * freq * (radius + width) + source.X, c * freq * (radius + width) + source.Y, source.Z - width );

			meshBuilder.Color3fv( color );
			meshBuilder.TexCoord2f( 0, 0.0f, vLast );
			meshBuilder.Position3fv( point );
			meshBuilder.AdvanceVertex();

			vLast += vStep;	// Advance texture scroll (v axis only)
		}

		meshBuilder.End();
		pMesh.Draw();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw a ring
	//-----------------------------------------------------------------------------
	public static void DrawRing( int noise_divisions, float[] prgNoise, Action<float[], int, float> pfnNoise,
				  string? spritemodel, float frame, int rendermode,
				  Vector source, Vector delta, float width,
				  float amplitude, float freq, float speed, int segments, float[] color, float flHDRColorScale )
	{
		int i, j, noiseIndex, noiseStep;
		float div, length, fraction, factor, vLast, vStep;
		Vector last1, last2, point, screen, screenLast = new( 0, 0, 0 ), tmp, normal;
		Vector center, xaxis, yaxis;
		float radius, x, y, scale;
		Vector d;

		CEngineSprite? pSprite = Draw_SetSpriteTexture( spritemodel, (int)frame, rendermode );
		if ( pSprite == null )
			return;

		BeamMaterial? pMaterial = pSprite.GetMaterial( rendermode );
		if ( pMaterial != null )
			SetHDRColorScale( pMaterial, flHDRColorScale );

		d = delta;

		if ( segments < 2 )
			return;

		segments = (int)(segments * Math.PI);

		if ( segments > noise_divisions * 8 )		// UNDONE: Allow more segments?
			segments = noise_divisions * 8;

		length = (float)(d.Length() * 0.01 * Math.PI);
		if ( length < 0.5 )	// Don't lose all of the noise/texture on short beams
			length = 0.5f;

		div = 1.0f / (segments - 1);

		vStep = length * div / 8.0f;	// Texture length texels per space pixel
		vLast = (freq * speed) % 1;	// Scroll speed 3.5 -- initial texture position, scrolls 3.5/sec (1.0 is entire texture)
		scale = amplitude * length / 8.0f;

		noiseStep = (int)((noise_divisions - 1) * div * 65536.0) * 8;
		noiseIndex = 0;

		d *= 0.5f;
		center = source + d;

		xaxis = d;
		radius = xaxis.Length();

		// cull beamring
		// --------------------------------
		// Compute box center +/- radius
		last1 = new Vector( radius, radius, scale );
		tmp = center + last1;	// maxs
		screen = center - last1; // mins

		// GAP: if ( !engine->IsBoxVisible( screen, tmp ) || engine->CullBox( screen, tmp ) ) return;  (always visible, see the header)

		// Setup two vectors that are perpendicular to the ring
		yaxis = new Vector( xaxis.Y, -xaxis.X, 0 );
		yaxis = VectorNormalize( yaxis );
		yaxis *= radius;

		j = segments / 8;

		var pRenderContext = new IMatRenderContext();
		IMesh pMesh = pRenderContext.GetDynamicMesh();
		var meshBuilder = new CMeshBuilder();
		meshBuilder.Begin( pMesh, CMeshBuilder.MATERIAL_TRIANGLE_STRIP, (segments) * 2, 0 );

		for ( i = 0; i < segments + 1; i++ )
		{
			fraction = i * div;
			SinCos( (float)(fraction * 2 * Math.PI), out x, out y );

			point = new Vector( xaxis.X * x + yaxis.X * y + center.X,
				xaxis.Y * x + yaxis.Y * y + center.Y,
				xaxis.Z * x + yaxis.Z * y + center.Z );

			// Distort using noise
			if ( scale != 0.0f )
			{
				factor = prgNoise[(noiseIndex >> 16) & 0x7F] * scale;
				point = VectorMA( point, factor, CurrentViewUp() );

				// Rotate the noise along the perpendicluar axis a bit to keep the bolt from looking diagonal
				factor = (float)(prgNoise[(noiseIndex >> 16) & 0x7F] * scale * Math.Cos( fraction * Math.PI * 3 * 8 + freq ));
				point = VectorMA( point, factor, CurrentViewRight() );
			}

			// Transform point into screen space
			ScreenTransform( point, out screen );

			if ( i != 0 )
			{
				// build world-space normal to screen-space direction vector
				tmp = screen - screenLast;
				// we don't need Z, we're in screen space
				tmp.Z = 0;
				tmp = VectorNormalize( tmp );

				// Build point along noraml line (normal is -y, x)
				normal = CurrentViewUp() * tmp.X;
				normal = VectorMA( normal, -tmp.Y, CurrentViewRight() );

				// Make a wide line
				last1 = VectorMA( point, width, normal );
				last2 = VectorMA( point, -width, normal );

				vLast += vStep;	// Advance texture scroll (v axis only)

				meshBuilder.Color3fv( color );
				meshBuilder.TexCoord2f( 0, 1.0f, vLast );
				meshBuilder.Position3fv( last2 );
				meshBuilder.AdvanceVertex();

				meshBuilder.Color3fv( color );
				meshBuilder.TexCoord2f( 0, 0.0f, vLast );
				meshBuilder.Position3fv( last1 );
				meshBuilder.AdvanceVertex();
			}

			screenLast = screen;
			noiseIndex += noiseStep;

			j--;
			if ( j == 0 && amplitude != 0 )
			{
				j = segments / 8;
				pfnNoise( prgNoise, noise_divisions, 1.0f );
			}
		}

		meshBuilder.End();
		pMesh.Draw();
	}

	//-----------------------------------------------------------------------------
	// Purpose: Draw the trail of a follow beam
	//-----------------------------------------------------------------------------
	public static void DrawBeamFollow( string? spritemodel, BeamTrail_t? pHead, int frame, int rendermode,
						Vector delta, Vector screen, Vector screenLast, float die,
						Vector source, int flags, float width, float amplitude,
						float freq, float[] color, float flHDRColorScale )
	{
		float fraction;
		float div;
		float vLast = 0.0f;
		float vStep = 1.0f;
		Vector last1, last2, tmp, normal;
		float[] scaledColor = new float[3];

		CEngineSprite? pSprite = Draw_SetSpriteTexture( spritemodel, frame, rendermode );
		if ( pSprite == null )
			return;

		BeamMaterial? pMaterial = pSprite.GetMaterial( rendermode );
		if ( pMaterial != null )
			SetHDRColorScale( pMaterial, flHDRColorScale );

		// UNDONE: This won't work, screen and screenLast are not valid at this point.
		// build world-space normal to screen-space direction vector
		tmp = screen - screenLast;
		// we don't need Z, we're in screen space
		tmp.Z = 0;
		tmp = VectorNormalize( tmp );

		// Build point along normal line (normal is -y, x)
		normal = CurrentViewUp() * tmp.X;
		normal = VectorMA( normal, -tmp.Y, CurrentViewRight() );

		// Make a wide line
		last1 = VectorMA( delta, width, normal );
		last2 = VectorMA( delta, -width, normal );

		div = 1.0f / amplitude;
		fraction = (die - ViewBeams.curtime) * div;

		byte[] nColor = new byte[3];
		scaledColor[0] = color[0] * fraction;
		scaledColor[1] = color[1] * fraction;
		scaledColor[2] = color[2] * fraction;
		nColor[0] = (byte)Math.Clamp( (int)(scaledColor[0] * 255.0f), 0, 255 );
		nColor[1] = (byte)Math.Clamp( (int)(scaledColor[1] * 255.0f), 0, 255 );
		nColor[2] = (byte)Math.Clamp( (int)(scaledColor[2] * 255.0f), 0, 255 );

		// Count the number of trails
		int count = 0;
		BeamTrail_t? pTraverse = pHead;
		while ( pTraverse != null )
		{
			++count;
			pTraverse = pTraverse.next;
		}

		var pRenderContext = new IMatRenderContext();
		IMesh pMesh = pRenderContext.GetDynamicMesh();
		var meshBuilder = new CMeshBuilder();
		meshBuilder.Begin( pMesh, CMeshBuilder.MATERIAL_QUADS, count, 0 );

		while ( pHead != null )
		{
			meshBuilder.Position3fv( last1 );
			meshBuilder.Color3ubv( nColor );
			meshBuilder.TexCoord2f( 0, 0.0f, 0.0f );
			meshBuilder.AdvanceVertex();

			meshBuilder.Position3fv( last2 );
			meshBuilder.Color3ubv( nColor );
			meshBuilder.TexCoord2f( 0, 1.0f, 0.0f );
			meshBuilder.AdvanceVertex();

			// Transform point into screen space
			ScreenTransform( pHead.org, out screen );

			// build world-space normal to screen-space direction vector
			tmp = screen - screenLast;
			// we don't need Z, we're in screen space
			tmp.Z = 0;
			tmp = VectorNormalize( tmp );

			// Build point along normal line (normal is -y, x)
			normal = CurrentViewUp() * tmp.X;
			normal = VectorMA( normal, -tmp.Y, CurrentViewRight() );

			// Make a wide line
			last1 = VectorMA( pHead.org, width, normal );
			last2 = VectorMA( pHead.org, -width, normal );

			vLast += vStep;	// Advance texture scroll (v axis only)

			if ( pHead.next != null )
			{
				fraction = (pHead.die - ViewBeams.curtime) * div;
				scaledColor[0] = color[0] * fraction;
				scaledColor[1] = color[1] * fraction;
				scaledColor[2] = color[2] * fraction;
				nColor[0] = (byte)Math.Clamp( (int)(scaledColor[0] * 255.0f), 0, 255 );
				nColor[1] = (byte)Math.Clamp( (int)(scaledColor[1] * 255.0f), 0, 255 );
				nColor[2] = (byte)Math.Clamp( (int)(scaledColor[2] * 255.0f), 0, 255 );
			}
			else
			{
				fraction = 0.0f;
				nColor[0] = nColor[1] = nColor[2] = 0;
			}

			meshBuilder.Position3fv( last2 );
			meshBuilder.Color3ubv( nColor );
			meshBuilder.TexCoord2f( 0, 1.0f, 1.0f );
			meshBuilder.AdvanceVertex();

			meshBuilder.Position3fv( last1 );
			meshBuilder.Color3ubv( nColor );
			meshBuilder.TexCoord2f( 0, 0.0f, 1.0f );
			meshBuilder.AdvanceVertex();

			screenLast = screen;
			pHead = pHead.next;
		}

		meshBuilder.End();
		pMesh.Draw();
	}

	/*
	P0 = start
	P1 = control
	P2 = end
	P(t) = (1-t)^2 * P0 + 2t(1-t)*P1 + t^2 * P2
	*/
	public static void DrawBeamQuadratic( Vector start, Vector control, Vector end, float width, Vector color, float scrollOffset, float flHDRColorScale )
	{
		int subdivisions = 16;

		var pRenderContext = new IMatRenderContext();
		var beamDraw = new CBeamSegDraw();
		beamDraw.Start( pRenderContext, subdivisions + 1, null );

		var seg = new BeamSeg_t();
		seg.m_flAlpha = 1.0f;

		seg.m_flWidth = width;

		float t = 0;
		float u = scrollOffset % 1;
		float dt = 1.0f / (float)subdivisions;
		for ( int i = 0; i <= subdivisions; i++, t += dt )
		{
			float omt = (1 - t);
			float p0 = omt * omt;
			float p1 = 2 * t * omt;
			float p2 = t * t;

			seg.m_vPos = p0 * start + p1 * control + p2 * end;
			seg.m_flTexCoord = u - t;

			if ( i == 0 || i == subdivisions )
			{
				// HACK: Fade out the ends a bit
				seg.m_vColor = Vector.Zero;
			}
			else
			{
				seg.m_vColor = color;
			}

			beamDraw.NextSeg( seg );
		}

		beamDraw.End();
	}
}
