namespace Wire.Space.Caf;

/// <summary>lua/caf/core/client/module_loader.lua: loads the CAF helper modules on the client.</summary>
public static class ClModuleLoader
{
	/// <summary>include("caf/core/client/module_loader.lua").</summary>
	public static void Include( CAF2 caf )
	{
		// require("ArrayList")
		// require("HashMap")
		// require("caf_util")
		// require("Json")
		//
		// require("cache")
		// the modules are the static classes ArrayList, HashMap, caf_util, Json and cache (Space/Caf), there is nothing to load.
	}
}
