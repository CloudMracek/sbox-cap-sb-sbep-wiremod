using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>A timer callback sees the world it was set in, not the one that entered last (ring_base ReadyChecks: WaitTime vs CurTime()).</summary>
public class TimerWorldTests
{
	[Fact]
	public void ATimerCallbackRunsInTheWorldItWasSetIn()
	{
		var a = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		var b = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		var ga = GmodWorld.For( a ); var gb = GmodWorld.For( b );
		for ( var i = 0; i < 200; i++ ) b.Tick(); // the other world's clock runs ahead
		ga.Enter();
		GmodWorld? seen = null; double clock = -1;
		timer.Simple( 0.1, () => { seen = GmodWorld.Current; clock = Gmod.Gmod.CurTime(); } );
		gb.Enter();
		for ( var i = 0; i < 10; i++ ) { a.Tick(); b.Tick(); } // the other world ticks in between, as the scene does
		Assert.Same( ga, seen );
		Assert.InRange( clock, 0.1, a.CurTime + 0.001 );
		Assert.True( b.CurTime > a.CurTime );
	}
}
