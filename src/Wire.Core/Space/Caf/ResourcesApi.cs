using System.Collections;
using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;

namespace Wire.Space.Caf;

/// <summary>
/// lua/autorun/resources_api.lua (Spacebuild): the RESOURCES table and the Entity methods of the resources API.
/// The Lua file has several bugs (the globals toolname, category, amtTotal and RD are never defined); they are kept, each line that fails in the Lua throws
/// the error the Lua raises.
/// </summary>
public static class RESOURCES
{
	// RESOURCES = {}
	// RESOURCES.Tools is never set in the Lua (nil).
	public static Dictionary<string, object?>? Tools;

	//TODO: Complete Documentation
	//TODO: For Developers: You need to fill this file out with your custom RD replacement/whatever.

	// if (SERVER) then AddCSLuaFile("autorun/resources_api.lua") end

	/// <summary>The global RD of the Lua (only the client file of base_sb_environment sets it): the server side reads nil.</summary>
	static RD RDGlobal()
	{
		if ( !GmodWorld.Current.Wire.Globals.TryGetValue( "RD", out var rd ) || rd is not RD r ) throw new InvalidOperationException( "attempt to index global 'RD' (a nil value)" );
		return r;
	}

	// the RD of the Lua has no Consume and no RegisterDevice (only RD.Link, RD.GetUnitCapacity ... exist)
	static InvalidOperationException NilField( string name ) => new( "attempt to call field '" + name + "' (a nil value)" );

	//Credit really should goto Maddog. I just rewrote these slighty
	///Note: limit may be a function, value, or nil. So within tool make sure to check against function if type(limit)=="function"
	//Optional: categories
	public static void ToolRegister( object? name, object? description, object? limit )
	{
		// self.Tools[toolname] = self.Tools[toolname] or {}  (toolname is a global that is never set: nil)
		if ( Tools == null ) throw new InvalidOperationException( "attempt to index field 'Tools' (a nil value)" );
		throw new InvalidOperationException( "table index is nil" );
		// self.Tools[toolname].limit = limit or 30
		// self.Tools[toolname].description = description or ""
	}

	///adds a category row to the tool
	public static void ToolRegisterCategory( string? toolname, string? categoryname, object? categorydescription, object? limit )
	{
		if ( Tools == null ) throw new InvalidOperationException( "attempt to index field 'Tools' (a nil value)" );
		if ( toolname == null ) throw new InvalidOperationException( "table index is nil" );
		Tools[toolname] = Tools.GetValueOrDefault( toolname ) ?? new Dictionary<string, object?>();
		var tool = (Dictionary<string, object?>)Tools[toolname]!;
		tool["categories"] = tool.GetValueOrDefault( "categories" ) ?? new Dictionary<string, object?>();
		if ( categoryname == null ) throw new InvalidOperationException( "table index is nil" );
		((Dictionary<string, object?>)tool["categories"]!)[categoryname] = new Dictionary<string, object?>
		{
			["description"] = categorydescription,
			["limit"] = limit,
		};
	}

	///This function will make it so custom devices could be added to your tool system.
	//This call would be placed in the entities shared.lua file
	//example: RESOURCES:ToolRegisterDevice("Life Support", "Storage Devices", "Air Tank", "air_tank", "models/props_c17/canister01a.mdl")
	//makefunc is for backwards compatibility. This really should just but in the ENT:Initalize function
	//@params toolname The name of the Tools EG: 'Cdsweapons'
	//@params categoryname The Name of the category
	//@params name The print name of the entity to be added
	//@params class No idea
	//@params model The model
	//@params makefunc Backwards Compatibilty really
	public static void ToolRegisterDevice( string? toolname, string? categoryname, object? name, string? @class, string? model, CafMakeFunc? makefunc )
	{
		if ( name is IDictionary || name is IList )
		{
			foreach ( var v in table.Values( name ) )
			{
				var d = (Dictionary<string, object?>)v!;
				// CAF_AddStoolItem(toolname, categoryname, v.name, v.class, v.model, v.makefunc)
				// GAP: the Lua passes v.model as the makefunc argument of CAF_AddStoolItem (a string where a function is expected); the shim takes a function, so nothing is passed.
				CafTools.CAF_AddStoolItem( toolname, categoryname, (string?)d.GetValueOrDefault( "name" ), (string?)d.GetValueOrDefault( "class" ), null );
			}
			return;
		}

		if ( Tools == null ) throw new InvalidOperationException( "attempt to index field 'Tools' (a nil value)" );
		if ( toolname == null ) throw new InvalidOperationException( "table index is nil" );
		Tools[toolname] = Tools.GetValueOrDefault( toolname ) ?? new Dictionary<string, object?>();
		var tool = (Dictionary<string, object?>)Tools[toolname]!;
		tool["categories"] = tool.GetValueOrDefault( "categories" ) ?? new Dictionary<string, object?>();
		var cats = (Dictionary<string, object?>)tool["categories"]!;
		if ( categoryname == null ) throw new InvalidOperationException( "table index is nil" );
		cats[categoryname] = cats.GetValueOrDefault( categoryname ) ?? new Dictionary<string, object?>();
		var cat = (Dictionary<string, object?>)cats[categoryname]!;
		cat["devices"] = cat.GetValueOrDefault( "devices" ) ?? new Dictionary<string, object?>();
		if ( name is not string sname ) throw new InvalidOperationException( "table index is nil" );
		((Dictionary<string, object?>)cat["devices"]!)[sname] = new Dictionary<string, object?>
		{
			["class"] = @class,
			["model"] = model,
			["makefunc"] = makefunc,
		};

		// CAF_AddStoolItem( category, name, model, class, makefunc ): `category` is a global that is never set (nil)
		CafTools.CAF_AddStoolItem( null, sname, model, @class, makefunc );
	}

	public static void Link( Entity? ent, object? ent1 )
	{
		// RD.Link(ent,ent1)
		var rd = RDGlobal();
		rd.Link( ent!, ent1 is double n ? (int)n : throw new InvalidOperationException( "bad argument #2 to 'Link' (number expected)" ) );
	}

	//Start of Entity: Functions
	// local meta = FindMetaTable("Entity"): the methods are the extension methods below (Entity.Register ... ).

	public static void Register( Entity self, object? typeEnt )
	{
		if ( typeEnt is string s )
		{
			if ( s == "NonStorage" )
				RDGlobal().RegisterNonStorageDevice( self );
			else
			{
				RDGlobal();
				throw NilField( "RegisterDevice" );
			}
		}
	}

	/// Used to Consume Resources.
	// Call it with ENT:ResConsume()
	//@param res The String or table of the resource(s) you want to consume
	//@param amt The amount you want to consume. Can be negative or positive.
	//@returns Amount Consumed.. If it is coded by Developers to.
	public static object? ResConsume( Entity self, object? res, double? amt )
	{
		if ( res is IDictionary || res is IList )
		{
			foreach ( var v in table.Values( res ) )
			{
				// local amtTotal = amtTotal + RD.Consume(self,v,amt)
				RDGlobal();
				throw NilField( "Consume" );
			}
		}
		else if ( res is string )
		{
			RDGlobal();
			throw NilField( "Consume" );
		}
		return null;
	}

	/// Supplies the Resource to the connected network.
	// Call it with ENT:ResourcesSupply()
	//@param res The string or table of the resource(s) you want to supply to the connected network.
	//@param amt The amount you want to supply
	//@returns Amount that could not be supplied.
	public static object? ResourcesSupply( Entity self, object? res, double? amt )
	{
		if ( res is IDictionary || res is IList )
		{
			foreach ( var v in table.Values( res ) )
			{
				// local amtTotal = amtTotal + RD.SupplyResource(self,v,amt): the global amtTotal is nil
				RDGlobal().SupplyResource( self, (string?)v, amt );
				throw new InvalidOperationException( "attempt to perform arithmetic on global 'amtTotal' (a nil value)" );
			}
			return null; // return amtTotal (the global, nil)
		}
		else if ( res is string s )
		{
			return RDGlobal().SupplyResource( self, s, amt );
		}
		return null;
	}

	/// Get's the network capacity of the entity.
	//@returns The Capcity of the network attached to the entity. This is the maximum amount of res it can have.
	//@param res The resource you want it to return the capacity of.
	public static void ResourcesGetCapacity( Entity self, string? res )
	{
		RDGlobal().GetNetworkCapacity( self, res ); // (no return in the Lua)
	}

	/// Set's the Capacity of the entity.
	//@param amt The capacity you want to set
	//@param res The resource (string or table) you want to set the capacity (amt) of
	//@param def The default amount you want the entity to contain.
	public static void ResourcesSetDeviceCapacity( Entity self, object? res, double? amt, double? def )
	{
		if ( res is IDictionary || res is IList )
		{
			foreach ( var v in table.Values( res ) )
				RDGlobal().AddResource( self, (string?)v, amt, def );
		}
		else if ( res is string s )
		{
			RDGlobal().AddResource( self, s, amt, def );
		}
	}

	/// Get's the amount of the entity.
	//@returns The amount contained
	//@params res The resource you want the amount of. (String or Table)
	public static object? ResourcesGetAmount( Entity self, object? res )
	{
		if ( res is IDictionary || res is IList )
		{
			// resources = {}  (a global)
			var resources = new Dictionary<string, object?>();
			GmodWorld.Current.Wire.Globals["resources"] = resources;
			foreach ( var v in table.Values( res ) )
				resources[(string)v!] = RDGlobal().GetResourceAmount( self, (string?)v );
			return resources;
		}
		else
		{
			return RDGlobal().GetResourceAmount( self, res as string );
		}
	}

	/// Get's how much of the resource is contained in the netowrk attached to this entity.
	//@returns The amount stored in the device's network
	//@params res The resource you want to return the amount of. (String or Table)
	public static object? ResourceGetDeviceCapaciy( Entity self, object? res )
	{
		if ( res is IDictionary || res is IList )
		{
			var resources = new Dictionary<string, object?>();
			GmodWorld.Current.Wire.Globals["resources"] = resources;
			foreach ( var v in table.Values( res ) )
				resources[(string)v!] = RDGlobal().GetUnitCapacity( self, (string?)v );
			return resources;
		}
		else
		{
			return RDGlobal().GetUnitCapacity( self, res as string );
		}
	}

	/// Custom Link. Not needed for RD3 or RD2
	public static void ResourcesLink( Entity? ent, Entity? ent1 )
	{
	}

	// No idea how this works.
	public static void ResourcesGetConnected( Entity self )
	{
		var ent = self;
	}

	public static void ResourcesApplyDupeInfo( Entity self, Entity? ply, Entity entity, Dictionary<int, Entity> CreatedEntities )
	{
		RDGlobal().ApplyDupeInfo( self, CreatedEntities );
	}

	public static void ResourceBuildDupeInfo( Entity self )
	{
		RDGlobal().BuildDupeInfo( self );
	}
}

/// <summary>The Entity metatable methods of resources_api.lua (<c>function meta:Register(typeEnt)</c> and so on).</summary>
public static class ResourcesApiEntity
{
	// CLIENT: function meta:ResourcesDraw(ent) end
	public static void ResourcesDraw( this Entity self, Entity? ent ) { }

	// SERVER:
	public static void Register( this Entity self, object? typeEnt ) => RESOURCES.Register( self, typeEnt );
	public static object? ResConsume( this Entity self, object? res, double? amt ) => RESOURCES.ResConsume( self, res, amt );
	public static object? ResourcesSupply( this Entity self, object? res, double? amt ) => RESOURCES.ResourcesSupply( self, res, amt );
	public static void ResourcesGetCapacity( this Entity self, string? res ) => RESOURCES.ResourcesGetCapacity( self, res );
	public static void ResourcesSetDeviceCapacity( this Entity self, object? res, double? amt, double? def ) => RESOURCES.ResourcesSetDeviceCapacity( self, res, amt, def );
	public static object? ResourcesGetAmount( this Entity self, object? res ) => RESOURCES.ResourcesGetAmount( self, res );
	public static object? ResourceGetDeviceCapaciy( this Entity self, object? res ) => RESOURCES.ResourceGetDeviceCapaciy( self, res );
	public static void ResourcesGetConnected( this Entity self ) => RESOURCES.ResourcesGetConnected( self );
	public static void ResourcesApplyDupeInfo( this Entity self, Entity? ply, Entity entity, Dictionary<int, Entity> CreatedEntities ) => RESOURCES.ResourcesApplyDupeInfo( self, ply, entity, CreatedEntities );
	public static void ResourceBuildDupeInfo( this Entity self ) => RESOURCES.ResourceBuildDupeInfo( self );
}
