using Wire.Cap.Ents;
using Wire.Cap.GateExtras;
using Wire.Entities;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

public class DestinyTimerTests
{
	[Fact]
	public void CountsDownThreeSecondsAndRaisesEnd()
	{
		var w = new WireWorld();
		GateExtrasClasses.Register( w ).Enter();
		var t = (DestinyTimerEntity)ents.Create( "destiny_timer" );
		t.Spawn();
		t.TriggerInput( "Seconds", 3.0 );
		t.TriggerInput( "Reset", 1.0 );
		t.Think();
		Assert.Equal( 3, t.Seconds );
		Assert.Equal( 3, t.GetNetworkedInt( "time", -1 ) );
		t.TriggerInput( "Count", 1.0 );
		var n = 0;
		while ( t.Count && n++ < 200 ) t.Think();
		Assert.False( t.Count );
		Assert.Equal( 1.0, System.Convert.ToDouble( t.GetWire( "End", 0.0, true ) ) );
		Assert.Equal( 0, t.GetNetworkedInt( "time", -1 ) );
		Assert.InRange( n, 30, 41 );
	}

	[Fact]
	public void CountUpStopsAtTheSetTime()
	{
		var w = new WireWorld();
		GateExtrasClasses.Register( w ).Enter();
		var t = (DestinyTimerEntity)ents.Create( "destiny_timer" );
		t.Spawn();
		t.TriggerInput( "Seconds", 2.0 );
		t.TriggerInput( "Count Up", 1.0 );
		t.Think();
		Assert.Equal( 2, t.GetNWInt( "maxtime", -1 ) );
		t.TriggerInput( "Count", 1.0 );
		var n = 0;
		while ( t.Count && n++ < 200 ) t.Think();
		Assert.Equal( 1.0, System.Convert.ToDouble( t.GetWire( "End", 0.0, true ) ) );
		Assert.Equal( 2, t.GetNetworkedInt( "time", -1 ) );
	}

	[Fact]
	public void ToMinutesSecondsFormats()
	{
		Assert.Equal( "01:05", gmstring.ToMinutesSeconds( 65 ) );
	}
}
