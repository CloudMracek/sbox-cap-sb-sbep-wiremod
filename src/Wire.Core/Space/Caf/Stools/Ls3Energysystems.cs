using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_energysystems.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class Ls3Energysystems
{
	public static void Include( CafToolObj TOOL )
	{
		TOOL.LuaCategory = "Life Support";
		TOOL.Name = "#Generators";

		TOOL.DeviceName = "Generator";
		TOOL.DeviceNamePlural = "Generators";
		TOOL.ClassName = "ls3_energysystems";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "generator_gas_o2";
		TOOL.CCVar_sub_type = "default_O2";
		TOOL.CCVar_model = "models/chipstiks_ls3_models/OxygenCompressor/oxygencompressor.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "ls3_energysystems";
		TOOL.Limit = 30;

		CAFToolSetup.SetLang( "Life Support Generators", "Create Generators attached to any surface.", "Left-Click: Spawn a Device.  Reload: Repair Device." );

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

		TOOL.ExtraCCVars = new Tbl
		{
			["extra_num"] = 0d,
			["extra_bool"] = 0d,
		};

		TOOL.ExtraCCVarsCP = ( tool, panel ) =>
		{
			panel.NumSlider( "Extra Number", "ls3_energysystems_extra_num", 0, 10, 0 );
			panel.CheckBox( "Extra Bool", "ls3_energysystems_extra_bool" );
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
				["air_compressor"] = "generator_gas_o2",
				["coolant_compressor"] = "generator_liquid_water",
				["energy_hydro"] = "generator_energy_hydro",
				["energy_solar"] = "generator_energy_solar",
				["energy_wind"] = "generator_energy_wind",
				["hvywater_electrolyzer"] = "generator_liquid_hvywater",
				["warp_core"] = "generator_energy_fusion",
				["water_air_extractor"] = "generator_gas_o2h_water",
				["water_heater"] = "generator_gas_steam",
				["water_pump"] = "generator_liquid_water",
			},
			["type"] = new Tbl
			{
				["air_compressor"] = "generator_gas_o2",
				["coolant_compressor"] = "generator_liquid_water",
				["energy_hydro"] = "generator_energy_hydro",
				["energy_solar"] = "generator_energy_solar",
				["energy_wind"] = "generator_energy_wind",
				["hvywater_electrolyzer"] = "generator_liquid_hvywater",
				["warp_core"] = "generator_energy_fusion",
				["water_air_extractor"] = "generator_gas_o2h_water",
				["water_heater"] = "generator_gas_steam",
				["water_pump"] = "generator_liquid_water",
			},
		};

		TOOL.Devices = new Tbl
			{
				["generator_gas_o2"] = new Tbl
				{
					["Name"] = "Oxygen Compressor",
					["type"] = "generator_gas_o2",
					["class"] = "generator_gas",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl
					{
						["default_O2"] = new Tbl
						{
							["Name"] = "CS Air Compressor",
							["model"] = "models/chipstiks_ls3_models/OxygenCompressor/oxygencompressor.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_liquid_nitrogen"] = new Tbl
				{
					["Name"] = "Liquid Nitrogen Generator",
					["type"] = "generator_liquid_nitrogen",
					["class"] = "generator_liquid_nitrogen",
					["func"] = (DeviceFunc)liquid_generator_func,
					["devices"] = new Tbl
					{
						["default_nitrogen_rec"] = new Tbl
						{
							["Name"] = "CS Liquid Nitrogen Generator (Default)",
							["model"] = "models/chipstiks_ls3_models/OxygenCompressor/oxygencompressor.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_gas_co2"] = new Tbl
				{
					["Name"] = "Carbon Dioxide Compressor",
					["type"] = "generator_gas_co2",
					["class"] = "generator_gas",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl
					{
						["default_co2"] = new Tbl
						{
							["Name"] = "CS Carbon Dioxide Compressor",
							["model"] = "models/chipstiks_ls3_models/CO2Comp/co2comp.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_gas_h"] = new Tbl
				{
					["Name"] = "Hydrogen Compressor",
					["type"] = "generator_gas_h",
					["class"] = "generator_gas",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl
					{
						["default_h"] = new Tbl
						{
							["Name"] = "CS Hydrogen Compressor",
							["model"] = "models/chipstiks_ls3_models/HydrogenCompressor/hydrogencompressor.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_gas_n"] = new Tbl
				{
					["Name"] = "Nitrogen Compressor",
					["type"] = "generator_gas_n",
					["class"] = "generator_gas",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl
					{
						["default_n"] = new Tbl
						{
							["Name"] = "CS Nitrogen Compressor",
							["model"] = "models/chipstiks_ls3_models/NitrogenCompressor/nitrogencompressor.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_gas_steam"] = new Tbl
				{
					["Name"] = "Water Heater",
					["type"] = "generator_gas_steam",
					["class"] = "generator_gas_steam",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl(),
				},
				["generator_energy_steam_turbine"] = new Tbl
				{
					["Name"] = "Steam Turbine",
					["type"] = "generator_energy_steam_turbine",
					["class"] = "generator_energy_steam_turbine",
					["func"] = (DeviceFunc)energy_generator_func,
					["devices"] = new Tbl
					{
						["add_one"] = new Tbl
						{
							["Name"] = "CE Small Steam Turbine",
							["model"] = "models/ce_ls3additional/water_heater/water_heater.mdl",
							["skin"] = 0d,
						},
					},
				},
				["generator_gas_o2h_water"] = new Tbl
				{
					["Name"] = "H2O Splitter",
					["type"] = "generator_gas_o2h_water",
					["class"] = "generator_gas_o2h_water",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl
					{
						["large_phx"] = new Tbl
						{
							["Name"] = "Eversmart1",
							["model"] = "models/LifeSupport/Generators/waterairextractor.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_liquid_water2"] = new Tbl
				{
					["Name"] = "Hydrogen Fuel Cell",
					["type"] = "generator_liquid_water2",
					["class"] = "generator_liquid_water2",
					["func"] = (DeviceFunc)liquid_generator_func,
					["devices"] = new Tbl
					{
						["large_phx"] = new Tbl
						{
							["Name"] = "Eversmart1",
							["model"] = "models/LifeSupport/Generators/waterairextractor.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_liquid_water"] = new Tbl
				{
					["Name"] = "Water Pump",
					["type"] = "generator_liquid_water",
					["class"] = "generator_liquid_water",
					["func"] = (DeviceFunc)liquid_generator_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Phx Water Pump",
							["model"] = "models/props_phx/life_support/gen_water.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_liquid_hvywater"] = new Tbl
				{
					["Name"] = "Heavy Water Electrolyzer",
					["type"] = "generator_liquid_hvywater",
					["class"] = "generator_liquid_hvywater",
					["func"] = (DeviceFunc)liquid_generator_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Default",
							["model"] = "models/props_wasteland/laundry_washer003.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_energy_fusion"] = new Tbl
				{
					["Name"] = "Fusion Generator",
					["type"] = "generator_energy_fusion",
					["class"] = "generator_energy_fusion",
					["func"] = (DeviceFunc)energy_generator_func,
					["devices"] = new Tbl(),
				},
				["generator_energy_hydro"] = new Tbl
				{
					["Name"] = "Hydro Energy Generator",
					["type"] = "generator_energy_hydro",
					["class"] = "generator_energy_hydro",
					["func"] = (DeviceFunc)energy_generator_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "CS Hydro Gen",
							["model"] = "models/chipstiks_ls3_models/HydroGenerator/hydrogenerator.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_energy_solar"] = new Tbl
				{
					["Name"] = "Solar Panels",
					["type"] = "generator_energy_solar",
					["class"] = "generator_energy_solar",
					["func"] = (DeviceFunc)energy_generator_func,
					["devices"] = new Tbl
					{
						["small_phx"] = new Tbl
						{
							["Name"] = "Small Solar Panel (phx)",
							["model"] = "models/props_phx/life_support/panel_small.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["medium_phx"] = new Tbl
						{
							["Name"] = "Medium Solar Panel (phx)",
							["model"] = "models/props_phx/life_support/panel_medium.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["large_phx"] = new Tbl
						{
							["Name"] = "Large Solar Panel (phx)",
							["model"] = "models/props_phx/life_support/panel_large.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_energy_wind"] = new Tbl
				{
					["Name"] = "Wind Generator",
					["type"] = "generator_energy_wind",
					["class"] = "generator_energy_wind",
					["func"] = (DeviceFunc)energy_generator_func,
					["devices"] = new Tbl
					{
						["large_1"] = new Tbl
						{
							["Name"] = "Large",
							["model"] = "models/ls_models/cloudstrifexiii/windmill/windmill_large.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["medium_1"] = new Tbl
						{
							["Name"] = "Medium",
							["model"] = "models/ls_models/cloudstrifexiii/windmill/windmill_medium.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["small_1"] = new Tbl
						{
							["Name"] = "Small",
							["model"] = "models/ls_models/cloudstrifexiii/windmill/windmill_small.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_h_ramscoop"] = new Tbl
				{
					["Name"] = "Hydrogen Ram Scoop",
					["type"] = "generator_h_ramscoop",
					["class"] = "generator_ramscoop",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl
					{
						["normal"] = new Tbl
						{
							["Name"] = "Levy's RamScoop",
							["model"] = "models/LifeSupport/Generators/ramscoop.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["Other"] = new Tbl
						{
							["Name"] = "Other",
							["model"] = "models/props_lab/walllight001a.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["generator_n_ramscoop"] = new Tbl
				{
					["Name"] = "Nitrogen Ram Scoop",
					["type"] = "generator_n_ramscoop",
					["class"] = "generator_ramscoop",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl
					{
						["normal"] = new Tbl
						{
							["Name"] = "Levy's RamScoop",
							["model"] = "models/LifeSupport/Generators/ramscoop.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["Other"] = new Tbl
						{
							["Name"] = "Other",
							["model"] = "models/props_lab/walllight001a.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
			};
	}

	static (double?, double?) gas_generator_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1; //Change to be 0 by default later on
		double base_volume = 4084;
		double base_mass = 200;
		double base_health = 600;
		var res = "";
		if ( type == "generator_gas_o2" )
		{
			base_volume = 284267;
			res = "oxygen";
		}
		else if ( type == "generator_gas_h" )
		{
			base_volume = 284267; //Change to the actual base volume later on
			res = "hydrogen";
		}
		else if ( type == "generator_gas_n" )
		{
			base_volume = 284267; //Change to the actual base volume later on
			res = "nitrogen";
		}
		else if ( type == "generator_gas_co2" )
		{
			base_volume = 284267; //Change to the actual base volume later on
			res = "carbon dioxide";
		}
		else if ( type == "generator_gas_steam" )
		{
			base_volume = 57804; //Change to the actual base volume later on
			base_mass = 150;
			base_health = 300;
			res = "steam";
		}
		else if ( type == "generator_gas_o2h_water" )
		{
			base_volume = 49738; //Change to the actual base volume later on
			base_mass = 120;
			base_health = 350;
		}
		else if ( type == "generator_recycler_nitrogen" )
		{
			base_volume = 284267; //Change to the actual base volume later on
			base_mass = 160;
			base_health = 400;
		}
		else if ( type == "generator_n_ramscoop" )
		{
			res = "nitrogen";
		}
		else if ( type == "generator_h_ramscoop" )
		{
			res = "hydrogen";
		}
		( (Tbl)( (Tbl)ent["caf"]! )["custom"]! )["resource"] = res; // ent.caf.custom.resource = res
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).RegisterNonStorageDevice( ent );
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			MsgN( "Ent Physics Object Volume: ", vol );
			volume_mul = vol / base_volume;
		}
		ent.Call( "SetMultiplier", volume_mul );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

	static (double?, double?) liquid_generator_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1; //Change to be 0 by default later on
		double base_volume = 4084; //Change to the actual base volume later on
		double base_mass = 60;
		double base_health = 200;
		if ( type == "generator_liquid_water" )
		{
			base_volume = 18619; //27929
		}
		else if ( type == "generator_liquid_water_liquifier" )
		{
			base_volume = 27929;
			base_mass = 80;
		}
		else if ( type == "generator_liquid_hvywater" )
		{
			base_volume = 284267; //Change to the actual base volume later on
			base_mass = 500;
			base_health = 800;
		}
		else if ( type == "generator_liquid_nitrogen" )
		{
			base_volume = 284267;
			base_mass = 300;
			base_health = 500;
		}
		else if ( type == "generator_recycler_liq_nitrogen" )
		{
			base_volume = 284267;
			base_mass = 300;
			base_health = 500;
		}
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).RegisterNonStorageDevice( ent );
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			MsgN( "Ent Physics Object Volume: ", vol );
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		ent.Call( "SetMultiplier", volume_mul );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

	static (double?, double?) energy_generator_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1; //Change to be 0 by default later on
		double base_volume = 4084; //Change to the actual base volume later on
		double base_mass = 10;
		double base_health = 50;
		var phys = ent.GetPhysicsObject();
		double volume = -1;
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			//MsgN("Ent Physics Object Volume: ",vol)
			volume = math.Round( vol );
		}
		if ( type == "generator_energy_fusion" )
		{
			base_volume = 339933 * 3; //3399325
			if ( volume != -1 )
			{
				volume_mul = volume / base_volume;
			}
			base_mass = 1000;
			base_health = 1000;
			ent.Call( "AddResource", "energy", Math.Ceiling( volume_mul * 5000 ) );
			ent.Call( "AddResource", "steam", Math.Ceiling( volume_mul * 0.92 * 45 ) );
			ent.Call( "AddResource", "water", Math.Ceiling( volume_mul * 0.08 * 45 ) );
		}
		else if ( type == "generator_energy_hydro" )
		{
			base_volume = 69897;
			if ( volume != -1 )
			{
				volume_mul = volume / base_volume;
			}
			double base_mass_ = 100; // `local base_mass = 100`: a new local of the block, the outer base_mass stays
			double base_health_ = 150; // `local base_health = 150`: likewise
			ent.Call( "AddResource", "energy", Math.Ceiling( volume_mul * 100 ) );
		}
		else if ( type == "generator_energy_solar" )
		{
			base_volume = 1982; //2950 --1014
			if ( volume != -1 )
			{
				volume_mul = volume / base_volume;
			}
			ent.Call( "AddResource", "energy", Math.Ceiling( volume_mul * 8 ) );
		}
		else if ( type == "generator_energy_wind" )
		{
			base_volume = 34586; //17293 --9882
			if ( volume != -1 )
			{
				volume_mul = volume / base_volume;
			}
			base_mass = 200;
			base_health = 200;
			ent.Call( "AddResource", "energy", Math.Ceiling( volume_mul * 100 ) );
		}
		else if ( type == "generator_energy_steam_turbine" )
		{
			base_volume = 18619; //27929
			if ( volume != -1 )
			{
				volume_mul = volume / base_volume;
			}
			base_mass = 150;
			base_health = 300;
			ent.Call( "AddResource", "energy", Math.Ceiling( volume_mul * 90 ) );
			ent.Call( "AddResource", "water", Math.Ceiling( volume_mul * 10 ) );
		}
		//CAF.GetAddon("Resource Distribution").RegisterNonStorageDevice(ent)
		ent.Call( "SetMultiplier", volume_mul );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

}
