using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_other.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class Ls3Other
{
	public static void Include( CafToolObj TOOL )
	{
		TOOL.LuaCategory = "Life Support";
		TOOL.Name = "#Special Devices";

		TOOL.DeviceName = "Special Device";
		TOOL.DeviceNamePlural = "Special Devices";
		TOOL.ClassName = "ls3_other";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "other_screen";
		TOOL.CCVar_sub_type = "Small";
		TOOL.CCVar_model = "models/SnakeSVx/small_screen_ls_1.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "ls3_other";
		TOOL.Limit = 30;

		CAFToolSetup.SetLang( "Life Support Special Devices", "Create Special Devices attached to any surface.", "Left-Click: Spawn a Device.  Reload: Repair Device." );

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
				["other_screen"] = new Tbl
				{
					["Name"] = "LS Info Screens",
					["type"] = "other_screen",
					["class"] = "other_screen",
					["func"] = (DeviceFunc)screen_func,
					["devices"] = new Tbl
					{
						["s_small"] = new Tbl
						{
							["Name"] = "Tiny Screen",
							["model"] = "models/SnakeSVx/s_small_screen_ls_1.mdl",
						},
						["small"] = new Tbl
						{
							["Name"] = "Small Screen",
							["model"] = "models/SnakeSVx/small_screen_ls_1.mdl",
						},
						["medium"] = new Tbl
						{
							["Name"] = "Medium Screen",
							["model"] = "models/SnakeSVx/medium_screen_ls_1.mdl",
						},
						["large"] = new Tbl
						{
							["Name"] = "Large Screen",
							["model"] = "models/SnakeSVx/large_screen_ls_1.mdl",
						},
					},
				},
			};
	}

	static (double?, double?) screen_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1; //Change to be 0 by default later on
		double base_volume = 11829; //Change to the actual base volume later on
		double base_mass = 20;
		double base_health = 60;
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

}
