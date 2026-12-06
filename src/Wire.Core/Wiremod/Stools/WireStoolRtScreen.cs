using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/rt_screen.lua, whole, in the order of the Lua file.

public static class WireStoolRtScreen
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals" );
		var TOOL = WireToolSetup.open( "rt_screen", "RT Screen", "gmod_wire_rt_screen", null, "RT Screens" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_rt_screen.name", "Render-Target Screen" );
			language.Add( "tool.wire_rt_screen.desc", "Places Render Target screens" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			language.Add( "tool.wire_rt_screen.settings.hint_serverside", "Following settings are server-side, they are stored during duplication and changes to them are visible to all clients" );
			language.Add( "tool.wire_rt_screen.settings.screenmaterial", "Screen effect" );
			language.Add( "tool.wire_rt_screen.settings.hint_clientside", "Following settings are client-side, they are player-specific, not stored via duplication and not visible by other players" );
			language.Add( "tool.wire_rt_screen.settings.cl_renderdistance", "Render range" );

			WireToolSetup.setToolMenuIcon( "icon16/camera.png" );
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/kobilica/wiremonitorbig.mdl",
			["screenmaterial"] = "normal",
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_rt_screen"] = new[] { "ScreenMaterial" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientInfo( "screenmaterial" ),
			};
		}

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
