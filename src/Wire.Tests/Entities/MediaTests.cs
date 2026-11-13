using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class MediaTests
{
	static (WireWorld w, FakeWorld g) Mk() { var g = new FakeWorld(); return (new WireWorld { Game = g }, g); }

	[Fact]
	public void CameraControllerLinksAndWritesCells()
	{
		var (w, g) = Mk();
		var c = new WireCameraController( w );
		Assert.Equal( "gmod_wire_cameracontroller", c.ClassName );
		c.UpdateOverlay();
		Assert.Contains( "Activated: No", c.OverlayText );
		Assert.True( c.HasWriteCell );
		Assert.False( c.WriteCell( 0, 1 ) );
		Assert.False( c.WriteCell( 99, 1 ) );
		Assert.True( c.WriteCell( 9, 50 ) );
		Assert.Equal( 50, c.Distance );
		var (ok, err) = c.LinkEnt( new FakeEntity( 5, "prop_physics" ) );
		Assert.False( ok );
		Assert.Equal( "Must link to a vehicle", err );
		var seat = new FakeEntity( 6, "prop_vehicle_prisoner_pod" ) { Vehicle = true };
		Assert.True( c.LinkEnt( seat ).Ok );
		Assert.Single( c.Vehicles );
		Assert.True( c.UnlinkEnt( seat ) );
		Assert.False( c.UnlinkEnt( seat ) );
	}

	[Fact]
	public void RtCameraClampsFov()
	{
		var (w, g) = Mk();
		var c = new WireRtCamera( w );
		Assert.Equal( "gmod_wire_rt_camera", c.ClassName );
		c.Setup();
		Assert.Equal( 80, c.CamFOV );
		c.TriggerInput( "FOV", 500.0, null );
		Assert.Equal( 120, c.CamFOV );
		c.TriggerInput( "FOV", 1.0, null );
		Assert.Equal( 10, c.CamFOV );
		c.TriggerInput( "Active", 2.0, null );
		Assert.True( c.Active );
		c.TriggerInput( "Active", 0.0, null );
		Assert.False( c.Active );
		Assert.Equal( 10.0, c.Settings["CamFOV"] );
	}

	[Fact]
	public void RtScreenOnlyAcceptsRtCameras()
	{
		var (w, g) = Mk();
		var s = new WireRtScreen( w );
		Assert.Equal( "gmod_wire_rt_screen", s.ClassName );
		s.Setup();
		Assert.Equal( "normal", s.ScreenMaterial );
		var cam = new FakeEntity( 7, "gmod_wire_rt_camera" );
		var other = new FakeEntity( 8, "prop_physics" );
		s.TriggerInput( "Camera", WireEntityRef.Of( cam ), null );
		Assert.Same( cam, s.Camera );
		s.TriggerInput( "Camera", WireEntityRef.Of( other ), null );
		Assert.Null( s.Camera );
		s.TriggerInput( "Scale X", 2.0, null );
		s.TriggerInput( "Custom", 3.0, null );
		Assert.Equal( 2, s.ScaleX );
		Assert.Equal( 1, s.ScaleY );
		Assert.Equal( 3.0, s.MaterialParams["Custom"] );
		var ply = new FakePlayer( 1, "p" );
		Assert.True( s.IsScreenInRange( ply ) );
	}

	[Fact]
	public void TrailSetsTrailOnlyWhenSet()
	{
		var (w, g) = Mk();
		var t = new WireTrail( w );
		Assert.Equal( "gmod_wire_trail", t.ClassName );
		t.Setup( null, null, null, null, "trails/laser" );
		Assert.Equal( "Trail: trails/laser", t.OverlayText );
		t.TriggerInput( "R", 10.0, null );
		t.TriggerInput( "Length", 9.0, null );
		var e = (FakeEntity)w.Game!.EntityOf( t )!;
		Assert.Empty( e.Trails );
		t.TriggerInput( "Set", 1.0, null );
		var d = Assert.Single( e.Trails ).Data!;
		Assert.Equal( 10, d.Color.R );
		Assert.Equal( 255, d.Color.G );
		Assert.Equal( 9, d.Length );
		Assert.Equal( 32, d.StartSize );
		Assert.Equal( "trails/laser", d.Material );
	}

	[Fact]
	public void SoundEmitterPlaysAndUpdates()
	{
		var (w, g) = Mk();
		var s = new WireSoundEmitter( w );
		Assert.Equal( "gmod_wire_soundemitter", s.ClassName );
		Assert.True( s.HasReadCell );
		s.TriggerInput( "Volume", 0.5, null );
		s.TriggerInput( "PitchRelative", 1.5, null );
		Assert.Equal( 0.5, s.ReadCell( 1 ) );
		Assert.Equal( 1.5, s.ReadCell( 2 ) );
		Assert.Equal( 80, s.ReadCell( 6 ) );
		Assert.Null( s.ReadCell( 4 ) );
		s.TriggerInput( "Play", 1.0, null );
		var snd = Assert.Single( g.Sounds );
		Assert.Equal( "synth/brown_noise.wav", snd.Path );
		Assert.True( snd.Playing );
		Assert.Equal( 150, snd.Pitch );
		Assert.Equal( 0.5, snd.Volume );
		Assert.Equal( 1, s.ReadCell( 0 ) );
		s.TriggerInput( "Stop", 1.0, null );
		Assert.False( snd.Playing );
		Assert.Equal( 0, s.ReadCell( 0 ) );
		// Sample is 1-based and out of range falls back to the first sample.
		Assert.True( s.WriteCell( 3, 2 ) );
		Assert.Equal( "synth/saw.wav", s.Sound );
		Assert.Equal( "synth/saw.wav", s.OverlayText );
		s.TriggerInput( "Sample", 99.0, null );
		Assert.Equal( "synth/square.wav", s.Sound );
		Assert.Equal( 3, g.Sounds.Count );
		// A bad name is refused.
		s.TriggerInput( "SampleName", "bad.wav", null );
		Assert.Equal( "synth/square.wav", s.Sound );
		Assert.False( s.WriteCell( 7, 1 ) );
	}

	[Fact]
	public void SoundEmitterToggleAlwaysPlays()
	{
		var (w, g) = Mk();
		var s = new WireSoundEmitter( w );
		s.TriggerInput( "A", 1.0, null );
		Assert.True( s.Active );
		// Toggle passes a boolean, which is never equal to 0 in Lua: it plays again.
		s.TriggerInput( "Toggle", 1.0, null );
		Assert.True( s.Active );
		s.TriggerInput( "Toggle", 0.0, null );
		Assert.True( s.Active );
		s.TriggerInput( "A", 0.0, null );
		Assert.False( s.Active );
	}
}
