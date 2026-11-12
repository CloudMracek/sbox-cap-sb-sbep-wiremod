using System.Collections.Generic;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class RangerGateTests
{
	static string Lbl( string key, object o, params object?[] a ) => GateActions.Get( key )!.Label!( o, a! );

	static object Run( GateHarness h, string output = "Out" )
	{
		h.Gate.CalcOutput();
		return h.Out( output );
	}

	static object Read( string key, TraceResult? r )
	{
		var h = new GateHarness( key );
		if ( r != null ) h.Set( "A", r );
		return Run( h );
	}

	[Fact]
	public void Category() => Assert.Equal( "Ranger", GateActions.Get( "rd_trace" )!.Group );

	[Fact]
	public void TraceLine()
	{
		var w = new FakeWorld();
		var h = new GateHarness( "rd_trace", w ).Set( "Startpos", new Vec3( 1, 2, 3 ) ).Set( "Endpos", new Vec3( 1, 2, 103 ) );
		var r = (TraceResult)Run( h );
		Assert.Equal( "line", w.LastTraceKind );
		Assert.Equal( new Vec3( 1, 2, 3 ), w.LastTrace!.Start );
		Assert.Equal( new Vec3( 1, 2, 103 ), w.LastTrace.EndPos );
		Assert.Null( w.LastTrace.Filter );
		Assert.Equal( 1.0, r.Fraction );
		Assert.Equal( new Vec3( 0, 0, 1 ), r.Normal );
		Assert.Equal( "trace(Constant Value , Constant Value)", h.Gate.OverlayText.Split( '\n' )[1] );
	}

	[Fact]
	public void Fields()
	{
		var ent = new FakeEntity( 42, "prop_physics" );
		var hit = new TraceResult
		{
			Hit = true, HitWorld = false, Entity = ent, StartPos = new Vec3( 0, 0, 0 ), HitPos = new Vec3( 3, 4, 0 ),
			HitNormal = new Vec3( 0, 0, 1 ),
		};
		Assert.Equal( new Vec3( 3, 4, 0 ), Read( "rd_hitpos", hit ) );
		Assert.Equal( new Vec3( 0, 0, 1 ), Read( "rd_hitnorm", hit ) );
		Assert.Same( WireEntityRef.Of( ent ), Read( "rd_entity", hit ) );
		Assert.Equal( 0.0, Read( "rd_hitworld", hit ) );
		Assert.Equal( 1.0, Read( "rd_hit", hit ) );
		Assert.Equal( 5.0, Read( "rd_distance", hit ) );
		Assert.Equal( 1.0, Read( "rd_hitworld", new TraceResult { HitWorld = true } ) );
	}

	[Fact]
	public void StartSolid()
	{
		// Started inside a solid and left it 3/4 of the way: hitpos is the start, distance d*(1/(1-0.75)-1) = 3d.
		var r = new TraceResult { StartSolid = true, FractionLeftSolid = 0.75, StartPos = new Vec3( 1, 1, 1 ), HitPos = new Vec3( 1, 1, 3 ) };
		Assert.Equal( new Vec3( 1, 1, 1 ), Read( "rd_hitpos", r ) );
		Assert.Equal( 6.0, (double)Read( "rd_distance", r ), 12 );
	}

	[Fact]
	public void Unwired()
	{
		// An unwired RANGER is nil.
		Assert.Equal( Vec3.Zero, Read( "rd_hitpos", null ) );
		Assert.Equal( Vec3.Zero, Read( "rd_hitnorm", null ) );
		Assert.Same( WireEntityRef.Null, Read( "rd_entity", null ) );
		Assert.Equal( 0.0, Read( "rd_hitworld", null ) );
		Assert.Equal( 0.0, Read( "rd_hit", null ) );
		Assert.Equal( 0.0, Read( "rd_distance", null ) );
	}

	[Fact]
	public void Labels()
	{
		Assert.Equal( "hitpos(R) = (3,4,0)", Lbl( "rd_hitpos", new Vec3( 3.9, 4, 0 ), "R" ) );
		Assert.Equal( "hitnormal(R) = (0,0,1)", Lbl( "rd_hitnorm", new Vec3( 0, 0, 1 ), "R" ) );
		Assert.Equal( "hitentity(R) = [NULL Entity]", Lbl( "rd_entity", WireEntityRef.Null, "R" ) );
		// `Out and 1 or 0` with a number Out: always 1.
		Assert.Equal( "hitworld(R) = 1", Lbl( "rd_hitworld", 0.0, "R" ) );
		Assert.Equal( "hit(R) = 0", Lbl( "rd_hit", 0.0, "R" ) );
		Assert.Equal( "distance(R) = 5", Lbl( "rd_distance", 5.5, "R" ) );
		Assert.Equal( "hullTrace(1 2 3 → 4 5 6)", Lbl( "rd_hull_pos", null!, "1 2 3", "4 5 6" ) );
		Assert.Equal( "hullTrace(S, A, dist=0)", Lbl( "rd_hull_ang", null!, "S", "A", 0.0 ) );
	}

	[Fact]
	public void HullPos()
	{
		var w = new FakeWorld();
		var parent = new FakeEntity( 5, "prop_physics" ) { Pos = new Vec3( 100, 0, 0 ), Yaw = 90 };
		var other = new FakeEntity( 6, "prop_physics" );
		var dead = new FakeEntity( 7, "prop_physics" ) { IsValid = false };
		var h = new GateHarness( "rd_hull_pos", w )
			.Set( "StartPos", new Vec3( 10, 0, 0 ) ).Set( "EndPos", new Vec3( 0, 20, 5 ) ).Set( "Size", new Vec3( 2, 4, 6 ) )
			.Set( "Filter", new List<object> { WireEntityRef.Of( dead ), WireEntityRef.Of( other ) } )
			.Set( "Parent", WireEntityRef.Of( parent ) );
		Run( h );
		Assert.Equal( "hull", w.LastTraceKind );
		// Yaw 90: local x -> world +y, local y -> world -x.
		Assert.Equal( 100, w.LastTrace!.Start.X, 9 );
		Assert.Equal( 10, w.LastTrace.Start.Y, 9 );
		Assert.Equal( 80, w.LastTrace.EndPos.X, 9 );
		Assert.Equal( 0, w.LastTrace.EndPos.Y, 9 );
		Assert.Equal( 5, w.LastTrace.EndPos.Z, 9 );
		Assert.Equal( new Vec3( -1, -2, -3 ), w.LastTrace.Mins );
		Assert.Equal( new Vec3( 1, 2, 3 ), w.LastTrace.Maxs );
		Assert.Equal( new IGameEntity[] { other, parent }, w.LastTrace.Filter );
	}

	[Fact]
	public void HullPosNoFilter()
	{
		var w = new FakeWorld();
		var h = new GateHarness( "rd_hull_pos", w ).Set( "StartPos", new Vec3( 1, 2, 3 ) ).Set( "EndPos", new Vec3( 4, 5, 6 ) );
		Run( h );
		Assert.Equal( new Vec3( 1, 2, 3 ), w.LastTrace!.Start );
		Assert.Equal( new Vec3( 4, 5, 6 ), w.LastTrace.EndPos );
		Assert.Null( w.LastTrace.Filter ); // an empty filter becomes nil
	}

	[Fact]
	public void HullAng()
	{
		var w = new FakeWorld();
		// Distance 0 means 4096; yaw 90 points along +y.
		var h = new GateHarness( "rd_hull_ang", w ).Set( "StartPos", new Vec3( 1, 0, 0 ) ).Set( "Angle", new Ang( 0, 90, 0 ) );
		Run( h );
		Assert.Equal( 1, w.LastTrace!.EndPos.X, 9 );
		Assert.Equal( 4096, w.LastTrace.EndPos.Y, 9 );
		// Pitch is down-positive: pitch 90 traces straight down.
		h.Set( "Angle", new Ang( 90, 0, 0 ) ).Set( "Distance", 10.0 );
		Run( h );
		Assert.Equal( -10, w.LastTrace.EndPos.Z, 9 );
		// With a parent: local angle and start are taken relative to it.
		var parent = new FakeEntity( 5, "prop_physics" ) { Pos = new Vec3( 0, 0, 50 ), Yaw = 90 };
		h.Set( "Angle", new Ang( 0, 0, 0 ) ).Set( "Parent", WireEntityRef.Of( parent ) );
		Run( h );
		Assert.Equal( 0, w.LastTrace.Start.X, 9 );
		Assert.Equal( 1, w.LastTrace.Start.Y, 9 );
		Assert.Equal( 11, w.LastTrace.EndPos.Y, 9 );
		Assert.Equal( 50, w.LastTrace.EndPos.Z, 9 );
		Assert.Equal( new IGameEntity[] { parent }, w.LastTrace.Filter );
	}
}
