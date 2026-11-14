using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_energysystems/extra_fusion_gens.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3EnergysystemsExtraFusionGens
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "generator_energy_fusion";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["add_one"] = new Tbl
				{
					["Name"] = "CE Medium Fusion Gen",
					["model"] = "models/ce_ls3additional/fusion_generator/fusion_generator_medium.mdl",
					["skin"] = 0d,
				},
				["add_two"] = new Tbl
				{
					["Name"] = "Levy Huge Fusion Gen",
					["model"] = "models/LifeSupport/Generators/fusiongen.mdl",
					["skin"] = 0d,
				},
				["add_again"] = new Tbl
				{
					["Name"] = "Levy Pulsing Fusion Gen",
					["model"] = "models/LifeSupport/Generators/fusiongen.mdl",
					["skin"] = 1d,
				},
				["add_3"] = new Tbl
				{
					["Name"] = "CE Large Fusion Gen",
					["model"] = "models/ce_ls3additional/fusion_generator/fusion_generator_large.mdl",
					["skin"] = 0d,
				},
				["add_4"] = new Tbl
				{
					["Name"] = "CE Small Fusion Gen",
					["model"] = "models/ce_ls3additional/fusion_generator/fusion_generator_small.mdl",
					["skin"] = 0d,
				},
				["add_5"] = new Tbl
				{
					["Name"] = "CE Huge Fusion Gen",
					["model"] = "models/ce_ls3additional/fusion_generator/fusion_generator_huge.mdl",
					["skin"] = 0d,
				},
			};
	}
}
