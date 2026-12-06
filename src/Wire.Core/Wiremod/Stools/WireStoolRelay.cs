using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/relay.lua, whole, in the order of the Lua file.

public static class WireStoolRelay
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output/Data Transfer" );
		var TOOL = WireToolSetup.open( "relay", "Relay", "gmod_wire_relay", null, "Relays" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_relay.name", "Relay" );
			language.Add( "Tool.wire_relay.desc", "Spawns a multi pole, multi throw relay switch." );
			language.Add( "WireRelayTool_keygroup1", "Input 1 Key:" );
			language.Add( "WireRelayTool_keygroup2", "Input 2 Key:" );
			language.Add( "WireRelayTool_keygroup3", "Input 3 Key:" );
			language.Add( "WireRelayTool_keygroup4", "Input 4 Key:" );
			language.Add( "WireRelayTool_keygroup5", "Input 5 Key:" );
			language.Add( "WireRelayTool_keygroupoff", "Open (off) Key:" );
			language.Add( "WireRelayTool_nokey", "No Key switching" );
			language.Add( "WireRelayTool_toggle", "Toggle" );
			language.Add( "WireRelayTool_normclose", "Normaly:" );
			language.Add( "WireRelayTool_poles", "Number of poles:" );
			language.Add( "WireRelayTool_throws", "Number of throws:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/transmit.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl = new()
		{
			["keygroupoff"] = "0",
			["keygroup1"] = "1",
			["keygroup2"] = "2",
			["keygroup3"] = "3",
			["keygroup4"] = "4",
			["keygroup5"] = "5",
			["nokey"] = "0",
			["toggle"] = "1",
			["normclose"] = "0",
			["poles"] = "1",
			["throws"] = "2",
			["model"] = "models/kobilica/relay.mdl",
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_relay"] = new[] { "keygroup1#n", "keygroup2#n", "keygroup3#n", "keygroup4#n", "keygroup5#n", "keygroupoff#n", "toggle#n", "normclose#n", "poles#n", "throws#n", "nokey#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "keygroup1" ),
				self.GetClientNumber( "keygroup2" ),
				self.GetClientNumber( "keygroup3" ),
				self.GetClientNumber( "keygroup4" ),
				self.GetClientNumber( "keygroup5" ),
				self.GetClientNumber( "keygroupoff" ),
				self.GetClientNumber( "toggle" ) != 0,
				self.GetClientNumber( "normclose" ),
				self.GetClientNumber( "poles" ),
				self.GetClientNumber( "throws" ),
				self.GetClientNumber( "nokey" ) != 0,
			};
		}

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
