using Wire.Cap.Stargate;
using Xunit;

namespace Wire.Tests.Cap;

public class StargateSimTests
{
	static (SgNetwork n, SgGate a, SgGate b) Pair()
	{
		var n = new SgNetwork();
		var a = n.Add( "A", GateKind.Sg1, "ABCDEF", new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ), "g" );
		var b = n.Add( "B", GateKind.Sg1, "GHIJKL", new Vec3( 5000, 0, 0 ), new Ang( 0, 180, 0 ), "g" );
		return (n, a, b);
	}

	[Fact]
	public void DialOpensBothGatesAfterSequence()
	{
		var (n, a, b) = Pair();
		n.Update( 0 );
		Assert.True( a.Dial( "GHIJKL#" ) );
		n.Run( 0.1, 5 );
		Assert.False( a.IsOpen );
		n.Run( 5, 10 );
		Assert.True( a.IsOpen ); Assert.True( b.IsOpen );
		Assert.True( b.Inbound ); Assert.Same( b, a.Partner );
	}

	[Fact]
	public void UnknownAddressFails()
	{
		var (n, a, _) = Pair();
		a.Dial( "ZZZZZZ#" );
		n.Run( 0, 12 );
		Assert.False( a.IsOpen );
		Assert.Equal( "no gate", a.DialFailReason );
	}

	[Fact]
	public void BusyTargetFails()
	{
		var (n, a, b) = Pair();
		var c = n.Add( "C", GateKind.Sg1, "MNOPQR", new Vec3( 0, 5000, 0 ), new Ang( 0, 0, 0 ), "g" );
		a.Dial( "GHIJKL#" ); n.Run( 0, 12 );
		c.Dial( "GHIJKL#" ); n.Run( 12, 24 );
		Assert.Equal( "busy", c.DialFailReason ); Assert.True( a.IsOpen );
	}

	[Fact]
	public void AbortDuringDialCancels()
	{
		var (n, a, b) = Pair();
		a.Dial( "GHIJKL#" ); n.Run( 0, 3 );
		a.Abort(); n.Run( 3, 15 );
		Assert.False( a.IsOpen ); Assert.False( b.IsOpen );
	}

	[Fact]
	public void CloseShutsBothSides()
	{
		var (n, a, b) = Pair();
		a.Dial( "GHIJKL#" ); n.Run( 0, 12 );
		a.Abort(); n.Run( 12, 20 );
		Assert.Equal( SgStatus.Idle, a.Status ); Assert.Equal( SgStatus.Idle, b.Status );
	}

	[Fact]
	public void BodyTeleportsThroughHorizon()
	{
		var (n, a, b) = Pair();
		var body = new SgBody( "prop", new Vec3( 20, 0, 0 ), new Vec3( -200, 0, 0 ) );
		n.Bodies = ( p, _ ) => (p - a.Pos).Length < 1000 ? new[] { body } : System.Array.Empty<SgBody>();
		a.Dial( "GHIJKL#" ); n.Run( 0, 12 );
		body.Alive = true; body.Dissolved = false; body.Pos = new Vec3( 20, 0, 0 );
		n.Update( 12.5 );
		Assert.Equal( 1, body.Teleports );
		Assert.True( (body.Pos - b.Pos).Length < 200 );
	}

	[Fact]
	public void KawooshKillsBodyInFront()
	{
		var (n, a, b) = Pair();
		var body = new SgBody( "victim", new Vec3( 60, 0, 0 ), Vec3.Zero ) { IsNpc = true };
		n.Bodies = ( p, r ) => (p - a.Pos).Length < 1000 ? new[] { body } : System.Array.Empty<SgBody>();
		a.Dial( "GHIJKL#" ); n.Run( 0, 9.5 );
		Assert.False( body.Alive );
	}

	[Fact]
	public void IrisOnTargetBlocksTeleport()
	{
		var (n, a, b) = Pair();
		b.Iris = new SgIris( b.Pos ) { Activated = true };
		var body = new SgBody( "p", new Vec3( 20, 0, 0 ), new Vec3( -200, 0, 0 ) ) { IsPlayer = true };
		n.Bodies = ( p, _ ) => (p - a.Pos).Length < 1000 ? new[] { body } : System.Array.Empty<SgBody>();
		a.Dial( "GHIJKL#" ); n.Run( 0, 12 );
		body.Alive = true; body.Pos = new Vec3( 20, 0, 0 );
		n.Update( 12.5 );
		Assert.False( body.Alive ); Assert.Equal( 0, body.Teleports ); Assert.Equal( 1, b.Iris.Hits );
	}

	[Fact]
	public void DhdDialsGate()
	{
		var (n, a, b) = Pair();
		var dhd = new SgDhd( a, new Vec3( 100, 0, 0 ) );
		double t = 0;
		foreach ( var c in "GHIJKL#" ) { Assert.True( dhd.Press( c ), c.ToString() ); n.Run( t, t + 2 ); t += 2; }
		Assert.True( dhd.Dial() );
		n.Run( t, t + 14 ); t += 14;
		Assert.True( b.IsOpen );
		Assert.True( dhd.Dial() );     // red button closes
		n.Run( t, t + 8 );
		Assert.False( a.IsOpen );
	}

	[Fact]
	public void GroupSystemSeparatesGroups()
	{
		var n = new SgNetwork();
		var a = n.Add( "A", GateKind.Sg1, "ABCDEF", Vec3.Zero, new Ang( 0, 0, 0 ), "x" );
		n.Add( "B", GateKind.Sg1, "GHIJKL", new Vec3( 5000, 0, 0 ), new Ang( 0, 180, 0 ), "y" );
		a.Dial( "GHIJKL#" ); n.Run( 0, 12 );
		Assert.False( a.IsOpen );
	}

	[Fact]
	public void SlowDialStopsTheRingOnEachSymbol()
	{
		var (n, a, b) = Pair();
		var fx = new System.Collections.Generic.List<string>();
		n.OnFx = ( g, name, f, id ) => fx.Add( name );
		n.Update( 0 );
		Assert.True( a.Dial( "GHIJKL#", true ) );
		string addr = "GHIJKL#";
		int seen = 0;
		for ( double t = 0.01; t < 300 && !a.IsOpen; t += 0.01 )
		{
			n.Update( t );
			if ( a.Chevrons > seen )
			{
				seen = a.Chevrons;
				// the chevron lights 1.7 s after the ring came to rest on the symbol: it sits exactly on its angle
				Assert.Equal( RingMotor.SymbolAngle( addr[seen - 1] ), a.Ring.Angle, 1.5 ); // the lock chevron drops while the ring still coasts out
				if ( seen < 7 ) Assert.Equal( 0, a.Ring.Speed, 3 );
			}
		}
		Assert.True( a.IsOpen ); Assert.True( b.IsOpen );
		Assert.Equal( 7, seen );
		Assert.Contains( "sg_ring", fx ); Assert.Contains( "sg_c7", fx );
		Assert.Equal( 0b1111111, a.ChevMask );
	}

	[Fact]
	public void RingDirectionFlipsPerSymbolAndFirstTurnsDown()
	{
		var m = new RingMotor();
		Assert.Equal( -1, m.Dir );
		m.Reverse(); Assert.Equal( 1, m.Dir );
		m.Start(); for ( int i = 0; i < 100; i++ ) m.Step( 0.01 );
		Assert.True( m.Angle > 300 ); // r decreased from 0 (wrapped)
		Assert.True( m.Speed <= 30 );
	}
}

public class DhdPickTests
{
	[Fact]
	public void PicksTheButtonOnItsOwnDirection()
	{
		foreach ( var (cls, city) in new[] { ("dhd_sg1", false), ("dhd_concept", false), ("dhd_city", true) } )
		{
			var set = DhdLayouts.For( cls );
			foreach ( var group in new[] { true, false } )
			foreach ( var (k, v) in group ? set.Group : set.Galaxy )
			{
				var got = DhdLayouts.Pick( set, group, v, city );
				if ( got != k ) Assert.True( false, $"{cls} {group} {k} -> {got}" );
			}
		}
	}
	[Fact]
	public void FarOffAimPicksNothing() => Assert.Null( DhdLayouts.Pick( DhdLayouts.Base, true, new Vec3( 100, 100, -100 ) ) );
}

public class DhdMenuTests
{
	static (SgNetwork, SgGate, SgGate, SgGate) Net3()
	{
		var n = new SgNetwork();
		var a = n.Add( "A", GateKind.Sg1, "ABCDEF", Vec3.Zero, new Ang( 0, 0, 0 ), "M@" );
		var b = n.Add( "Bee", GateKind.Sg1, "GHIJKL", new Vec3( 5000, 0, 0 ), new Ang( 0, 180, 0 ), "M@" );
		var c = n.Add( "Peg", GateKind.Atlantis, "MNOPQR", new Vec3( 9000, 0, 0 ), new Ang( 0, 180, 0 ), "P@" );
		return (n, a, b, c);
	}

	[Fact]
	public void ListsGatesWithTheGroupSuffixOfOtherGroups()
	{
		var (n, a, _, _) = Net3();
		var rows = DhdMenu.Rows( n, a, "" );
		Assert.Equal( 2, rows.Count );
		Assert.Contains( rows, r => r.Address == "GHIJKL" && r.Glyphs == "GHIJKL#" && r.Group == "Milky Way" && r.Name == "Bee" );
		Assert.Contains( rows, r => r.Address == "MNOPQRP" && r.Glyphs == "MNOPQRP#" && r.Group == "Pegasus" );
		Assert.Single( DhdMenu.Rows( n, a, "bee" ) );
	}

	[Fact]
	public void DialsAnotherGroupWithTheListedAddress()
	{
		var (n, a, _, c) = Net3();
		Assert.Same( c, n.FindGate( a, "MNOPQRP#" ) );
		Assert.Null( n.FindGate( a, "MNOPQR#" ) );
		a.Dial( "MNOPQRP#" ); n.Run( 0, 14 );
		Assert.True( c.IsOpen );
	}
}

public class DhdMenuInputTests
{
	[Fact]
	public void FiltersLikeTheAddressField()
	{
		Assert.Equal( "ABC12@", DhdMenu.Filter( "abc-1 2@a", true, false, 9 ) );
		Assert.Equal( "ABCDEF", DhdMenu.Filter( "abcdefghi", true, true, 6 ) );
		Assert.Equal( "ABC", DhdMenu.Filter( "ab#c", true, true, 9 ).Replace( "#", "" ) );
		Assert.Equal( "ABCDEF@", DhdMenu.Filter( "abcdef@xyz", false, false, 9 ) );
		Assert.Equal( "ABCDEF", DhdMenu.Filter( "abc0def", false, false, 9 ) );
	}
	[Fact]
	public void DialStringAppendsTheOrigin()
	{
		Assert.Equal( "GHIJKL#", DhdMenu.DialString( "ghijkl" ) );
		Assert.Equal( "ABCDEFM@#", DhdMenu.DialString( "ABCDEFM@" ) );
		Assert.Equal( "ABCDEFSGI", DhdMenu.DialString( "ABCDEFSGI" ) );
	}
}
