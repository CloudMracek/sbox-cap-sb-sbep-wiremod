using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/holoemitter.lua, whole, in the order of the Lua file.

public static class WireStoolHoloemitter
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Holographic" );
		var TOOL = WireToolSetup.open( "holoemitter", "HoloEmitter", "gmod_wire_holoemitter", null, "HoloEmitters" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_holoemitter.name", "Holographic Emitter Tool (Wire)" );
			language.Add( "tool.wire_holoemitter.desc", "The emitter required for holographic projections" );
			language.Add( "Tool.wire_holoemitter.fadetime", "Max fade time" );
			language.Add( "Tool.wire_holoemitter.fadetime.description", "Client side max fade time. Set to 0 to never fade (WARNING: May cause FPS issues if set to 0 or too high)." );
			language.Add( "Tool.wire_holoemitter.keeplatestdot", "Keep latest dot indefinitely (prevent fading)." );
			TOOL.Information = new() { ( "left_0", 0, "Create emitter" ), ( "right_0", 0, "Link emitter to any entity (makes it draw local to that entity instead)" ), ( "right_1", 1, "Link to entity (click the same holoemitter again to unlink it)" ), ( "reload", 1, "Cancel linking" ) };

			WireToolSetup.setToolMenuIcon( "icon16/wand.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_range.mdl",
		};

		IGameEntity? Target = null; // self.Target
		// function TOOL:RightClick( trace )
		TOOL.RightClickFn = ( self, trace ) =>
		{
			if ( WireToolSetup.IsClient ) return true;

			var ent = trace.Entity;
			if ( self.GetStage() == 0 )
			{
				if ( ent != null && ent.ClassName == "gmod_wire_holoemitter" )
				{
					Target = ent;
					self.SetStage( 1 );
				}
				else
				{
					self.GetOwner().ChatPrint( "That's not a holoemitter." );
					return false;
				}
			}
			else
			{
				self.SetStage( 0 );

				if ( Target is { IsValid: true } target )
				{
					var dev = self.Env.LookupDevice( target ) as WireHoloEmitter; // self.Target:UnLink() / :Link(ent) on the typed device
					if ( ent == null || ReferenceEquals( target, ent ) || target.EntIndex == ent.EntIndex || ent.IsWorld() )
					{
						self.GetOwner().ChatPrint( "Holoemitter unlinked." );
						dev?.UnLink();
						return true;
					}

					dev?.Link( ent );
					self.GetOwner().ChatPrint( "Holoemitter linked to entity (" + ent + ")" );
				}
			}

			return true;
		};

		// function TOOL:Reload()
		TOOL.ReloadFn = ( self, trace ) =>
		{
			if ( self.GetStage() == 1 )
			{
				self.SetStage( 0 );
				// self.Linked = nil
				return false;
			}
			return false; // (no return value)
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
