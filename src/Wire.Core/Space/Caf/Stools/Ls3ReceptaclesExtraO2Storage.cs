using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_receptacles/extra_o2_storage.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3ReceptaclesExtraO2Storage
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "storage_gas_o2";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["add_one"] = new Tbl
				{
					["Name"] = "CE Small Oxygen Storage",
					["model"] = "models/ce_ls3additional/canisters/canister_small.mdl",
					["skin"] = 1d,
				},
				["add_2"] = new Tbl
				{
					["Name"] = "CE Medium Oxygen Storage",
					["model"] = "models/ce_ls3additional/canisters/canister_medium.mdl",
					["skin"] = 1d,
				},
				["add_3"] = new Tbl
				{
					["Name"] = "CE Large Oxygen Storage",
					["model"] = "models/ce_ls3additional/canisters/canister_large.mdl",
					["skin"] = 1d,
				},
				["add_4"] = new Tbl
				{
					["Name"] = "CS Small Oxygen Storage",
					["model"] = "models/chipstiks_ls3_models/SmallOxygenTank/smalloxygentank.mdl",
				},
				["add_5"] = new Tbl
				{
					["Name"] = "CS Medium Oxygen Storage",
					["model"] = "models/chipstiks_ls3_models/MediumOxygenTank/mediumoxygentank.mdl",
				},
				["add_6"] = new Tbl
				{
					["Name"] = "CS Large Oxygen Storage",
					["model"] = "models/chipstiks_ls3_models/LargeOxygenTank/largeoxygentank.mdl",
				},
			};
	}
}
