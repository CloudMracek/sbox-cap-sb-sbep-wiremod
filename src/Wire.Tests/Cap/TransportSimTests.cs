using System.Linq;
using Wire.Cap.Transport;
using Xunit;

namespace Wire.Tests.Cap;

public class AtlTransporterSimTests
{
	static (AtlNetwork n, AtlNode a, AtlNode b) Pair( out TpBody inA )
	{
		var n = new AtlNetwork();
		var a = n.Add( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		var b = n.Add( new Vec3( 1000, 0, 0 ), new Ang( 0, 90, 0 ) );
		a.SetName( "lab" ); b.SetName( "bridge" );
		// inside a's box: right*50 .. forward*-70 + up*120 + right*-40 (right of yaw 0 is -y)
		inA = new TpBody( "p", new Vec3( -20, -10, 30 ) ) { IsPlayer = true, Class = "player" };
		var all = new[] { inA };
		n.FindBox = ( mn, mx ) => all.Where( x => x.Pos.X >= mn.X && x.Pos.X <= mx.X && x.Pos.Y >= mn.Y && x.Pos.Y <= mx.Y && x.Pos.Z >= mn.Z && x.Pos.Z <= mx.Z );
		return (n, a, b);
	}
	static void Run( AtlNetwork n, double from, double to ) { for ( var t = from; t <= to; t += 0.05 ) n.Update( t ); }

	[Fact]
	public void PlayerInTheCabinArrivesAtTheTargetRotated()
	{
		var (n, a, b) = Pair( out var p );
		a.Destination = "bridge";
		Assert.True( a.FindPlayer() );
		Assert.True( a.Teleport() );
		Assert.True( a.Busy && b.Busy );
		Run( n, 0, 1.0 ); Assert.Equal( 0, p.Teleports );
		Run( n, 1.0, 2 );
		Assert.Equal( 1, p.Teleports );
		// local (-20,-10,30) in a -> same local in b (yaw 90): world = b.Pos + rot90(-20,-10) = (1000+10, -20)
		Assert.Equal( 1010, p.Pos.X, 3 ); Assert.Equal( -20, p.Pos.Y, 3 ); Assert.Equal( 34, p.Pos.Z, 3 );
		Assert.Equal( 90, p.Angles.Y, 3 );
	}

	[Fact]
	public void BusyUntilTheSequenceEnds()
	{
		var (n, a, b) = Pair( out _ );
		a.Destination = "bridge"; a.Teleport();
		Assert.False( a.Teleport() );
		Run( n, 0, 4 );
		Assert.False( a.Busy ); Assert.False( b.Busy );
	}

	[Fact]
	public void OpenDoorsLengthenTheDelayAndTargetOpensItsDoors()
	{
		var (n, a, b) = Pair( out var p );
		a.DoorsOpen = true; a.Destination = "bridge";
		a.Teleport();
		Assert.False( a.DoorsOpen );
		Run( n, 0, 2.0 ); Assert.Equal( 0, p.Teleports );
		Run( n, 2.0, 2.4 ); Assert.Equal( 1, p.Teleports );
		Run( n, 2.4, 4.2 ); Assert.True( b.DoorsOpen ); p.Pos = new Vec3( 9999, 9999, 0 );
		Run( n, 4.2, 12 ); Assert.False( b.DoorsOpen ); // auto-close once the cabin is empty
	}

	[Fact]
	public void UnknownBusyOrPrivateDestinationsWarn()
	{
		var (n, a, b) = Pair( out _ );
		a.Destination = "nowhere"; Assert.False( a.Teleport() );
		a.Destination = ""; b.Private = true; Assert.False( a.Teleport() );
		Assert.Equal( 2, a.Warnings );
	}

	[Fact]
	public void LocalGroupsAndUniqueNames()
	{
		var (n, a, b) = Pair( out _ );
		Assert.False( b.SetName( "lab" ) );
		a.Local = true; b.Group = "other";
		Assert.Null( a.FindTransporter( "bridge" ) );
		b.Group = "ATL"; Assert.Same( b, a.FindTransporter( "bridge" ) );
		var c = n.Add( new Vec3( 300, 0, 0 ), new Ang( 0, 0, 0 ) );
		Assert.Same( c, a.FindTransporter( "" ) );
	}

	[Fact]
	public void PropsAreMovedUnlessProtectedOrWelded()
	{
		var (n, a, b) = Pair( out var p );
		var prop = new TpBody( "prop", new Vec3( -10, -10, 20 ) );
		var door = new TpBody( "door", new Vec3( -10, -10, 20 ) ) { Class = "func_door" };
		var welded = new TpBody( "w", new Vec3( -10, -10, 20 ) ) { ConstrainedToWorld = true };
		var all = new[] { p, prop, door, welded };
		n.FindBox = ( mn, mx ) => all;
		a.Destination = "bridge"; a.Teleport(); Run( n, 0, 3 );
		Assert.Equal( 1, prop.Teleports ); Assert.Equal( 0, door.Teleports ); Assert.Equal( 0, welded.Teleports );
	}
}

public class AsgardTransporterSimTests
{
	static AsgardTransporter Make( params TpBody[] bodies ) => new()
	{
		Find = ( pos, r ) => bodies.Where( b => (b.Pos - pos).Length <= r ),
	};

	[Fact]
	public void PlayerAtOriginAppearsAtDestinationAfterTheFade()
	{
		var p = new TpBody( "p", new Vec3( 10, 0, 0 ) ) { IsPlayer = true };
		var t = Make( p );
		Assert.True( t.Teleport( Vec3.Zero, new Vec3( 1000, 500, 0 ), 0 ) );
		t.Update( 0.5 ); Assert.Equal( 10, p.Pos.X );
		t.Update( 0.9 );
		Assert.Equal( 1010, p.Pos.X, 3 ); Assert.Equal( 500, p.Pos.Y, 3 ); Assert.Equal( 1, p.Pos.Z, 3 );
		Assert.Equal( 1, t.TargetsAtOrigin );
	}

	[Fact]
	public void PropsOnlyMoveWithTeleportEverything()
	{
		var prop = new TpBody( "prop", new Vec3( 10, 0, 0 ) );
		var t = Make( prop );
		Assert.False( t.Teleport( Vec3.Zero, new Vec3( 500, 0, 0 ), 0 ) ); Assert.Equal( "nothing", t.LastResult );
		t.TeleportEverything = true;
		Assert.True( t.Teleport( Vec3.Zero, new Vec3( 500, 0, 0 ), 0 ) ); t.Update( 1 );
		Assert.Equal( 510, prop.Pos.X, 3 );
	}

	[Fact]
	public void FrozenPartOfAContraptionBlocksIt()
	{
		var a = new TpBody( "a", new Vec3( 10, 0, 0 ) ); var b = new TpBody( "b", new Vec3( 20, 0, 0 ) ) { Moveable = false };
		a.Constrained = new() { a, b }; b.Constrained = new() { a, b };
		var t = Make( a, b ) ; t.TeleportEverything = true;
		t.Teleport( Vec3.Zero, new Vec3( 500, 0, 0 ), 0 ); t.Update( 1 );
		Assert.Equal( 10, a.Pos.X ); // a is blocked by the frozen b; b itself is also constrained to a movable part, so only b may go
	}

	[Fact]
	public void BusyTimeJammingEnergyAndWorldBounds()
	{
		var p = new TpBody( "p", new Vec3( 10, 0, 0 ) ) { IsPlayer = true };
		var t = Make( p );
		Assert.True( t.Teleport( Vec3.Zero, new Vec3( 100, 0, 0 ), 0 ) );
		Assert.False( t.Teleport( Vec3.Zero, new Vec3( 100, 0, 0 ), 2 ) ); Assert.Equal( "busy", t.LastResult );
		t.Jammers = ( _, _ ) => new[] { new Jammer( new Vec3( 50, 0, 0 ), 500, true, false, null ) };
		Assert.False( t.Teleport( Vec3.Zero, new Vec3( 100, 0, 0 ), 6 ) ); Assert.Equal( "jamming", t.LastResult );
		t.Owner = "me"; t.Jammers = ( _, _ ) => new[] { new Jammer( new Vec3( 50, 0, 0 ), 500, true, true, "me" ) };
		t.Energy = 1;
		Assert.False( t.Teleport( Vec3.Zero, new Vec3( 1000, 0, 0 ), 6 ) ); Assert.Equal( "energy", t.LastResult );
		t.Energy = 1000; t.InWorld = v => v.X < 500;
		Assert.False( t.Teleport( Vec3.Zero, new Vec3( 1000, 0, 0 ), 6 ) ); Assert.Equal( "wrong", t.LastResult );
	}

	[Fact]
	public void EnergyCostIsDistanceOverFivePerTarget()
	{
		var p = new TpBody( "p", new Vec3( 0, 0, 0 ) ) { IsPlayer = true }; var q = new TpBody( "q", new Vec3( 5, 0, 0 ) ) { IsNpc = true };
		var t = Make( p, q ); t.Energy = 1000;
		t.Teleport( Vec3.Zero, new Vec3( 500, 0, 0 ), 0 );
		Assert.Equal( 1000 - 500.0 / 5 * 2, t.Energy, 6 );
	}
}
