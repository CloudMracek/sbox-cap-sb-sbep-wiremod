using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/valves.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class Valves
{
	public static void Include( CafToolObj TOOL )
	{
		TOOL.LuaCategory = "Resource Distribution";
		TOOL.Name = "#Resource Valves";

		TOOL.DeviceName = "Resource Valve";
		TOOL.DeviceNamePlural = "Resource Valves";
		TOOL.ClassName = "valves";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "rd_ent_valve";
		TOOL.CCVar_sub_type = "normal";
		TOOL.CCVar_model = "models/ResourcePump/resourcepump.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "valves";
		TOOL.Limit = 10;

		CAFToolSetup.SetLang( "RD Resource Valves", "Create Resource Valves attached to any surface.", "Left-Click: Spawn a Device.  Reload: Repair Device." );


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
						["rd_ent_valve"] = new Tbl
						{
							["Name"] = "Entity <-> Resource Node valve",
							["type"] = "rd_ent_valve",
							["class"] = "rd_ent_valve",
							["func"] = (DeviceFunc)resource_valve_func,
							["devices"] = new Tbl
							{
								["normal"] = new Tbl
								{
									["Name"] = "Default",
									["model"] = "models/ResourcePump/resourcepump.mdl",
								},
								["normal_2"] = new Tbl
								{
									["Name"] = "CE Valve",
									["model"] = "models/ce_ls3additional/resource_pump/resource_pump.mdl",
								},
							},
						},
						["rd_node_valve"] = new Tbl
						{
							["Name"] = "Resource Node <-> Resource Node (2-way) valve",
							["type"] = "rd_node_valve",
							["class"] = "rd_node_valve",
							["func"] = (DeviceFunc)resource_valve_func,
							["devices"] = new Tbl
							{
								["normal"] = new Tbl
								{
									["Name"] = "Default",
									["model"] = "models/ResourcePump/resourcepump.mdl",
								},
								["normal_2"] = new Tbl
								{
									["Name"] = "CE Valve",
									["model"] = "models/ce_ls3additional/resource_pump/resource_pump.mdl",
								},
							},
						},
						["rd_one_way_valve"] = new Tbl
						{
							["Name"] = "Resource Node -> Resource Node (1-way) valve",
							["type"] = "rd_one_way_valve",
							["class"] = "rd_one_way_valve",
							["func"] = (DeviceFunc)resource_valve_func,
							["devices"] = new Tbl
							{
								["normal"] = new Tbl
								{
									["Name"] = "Default",
									["model"] = "models/ResourcePump/resourcepump.mdl",
								},
								["normal_2"] = new Tbl
								{
									["Name"] = "CE Valve",
									["model"] = "models/ce_ls3additional/resource_pump/resource_pump.mdl",
								},
							},
						},
					};
	}

	static (double?, double?) resource_valve_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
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
