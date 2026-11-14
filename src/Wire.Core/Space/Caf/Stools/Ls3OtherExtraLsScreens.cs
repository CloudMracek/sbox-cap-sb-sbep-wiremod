using System;
using System.Collections.Generic;
using Wire.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/ls3_other/extra_ls_screens.lua, 1:1. DEVICEGROUP is the table CAFToolSetup.RegEnts hands to the file.</summary>
public static class Ls3OtherExtraLsScreens
{
	public static void Include( Tbl DEVICEGROUP )
	{
		DEVICEGROUP["type"] = "other_screen";

		/*
			You can also use skin = number here to define a skin to make the Module spawn with
			You can also use material = "path/to/material" to set a material to make it spawn with
		*/

		DEVICEGROUP["devices"] = new Tbl
			{
				["ls_add_one"] = new Tbl
				{
					["Name"] = "CE Small Black Screen",
					["model"] = "models/ce_ls3additional/screens/small_screen.mdl",
				},
				["ls_add_2"] = new Tbl
				{
					["Name"] = "CE Small Metal Screen",
					["model"] = "models/ce_ls3additional/screens/small_screen.mdl",
					["skin"] = 1d,
				},
				["ls_add_3"] = new Tbl
				{
					["Name"] = "CE Tiny Black Screen",
					["model"] = "models/ce_ls3additional/screens/s_small_screen.mdl",
				},
				["ls_add_4"] = new Tbl
				{
					["Name"] = "CE Tiny Metal Screen",
					["model"] = "models/ce_ls3additional/screens/s_small_screen.mdl",
					["skin"] = 1d,
				},
				["ls_add_5"] = new Tbl
				{
					["Name"] = "CE Medium Black Screen",
					["model"] = "models/ce_ls3additional/screens/medium_screen.mdl",
				},
				["ls_add_6"] = new Tbl
				{
					["Name"] = "CE Medium Metal Screen",
					["model"] = "models/ce_ls3additional/screens/medium_screen.mdl",
					["skin"] = 1d,
				},
				["ls_add_7"] = new Tbl
				{
					["Name"] = "CE Large Black Screen",
					["model"] = "models/ce_ls3additional/screens/large_screen.mdl",
				},
				["ls_add_8"] = new Tbl
				{
					["Name"] = "CE Large Metal Screen",
					["model"] = "models/ce_ls3additional/screens/large_screen.mdl",
					["skin"] = 1d,
				},
			};
	}
}
