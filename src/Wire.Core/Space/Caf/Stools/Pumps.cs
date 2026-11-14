using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/pumps.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class Pumps
{
	public static void Include( CafToolObj TOOL )
	{
		TOOL.LuaCategory = "Resource Distribution";
		TOOL.Name = "#Resource Pumps";

		TOOL.DeviceName = "Resource Pump";
		TOOL.DeviceNamePlural = "Resource Pumps";
		TOOL.ClassName = "pumps";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "rd_pump";
		TOOL.CCVar_sub_type = "normal";
		TOOL.CCVar_model = "models/props_lab/tpplugholder_single.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "pumps";
		TOOL.Limit = 10;

		CAFToolSetup.SetLang( "RD Resource Pumps", "Create Resource Pumps attached to any surface.", "Left-Click: Spawn a Device.  Reload: Repair Device." );


		TOOL.ExtraCCVars = new Tbl();

		TOOL.ExtraCCVarsCP = ( tool, panel ) =>
		{
		};

		TOOL.GetExtraCCVars = ( self ) =>
		{
			var Extra_Data = new Tbl();
			return Extra_Data;
		};

		TOOL.Devices = new Tbl
					{
						["rd_pump"] = new Tbl
						{
							["Name"] = "Resource Pump",
							["type"] = "rd_pump",
							["class"] = "rd_pump",
							["func"] = (DeviceFunc)resource_pump_func,
							["devices"] = new Tbl
							{
								["normal"] = new Tbl
								{
									["Name"] = "Default",
									["model"] = "models/ResourcePump/resourcepump.mdl",
								},
								["normal_2"] = new Tbl
								{
									["Name"] = "CE Pump",
									["model"] = "models/ce_ls3additional/resource_pump/resource_pump.mdl",
								},
							},
						},
					};
	}

	static (double?, double?) resource_pump_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		double volume_mul = 1; //Change to be 0 by default later on
		double base_volume = 2272;
		double base_mass = 10;
		double base_health = 50;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		var mass = math.Round( base_mass * volume_mul );
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

}
