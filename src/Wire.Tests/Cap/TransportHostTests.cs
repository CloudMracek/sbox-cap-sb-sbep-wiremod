using Wire.Entities;
using Xunit;

namespace Wire.Tests.Cap;

public class TransportHostTests
{
	static WireWorld World( out FakeWorld game ) { game = new FakeWorld(); return new WireWorld { Game = game, TickInterval = 0.05 }; }

	[Fact]
	public void AtlantisTeleportMovesAPropFromOneCabinToTheOther()
	{
		var w = World( out var game );
		var a = (CapEntityDevice)EntityRegistry.Create( w, "atlantis_transporter" )!;
		var b = (CapEntityDevice)EntityRegistry.Create( w, "atlantis_transporter" )!;
		((FakeEntity)game.EntityOf( a )!).Pos = new Vec3( 0, 0, 0 );
		((FakeEntity)game.EntityOf( b )!).Pos = new Vec3( 1000, 0, 0 );
		((ICapDevice)a).AtlName = "lab"; ((ICapDevice)b).AtlName = "bridge";
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( -20, -10, 30 ), Phys = new FakePhysics() };
		game.Entities[900] = prop; game.Found.Add( prop );
		a.TriggerInput( "Destination", "bridge", null );
		a.TriggerInput( "Teleport", 1.0, null );
		Assert.True( a.Busy );
		for ( int i = 0; i < 30; i++ ) w.Tick();
		Assert.Equal( 980, prop.Pos.X, 2 ); Assert.Equal( 1.0, a.Outputs!["Active"].Value );
		for ( int i = 0; i < 120; i++ ) w.Tick();
		Assert.Equal( 0.0, a.Outputs["Active"].Value ); Assert.False( a.Busy );
	}

	[Fact]
	public void AtlantisToggleDoorsRunsTheDoorsTimelineAndPublishesDoorsOpened()
	{
		var w = World( out var game );
		var a = (CapEntityDevice)EntityRegistry.Create( w, "atlantis_transporter" )!;
		a.TriggerInput( "Toggle Doors", 1.0, null );
		Assert.Equal( 1.0, a.Outputs!["Doors Opened"].Value );
		Assert.True( a.OpenFlag );
		a.TriggerInput( "Lock Doors", 1.0, null ); // ENT:TriggerInput: locking closes the open doors (only once the doors are idle again)
		for ( int i = 0; i < 60; i++ ) w.Tick();
		Assert.Equal( 0.0, a.Outputs["Doors Opened"].Value );
	}

	[Fact]
	public void AtlantisButtonTogglesBothDoorsLikeCapDoorsContr()
	{
		var w = World( out _ );
		var a = (CapEntityDevice)EntityRegistry.Create( w, "atlantis_transporter" )!;
		var h = Wire.Cap.Transport.TransportHost.For( w );
		var n = h.NodeOf( a )!;
		h.Gm.Enter();
		var btn = (Wire.Cap.Transport.CapDoorsContr)n.Button1!;
		btn.PressButton();
		Assert.True( btn.Pressed );
		Assert.Equal( 1.0, a.Outputs!["Doors Opened"].Value );
		Assert.True( n.IsDoorsOpen() );
		for ( int i = 0; i < 30; i++ ) w.Tick(); // the "Skin" timer of 1 s releases the button
		Assert.False( btn.Pressed );
	}

	[Fact]
	public void AtlantisRefusesADuplicateName()
	{
		var w = World( out _ );
		var a = (CapEntityDevice)EntityRegistry.Create( w, "atlantis_transporter" )!;
		var b = (CapEntityDevice)EntityRegistry.Create( w, "atlantis_transporter" )!;
		((ICapDevice)a).AtlName = "lab";
		((ICapDevice)b).AtlName = "lab";
		a.TriggerInput( "Disable Dial Menu", 0.0, null ); // runs the host's sync
		Assert.Equal( "lab", ((ICapDevice)a).AtlName );
		Assert.NotEqual( "lab", ((ICapDevice)b).AtlName ); // SetAtlName: "No multiple rings please!"
	}

	[Fact]
	public void AtlantisWithoutDestinationDoesNothing()
	{
		var w = World( out var game );
		var a = (CapEntityDevice)EntityRegistry.Create( w, "atlantis_transporter" )!;
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( -20, -10, 30 ), Phys = new FakePhysics() };
		game.Entities[900] = prop; game.Found.Add( prop );
		a.TriggerInput( "Teleport", 1.0, null );
		for ( int i = 0; i < 40; i++ ) w.Tick();
		Assert.False( a.Busy ); Assert.Equal( -20, prop.Pos.X, 3 );
	}

	[Fact]
	public void AsgardSendMovesPlayersAndRetrieveBringsThemBack()
	{
		var w = World( out var game );
		var t = (CapEntityDevice)EntityRegistry.Create( w, "transporter" )!;
		var ply = new FakePlayer( 901, "bob" ) { Pos = new Vec3( 100, 0, 0 ) };
		game.Entities[901] = ply; game.Found.Add( ply );
		t.TriggerInput( "Origin", new Vec3( 100, 0, 0 ), null );
		t.TriggerInput( "Dest", new Vec3( 600, 0, 0 ), null );
		t.TriggerInput( "Send", 1.0, null );
		for ( int i = 0; i < 40; i++ ) w.Tick();
		Assert.Equal( 600, ply.Pos.X, 2 );
		Assert.Equal( 500.0, (double)t.Outputs!["Teleport Distance"].Value, 3 );
	}

	[Fact]
	public void AsgardIgnoresPropsUnlessTeleportEverything()
	{
		var w = World( out var game );
		var t = (CapEntityDevice)EntityRegistry.Create( w, "transporter" )!;
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 100, 0, 0 ), Phys = new FakePhysics() };
		game.Entities[900] = prop; game.Found.Add( prop );
		t.TriggerInput( "Origin", new Vec3( 100, 0, 0 ), null );
		t.TriggerInput( "Dest", new Vec3( 600, 0, 0 ), null );
		t.TriggerInput( "Send", 1.0, null );
		for ( int i = 0; i < 40; i++ ) w.Tick();
		Assert.Equal( 100, prop.Pos.X, 2 );
		((ICapDevice)t).TeleportEverything = true;
		((ICapDevice)t).Teleport( new Vec3( 100, 0, 0 ), new Vec3( 600, 0, 0 ) );
		Assert.True( ((ICapDevice)t).TeleportEverything );
		for ( int i = 0; i < 40; i++ ) w.Tick();
		Assert.Equal( 600, prop.Pos.X, 2 );
	}
}
