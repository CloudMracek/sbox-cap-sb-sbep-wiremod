using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/rom.lua, whole, in the order of the Lua file.

public static class WireStoolRom
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Advanced" );
		var TOOL = WireToolSetup.open( "rom", "Memory - ROM", "gmod_wire_dhdd", null, "Memory ROMs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_rom.name", "ROM Tool (Wire)" );
			language.Add( "Tool.wire_rom.desc", "Spawns a ROM chip" );

			language.Add( "Tool.wire_rom.note", "ROM size will depend on written data.\nThe maximum size is 256 KB." );

			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_gate.mdl";

			// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

			WireToolSetup.setToolMenuIcon( "icon16/database.png" );
		}
		TOOL.MaxLimitNameField = "wire_dhdds";

		if ( !WireToolSetup.IsClient )
		{
			// function TOOL:MakeEnt( ply, model, Ang, trace )
			TOOL.MakeEntFn = ( self, model, Ang, trace ) =>
			{
				var rom = self.Env.MakeWireEnt( "gmod_wire_dhdd", trace.HitPos, Ang, model, self.GetConVars() );
				if ( rom is { IsValid: true } && self.Env.DeviceOf( rom ) is WireEntDevice { Scripted: GmodWireDhdd d } )
				{
					d.ROM = true; // rom.ROM = true
					d.SetOverlayText( "ROM" );
				}
				return rom;
			};
		}

		return WireToolSetup.close();
	}
}
