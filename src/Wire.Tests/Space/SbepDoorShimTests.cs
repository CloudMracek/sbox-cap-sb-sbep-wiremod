using Wire.Gmod;
using Wire.Space.Sbep;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>sbep_base_door and sbep_base_door_controller on the shim.</summary>
[Collection( "space" )]
public class SbepDoorShimTests
{
	static SbepBaseDoorController MkCont( out Wire.WireWorld w )
	{
		w = Sp.W();
		var c = Sp.Make<SbepBaseDoorController>( w, "sbep_base_door_controller" );
		c.SetModel( "models/smallbridge/panels/sbpaneldoor.mdl" );
		return c;
	}

	[Fact]
	public void AddDoorsMakesTheDoorsOfTheModel()
	{
		var c = MkCont( out _ );
		c.AddDoors();
		Assert.NotNull( c.DT );
		Assert.NotEmpty( c.DT! );
		Assert.All( c.DT!, d => Assert.Equal( "sbep_base_door", ((Entity)d!).GetClass() ) );
	}

	[Fact]
	public void OpenTimersRunAndReportStatus()
	{
		var c = MkCont( out var w );
		c.AddDoors();
		var d = (SbepBaseDoor)c.DT![0]!;
		d.Open();
		Assert.NotEmpty( d.Timers );
		w.SetTime( w.CurTime + 100 );
		w.Timers.Run( ( n, ex ) => throw ex );
		Assert.True( d.OpenStatus );
		d.Close();
		w.SetTime( w.CurTime + 100 );
		w.Timers.Run( ( n, ex ) => throw ex );
		Assert.False( d.OpenStatus );
	}

	[Fact]
	public void RemovingTheControllerRemovesItsDoors()
	{
		var c = MkCont( out _ );
		c.AddDoors();
		var d = (Entity)c.DT![0]!;
		c.Remove();
		Assert.False( d.IsValid() );
	}

	[Fact]
	public void DockingClampDockInputAndUndock()
	{
		var w = Sp.W();
		var c = Sp.Make<SbepBaseDockingClamp>( w, "sbep_base_docking_clamp" );
		c.SetModel( "models/smallbridge/ship parts/sblandramp.mdl" );
		c.SetDockType( "SWSHA" );
		Assert.NotNull( c.CompatibleLocks );
		c.TriggerInput( "Dock", 1.0 );
		Assert.Equal( 2, c.DMode );
		c.TriggerInput( "Dock", 0.0 );
		Assert.Equal( 1, c.DMode );
		c.TriggerInput( "UndockDelay", 1.0 );
		c.TriggerInput( "Dock", 1.0 );
		c.TriggerInput( "Dock", 0.0 );
		Assert.Equal( 0, c.DMode );
		Assert.NotNull( c.DTime );
	}
}
