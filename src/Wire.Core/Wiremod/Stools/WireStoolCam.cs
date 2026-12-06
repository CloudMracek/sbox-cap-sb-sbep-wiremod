using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/cam.lua, whole, in the order of the Lua file.

public static class WireStoolCam
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Vehicle Control", "Visuals" );
		var TOOL = WireToolSetup.open( "cam", "Cam Controller", "gmod_wire_cameracontroller", null, "Cam Controllers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_cam.name", "Cam Controller Tool (Wire)" );
			language.Add( "Tool.wire_cam.desc", "Spawns a constant Cam Controller prop for use with the wire system." );
			language.Add( "Tool.wire_cam.parentlocal", "Coordinates local to parent" );
			language.Add( "Tool.wire_cam.freemove", "Free movement" );
			language.Add( "Tool.wire_cam.automove", "Client side movement" );
			language.Add( "Tool.wire_cam.localmove", "Localized movement" );
			language.Add( "Tool.wire_cam.allowzoom", "Client side zooming" );
			language.Add( "Tool.wire_cam.autounclip", "Auto un-clip" );
			language.Add( "Tool.wire_cam.autounclip_ignorewater", "Auto un-clip ignores water" );
			language.Add( "Tool.wire_cam.drawplayer", "Draw player" );
			language.Add( "Tool.wire_cam.drawparent", "Draw parent" );
			language.Add( "Tool.wire_cam.smooth_amount", "Smooth speed (default: 18)" );

			WireToolSetup.setToolMenuIcon( "icon16/camera.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_cameracontroller"] = new[] { "ParentLocal#n", "AutoMove#n", "FreeMove#n", "LocalMove#n", "AllowZoom#n", "AutoUnclip#n", "DrawPlayer#n", "AutoUnclip_IgnoreWater#n", "DrawParent#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "parentlocal" ),
				self.GetClientNumber( "automove" ),
				self.GetClientNumber( "freemove" ),
				self.GetClientNumber( "localmove" ),
				self.GetClientNumber( "allowzoom" ),
				self.GetClientNumber( "autounclip" ),
				self.GetClientNumber( "drawplayer" ),
				self.GetClientNumber( "autounclip_ignorewater" ),
				self.GetClientNumber( "drawparent" ),
			};
		}

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_siren.mdl";
		TOOL.ClientConVarTbl["parentlocal"] = "0";
		TOOL.ClientConVarTbl["automove"] = "0";
		TOOL.ClientConVarTbl["freemove"] = "0";
		TOOL.ClientConVarTbl["localmove"] = "0";
		TOOL.ClientConVarTbl["allowzoom"] = "0";
		TOOL.ClientConVarTbl["autounclip"] = "0";
		TOOL.ClientConVarTbl["autounclip_ignorewater"] = "0";
		TOOL.ClientConVarTbl["drawplayer"] = "1";
		TOOL.ClientConVarTbl["drawparent"] = "1";
		TOOL.ClientConVarTbl["smooth_amount"] = "18";

		WireToolSetup.SetupLinking( false, "pod" );

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
