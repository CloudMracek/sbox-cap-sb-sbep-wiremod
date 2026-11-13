using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class HoloTests
{
	static (WireWorld W, FakeWorld F, WireHoloEmitter E) Mk()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var e = new WireHoloEmitter( w );
		Assert.Equal( "gmod_wire_holoemitter", e.ClassName );
		return (w, f, e);
	}

	[Fact]
	public void PointsAreAddedOnChangeAndBroadcastEveryInterval()
	{
		var (w, f, e) = Mk();
		Assert.Equal( "Holo Emitter", e.OverlayText );
		var x = Dev.Drive( e, "X" );
		Dev.Set( x, 5.0 );
		Dev.Set( x, 5.0 ); // unchanged
		var pos = Dev.Drive( e, "Pos" );
		Dev.Set( pos, new Vec3( 1, 2, 3 ) );
		Dev.Set( Dev.Drive( e, "Size" ), 2.0 );
		Dev.Set( Dev.Drive( e, "LineBeam" ), 1.0 );
		Assert.Equal( 3, e.Points.Count ); // X, the zero fired when Pos was wired, and Pos
		Dev.Set( pos, new Vec3( 4, 5, 6 ) );
		Assert.Equal( 4, e.Points.Count );
		Assert.Equal( 2.0, e.Points[3].Size );
		Assert.True( e.Points[3].LineBeam );
		Dev.Tick( w, 30 ); // 0.45 s: past the 0.3 s interval
		Assert.Single( f.Broadcasts );
		Assert.Equal( "WireHoloEmitterData", f.Broadcasts[0].Msg );
		Assert.Equal( 4.0, f.Broadcasts[0].Args[2] );
		Assert.Empty( e.Points );
		Dev.Tick( w, 100 );
		Assert.Single( f.Broadcasts );
	}

	[Fact]
	public void MemoryCells()
	{
		var (_, _, e) = Mk();
		Assert.True( e.WriteCell( 1, 7 ) );
		Assert.True( e.WriteCell( 5, 200 ) );
		Assert.True( e.WriteCell( 0, 1 ) );
		Assert.Single( e.Points );
		Assert.Equal( 7.0, e.ReadCell( 1.9 ) );
		Assert.Equal( 200.0, e.ReadCell( 5 ) );
		Assert.Equal( 1.0, e.ReadCell( 0 ) );
		Assert.Equal( 1.0, e.ReadCell( 13 ) );
		Assert.True( e.WriteCell( 12, 1 ) );
		Assert.Equal( 1.0, e.ReadCell( 12 ) );
		Assert.Null( e.ReadCell( 14 ) );
		Assert.False( e.WriteCell( 14, 1 ) );
	}

	[Fact]
	public void LinkingAHologridDropsTheLocalInput()
	{
		var (w, _, e) = Mk();
		Assert.True( e.Inputs!.ContainsKey( "Local" ) );
		var grid = new FakeEntity( 900, "gmod_wire_hologrid" );
		e.Link( grid );
		Assert.False( e.Inputs!.ContainsKey( "Local" ) );
		e.UnLink();
		Assert.True( e.Inputs!.ContainsKey( "Local" ) );
		Assert.Null( e.LinkedEntity );
	}

	[Fact]
	public void HologramThinksOnlyWhenAnimatedAndAnnouncesRemoval()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var ent = new FakeEntity( 321, "gmod_wire_hologram" );
		var h = new WireHologram( w, ent );
		Assert.Equal( "gmod_wire_hologram", h.ClassName );
		Assert.False( h.Think() );
		h.Animated = true;
		Assert.True( h.Think() );
		h.SetPlayer( new FakePlayer( 7, "Bob" ) );
		h.OnRemove();
		Assert.Equal( ("holoQueueClear", 321.0), (f.Broadcasts[0].Msg, f.Broadcasts[0].Args[0]) );
	}
}
