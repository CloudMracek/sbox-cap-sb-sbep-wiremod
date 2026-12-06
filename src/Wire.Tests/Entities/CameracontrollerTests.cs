using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class CameracontrollerTests
{
	static (WireWorld W, WireEntDevice D, GmodWireCameracontroller C) Mk()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_cameracontroller", new Dictionary<string, object>() )!;
		return (w, d, Assert.IsType<GmodWireCameracontroller>( d.Scripted ));
	}

	[Fact]
	public void WriteCellMapsHispeedPortsAndLinkRefusesNonVehicles()
	{
		var (w, d, c) = Mk();
		GmodWorld.For( w ).Enter();
		Assert.False( c.WriteCell( 0, 1 ) );
		Assert.False( c.WriteCell( 99, 1 ) );
		Assert.True( c.WriteCell( 9, 50 ) );
		Assert.Equal( 50, c.Distance );
		Assert.True( c.WriteCell( 15, 1 ) ); // AutoMove
		Assert.True( c.AutoMove );
		Assert.False( c.WriteCell( 15, 1 ) ); // unchanged
		var (ok, err) = c.LinkEnt( GmodWorld.For( w ).Wrap( new FakeEntity( 5, "prop_physics" ) ) );
		Assert.False( ok );
		Assert.Equal( "Must link to a vehicle", err );
	}

	[Fact]
	public void LinkAndUnlinkVehicle()
	{
		var (w, d, c) = Mk();
		GmodWorld.For( w ).Enter();
		var seat = GmodWorld.For( w ).Wrap( new FakeEntity( 6, "prop_vehicle_prisoner_pod" ) { Vehicle = true } );
		Assert.True( c.LinkEnt( seat ).Item1 );
		Assert.Single( c.Vehicles );
		Assert.Same( c, seat["CamController"] );
		Assert.False( c.LinkEnt( seat ).Item1 );
		Assert.True( c.UnlinkEnt( seat ) );
		Assert.False( c.UnlinkEnt( seat ) );
		Assert.Empty( c.Vehicles );
	}

	[Fact]
	public void OverlayShowsActivated()
	{
		var (w, d, c) = Mk();
		GmodWorld.For( w ).Enter();
		c.UpdateOverlay();
		Dev.Tick( w, 20 );
		Assert.Contains( "Activated: No", d.OverlayText );
	}
}
