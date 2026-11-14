using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_energysystems/extra_water_heaters.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3EnergysystemsExtraWaterHeaters
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "generator_gas_steam";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["add_one"] = new Tbl
				{
					["Name"] = "CE Small Water Heater",
					["model"] = "models/ce_ls3additional/water_heater/water_heater.mdl",
					["skin"] = 0d,
				},
			};
	}
}
