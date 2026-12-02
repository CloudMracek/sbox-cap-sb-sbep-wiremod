using System.Linq;
using Wire.Cap.SgcMonitor;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>lua/entities/sgc_monitor: shared.lua screens loading and the cl_init.lua drawing on the GMod shim.</summary>
public class SgcMonitorTests
{
	static (WireWorld W, GmodWorld Gw) World()
	{
		var w = new WireWorld();
		w.Game = new FakeWorld(); w.TickInterval = 0.05;
		return (w, SgcMonitorClasses.Register( w ));
	}

	[Fact]
	public void LoadScreens_registers_the_screens_by_id()
	{
		var (_, gw) = World();
		var mon = (SgcMonitorCl)gw.Create( "sgc_monitor#cl" );
		mon.LoadScreens();
		Assert.Equal( "Dialing computer", mon.Screens[1].Name );
		Assert.Equal( "Address book", mon.Screens[2].Name );
		Assert.Equal( "Gate data monitor", mon.Screens[3].Name );
		Assert.Equal( "Gate integrity monitor", mon.Screens[4].Name );
		Assert.Equal( "Galaxy map", mon.Screens[5].Name );
		Assert.Equal( "Gate active", mon.Screens[7].Name );
		Assert.Equal( "Energy output (movie)", mon.Screens[8].Name );
		Assert.Equal( "Energy output (series)", mon.Screens[9].Name );
		Assert.Equal( "Energy flux", mon.Screens[10].Name );
		Assert.False( mon.Screens.ContainsKey( 11 ) ); // malp.lua returns nothing
		_ = gw;
	}

	[Fact]
	public void LoadScreens_twice_keeps_the_first_screen_tables()
	{
		var (_, gw) = World();
		var mon = (SgcMonitorCl)gw.Create( "sgc_monitor#cl" );
		mon.LoadScreens();
		var first = mon.Screens[1];
		mon.LoadScreens();
		Assert.Same( first, mon.Screens[1] );
	}

	[Fact]
	public void Client_without_signal_draws_the_bouncing_NO_SIGNAL_box()
	{
		var (_, gw) = World();
		gw.Enter();
		var mon = (SgcMonitorCl)gw.Create( "sgc_monitor#cl" );
		mon.Initialize();
		mon.SetNW2Bool( "On", true );
		ClientDraw.Calls.Clear();
		mon.Screen();
		Assert.Contains( ClientDraw.Calls, c => c.StartsWith( "surface.DrawRect(" ) );
		Assert.Contains( ClientDraw.Calls, c => c.Contains( "NO SIGNAL" ) || c.StartsWith( "draw.SimpleText" ) );
		Assert.Equal( "surface.SetAlphaMultiplier(1)", ClientDraw.Calls.Last() );
	}

	[Fact]
	public void Client_Initialize_takes_the_default_screen_for_a_model_without_a_monitor_entry()
	{
		var (_, gw) = World();
		gw.Enter();
		var mon = (SgcMonitorCl)gw.Create( "sgc_monitor#cl" );
		mon.Initialize();
		Assert.Equal( 512, mon.XRes ); Assert.Equal( 384, mon.YRes ); Assert.Equal( 0.04, mon.SScale );
	}

	[Fact]
	public void NW2_values_round_trip_and_the_proxy_runs_on_change()
	{
		var (_, gw) = World();
		gw.Enter();
		var mon = (SgcMonitorCl)gw.Create( "sgc_monitor#cl" );
		mon.Initialize();
		string? seen = null;
		mon.BindNW2Hook( "CurrScreen", "t", ( e, n, o, nw ) => seen = $"{n}:{o}:{nw}" );
		mon.SetNW2Int( "CurrScreen", 3 );
		Assert.Equal( 3, mon.GetNW2Int( "CurrScreen", 0 ) );
		Assert.NotNull( seen );
		Assert.StartsWith( "CurrScreen:", seen );
	}
}
