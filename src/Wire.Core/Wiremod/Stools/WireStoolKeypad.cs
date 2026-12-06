using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/keypad.lua, whole, in the order of the Lua file.

public static class WireStoolKeypad
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output" );
		var TOOL = WireToolSetup.open( "keypad", "Keypad", "gmod_wire_keypad", null, "Keypads" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool." + TOOL.Mode + ".name", TOOL.Name + " Tool (Wire)" );
			language.Add( "tool." + TOOL.Mode + ".desc", "Spawns a " + TOOL.Name );
			language.Add( "tool." + TOOL.Mode + ".password", "Password: " );
			language.Add( "tool." + TOOL.Mode + ".secure", "Display Asterisks: " );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/key.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_keypad"] = new[] { "Password", "Secure#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				util.CRC(self.GetClientInfo( "password" )),
				self.GetClientNumber( "secure" ) != 0,
			};

			// function TOOL:CheckPassword()
			bool CheckPassword( WireToolObj self )
			{
				var password = Lua.Num( self.GetClientNumber( "password" ) ); // a number: "" is 0, string.find(password, "0") sees its text
				if ( password.Contains( '0' ) )
				{
					self.Env.Notify( "Password can only contain numbers 1-9", 1, 5 ); // WireLib.AddNotify(self:GetOwner(), ..., NOTIFY_ERROR, 5, NOTIFYSOUND_DRIP3)
					return false;
				}
				else if ( password.Length > 4 )
				{
					self.Env.Notify( "Password cannot be over 4 characters", 1, 5 );
					return false;
				}
				return true;
			}

			// function TOOL:MakeEnt( ply, model, Ang, trace )
			TOOL.MakeEntFn = ( self, model, Ang, trace ) => CheckPassword( self ) ? self.BaseMakeEnt( model, Ang, trace ) : null; // `false and ...` is false: no entity

			// function TOOL:LeftClick_Update( trace )
			TOOL.LeftClick_UpdateFn = ( self, trace ) =>
			{
				if ( CheckPassword( self ) ) self.CallLeftClick_Update( trace ); // trace.Entity:Setup(self:GetConVars())
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_lab/keypad.mdl",
			["password"] = "",
			["secure"] = "0",
			["createflat"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
