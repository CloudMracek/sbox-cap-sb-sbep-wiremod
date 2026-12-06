using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/explosive.lua, whole, in the order of the Lua file.

public static class WireStoolExplosive
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics" );
		var TOOL = WireToolSetup.open( "explosive", "Explosive", "gmod_wire_explosive", null, "Explosives" );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_c17/oildrum001_explosive.mdl",
			["effect"] = "Explosion",
			["trigger"] = "1",
			["damage"] = "200",
			["radius"] = "300",
			["removeafter"] = "0",
			["affectother"] = "0",
			["notaffected"] = "0",
			["delaytime"] = "0",
			["delayreloadtime"] = "0",
			["maxhealth"] = "100",
			["bulletproof"] = "0",
			["explosionproof"] = "0",
			["explodeatzero"] = "1",
			["resetatexplode"] = "1",
			["fireeffect"] = "1",
			["coloreffect"] = "1",
			["invisibleatzero"] = "0",
		};
		TOOL.ReloadSetsModelField = true;

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_explosive.name", "Wired Explosives Tool" );
			language.Add( "Tool.wire_explosive.desc", "Creates a variety of different explosives for wire system." );
			language.Add( "Tool.wire_explosive.trigger", "Trigger value:" );
			language.Add( "Tool.wire_explosive.damage", "Damage:" );
			language.Add( "Tool.wire_explosive.radius", "Blast radius:" );
			language.Add( "Tool.wire_explosive.delaytime", "On fire time (delay after triggered before explosion):" );
			language.Add( "Tool.wire_explosive.delayreloadtime", "Delay after explosion before it can be triggered again:" );
			language.Add( "Tool.wire_explosive.removeafter", "Remove on explosion" );
			language.Add( "Tool.wire_explosive.affectother", "Damaged/moved by other wired explosives" );
			language.Add( "Tool.wire_explosive.notaffected", "Not moved by any phyiscal damage" );
			language.Add( "Tool.wire_explosive.maxhealth", "Max health:" );
			language.Add( "Tool.wire_explosive.bulletproof", "Bullet proof" );
			language.Add( "Tool.wire_explosive.explosionproof", "Explosion proof" );
			language.Add( "Tool.wire_explosive.explodeatzero", "Explode when health = zero" );
			language.Add( "Tool.wire_explosive.resetatexplode", "Reset health then" );
			language.Add( "Tool.wire_explosive.fireeffect", "Enable fire effect on triggered" );
			language.Add( "Tool.wire_explosive.coloreffect", "Enable color change effect on damage" );
			language.Add( "Tool.wire_explosive.invisibleatzero", "Become invisible when health reaches 0" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/bomb.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_explosive"] = new[] { "key#n", "damage#n", "delaytime#n", "removeafter#n", "radius#n", "affectother#n", "notaffected#n", "delayreloadtime#n", "maxhealth#n", "bulletproof#n", "explosionproof#n", "fallproof#n", "explodeatzero#n", "resetatexplode#n", "fireeffect#n", "coloreffect#n", "invisibleatzero#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "trigger" ),
				self.GetClientNumber( "damage" ),
				self.GetClientNumber( "delaytime" ),
				self.GetClientNumber( "removeafter" )!=0,
				self.GetClientNumber( "radius" ),
				self.GetClientNumber( "affectother" )!=0,
				self.GetClientNumber( "notaffected" )!=0,
				self.GetClientNumber( "delayreloadtime" ),
				self.GetClientNumber( "maxhealth" ),
				self.GetClientNumber( "bulletproof" )!=0,
				self.GetClientNumber( "explosionproof" )!=0,
				self.GetClientNumber( "fallproof" )!=0,
				self.GetClientNumber( "explodeatzero" )!=0,
				self.GetClientNumber( "resetatexplode" )!=0,
				self.GetClientNumber( "fireeffect" )!=0,
				self.GetClientNumber( "coloreffect" )!=0,
				self.GetClientNumber( "invisibleatzero" )!=0,
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
