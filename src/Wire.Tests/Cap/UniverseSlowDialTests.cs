using Wire.Entities;
using Wire.Cap.Universe;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

// DialGate(addr,false) of the Universe gate: the ring rotation of the Lua (Rotation, RingTickUniverse, SetSpeed) scales with
// FrameTime(), which on the server is the tick interval. A fixed FrameTime stalled the ring at 20 ticks per second.
public class UniverseSlowDialTests
{
	[Theory]
	[InlineData( 1.0 / 66.6666 )]
	[InlineData( 0.05 )]
	public void SlowDialOpens( double tick )
	{
		var Game = new FakeWorld(); var W = new WireWorld(); W.Game = Game; W.TickInterval = tick;
		var gw = UniverseClasses.Register( W );
		var h = UniverseHost.For( W );
		var A = h.Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		var B = h.Create( new Vec3( 2000, 0, 0 ), new Ang( 0, 180, 0 ) );
		gw.Enter();
		A.SetGateAddress( "ABCDEF" ); B.SetGateAddress( "GHIJKL" );
		A.DialGate( "GHIJKL#", false );
		for ( int i = 0; i < 150 / tick && !A.IsOpen; i++ ) W.Tick();
		Assert.True( A.IsOpen );
	}
}
