using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_receptacles/extra_energy_storage.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3ReceptaclesExtraEnergyStorage
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "storage_energy";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["add_one"] = new Tbl
				{
					["Name"] = "CE Small Energy Storage",
					["model"] = "models/ce_ls3additional/energy_cells/energy_cell_small.mdl",
					["skin"] = 0d,
				},
				["add_2"] = new Tbl
				{
					["Name"] = "CE Medium Energy Storage",
					["model"] = "models/ce_ls3additional/energy_cells/energy_cell_medium.mdl",
					["skin"] = 0d,
				},
				["add_3"] = new Tbl
				{
					["Name"] = "CE Large Energy Storage",
					["model"] = "models/ce_ls3additional/energy_cells/energy_cell_large.mdl",
					["skin"] = 0d,
				},
				["add_4"] = new Tbl
				{
					["Name"] = "CE Mini Energy Storage",
					["model"] = "models/ce_ls3additional/energy_cells/energy_cell_mini.mdl",
					["skin"] = 0d,
				},
				["add_5"] = new Tbl
				{
					["Name"] = "CE Huge Energy Storage",
					["model"] = "models/ce_ls3additional/energy_cells/energy_cell_huge.mdl",
					["skin"] = 0d,
				},
				["add_6"] = new Tbl
				{
					["Name"] = "CE Giant Energy Storage",
					["model"] = "models/ce_ls3additional/energy_cells/energy_cell_giant.mdl",
					["skin"] = 0d,
				},
			};
	}
}
