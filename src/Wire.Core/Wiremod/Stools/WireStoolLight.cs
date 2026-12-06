using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/light.lua, whole, in the order of the Lua file.

public static class WireStoolLight
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Lights" );
		var TOOL = WireToolSetup.open( "light", "Light", "gmod_wire_light", null, "Lights" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_light.name", "Light Tool (Wire)" );
			language.Add( "tool.wire_light.desc", "Spawns a Light for use with the wire system." );
			language.Add( "WireLightTool_RopeLength", "Rope Length:" );
			language.Add( "WireLightTool_bright", "Glow brightness:" );
			language.Add( "WireLightTool_size", "Glow size:" );
			language.Add( "WireLightTool_spritesize", "Sprite size:" );
			language.Add( "WireLightTool_directional", "Directional Component" );
			language.Add( "WireLightTool_radiant", "Radiant Component" );
			language.Add( "WireLightTool_glow", "Glow Component" );
			language.Add( "WireLightTool_const", "Constraint:" );
			language.Add( "WireLightTool_color", "Initial Color:" );
			language.Add( "WireLightTool_starton", "Start on" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/lightbulb.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 8 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_light"] = new[] { "directional#n", "radiant#n", "glow#n", "brightness#n", "size#n", "R#n", "G#n", "B#n", "spritesize#n", "startOn#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "directional" ) != 0,
				self.GetClientNumber( "radiant" ) != 0,
				self.GetClientNumber( "glow" ) != 0,
				self.GetClientNumber( "brightness" ),
				self.GetClientNumber( "size" ),
				self.GetClientNumber( "r" ),
				self.GetClientNumber( "g" ),
				self.GetClientNumber( "b" ),
				self.GetClientNumber( "spritesize" ),
				self.GetClientNumber( "starton" ) != 0,
			};

			// function TOOL:LeftClick_PostMake( ent, ply, trace )
			TOOL.LeftClick_PostMakeFn = ( self, made, trace ) =>
			{
				var ply = self.Env;
				if ( made.IsTrue ) return true; // if ent == true then return true end
				if ( made.Entity is not { IsValid: true } ent ) return false; // if ent == nil or ent == false or not ent:IsValid() then return false end

				var @const = self.GetClientInfo( "const" );
				var undo = new List<object> { ent }; // undo.Create( self.WireClass ) / undo.AddEntity( ent )

				if ( @const == "weld" )
				{
					var weld = ply.Weld( ent, trace.Entity, (int)trace.PhysicsBone, false ); // WireLib.Weld( ent, trace.Entity, trace.PhysicsBone, true ): the Lua true is DOR; Env.Weld takes AllowWorldWeld, nil here
					if ( weld != null ) undo.Add( weld );
				}
				else if ( @const == "rope" )
				{
					var length = math.Clamp( self.GetClientNumber( "ropelength" ), 4, 1024 );
					var material = "cable/rope";

					var LPos1 = new Vec3( 0, 0, 0 );
					if ( ent.GetModel() == "models/maxofs2d/light_tubular.mdl" ) LPos1 = new Vec3( 0, 0, 5 );

					// GAP: constraint.Rope( ent, trace.Entity, 0, trace.PhysicsBone, LPos1, LPos2, 0, length, 0, 1.5, material, nil ), LPos2 from the physics object of the hit entity
					var r = GroupCRope.Make( ply, ent, trace, LPos1, length, material );

					ent.GetPhysicsObject()?.Wake();

					if ( r is { } rr )
					{
						if ( rr.Rope is { IsValid: true } rope ) undo.Add( rope );
						undo.Add( rr.Constraint );
					}
				}
				else // none
				{
					ent.GetPhysicsObject()?.EnableMotion( false ); // freeze
				}

				ply.Undo( self.WireClass!, undo ); // undo.SetPlayer( ply ) / undo.Finish()

				ply.AddCleanup( self.WireClass!, ent );

				return true;
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
			["directional"] = "0",
			["radiant"] = "0",
			["glow"] = "0",
			["ropelength"] = "64",
			["brightness"] = "2",
			["size"] = "256",
			["const"] = "weld",
			["r"] = "0",
			["g"] = "0",
			["b"] = "0",
			["spritesize"] = "128",
			["starton"] = "0",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
