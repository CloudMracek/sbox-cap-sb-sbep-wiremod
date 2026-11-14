using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using SB = Wire.Space.SB;
using Wire.Space.Ent;
using Wire.Tests.Entities;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>lua/entities/storage_* of the Spacebuild addon, through the engine path (registry device + scripted entity).</summary>
[Collection( "space" )]
public class SpaceStorageTests
{
	static T Tank<T>( WireWorld w, ResourceNode n, string cls, string res, double max, double val ) where T : Entity
	{
		var t = Sp.Make<T>( w, cls );
		if ( t["caf"] is Dictionary<string, object?> caf && caf["custom"] is Dictionary<string, object?> custom ) custom["resource"] = res; // ent.caf.custom.resource = res (the tool func does it)
		RD.Of( w ).AddResource( t, res, max, val );
		t["MAXRESOURCE"] = max;
		t["mass"] = 5.0; // ent.mass = mass (the tool func does it)
		RD.Of( w ).Link( t, n.NetId() );
		return t;
	}

	[Fact]
	public void EnergyCellReportsContentsAndZapsWhenDamaged()
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		var c = Tank<StorageEnergy>( w, n, "storage_energy", "energy", 10000, 5000 );
		Assert.Equal( "storage_energy", Sp.Dv( c ).ClassName );
		c.Think();
		Assert.Equal( 5000, Dev.N( Sp.Dv( c ), "Energy" ) );
		Assert.Equal( 10000, Dev.N( Sp.Dv( c ), "Max Energy" ) );
		c.Damage();
		Assert.Equal( 1, c.damaged );
		for ( var i = 0; i < 200 && Sp.Net( n, "energy" ) == 5000; i++ ) c.Think(); // Leak: `math.random(1,10) < 2` zaps and drains 200..2000
		Assert.True( Sp.Net( n, "energy" ) < 5000 );
		c.Repair();
		Assert.Equal( 0, c.damaged );
	}

	[Fact]
	public void SubmergedEnergyCellDischargesAtOnce()
	{
		var game = new FakeWorld();
		var w = new WireWorld { Game = game, TickInterval = 0.05 };
		SB.Of( w );
		var n = Sp.Grid( w );
		var dev = EntityRegistry.Create( w, "storage_energy" )!;
		SpaceHost.For( w ).Flush();
		var fe = (FakeEntity)game.EntityOf( dev );
		var c = (StorageEnergy)((SpaceDevice)dev).Scripted!;
		RD.Of( w ).AddResource( c, "energy", 10000, 5000 );
		RD.Of( w ).Link( c, n.NetId() );
		fe.Water = 1;
		dev.TriggerInput( "Vent", 1.0, null );
		c.Think();
		Assert.Equal( 0, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void GasTankVentsIntoTheEnvironment()
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		var planet = Sp.Earth( w );
		var t = Tank<StorageGas>( w, n, "storage_gas", "oxygen", 4000, 4000 );
		Assert.Equal( "storage_gas", Sp.Dv( t ).ClassName );
		t.Think();
		Assert.Equal( 4000, Dev.N( Sp.Dv( t ), "Storage" ) );
		Assert.Equal( 4000, Dev.N( Sp.Dv( t ), "Max Storage" ) );
		Sp.Dv( t ).TriggerInput( "Vent", 1.0, null );
		t.Think();
		Assert.True( Sp.Net( n, "oxygen" ) < 4000 );
		var left = Sp.Net( n, "oxygen" );
		Sp.Dv( t ).TriggerInput( "Vent", 0.0, null );
		t.Think();
		Assert.Equal( left, Sp.Net( n, "oxygen" ) );
	}

	[Theory]
	[InlineData( "storage_liquid_water", "water" )]
	[InlineData( "storage_liquid_hvywater", "heavy water" )]
	[InlineData( "storage_liquid_nitrogen", "liquid nitrogen" )]
	[InlineData( "storage_hot_liquid_nitrogen", "hot liquid nitrogen" )]
	public void LiquidTanksDrainWhenVented( string cls, string res )
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		var t = Tank<Entity>( w, n, cls, res, 1000, 250 );
		Assert.Equal( cls, Sp.Dv( t ).ClassName );
		t.Think();
		Assert.Equal( 250, Sp.Net( n, res ) );
		Sp.Dv( t ).TriggerInput( "Vent", 1.0, null );
		t.Think();
		Assert.True( Sp.Net( n, res ) < 250 );
		for ( var i = 0; i < 10; i++ ) t.Think();
		Assert.Equal( 0, Sp.Net( n, res ) );
	}

	[Fact]
	public void SteamTankCondensesOnAColdPlanetAndLeaksGasWhenVented()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("water", 1000, 0) );
		var planet = Sp.Make<BaseSbPlanet2>( w, "base_sb_planet2" );
		planet.CreateEnvironment( 1000, 1, 1, 1, 288, 288, 21, 0, 79, 0, 0, "Cold" );
		var t = Tank<StorageGasSteam>( w, n, "storage_gas_steam", "steam", 1000, 500 );
		Assert.Equal( "storage_gas_steam", Sp.Dv( t ).ClassName );
		t.Think();
		Assert.True( Sp.Net( n, "steam" ) < 500 );
		Assert.True( Sp.Net( n, "water" ) > 0 );
		double before = Sp.Net( n, "steam" );
		Sp.Dv( t ).TriggerInput( "Vent", 1.0, null );
		t.Think();
		Assert.True( Sp.Net( n, "steam" ) < before );
	}

	[Fact]
	public void StorageCacheVentsEachResourceOnItsOwnSwitch()
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		Sp.Earth( w );
		var c = Sp.Make<StorageCache>( w, "storage_cache" );
		Assert.Equal( "storage_cache", Sp.Dv( c ).ClassName );
		var rd = RD.Of( w );
		rd.AddResource( c, "energy", 100000, 5000 );
		rd.AddResource( c, "water", 100000, 5000 );
		rd.AddResource( c, "oxygen", 100000, 5000 );
		rd.AddResource( c, "heavy water", 100000, 5000 );
		rd.Link( c, n.NetId() );
		c.Think();
		Assert.Equal( 5000, Dev.N( Sp.Dv( c ), "Energy" ) );
		Assert.Equal( 100000, Dev.N( Sp.Dv( c ), "Max Energy" ) );
		var d = Sp.Dv( c );
		d.TriggerInput( "Vent Amount", 200.0, null );
		d.TriggerInput( "Expel Energy", 1.0, null );
		d.TriggerInput( "Vent Oxygen", 1.0, null );
		d.TriggerInput( "Leak Water", 1.0, null );
		c.Think();
		Assert.Equal( 4800, Sp.Net( n, "energy" ) );
		Assert.Equal( 4800, Sp.Net( n, "oxygen" ) );
		Assert.Equal( 4800, Sp.Net( n, "water" ) );
		Assert.Equal( 5000, Sp.Net( n, "heavy water" ) );
	}

	[Fact]
	public void CacheHeavyWaterLeakStaysOnOnceSwitchedOn()
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		var c = Sp.Make<StorageCache>( w, "storage_cache" );
		var rd = RD.Of( w );
		rd.AddResource( c, "heavy water", 100000, 5000 );
		rd.Link( c, n.NetId() );
		var d = Sp.Dv( c );
		d.TriggerInput( "Leak Heavy Water", 1.0, null );
		d.TriggerInput( "Leak Heavy Water", 0.0, null );
		c.Think();
		Assert.True( Sp.Net( n, "heavy water" ) < 5000 );
	}
}
