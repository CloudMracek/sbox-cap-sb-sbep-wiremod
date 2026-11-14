using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>
/// lua/caf/core/server/module_loader.lua: loads the CAF helper modules and adds methods to the Entity metatable (`local meta = FindMetaTable("Entity")`;
/// the methods are C# extension methods of Entity under their Lua names).
/// </summary>
public static class ModuleLoader
{
	/// <summary>include("caf/core/server/module_loader.lua").</summary>
	public static void Include( CAF2 caf )
	{
		// AddCSLuaFile("includes/modules/ArrayList.lua")
		// AddCSLuaFile("includes/modules/HashMap.lua")
		// AddCSLuaFile("includes/modules/caf_util.lua")
		// AddCSLuaFile("includes/modules/Json.lua")
		// AddCSLuaFile("includes/modules/cache.lua")

		// require("ArrayList") ... : the modules are the static classes ArrayList, HashMap, caf_util, Json, CustomAttack, CustomArmor and cache
		// (Space/Caf), there is nothing to load.

		/*
		local c = cache.create(20, 1) --20 items max, 1 second ttl

		local item = 0;

		timer.Create( "test_timer", 0.5, 3, function()
			local e = item
			for i = e + 1, e + 11, 1 do
				item = i
				--print("adding", i)
				c:add(i, i)
			end
			PrintTable(c:getList());
		end )
		*/

		// local meta = FindMetaTable("Entity")

		/*meta.caf = {}
		meta.caf.custom = {}
		meta.caf.custom.canreceivedamage = true
		meta.caf.custom.canreceiveheatdamage = true*/

		// Module Testing (the ArrayList and Json tests of the Lua are commented out there as well)
	}

	/// <summary>self.caf.custom of an entity ("attempt to index field 'caf' (a nil value)" when the entity has none).</summary>
	static Dictionary<string, object?> CafCustom( Entity self )
	{
		if ( self["caf"] is not Dictionary<string, object?> caf ) throw new InvalidOperationException( "attempt to index field 'caf' (a nil value)" );
		if ( !caf.TryGetValue( "custom", out var custom ) || custom is not Dictionary<string, object?> c ) throw new InvalidOperationException( "attempt to index field 'custom' (a nil value)" );
		return c;
	}

	public static object? getCustomArmor( this Entity self )
	{
		return CafCustom( self ).TryGetValue( "armor", out var a ) ? a : null;
	}

	public static void setCustomArmor( this Entity self, object? armor )
	{
		CafCustom( self )["armor"] = armor;
	}

	public static double WaterLevel2( this Entity self )
	{
		var waterlevel = self.WaterLevel();
		if ( self.GetPhysicsObject()?.IsValid() == true && self.GetPhysicsObject()!.IsMoveable() )
		{
			//Msg("Normal WaterLEvel\n")
			return waterlevel; //this doesn't look like it works when ent is welded to world, or not moveable
		}
		else
		{
			//Msg("Special WaterLEvel\n") --Broken in Gmod SVN!!!
			if ( waterlevel != 0 )
			{
				return waterlevel;
			}
			var trace = new Trace();
			trace.start = self.GetPos();
			trace.endpos = self.GetPos();
			trace.filter = new List<Entity> { self };
			trace.mask = 16432; // MASK_WATER
			var tr = util.TraceLine( trace );
			if ( tr.Hit )
			{
				return 3;
			}
		}
		return 0;
	}
}
