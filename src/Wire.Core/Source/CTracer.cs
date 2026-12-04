using System;
using System.Collections.Generic;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// c_tracer.cpp (Source SDK 2013 client): tracer quads in view space (x right, y up, -z forward). CMeshBuilder is the vertex list of ParticleDraw.

public static class CTracer
{
	// Clips the tracer to the near plane
	static bool ClipTracer( Vector start, Vector delta, out Vector clippedStart, out Vector clippedDelta )
	{
		clippedStart = start;
		clippedDelta = delta;

		// dist1 = start dot forward - origin dot forward
		// dist2 = (start + delta ) dot forward - origin dot forward
		// in camera space this is -start[2] since origin = 0 and vecForward = (0, 0, -1)
		float dist1 = -start.Z;
		float dist2 = dist1 - delta.Z;

		// Clipped, skip this tracer
		if ( dist1 <= 0 && dist2 <= 0 )
			return true;

		// Needs to be clipped
		if ( dist1 <= 0 || dist2 <= 0 )
		{
			float fraction = dist2 - dist1;

			// Too close to clipping plane
			if ( fraction < 1e-3 && fraction > -1e-3 )
				return true;

			fraction = -dist1 / fraction;

			if ( dist1 <= 0 )
			{
				clippedStart = start + fraction * delta;
			}
			else
			{
				clippedDelta = delta * fraction;
			}
		}

		return false;
	}

	// Computes the four verts to draw the tracer with
	public static bool Tracer_ComputeVerts( Vector start, Vector delta, float width, Vector[] pVerts )
	{
		// Clip the tracer
		if ( ClipTracer( start, delta, out Vector clippedStart, out Vector clippedDelta ) )
			return false;

		// Figure out direction in camera space of the normal
		Vector normal = Vector.Cross( clippedDelta, clippedStart );

		// don't draw if they are parallel
		float sqLength = Vector.Dot( normal, normal );
		if ( sqLength < 1e-3 )
			return false;

		// Resize the normal to be appropriate based on the width
		normal *= 0.5f * width / MathF.Sqrt( sqLength );

		pVerts[0] = clippedStart - normal;
		pVerts[1] = clippedStart + normal;

		pVerts[2] = pVerts[0] + clippedDelta;
		pVerts[3] = pVerts[1] + clippedDelta;

		return true;
	}

	static byte Ub( float f ) => (byte)Math.Clamp( (int)(f * 255.0f), 0, 255 );

	// color: Color4fv (null: Color4ub 255 x4)
	public static void Tracer_Draw( CMeshBuilder pMeshBuilder, Vector start, Vector delta, float width, float[] color, float startV = 0.0f, float endV = 1.0f )
	{
		// Clip the tracer
		Vector[] verts = new Vector[4];
		if ( !Tracer_ComputeVerts( start, delta, width, verts ) )
			return;

		void Col() { if ( color != null ) pMeshBuilder.Color4ub( Ub( color[0] ), Ub( color[1] ), Ub( color[2] ), Ub( color[3] ) ); else pMeshBuilder.Color4ub( 255, 255, 255, 255 ); }

		// NOTE: Gotta get the winding right so it's not backface culled
		// (we need to turn of backface culling for these bad boys)
		pMeshBuilder.Position3f( verts[0].X, verts[0].Y, verts[0].Z );
		pMeshBuilder.TexCoord2f( 0, 0.0f, startV );
		Col();
		pMeshBuilder.AdvanceVertex();

		pMeshBuilder.Position3f( verts[1].X, verts[1].Y, verts[1].Z );
		pMeshBuilder.TexCoord2f( 0, 1.0f, startV );
		Col();
		pMeshBuilder.AdvanceVertex();

		pMeshBuilder.Position3f( verts[3].X, verts[3].Y, verts[3].Z );
		pMeshBuilder.TexCoord2f( 0, 1.0f, endV );
		Col();
		pMeshBuilder.AdvanceVertex();

		pMeshBuilder.Position3f( verts[2].X, verts[2].Y, verts[2].Z );
		pMeshBuilder.TexCoord2f( 0, 0.0f, endV );
		Col();
		pMeshBuilder.AdvanceVertex();
	}

	// draw a tracer.
	public static void Tracer_Draw( ParticleDraw pDraw, Vector start, Vector delta, float width, float[] color, float startV = 0.0f, float endV = 1.0f )
	{
		Tracer_Draw( pDraw.GetMeshBuilder(), start, delta, width, color, startV, endV );
	}
}
