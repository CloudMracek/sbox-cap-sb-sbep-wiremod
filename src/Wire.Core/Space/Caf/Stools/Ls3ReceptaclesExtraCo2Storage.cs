using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_receptacles/extra_co2_storage.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3ReceptaclesExtraCo2Storage
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "storage_gas_co2";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["add_one"] = new Tbl
				{
					["Name"] = "CE Small Carbon Dioxide Storage",
					["model"] = "models/ce_ls3additional/canisters/canister_small.mdl",
					["skin"] = 0d,
				},
				["add_2"] = new Tbl
				{
					["Name"] = "CE Medium Carbon Dioxide Storage",
					["model"] = "models/ce_ls3additional/canisters/canister_medium.mdl",
					["skin"] = 0d,
				},
				["add_3"] = new Tbl
				{
					["Name"] = "CE Large Carbon Dioxide Storage",
					["model"] = "models/ce_ls3additional/canisters/canister_large.mdl",
					["skin"] = 0d,
				},
				["add_4"] = new Tbl
				{
					["Name"] = "CS Small Carbon Dioxide Storage",
					["model"] = "models/chipstiks_ls3_models/SmallCO2Tank/smallco2tank.mdl",
				},
				["add_5"] = new Tbl
				{
					["Name"] = "CS Medium Carbon Dioxide Storage",
					["model"] = "models/chipstiks_ls3_models/MediumCO2Tank/mediumco2tank.mdl",
				},
				["add_6"] = new Tbl
				{
					["Name"] = "CS Large Carbon Dioxide Storage",
					["model"] = "models/chipstiks_ls3_models/LargeCO2Tank/largeco2tank.mdl",
				},
			};
	}
}
