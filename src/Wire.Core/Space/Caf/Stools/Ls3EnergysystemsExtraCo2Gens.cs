using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_energysystems/extra_co2_gens.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3EnergysystemsExtraCo2Gens
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "generator_gas_co2";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["add_one"] = new Tbl
				{
					["Name"] = "CE Small Carbon Dioxide Compressor",
					["model"] = "models/ce_ls3additional/compressor/compressor.mdl",
					["skin"] = 1d,
				},
				["add_2"] = new Tbl
				{
					["Name"] = "CE Large Carbon Dioxide Compressor",
					["model"] = "models/ce_ls3additional/compressor/compressor_large.mdl",
					["skin"] = 1d,
				},
				["add_3"] = new Tbl
				{
					["Name"] = "CE Huge Carbon Dioxide Compressor",
					["model"] = "models/ce_ls3additional/compressor/compressor_huge.mdl",
					["skin"] = 1d,
				},
			};
	}
}
