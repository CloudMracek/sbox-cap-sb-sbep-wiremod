using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class PodTests
{
	static (WireWorld W, FakeWorld F, WirePod P, FakeEntity Veh, FakePlayer Ply) Mk( bool link = true )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var p = new WirePod( w );
		Dev.Own( p, Dev.Player( 9 ) );
		var veh = new FakeEntity( 300, "prop_vehicle_prisoner_pod" ) { Vehicle = true, Pos = new Vec3( 100, 0, 0 ) };
		var ply = new FakePlayer( 7, "Bob" ) { ShootPos = new Vec3( 0, 0, 0 ), Aim = new Vec3( 0, 1, 0 ) };
		if ( link ) Assert.True( p.LinkEnt( veh ).Ok );
		return (w, f, p, veh, ply);
	}

	static void Enter( WireWorld w, WirePod p, FakeEntity veh, FakePlayer ply )
	{
		veh.Driver = ply; ply.InVeh = true; ply.Vehicle_ = veh;
		w.Hooks.PlayerEnteredVehicle( ply, veh );
	}

	[Fact]
	public void InitialPortsAndOverlay()
	{
		var (w, f, p, _, _) = Mk( false );
		Assert.Equal( "gmod_wire_pod", p.ClassName );
		Assert.Equal( "Pod Controller", p.OverlayText );
		Assert.Equal( 0.0, Dev.N( p, "Active" ) );
		var o = p.Outputs!.Keys.ToList();
		Assert.Equal( new[] { "W", "A", "S", "D", "Mouse1", "Mouse2", "R", "Space", "Shift", "Zoom", "Alt", "Duck", "Noclip", "TurnLeftKey", "TurnRightKey", "PrevWeapon", "NextWeapon", "Light" }, o.Take( 18 ).ToArray() );
		Assert.Equal( new[] { "Entity", "Driver" }, o.Skip( o.Count - 2 ).ToArray() );
		Assert.Equal( "VECTOR", p.Outputs["AimPos"].Type );
		Assert.Equal( 16, p.Inputs!.Count );
	}

	[Fact]
	public void LinkEntChecks()
	{
		var (w, f, p, veh, _) = Mk( false );
		Assert.Equal( (false, "Must link to a vehicle"), p.LinkEnt( new FakeEntity( 301, "prop_physics" ) ) );
		f.AllowTool = false;
		Assert.Equal( (false, "You do not have permission to access this vehicle"), p.LinkEnt( veh ) );
		Assert.Contains( "wire_pod", f.ToolChecks );
		var noOwner = new WirePod( w );
		f.AllowTool = true;
		Assert.Equal( (false, "Owner is invalid"), noOwner.LinkEnt( veh ) );
		Assert.True( p.LinkEnt( veh ).Ok );
		Assert.Same( veh, ((WireEntityRef)Dev.Out( p, "Entity" )).Target );
	}

	[Fact]
	public void EnteringActivatesAndLeavingResets()
	{
		var (w, f, p, veh, ply) = Mk();
		ply.TeamIndex = 3; ply.HealthValue = 80;
		Enter( w, p, veh, ply );
		Assert.Equal( 1.0, Dev.N( p, "Active" ) );
		Assert.Same( ply, ((WireEntityRef)Dev.Out( p, "Driver" )).Target );
		Assert.Equal( 3.0, Dev.N( p, "Team" ) );
		w.Hooks.PlayerBind( ply, "forward", true );
		Assert.Equal( 1.0, Dev.N( p, "W" ) );
		Dev.Tick( w, 1 );
		Assert.Equal( 80.0, Dev.N( p, "Health" ) );
		w.Hooks.PlayerLeaveVehicle( ply, veh );
		Assert.Equal( 0.0, Dev.N( p, "Active" ) );
		Assert.Equal( 0.0, Dev.N( p, "W" ) );
		Assert.Equal( 0.0, Dev.N( p, "Team" ) );
		Assert.Equal( 0.0, Dev.N( p, "Health" ) );
		Assert.Null( ((WireEntityRef)Dev.Out( p, "Driver" )).Target );
		Assert.True( ply.Crosshair );
	}

	[Fact]
	public void LinkingAVehicleWithADriverActivatesAtOnce()
	{
		var (w, f, p, veh, ply) = Mk( false );
		veh.Driver = ply;
		p.LinkEnt( veh );
		Assert.Equal( 1.0, Dev.N( p, "Active" ) );
	}

	[Fact]
	public void BindsOnlyForTheDriverAndNotWhenDisabled()
	{
		var (w, f, p, veh, ply) = Mk();
		Enter( w, p, veh, ply );
		w.Hooks.PlayerBind( new FakePlayer( 8, "Other" ), "jump", true );
		Assert.Equal( 0.0, Dev.N( p, "Space" ) );
		w.Hooks.PlayerBind( ply, "jump", true );
		w.Hooks.PlayerBind( ply, "impulse 100", true );
		w.Hooks.PlayerBind( ply, "unknown", true );
		Assert.Equal( 1.0, Dev.N( p, "Space" ) );
		Assert.Equal( 1.0, Dev.N( p, "Light" ) );
		var d = Dev.Drive( p, "Disable" );
		Dev.Set( d, 1.0 );
		Assert.Equal( 0.0, Dev.N( p, "Space" ) );
		w.Hooks.PlayerBind( ply, "jump", true );
		Assert.Equal( 0.0, Dev.N( p, "Space" ) );
	}

	[Fact]
	public void ThinkOutputsAimPositionBearingAndElevation()
	{
		var (w, f, p, veh, ply) = Mk();
		ply.Aim = new Vec3( 0, 0.7071067811865476, -0.7071067811865476 );
		Enter( w, p, veh, ply );
		f.NextTrace = new TraceResult { Hit = true, HitPos = new Vec3( 30, 40, -5 ) };
		Dev.Tick( w, 1 );
		Assert.Equal( 30.0, Dev.N( p, "X" ) );
		Assert.Equal( 40.0, Dev.N( p, "Y" ) );
		Assert.Equal( -5.0, Dev.N( p, "Z" ) );
		Assert.Equal( new Vec3( 30, 40, -5 ), (Vec3)Dev.Out( p, "AimPos" ) );
		// distance from the vehicle at (100,0,0): sqrt(70^2 + 40^2 + 5^2)
		Assert.Equal( System.Math.Sqrt( 4900 + 1600 + 25 ), Dev.N( p, "Distance" ), 3 );
		Assert.Equal( 90.0, Dev.N( p, "Bearing" ), 3 );
		Assert.Equal( -45.0, Dev.N( p, "Elevation" ), 3 );
		Assert.Equal( new Vec3( 30, 40, -5 ), p.GetBeaconPos( null! ) );
		var tr = f.Traces.Last().Data;
		Assert.Contains( ply, tr.Filter! );
		Assert.Contains( veh, tr.Filter! );
		// a miss zeroes the aim outputs but leaves the distance
		f.NextTrace = null;
		Dev.Tick( w, 1 );
		Assert.Equal( 0.0, Dev.N( p, "X" ) );
		Assert.Equal( 0.0, Dev.N( p, "Bearing" ) );
		Assert.Equal( System.Math.Sqrt( 4900 + 1600 + 25 ), Dev.N( p, "Distance" ), 3 );
	}

	[Fact]
	public void RelativeBearingUsesVehicleAngles()
	{
		var (w, f, p, veh, ply) = Mk();
		ply.Aim = new Vec3( 0, 1, 0 ); // yaw 90
		veh.Yaw = 30;
		Enter( w, p, veh, ply );
		Dev.Set( Dev.Drive( p, "Relative" ), 1.0 );
		f.NextTrace = new TraceResult { Hit = true, HitPos = new Vec3( 1, 2, 3 ) };
		Dev.Tick( w, 1 );
		Assert.Equal( 60.0, Dev.N( p, "Bearing" ), 3 );
	}

	[Fact]
	public void AllowButtonsUsesTheHitEntityOnceUntilReleased()
	{
		var (w, f, p, veh, ply) = Mk();
		Enter( w, p, veh, ply );
		var btn = new FakeEntity( 400, "gmod_button" );
		f.NextTrace = new TraceResult { Hit = true, HitPos = new Vec3( 100, 50, 0 ), Entity = btn };
		Dev.Set( Dev.Drive( p, "Allow Buttons" ), 1.0 );
		ply.Keys.Add( 1 );
		Dev.Tick( w, 1 );
		Assert.Equal( new[] { "use 7 " + ((FakeEntity)f.EntityOf( p )!).EntIndex }, btn.Log.Where( l => l.StartsWith( "use" ) ).ToArray() );
		Dev.Tick( w, 3 );
		Assert.Single( btn.Log, l => l.StartsWith( "use" ) ); // held: no repeat
		ply.Keys.Remove( 1 );
		Dev.Tick( w, 1 );
		ply.Keys.Add( 1 );
		Dev.Tick( w, 1 );
		Assert.Equal( 2, btn.Log.Count( l => l.StartsWith( "use" ) ) );
	}

	[Fact]
	public void ButtonsTooFarAreIgnored()
	{
		var (w, f, p, veh, ply) = Mk();
		Enter( w, p, veh, ply );
		var btn = new FakeEntity( 400, "gmod_button" );
		f.NextTrace = new TraceResult { Hit = true, HitPos = new Vec3( 100, 500, 0 ), Entity = btn };
		Dev.Set( Dev.Drive( p, "Allow Buttons" ), 1.0 );
		ply.Keys.Add( 1 );
		Dev.Tick( w, 2 );
		Assert.DoesNotContain( btn.Log, l => l.StartsWith( "use" ) );
	}

	[Fact]
	public void LockBrakeAndEjectInputs()
	{
		var (w, f, p, veh, ply) = Mk();
		Enter( w, p, veh, ply );
		var l = Dev.Drive( p, "Lock" );
		Dev.Set( l, 1.0 );
		Dev.Set( l, 1.0 );
		Dev.Set( l, 0.0 );
		Assert.Equal( new[] { "Unlock", "Lock", "Unlock" }, veh.Fired.Select( x => x.Input ).ToArray() ); // the 0 sent at link time unlocks first
		veh.Fired.Clear();
		var b = Dev.Drive( p, "Brake" );
		Dev.Set( b, 1.0 );
		Assert.Equal( new[] { "TurnOn", "HandBrakeOff", "TurnOff", "HandBrakeOn" }, veh.Fired.Select( x => x.Input ).ToArray() );
		Dev.Set( Dev.Drive( p, "Eject" ), 1.0 );
		Assert.Equal( 1, ply.Exits );
	}

	[Fact]
	public void DamageInputsAndTerminate()
	{
		var (w, f, p, veh, ply) = Mk();
		Enter( w, p, veh, ply );
		ply.ArmorValue = 50;
		Dev.Set( Dev.Drive( p, "Damage Health" ), 250.0 );
		Assert.Contains( "damage 100 ", ply.Log.Single( x => x.StartsWith( "damage" ) ) + " " );
		Dev.Set( Dev.Drive( p, "Damage Armor" ), 80.0 );
		Assert.Equal( 0.0, ply.ArmorValue );
		Dev.Set( Dev.Drive( p, "Terminate" ), 1.0 );
		Assert.Equal( 1, ply.Kills_ );
		Dev.Set( Dev.Drive( p, "Strip Weapons" ), 1.0 );
		Assert.Equal( new[] { "Your weapons have been stripped!" }, ply.Chat.ToArray() );
		Assert.Equal( 1, ply.Strips );
	}

	[Fact]
	public void RemoteControlInputsEndTheRemote()
	{
		var (w, f, p, veh, ply) = Mk();
		var rc = new Remote();
		p.PlayerEntered( ply, rc );
		Dev.Set( Dev.Drive( p, "Eject" ), 1.0 );
		Assert.Equal( 1, rc.Offs );
		Assert.Equal( 0, ply.Exits );
		Dev.Set( Dev.Drive( p, "Lock" ), 1.0 );
		Assert.DoesNotContain( veh.Fired, x => x.Input == "Lock" ); // RC: lock input ignored
		Dev.Set( Dev.Drive( p, "Strip Weapons" ), 1.0 );
		Assert.Equal( "Your control has been terminated, and your weapons stripped!", ply.Chat.Last() );
		Assert.Equal( 2, rc.Offs );
	}

	sealed class Remote : IPodRemote
	{
		public int Offs;
		public void Off() => Offs++;
		public Ang InitialAngle => new( 0, 10, 0 );
	}

	[Fact]
	public void HudCursorCrosshairAndHidePlayer()
	{
		var (w, f, p, veh, ply) = Mk();
		ply.Color = new WireColor( 1, 2, 3, 200 );
		Dev.Set( Dev.Drive( p, "Hide HUD" ), 5.0 );
		Dev.Set( Dev.Drive( p, "Show Cursor" ), 1.0 );
		Dev.Set( Dev.Drive( p, "Hide Player" ), 1.0 );
		Dev.Set( Dev.Drive( p, "Crosshairs" ), 1.0 );
		ply.Nets.Clear();
		Enter( w, p, veh, ply );
		Assert.Equal( 2, ply.Nets.Count );
		Assert.Equal( "wire_pod_hud", ply.Nets[0].Msg );
		Assert.Equal( 1.0, ply.Nets[0].Args[0] ); // two bits of 5
		Assert.Equal( ("wire_pod_cursor", true), (ply.Nets[1].Msg, (bool)ply.Nets[1].Args[0]) );
		Assert.Equal( 0.0, ply.Color.A );
		w.Hooks.PlayerLeaveVehicle( ply, veh );
		Assert.Equal( 200.0, ply.Color.A );
		Assert.Equal( ("wire_pod_cursor", false), (ply.Nets.Last().Msg, (bool)ply.Nets.Last().Args[0]) );
	}

	[Fact]
	public void LockedPodBlocksExitOnlyWhenTheCvarAllows()
	{
		var (w, f, p, veh, ply) = Mk();
		Dev.Set( Dev.Drive( p, "Lock" ), 1.0 );
		Assert.True( w.Hooks.CanExitVehicle( veh, ply ) );
		f.Cvars["wire_pod_allowlockinsidevehicle"] = 1;
		Assert.False( w.Hooks.CanExitVehicle( veh, ply ) );
		Dev.Set( Dev.Drive( p, "Lock" ), 0.0 );
		Assert.True( w.Hooks.CanExitVehicle( veh, ply ) );
	}

	[Fact]
	public void RemovingTheVehicleUnlinks()
	{
		var (w, f, p, veh, ply) = Mk();
		Enter( w, p, veh, ply );
		w.Hooks.EntityRemoved( veh );
		Assert.Null( p.Pod );
		Assert.Equal( 0.0, Dev.N( p, "Active" ) );
		Assert.Null( ((WireEntityRef)Dev.Out( p, "Entity" )).Target );
	}

	[Fact]
	public void UseByOwnerGivesRemoteAfterTwoSeconds()
	{
		var (w, f, p, veh, ply) = Mk();
		var owner = new FakePlayer( 9, "Owner" );
		Dev.Own( p, owner );
		var self = (FakeEntity)f.EntityOf( p )!;
		owner.EyeTrace = new TraceResult { Entity = self };
		p.Use( new FakePlayer( 5, "Stranger" ), null );
		Assert.Empty( owner.Messages );
		p.Use( owner, null );
		Assert.Equal( (3, "Hold down your use key for 2 seconds to get and link a Remote Controller."), owner.Messages.Single() );
		owner.Keys.Add( 32 );
		Dev.Tick( w, 150 );
		Assert.Same( self, owner.RemoteLinked );
		Assert.Equal( "You are now linked!", owner.Messages.Last().Text );
	}
}
