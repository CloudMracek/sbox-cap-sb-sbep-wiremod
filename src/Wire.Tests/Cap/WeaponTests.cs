using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Weapons;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Cap;

public class TurretSimTests
{
	[Fact]
	public void BarrelApproachesTheTargetBySpeedPerThink()
	{
		var t = new TurretSim( TurretSim.ParamsOf( "sg_turret_destsmall" )! );
		Assert.Equal( -25, t.Pitch );
		t.Track( Vec3.Zero, new Vec3( 0, 1000, 0 ) );
		Assert.Equal( 0.5, t.Yaw, 6 );
		Assert.Equal( -24.5, t.Pitch, 6 );
	}

	[Fact]
	public void PitchStaysInsideTheClamps()
	{
		var t = new TurretSim( TurretSim.ParamsOf( "sg_turret_shiprail" )! ); // -50 .. -5
		for ( var i = 0; i < 400; i++ ) t.Track( Vec3.Zero, new Vec3( 1000, 0, -1000 ) ); // straight down 45: clamped to -5
		Assert.Equal( -5, t.Pitch, 6 );
		for ( var i = 0; i < 400; i++ ) t.Track( Vec3.Zero, new Vec3( 1000, 0, 5000 ) ); // far up: clamped to -50
		Assert.Equal( -50, t.Pitch, 6 );
	}

	[Fact]
	public void YawTakesTheShortWayRound()
	{
		var t = new TurretSim( TurretSim.ParamsOf( "sg_turret_destmed" )! ) { Yaw = 179.8 };
		t.Track( Vec3.Zero, new Vec3( -1000, -10, 0 ) );
		Assert.True( t.Yaw < -179 || t.Yaw > 179 );
	}

	[Fact]
	public void CooldownHoldsTheNextShot()
	{
		var t = new TurretSim( TurretSim.ParamsOf( "sg_turret_destsmall" )! ) { Active = true, Fire = true };
		Assert.True( t.Ready( 0 ) );
		t.Fired( 0, 0.5 );
		Assert.False( t.Ready( 0.9 ) );
		Assert.True( t.Ready( 1.0 ) );
	}

	[Fact]
	public void BoltBlastFallsOffWithDistance()
	{
		var b = new Bolt { Size = 10 };
		Assert.Equal( 320, b.Radius );
		Assert.Equal( 430, b.Damage );
		Assert.Equal( 430, b.DamageAt( 0 ) );
		Assert.Equal( 215, b.DamageAt( 160 ) );
		Assert.Equal( 0, b.DamageAt( 320 ) );
		b.Passes = 4;
		Assert.Equal( 215, b.DamageAt( 0 ) );
		b.Stun = true;
		Assert.Equal( 0, b.DamageAt( 0 ) );
	}
}

public class WeaponHostTests
{
	static (FakeWorld game, WireWorld w, CapEntityDevice t, FakeEntity ent) Setup( string cls )
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var t = (CapEntityDevice)EntityRegistry.Create( w, cls )!;
		var e = (FakeEntity)game.EntityOf( t )!;
		e.Pos = Vec3.Zero;
		return (game, w, t, e);
	}

	[Fact]
	public void TurretAimsAtTheVectorAndFiresABolt()
	{
		var (game, w, t, _) = Setup( "sg_turret_destsmall" );
		t.TriggerInput( "Vector", new Vec3( 1000, 0, 0 ), null );
		t.TriggerInput( "Active", 1.0, null );
		t.TriggerInput( "Fire", 1.0, null );
		var host = WeaponHost.For( w );
		for ( var i = 0; i < 5; i++ ) w.Tick();
		Assert.Equal( 1, host.BoltsFired );
		Assert.Equal( -25 + 5 * 0.5, host.Of( t )!.Pitch, 6 );
		var b = host.Bolts.Single();
		Assert.True( b.Velocity.X > 10000 );
		var x = b.Pos.X;
		w.Tick();
		Assert.True( b.Pos.X > x );
	}

	[Fact]
	public void InactiveOrNotFiringTurretStaysQuiet()
	{
		var (_, w, t, _) = Setup( "sg_turret_destsmall" );
		t.TriggerInput( "Vector", new Vec3( 1000, 0, 0 ), null );
		t.TriggerInput( "Fire", 1.0, null );
		for ( var i = 0; i < 5; i++ ) w.Tick();
		Assert.Equal( 0, WeaponHost.For( w ).BoltsFired );
		t.TriggerInput( "Active", 1.0, null ); t.TriggerInput( "Fire", 0.0, null );
		for ( var i = 0; i < 5; i++ ) w.Tick();
		Assert.Equal( 0, WeaponHost.For( w ).BoltsFired );
	}

	[Fact]
	public void BoltBlastsWhatItHitsAndIsConsumed()
	{
		var (game, w, _, _) = Setup( "sg_turret_destsmall" );
		var victim = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 600, 0, 0 ) };
		game.Entities[900] = victim; game.Found.Add( victim );
		game.TraceFn = ( kind, d ) => d.EndPos.X >= 600 ? new TraceResult { Hit = true, HitPos = new Vec3( 600, 0, 0 ), Entity = victim, HitNonWorld = true } : TraceResult.Miss( d );
		var host = WeaponHost.For( w );
		host.SpawnBolt( new Vec3( 0, 0, 0 ), new Vec3( 1, 0, 0 ), 10, false, null, null, scatter: 0 );
		for ( var i = 0; i < 3; i++ ) w.Tick();
		Assert.Empty( host.Bolts );
		Assert.Contains( victim.Log, l => l.StartsWith( "damage 430" ) );
	}

	[Fact]
	public void StunBoltHurtsNothingButStopsTheTarget()
	{
		var (game, w, _, _) = Setup( "sg_turret_destsmall" );
		var victim = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 600, 0, 0 ), Velocity = new Vec3( 50, 0, 0 ) };
		game.Entities[900] = victim; game.Found.Add( victim );
		game.TraceFn = ( kind, d ) => d.EndPos.X >= 600 ? new TraceResult { Hit = true, HitPos = new Vec3( 600, 0, 0 ), Entity = victim } : TraceResult.Miss( d );
		WeaponHost.For( w ).SpawnBolt( Vec3.Zero, new Vec3( 1, 0, 0 ), 1, true, null, null, scatter: 0 );
		for ( var i = 0; i < 3; i++ ) w.Tick();
		Assert.DoesNotContain( victim.Log, l => l.StartsWith( "damage" ) );
		Assert.Equal( Vec3.Zero, victim.GetVelocity() );
	}

	[Fact]
	public void ShieldStopsTheBoltAndTakesTheHit()
	{
		var (game, w, _, _) = Setup( "sg_turret_destsmall" );
		var g = (CapEntityDevice)EntityRegistry.Create( w, "shield_generator" )!;
		((FakeEntity)game.EntityOf( g )!).Pos = new Vec3( 500, 0, 0 );
		g.ApplySettings( new Dictionary<string, object> { ["size"] = 100.0 } );
		g.TriggerInput( "Activate", 1.0, null );
		var host = WeaponHost.For( w );
		var before = Wire.Cap.Shield.ShieldHost.For( w ).Hits;
		host.SpawnBolt( Vec3.Zero, new Vec3( 1, 0, 0 ), 10, false, null, null, scatter: 0 );
		for ( var i = 0; i < 4; i++ ) w.Tick();
		Assert.Empty( host.Bolts );
		Assert.Equal( 1, host.ShieldBlocked );
		Assert.Equal( before + 1, Wire.Cap.Shield.ShieldHost.For( w ).Hits );
	}

	[Fact]
	public void ShipRailgunShootsHitscanDamage()
	{
		var (game, w, t, _) = Setup( "sg_turret_shiprail" );
		var victim = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 1000, 0, 0 ) };
		game.Entities[900] = victim;
		game.TraceFn = ( kind, d ) => new TraceResult { Hit = true, HitPos = new Vec3( 1000, 0, 0 ), Entity = victim };
		t.TriggerInput( "Active", 1.0, null ); t.TriggerInput( "Fire", 1.0, null );
		for ( var i = 0; i < 3; i++ ) w.Tick();
		Assert.True( WeaponHost.For( w ).BulletsFired >= 1 );
		Assert.Contains( victim.Log, l => l.StartsWith( "damage 10" ) );
		Assert.Empty( WeaponHost.For( w ).Bolts );
	}
}
