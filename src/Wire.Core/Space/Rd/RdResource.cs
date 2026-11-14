using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Space;

//=============================================================================//
// 			Addon: CAF
// 			Author: SnakeSVx
//			Version: 0.1
//
//  A module for ResourceData for use with both RDEntityData as an RDNetwork
//
//=============================================================================//

/// <summary>
/// lua/includes/modules/rdresource.lua. The file says module( "RDNetwork" ) (a copy of rdnetwork.lua): its `list`, `resources` and `id` are
/// its own locals, but Create(resource) is stored in the RDNetwork table. The two Create functions are told apart by their argument here.
/// </summary>
public static partial class RDNetwork
{
	static readonly Dictionary<int, RDResourceList> resources = new(); // local resources = {}

	static int resid = 1; // local id = 1;

	public sealed class RDResourceList
	{
		public const string TYPE = "RDResource";
		public int id;
		public string? resource;
		public double value, maxvalue;
		public bool haschanged;

		public void Init( string resource )
		{
			this.id = resid;
			resid = resid + 1;
			resources[this.id] = this;
			this.resource = resource;
			this.value = 0;
			this.haschanged = false;
			this.maxvalue = 0;
		}
	}

	/*
		RDResource.Create()
			Call this to create a new RDResource

			Returns the new RDResource object
	*/
	public static RDResourceList? Create( string? resource )
	{
		if ( resource == null )
		{
			return null;
		}
		var tmp = new RDResourceList();
		tmp.Init( resource );
		return tmp;
	}
}
