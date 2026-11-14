using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_energysystems/extra_solar_panels.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3EnergysystemsExtraSolarPanels
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "generator_energy_solar";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["add_one"] = new Tbl
				{
					["Name"] = "CE Small Solar Panel",
					["model"] = "models/ce_ls3additional/solar_generator/solar_generator_small.mdl",
					["skin"] = 0d,
				},
				["add_two"] = new Tbl
				{
					["Name"] = "CE Medium Solar Panel",
					["model"] = "models/ce_ls3additional/solar_generator/solar_generator_medium.mdl",
					["skin"] = 0d,
				},
				["add_three"] = new Tbl
				{
					["Name"] = "CE Large Solar Panel",
					["model"] = "models/ce_ls3additional/solar_generator/solar_generator_large.mdl",
					["skin"] = 0d,
				},
				["add_4"] = new Tbl
				{
					["Name"] = "CE Huge Solar Panel",
					["model"] = "models/ce_ls3additional/solar_generator/solar_generator_huge.mdl",
					["skin"] = 0d,
				},
				["add_5"] = new Tbl
				{
					["Name"] = "CE Small Circle Solar Panel",
					["model"] = "models/ce_ls3additional/solar_generator/solar_generator_c_small.mdl",
					["skin"] = 0d,
				},
				["add_6"] = new Tbl
				{
					["Name"] = "CE Medium Circle Solar Panel",
					["model"] = "models/ce_ls3additional/solar_generator/solar_generator_c_medium.mdl",
					["skin"] = 0d,
				},
				["add_7"] = new Tbl
				{
					["Name"] = "CE Large Circle Solar Panel",
					["model"] = "models/ce_ls3additional/solar_generator/solar_generator_c_large.mdl",
					["skin"] = 0d,
				},
				["add_8"] = new Tbl
				{
					["Name"] = "CE Huge Circle Solar Panel",
					["model"] = "models/ce_ls3additional/solar_generator/solar_generator_c_huge.mdl",
					["skin"] = 0d,
				},
				["add_9"] = new Tbl
				{
					["Name"] = "CE Giant Solar Panel",
					["model"] = "models/ce_ls3additional/solar_generator/solar_generator_giant.mdl",
					["skin"] = 0d,
				},
			};
	}
}
