using System.Collections.Generic;
using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>A player that remembers (and takes) the damage it is dealt.</summary>
class Victim : FakePlayer, IGameEntity
{
	public Victim( int i = 9 ) : base( i, "Vic" ) { HealthValue = 100; }
	public readonly List<double> Hits = new();
	void IGameEntity.TakeDamage( double amount, IGameEntity? attacker, IGameEntity? inflictor ) { Hits.Add( amount ); HealthValue -= amount; }
}

[Collection( "space" )]
public class SpaceLifeTests
{
	// ---- exchangers ----

	[Fact]
	public void AirExchangerSuppliesAPersonForEnergyAndOxygen()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 1000), ("oxygen", 1000, 1000), ("carbon dioxide", 1000, 0) );
		var a = Sp.On( new AirExchanger( w ), n );
		Assert.Equal( "base_air_exchanger", a.ClassName );
		a.SetActive( 1 );
		Assert.Equal( 1, Dev.N( a, "Out" ) );
		Assert.Equal( 0, a.UsePerson() );
		Assert.Equal( 995, Sp.Net( n, "energy" ) );
		Assert.Equal( 995, Sp.Net( n, "oxygen" ) );
		Assert.Equal( 5, Sp.Net( n, "carbon dioxide" ) );
		Assert.Equal( 0, a.UsePersonPressure( 0 ) );
		Assert.Equal( 5, a.UsePersonPressure( 30 ) );
	}

	[Fact]
	public void AirExchangerRunsDryAndStops()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 3), ("oxygen", 1000, 1000) );
		var a = Sp.On( new AirExchanger( w ), n );
		a.SetActive( 1 );
		a.Think();
		Assert.Equal( 0, a.Active );
	}

	[Fact]
	public void TemperatureExchangerHeatsAColdPerson()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 1000), ("water", 1000, 1000) );
		var t = Sp.On( new TemperatureExchanger( w ), n );
		Assert.Equal( "base_temperature_exchanger", t.ClassName );
		t.SetActive( 1 );
		Assert.Equal( 40, t.CoolDown( 250 ) );
		Assert.Equal( 0, t.CoolDown( 295 ) );
	}

	// ---- suit / LsCheck ----

	static (WireWorld W, Victim P, LsPlayer S) Rig( bool planet )
	{
		var w = Sp.W();
		if ( planet ) Sp.Earth( w );
		var p = new Victim();
		return (w, p, LifeSupport.Of( w ).Suit( p ));
	}

	[Fact]
	public void SuitBreathesFromTheTankInSpace()
	{
		var (w, p, s) = Rig( false );
		LifeSupport.Of( w ).Check( w, p );
		Assert.Equal( 195, s.Air );
		Assert.Equal( 195, s.Energy );
	}

	[Fact]
	public void BreathableAirTopsTheSuitUpAndHealsOverTime()
	{
		var (w, p, s) = Rig( true );
		p.HealthValue = 50;
		s.Recover = 10;
		LifeSupport.Of( w ).Check( w, p );
		Assert.Equal( 55, p.HealthValue );
		Assert.Equal( 5, s.Recover );
		Assert.Empty( p.Hits );
	}

	[Fact]
	public void EmptyTankSuffocates()
	{
		var (w, p, s) = Rig( false );
		s.Air = 0;
		LifeSupport.Of( w ).Check( w, p );
		Assert.Equal( new[] { 10.0 }, p.Hits );
		Assert.Equal( 10, s.Recover );
	}

	[Fact]
	public void DeathResetsTheSuit()
	{
		var (w, p, s) = Rig( false );
		s.Air = 0; p.HealthValue = 5;
		LifeSupport.Of( w ).Check( w, p );
		Assert.Equal( 200, s.Air );
		Assert.Equal( 200, s.Energy );
	}

	[Fact]
	public void DeadPlayersAreSkipped()
	{
		var (w, p, s) = Rig( false );
		p.IsAlive = false;
		LifeSupport.Of( w ).Check( w, p );
		Assert.Equal( 200, s.Air );
	}

	[Fact]
	public void PodOxygenIsUsedBeforeTheSuit()
	{
		var (w, p, s) = Rig( false );
		var pod = new FakeEntity( 3, "prop_vehicle_prisoner_pod" );
		p.Parent = pod;
		RdSystem.Of( w ).AddResource( pod, "oxygen", 100, 100 );
		RdSystem.Of( w ).AddResource( pod, "energy", 100, 100 );
		LifeSupport.Of( w ).Check( w, p );
		Assert.Equal( 95, RdSystem.Of( w ).GetResourceAmount( pod, "oxygen" ) );
		Assert.Equal( 200, s.Air );
		Assert.True( RdSystem.Of( w ).GetResourceAmount( pod, "energy" ) < 100 );
	}

	[Fact]
	public void AirExchangerInRangeFeedsTheSuit()
	{
		var (w, p, s) = Rig( false );
		var n = Sp.Grid( w, ("energy", 1000, 1000), ("oxygen", 1000, 1000), ("carbon dioxide", 1000, 0) );
		var a = Sp.On( new AirExchanger( w ) { PosOverride = new Vec3( 50, 0, 0 ) }, n );
		a.SetActive( 1 );
		LifeSupport.Of( w ).Check( w, p );
		Assert.Equal( 200, s.Air );
		Assert.Equal( 995, Sp.Net( n, "oxygen" ) );
	}

	[Fact]
	public void LifeSupportCanBeSwitchedOff()
	{
		var (w, p, s) = Rig( false );
		LifeSupport.Of( w ).Enabled = false;
		LifeSupport.Of( w ).Check( w, p );
		Assert.Equal( 200, s.Air );
	}

	// ---- dispenser ----

	[Fact]
	public void DispenserRefillsTheSuit()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("oxygen", 10000, 10000), ("energy", 10000, 10000), ("water", 10000, 10000), ("nitrogen", 10000, 10000) );
		var d = Sp.On( new OtherDispenser( w ), n );
		Assert.Equal( "other_dispenser", d.ClassName );
		var p = new Victim();
		var s = LifeSupport.Of( w ).Suit( p );
		s.Air = 0; s.Energy = 0; s.Coolant = 0;
		d.Use( p, null );
		Assert.Equal( 4000, s.Air );
		Assert.Equal( 4000, s.Energy );
		Assert.Equal( 4000, s.Coolant );
		Assert.Equal( 10000 - 2667, Sp.Net( n, "oxygen" ) );
	}

	[Fact]
	public void DispenserGivesWhatItHasWithBonus()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("oxygen", 10000, 100) );
		var d = Sp.On( new OtherDispenser( w ), n );
		var p = new Victim();
		var s = LifeSupport.Of( w ).Suit( p );
		s.Air = 0;
		d.SetActive( null, p );
		Assert.Equal( 150, s.Air );
		Assert.Equal( 0, Sp.Net( n, "oxygen" ) );
	}

	// ---- lamp / spotlight ----

	[Fact]
	public void LampDrawsEnergyAndGoesOutWhenEmpty()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 6) );
		var l = Sp.On( new OtherLamp( w ), n );
		Assert.Equal( "other_lamp", l.ClassName );
		l.TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( l, "On" ) );
		l.Think();
		Assert.True( l.Flashlight );
		Assert.Equal( 2, Sp.Net( n, "energy" ) );
		l.Think();
		Assert.Equal( 0, l.Active );
		l.Think();
		Assert.False( l.Flashlight );
	}

	[Fact]
	public void SpotlightIsAWiderLamp()
	{
		var w = Sp.W();
		var s = new OtherSpotlight( w );
		var l = new OtherLamp( w );
		Assert.Equal( "other_spotlight", s.ClassName );
		Assert.True( s.LightFov > l.LightFov );
	}

	// ---- probe ----

	[Fact]
	public void ProbeReadsTheAirAroundIt()
	{
		var w = Sp.W();
		Sp.Earth( w );
		var n = Sp.Grid( w, ("energy", 1000, 100) );
		var p = Sp.On( new OtherProbe( w ), n );
		Assert.Equal( "other_probe", p.ClassName );
		OtherProbe.ResetBeep();
		p.TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( p, "On" ) );
		Assert.Equal( 21, Dev.N( p, "O2 Level" ), 3 );
		Assert.Equal( 288, Dev.N( p, "Temperature" ) );
		Assert.Equal( 1, Dev.N( p, "Gravity" ) );
		Assert.Equal( 96, Sp.Net( n, "energy" ) );
		Assert.Equal( "Earth", p.DisplayName );
		p.TriggerInput( "On", 0.0, null );
		Assert.Equal( 0, Dev.N( p, "O2 Level" ) );
	}

	[Fact]
	public void ProbeNeedsEnergy()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 0) );
		var p = Sp.On( new OtherProbe( w ), n );
		p.TriggerInput( "On", 1.0, null );
		Assert.Equal( 0, p.Active );
	}

	// ---- screen ----

	[Fact]
	public void ScreenPicksResourcesAndOpensItsMenu()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 20) );
		var s = Sp.On( new OtherScreen( w ), n );
		Assert.Equal( "other_screen", s.ClassName );
		Assert.True( s.AddScreenResource( "energy" ) );
		Assert.False( s.AddScreenResource( "energy" ) );
		Assert.True( s.RemoveScreenResource( "energy" ) );
		var p = new Victim();
		s.Use( p, null );
		Assert.Single( s.MenuOpened );
		s.TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, s.Active );
		s.Think();
		Assert.Equal( 16, Sp.Net( n, "energy" ) );
	}

	// ---- nature ----

	[Fact]
	public void PlantTurnsCarbonDioxideIntoOxygen()
	{
		var w = Sp.W();
		var e = new SbEnvironmentEntity( w );
		e.CreateEnvironment( 1, 1, 1, 288, 20, 10, 70, 0, "Greenhouse" );
		e.SetSize( 300 );
		double co2 = e.Env.Co2;
		var n = Sp.Grid( w, ("water", 1000, 10) );
		var p = Sp.On( new NaturePlant( w ), n );
		Assert.Equal( "nature_plant", p.ClassName );
		p.Think();
		Assert.Equal( co2 - 3, e.Env.Co2, 3 );
		Assert.Equal( 9, Sp.Net( n, "water" ) );
	}

	[Fact]
	public void PlantWithoutWaterWithersAndRepairResets()
	{
		var w = Sp.W();
		var p = new NaturePlant( w );
		p.Water = 0;
		p.Think();
		Assert.Equal( 0, p.Active );
		p.SetActive( 1 );
		Assert.Equal( 100, p.Water );
	}

	[Fact]
	public void TreeMakesOxygenAtItsRate()
	{
		var w = Sp.W();
		var e = new SbEnvironmentEntity( w );
		e.CreateEnvironment( 1, 1, 1, 288, 20, 10, 70, 0, "Greenhouse" );
		e.SetSize( 300 );
		double o2 = e.Env.O2;
		var t = new NatureDevTree( w );
		Assert.Equal( "nature_dev_tree", t.ClassName );
		t.SetRate( 5 );
		t.Think();
		Assert.Equal( o2 + 5, e.Env.O2, 3 );
		t.OnTakeDamage( 50 );
		Assert.True( t.IsValid );
	}

	[Fact]
	public void BaseRd3EntityIsJustAResourceHolder()
	{
		var w = Sp.W();
		var r = new Rd3Entity( w );
		Assert.Equal( "base_rd3_entity", r.ClassName );
		r.AddResource( "energy", 100, 30 );
		Assert.Equal( 30, r.GetResourceAmount( "energy" ) );
	}
}
