using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using System.Linq;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/grav_plate.lua</summary>
public sealed class GravPlateTool : RdLinkTool
{
	public override string ToolName => "grav_plate";

	public GravPlateTool()
	{
		Category_ = "Life Support";
		Name = "#Gravity Plating";
		Command = null;
		ConfigName = "";
		SetTab();

		// Add Default Language translation (saves adding it to the txt files)
		if ( CLIENT )
		{
			LanguageAdd( "tool.grav_plate.name", "Gravity Plating" );
			LanguageAdd( "tool.grav_plate.desc", "Enables walking on a prop even in low-to-zero gravity." );
			LanguageAdd( "tool.grav_plate.0", "Left Click to attach Gravity Plating.  Right Click to take it off." );
		}
		// duplicator.RegisterEntityModifier( "gravplating", SaveGravPlating )
		duplicator.RegisterEntityModifier( "gravplating", ( ply, ent, data ) => SaveGravPlating( ply, ent, (Dictionary<string, object?>)data! ) );
	}

	void SaveGravPlating( Entity? Player, Entity Entity, Dictionary<string, object?> Data )
	{
		if ( !SERVER ) return;
		if ( Truthy( Data.GetValueOrDefault( "GravPlating" ) ) ) // 0 is truthy in Lua, so this branch always holds for the clicks
		{
			Entity["grav_plate"] = 1.0;
			if ( SERVER )
			{
				// Entity.EntityMods = Entity.EntityMods or {}; Entity.EntityMods.GravPlating = Data
				Entity.EntityMods["GravPlating"] = Data;
			}
		}
		else
		{
			Entity["grav_plate"] = null;
			if ( SERVER )
			{
				Entity.EntityMods.Remove( "GravPlating" );
			}
		}
		duplicator.StoreEntityModifier( Entity, "gravplating", Data );
		// GAP: the engine layer's duplicator keeps the modifiers of the game entity
		if ( Entity.Backing != null ) Env.StoreEntityModifier( Entity.Backing, "gravplating", Data.ToDictionary( kv => kv.Key, kv => kv.Value! ) );
	}

	static bool Bad( TraceResult trace )
		=> trace.Entity is not { IsValid: true } e || e.IsPlayer() || trace.HitWorld || e.IsWorld() /* the world entity is what trace.HitWorld stands for */ || e.IsNPC();

	public override bool LeftClick( TraceResult trace )
	{
		// if trace.Entity then (NULL is a table too: always true)
		if ( Bad( trace ) ) return false;
		if ( CLIENT ) return true;
		var gravplating = 1.0;
		SaveGravPlating( GetOwner(), E( trace.Entity ), new() { ["GravPlating"] = gravplating } );
		AddNotify( "Surface has received Gravity Plating." ); // self:GetOwner():SendLua( "GAMEMODE:AddNotify(...)" )
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		// if trace.Entity then (NULL is a table too: always true)
		if ( Bad( trace ) ) return false;
		if ( CLIENT ) return true;
		var gravplating = 0.0;
		SaveGravPlating( GetOwner(), E( trace.Entity ), new() { ["GravPlating"] = gravplating } );
		AddNotify( "Gravity Plating removed from surface." );
		return true;
	}

	public override void BuildCPanel( ToolPanel CPanel )
	{
		// HEADER
		CPanel.AddControl( "Header", new() { ["Text"] = "#tool.grav_plate.name", ["Description"] = "#tool.grav_plate.desc" } );
	}

	/// <summary>local function OverrideCanTool(pl, rt, toolmode): hook.Add( "CanTool", "grav_plate_CanTool", OverrideCanTool )</summary>
	public static object? OverrideCanTool( Entity pl, TraceRes rt, string toolmode )
	{
		// We don't want any addons denying use of this tool. Even when using
		// PropDefender, people should be able to use this tool on other people's
		// stuff.
		if ( toolmode == "grav_plate" )
		{
			return true;
		}
		return null;
	}
	/// <summary>hook.Add( "CanTool", "grav_plate_CanTool", OverrideCanTool ). GAP: the host's CanTool (IGameWorld.CanTool) does not call the shim hooks.</summary>
	public static void RegisterHooks() => hook.Add( "CanTool", "grav_plate_CanTool", a => OverrideCanTool( (Entity)a[0]!, (TraceRes)a[1]!, (string)a[2]! ) );
}
