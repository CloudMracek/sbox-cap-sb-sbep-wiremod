using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_receptacles/extra_h_storage.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3ReceptaclesExtraHStorage
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "storage_gas_h";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["add_one"] = new Tbl
				{
					["Name"] = "CE Small Hydrogen Storage",
					["model"] = "models/ce_ls3additional/canisters/canister_small.mdl",
					["skin"] = 2d,
				},
				["add_2"] = new Tbl
				{
					["Name"] = "CE Medium Hydrogen Storage",
					["model"] = "models/ce_ls3additional/canisters/canister_medium.mdl",
					["skin"] = 2d,
				},
				["add_3"] = new Tbl
				{
					["Name"] = "CE Large Hydrogen Storage",
					["model"] = "models/ce_ls3additional/canisters/canister_large.mdl",
					["skin"] = 2d,
				},
				["add_4"] = new Tbl
				{
					["Name"] = "CS Small Hydrogen Storage",
					["model"] = "models/chipstiks_ls3_models/SmallHydrogenTank/smallhydrogentank.mdl",
				},
				["add_5"] = new Tbl
				{
					["Name"] = "CS Medium Hydrogen Storage",
					["model"] = "models/chipstiks_ls3_models/MediumHydrogenTank/mediumhydrogentank.mdl",
				},
				["add_6"] = new Tbl
				{
					["Name"] = "CS Large Hydrogen Storage",
					["model"] = "models/chipstiks_ls3_models/LargeHydrogenTank/largehydrogentank.mdl",
				},
			};
	}
}
