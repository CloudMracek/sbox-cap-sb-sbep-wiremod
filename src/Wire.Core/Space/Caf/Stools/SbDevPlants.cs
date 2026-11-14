using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/sb_dev_plants.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class SbDevPlants
{
	public static void Include( CafToolObj TOOL )
	{
		TOOL.LuaCategory = "Life Support";
		TOOL.Name = CAF2.CAF.GetLangVar( "#Dev Plants" );

		TOOL.DeviceName = "Dev Plant";
		TOOL.DeviceNamePlural = "Dev Plants";
		TOOL.ClassName = "sb_dev_plants";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "nature_dev_tree";
		TOOL.CCVar_sub_type = "default";
		TOOL.CCVar_model = "models/chipstiks_ls3_models/OxygenCompressor/oxygencompressor.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "sb_dev_plants";
		TOOL.Limit = 30;
		TOOL.AdminOnly = true;

		CAFToolSetup.SetLang( CAF2.CAF.GetLangVar( "sb_dev_plants_title" ), CAF2.CAF.GetLangVar( "sb_dev_plants_desc" ), CAF2.CAF.GetLangVar( "sb_dev_plants_desc2" ) );

		TOOL.EnableFunc = ( ply ) =>
		{
			var SB = CAF2.CAF.GetAddon( "Spacebuild" );
			if ( SB == null || !SB.GetStatus() )
			{
				return false;
			}
			return true;
		};

		TOOL.ExtraCCVars = new Tbl
		{
			["rate"] = 0d,
		};

		TOOL.ExtraCCVarsCP = ( tool, panel ) =>
		{
			panel.NumSlider( CAF2.CAF.GetLangVar( "O2 Refresh Rate" ), "sb_dev_plants_rate", 0, 10000, 0 );
		};

		TOOL.GetExtraCCVars = ( self ) =>
		{
			var Extra_Data = new Tbl();
			Extra_Data["rate"] = self.GetClientNumber( "rate" );
			return Extra_Data;
		};

		TOOL.Devices = new Tbl
			{
				["nature_dev_tree"] = new Tbl
				{
					["Name"] = CAF2.CAF.GetLangVar("Dev Plants (Auto O2 Refresher)"),
					["type"] = "nature_dev_tree",
					["class"] = "nature_dev_tree",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl
					{
						["default"] = new Tbl
						{
							["Name"] = "Block Plant",
							["model"] = "models/ce_ls3additional/plants/plantfull.mdl",
						},
					},
				},
			};
	}

	static (double?, double?) gas_generator_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1;
		double base_volume = 4084;
		double base_mass = 200;
		double base_health = 600;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		ent.Call( "SetRate", Extra_Data!["rate"] );
		var mass = math.Round( base_mass * volume_mul );
		ent["mass"] = mass;
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

}
