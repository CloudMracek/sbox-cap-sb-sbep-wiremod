using Wire.Space.Ent;
using Wire.Gmod;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using SB = Wire.Space.SB;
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
		var a = Sp.On( Sp.Make<BaseAirExchanger>( w, "base_air_exchanger" ), n );
		Assert.Equal( "base_air_exchanger", Sp.Dv( a ).ClassName );
		a.SetActive( 1 );
		Assert.Equal( 1, Dev.N( Sp.Dv( a ), "Out" ) );
		Assert.Equal( 0.0, a.UsePerson() );
		Assert.Equal( 995, Sp.Net( n, "energy" ) );
		Assert.Equal( 995, Sp.Net( n, "oxygen" ) );
		Assert.Equal( 5, Sp.Net( n, "carbon dioxide" ) );
		Assert.Equal( 0.0, System.Convert.ToDouble( a.UsePersonPressure( 0 ) ) );
		Assert.Equal( 5.0, System.Convert.ToDouble( a.UsePersonPressure( 30 ) ) );
	}

	[Fact]
	public void AirExchangerRunsDryAndStops()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 3), ("oxygen", 1000, 1000) );
		var a = Sp.On( Sp.Make<BaseAirExchanger>( w, "base_air_exchanger" ), n );
		a.SetActive( 1 );
		a.Think();
		Assert.Equal( 0, a.Active );
	}

	[Fact]
	public void TemperatureExchangerHeatsAColdPerson()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 1000), ("water", 1000, 1000) );
		var t = Sp.On( Sp.Make<BaseTemperatureExchanger>( w, "base_temperature_exchanger" ), n );
		Assert.Equal( "base_temperature_exchanger", Sp.Dv( t ).ClassName );
		Sp.Check( t );
		t.SetActive( 1 );
		Assert.Equal( 40.0, System.Convert.ToDouble( t.CoolDown( 250 ) ) );
		Assert.Equal( 0.0, System.Convert.ToDouble( t.CoolDown( 295 ) ) );
	}

	// ---- suit / LsCheck ----

	/// <summary>The player entity of the Lua (a wrapped engine player) with its suit (Ply:Ls_Init()).</summary>
	static (WireWorld W, Victim P, Entity Ply) Rig( bool planet )
	{
		var w = Sp.W( map: true );
		var game = (FakeWorld)w.Game!;
		w.TickInterval = 0.05;
		if ( planet ) Sp.Earth( w );
		var p = new Victim();
		var ply = GmodWorld.For( w ).Enter().Wrap( p );
		ply.Ls_Init();
		return (w, p, ply);
	}

	/// <summary>ply.suit[k]</summary>
	static double Su( Entity ply, string k ) => (double)((Dictionary<string, object?>)ply["suit"]!)[k]!;
	static void SetSu( Entity ply, string k, double v ) => ((Dictionary<string, object?>)ply["suit"]!)[k] = v;

	[Fact]
	public void SuitBreathesFromTheTankInSpace()
	{
		var (w, p, s) = Rig( false );
		s.LsCheck();
		Assert.Equal( 195, Su( s, "air" ) );
		Assert.Equal( 195, Su( s, "energy" ) );
	}

	[Fact]
	public void BreathableAirTopsTheSuitUpAndHealsOverTime()
	{
		var (w, p, s) = Rig( true );
		p.HealthValue = 50;
		SetSu( s, "recover", 10 );
		s.LsCheck();
		Assert.Equal( 55, p.HealthValue );
		Assert.Equal( 5, Su( s, "recover" ) );
		Assert.Empty( p.Hits );
	}

	[Fact]
	public void EmptyTankSuffocates()
	{
		var (w, p, s) = Rig( false );
		SetSu( s, "air", 0 );
		s.LsCheck();
		Assert.Equal( new[] { 10.0 }, p.Hits );
		Assert.Equal( 10, Su( s, "recover" ) );
	}

	[Fact]
	public void DeathResetsTheSuit()
	{
		var (w, p, s) = Rig( false );
		SetSu( s, "air", 0 ); p.HealthValue = 5;
		s.LsCheck();
		Assert.Equal( 200, Su( s, "air" ) );
		Assert.Equal( 200, Su( s, "energy" ) );
	}

	[Fact]
	public void DeadPlayersAreSkipped()
	{
		var (w, p, s) = Rig( false );
		p.IsAlive = false;
		s.LsCheck();
		Assert.Equal( 200, Su( s, "air" ) );
	}

	[Fact]
	public void PodOxygenIsUsedBeforeTheSuit()
	{
		var (w, p, s) = Rig( false );
		var pod = new FakeEntity( 3, "prop_vehicle_prisoner_pod" );
		p.Parent = pod;
		RD.Of( w ).AddResource( pod, "oxygen", 100, 100 );
		RD.Of( w ).AddResource( pod, "energy", 100, 100 );
		s.LsCheck();
		Assert.Equal( 95, RD.Of( w ).GetResourceAmount( pod, "oxygen" ) );
		Assert.Equal( 200, Su( s, "air" ) );
		Assert.True( RD.Of( w ).GetResourceAmount( pod, "energy" ) < 100 );
	}

	[Fact]
	public void AirExchangerInRangeFeedsTheSuit()
	{
		var (w, p, s) = Rig( false );
		var n = Sp.Grid( w, ("energy", 1000, 1000), ("oxygen", 1000, 1000), ("carbon dioxide", 1000, 0) );
		var a = Sp.On( Sp.Make<BaseAirExchanger>( w, "base_air_exchanger" ).Also( x => x.SetPos( new Vec3( 50, 0, 0 ) ) ), n );
		a.SetActive( 1 );
		s.LsCheck();
		Assert.Equal( 200, Su( s, "air" ) );
		Assert.Equal( 995, Sp.Net( n, "oxygen" ) );
	}

	[Fact]
	public void LifeSupportCanBeSwitchedOff()
	{
		var (w, p, s) = Rig( false );
		LS.Of( w ).__Destruct();
		s.LsCheck();
		Assert.Equal( 200, Su( s, "air" ) );
	}

	// ---- dispenser ----

	[Fact]
	public void DispenserRefillsTheSuit()
	{
		var (w, p, s) = Rig( false );
		var n = Sp.Grid( w, ("oxygen", 10000, 10000), ("energy", 10000, 10000), ("water", 10000, 10000), ("nitrogen", 10000, 10000) );
		var d = Sp.On( Sp.Make<OtherDispenser>( w, "other_dispenser" ), n );
		Assert.Equal( "other_dispenser", Sp.Dv( d ).ClassName );
		SetSu( s, "air", 0 ); SetSu( s, "energy", 0 ); SetSu( s, "coolant", 0 );
		d.SetActive( null, s );
		Assert.Equal( 4000, Su( s, "air" ) );
		Assert.Equal( 4000, Su( s, "energy" ) );
		Assert.Equal( 4000, Su( s, "coolant" ) );
		Assert.Equal( 10000 - 2667, Sp.Net( n, "oxygen" ) );
	}

	[Fact]
	public void DispenserGivesWhatItHasWithBonus()
	{
		var (w, p, s) = Rig( false );
		var n = Sp.Grid( w, ("oxygen", 10000, 100) );
		var d = Sp.On( Sp.Make<OtherDispenser>( w, "other_dispenser" ), n );
		SetSu( s, "air", 0 );
		d.SetActive( null, s );
		Assert.Equal( 150, Su( s, "air" ) );
		Assert.Equal( 0, Sp.Net( n, "oxygen" ) );
	}

	// ---- lamp / spotlight ----

	[Fact]
	public void LampDrawsEnergyAndGoesOutWhenEmpty()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 6) );
		var l = Sp.On( Sp.Make<OtherLamp>( w, "other_lamp" ), n );
		Assert.Equal( "other_lamp", Sp.Dv( l ).ClassName );
		Sp.Dv( l ).TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( Sp.Dv( l ), "On" ) );
		l.Think();
		Assert.NotNull( l.flashlight );
		Assert.Equal( 2, Sp.Net( n, "energy" ) );
		l.Think();
		Assert.Equal( 0, l.Active );
		l.Think();
		Assert.Null( l.flashlight );
	}

	[Fact]
	public void SpotlightIsAWiderLamp()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 1000) );
		var s = Sp.On( Sp.Make<OtherSpotlight>( w, "other_spotlight" ), n );
		var l = Sp.On( Sp.Make<OtherLamp>( w, "other_lamp" ), n );
		Assert.Equal( "other_spotlight", Sp.Dv( s ).ClassName );
		foreach ( var x in new Entity[] { s, l } ) { Sp.Dv( (BaseRd3Entity)x ).TriggerInput( "On", 1.0, null ); }
		s.Think(); l.Think();
		Assert.True( double.Parse( s.flashlight!.KeyValues["lightfov"] ) > double.Parse( l.flashlight!.KeyValues["lightfov"] ) );
	}

	// ---- probe ----

	[Fact]
	public void ProbeReadsTheAirAroundIt()
	{
		var w = Sp.W();
		Sp.Earth( w );
		var n = Sp.Grid( w, ("energy", 1000, 100) );
		var p = Sp.Check( Sp.On( Sp.Make<OtherProbe>( w, "other_probe" ), n ) );
		Assert.Equal( "other_probe", Sp.Dv( p ).ClassName );
		Sp.Dv( p ).TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( Sp.Dv( p ), "On" ) );
		Assert.Equal( 21, Dev.N( Sp.Dv( p ), "O2 Level" ), 3 );
		Assert.Equal( 288, Dev.N( Sp.Dv( p ), "Temperature" ) );
		Assert.Equal( 1, Dev.N( Sp.Dv( p ), "Gravity" ) );
		Assert.Equal( 96, Sp.Net( n, "energy" ) );
		Assert.Equal( "Earth", p.GetNetworkedString( "8" ) );
		Sp.Dv( p ).TriggerInput( "On", 0.0, null );
		Assert.Equal( 0, Dev.N( Sp.Dv( p ), "O2 Level" ) );
	}

	[Fact]
	public void ProbeNeedsEnergy()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 0) );
		var p = Sp.Check( Sp.On( Sp.Make<OtherProbe>( w, "other_probe" ), n ) );
		Sp.Dv( p ).TriggerInput( "On", 1.0, null );
		Assert.Equal( 0, p.Active );
	}

	// ---- screen ----

	[Fact]
	public void ScreenPicksResourcesAndOpensItsMenu()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 20) );
		var s = Sp.On( Sp.Make<OtherScreen>( w, "other_screen" ), n );
		Assert.Equal( "other_screen", Sp.Dv( s ).ClassName );
		var ply = GmodWorld.For( w ).Enter().Wrap( new Victim() );
		var gw = GmodWorld.For( w );
		string id = s.EntIndex().ToString();
		gw.RunConCommand( ply, "AddLSSCreenResource", id, "energy" );
		gw.RunConCommand( ply, "AddLSSCreenResource", id, "energy" ); // already there
		Assert.Single( (List<object?>)s["resources"]! );
		gw.RunConCommand( ply, "RemoveLSSCreenResource", id, "energy" );
		Assert.Empty( (List<object?>)s["resources"]! );
		var sent = new List<string>();
		gw.OnNet += ( name, to, args ) => sent.Add( name );
		s.Use( ply );
		Assert.Contains( "LS_Open_Screen_Menu", sent );
		Sp.Dv( s ).TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, s.Active );
		s.Think();
		Assert.Equal( 16, Sp.Net( n, "energy" ) );
	}

	static double Air( BaseSbEnvironment e, string k ) => (double)((Dictionary<string, object?>)e.sbenvironment["air"]!)[k]!;

	// ---- nature ----

	[Fact]
	public void PlantTurnsCarbonDioxideIntoOxygen()
	{
		var w = Sp.W();
		var e = Sp.Make<BaseSbEnvironment>( w, "base_sb_environment" );
		e.CreateEnvironment( 1, 1, 1, 288, 20, 10, 70, 0, "Greenhouse" );
		e.SetSize( 300 );
		double co2 = Air( e, "co2" );
		var n = Sp.Grid( w, ("water", 1000, 10) );
		var p = Sp.Check( Sp.On( Sp.Make<NaturePlant>( w, "nature_plant" ), n ) );
		Assert.Equal( "nature_plant", Sp.Dv( p ).ClassName );
		p.Think();
		Assert.Equal( co2 - 3, Air( e, "co2" ), 3 );
		Assert.Equal( 9, Sp.Net( n, "water" ) );
	}

	[Fact]
	public void PlantWithoutWaterWithersAndRepairResets()
	{
		var w = Sp.W();
		var p = Sp.Make<NaturePlant>( w, "nature_plant" );
		p.water = 0;
		p.Think();
		Assert.Equal( 0, p.Active );
		p.SetActive( 1 );
		Assert.Equal( 100, p.water );
	}

	[Fact]
	public void TreeMakesOxygenAtItsRate()
	{
		var w = Sp.W();
		var e = Sp.Make<BaseSbEnvironment>( w, "base_sb_environment" );
		e.CreateEnvironment( 1, 1, 1, 288, 20, 10, 70, 0, "Greenhouse" );
		e.SetSize( 300 );
		double o2 = Air( e, "o2" );
		var t = Sp.Check( Sp.Make<NatureDevTree>( w, "nature_dev_tree" ) );
		Assert.Equal( "nature_dev_tree", Sp.Dv( t ).ClassName );
		t.SetRate( 5 );
		t.Think();
		Assert.Equal( o2 + 5, Air( e, "o2" ), 3 );
		t.OnTakeDamage( new DamageInfo() );
		Assert.True( t.IsValid() );
	}

	[Fact]
	public void BaseRd3EntityIsJustAResourceHolder()
	{
		var w = Sp.W();
		var r = Sp.Make<BaseRd3Entity>( w, "base_rd3_entity" );
		Assert.Equal( "base_rd3_entity", Sp.Dv( r ).ClassName );
		r.AddResource( "energy", 100, 30 );
		Assert.Equal( 30, r.GetResourceAmount( "energy" ) );
	}
}
