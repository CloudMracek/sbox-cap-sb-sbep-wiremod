using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Gmod;

namespace Wire.Sbox;

/// <summary>
/// The immediate mode drawing of the gate client Lua that is not an entity: render.DrawQuadEasy (the eh_closing frames eventhorizon_open /
/// eventhorizon_collapse draw over the horizon) and the particles of ParticleEmitter:Add (the smoke of stargate_kawoosh / stargate_kawoosh_movie),
/// drawn each frame with the original VMT as <see cref="GmodSourceMaterial"/> builds it, through one SceneCustomObject.
/// The particles follow CSimpleEmitter of the Source SDK (game/client/particles_simple.cpp, particle_util.h): alpha and size are lerped from start to
/// end over lifetime / dietime, the roll grows by rolldelta per second, the quad is pos +- size along the view axes (RenderParticle_ColorSizeAngle),
/// the alpha fades to 0 between 64 and 16 units in front of the camera (GetAlphaDistanceFade with the emitter's default near clip) and the particles
/// are drawn far to near. GAPS: the position is where velocity and gravity put it (<see cref="Particle.GetPos"/>; the CLuaParticle integration of
/// GMod is not public, no collision); render.DrawQuadEasy's corner order is GMod's documented rotation (counter-clockwise around the normal) on the
/// angle of the normal, the binary is not public.
/// </summary>
public sealed class GateEffectsSystem : GameObjectSystem<GateEffectsSystem>
{
	public GateEffectsSystem( Scene scene ) : base( scene ) { Listen( Stage.FinishUpdate, 41, Tick, "GateEffects" ); }

	readonly struct Sprite
	{
		public readonly Material Mat; public readonly Vector3 Pos; public readonly Color32 Col; public readonly float Size, Roll;
		public Sprite( Material m, Vector3 p, Color32 c, float s, float r ) { Mat = m; Pos = p; Col = c; Size = s; Roll = r; }
	}

	readonly List<(Material Mat, Vertex[] V)> quads = new();
	readonly List<Sprite> particles = new();
	(Material Mat, Vertex[] V)[] quadFrame = Array.Empty<(Material, Vertex[])>();
	Sprite[] particleFrame = Array.Empty<Sprite>();
	SceneCustomObject so;

	public override void Dispose()
	{
		so?.Delete();
		so = null;
		base.Dispose();
	}

	void Tick()
	{
		var client = Scene.GetSystem<GateClientSystem>()?.Existing;
		quads.Clear();
		particles.Clear();
		if ( client != null )
		{
			foreach ( var c in client.RenderCalls )
				if ( c.Name == "DrawQuadEasy" ) DrawQuadEasy( c );
			foreach ( var p in client.Particles ) Particle( p, client.CurTime );
		}
		quadFrame = quads.ToArray();
		particleFrame = particles.ToArray();
		if ( quadFrame.Length == 0 && particleFrame.Length == 0 ) { if ( so != null ) so.RenderingEnabled = false; return; }
		if ( so == null || !so.IsValid() )
		{
			so = new SceneCustomObject( Scene.SceneWorld ) { RenderOverride = Draw };
			so.Flags.IsTranslucent = true;
			so.Flags.IsOpaque = false;
			so.Flags.CastShadows = false;
		}
		var box = default( BBox );
		var first = true;
		foreach ( var (_, v) in quadFrame )
			foreach ( var x in v ) { box = first ? BBox.FromPositionAndSize( x.Position, 1 ) : box.AddPoint( x.Position ); first = false; }
		foreach ( var s in particleFrame )
		{
			var b = BBox.FromPositionAndSize( s.Pos, s.Size * 2 );
			box = first ? b : box.AddBBox( b );
			first = false;
		}
		so.Bounds = box;
		so.RenderingEnabled = true;
	}

	/// <summary>
	/// render.SetMaterial(mat) + render.DrawQuadEasy(pos, normal, width, height, color, rotation): a width x height quad centred on pos facing normal,
	/// turned rotation degrees counter-clockwise around it, with the material at the $frame the Lua set before the call.
	/// </summary>
	void DrawQuadEasy( RenderCall c )
	{
		if ( c.Material is not { } m ) return;
		var mat = GmodSourceMaterial.Get( m.Name, (int)c.TexEnd );
		if ( mat == null ) return;
		var ang = SourceMath.RotateAroundAxis( SourceMath.VectorAngles( c.B ), c.B, c.TexStart );
		var (_, right, up) = SourceMath.AngleVectors( ang );
		var r = SboxConvert.ToS( right ) * (float)( c.W / 2 );
		var u = SboxConvert.ToS( up ) * (float)( c.H / 2 );
		var p = SboxConvert.ToS( c.A );
		var n = SboxConvert.ToS( c.B );
		var col = Color32Of( c.Color.R, c.Color.G, c.Color.B, c.Color.A );
		Vertex V( Vector3 at, float s, float t ) => new( at, new Vector4( s, t, 0, 0 ), col ) { Normal = n };
		var tl = V( p - r + u, 0, 0 ); var tr = V( p + r + u, 1, 0 ); var br = V( p + r - u, 1, 1 ); var bl = V( p - r - u, 0, 1 );
		quads.Add( (mat, new[] { tl, tr, br, tl, br, bl }) );
	}

	/// <summary>One live particle as CSimpleEmitter::RenderParticles sees it (UpdateColor, UpdateAlpha, UpdateScale, m_flRoll).</summary>
	void Particle( Wire.Gmod.Particle p, double now )
	{
		if ( p.DieTime <= 0 ) return;
		var mat = GmodSourceMaterial.Get( p.Material );
		if ( mat == null ) return;
		var life = p.GetLifeTime();
		var f = life / p.DieTime;
		var alpha = ( p.StartAlpha / 255 ) + ( p.EndAlpha / 255 - p.StartAlpha / 255 ) * f;
		var size = p.StartSize + ( p.EndSize - p.StartSize ) * f;
		var roll = p.Roll + p.RollDelta * ( life - p.LifeTime );
		particles.Add( new Sprite( mat, SboxConvert.ToS( p.GetPos() ), Color32Of( p.R, p.G, p.B, alpha * 255 ), (float)size, (float)roll ) );
	}

	static Color32 Color32Of( double r, double g, double b, double a )
		=> new( (byte)Math.Clamp( Math.Round( r / 255 * 254.9 ), 0, 255 ), (byte)Math.Clamp( Math.Round( g / 255 * 254.9 ), 0, 255 ),
			(byte)Math.Clamp( Math.Round( b / 255 * 254.9 ), 0, 255 ), (byte)Math.Clamp( Math.Round( a / 255 * 254.9 ), 0, 255 ) );

	void Draw( SceneObject o )
	{
		foreach ( var (mat, v) in quadFrame )
			Graphics.Draw( v.AsSpan(), v.Length, mat, new RenderAttributes(), Graphics.PrimitiveType.Triangles );
		if ( particleFrame.Length == 0 ) return;
		var cam = Graphics.CameraPosition;
		var rot = Graphics.CameraRotation;
		Vector3 fwd = rot.Forward, right = rot.Right, up = rot.Up;
		var batch = new List<Vertex>();
		Material current = null;
		foreach ( var s in particleFrame.OrderByDescending( s => Vector3.Dot( s.Pos - cam, fwd ) ) )
		{
			var depth = Vector3.Dot( s.Pos - cam, fwd );
			var fade = depth > 64 ? 1f : depth > 16 ? ( depth - 16 ) / ( 64 - 16 ) : 0f; // GetAlphaDistanceFade( tPos, 16, 64 )
			var a = s.Col.a / 254.9f * fade;
			if ( a < 0.001f ) continue; // RenderParticle_ColorSizeAngle: don't render totally transparent particles
			if ( current != s.Mat && batch.Count > 0 ) { Flush( batch, current ); }
			current = s.Mat;
			var col = new Color32( s.Col.r, s.Col.g, s.Col.b, (byte)MathF.Round( a * 254.9f ) );
			var ( sa, ca ) = MathF.SinCos( s.Roll ); // SinCos( angle, &sa, &ca )
			var n = -fwd;
			Vertex V( float x, float y, float u, float t ) => new( s.Pos + right * ( x * s.Size ) + up * ( y * s.Size ), new Vector4( u, t, 0, 0 ), col ) { Normal = n };
			var v0 = V( -ca + sa, -sa - ca, 0, 1 );
			var v1 = V( -ca - sa, -sa + ca, 0, 0 );
			var v2 = V( ca - sa, sa + ca, 1, 0 );
			var v3 = V( ca + sa, sa - ca, 1, 1 );
			batch.Add( v0 ); batch.Add( v2 ); batch.Add( v1 ); batch.Add( v0 ); batch.Add( v3 ); batch.Add( v2 ); // the quad faces the camera (s&box culls back faces)
		}
		if ( batch.Count > 0 ) Flush( batch, current );
	}

	static void Flush( List<Vertex> batch, Material mat )
	{
		var v = batch.ToArray();
		Graphics.Draw( v.AsSpan(), v.Length, mat, new RenderAttributes(), Graphics.PrimitiveType.Triangles );
		batch.Clear();
	}
}
