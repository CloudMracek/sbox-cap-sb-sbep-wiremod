using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/soundemitter.lua, whole, in the order of the Lua file.

public static class WireStoolSoundemitter
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Other/Sound" );
		var TOOL = WireToolSetup.open( "soundemitter", "Sound Emitter", "gmod_wire_soundemitter", null, "Sound Emitters" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_soundemitter.name", "Sound Emitter Tool (Wire)" );
			language.Add( "tool.wire_soundemitter.desc", "Spawns a sound emitter for use with the wire system." );
			language.Add( "WireEmitterTool_sound", "Sound:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ), ( "right", 0, "Open Sound Browser" ) };

			WireToolSetup.setToolMenuIcon( "bull/various/subwoofer" );
		}
		WireToolSetup.BaseLang();

		WireToolSetup.SetupMax( 10 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_soundemitter"] = new[] { "sound" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientInfo( "sound" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/cheeze/wires/speaker.mdl",
			["sound"] = "synth/square.wav",
		};

		// function TOOL:RightClick( trace )
		TOOL.RightClickFn = ( self, trace ) =>
		{
			if ( !WireToolSetup.IsClient ) { /* and not game.SinglePlayer(): the host is not singleplayer */ return false; }
			// GAP: RunConsoleCommand("wire_sound_browser_open", self:GetClientInfo("sound"), "1") opens the client's sound browser; the client side has no host here

			return false;
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
