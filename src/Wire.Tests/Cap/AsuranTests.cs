using System;
using System.Linq;
using Wire.Cap.Asuran;
using Wire.Cap.Stargate;
using Wire.Entities;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

/// <summary>The translated Asuran satellite (Cap/Asuran) runs on the GMod shim against the fake game world.</summary>
public class AsuranTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateAsuran S;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = AsuranClasses.Register( W );
			S = AsuranHost.For( W ).Create( new Vec3( 0, 0, 1000 ), new Ang( 0, 0, 0 ) );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	static int Gibs( Rig r ) { r.Gw.Enter(); return ents.FindByClass( "prop_physics" ).Count( e => e.IsValid() ); }

	[Fact]
	public void SpawnMakesTheSatelliteAndItsGate()
	{
		var r = new Rig();
		Assert.Equal( "stargate_asuran", r.S.GetClass() );
		Assert.Equal( 1000, r.S.GetNetworkedInt( "health" ) );
		Assert.NotNull( r.S.Gate );
		Assert.Equal( "stargate_atlantis", r.S.Gate!.GetClass() );
		Assert.Equal( r.S, r.S.Gate.GetParent() );
		Assert.Equal( "ASURAN", r.S.Gate.GetGateName() );
		Assert.Equal( "P@", r.S.Gate.GetGateGroup() );
		Assert.True( r.S.Gate.GetLocale() );
	}

	[Fact]
	public void TheWireShieldInputSpawnsAndRemovesTheShield()
	{
		var r = new Rig();
		r.S.TriggerInput( "Active", 1.0 );
		r.S.TriggerInput( "AsuranShield", 1.0 );
		r.Run( 0.5 );
		Assert.NotNull( r.S.Shield );
		Assert.True( r.S.Shield!.IsValid() );
		Assert.Same( r.S, r.S.Shield.GetParent() );
		r.S.TriggerInput( "AsuranShield", 0.0 );
		r.Run( 0.5 );
		Assert.Null( r.S.Shield );
	}

	[Fact]
	public void TheWireVectorAndItsComponents()
	{
		var r = new Rig();
		r.S.TriggerInput( "Vector", new Vec3( 1, 2, 3 ) );
		r.S.TriggerInput( "X", 10.0 );
		r.S.TriggerInput( "Z", 30.0 );
		Assert.Equal( new Vec3( 10, 2, 30 ), r.S.WireVec );
	}

	[Fact]
	public void HyperspaceOutMovesTheSatellite()
	{
		var r = new Rig();
		r.S.HyperspaceOut( new Vec3( 5000, 0, 1000 ) );
		Assert.Equal( new Vec3( 5000, 0, 1000 ), r.S.GetPos() );
	}

	[Fact]
	public void DoKillRemovesTheSatelliteAndItsGateAndThrowsSixGibs()
	{
		var r = new Rig();
		var gate = r.S.Gate!;
		var before = Gibs( r );
		r.S.DoKill();
		Assert.False( gate.IsValid() );
		Assert.Equal( before + 6, Gibs( r ) );
		r.Run( 11 );
		Assert.Equal( before, Gibs( r ) );
	}

	[Fact]
	public void DamageCountsDownTheHealth()
	{
		var r = new Rig();
		r.S.OnTakeDamage( new DamageInfo { Damage = 250 } );
		Assert.Equal( 750, r.S.GetNetworkedInt( "health" ) );
	}

	[Fact]
	public void TheDeviceHostsTheScriptedSatelliteAndItsGateIsListedAsAPart()
	{
		var game = new FakeWorld();
		var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var d = (CapEntityDevice)EntityRegistry.Create( w, "stargate_asuran" )!;
		var fe = (FakeEntity)game.EntityOf( d )!;
		fe.Pos = new Vec3( 0, 0, 500 );
		game.All.Add( fe );
		for ( int i = 0; i < 20; i++ ) w.Tick();
		var sat = AsuranHost.For( w ).Of( d );
		Assert.NotNull( sat );
		Assert.Same( sat, GateHost.For( w ).EntityOf( d ) );
		Assert.Contains( sat!.Gate, GateHost.For( w ).PartsOf( d ) );
		Assert.Equal( d, GateHost.For( w ).DeviceOf( sat.Gate! ) );
		var (parts, _) = GateHost.For( w ).Snapshot( d );
		Assert.Contains( "stargate_atlantis", parts );
		d.TriggerInput( "AsuranShield", 1.0, null );
		d.TriggerInput( "Active", 1.0, null );
		for ( int i = 0; i < 20; i++ ) w.Tick();
		Assert.NotNull( sat.Shield );
		d.Remove();
		Assert.False( sat.IsValid() );
		Assert.False( sat.Gate!.IsValid() );
	}

	[Fact]
	public void ARiderInAnApcDrivesAndRaisesTheShield()
	{
		var game = new FakeWorld();
		var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var ply = new FakePlayer( 1, "ply" ) { Pos = new Vec3( 0, 0, 0 ), HealthValue = 100 };
		var apc = new FakeEntity( 60, "prop_vehicle_jeep" ) { Vehicle = true, Passenger = ply, Pos = new Vec3( 0, 0, 900 ) };
		var d = (CapEntityDevice)EntityRegistry.Create( w, "stargate_asuran" )!;
		var fe = (FakeEntity)game.EntityOf( d )!;
		fe.Pos = new Vec3( 0, 0, 1000 ); fe.Phys ??= new FakePhysics();
		game.All.Add( fe ); game.All.Add( apc ); game.Players.Add( ply ); game.All.Add( ply );
		for ( int i = 0; i < 5; i++ ) w.Tick();
		var sat = AsuranHost.For( w ).Of( d )!;
		var gw = GmodWorld.For( w ).Enter();
		sat.StartTouch( gw.Wrap( apc ) );
		Assert.Equal( 60, sat.APC!.EntIndex() );
		ply.Keys.Add( GmodConst.IN_ATTACK2 );
		ply.Keys.Add( GmodConst.IN_FORWARD );
		for ( int i = 0; i < 10; i++ ) w.Tick();
		Assert.NotNull( sat.Shield );
		sat.PhysicsUpdate( sat.GetPhysicsObject()!, 0.05 );
		Assert.True( sat.Accel.FWD > 0 );
	}
}
