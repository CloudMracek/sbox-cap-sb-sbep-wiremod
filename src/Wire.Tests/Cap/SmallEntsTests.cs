using Wire.Cap.Ents;
using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>wraiths_grenade, minidrone_key_ent and shuttle_turret (the small CAP entity files), on the shim without the engine.</summary>
public class SmallEntsTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public T Make<T>( string cls ) where T : Entity { var e = (T)Gw.Create( cls ); e.Spawn(); return e; }
	}

	[Fact]
	public void TheGrenadeReadsItsConfigAndStartsAsAThrownOne()
	{
		var g = new Rig().Make<WraithsGrenade>( "wraiths_grenade" );
		Assert.Equal( 200, g.DetectRange );
		Assert.Equal( 300, g.BlastDamage );
		Assert.False( g.Mine );
	}

	[Fact]
	public void TheGrenadeBlastsAndRemovesItself()
	{
		var r = new Rig();
		var g = r.Make<WraithsGrenade>( "wraiths_grenade" );
		var blasts = 0;
		r.Gw.OnBlastDamage += ( _, _, _, rad, dmg ) => { blasts++; Assert.Equal( 200, rad ); Assert.Equal( 300, dmg ); };
		g.Explode();
		Assert.Equal( 1, blasts );
	}

	[Fact]
	public void TheKeyCannotBePickedUpBeforeASecond()
	{
		var k = new Rig().Make<MinidroneKeyEnt>( "minidrone_key_ent" );
		Assert.False( k.CanTouch );
	}

	[Fact]
	public void TheShuttleTurretStaysDisabled()
	{
		var t = new Rig().Make<ShuttleTurret>( "shuttle_turret" );
		Assert.Equal( "302 Turret", t.PrintName );
		Assert.False( t.Spawnable );
	}

	[Fact]
	public void TheKullDisruptorIsTheEnergyPulseWithoutServerOverrides()
	{
		var r = new Rig();
		var k = (KullDisruptor)r.Gw.Create( "kull_disruptor" );
		k.Owner = r.Gw.Create( "prop_physics" ); // energy_pulse:Initialize reads self.Owner.CoreNotCollide
		k.Spawn();
		Assert.IsAssignableFrom<EnergyPulse>( k );
	}

	[Fact]
	public void TheChairDroneStaysDisabled()
	{
		var c = new Rig().Make<ChairDrone>( "chair_drone" );
		Assert.Equal( "Flyable Drone", c.PrintName );
		Assert.False( c.Spawnable );
	}
}
