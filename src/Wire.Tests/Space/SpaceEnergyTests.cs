using Wire.Space.Ent;
using Wire.Gmod;
using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SpaceEnergyTests
{
	[Fact]
	public void FusionReactorRunsOnWaterAndHeavyWater()
	{
		var w = Sp.W( map: true );
		var n = Sp.Grid( w, ("energy", 200000, 0), ("water", 1000, 1000), ("steam", 1000, 0), ("heavy water", 100, 50) );
		var f = Sp.On( Sp.Make<GeneratorEnergyFusion>( w, "generator_energy_fusion" ), n );
		Assert.Equal( "generator_energy_fusion", Sp.Dv( f ).ClassName );
		f.SetActive( 1 );
		Assert.Equal( 1, Dev.N( Sp.Dv( f ), "On" ) );
		f.Think();
		Assert.Equal( 5000, Sp.Net( n, "energy" ) );
		Assert.Equal( 959, Sp.Net( n, "water" ) );
		Assert.Equal( 42, Sp.Net( n, "steam" ) );
	}

	[Fact]
	public void FusionWithoutWaterOrHeavyWaterIsWeak()
	{
		var w = Sp.W( map: true );
		var n = Sp.Grid( w, ("energy", 200000, 0), ("water", 1000, 0) );
		var f = Sp.On( Sp.Make<GeneratorEnergyFusion>( w, "generator_energy_fusion" ), n );
		f.SetActive( 1 );
		f.Think();
		Assert.True( Sp.Net( n, "energy" ) < 5000 );
		Assert.True( Sp.Net( n, "energy" ) > 0 );
	}

	[Fact]
	public void FusionGoesCriticalAndNukesAtFullEnergy()
	{
		var w = Sp.W( map: true );
		var f = Sp.Make<GeneratorEnergyFusion>( w, "generator_energy_fusion" );
		var n = Sp.Grid( w, ("energy", 200000, 100000), ("water", 1000, 1000), ("heavy water", 100, 50) );
		Sp.On( f, n );
		f.Damage();
		f.Think(); // damaged: Leak() and energy >= 100000 makes it critical
		Assert.Equal( 1, f.critical );
		f.Destruct(); // energy >= 100000 and LS_AllowNukeEffect: the warpcore breach, Remove()
		Assert.False( f.IsValid() );
		Assert.Equal( 0, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void FusionDestructBelowLimitIsOrdinary()
	{
		var w = Sp.W( map: true );
		var f = Sp.Make<GeneratorEnergyFusion>( w, "generator_energy_fusion" );
		var n = Sp.Grid( w, ("energy", 200000, 10) );
		Sp.On( f, n );
		f.Destruct();
		Assert.True( f.IsValid() ); // LS.Destruct(self): the timers do the exploding
		f.Damage();
		Assert.Equal( 1, f.damaged );
		f.Repair();
		Assert.Equal( 0, f.damaged );
	}

	[Fact]
	public void HydroNeedsWater()
	{
		var w = Sp.W( true, true );
		var n = Sp.Grid( w, ("energy", 1000, 0) );
		var h = Sp.On( Sp.Make<GeneratorEnergyHydro>( w, "generator_energy_hydro" ), n );
		Assert.Equal( "generator_energy_hydro", Sp.Dv( h ).ClassName );
		for ( int i = 0; i < 10; i++ ) h.Think();
		Assert.Equal( 0, Sp.Net( n, "energy" ) );
		Sp.Wet( h, 3 );
		h.GenEnergy();
		Assert.Equal( 100, Sp.Net( n, "energy" ) );
		Assert.Equal( 1, h.Active );
		Sp.Wet( h, 0 );
		h.GenEnergy();
		Assert.Equal( 0, h.Active );
	}

	[Fact]
	public void SolarPanelNeedsLightAndAtmosphereThinsIt()
	{
		var w = Sp.W( map: true );
		var n = Sp.Grid( w, ("energy", 1000, 0) );
		var s = Sp.On( Sp.Make<GeneratorEnergySolar>( w, "generator_energy_solar" ), n );
		Assert.Equal( "generator_energy_solar", Sp.Dv( s ).ClassName );
		Sp.Check( s );
		s.Extract_Energy( 1 ); // in space: ceil(8 / (atmosphere 0 + 1))
		Assert.Equal( 8, Sp.Net( n, "energy" ) );
		s.Extract_Energy( 0 ); // no light: nothing
		Assert.Equal( 8, Sp.Net( n, "energy" ) );
		Sp.Earth( w );
		Sp.Check( s );
		s.Extract_Energy( 1 );
		Assert.Equal( 8 + 4, Sp.Net( n, "energy" ) );
		s.Damage();
		s.Extract_Energy( 1 );
		Assert.Equal( 12 + 2, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void WindTurbineNeedsAnAtmosphere()
	{
		var w = Sp.W( map: true );
		var n = Sp.Grid( w, ("energy", 100000, 0) );
		var g = Sp.On( Sp.Make<GeneratorEnergyWind>( w, "generator_energy_wind" ), n );
		Assert.Equal( "generator_energy_wind", Sp.Dv( g ).ClassName );
		Sp.Check( g );
		for ( int i = 0; i < 10; i++ ) g.Think();
		Assert.Equal( 0, g.Active ); // in space: no atmosphere
		Sp.Earth( w );
		Sp.Check( g );
		for ( int i = 0; i < 10; i++ ) g.Think();
		Assert.Equal( 1, g.Active );
		var e = Sp.Net( n, "energy" ); // floor(math.random(1, 100 * atmosphere) * 100)
		Assert.InRange( e, 100, 10000 );
	}

	[Fact]
	public void RamScoopCollectsInSpaceBySpeed()
	{
		var w = Sp.W( map: true );
		var n = Sp.Grid( w, ("hydrogen", 1000, 0) );
		var r = Sp.On( Sp.Make<GeneratorRamscoop>( w, "generator_ramscoop" ), n );
		Assert.Equal( "generator_ramscoop", Sp.Dv( r ).ClassName );
		r.NscoopSpeed = 500;
		r.Extract_Energy(); // Round(Clamp(speed * 0.1, 1, 200))
		Assert.Equal( 50, Sp.Net( n, "hydrogen" ) );
		r.Extract_Energy();
		Assert.Equal( 100, Sp.Net( n, "hydrogen" ) );
		r.NscoopSpeed = 0;
		r.Extract_Energy();
		Assert.Equal( 101, Sp.Net( n, "hydrogen" ) );
	}

	[Fact]
	public void TerraformerOnlyOpensItsMenu()
	{
		var w = Sp.W( map: true );
		var t = Sp.Make<BaseTerraformer>( w, "base_terraformer" );
		Assert.Equal( "base_terraformer", Sp.Dv( t ).ClassName );
		var ply = GmodWorld.For( w ).Enter().Wrap( Dev.Player() );
		string? opened = null; Entity? to = null;
		GmodWorld.For( w ).OnUmsg += ( name, who, args ) => { opened = name; to = who; };
		t.SetActive( 1, ply );
		Assert.Equal( "TF_Open_Menu", opened ); // umsg.Start("TF_Open_Menu", ply)
		Assert.Same( ply, to );
	}
}
