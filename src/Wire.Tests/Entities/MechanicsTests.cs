using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class MechanicsTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	static FakeEntity E( FakeWorld f, WireNode n ) => (FakeEntity)f.EntityOf( n )!;

	[Fact]
	public void WeightSetsMassAndClamps()
	{
		var (w, f) = Mk();
		var wt = new WireWeight( w );
		Assert.Equal( "gmod_wire_weight", wt.ClassName );
		var phys = new FakePhysics { Mass = 40 };
		E( f, wt ).Phys = phys;
		wt.ApplySettings( new Dictionary<string, object>() );
		Assert.Equal( "Weight: 40", wt.OverlayText );
		var src = Dev.Drive( wt, "Weight" );
		Dev.Set( src, 0.0 );
		Assert.Equal( 40.0, phys.Mass ); // not > 0: ignored
		Dev.Set( src, 99999.0 );
		Assert.Equal( 50000.0, phys.Mass );
		Assert.Equal( 50000.0, Dev.N( wt, "Weight" ) );
		Assert.Equal( "Weight: 50000", wt.OverlayText );
		Dev.Set( src, 0.0005 );
		Assert.Equal( 0.001, phys.Mass, 6 );
		Assert.True( phys.Wakes >= 2 );
	}

	[Fact]
	public void DetonatorHurtsExplodesAndRemoves()
	{
		var (w, f) = Mk();
		var d = new WireDetonator( w );
		Assert.Equal( "gmod_wire_detonator", d.ClassName );
		d.ApplySettings( new Dictionary<string, object> { ["damage"] = 25.0 } );
		var victim = new FakeEntity( 90, "prop_physics" );
		d.Target = victim;
		var src = Dev.Drive( d, "Trigger" );
		Assert.Equal( "", d.OverlayText ); // Trigger 0 equals the stored 0: no text yet
		Assert.Empty( victim.Log );
		Dev.Set( src, 1.0 );
		Assert.Single( victim.Log, l => l.StartsWith( "damage 25 " ) );
		Assert.Single( f.Effects );
		Assert.Equal( "Explosion", f.Effects[0].Name );
		Assert.Equal( "25 = 1", d.OverlayText );
		Assert.False( d.IsValid );
	}

	[Fact]
	public void DetonatorIgnoresNonPositiveTrigger()
	{
		var (w, f) = Mk();
		var d = new WireDetonator( w );
		d.ApplySettings( new Dictionary<string, object> { ["damage"] = 5.0 } );
		var victim = new FakeEntity( 90, "prop_physics" );
		d.Target = victim;
		var src = Dev.Drive( d, "Trigger" );
		Dev.Set( src, -3.0 );
		Assert.Equal( "5 = -3", d.OverlayText );
		Assert.True( d.IsValid );
		Assert.Empty( victim.Log );
	}

	[Fact]
	public void DamageDetectorSumsDamageAndReportsOnThink()
	{
		var (w, f) = Mk();
		var dd = new WireDamageDetector( w );
		Assert.Equal( "gmod_wire_damage_detector", dd.ClassName );
		dd.ApplySettings( new Dictionary<string, object> { ["includeconstrained"] = 0.0 } );
		Assert.Equal( "(Individual Props)\nLinked to 1 entities\nLinked only to self", dd.OverlayText );
		var a = new FakeEntity( 50, "prop_physics" );
		var b = new FakeEntity( 51, "prop_physics" );
		var atk = new FakeEntity( 52, "player" );
		dd.LinkEnt( a );
		var on = Dev.Drive( dd, "On" );
		Dev.Set( on, 1.0 );
		w.Hooks.PostEntityTakeDamage( a, new GameDamage { Damage = 10, DamageType = 2, Attacker = atk } );
		w.Hooks.PostEntityTakeDamage( a, new GameDamage { Damage = 5, DamageType = 2, Attacker = atk } );
		w.Hooks.PostEntityTakeDamage( b, new GameDamage { Damage = 100, DamageType = 2 } ); // not linked
		Dev.Tick( w, 30 );
		Assert.Equal( 15.0, Dev.N( dd, "Damage" ) );
		Assert.Equal( 2.0, Dev.N( dd, "Clk" ) );
		Assert.Equal( "Bullet", (string)Dev.Out( dd, "Type" ) );
		var victims = (E2Table)Dev.Out( dd, "Victims" );
		Assert.Equal( 15.0, (double)victims.S["50"] );
		Assert.False( victims.S.ContainsKey( "51" ) );
	}

	[Fact]
	public void DamageDetectorExplosiveTakesMaximumAndResetClears()
	{
		var (w, f) = Mk();
		var dd = new WireDamageDetector( w );
		dd.ApplySettings( new Dictionary<string, object>() );
		var a = new FakeEntity( 50, "prop_physics" );
		var b = new FakeEntity( 51, "prop_physics" );
		dd.LinkEnt( a ); dd.LinkEnt( b );
		Dev.Set( Dev.Drive( dd, "On" ), 1.0 );
		w.Hooks.PostEntityTakeDamage( a, new GameDamage { Damage = 10, DamageType = 64 } );
		w.Hooks.PostEntityTakeDamage( b, new GameDamage { Damage = 30, DamageType = 64 } );
		Dev.Tick( w, 30 );
		Assert.Equal( 30.0, Dev.N( dd, "Damage" ) ); // max, not 40
		Assert.Equal( 51, ((WireEntityRef)Dev.Out( dd, "Victim" )).Target!.EntIndex );
		Dev.Set( Dev.Drive( dd, "Reset" ), 1.0 );
		Assert.Equal( 0.0, Dev.N( dd, "Damage" ) );
		Assert.Equal( 0.0, Dev.N( dd, "Clk" ) );
		Assert.Equal( "", (string)Dev.Out( dd, "Type" ) );
	}

	[Fact]
	public void ExitPointMovesPlayerGlobally()
	{
		var (w, f) = Mk();
		var ep = new WireExitPoint( w );
		Assert.Equal( "gmod_wire_exit_point", ep.ClassName );
		var ply = Dev.Player();
		f.Players.Add( ply );
		var veh = new FakeEntity( 60, "prop_vehicle_prisoner_pod" ) { Vehicle = true, Pos = new Vec3( 100, 0, 0 ) };
		Dev.Own( ep, ply );
		Assert.Equal( "Entities linked: 0\nLocal Position: (0.00, 0.00, 0.00)", ep.OverlayText );
		Assert.True( ep.LinkEnt( veh )!.Value.Ok );
		Dev.Set( Dev.Drive( ep, "Position" ), new Vec3( 100, 300, 0 ) );
		Assert.Equal( "Entities linked: 1\nPosition: (100.00, 300.00, 0.00)", ep.OverlayText );
		Dev.Set( Dev.Drive( ep, "Angle" ), new Ang( 10, 90, 45 ) );
		w.Hooks.PlayerLeaveVehicle( ply, veh );
		Assert.Equal( new Vec3( 100, 300, 5 ), ply.Pos );
		Assert.Equal( new Ang( 10, 90, 0 ), ply.EyeSet );
	}

	[Fact]
	public void ExitPointClampsDistanceAndLocalMode()
	{
		var (w, f) = Mk();
		f.Cvars["wire_pod_exit_distance"] = 50;
		var ep = new WireExitPoint( w );
		var ply = Dev.Player();
		var veh = new FakeEntity( 60, "prop_vehicle_prisoner_pod" ) { Vehicle = true, Pos = new Vec3( 0, 0, 0 ) };
		ep.LinkEnt( veh );
		Dev.Set( Dev.Drive( ep, "Local Position" ), new Vec3( 0, 200, 0 ) );
		Assert.StartsWith( "Entities linked: 1\nLocal Position: (0.00, 200.00, 0.00)", ep.OverlayText );
		w.Hooks.PlayerLeaveVehicle( ply, veh );
		Assert.Equal( 0.0, ply.Pos.X, 4 );
		Assert.Equal( 50.0, ply.Pos.Y, 4 );
		Assert.Equal( 5.0, ply.Pos.Z, 4 );
		// a vehicle that is not linked is ignored
		var other = new FakeEntity( 61, "prop_vehicle_prisoner_pod" ) { Vehicle = true };
		var p2 = Dev.Player( 8 );
		w.Hooks.PlayerLeaveVehicle( p2, other );
		Assert.Null( p2.EyeSet );
	}

	[Fact]
	public void ExitPointLinksEntitiesOneByOne()
	{
		var (w, f) = Mk();
		var ep = new WireExitPoint( w );
		var ply = Dev.Player();
		Dev.Own( ep, ply );
		var v1 = new FakeEntity( 60, "prop_vehicle_prisoner_pod" ) { Vehicle = true };
		var v2 = new FakeEntity( 61, "prop_vehicle_prisoner_pod" ) { Vehicle = true };
		Dev.Set( Dev.Drive( ep, "Entities" ), new List<object> { WireEntityRef.Of( v1 ), WireEntityRef.Of( v2 ) } );
		Assert.Empty( ep.Entities );
		Dev.Tick( w, 40 );
		Assert.Equal( 2, ep.Entities.Count );
		Assert.Contains( "Entities linked: 2", ep.OverlayText );
		Assert.True( ep.UnlinkEnt( v1 ) );
		Assert.Single( ep.Entities );
	}
}
