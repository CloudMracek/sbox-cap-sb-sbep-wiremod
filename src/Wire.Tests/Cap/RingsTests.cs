using Wire.Cap.Rings;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Cap;

public class RingSimTests
{
	static (RingNetwork n, RingNode a, RingNode b) Pair()
	{
		var n = new RingNetwork();
		var a = n.Add( "ring_base_ancient", new Vec3( 0, 0, 0 ), "123" );
		var b = n.Add( "ring_base_ancient", new Vec3( 1000, 0, 0 ), "456" );
		return (n, a, b);
	}
	static void Run( RingNetwork n, double from, double to ) { for ( var t = from; t <= to; t += 0.05 ) n.Update( t ); }

	[Fact]
	public void BodyAtTheEndOfOneRingArrivesAtTheOther()
	{
		var (n, a, b) = Pair();
		var body = new RingBody( "ent", new Vec3( 10, 5, 52 ) );
		n.Find = ( p, r ) => (body.Pos - p).Length <= r ? new[] { body } : System.Array.Empty<RingBody>();
		n.Now = 0; Assert.True( a.Dial( "456" ) );
		Assert.True( a.Busy && b.Busy );
		Run( n, 0, 2 ); Assert.Equal( 0, body.Teleports );
		Run( n, 2, 6 );
		Assert.Equal( 1, body.Teleports );
		Assert.Equal( 1010, body.Pos.X, 3 ); Assert.Equal( 5, body.Pos.Y, 3 ); Assert.Equal( 52, body.Pos.Z, 3 );
	}

	[Fact]
	public void BothEndsSwapTheirContentsOnce()
	{
		var (n, a, b) = Pair();
		var x = new RingBody( "x", new Vec3( 0, 0, 50 ) ); var y = new RingBody( "y", new Vec3( 1000, 0, 50 ) );
		n.Find = ( p, r ) => new[] { x, y }.Where2( e => (e.Pos - p).Length <= r );
		a.Dial( "456" ); Run( n, 0, 6 );
		Assert.Equal( 1000, x.Pos.X, 3 ); Assert.Equal( 0, y.Pos.X, 3 );
		Assert.Equal( 1, x.Teleports ); Assert.Equal( 1, y.Teleports );
	}

	[Fact]
	public void ProtectedEntitiesAndRingPartsStay()
	{
		var (n, a, _) = Pair();
		var door = new RingBody( 1, new Vec3( 0, 0, 50 ) ) { Class = "func_door" };
		var gate = new RingBody( 2, new Vec3( 0, 0, 50 ) ) { Class = "stargate_sg1" };
		var parented = new RingBody( 3, new Vec3( 0, 0, 50 ) ) { Parented = true };
		var nophys = new RingBody( 4, new Vec3( 0, 0, 50 ) ) { HasPhysics = false };
		var nt = new RingBody( 5, new Vec3( 0, 0, 50 ) ) { NotTeleportable = true };
		var welded = new RingBody( 6, new Vec3( 0, 0, 50 ) ) { ConstrainedToWorld = true };
		var ok = new RingBody( 7, new Vec3( 0, 0, 50 ) );
		n.Find = ( p, r ) => new[] { door, gate, parented, nophys, nt, welded, ok };
		a.Dial( "456" ); Run( n, 0, 6 );
		foreach ( var b in new[] { door, gate, parented, nophys, nt, welded } ) Assert.Equal( 0, b.Teleports );
		Assert.Equal( 1, ok.Teleports );
	}

	[Fact]
	public void PlayersOnlyModeSkipsProps()
	{
		var (n, a, _) = Pair();
		n.PlayersOnly = true;
		var prop = new RingBody( 1, new Vec3( 0, 0, 50 ) ); var ply = new RingBody( 2, new Vec3( 0, 0, 50 ) ) { IsPlayer = true, Class = "player" };
		n.Find = ( p, r ) => new[] { prop, ply };
		a.Dial( "456" ); Run( n, 0, 6 );
		Assert.Equal( 0, prop.Teleports ); Assert.Equal( 1, ply.Teleports );
	}

	[Fact]
	public void RingsAreBusyThenFreeAgain()
	{
		var (n, a, b) = Pair();
		a.Dial( "456" );
		Assert.False( a.WireUsable ); Assert.True( b.Busy );
		Assert.False( a.Dial( "456" ) );
		Run( n, 0, 15 );
		Assert.True( a.WireUsable ); Assert.True( b.WireUsable );
	}

	[Fact]
	public void UnknownBusyOrNonNumericAddressFails()
	{
		var (n, a, b) = Pair();
		Assert.False( a.Dial( "999" ) ); Assert.False( a.Busy );
		Assert.False( a.Dial( "abc" ) ); Assert.False( a.Busy );
		b.Busy = true; Assert.False( a.Dial( "456" ) );
		Assert.Equal( 3, n.Failures );
	}

	[Fact]
	public void DialClosestPicksNearestFreeRing()
	{
		var n = new RingNetwork();
		var a = n.Add( "ring_base", new Vec3( 0, 0, 0 ) );
		var far = n.Add( "ring_base", new Vec3( 3000, 0, 0 ) );
		var near = n.Add( "ring_base", new Vec3( 500, 0, 0 ) );
		a.Dial( "" );
		Assert.True( near.Busy ); Assert.False( far.Busy );
	}

	[Fact]
	public void AddressesAreUniqueDigitsOnly()
	{
		var (_, a, b) = Pair();
		Assert.False( b.SetAddress( "123" ) ); Assert.Equal( "456", b.Address );
		Assert.True( a.SetAddress( "7a8b9" ) ); Assert.Equal( "789", a.Address );
	}

	[Fact]
	public void RemovedPartnerReturnsTheRings()
	{
		var (n, a, b) = Pair();
		a.Dial( "456" ); Run( n, 0, 1 );
		n.Remove( b ); Run( n, 1, 12 );
		Assert.True( a.WireUsable );
	}

	[Fact]
	public void BodyIsLiftedToTheFloorBelowTheLanding()
	{
		var (n, a, b) = Pair();
		var body = new RingBody( 1, new Vec3( 0, 0, 50 ) );
		n.Find = ( p, r ) => (body.Pos - p).Length <= r ? new[] { body } : System.Array.Empty<RingBody>();
		n.Floor = ( s, e ) => new Vec3( s.X, s.Y, 48 );
		a.Dial( "456" ); Run( n, 0, 6 );
		Assert.Equal( 52, body.Pos.Z, 3 );
	}
}

static class Ext
{
	public static RingBody[] Where2( this RingBody[] a, System.Func<RingBody, bool> f ) => System.Array.FindAll( a, e => f( e ) );
}

public class RingsHostTests
{
	[Fact]
	public void DeviceDialTeleportsAPropThroughTheGameWorld()
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var a = (CapEntityDevice)EntityRegistry.Create( w, "ring_base_goauld" )!;
		var b = (CapEntityDevice)EntityRegistry.Create( w, "ring_base_goauld" )!;
		((FakeEntity)game.EntityOf( a )!).Pos = new Vec3( 0, 0, 0 );
		((FakeEntity)game.EntityOf( b )!).Pos = new Vec3( 2000, 0, 0 );
		((ICapDevice)a).RingAddress = "11"; ((ICapDevice)b).RingAddress = "22";
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 5, 0, 55 ), Phys = new FakePhysics() };
		game.Entities[900] = prop; game.Found.Add( prop );
		a.TriggerInput( "Dial Address", "22", null );
		Assert.Equal( 0.0, a.Outputs!["Usable"].Value );
		Assert.Equal( 1.0, b.Outputs!["Active"].Value );
		for ( int i = 0; i < 160; i++ ) w.Tick();
		Assert.Equal( 2005, prop.Pos.X, 2 ); Assert.Equal( 55, prop.Pos.Z, 2 );
		for ( int i = 0; i < 100; i++ ) w.Tick();
		Assert.Equal( 1.0, a.Outputs["Usable"].Value );
	}

	static (WireWorld w, CapEntityDevice a, CapEntityDevice b, CapEntityDevice panel) PanelSetup( string panelClass = "ring_panel_ancient" )
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var a = (CapEntityDevice)EntityRegistry.Create( w, "ring_base_ancient" )!;
		var b = (CapEntityDevice)EntityRegistry.Create( w, "ring_base_ancient" )!;
		var panel = (CapEntityDevice)EntityRegistry.Create( w, panelClass )!;
		((FakeEntity)game.EntityOf( a )!).Pos = new Vec3( 0, 0, 0 );
		((FakeEntity)game.EntityOf( b )!).Pos = new Vec3( 2000, 0, 0 );
		((FakeEntity)game.EntityOf( panel )!).Pos = new Vec3( 100, 0, 0 );
		((ICapDevice)a).RingAddress = "11"; ((ICapDevice)b).RingAddress = "22";
		return (w, a, b, panel);
	}

	[Fact]
	public void PanelButtonsTypeAnAddressAndDialDials()
	{
		var (w, a, b, panel) = PanelSetup();
		var host = RingsHost.For( w );
		Assert.Equal( RingPanelUse.Pressed, host.PanelUse( panel, "2" ) );
		var p = host.PanelOf( panel )!;
		Assert.Equal( "2", p.AddressText );
		for ( int i = 0; i < 12; i++ ) w.Tick();
		host.PanelUse( panel, "2" ); // a digit is only taken once
		Assert.Equal( "2", p.AddressText );
		host.PanelUse( panel, "DIAL" );
		Assert.Equal( 1.0, a.Outputs!["Usable"].Value ); // no ring has address 2: the dial fails and nothing moves
		Assert.Equal( 1.0, b.Outputs!["Usable"].Value );
	}

	[Fact]
	public void PanelWithoutAimOpensTheMenuAndDialsTheTypedAddress()
	{
		var (w, a, b, panel) = PanelSetup();
		var host = RingsHost.For( w );
		Assert.Equal( RingPanelUse.Menu, host.PanelUse( panel, null ) );
		Assert.True( host.PanelDial( panel, "22" ) );
		Assert.Equal( 0.0, a.Outputs!["Usable"].Value );
		Assert.Equal( 1.0, b.Outputs!["Active"].Value );
	}

	[Fact]
	public void PanelAimingPicksTheButtonUnderTheCrosshair()
	{
		Assert.Equal( "DIAL", RingPanel.Aiming( "ring_panel_ancient", new Vec3( 1.53, 0.2, 8.0 ) ) );
		Assert.Equal( "8", RingPanel.Aiming( "ring_panel_ancient", new Vec3( 1.53, 2.5, 4.6 ) ) );
		Assert.Null( RingPanel.Aiming( "ring_panel_goauld", new Vec3( 2.55, 0, 0 ) ) );
	}

	[Fact]
	public void WireUnusableBlocksDialAndClosestDials()
	{
		var (w, a, b, _) = PanelSetup();
		a.TriggerInput( "UnUsable", 1.0, null );
		Assert.Equal( 0.0, a.Outputs!["Usable"].Value );
		a.TriggerInput( "Dial Closest", 1.0, null );
		Assert.Equal( 1.0, b.Outputs!["Usable"].Value );
		a.TriggerInput( "UnUsable", 0.0, null );
		a.TriggerInput( "Dial Closest", 1.0, null );
		Assert.Equal( 0.0, b.Outputs["Usable"].Value );
	}
}
