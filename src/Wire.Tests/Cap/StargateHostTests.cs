using Wire.Cap.Stargate;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The stargate sim driven through real CAP entities and the game world abstraction.</summary>
public class StargateHostTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public CapEntityDevice A, B;
		public FakeEntity EA, EB;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			A = (CapEntityDevice)EntityRegistry.Create( W, "stargate_sg1" )!;
			B = (CapEntityDevice)EntityRegistry.Create( W, "stargate_sg1" )!;
			EA = (FakeEntity)Game.EntityOf( A )!; EB = (FakeEntity)Game.EntityOf( B )!;
			EA.Pos = new Vec3( 0, 0, 0 ); EA.Yaw = 0;
			EB.Pos = new Vec3( 5000, 0, 0 ); EB.Yaw = 180;
			A.GateAddr = "ABCDEF"; B.GateAddr = "GHIJKL"; A.GateGrp = B.GateGrp = "g";
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
		public void Open() { A.DialGate( "GHIJKL#", null ); Run( 14 ); }
	}

	[Fact]
	public void DialingRunsTheSequenceAndOpensBothGates()
	{
		var r = new Rig();
		r.A.DialGate( "GHIJKL#", null );
		r.Run( 2 );
		Assert.True( r.A.ActiveFlag ); Assert.False( r.A.OpenFlag );
		Assert.InRange( r.A.Chevron, 1, 6 );
		Assert.Equal( 1.0, r.A.Outputs!["Active"].Value );
		r.Run( 12 );
		Assert.True( r.A.OpenFlag ); Assert.True( r.B.OpenFlag );
		Assert.False( r.A.InboundFlag ); Assert.True( r.B.InboundFlag );
		Assert.Equal( 1.0, r.B.Outputs!["Inbound"].Value );
	}

	[Fact]
	public void UnknownAddressNeverOpens()
	{
		var r = new Rig();
		r.A.DialGate( "ZZZZZZ#", null ); r.Run( 14 );
		Assert.False( r.A.OpenFlag ); Assert.False( r.B.OpenFlag ); Assert.False( r.A.ActiveFlag );
	}

	[Fact]
	public void CloseInputShutsTheConnection()
	{
		var r = new Rig();
		r.Open();
		r.A.TriggerInput( "Close", 1.0, null ); r.Run( 3 );
		Assert.False( r.A.OpenFlag ); Assert.False( r.B.OpenFlag );
	}

	[Fact]
	public void PropThroughTheHorizonArrivesAtTheOtherGate()
	{
		var r = new Rig();
		r.Open(); r.Run( 3 ); // past the kawoosh
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 20, 0, 0 ), Velocity = new Vec3( 200, 0, 0 ), Phys = new FakePhysics() };
		r.Game.Entities[900] = prop; r.Game.Found.Add( prop );
		r.Run( 0.2 );
		Assert.True( prop.Pos.X > 4950 && prop.Pos.X < 5050, $"x={prop.Pos.X}" );
		Assert.True( prop.Velocity.X < 0 || prop.Phys.Velocity.X < 0 );
	}

	[Fact]
	public void KawooshKillsAPlayerStandingInFront()
	{
		var r = new Rig();
		var p = new FakePlayer( 901, "victim" ) { Pos = new Vec3( 60, 0, 0 ) };
		r.Game.Entities[901] = p; r.Game.Found.Add( p );
		r.A.DialGate( "GHIJKL#", null );
		r.Run( 14 );
		Assert.False( p.IsAlive );
	}

	[Fact]
	public void ClosedIrisKillsWhoComesThrough()
	{
		var r = new Rig();
		r.B.IrisToggle();
		r.Open(); r.Run( 3 );
		Assert.True( r.B.IrisOn );
		var p = new FakePlayer( 902, "walker" ) { Pos = new Vec3( 20, 0, 0 ), Velocity = new Vec3( 200, 0, 0 ) };
		r.Game.Entities[902] = p; r.Game.Found.Add( p );
		r.Run( 0.2 );
		Assert.False( p.IsAlive );
	}

	[Fact]
	public void DhdButtonsBuildTheAddressAndDial()
	{
		var r = new Rig();
		var dhd = (CapEntityDevice)EntityRegistry.Create( r.W, "dhd_sg1" )!;
		((FakeEntity)r.Game.EntityOf( dhd )!).Pos = new Vec3( 100, 100, 0 );
		foreach ( var c in "GHIJKL#" ) { dhd.TriggerInput( "Press Button", (double)c, null ); r.Run( 2 ); }
		Assert.Equal( "G,H,I,J,K,L,#", dhd.Outputs!["Pressed Buttons"].Value );
		dhd.TriggerInput( "Press Button", 13.0, null ); // enter: the red button
		r.Run( 14 );
		Assert.True( r.A.OpenFlag && r.B.OpenFlag );
		Assert.Equal( "G,H,I,J,K,L,#,DIAL", dhd.Outputs["Pressed Buttons"].Value ); // lit mirrors the open gate
		// red button again closes an outgoing gate
		dhd.Use( null, null ); r.Run( 3 );
		Assert.False( r.A.OpenFlag );
	}

	[Fact]
	public void DhdOutOfRangeDoesNothing()
	{
		var r = new Rig();
		var dhd = (CapEntityDevice)EntityRegistry.Create( r.W, "dhd_sg1" )!;
		((FakeEntity)r.Game.EntityOf( dhd )!).Pos = new Vec3( 0, 20000, 0 );
		dhd.TriggerInput( "Press Button", (double)'G', null );
		Assert.Equal( "", dhd.Outputs!["Pressed Buttons"].Value );
	}

	[Fact]
	public void WithoutAGameWorldTheStandInStateRemains()
	{
		var w = new WireWorld();
		var g = (CapEntityDevice)EntityRegistry.Create( w, "stargate_sg1" )!;
		g.DialGate( "ABC#", null );
		Assert.True( g.OpenFlag );
	}
}
