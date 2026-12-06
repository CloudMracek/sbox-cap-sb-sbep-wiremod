using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/spawner.lua, whole, in the order of the Lua file.

public static class WireStoolSpawner
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics" );
		var TOOL = WireToolSetup.open( "spawner", "Prop Spawner", "gmod_wire_spawner", null, "Prop Spawners" );

		TOOL.ClientConVarTbl = new()
		{
			["delay"] = "0",
			["undo_delay"] = "0",
			["spawn_effect"] = "0",
		};

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_spawner.name", "Prop Spawner (Wire)" );
			language.Add( "Tool.wire_spawner.desc", "Spawns a prop at a pre-defined location" );
			TOOL.Information = new() { ( "left", 0, "Click a prop to turn it into a " + TOOL.Name ) };
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		// function TOOL:LeftClick(trace)
		TOOL.LeftClickFn = ( self, trace ) =>
		{
			var ent = trace.Entity;
			if ( ent is not { IsValid: true } ) return false;
			if ( ent.ClassName != "prop_physics" && ent.ClassName != "gmod_wire_spawner" ) return false;
			if ( WireToolSetup.IsClient ) return true;

			var env = self.Env;
			var pl = self.GetOwner();
			var delay = self.GetClientNumber( "delay" );
			var undo_delay = self.GetClientNumber( "undo_delay" );
			var spawn_effect = self.GetClientNumber( "spawn_effect" );
			// In multiplayer we clamp the delay to help prevent people being idiots
			if ( !env.World.GameOrEmpty.SinglePlayer() && delay < 0.1 )
			{
				delay = 0.1;
			}
			if ( ent.ClassName == "gmod_wire_spawner" )
			{
				env.Setup( ent, new Dictionary<string, object> { ["delay"] = delay, ["undo_delay"] = undo_delay, ["spawn_effect"] = spawn_effect } ); // ent:Setup(delay, undo_delay, spawn_effect)
				return true;
			}

			if ( !env.CheckLimit( "wire_spawners" ) ) return false; // self:GetSWEP():CheckLimit("wire_spawners")

			var phys = ent.GetPhysicsObject();
			if ( phys is not { IsValid: true } ) return false;

			var model = ent.GetModel();
			var Pos = ent.GetPos();
			var Ang = ent.GetAngles();
			var mat = ent.GetMaterial();
			var c = ent.GetColor();
			var skin = ent.GetSkin();

			var preserveMotion = phys.IsMotionEnabled();

			// WireLib.MakeWireEnt(pl, {Class = self.WireClass, Pos=Pos, Angle=Ang, Model=model}, delay, undo_delay, spawn_effect, mat, c.r, c.g, c.b, c.a, skin)
			var wire_spawner = env.MakeWireEnt( self.WireClass!, Pos, Ang, model, new Dictionary<string, object>
			{
				["delay"] = delay, ["undo_delay"] = undo_delay, ["spawn_effect"] = spawn_effect, ["mat"] = mat,
				["r"] = c.R, ["g"] = c.G, ["b"] = c.B, ["a"] = c.A, ["skin"] = skin,
			} );
			if ( wire_spawner is not { IsValid: true } ) return false;

			var physObj = wire_spawner.GetPhysicsObject();
			if ( physObj is { IsValid: true } )
			{
				physObj.EnableMotion( preserveMotion );
			}

			ent.Remove();

			env.Undo( "gmod_wire_spawner", new List<object> { wire_spawner } ); // undo.Create / AddEntity / SetPlayer / Finish

			return true;
		};

		// function TOOL:Think() end -- Disable ghost
		TOOL.ThinkFn = self => { };

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
