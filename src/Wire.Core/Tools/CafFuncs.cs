using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Space;

namespace Wire.Tools;

/// <summary>
/// The group funcs of the CAF stool files (ent, type, sub_type, devinfo, Extra_Data -> mass, maxhealth), keyed "tool:function".
/// They size the device by its physics volume against a base volume, and register its resources.
/// </summary>
public static class CafFuncs
{
	public static Func<CafCtx, (double Mass, double Health)>? Get( string id ) => map.TryGetValue( id, out var f ) ? f : null;
	public static IEnumerable<string> Ids => map.Keys;

	static double R( double v ) => Wire.Gmod.math.Round( v );
	static double Ceil( double v ) => Math.Ceiling( v );

	/// <summary>The tail every func shares: mass = Round(base_mass * mul), maxhealth likewise.</summary>
	static (double, double) Done( CafCtx c, double mul, double baseMass, double baseHealth )
	{
		var mass = R( baseMass * mul );
		return (mass, R( baseHealth * mul ));
	}

	/// <summary>ent.mass = mass for the storage devices (the default their Think weighs the contents on top of).</summary>
	static void SetBaseMass( CafCtx c, double mass )
	{
		if ( c.Dev is StorageDevice s ) { s.BaseMass = mass; s.Mass = mass; }
	}

	static readonly Dictionary<string, Func<CafCtx, (double, double)>> map = new()
	{
		// pumps.lua / valves.lua
		["pumps:resource_pump_func"] = c => Done( c, c.Mul( 2272 ), 10, 50 ),
		["valves:resource_valve_func"] = c => Done( c, c.Mul( 2272 ), 10, 50 ),

		// resourcenodes.lua
		["resourcenodes:resource_node_func"] = ResourceNode,

		// ls3_other.lua / ls3_other_lights.lua
		["ls3_other:screen_func"] = c =>
		{
			double mul = c.Mul( 11829 );
			c.Dev?.SetMultiplier( mul );
			return Done( c, mul, 20, 60 );
		},
		["ls3_other_lights:light_func"] = c => Done( c, c.Mul( 11829 ), 5, 10 ),

		// sb_dev_plants.lua / sb_terraformer.lua
		["sb_dev_plants:gas_generator_func"] = c =>
		{
			double mul = c.Mul( 4084 );
			if ( c.Dev is NatureDevTree t ) t.SetRate( c.Extra.TryGetValue( "rate", out var r ) && r is double d ? d : 0 );
			return Done( c, mul, 200, 600 );
		},
		["sb_terraformer:gas_generator_func"] = c =>
		{
			double mul = c.Mul( 284267 );
			c.Dev?.SetMultiplier( mul );
			return Done( c, mul, 200, 600 );
		},

		// ls3_environmental_control.lua
		["ls3_environmental_control:environmental_control_func"] = EnvironmentalControl,

		// ls3_energysystems.lua
		["ls3_energysystems:gas_generator_func"] = GasGenerator,
		["ls3_energysystems:liquid_generator_func"] = LiquidGenerator,
		["ls3_energysystems:energy_generator_func"] = EnergyGenerator,

		// ls3_receptacles.lua
		["ls3_receptacles:gas_tank_func"] = GasTank,
		["ls3_receptacles:energy_func"] = c => Tank( c, 6021, 5, 200, "energy", 3600 ),
		["ls3_receptacles:liquid_tank_func"] = c => Tank( c, 4084, 20, 150, "water", 3600 ),
		["ls3_receptacles:liquid_nitrogen_tank_func"] = c => Tank( c, 4084, 20, 200, "liquid nitrogen", 3000 ),
		["ls3_receptacles:hot_liquid_nitrogen_tank_func"] = c => Tank( c, 4084, 20, 200, "hot liquid nitrogen", 2500 ),
		["ls3_receptacles:heavywater_tank_func"] = c => Tank( c, 4084, 25, 180, "heavy water", 3600 ),
		["ls3_receptacles:cache_func"] = Cache,
	};

	static (double, double) ResourceNode( CafCtx c )
	{
		double mul = c.Mul( 2958 );
		var model = c.Model;
		double range = 128;
		if ( c.SubType == "small_node" ) range = 512;
		else if ( c.SubType == "medium_node" ) range = 1024;
		else if ( c.SubType == "large_node" ) range = 2048;
		else if ( model.Contains( "128" ) ) range = 128;
		else if ( model.Contains( "256" ) ) range = 256;
		else if ( model.Contains( "512" ) ) range = 512;
		else if ( model.Contains( "1024" ) ) range = 1024;
		else if ( model.Contains( "2048" ) ) range = 2048;
		if ( c.Dev is ResourceNode node )
		{
			node.SetRange( range );
			if ( c.Extra.TryGetValue( "custom_name", out var n ) && n is string name ) node.SetCustomNodeName( name );
			if ( c.Extra.TryGetValue( "auto_link", out var al ) && al is true )
				c.Env.World.Timers.Simple( 0.1, () => LinkInRange( c, node, range * 2 ) );
		}
		return Done( c, mul, 20, 300 );
	}

	/// <summary>link_in_range: unlinked RD devices of the same owner around the node join its network.</summary>
	static void LinkInRange( CafCtx c, ResourceNode node, double range )
	{
		if ( !node.IsValid || c.Ent is not { IsValid: true } ) return;
		var game = c.Env.World.Game;
		if ( game == null ) return;
		foreach ( var v in game.FindInSphere( c.Ent.GetPos(), range ) )
		{
			if ( !v.IsValid || c.Env.LookupDevice( v ) is not RdDevice d || d == node || d.Network != 0 ) continue;
			if ( ReferenceEquals( v.GetPlayer(), c.Ent.GetPlayer() ) ) d.LinkTo( node.NetId );
		}
	}

	static (double, double) EnvironmentalControl( CafCtx c )
	{
		double bv = 4084, bm = 10, bh = 100;
		switch ( c.Type )
		{
			case "other_dispenser": break;
			case "base_air_exchanger":
				bm = 100; bh = 600;
				if ( c.Dev is ExchangerBase a ) a.SetRange( c.SubType == "small_air_exchanger" ? 256 : 768 );
				break;
			case "base_temperature_exchanger":
				bm = 100; bh = 500;
				if ( c.Dev is ExchangerBase t ) t.SetRange( c.SubType == "small_temp_exchanger" ? 256 : 768 );
				break;
			case "base_climate_control": bm = 1200; bh = 1000; break;
			case "other_probe": bm = 20; bh = 1000; break;
			case "base_gravity_control": bm = 1200; bh = 1000; break;
			case "nature_plant": bm = 10; bh = 50; break;
		}
		double mul = c.Mul( bv );
		c.Dev?.SetMultiplier( mul );
		return Done( c, mul, bm, bh );
	}

	static (double, double) GasGenerator( CafCtx c )
	{
		double bv = 4084, bm = 200, bh = 600;
		string res = "";
		switch ( c.Type )
		{
			case "generator_gas_o2": bv = 284267; res = "oxygen"; break;
			case "generator_gas_h": bv = 284267; res = "hydrogen"; break;
			case "generator_gas_n": bv = 284267; res = "nitrogen"; break;
			case "generator_gas_co2": bv = 284267; res = "carbon dioxide"; break;
			case "generator_gas_steam": bv = 57804; bm = 150; bh = 300; res = "steam"; break;
			case "generator_gas_o2h_water": bv = 49738; bm = 120; bh = 350; break;
			case "generator_recycler_nitrogen": bv = 284267; bm = 160; bh = 400; break;
			case "generator_n_ramscoop": res = "nitrogen"; break;
			case "generator_h_ramscoop": res = "hydrogen"; break;
		}
		if ( res != "" )
		{
			if ( c.Dev is GeneratorGas g ) g.Resource = res;
			else if ( c.Dev is GeneratorRamscoop r ) r.Resource = res;
		}
		double mul = c.Mul( bv );
		c.Dev?.SetMultiplier( mul );
		return Done( c, mul, bm, bh );
	}

	static (double, double) LiquidGenerator( CafCtx c )
	{
		double bv = 4084, bm = 60, bh = 200;
		switch ( c.Type )
		{
			case "generator_liquid_water": bv = 18619; break;
			case "generator_liquid_water_liquifier": bv = 27929; bm = 80; break;
			case "generator_liquid_hvywater": bv = 284267; bm = 500; bh = 800; break;
			case "generator_liquid_nitrogen": bv = 284267; bm = 300; bh = 500; break;
			case "generator_recycler_liq_nitrogen": bv = 284267; bm = 300; bh = 500; break;
		}
		double mul = c.Mul( bv );
		c.Dev?.SetMultiplier( mul );
		return Done( c, mul, bm, bh );
	}

	/// <summary>energy_generator_func: the volume multiplier is only measured for the known types; hydro's `local base_mass` shadows, so it keeps 10 / 50.</summary>
	static (double, double) EnergyGenerator( CafCtx c )
	{
		double mul = 1, bm = 10, bh = 50;
		double? volume = c.Volume();
		double Measure( double bv ) => volume is { } v ? v / bv : 1;
		var d = c.Dev;
		switch ( c.Type )
		{
			case "generator_energy_fusion":
				mul = Measure( 339933 * 3 ); bm = 1000; bh = 1000;
				d?.AddResource( "energy", Ceil( mul * 5000 ) );
				d?.AddResource( "steam", Ceil( mul * 0.92 * 45 ) );
				d?.AddResource( "water", Ceil( mul * 0.08 * 45 ) );
				break;
			case "generator_energy_hydro":
				mul = Measure( 69897 );
				d?.AddResource( "energy", Ceil( mul * 100 ) );
				break;
			case "generator_energy_solar":
				mul = Measure( 1982 );
				d?.AddResource( "energy", Ceil( mul * 8 ) );
				break;
			case "generator_energy_wind":
				mul = Measure( 34586 ); bm = 200; bh = 200;
				d?.AddResource( "energy", Ceil( mul * 100 ) );
				break;
			case "generator_energy_steam_turbine":
				mul = Measure( 18619 ); bm = 150; bh = 300;
				d?.AddResource( "energy", Ceil( mul * 90 ) );
				d?.AddResource( "water", Ceil( mul * 10 ) );
				break;
		}
		d?.SetMultiplier( mul );
		return Done( c, mul, bm, bh );
	}

	static (double, double) GasTank( CafCtx c )
	{
		string res = c.Type switch
		{
			"storage_gas_o2" => "oxygen",
			"storage_gas_h" => "hydrogen",
			"storage_gas_n" => "nitrogen",
			"storage_gas_co2" => "carbon dioxide",
			"storage_gas_steam" => "steam",
			_ => "",
		};
		if ( c.Dev is StorageGas g ) g.Resource = res;
		return Tank( c, 4084, 10, 100, res, 4600 );
	}

	/// <summary>A storage func: capacity Round(cap * mul) of the resource, MAXRESOURCE, and the mass.</summary>
	static (double, double) Tank( CafCtx c, double bv, double bm, double bh, string res, double cap )
	{
		double mul = c.Mul( bv );
		double max = R( cap * mul );
		c.Dev?.AddResource( res, max );
		if ( c.Dev is StorageDevice s ) s.MaxResource = max;
		var (mass, hp) = Done( c, mul, bm, bh );
		SetBaseMass( c, mass );
		return (mass, hp);
	}

	static (double, double) Cache( CafCtx c )
	{
		double mul = c.Mul( 4084 );
		var d = c.Dev;
		d?.AddResource( "energy", R( 5500 * mul ) );
		d?.AddResource( "oxygen", R( 6000 * mul ) );
		d?.AddResource( "hydrogen", R( 3000 * mul ) );
		d?.AddResource( "carbon dioxide", R( 5000 * mul ) );
		d?.AddResource( "nitrogen", R( 7000 * mul ) );
		d?.AddResource( "liquid nitrogen", R( 7000 * mul ) );
		d?.AddResource( "water", R( 4000 * mul ) );
		d?.AddResource( "heavy water", R( 360 * mul ) );
		var (mass, hp) = Done( c, mul, 50, 250 );
		SetBaseMass( c, mass );
		return (mass, hp);
	}
}
