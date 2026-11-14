using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_receptacles.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class Ls3Receptacles
{
	public static void Include( CafToolObj TOOL )
	{
		TOOL.LuaCategory = "Life Support";
		TOOL.Name = "#Storage Devices";

		TOOL.DeviceName = "Storage Device";
		TOOL.DeviceNamePlural = "Storage Devices";
		TOOL.ClassName = "ls3_receptacles";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "storage_gas_o2";
		TOOL.CCVar_sub_type = "Small (Phx)";
		TOOL.CCVar_model = "models/props_phx/life_support/canister_small.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "ls3_receptacles";
		TOOL.Limit = 20;

		CAFToolSetup.SetLang( "Life Support Storage Devices", "Create Storage Devices attached to any surface.", "Left-Click: Spawn a Device.  Reload: Repair Device." );


		TOOL.ExtraCCVars = new Tbl
		{
			["extra_num"] = 0d,
			["extra_bool"] = 0d,
		};

		TOOL.EnableFunc = ( ply ) =>
		{
			if ( CAF2.CAF == null )
			{
				return false;
			}
			if ( CAF2.CAF.GetAddon( "Resource Distribution" ) == null || !CAF2.CAF.GetAddon( "Resource Distribution" )!.GetStatus() )
			{
				return false;
			}
			return true;
		};

		TOOL.ExtraCCVarsCP = ( tool, panel ) =>
		{
			panel.NumSlider( "Extra Number", "ls3_receptacles_extra_num", 0, 10, 0 );
			panel.CheckBox( "Extra Bool", "ls3_receptacles_extra_bool" );
		};

		TOOL.GetExtraCCVars = ( self ) =>
		{
			var Extra_Data = new Tbl();
			Extra_Data["extra_num"] = self.GetClientNumber( "extra_num" );
			Extra_Data["extra_bool"] = self.GetClientNumber( "extra_bool" ) == 1;
			return Extra_Data;
		};


		TOOL.Renamed = new Tbl
		{
			["class"] = new Tbl
			{
				["air_tank"] = "storage_gas_o2",
				["coolant_tank"] = "storage_liquid_water",
				["energy_cell"] = "storage_energy",
				["steam_tank"] = "storage_gas_steam",
				["water_tank"] = "storage_liquid_water",
				["hvywater_tank"] = "storage_liquid_hvywater",
			},
			["type"] = new Tbl
			{
				["air_tank"] = "storage_gas_o2",
				["coolant_tank"] = "storage_liquid_water",
				["energy_cell"] = "storage_energy",
				["steam_tank"] = "storage_gas_steam",
				["water_tank"] = "storage_liquid_water",
				["hvywater_tank"] = "storage_liquid_hvywater",
			},
		};


		/*
			(the documentation block of ls3_receptacles.lua, the fields of TOOL.Devices groups and devices, is that of tool_helpers.lua)
		*/

		TOOL.Devices = new Tbl
			{
				["storage_gas_o2"] = new Tbl
				{
					["Name"] = "Oxygen Tanks",
					["type"] = "storage_gas_o2",
					["class"] = "storage_gas",
					["func"] = (DeviceFunc)gas_tank_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_small.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["small_phx2"] = new Tbl
						{
							["Name"] = "Small Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_small.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_medium.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["medium_phx2"] = new Tbl
						{
							["Name"] = "Medium Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_medium.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_large.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["large_phx2"] = new Tbl
						{
							["Name"] = "Large Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_large.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["storage_gas_co2"] = new Tbl
				{
					["Name"] = "Carbon Dioxide Tanks",
					["type"] = "storage_gas_co2",
					["class"] = "storage_gas",
					["func"] = (DeviceFunc)gas_tank_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_small.mdl",
							["skin"] = 3d,
							["legacy"] = false,
						},
						["small_phx2"] = new Tbl
						{
							["Name"] = "Small Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_small.mdl",
							["skin"] = 3d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_medium.mdl",
							["skin"] = 3d,
							["legacy"] = false,
						},
						["medium_phx2"] = new Tbl
						{
							["Name"] = "Medium Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_medium.mdl",
							["skin"] = 3d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_large.mdl",
							["skin"] = 3d,
							["legacy"] = false,
						},
						["large_phx2"] = new Tbl
						{
							["Name"] = "Large Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_large.mdl",
							["skin"] = 3d,
							["legacy"] = false,
						},
					},
				},
				["storage_gas_h"] = new Tbl
				{
					["Name"] = "Hydrogen Tanks",
					["type"] = "storage_gas_h",
					["class"] = "storage_gas",
					["func"] = (DeviceFunc)gas_tank_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_small.mdl",
							["skin"] = 2d,
							["legacy"] = false,
						},
						["small_phx2"] = new Tbl
						{
							["Name"] = "Small Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_small.mdl",
							["skin"] = 2d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_medium.mdl",
							["skin"] = 2d,
							["legacy"] = false,
						},
						["medium_phx2"] = new Tbl
						{
							["Name"] = "Medium Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_medium.mdl",
							["skin"] = 2d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_large.mdl",
							["skin"] = 2d,
							["legacy"] = false,
						},
						["large_phx2"] = new Tbl
						{
							["Name"] = "Large Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_large.mdl",
							["skin"] = 2d,
							["legacy"] = false,
						},
					},
				},
				["storage_gas_n"] = new Tbl
				{
					["Name"] = "Nitrogen Tanks",
					["type"] = "storage_gas_n",
					["class"] = "storage_gas",
					["func"] = (DeviceFunc)gas_tank_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_small.mdl",
							["skin"] = 1d,
							["legacy"] = false,
						},
						["small_phx2"] = new Tbl
						{
							["Name"] = "Small Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_small.mdl",
							["skin"] = 1d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_medium.mdl",
							["skin"] = 1d,
							["legacy"] = false,
						},
						["medium_phx2"] = new Tbl
						{
							["Name"] = "Medium Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_medium.mdl",
							["skin"] = 1d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_large.mdl",
							["skin"] = 1d,
							["legacy"] = false,
						},
						["large_phx2"] = new Tbl
						{
							["Name"] = "Large Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_large.mdl",
							["skin"] = 1d,
							["legacy"] = false,
						},
					},
				},
				["storage_gas_steam"] = new Tbl
				{
					["Name"] = "Steam Tanks",
					["type"] = "storage_gas_steam",
					["class"] = "storage_gas_steam",
					["func"] = (DeviceFunc)gas_tank_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_small.mdl",
							["skin"] = 5d,
							["legacy"] = false,
						},
						["small_phx2"] = new Tbl
						{
							["Name"] = "Small Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_small.mdl",
							["skin"] = 5d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_medium.mdl",
							["skin"] = 5d,
							["legacy"] = false,
						},
						["medium_phx2"] = new Tbl
						{
							["Name"] = "Medium Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_medium.mdl",
							["skin"] = 5d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_large.mdl",
							["skin"] = 5d,
							["legacy"] = false,
						},
						["large_phx2"] = new Tbl
						{
							["Name"] = "Large Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_large.mdl",
							["skin"] = 5d,
							["legacy"] = false,
						},
					},
				},
				["storage_liquid_water"] = new Tbl
				{
					["Name"] = "Water Tanks",
					["type"] = "storage_liquid_water",
					["class"] = "storage_liquid_water",
					["func"] = (DeviceFunc)liquid_tank_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_small.mdl",
							["skin"] = 4d,
							["legacy"] = false,
						},
						["small_phx2"] = new Tbl
						{
							["Name"] = "Small Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_small.mdl",
							["skin"] = 4d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_medium.mdl",
							["skin"] = 4d,
							["legacy"] = false,
						},
						["medium_phx2"] = new Tbl
						{
							["Name"] = "Medium Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_medium.mdl",
							["skin"] = 4d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_large.mdl",
							["skin"] = 4d,
							["legacy"] = false,
						},
						["large_phx2"] = new Tbl
						{
							["Name"] = "Large Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_large.mdl",
							["skin"] = 4d,
							["legacy"] = false,
						},
					},
				},
				["storage_liquid_hvywater"] = new Tbl
				{
					["Name"] = "Heavy Water Tanks",
					["type"] = "storage_liquid_hvywater",
					["class"] = "storage_liquid_hvywater",
					["func"] = (DeviceFunc)heavywater_tank_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_small.mdl",
							["skin"] = 6d,
							["legacy"] = false,
						},
						["small_phx2"] = new Tbl
						{
							["Name"] = "Small Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_small.mdl",
							["skin"] = 6d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_medium.mdl",
							["skin"] = 6d,
							["legacy"] = false,
						},
						["medium_phx2"] = new Tbl
						{
							["Name"] = "Medium Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_medium.mdl",
							["skin"] = 6d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_large.mdl",
							["skin"] = 6d,
							["legacy"] = false,
						},
						["large_phx2"] = new Tbl
						{
							["Name"] = "Large Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_large.mdl",
							["skin"] = 6d,
							["legacy"] = false,
						},
					},
				},
				["storage_energy"] = new Tbl
				{
					["Name"] = "Batteries",
					["type"] = "storage_energy",
					["class"] = "storage_energy",
					["func"] = (DeviceFunc)energy_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small (Phx)",
							["model"] = "models/props_phx/life_support/battery_small.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium (Phx)",
							["model"] = "models/props_phx/life_support/Battery_medium.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large (Phx)",
							["model"] = "models/props_phx/life_support/battery_large.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["storage_cache"] = new Tbl
				{
					["Name"] = "Resource Caches",
					["type"] = "storage_cache",
					["func"] = (DeviceFunc)cache_func,
					["devices"] = new Tbl
					{
						["small"] = new Tbl
						{
							["Name"] = "CE Small",
							["model"] = "models/ce_ls3additional/resource_cache/resource_cache_small.mdl",
						},
						["medium"] = new Tbl
						{
							["Name"] = "CE Medium",
							["model"] = "models/ce_ls3additional/resource_cache/resource_cache_medium.mdl",
						},
						["large"] = new Tbl
						{
							["Name"] = "CE Large",
							["model"] = "models/ce_ls3additional/resource_cache/resource_cache_large.mdl",
						},
						["huge"] = new Tbl
						{
							["Name"] = "Levy Canister",
							["model"] = "models/LifeSupport/Storage/CargoCanister.mdl",
						},
					},
				},
				["storage_liquid_nitrogen"] = new Tbl
				{
					["Name"] = "Liquid Nitrogen Tanks",
					["type"] = "storage_liquid_nitrogen",
					["class"] = "storage_liquid_nitrogen",
					["func"] = (DeviceFunc)liquid_nitrogen_tank_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_small.mdl",
							["skin"] = 7d,
							["legacy"] = false,
						},
						["small_phx2"] = new Tbl
						{
							["Name"] = "Small Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_small.mdl",
							["skin"] = 7d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_medium.mdl",
							["skin"] = 7d,
							["legacy"] = false,
						},
						["medium_phx2"] = new Tbl
						{
							["Name"] = "Medium Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_medium.mdl",
							["skin"] = 7d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large Canister (Phx)",
							["model"] = "models/props_phx/life_support/canister_large.mdl",
							["skin"] = 7d,
							["legacy"] = false,
						},
						["large_phx2"] = new Tbl
						{
							["Name"] = "Large Tank (Phx)",
							["model"] = "models/props_phx/life_support/tank_large.mdl",
							["skin"] = 7d,
							["legacy"] = false,
						},
						["small"] = new Tbl
						{
							["Name"] = "CE Small",
							["model"] = "models/ce_ls3additional/resource_cache/resource_cache_small.mdl",
						},
						["medium"] = new Tbl
						{
							["Name"] = "CE Medium",
							["model"] = "models/ce_ls3additional/resource_cache/resource_cache_medium.mdl",
						},
						["large"] = new Tbl
						{
							["Name"] = "CE Large",
							["model"] = "models/ce_ls3additional/resource_cache/resource_cache_large.mdl",
						},
						["huge"] = new Tbl
						{
							["Name"] = "Levy Canister",
							["model"] = "models/LifeSupport/Storage/CargoCanister.mdl",
						},
					},
				},
			};
	}

	static (double?, double?) gas_tank_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1;
		double base_volume = 4084;
		double base_mass = 10;
		double base_health = 100;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		var res = "";
		if ( type == "storage_gas_o2" )
		{
			res = "oxygen";
		}
		else if ( type == "storage_gas_h" )
		{
			res = "hydrogen";
		}
		else if ( type == "storage_gas_n" )
		{
			res = "nitrogen";
		}
		else if ( type == "storage_gas_co2" )
		{
			res = "carbon dioxide";
		}
		else if ( type == "storage_gas_steam" )
		{
			res = "steam";
		}
		( (Tbl)( (Tbl)ent["caf"]! )["custom"]! )["resource"] = res; // ent.caf.custom.resource = res
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, res, math.Round( 4600 * volume_mul ) );
		ent["MAXRESOURCE"] = math.Round( 4600 * volume_mul );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

	static (double?, double?) energy_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1;
		double base_volume = 6021;
		double base_mass = 5;
		double base_health = 200;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "energy", math.Round( 3600 * volume_mul ) );
		ent["MAXRESOURCE"] = math.Round( 3600 * volume_mul );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

	static (double?, double?) liquid_tank_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1;
		double base_volume = 4084;
		double base_mass = 20;
		double base_health = 150;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "water", math.Round( 3600 * volume_mul ) );
		ent["MAXRESOURCE"] = math.Round( 3600 * volume_mul );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

	static (double?, double?) liquid_nitrogen_tank_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1;
		double base_volume = 4084;
		double base_mass = 20;
		double base_health = 200;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "liquid nitrogen", math.Round( 3000 * volume_mul ) );
		ent["MAXRESOURCE"] = math.Round( 3000 * volume_mul );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

	static (double?, double?) hot_liquid_nitrogen_tank_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1;
		double base_volume = 4084;
		double base_mass = 20;
		double base_health = 200;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "hot liquid nitrogen", math.Round( 2500 * volume_mul ) );
		ent["MAXRESOURCE"] = math.Round( 2500 * volume_mul );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

	static (double?, double?) heavywater_tank_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1;
		double base_volume = 4084;
		double base_mass = 25;
		double base_health = 180;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "heavy water", math.Round( 3600 * volume_mul ) );
		ent["MAXRESOURCE"] = math.Round( 3600 * volume_mul );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

	static (double?, double?) cache_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1;
		double base_volume = 4084;
		double base_mass = 50;
		double base_health = 250;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "energy", math.Round( 5500 * volume_mul ) );
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "oxygen", math.Round( 6000 * volume_mul ) );
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "hydrogen", math.Round( 3000 * volume_mul ) );
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "carbon dioxide", math.Round( 5000 * volume_mul ) );
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "nitrogen", math.Round( 7000 * volume_mul ) );
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "liquid nitrogen", math.Round( 7000 * volume_mul ) );
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "water", math.Round( 4000 * volume_mul ) );
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).AddResource( ent, "heavy water", math.Round( 360 * volume_mul ) );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

}
