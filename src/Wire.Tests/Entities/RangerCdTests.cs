using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class RangerCdTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	static FakeEntity E( FakeWorld f, WireNode n ) => (FakeEntity)f.EntityOf( n )!;
	static Dictionary<string, object> S( params (string, object)[] kv ) => kv.ToDictionary( k => k.Item1, k => k.Item2 );

	static WireRanger Ranger( WireWorld w, params (string, object)[] kv )
	{
		var r = new WireRanger( w );
		r.ApplySettings( S( kv ) );
		return r;
	}

	[Fact]
	public void RangerOutputsFollowSettingsInOrder()
	{
		var (w, f) = Mk();
		var r = Ranger( w, ("range", 500.0), ("out_dist", true), ("out_pos", true), ("out_eid", true), ("out_val", true) );
		Assert.Equal( "gmod_wire_ranger", r.ClassName );
		Assert.Equal( new[] { "Dist", "Pos", "Pos X", "Pos Y", "Pos Z", "Val", "ValSize", "EntID", "Entity", "RangerData" }, r.Outputs!.Keys.ToArray() );
		Assert.Equal( "VECTOR", r.Outputs["Pos"].Type );
		Assert.Equal( "RANGER", r.Outputs["RangerData"].Type );
	}

	[Fact]
	public void RangerMissGivesFullRangeUnlessDefaultZero()
	{
		var (w, f) = Mk();
		var r = Ranger( w, ("range", 1000.0), ("out_dist", true), ("out_pos", true) );
		E( f, r ).Pos = new Vec3( 10, 0, 0 );
		Dev.Tick( w, 5 );
		Assert.Equal( 1000.0, Dev.N( r, "Dist" ) );
		Assert.Equal( 0.0, Dev.N( r, "Pos X" ) );
		var t = f.Traces.Last().Data;
		Assert.Equal( new Vec3( 10, 0, 1000 ), t.EndPos ); // straight up from the ranger
		Assert.Equal( "Max Range: 1000\nRange = 1000\nPosition = 0, 0, 0", r.OverlayText );
		var z = Ranger( w, ("range", 1000.0), ("default_zero", true), ("out_dist", true) );
		Dev.Tick( w, 5 );
		Assert.Equal( 0.0, Dev.N( z, "Dist" ) );
	}

	[Fact]
	public void RangerHitReportsEntityValuesAndSkewedBeam()
	{
		var (w, f) = Mk();
		var r = Ranger( w, ("range", 200.0), ("out_dist", true), ("out_pos", true), ("out_vel", true), ("out_col", true), ("out_eid", true), ("out_hnrm", true), ("out_val", true) );
		var target = new FakeEntity( 77, "prop_physics" ) { Velocity = new Vec3( 1, 2, 3 ), Color = new WireColor( 10, 20, 30, 40 ) };
		f.NextTrace = new TraceResult { Hit = true, Fraction = 0.25, HitPos = new Vec3( 5, 6, 7 ), HitNormal = new Vec3( 0, 0, 1 ), Entity = target };
		Dev.Set( Dev.Drive( r, "X" ), 1.0 );
		Dev.Tick( w, 5 );
		Assert.Equal( 50.0, Dev.N( r, "Dist" ) );
		Assert.Equal( new Vec3( 5, 6, 7 ), (Vec3)Dev.Out( r, "Pos" ) );
		Assert.Equal( 3.0, Dev.N( r, "Vel Z" ) );
		Assert.Equal( new Vec3( 10, 20, 30 ), (Vec3)Dev.Out( r, "Col RGB" ) );
		Assert.Equal( 40.0, Dev.N( r, "Col A" ) );
		Assert.Equal( 77.0, Dev.N( r, "EntID" ) );
		Assert.Equal( 1.0, Dev.N( r, "HitNormal Z" ) );
		Assert.Equal( 0.0, Dev.N( r, "ValSize" ) ); // the target has no wire outputs
		// X=1, Y=0: skew (1,0,1) scaled to length 200 along right/up; the fake entity's right is (0,-1,0) up (0,0,1)
		var end = f.Traces.Last().Data.EndPos;
		Assert.Equal( 0.0, end.X, 3 );
		Assert.Equal( -141.421, end.Y, 2 );
		Assert.Equal( 141.421, end.Z, 2 );
		Assert.Contains( "Color = 10, 20, 30, 40", r.OverlayText );
		Assert.Contains( "EntID = 77", r.OverlayText );
	}

	[Fact]
	public void RangerIgnoreWorldAndIgnoreList()
	{
		var (w, f) = Mk();
		var r = Ranger( w, ("range", 300.0), ("out_dist", true), ("ignore_world", true) );
		f.NextTrace = new TraceResult { Hit = true, Fraction = 0.5, HitWorld = true, HitPos = new Vec3( 1, 1, 1 ) };
		Dev.Tick( w, 5 );
		Assert.Equal( 300.0, Dev.N( r, "Dist" ) ); // a world hit counts as a miss
		var other = new FakeEntity( 90, "prop_physics" );
		Dev.Set( Dev.Drive( r, "Ignore" ), new List<object> { WireEntityRef.Of( other ), WireEntityRef.Null } );
		Dev.Tick( w, 5 );
		var filter = f.Traces.Last().Data.Filter!;
		Assert.Equal( 2, filter.Count );
		Assert.Same( other, filter[1] );
	}

	[Fact]
	public void RangerValueSelectsNumericOutputOfHitWire()
	{
		var (w, f) = Mk();
		var weight = new WireWeight( w );
		var r = Ranger( w, ("range", 100.0), ("out_val", true) );
		Dev.Set( Dev.Drive( weight, "Weight" ), 12.0 ); // no physics: Weight output stays 0
		E( f, weight ).Phys = new FakePhysics { Mass = 1 };
		Dev.Set( Dev.Drive( weight, "Weight" ), 12.0 );
		f.NextTrace = new TraceResult { Hit = true, Fraction = 0.5, Entity = E( f, weight ), HitPos = new Vec3( 1, 2, 3 ) };
		Dev.Set( Dev.Drive( r, "SelectValue" ), 1.0 );
		Dev.Tick( w, 5 );
		Assert.Equal( 1.0, Dev.N( r, "ValSize" ) );
		Assert.Equal( 12.0, Dev.N( r, "Val" ) );
		Assert.Contains( "Value = 12 ValSize = 1", r.OverlayText );
	}

	[Fact]
	public void LasReceiverLinksLaserPointerAfterHolding()
	{
		var (w, f) = Mk();
		var rcv = new WireLasReceiver( w );
		Assert.Equal( "gmod_wire_las_receiver", rcv.ClassName );
		Assert.Equal( new[] { "X", "Y", "Z", "Active", "Pos", "RangerData" }, rcv.Outputs!.Keys.ToArray() );
		var ply = Dev.Player();
		ply.LaserLinks = true;
		var re = E( f, rcv );
		ply.EyeTrace = new TraceResult { Hit = true, Entity = re };
		ply.Keys.Add( 32 );
		rcv.Use( ply, ply );
		Assert.Equal( (3, "Hold down your use key for 2 seconds to get and link a Laser Pointer."), ply.Messages.Single() );
		Dev.Tick( w, 100 );
		Assert.Empty( ply.LaserLinked ); // 1.5 s: not yet
		Dev.Tick( w, 50 );
		Assert.Same( re, ply.LaserLinked.Single() );
		Assert.Equal( (3, "Linked Successfully!"), ply.Messages[1] );
		Assert.Contains( "emit buttons/bell1.wav 75 - -", ((FakeEntity)ply.Weapons.Single()).Log );
	}

	[Fact]
	public void LasReceiverFailsWhenKeyReleasedOrNoPointer()
	{
		var (w, f) = Mk();
		var rcv = new WireLasReceiver( w );
		var ply = Dev.Player();
		ply.EyeTrace = new TraceResult { Hit = true, Entity = E( f, rcv ) };
		ply.Keys.Add( 32 );
		rcv.Use( ply, ply );
		Dev.Tick( w, 150 );
		Assert.Equal( (3, "Failed to link!"), ply.Messages[1] );
		Assert.Contains( "emit buttons/button16.wav 100 50 0.5", ply.Log );
		ply.Keys.Clear();
		rcv.Use( ply, ply );
		Dev.Tick( w, 150 );
		Assert.Equal( 3, ply.Messages.Count ); // second use only printed the hint
	}
}
