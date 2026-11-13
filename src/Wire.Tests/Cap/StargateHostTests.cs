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
			Game.All.Add( EA ); Game.All.Add( EB ); // ents.FindByClass of the shim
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
	public void EnteringAHorizonRaisesTheEnterEffectAtBothEnds()
	{
		var r = new Rig();
		var fx = new List<(object Src, string Name, double F)>();
		Wire.Cap.CapFxBus.For( r.W ).Raised += f => { if ( f.Name == "eh_enter" ) fx.Add( (f.Source, f.Name, f.F) ); };
		r.Open(); r.Run( 3 );
		var prop = new FakeEntity( 910, "prop_physics" ) { Pos = new Vec3( 20, 0, 0 ), Velocity = new Vec3( 200, 0, 0 ), Phys = new FakePhysics() };
		r.Game.Entities[910] = prop; r.Game.Found.Add( prop );
		r.Run( 0.2 );
		Assert.Contains( fx, x => ReferenceEquals( x.Src, r.A ) );
		Assert.Contains( fx, x => ReferenceEquals( x.Src, r.B ) );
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

	CapEntityDevice AddIris( Rig r, string cls, Vec3 pos )
	{
		var d = (CapEntityDevice)EntityRegistry.Create( r.W, cls )!;
		var fe = (FakeEntity)r.Game.EntityOf( d )!;
		fe.Pos = pos;
		r.Game.All.Add( fe ); // ents.FindByClass of the shim
		return d;
	}

	[Fact]
	public void IrisEntityIsBusyForTheAnimationAndReportsActivated()
	{
		var r = new Rig();
		var iris = AddIris( r, "stargate_iris", new Vec3( 10, 0, 0 ) );
		r.Run( 0.2 );
		iris.TriggerInput( "Activate", 1.0, null );
		Assert.True( iris.ActiveFlag ); Assert.Equal( 1.0, iris.Outputs!["Activated"].Value );
		iris.TriggerInput( "Toggle", 1.0, null ); // busy: ignored
		Assert.True( iris.ActiveFlag );
		r.Run( 3.5 );
		iris.TriggerInput( "Toggle", 1.0, null ); // still busy (3.8 s after close)
		Assert.True( iris.ActiveFlag );
		r.Run( 0.5 );
		iris.TriggerInput( "Activate", 0.0, null ); // active and 0 opens
		Assert.False( iris.ActiveFlag ); Assert.Equal( 0.0, iris.Outputs["Activated"].Value );
		iris.TriggerInput( "Activate", 0.0, null ); // inactive and 0: nothing
		r.Run( 3.7 );
		iris.TriggerInput( "Activate", 1.0, null );
		Assert.True( iris.ActiveFlag );
	}

	[Fact]
	public void ShieldVariantIsBusyOnly07Seconds()
	{
		var r = new Rig();
		var sh = AddIris( r, "goauld_iris", new Vec3( 10, 0, 0 ) );
		sh.TriggerInput( "Toggle", 1.0, null );
		Assert.True( sh.ActiveFlag );
		r.Run( 0.5 ); sh.TriggerInput( "Toggle", 1.0, null ); Assert.True( sh.ActiveFlag );
		r.Run( 0.3 ); sh.TriggerInput( "Toggle", 1.0, null ); Assert.False( sh.ActiveFlag );
	}

	[Fact]
	public void IrisEntityBlocksTheIncomingWormhole()
	{
		var r = new Rig();
		var iris = AddIris( r, "stargate_iris", new Vec3( 5000, 10, 0 ) ); // guards gate B
		r.Open(); r.Run( 3 );
		iris.TriggerInput( "Activate", 1.0, null ); r.Run( 0.3 );
		var p = new FakePlayer( 903, "walker" ) { Pos = new Vec3( 20, 0, 0 ), Velocity = new Vec3( 200, 0, 0 ) };
		r.Game.Entities[903] = p; r.Game.Found.Add( p );
		r.Run( 0.2 );
		Assert.False( p.IsAlive );
	}

	[Fact]
	public void UnattendedIrisOpensAfterFifteenSecondsOfIrisProtection()
	{
		var r = new Rig();
		var iris = AddIris( r, "stargate_iris", new Vec3( 10, 0, 0 ) );
		iris.TriggerInput( "Activate", 1.0, null );
		r.Run( 14 ); Assert.True( iris.ActiveFlag );
		r.Run( 2 ); Assert.False( iris.ActiveFlag );
	}

	[Fact]
	public void IrisComputerClosesOnIncomingWormholeAndOpensForAKnownCode()
	{
		var r = new Rig();
		var iris = AddIris( r, "stargate_iris", new Vec3( 5000, 10, 0 ) );
		var pc = (CapIrisComputer)AddIris( r, "iris_computer", new Vec3( 5000, 200, 0 ) );
		var ic = Wire.Cap.Weapons.SwepHost.For( r.W ).ComputerOf( pc )!;
		ic.Codes["1234"] = "SG-1";
		pc.TriggerInput( "Auto-close", 1.0, null );
		r.A.DialGate( "GHIJKL#", null ); r.Run( 14 );
		Assert.True( iris.ActiveFlag );
		Assert.Equal( 1.0, pc.Outputs!["Incoming Wormhole"].Value ); Assert.Equal( 1.0, pc.Outputs["Iris Active"].Value );
		r.Run( 4 );
		Assert.Equal( 0, ic.RecieveIrisCode( "9999" ) );
		Assert.True( iris.ActiveFlag );
		r.Run( 4.5 ); // code busy resets
		Assert.Equal( 1, ic.RecieveIrisCode( "1234" ) );
		Assert.False( iris.ActiveFlag );
		Assert.Equal( 1.0, pc.Outputs["Busy"].Value );
		Assert.Equal( -1, ic.RecieveIrisCode( "1234" ) );
		r.Run( 5 );
		Assert.Equal( 0.0, pc.Outputs["Busy"].Value );
	}

	[Fact]
	public void IrisComputerWireControlsTheIris()
	{
		var r = new Rig();
		var iris = AddIris( r, "stargate_iris", new Vec3( 10, 0, 0 ) );
		var pc = (CapIrisComputer)AddIris( r, "iris_computer", new Vec3( 10, 300, 0 ) );
		pc.TriggerInput( "Iris Control", 1.0, null );
		Assert.True( iris.ActiveFlag );
		r.Run( 1 ); Assert.Equal( 1.0, pc.Outputs!["Iris Active"].Value );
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

	[Fact]
	public void SupergateLightsSegmentsThenOpens()
	{
		var w = new WireWorld(); var game = new FakeWorld(); w.Game = game; w.TickInterval = 0.05;
		var a = (CapEntityDevice)EntityRegistry.Create( w, "stargate_supergate" )!;
		var b = (CapEntityDevice)EntityRegistry.Create( w, "stargate_supergate" )!;
		((FakeEntity)game.EntityOf( b )!).Pos = new Vec3( 20000, 0, 0 );
		a.GateAddr = "ABCDEF"; b.GateAddr = "GHIJKL"; a.GateGrp = b.GateGrp = "g";
		a.DialGate( "GHIJKL#", null );
		for ( int i = 0; i < 3 / 0.05; i++ ) w.Tick();
		Assert.InRange( a.Outputs!["Active Segment"].Value is double d ? d : -1, 35, 48 );
		Assert.False( a.OpenFlag );
		for ( int i = 0; i < 30 / 0.05; i++ ) w.Tick();
		Assert.True( a.OpenFlag ); Assert.True( b.OpenFlag );
	}
}
