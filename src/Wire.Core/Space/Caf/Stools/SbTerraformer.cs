using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/sb_terraformer.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class SbTerraformer
{
	public static void Include( CafToolObj TOOL )
	{
		//if not GAMEMODE.IsSpacebuildDerived then return end

		TOOL.LuaCategory = "Life Support";
		TOOL.Name = "#Terraformers";

		TOOL.DeviceName = "Terraformer";
		TOOL.DeviceNamePlural = "Terraformers";
		TOOL.ClassName = "sb_terraformer";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "base_terraformer";
		TOOL.CCVar_sub_type = "default";
		TOOL.CCVar_model = "models/chipstiks_ls3_models/OxygenCompressor/oxygencompressor.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "sb_teraformers";
		TOOL.Limit = 30;
		TOOL.AdminOnly = true;

		CAFToolSetup.SetLang( "Planet Teraformers", "Create Teraformers attached to any surface.", "Left-Click: Spawn a Device.  Reload: Repair Device." );


		TOOL.ExtraCCVars = new Tbl
		{
			["rate"] = 0d,
		};

		TOOL.ExtraCCVarsCP = ( tool, panel ) =>
		{
			panel.NumSlider( "O2 Refresh Rate", "sb_dev_plants_rate", 0, 10000, 0 );
		};

		TOOL.GetExtraCCVars = ( self ) =>
		{
			var Extra_Data = new Tbl();
			Extra_Data["rate"] = self.GetClientNumber( "rate" );
			return Extra_Data;
		};

		TOOL.Devices = new Tbl
			{
				["base_terraformer"] = new Tbl
				{
					["Name"] = "Planet Teraformer",
					["type"] = "base_terraformer",
					["class"] = "base_terraformer",
					["func"] = (DeviceFunc)gas_generator_func,
					["devices"] = new Tbl
					{
						["default"] = new Tbl
						{
							["Name"] = "Basic Teraformer",
							["model"] = "models/ce_ls3additional/plants/plantfull.mdl",
						},
					},
				},
			};
	}

	static (double?, double?) gas_generator_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1; //Change to be 0 by default later on
		double base_volume = 284267; //Change to the actual base volume later on
		double base_mass = 200;
		double base_health = 600;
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

}
