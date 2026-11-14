using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_receptacles/extra_water_storage.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3ReceptaclesExtraWaterStorage
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "storage_liquid_water";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["add_zero"] = new Tbl
				{
					["Name"] = "CE Tiny Water Storage",
					["model"] = "models/ce_ls3additional/resource_tanks/resource_tank_tiny.mdl",
					["skin"] = 0d,
				},
				["add_one"] = new Tbl
				{
					["Name"] = "CE Small Water Storage",
					["model"] = "models/ce_ls3additional/resource_tanks/resource_tank_small.mdl",
					["skin"] = 0d,
				},
				["add_2"] = new Tbl
				{
					["Name"] = "CE Medium Water Storage",
					["model"] = "models/ce_ls3additional/resource_tanks/resource_tank_medium.mdl",
					["skin"] = 0d,
				},
				["add_3"] = new Tbl
				{
					["Name"] = "CE Large Water Storage",
					["model"] = "models/ce_ls3additional/resource_tanks/resource_tank_large.mdl",
					["skin"] = 0d,
				},
			};
	}
}
