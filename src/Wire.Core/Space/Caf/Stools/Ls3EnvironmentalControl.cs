using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_environmental_control.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class Ls3EnvironmentalControl
{
	public static void Include( CafToolObj TOOL )
	{
		TOOL.LuaCategory = "Life Support";
		TOOL.Name = "#Environmental Control";

		TOOL.DeviceName = "Environmental Control";
		TOOL.DeviceNamePlural = "Environmental Controls";
		TOOL.ClassName = "ls3_environmental_control";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "other_dispenser";
		TOOL.CCVar_sub_type = "default_other_dispenser";
		TOOL.CCVar_model = "models/props_combine/combine_emitter01.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "ls3_environmental_control";
		TOOL.Limit = 30;

		CAFToolSetup.SetLang( "Environmental Controls", "Create life support devices attached to any surface.", "Left-Click: Spawn a Device.  Reload: Repair Device." );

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
		};

		TOOL.GetExtraCCVars = ( self ) =>
		{
			var Extra_Data = new Tbl();
			return Extra_Data;
		};

		TOOL.Devices = new Tbl
			{
				["other_dispenser"] = new Tbl
				{
					["Name"] = "Suit Dispensers",
					["type"] = "other_dispenser",
					["class"] = "other_dispenser",
					["func"] = (DeviceFunc)environmental_control_func,
					["devices"] = new Tbl
					{
						["default_other_dispenser"] = new Tbl
						{
							["Name"] = "Suit Dispenser",
							["model"] = "models/props_combine/combine_emitter01.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["base_air_exchanger"] = new Tbl
				{
					["Name"] = "Air Exchangers",
					["type"] = "base_air_exchanger",
					["class"] = "base_air_exchanger",
					["func"] = (DeviceFunc)environmental_control_func,
					["devices"] = new Tbl
					{
						["small_air_exchanger"] = new Tbl
						{
							["Name"] = "Small Air Exchanger",
							["model"] = "models/props_combine/combine_light001a.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["large_air_exchanger"] = new Tbl
						{
							["Name"] = "Large Air Exchanger",
							["model"] = "models/props_combine/combine_light001b.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["base_temperature_exchanger"] = new Tbl
				{
					["Name"] = "Heat Exchangers",
					["type"] = "base_temperature_exchanger",
					["class"] = "base_temperature_exchanger",
					["func"] = (DeviceFunc)environmental_control_func,
					["EnableFunc"] = (ToolEnableFunc)sbCheck,
					["devices"] = new Tbl
					{
						["small_temp_exchanger"] = new Tbl
						{
							["Name"] = "Small Temperature Exchanger",
							["model"] = "models/props_c17/utilityconnecter006c.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
						["large_temp_exchanger"] = new Tbl
						{
							["Name"] = "Large Temperature Exchanger",
							["model"] = "models/props_c17/substation_transformer01d.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["base_climate_control"] = new Tbl
				{
					["Name"] = "Climate Regulators",
					["type"] = "base_climate_control",
					["class"] = "base_climate_control",
					["func"] = (DeviceFunc)environmental_control_func,
					["EnableFunc"] = (ToolEnableFunc)sbCheck,
					["devices"] = new Tbl
					{
						["normal"] = new Tbl
						{
							["Name"] = "Climate Regulator",
							["model"] = "models/props_combine/combine_generator01.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["other_probe"] = new Tbl
				{
					["Name"] = "Atmospheric Probes",
					["type"] = "other_probe",
					["class"] = "other_probe",
					["func"] = (DeviceFunc)environmental_control_func,
					["EnableFunc"] = (ToolEnableFunc)sbCheck,
					["devices"] = new Tbl
					{
						["normal"] = new Tbl
						{
							["Name"] = "Atmospheric Probe",
							["model"] = "models/props_combine/combine_mine01.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["base_gravity_control"] = new Tbl
				{
					["Name"] = "Gravity Regulators",
					["type"] = "base_gravity_control",
					["class"] = "base_gravity_control",
					["func"] = (DeviceFunc)environmental_control_func,
					["EnableFunc"] = (ToolEnableFunc)sbCheck,
					["devices"] = new Tbl
					{
						["normal"] = new Tbl
						{
							["Name"] = "Gravity Regulator",
							["model"] = "models/props_combine/combine_mine01.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
				["nature_plant"] = new Tbl
				{
					["Name"] = "Air Hydroponics",
					["type"] = "nature_plant",
					["class"] = "nature_plant",
					["func"] = (DeviceFunc)environmental_control_func,
					["devices"] = new Tbl
					{
						["normal"] = new Tbl
						{
							["Name"] = "Air Hydroponics",
							["model"] = "models/props/cs_office/plant01.mdl",
							["skin"] = 0d,
							["legacy"] = false,
						},
					},
				},
			};
	}

	static (double?, double?) environmental_control_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1; //Change to be 0 by default later on
		double base_volume = 4084; //Change to the actual base volume later on
		double base_mass = 10;
		double base_health = 100;
		if ( type == "other_dispenser" )
		{
			base_volume = 4084; //This will need changed
		}
		else if ( type == "base_air_exchanger" )
		{
			base_volume = 4084;
			base_mass = 100;
			base_health = 600;
			//TODO: MAke it volume based or a tool setting??
			if ( sub_type == "small_air_exchanger" )
			{
				ent.Call( "SetRange", 256d );
			}
			else
			{
				ent.Call( "SetRange", 768d ); //right value??
			}
		}
		else if ( type == "base_temperature_exchanger" )
		{
			base_volume = 4084; //Change to the actual base volume later on
			base_mass = 100;
			base_health = 500;
			if ( sub_type == "small_temp_exchanger" )
			{
				ent.Call( "SetRange", 256d );
			}
			else
			{
				ent.Call( "SetRange", 768d ); //right value??
			}
		}
		else if ( type == "base_climate_control" )
		{
			base_volume = 4084;
			base_mass = 1200;
			base_health = 1000;
		}
		else if ( type == "other_probe" )
		{
			base_volume = 4084;
			base_mass = 20;
			base_health = 1000;
		}
		else if ( type == "base_gravity_control" )
		{
			base_volume = 4084;
			base_mass = 1200;
			base_health = 1000;
		}
		else if ( type == "nature_plant" )
		{
			base_volume = 4084;
			base_mass = 10;
			base_health = 50;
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

	static bool sbCheck( Entity? ply )
	{
		var SB = CAF2.CAF.GetAddon( "Spacebuild" );
		if ( SB != null && SB.GetStatus() )
		{
			return true;
		}
		return false;
	}

}
