using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Space;

//=============================================================================//
// 			Addon: CAF
// 			Author: SnakeSVx
//			Version: 1.0
//
//  Module to create RDNetworks
//
//=============================================================================//

/// <summary>
/// lua/includes/modules/rdnetwork.lua: module( "RDNetwork" ). rdresource.lua also declares module( "RDNetwork" ), so its Create(resource)
/// replaces this file's Create() when it is loaded after it (see RdResource.cs).
/// </summary>
public static partial class RDNetwork
{
	static readonly Dictionary<int, list> networks = new(); // local networks = {}
	static int id = 1; // local id = 1;

	public sealed class list
	{
		public const string TYPE = "RDNetwork";
		public int id;
		public Dictionary<string, object?> resources = new();
		public List<object> entities = new();
		public bool haschanged, @new, clear;
		public List<int> connections = new();
		public object? entity;

		public void Init()
		{
			this.id = RDNetwork.id;
			RDNetwork.id = RDNetwork.id + 1;
			networks[this.id] = this;
			this.resources = new();
			this.entities = new();
			this.haschanged = false;
			this.@new = true;
			this.clear = false;
			this.connections = new();
			this.entity = null;
		}
	}

	/*
		RDNetwork.Create()
			Call this to create a new RDNetwork

			Returns the new RDNetwork object
	*/
	public static list Create()
	{
		var tmp = new list();
		tmp.Init();
		return tmp;
	}
}
