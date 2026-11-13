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
		foreach ( var c in "GHIJKL" ) Assert.True( dhd.Press( c ) );
		Assert.True( dhd.Dial() );
		n.Run( 0, 12 );
		Assert.True( b.IsOpen );
		Assert.True( dhd.Dial() );     // red button closes
		n.Run( 12, 20 );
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
}
