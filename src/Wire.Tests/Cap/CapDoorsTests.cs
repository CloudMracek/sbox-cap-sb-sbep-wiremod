using Wire.Cap.Ents;
using Wire.Cap.GateExtras;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>cap_console, cap_doors and cap_doors_frame (the 1:1 translations of the Madman07 entity files) on the shim without the engine.</summary>
public class CapDoorsTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Wire.Cap.Weapons.WeaponClasses.Register( W ); Gw = GateExtrasClasses.Register( W ); Gw.Enter(); } // the cloaking entity is registered with the weapon classes
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void TheFrameSpawnsItsDoorAndTheToggleInputOpensAndClosesIt()
	{
		var r = new Rig();
		var frame = (CapDoorsFrame)r.Gw.Create( "cap_doors_frame" );
		frame["DoorModel"] = "models/madman07/doors/atl_door1.mdl";
		frame.Spawn();
		var door = frame.Door!;
		Assert.IsType<CapDoors>( door );
		Assert.Same( frame, door.Frame );
		Assert.Equal( "models/madman07/doors/atl_door1.mdl", door.GetModel() );
		Assert.True( door.CanDoAnim );
		frame.TriggerInput( "Toggle", 1.0 );
		Assert.True( door.Open && !door.CanDoAnim );
		frame.TriggerInput( "Toggle", 1.0 ); // busy for Delay (2.5 s)
		Assert.True( door.Open );
		r.Run( 3 );
		Assert.True( door.CanDoAnim );
		frame.TriggerInput( "Lockdown", 1.0 ); // an open door closes at once and the frame is locked
		Assert.True( !door.Open && frame.Lockdown );
		r.Run( 3 );
		frame.TriggerInput( "Toggle", 1.0 );
		Assert.False( door.Open ); // locked
	}

	[Fact]
	public void TheFrameSoundTypesSetTheDoorSoundsAndDelay()
	{
		var r = new Rig();
		var frame = (CapDoorsFrame)r.Gw.Create( "cap_doors_frame" );
		frame["DoorModel"] = "models/madman07/doors/dest_door.mdl";
		frame.Spawn();
		frame.SoundType( 3 );
		Assert.True( frame.Door!.Sound );
		Assert.Equal( 6.5, frame.Door.Delay );
		Assert.Equal( frame.Sounds["DestBridgeOpen"], frame.Door.OpenSound );
	}

	[Fact]
	public void TheConsoleLightsInAutoModeNearAPlayerAndIsPressedByWire()
	{
		var r = new Rig();
		var c = (CapConsole)r.Gw.Create( "cap_console" );
		c.Spawn();
		Assert.True( c.Auto );
		c.PressConsole( true ); // ignored in auto mode
		Assert.False( c.Pressed );
		c.TriggerInput( "Disable Auto-mode", 1.0 );
		c.TriggerInput( "Pressed", 1.0 );
		Assert.True( c.Pressed );
		c.Use( null );
		Assert.False( c.Pressed );
	}

	[Fact]
	public void TheJammingDeviceAndTheDisablerKeepTheirSetupAndWire()
	{
		var r = new Rig();
		var j = (JammingDevice)r.Gw.Create( "jamming_device" );
		j.Spawn();
		Assert.True( j.CapJammingDevice && j["CapJammingDevice"] is true );
		j.Setup( 5000, true );
		Assert.Equal( 1024, j.Size );
		j.TriggerInput( "Set Radius", 300.0 );
		Assert.Equal( 300, j.Size );
		j.Use( null );
		Assert.True( j.IsEnabled );
		var t = (TollanDisabler)r.Gw.Create( "tollan_disabler" );
		t.Spawn();
		t.Setup( 0, false, null );
		Assert.Equal( 1, t.Size );
		t.TriggerInput( "Activate", 1.0 );
		Assert.True( t.IsEnabled );
	}

	[Fact]
	public void TheCloakingGeneratorNeedsItsEnergyAndSpawnsTheCloak()
	{
		var r = new Rig();
		var g = (CloakingGenerator)r.Gw.Create( "cloaking_generator" );
		g.Spawn();
		g.SetSize( 99999 );
		Assert.Equal( 1024, g.Size );
		Assert.False( g.Enabled() );
		g.Status( true ); // GAP: no RD, GetResource answers the default of the call, so the energy is always there
		Assert.True( g.Enabled() );
		Assert.Equal( 1024, g.Cloak!["Size"] is double d ? d : -1 );
		g.Status( false );
		Assert.False( g.Enabled() );
	}
}
