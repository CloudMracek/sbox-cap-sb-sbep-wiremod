using Wire.Cap.Weapons;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>malp (Cap/Weapons/Malp.cs, MalpCl.cs) and weapon_malp_remote, on the shim without the engine.</summary>
public class MalpTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public Malp Make() { var m = (Malp)Gw.Create( "malp" ); m.Spawn(); return m; }
		public void Run( double s ) { for ( var i = 0; i < s / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void InitializeSetsTheLifeSupportTableAndHealth()
	{
		var m = new Rig().Make();
		Assert.Equal( 1000, m.Healthh );
		Assert.Equal( 20.94, m.environment["o2"] );
		Assert.Equal( 288, m.environment["temperature"] );
		Assert.False( m.damaged );
	}

	[Fact]
	public void SpawnWheelsMakesSixAndRemoveTakesThemOut()
	{
		var r = new Rig();
		var m = r.Make();
		m.SpawnWheels( null );
		for ( var i = 1; i <= 6; i++ ) Assert.True( m.MalpWheels[i]!.IsValid() );
		var w = m.MalpWheels[3]!;
		m.Remove();
		Assert.False( w.IsValid() );
	}

	[Fact]
	public void EnvironmentTimerWritesTheWireOutputsWithoutSpacebuild()
	{
		var r = new Rig();
		var m = r.Make();
		r.Run( 0.5 );
		Assert.False( m.CAF );
		Assert.True( m.environment.ContainsKey( "gravity" ) );
	}

	[Fact]
	public void DamageBelow300StartsTheSenseTimerAndBelowZeroDestroys()
	{
		var r = new Rig();
		var m = r.Make();
		m.OnTakeDamage( new Wire.Gmod.DamageInfo { Damage = 1500 } ); // 1000 - 750 = 250
		Assert.True( m.damaged );
		Assert.False( m.Destroyed );
		m.OnTakeDamage( new Wire.Gmod.DamageInfo { Damage = 1000 } ); // 250 - 500 < 0
		Assert.True( m.Destroyed );
		Assert.True( m.SignalLost );
	}

	[Fact]
	public void RemoteWeaponStartsAndEndsTheControlOfTheOwnersMalp()
	{
		var r = new Rig();
		var m = r.Make();
		var p = (Entity)r.Gw.Create( "weapon_gdo" ); // any entity stands for the player
		m.Owner = p;
		var swep = (WeaponMalpRemote)r.Gw.Create( "weapon_malp_remote" );
		swep.Owner = p;
		swep.PrimaryAttack();
		Assert.True( m.Control );
		Assert.Same( p, m.Controler );
		swep.SecondaryAttack();
		Assert.False( m.Control );
	}
}
