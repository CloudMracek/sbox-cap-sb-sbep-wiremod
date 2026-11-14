using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf.Stools;

/// <summary>lua/caf/stools/resourcenodes.lua, 1:1. TOOL is the CafToolObj CAFToolSetup.open made.</summary>
public static class Resourcenodes
{
	public static void Include( CafToolObj TOOL )
	{
		TOOL.LuaCategory = "Resource Distribution";
		TOOL.Name = "#Resource Nodes";

		TOOL.DeviceName = "Resource Node";
		TOOL.DeviceNamePlural = "Resource Nodes";
		TOOL.ClassName = "resourcenodes";

		TOOL.DevSelect = true;
		TOOL.CCVar_type = "resource_node";
		TOOL.CCVar_sub_type = "small_node";
		TOOL.CCVar_model = "models/SnakeSVx/small_res_node.mdl";

		TOOL.Limited = true;
		TOOL.LimitName = "resourcenodes";
		TOOL.Limit = 30;

		CAFToolSetup.SetLang( "RD Resource Nodes", "Create Resource Nodes attached to any surface.", "Left-Click: Spawn a Device.  Reload: Repair Device." );


		TOOL.ExtraCCVars = new Tbl
		{
			["auto_link"] = 0d,
			["custom"] = "",
		};

		TOOL.ExtraCCVarsCP = ( tool, panel ) =>
		{
			panel.CheckBox( "Auto Link", "resourcenodes_auto_link" );
			panel.TextEntry( "Custom Name", "resourcenodes_custom" );
		};

		TOOL.GetExtraCCVars = ( self ) =>
		{
			var Extra_Data = new Tbl();
			Extra_Data["auto_link"] = self.GetClientNumber( "auto_link" ) == 1;
			Extra_Data["custom_name"] = self.GetClientInfo( "custom" );
			return Extra_Data;
		};

		TOOL.Devices = new Tbl
			{
				["resource_node"] = new Tbl
				{
					["Name"] = "Resource Node",
					["type"] = "resource_node",
					["class"] = "resource_node",
					["func"] = (DeviceFunc)resource_node_func,
					["devices"] = new Tbl
					{
						["s_small_node"] = new Tbl
						{
							["Name"] = "Tiny node 128",
							["model"] = "models/SnakeSVx/s_small_res_node_128.mdl",
						},
						["s_small_node2"] = new Tbl
						{
							["Name"] = "Tiny node 256",
							["model"] = "models/SnakeSVx/s_small_res_node_256.mdl",
						},
						["small_node"] = new Tbl
						{
							["Name"] = "Small node 512",
							["model"] = "models/SnakeSVx/small_res_node.mdl",
						},
						["medium_node"] = new Tbl
						{
							["Name"] = "Medium Node 1024",
							["model"] = "models/SnakeSVx/medium_res_node.mdl",
						},
						["large_node"] = new Tbl
						{
							["Name"] = "Large Node 2048",
							["model"] = "models/SnakeSVx/large_res_node.mdl",
						},
						["small_pipe_straight_128"] = new Tbl
						{
							["Name"] = "Small Test pipe 128",
							["model"] = "models/SnakeSVx/small_res_pipe_straight_128.mdl",
						},
						["small_pipe_straight_256"] = new Tbl
						{
							["Name"] = "Small Test pipe 256",
							["model"] = "models/SnakeSVx/small_res_pipe_straight_256.mdl",
						},
						["small_pipe_straight_512"] = new Tbl
						{
							["Name"] = "Small Test pipe 512",
							["model"] = "models/SnakeSVx/small_res_pipe_straight_512.mdl",
						},
						["small_pipe_straight_1024"] = new Tbl
						{
							["Name"] = "Small Test pipe 1024",
							["model"] = "models/SnakeSVx/small_res_pipe_straight_1024.mdl",
						},
						["small_pipe_curve1_128"] = new Tbl
						{
							["Name"] = "Small Test pipe curve1 128",
							["model"] = "models/SnakeSVx/small_res_pipe_curve1_128.mdl",
						},
						["small_pipe_curve2_128"] = new Tbl
						{
							["Name"] = "Small Test pipe curve2 128",
							["model"] = "models/SnakeSVx/small_res_pipe_curve2_128.mdl",
						},
						["small_pipe_curve3_128"] = new Tbl
						{
							["Name"] = "Small Test pipe curve3 128",
							["model"] = "models/SnakeSVx/small_res_pipe_curve3_128.mdl",
						},
						["small_pipe_curve4_128"] = new Tbl
						{
							["Name"] = "Small Test pipe curve4 128",
							["model"] = "models/SnakeSVx/small_res_pipe_curve4_128.mdl",
						},
						["small_pipe_T_128"] = new Tbl
						{
							["Name"] = "Small Test pipe T 128",
							["model"] = "models/SnakeSVx/small_res_pipe_T_128.mdl",
						},
						["small_pipe_T2_128"] = new Tbl
						{
							["Name"] = "Small Test pipe T2 128",
							["model"] = "models/SnakeSVx/small_res_pipe_T2_128.mdl",
						},
						["CS_small_pipe_128"] = new Tbl
						{
							["Name"] = "CS Small straight pipe 128",
							["model"] = "models/chipstiks_ls3_models/Pipes/small_res_pipe_straight_128.mdl",
						},
						["CS_small_pipe_256"] = new Tbl
						{
							["Name"] = "CS Small straight pipe 256",
							["model"] = "models/chipstiks_ls3_models/Pipes/small_res_pipe_straight_256.mdl",
						},
						["CS_small_pipe_512"] = new Tbl
						{
							["Name"] = "CS Small straight pipe 512",
							["model"] = "models/chipstiks_ls3_models/Pipes/small_res_pipe_straight_512.mdl",
						},
						["CS_small_pipe_1024"] = new Tbl
						{
							["Name"] = "CS Small straight pipe 1024",
							["model"] = "models/chipstiks_ls3_models/Pipes/small_res_pipe_straight_1024.mdl",
						},
						["CS_small_pipe_curve_1"] = new Tbl
						{
							["Name"] = "CS Small Curve 1 pipe 128",
							["model"] = "models/chipstiks_ls3_models/Pipes/small_res_pipe_curve1_128.mdl",
						},
						["CS_small_pipe_curve_2"] = new Tbl
						{
							["Name"] = "CS Small Curve 2 pipe 128",
							["model"] = "models/chipstiks_ls3_models/Pipes/small_res_pipe_curve1_128.mdl",
						},
						["CS_small_pipe_curve_3"] = new Tbl
						{
							["Name"] = "CS Small Curve 3 pipe 128",
							["model"] = "models/chipstiks_ls3_models/Pipes/small_res_pipe_curve3_128.mdl",
						},
						["CS_small_pipe_curve_4"] = new Tbl
						{
							["Name"] = "CS Small Curve 4 pipe 128",
							["model"] = "models/chipstiks_ls3_models/Pipes/small_res_pipe_curve4_128.mdl",
						},
					},
				},
			};
	}

	static void link_in_range( Entity ent, double range )
	{
		if ( ent != null && ent.IsValid() ) // ent ~= NULL and IsValid(ent)
		{
			foreach ( var v in ents.FindInSphere( ent.GetPos(), range ) )
			{
				var enttable = ( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).GetEntityTable( v );
				// table.Count(enttable) > 0: the table of an unknown entity is the empty {} (ent == nil)
				if ( v.IsValid() && enttable.ent != null && enttable.network == 0 )
				{
					// try CPPI first, fallback if CPPI is not available
					// GAP: CPPI does not exist in S&box (the Lua `CPPI and CPPI.GetOwner and ...` is nil there), so only the fallback applies;
					// ent.GetPlayerName and v.GetPlayerName are the base_gmodentity method every shim Entity has
					if ( ent.GetPlayerName() == v.GetPlayerName() )
					{
						( (RD)CAF2.CAF.GetAddon( "Resource Distribution" )! ).Link( v, ent["netid"] is { } nid ? (int)Convert.ToDouble( nid ) : 0 );
					}
				}
			}
		}
	}

	static (double?, double?) resource_node_func( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras )
	{
		MsgAll( "Trying to Spawn Resource Node: " + type + "\n" );
		double volume_mul = 1; //Change to be 0 by default later on
		double base_volume = 2958;
		double base_mass = 20;
		double base_health = 300;
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() && phys.GetVolume() is { } vol0 )
		{
			var vol = vol0;
			vol = math.Round( vol );
			volume_mul = vol / base_volume;
		}
		double range = 128;
		if ( sub_type == "small_node" )
		{
			range = 512;
		}
		else if ( sub_type == "medium_node" )
		{
			range = 1024;
		}
		else if ( sub_type == "large_node" )
		{
			range = 2048;
		}
		else if ( ent.GetModel().Contains( "128" ) )
		{
			range = 128;
		}
		else if ( ent.GetModel().Contains( "256" ) )
		{
			range = 256;
		}
		else if ( ent.GetModel().Contains( "512" ) )
		{
			range = 512;
		}
		else if ( ent.GetModel().Contains( "1024" ) )
		{
			range = 1024;
		}
		else if ( ent.GetModel().Contains( "2048" ) )
		{
			range = 2048;
		}
		ent.Call( "SetRange", range );
		if ( Extra_Data != null && Truthy( Extra_Data.GetValueOrDefault( "custom_name" ) ) )
		{
			Msg( "Set name: " + Extra_Data["custom_name"] + "\n" );
			ent.Call( "SetCustomNodeName", Extra_Data["custom_name"] );
		}
		if ( Extra_Data != null && Truthy( Extra_Data.GetValueOrDefault( "auto_link" ) ) )
		{
			timer.Simple( 0.1, () => link_in_range( ent, range * 2 ) );
		}
		var mass = math.Round( base_mass * volume_mul );
		var maxhealth = math.Round( base_health * volume_mul );
		return (mass, maxhealth);
	}

}
