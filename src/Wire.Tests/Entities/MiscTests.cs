using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class MiscTests
{
	static (WireWorld w, FakeWorld g) Mk() { var g = new FakeWorld(); return (new WireWorld { Game = g }, g); }
	static FakeEntity Prop( int i ) => new( i, "prop_physics" ) { Phys = new FakePhysics() };

	[Fact]
	public void FxEmitterClampsInputs()
	{
		var (w, g) = Mk();
		var f = new WireFxEmitter( w );
		Assert.Equal( "gmod_wire_fx_emitter", f.ClassName );
		f.TriggerInput( "Effect", 99.7, null );
		Assert.Equal( 11, f.Effect );
		f.TriggerInput( "Effect", 3.9, null );
		Assert.Equal( 3, f.Effect );
		f.TriggerInput( "Effect", -4.0, null );
		Assert.Equal( 1, f.Effect );
		f.TriggerInput( "Delay", 0.0, null );
		Assert.Equal( 0.05, f.Delay );
		f.TriggerInput( "Delay", 50.0, null );
		Assert.Equal( 20, f.Delay );
		f.TriggerInput( "On", 1.0, null );
		Assert.True( f.On );
		f.TriggerInput( "Direction", new Vec3( 0, 0, 5 ), null );
		Assert.Equal( 1, f.FXDir.Z, 5 );
		f.Setup( 2, 4 );
		Assert.Equal( 4.0, f.Settings["effect"] );
	}

	[Fact]
	public void FreezerFreezesAndSwitchesCollisions()
	{
		var (w, g) = Mk();
		var f = new WireFreezer( w );
		Assert.Equal( "gmod_wire_freezer", f.ClassName );
		Assert.Equal( "Unfrozen\nNormal collisions\nLinked Entities: 0", f.OverlayText );
		var p = Prop( 70 );
		Assert.True( f.LinkEnt( p ) );
		Assert.False( f.LinkEnt( p ) );
		// Without a valid player nothing happens.
		f.TriggerInput( "Activate", 1.0, null );
		Assert.Null( ((FakePhysics)p.Phys!).MotionEnabled );
		f.PlayerOverride = new FakePlayer( 1, "a" );
		f.TriggerInput( "Activate", 1.0, null );
		Assert.Equal( false, ((FakePhysics)p.Phys!).MotionEnabled );
		Assert.Equal( "Frozen\nNormal collisions\nLinked Entities: 1", f.OverlayText );
		f.TriggerInput( "Activate", 0.0, null );
		Assert.Equal( true, ((FakePhysics)p.Phys!).MotionEnabled );
		f.TriggerInput( "Disable Collisions", 4.0, null );
		Assert.Equal( 11, p.CollisionGroup );
		Assert.Equal( false, ((FakePhysics)p.Phys!).Collisions );
		Assert.Contains( "Disabled prop/world/player collisions", f.OverlayText );
		f.TriggerInput( "Disable Collisions", 1.7, null );
		Assert.Equal( 20, p.CollisionGroup );
		Assert.Equal( true, ((FakePhysics)p.Phys!).Collisions );
		f.TriggerInput( "Disable Collisions", 77.0, null );
		Assert.Equal( 4.0, f.CollisionState );
		Assert.True( f.UnlinkEnt( p ) );
		Assert.Contains( "Linked Entities: 0", f.OverlayText );
	}

	[Fact]
	public void GimbalAimsAtPosition()
	{
		var (w, g) = Mk();
		var gm = new WireGimbal( w );
		Assert.Equal( "gmod_wire_gimbal", gm.ClassName );
		Assert.Equal( "Off", gm.OverlayText );
		gm.TriggerInput( "On", 1.0, null );
		Assert.Equal( "Aiming nothing", gm.OverlayText );
		gm.TriggerInput( "Target", new Vec3( 100, 0, 0 ), null );
		Assert.Equal( "Aiming position (100.00, 0.00, 0.00)", gm.OverlayText );
		var e = (FakeEntity)w.Game!.EntityOf( gm )!;
		Assert.True( gm.Think() );
		// Aiming along +X with the default (90, 0, 0) offset leaves a pitch of 90.
		Assert.Equal( 90, e.AnglesSet.P, 3 );
		gm.TriggerInput( "Direction", new Vec3( 0, 1, 0 ), null );
		Assert.StartsWith( "Aiming direction (-0.0000, 90.0000, 0.0000)", gm.OverlayText );
		gm.TriggerInput( "Angle", new Ang( 1, 2, 3 ), null );
		Assert.Equal( "Aiming angle (1.0, 2.0, 3.0)", gm.OverlayText );
		gm.TriggerInput( "On", 0.0, null );
		Assert.False( gm.Think() );
	}

	[Fact]
	public void GpuLibControllerTracksTarget()
	{
		var (w, g) = Mk();
		var c = new WireGpuLibController( w );
		Assert.Equal( "gmod_wire_gpulib_controller", c.ClassName );
		Assert.Equal( (false, "Invalid entity"), c.LinkEnt( null ) );
		var screen = new FakeEntity( 80, "gmod_wire_screen" );
		Assert.True( c.LinkEnt( screen ).Ok );
		Assert.Same( screen, c.Target );
		Assert.Equal( WireEntityRef.Of( screen ), Dev.Out( c, "Screen" ) );
		Assert.Equal( WireEntityRef.Of( screen ), Dev.Out( c, "Target" ) );
		Assert.True( c.UnlinkEnt() );
		Assert.Null( c.Target );
		Assert.Equal( WireEntityRef.Null, Dev.Out( c, "Target" ) );
		Assert.Equal( 0.0, Dev.Out( c, "Resolution" ) );
	}
}
