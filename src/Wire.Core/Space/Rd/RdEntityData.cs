using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space;

//=============================================================================//
// 			Addon: CAF
// 			Author: SnakeSVx
//			Version: 1.0
//
//  Module to create the data required for an entity for use in an RDNetwork
//
//=============================================================================//

/// <summary>lua/includes/modules/rdentitydata.lua: module( "RDEntityData" ).</summary>
public static class RDEntityData
{
	static readonly Dictionary<int, list> entities = new(); // local entities = {}

	public sealed class list
	{
		public const string TYPE = "RDEntityData";
		public int id;
		public object? entity;
		public int? network;
		public Dictionary<string, object?> resources = new();
		public bool clear, @new, haschanged;

		public void Init( object? entity )
		{
			this.id = EntIndexOf( entity );
			this.entity = entity;
			this.network = null;
			this.resources = new();
			this.clear = false;
			this.@new = true;
			this.haschanged = false;
			// entities[entityID] = self;   (entityID is no variable of this file: nil, and a nil table index is an error in Lua)
			throw new InvalidOperationException( "table index is nil" );
		}
	}

	/*
		RDEntityData.Create()
			Call this to create a new RDEntityData

			Returns the new RDEntityData object
	*/
	public static list? Create( object? entity )
	{
		if ( entity == null )
		{
			return null;
		}
		var tmp = new list();
		tmp.Init( entity );
		return tmp;
	}
}
