using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SpaceStorageTests
{
	static T Tank<T>( WireWorld w, ResourceNode n, string res, double max, double val ) where T : StorageDevice
	{
		var t = (T)System.Activator.CreateInstance( typeof( T ), w )!;
		t.AddResource( res, max, val );
		t.MaxResource = max;
		t.LinkTo( n.NetId );
		return t;
	}

	[Fact]
	public void EnergyCellReportsContentsAndZapsWhenDamaged()
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		var c = Tank<StorageEnergy>( w, n, "energy", 10000, 5000 );
		Assert.Equal( "storage_energy", c.ClassName );
		c.Think();
		Assert.Equal( 5000, Dev.N( c, "Energy" ) );
		Assert.Equal( 10000, Dev.N( c, "Max Energy" ) );
		RdDevice.Rand = ( lo, hi ) => lo;
		c.Damage();
		c.Think();
		Assert.Equal( 1, c.Zaps );
		Assert.Equal( 5000 - 200, Sp.Net( n, "energy" ) );
		c.Repair();
		Assert.Equal( 0, c.Damaged );
	}

	[Fact]
	public void SubmergedEnergyCellDischargesAtOnce()
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		var c = Tank<StorageEnergy>( w, n, "energy", 10000, 5000 );
		c.WaterOverride = 1;
		c.TriggerInput( "Vent", 1.0, null );
		c.Think();
		Assert.Equal( 0, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void GasTankVentsIntoTheEnvironment()
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		var planet = Sp.Earth( w );
		var t = Tank<StorageGas>( w, n, "oxygen", 4000, 4000 );
		Assert.Equal( "storage_gas", t.ClassName );
		t.Think();
		Assert.Equal( 4000, Dev.N( t, "Storage" ) );
		Assert.Equal( 4000, Dev.N( t, "Max Storage" ) );
		t.TriggerInput( "Vent", 1.0, null );
		t.Think();
		Assert.Equal( 3000, Sp.Net( n, "oxygen" ) );
		t.TriggerInput( "Vent", 0.0, null );
		t.Think();
		Assert.Equal( 3000, Sp.Net( n, "oxygen" ) );
	}

	[Theory]
	[InlineData( typeof( StorageLiquidWater ), "storage_liquid_water", "water" )]
	[InlineData( typeof( StorageLiquidHvywater ), "storage_liquid_hvywater", "heavy water" )]
	[InlineData( typeof( StorageLiquidNitrogen ), "storage_liquid_nitrogen", "liquid nitrogen" )]
	[InlineData( typeof( StorageHotLiquidNitrogen ), "storage_hot_liquid_nitrogen", "hot liquid nitrogen" )]
	public void LiquidTanksDrainAHundredAtATime( System.Type type, string cls, string res )
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		var t = (StorageDevice)System.Activator.CreateInstance( type, w )!;
		t.AddResource( res, 1000, 250 );
		t.MaxResource = 1000;
		t.LinkTo( n.NetId );
		Assert.Equal( cls, t.ClassName );
		t.Think();
		Assert.Equal( 250, Sp.Net( n, res ) );
		t.TriggerInput( "Vent", 1.0, null );
		t.Think();
		Assert.Equal( 150, Sp.Net( n, res ) );
		t.Think();
		t.Think();
		Assert.Equal( 0, Sp.Net( n, res ) );
		Assert.Equal( 0, t.Mass - t.BaseMass );
	}

	[Fact]
	public void SteamTankCondensesOnAColdPlanetAndLeaksGasWhenVented()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("water", 1000, 0) );
		var planet = new SbPlanet2( w );
		planet.CreateEnvironment( 1000, 1, 1, 1, 288, 288, 21, 0, 79, 0, 0, "Cold" );
		var t = Tank<StorageGasSteam>( w, n, "steam", 1000, 500 );
		Assert.Equal( "storage_gas_steam", t.ClassName );
		t.Think();
		Assert.True( Sp.Net( n, "steam" ) < 500 );
		Assert.True( Sp.Net( n, "water" ) > 0 );
		double before = Sp.Net( n, "steam" );
		t.TriggerInput( "Vent", 1.0, null );
		t.Think();
		Assert.True( Sp.Net( n, "steam" ) <= before - 100 );
	}

	[Fact]
	public void StorageCacheVentsEachResourceOnItsOwnSwitch()
	{
		var w = Sp.W();
		var n = Sp.Grid( w );
		Sp.Earth( w );
		var c = new StorageCache( w );
		Assert.Equal( "storage_cache", c.ClassName );
		c.AddResource( "energy", 100000, 5000 );
		c.AddResource( "water", 100000, 5000 );
		c.AddResource( "oxygen", 100000, 5000 );
		c.AddResource( "heavy water", 100000, 5000 );
		c.LinkTo( n.NetId );
		c.Think();
		Assert.Equal( 5000, Dev.N( c, "Energy" ) );
		Assert.Equal( 100000, Dev.N( c, "Max Energy" ) );
		c.TriggerInput( "Vent Amount", 200.0, null );
		c.TriggerInput( "Expel Energy", 1.0, null );
		c.TriggerInput( "Vent Oxygen", 1.0, null );
		c.TriggerInput( "Leak Water", 1.0, null );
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
		var c = new StorageCache( w );
		c.AddResource( "heavy water", 100000, 5000 );
		c.LinkTo( n.NetId );
		c.TriggerInput( "Leak Heavy Water", 1.0, null );
		c.TriggerInput( "Leak Heavy Water", 0.0, null );
		Assert.True( c.VentHwWat );
		c.Think();
		Assert.Equal( 4000, Sp.Net( n, "heavy water" ) );
	}
}
