using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/addressbus.lua, whole, in the order of the Lua file.

public static class WireStoolAddressbus
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Advanced" );
		var TOOL = WireToolSetup.open( "addressbus", "Data - Address Bus", "gmod_wire_addressbus", null, "Address Buses" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_addressbus.name", "Address bus tool (Wire)" );
			language.Add( "Tool.wire_addressbus.desc", "Spawns an address bus. Address spaces may overlap!" );
			TOOL.Information = new() { ( "left", 0, "Create/Update address bus" ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_gate.mdl";
		TOOL.ClientConVarTbl["addrspace1sz"] = "0";
		TOOL.ClientConVarTbl["addrspace2sz"] = "0";
		TOOL.ClientConVarTbl["addrspace3sz"] = "0";
		TOOL.ClientConVarTbl["addrspace4sz"] = "0";
		TOOL.ClientConVarTbl["addrspace1st"] = "0";
		TOOL.ClientConVarTbl["addrspace2st"] = "0";
		TOOL.ClientConVarTbl["addrspace3st"] = "0";
		TOOL.ClientConVarTbl["addrspace4st"] = "0";
		TOOL.ClientConVarTbl["addrspace1rw"] = "0";
		TOOL.ClientConVarTbl["addrspace2rw"] = "0";
		TOOL.ClientConVarTbl["addrspace3rw"] = "0";
		TOOL.ClientConVarTbl["addrspace4rw"] = "0";

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_addressbus"] = new[] { "Mem1st#n", "Mem2st#n", "Mem3st#n", "Mem4st#n", "Mem1sz#n", "Mem2sz#n", "Mem3sz#n", "Mem4sz#n", "Mem1rw#n", "Mem2rw#n", "Mem3rw#n", "Mem4rw#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "addrspace1st" ),
				self.GetClientNumber( "addrspace2st" ),
				self.GetClientNumber( "addrspace3st" ),
				self.GetClientNumber( "addrspace4st" ),
				self.GetClientNumber( "addrspace1sz" ),
				self.GetClientNumber( "addrspace2sz" ),
				self.GetClientNumber( "addrspace3sz" ),
				self.GetClientNumber( "addrspace4sz" ),
				self.GetClientNumber( "addrspace1rw" ),
				self.GetClientNumber( "addrspace2rw" ),
				self.GetClientNumber( "addrspace3rw" ),
				self.GetClientNumber( "addrspace4rw" ),
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		// function TOOL:RightClick( trace )
		TOOL.RightClickFn = ( self, trace ) =>
		{
			if ( trace.Entity is { } pl && pl.IsPlayer() ) return false; // if trace.Entity:IsPlayer() then return false end
			if ( WireToolSetup.IsClient ) return true; // if (CLIENT) then return true end

			var ply = self.Env;

			if ( trace.Entity is { IsValid: true } e && e.ClassName == "gmod_wire_addressbus" && ply.LookupDevice( e ) is WireEntDevice { Scripted: GmodWireAddressbus bus } )
			{
				// GAP: the entity's MemEnd / MemStart tables are read off the translated entity
				for ( int i = 0; i < 4; i++ )
				{
					ply.SetConVar( "wire_addressbus_addrspace" + (i + 1) + "sz", Lua.Num( bus.MemEnd[i] - bus.MemStart[i] + 1 ) );
					ply.SetConVar( "wire_addressbus_addrspace" + (i + 1) + "st", Lua.Num( bus.MemStart[i] ) );
				}
			}
			return true;
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
