using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_other_lights.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class Ls3OtherLights
{
	public static void Include( CafToolObj TOOL )
	{
		TOOL.LuaCategory = "Life Support";
		TOOL.Name = "#Special Devices - Lights";

		TOOL.DeviceName = "Special Device";
		TOOL.DeviceNamePlural = "Special Devices";
		TOOL.ClassName = "ls3_other_lights";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "other_lamp";
		TOOL.CCVar_sub_type = "small";
		TOOL.CCVar_model = "models/props_c17/FurnitureBoiler001a.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "ls3_other_lights";
		TOOL.Limit = 10;

		CAFToolSetup.SetLang( "Life Support Special Light Devices", "Create Special Light Devices attached to any surface.", "Left-Click: Spawn a Device.  Reload: Repair Device." );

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

		TOOL.ExtraCCVars = new Tbl();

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
				["other_lamp"] = new Tbl
				{
					["Name"] = "LS Lamps",
					["type"] = "other_lamp",
					["class"] = "other_lamp",
					["func"] = (DeviceFunc)light_func,
					["devices"] = new Tbl
					{
						["small"] = new Tbl
						{
							["Name"] = "Default Lamp",
							["model"] = "models/props_wasteland/prison_lamp001c.mdl",
						},
					},
				},
				["other_spotlight"] = new Tbl
				{
					["Name"] = "LS Spotlights",
					["type"] = "other_spotlight",
					["class"] = "other_spotlight",
					["func"] = (DeviceFunc)light_func,
					["devices"] = new Tbl
					{
						["small"] = new Tbl
						{
							["Name"] = "Default Spotlight",
							["model"] = "models/props_wasteland/light_spotlight01_lamp.mdl",
						},
					},
				},
			};
	}

	static (double?, double?) light_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1; //Change to be 0 by default later on
		double base_volume = 11829; //Change to the actual base volume later on
		double base_mass = 5;
		double base_health = 10;
		( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).RegisterNonStorageDevice( ent );
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			//MsgN("Ent Physics Object Volume: ",vol)
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

}
