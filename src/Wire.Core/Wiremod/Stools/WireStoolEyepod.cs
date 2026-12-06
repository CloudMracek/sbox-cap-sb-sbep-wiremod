using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/eyepod.lua, whole, in the order of the Lua file.

public static class WireStoolEyepod
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Vehicle Control" );
		var TOOL = WireToolSetup.open( "eyepod", "Eye Pod", "gmod_wire_eyepod", null, "Eye Pods" );

		if ( WireToolSetup.IsClient )
		{
			// tool hud lang
			language.Add( "Tool.wire_eyepod.name", "Eye Pod Tool (Wire)" );
			language.Add( "Tool.wire_eyepod.desc", "Spawns an Eye Pod Mouse Controller." );

			// panel control lang
			language.Add( "WireEyePod_DefaultToZero", "Default Outputs To Zero When Inactive" );
			language.Add( "WireEyePod_CumulativeOutput", "Output Cumulative Mouse Position" );

			WireToolSetup.setToolMenuIcon( "icon16/eye.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 15 );

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_siren.mdl";
		TOOL.ClientConVarTbl["DefaultToZero"] = "1";
		TOOL.ClientConVarTbl["CumulativeOutput"] = "0";
		TOOL.ClientConVarTbl["XMin"] = "0";
		TOOL.ClientConVarTbl["XMax"] = "0";
		TOOL.ClientConVarTbl["YMin"] = "0";
		TOOL.ClientConVarTbl["YMax"] = "0";

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_eyepod"] = new[] { "DefaultToZero#n", "ShowRateOfChange#n", "ClampXMin#n", "ClampXMax#n", "ClampYMin#n", "ClampYMax#n", "ClampX#n", "ClampY#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			// function TOOL:GetConVars()
			TOOL.GetConVarsFn = self =>
			{
				var DefaultToZero = self.GetClientNumber( "DefaultToZero" );
				var CumulativeOutput = self.GetClientNumber( "CumulativeOutput" );
				double ShowRateOfChange = (CumulativeOutput != 0) ? 0 : 1;
				//set the default to zero to one if you are showing the mouse position instead
				if ( ShowRateOfChange == 1 ) DefaultToZero = 1;

				var ClampXMin = self.GetClientNumber( "XMin" );
				var ClampXMax = self.GetClientNumber( "XMax" );
				var ClampYMin = self.GetClientNumber( "YMin" );
				var ClampYMax = self.GetClientNumber( "YMax" );
				double ClampX = 0;
				double ClampY = 0;
				//test clamp
				if ( (ClampXMin != 0 || ClampXMax != 0) && (ClampYMin != 0 || ClampYMax != 0) &&
					ClampXMin != ClampXMax && ClampYMin != ClampYMax &&
					ClampXMin < ClampXMax && ClampYMin < ClampYMax )
				{
					ClampX = 1;
					ClampY = 1;
				}
				else if ( (ClampXMin == 0 && ClampXMax == 0) || (ClampYMin == 0 || ClampYMax == 0) )
				{
					if ( ClampXMin == 0 && ClampXMax == 0 && (ClampYMin != 0 || ClampYMax != 0) )
					{
						ClampX = 0;
						ClampY = 1;
					}
					else if ( ClampYMin == 0 && ClampYMax == 0 && (ClampXMin != 0 || ClampXMax != 0) )
					{
						ClampX = 1;
						ClampY = 0;
					}
					else
					{
						ClampX = 0;
						ClampY = 0;
					}
				}
				else
				{
					self.Env.Notify( "Invalid Clamping of Wire EyePod Values!", 1, 5 ); // WireLib.AddNotify(self:GetOwner(), ..., NOTIFY_ERROR, 5, NOTIFYSOUND_DRIP1)
					return new object?[] { 1, 0, 0, 0, 0, 0, 0, 0 };
				}
				return new object?[] { DefaultToZero, ShowRateOfChange, ClampXMin, ClampXMax, ClampYMin, ClampYMax, ClampX, ClampY };
			};
		}

		WireToolSetup.SetupLinking( true, "eyepod" );

		// TOOL Menu ---------------------------------------------------
		// TODO:  Figure out a way for dynamic panels to work with check boxes (check boxes that use concommands instead of convars default to 1 allways)
		// check for client
		if ( WireToolSetup.IsClient )
		{

			// local function Wire_EyePod_Menu(panel) ... TOOL.BuildCPanel / RunConsoleCommand hooks: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

			// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		}

		return WireToolSetup.close();
	}
}
