using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;

namespace Wire.Space;

/// <summary>ent.IsNode with ent.netid: the entities that own a network (resource_node).</summary>
public interface IRdNode { int netid { get; } }

/// <summary>A resource slot of ent_table / nettable: {value, maxvalue, haschanged}.</summary>
public sealed class RdResource { public double value, maxvalue; public bool haschanged; public double localvalue, localmaxvalue; }

/// <summary>ent_table[entid]</summary>
public sealed class RdEntTable
{
	public Dictionary<string, RdResource> resources = new();
	public int network;
	public bool clear, haschanged, @new;
	public object? ent;
}

/// <summary>nettable[netid]; an empty one is the `{}` GetNetTable answers for an unknown id (<see cref="exists"/> false).</summary>
public sealed class RdNetTable
{
	public Dictionary<string, RdResource> resources = new();
	public List<object> entities = new();
	public List<int> cons = new();
	public bool haschanged, clear, @new;
	public object? nodeent;
	public bool exists = true;
}

/// <summary>The overlay settings list.Set("LSEntOverlayText", class, {HasOOO, num, resnames, genresnames}).</summary>
public sealed class LsEntOverlay { public bool HasOOO; public double? num; public List<string>? resnames, genresnames; }

/// <summary>
/// lua/caf/addons/server/resourcedistribution.lua (and shared/resourcedistribution.lua, a comment only). The `RD` table of the Custom
/// Addon Framework, one per world (<see cref="Of"/>). Entities are keyed by EntIndex (ent_table) and networks by netid (nettable).
/// </summary>
public sealed partial class RD : CafAddon
{
	public static string Key = "caf.RD";

	/// <summary>The RD table of a world; the world's CAF (sv_caf_autostart) has included this file.</summary>
	public static RD Of( WireWorld w )
	{
		CAF2.Of( w );
		return (RD)w.Globals[Key];
	}

	/// <summary>The world's RD, made by the include of this file.</summary>
	public static RD CurrentRD => Of( GmodWorld.Current.Wire );

	// local RD = {}
	Dictionary<int, RdNetTable> nettable = new(); // local nettable = {};
	Dictionary<int, RdEntTable> ent_table = new(); // local ent_table = {};
	Dictionary<string, string> resourcenames = new(); // local resourcenames = {}
	List<string> resources = new(); // local resources = {}

	bool status = false; // local status = false

	cache.list rd_cache = null!; // local rd_cache = cache.create(1, true) --Store data for 1 second

	//Local functions/variables

	int nextnetid = 1; // local nextnetid = 1;

	/// <summary>The include of caf/addons/server/resourcedistribution.lua: the chunk of the file, run once per world by CAF.</summary>
	public static void Include( CAF2 caf )
	{
		var w = GmodWorld.Current.Wire;
		var rd = new RD();
		w.Globals[Key] = rd;
		rd.Chunk( caf );
	}

	void Chunk( CAF2 CAF )
	{
		this.CAF = CAF;
		rd_cache = cache.create( 1, true );

		//Precache some sounds for snapping
		for ( int i = 1; i <= 3; i++ )
		{
			util.PrecacheSound( "physics/metal/metal_computer_impact_bullet" + i + ".wav" );
		}
		util.PrecacheSound( "physics/metal/metal_box_impact_soft2.wav" );

		util.AddNetworkString( "RD_Entity_Data" );
		util.AddNetworkString( "RD_Network_Data" );

		concommand.Add( "RD_REQUEST_RESOURCE_DATA", RequestResourceData );

		saverestore.AddSaveHook( "caf_rd_save", MySaveFunction );
		saverestore.AddRestoreHook( "caf_rd_save", MyRestoreFunction );

		concommand.Add( "send_input_selection_to_server", InputFromClientMenu );
		concommand.Add( "RD_swap_use_key", SwapUsage );

		CAF.RegisterAddon( "Resource Distribution", this, 1 ); // (the Lua passes the string "1")
	}

	CAF2 CAF = null!;

	// These functions send all needed info the client
	// (the umsg based CreateEmptyNetwork ... RemoveEnt, UpdateNetworksAndEntities and SendEntireNetWorkToClient are commented out in the Lua)
	/// <summary>`UpdateNetworksAndEntities`: a local function that is commented out, so the name is a nil global in the Lua.</summary>
	static readonly CafFunc? UpdateNetworksAndEntities = null;

	// -- End: These functions send all needed info the client

	static void WriteBool( bool @bool )
	{
		net.WriteBit( @bool );
	}

	static void WriteShort( int @short )
	{
		net.WriteInt( @short, 16 );
	}

	static void WriteLong( int @long )
	{
		net.WriteInt( @long, 32 );
	}

	static void sendEntityData( Entity? ply, int entid, RdData rddata )
	{
		net.Start( "RD_Entity_Data" );
		WriteShort( entid ); //send key to update
		WriteBool( false ); //Update
		WriteShort( rddata.network ); //send network used in entity

		var nr_of_resources = rddata.resources.Count;
		WriteShort( nr_of_resources ); //How many resources are going to be send?
		if ( nr_of_resources > 0 )
		{
			foreach ( var (l, w) in rddata.resources )
			{
				net.WriteString( l );
				WriteLong( (int)w.maxvalue );
				WriteLong( (int)w.value );
			}
		}

		if ( ply != null )
		{
			net.Send( ply );
			//net.Broadcast()
		}
		else
		{
			net.Broadcast();
		}
	}

	static void sendNetworkData( Entity? ply, int netid, RdData rddata )
	{
		net.Start( "RD_Network_Data" );
		WriteShort( netid ); //send key to update
		WriteBool( false ); //Update

		var nr_of_resources = rddata.resources.Count;
		WriteShort( nr_of_resources ); //How many resources are going to be send?
		if ( nr_of_resources > 0 )
		{
			foreach ( var (l, w) in rddata.resources )
			{
				net.WriteString( l );
				WriteLong( (int)w.maxvalue );
				WriteLong( (int)w.value );
				WriteLong( (int)w.localmaxvalue );
				WriteLong( (int)w.localvalue );
			}
		}

		var nr_of_cons = rddata.cons.Count;
		WriteShort( nr_of_cons ); //How many connections are going to be send?
		if ( nr_of_cons > 0 )
		{
			foreach ( var w in rddata.cons )
			{
				WriteShort( w );
			}
		}

		if ( ply != null )
		{
			net.Send( ply );
			//net.Broadcast()
		}
		else
		{
			net.Broadcast();
		}
	}

	/// <summary>The `data` table of RequestResourceData: {network, resources, cons}.</summary>
	public sealed class RdData
	{
		public int network;
		public Dictionary<string, RdResource> resources = new();
		public List<int> cons = new();
	}

	void RequestResourceData( Entity ply, string com, string[] args )
	{
		if ( args == null ) { ply.ChatPrint( "RD BUG: You forgot to provide arguments" ); return; }
		if ( args.Length < 1 ) { ply.ChatPrint( "RD BUG: You forgot to enter the type" ); return; }
		if ( args.Length < 2 ) { ply.ChatPrint( "RD BUG: You forgot to enter the entid/netid" ); return; }
		RdData? data;
		RdEntTable? entdata;
		RdNetTable? netdata;

		if ( args[0] == "ENT" )
		{
			data = rd_cache.get( "entity_" + args[1] ).Data as RdData;
			if ( data == null )
			{
				entdata = ent_table.TryGetValue( (int)tonumber( args[1] ), out var et ) ? et : null;
				if ( entdata == null ) { ply.ChatPrint( "RD BUG: INVALID ENTID" ); return; }
				data = new RdData();
				data.network = entdata.network;
				data.resources = new();

				var OverlaySettings = list.Get( "LSEntOverlayText" ).TryGetValue( ClassOf( entdata.ent ), out var ov ) ? ov as LsEntOverlay : null;
				var storage = true;
				if ( OverlaySettings != null )
				{
					var num = OverlaySettings.num ?? 0;
					var resnames = OverlaySettings.resnames;
					var genresnames = OverlaySettings.genresnames;

					if ( num != -1 )
					{
						storage = false;
						if ( resnames != null && resnames.Count > 0 )
						{
							foreach ( var k in resnames )
							{
								data.resources[k] = new RdResource { value = GetResourceAmount( entdata.ent, k ), maxvalue = GetNetworkCapacity( entdata.ent, k ) };
							}
						}
						if ( genresnames != null && genresnames.Count > 0 )
						{
							foreach ( var k in genresnames )
							{
								data.resources[k] = new RdResource { value = GetResourceAmount( entdata.ent, k ), maxvalue = GetNetworkCapacity( entdata.ent, k ) };
							}
						}
					}
				}

				if ( storage )
				{
					foreach ( var k in entdata.resources.Keys )
					{
						data.resources[k] = new RdResource { value = GetResourceAmount( entdata.ent, k ), maxvalue = GetNetworkCapacity( entdata.ent, k ) };
					}
				}

				rd_cache.add( "entity_" + args[1], data );
			}

			sendEntityData( ply, (int)tonumber( args[1] ), data );
		}
		else if ( args[0] == "NET" )
		{
			data = rd_cache.get( "network_" + args[1] ).Data as RdData;
			if ( data == null )
			{
				netdata = nettable.TryGetValue( (int)tonumber( args[1] ), out var nt ) ? nt : null;
				if ( netdata == null ) { ply.ChatPrint( "RD BUG: INVALID NETID" ); return; }
				data = new RdData();
				data.resources = new();
				foreach ( var k in netdata.resources.Keys )
				{
					var id = (int)tonumber( args[1] );
					data.resources[k] = new RdResource { value = GetNetResourceAmount( id, k ), maxvalue = GetNetNetworkCapacity( id, k ), localvalue = GetNetResourceAmount( id, k, false ), localmaxvalue = GetNetNetworkCapacity( id, k, false ) };
				}
				data.cons = new();
				foreach ( var v in netdata.cons )
				{
					data.cons.Add( v );
				}
				rd_cache.add( "network_" + args[1], data );
			}
			sendNetworkData( ply, (int)tonumber( args[1] ), data );
		}
		else
		{
			ply.ChatPrint( "RD BUG: INVALID TYPE" );
		}
	}

	/// <summary>tonumber(s): 0 stands for nil (the Lua would index ent_table with nil, which is no entry).</summary>
	static double tonumber( string? s ) => double.TryParse( s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d ) ? d : double.NaN;

	//Remove All Entities that are registered by RD, without RD they won't work anyways!
	void ClearEntities()
	{
		if ( ent_table.Count != 0 )
		{
			foreach ( var k in ent_table.Keys.ToArray() )
			{
				var ent = ents.GetByIndex( k );
				if ( ent != null && IsValid( ent ) )
				{
					ent.Remove();
				}
				// GAP: ents.GetByIndex only finds the shim entities; the engine devices (WireNode) registered here are removed by their host.
			}
		}
	}

	static void ClearNets()
	{
		umsg.Start( "RD_ClearNets" );
		umsg.End();
	}

	static void RD_Initial_Spawn( Entity? ply )
	{
		//SendEntireNetWorkToClient(ply)
	}

	//End local functions

	/// <summary>The Constructor for this Custom Addon Class</summary>
	public override (bool Ok, string? Msg) __Construct()
	{
		if ( status ) return (false, CAF.GetLangVar( "This Addon is already Active!" ));
		nextnetid = 1;
		ClearNets();
		ClearEntities();
		nettable = new();
		ent_table = new();
		CAF.AddHook( "think3", UpdateNetworksAndEntities );
		hook.Add( "PlayerInitialSpawn", "RD_Initial_Spawn", args => { RD_Initial_Spawn( (Entity?)args[0] ); return null; } );
		foreach ( var ply in player.GetAll() )
		{
			// SendEntireNetWorkToClient(ply): a local function that is commented out (a nil global): calling it is an error in the Lua
			// (only reached with a player on the server while the addon is constructed)
			throw new InvalidOperationException( "attempt to call global 'SendEntireNetWorkToClient' (a nil value)" );
		}
		CAF.AddServerTag( "RD" );
		status = true;
		return (true, null);
	}

	/// <summary>The Destructor for this Custom Addon Class</summary>
	public override (bool Ok, string? Msg) __Destruct()
	{
		if ( !status ) return (false, CAF.GetLangVar( "This Addon is already disabled!" ));
		nextnetid = 1;
		ClearNets();
		ClearEntities();
		nettable = new();
		ent_table = new();
		CAF.RemoveHook( "think3", UpdateNetworksAndEntities );
		hook.Remove( "PlayerInitialSpawn", "RD_Initial_Spawn" );
		CAF.RemoveServerTag( "RD" );
		status = false;
		return (true, null);
	}

	/// <summary>Get the required Addons for this Addon Class</summary>
	public override List<string> GetRequiredAddons()
	{
		return new();
	}

	/// <summary>Get the Boolean Status from this Addon Class</summary>
	public override bool GetStatus()
	{
		return status;
	}

	/// <summary>Get the Version of this Custom Addon Class</summary>
	public override (double Version, string Str) GetVersion()
	{
		return (3.1, "Alpha");
	}

	/// <summary>Get any custom options this Custom Addon Class might have</summary>
	public override Dictionary<string, CafExtraOption> GetExtraOptions()
	{
		return new();
	}

	/// <summary>Get the Custom String Status from this Addon Class</summary>
	public override string GetCustomStatus()
	{
		return "Not Implemented Yet";
	}

	public override bool HasAddResourcesToSend => true;
	public override void AddResourcesToSend()
	{

	}

	/*
		RemoveRDEntity( entity)
			Call this when you want to remove the registered RD entity from the RD3 syncing (happens in the base_rd_entity/init.lua: OnRemove Function, if you override this function, don't forget to add this call!!)

	*/
	public void RemoveRDEntity( object? ent )
	{
		if ( ent == null || !IsValidEnt( ent ) ) return;
		if ( IsNodeEnt( ent ) )
		{
			//RemoveNetWork(ent.netid)
			//nettable[ent.netid].clear = true
			nettable.Remove( NetIdOf( ent ) );
		}
		else if ( ent_table.ContainsKey( EntIndexOf( ent ) ) )
		{
			//RemoveEnt(ent:EntIndex())
			//ent_table[ent:EntIndex()].clear = true
			ent_table.Remove( EntIndexOf( ent ) );
		}
	}

	/// <summary>ent.IsNode</summary>
	static bool IsNodeEnt( object ent ) => ent switch { IRdNode => true, Entity e => e["IsNode"] is true, _ => false };
	/// <summary>ent.netid</summary>
	static int NetIdOf( object ent ) => ent switch { IRdNode n => n.netid, Entity e => e["netid"] is IConvertible c ? Convert.ToInt32( c ) : 0, _ => 0 };

	/*
		RegisterNonStorageDevice( entity)

			Used to register non-storage Device ( devices that have a max of 0 for all resources)
			Add the to-display resources to the "list.Set( "LSEntOverlayText" , "generator_energy_fusion", {HasOOO = true, num = 2, resnames = {"nitrogen","heavy water"}} )" call specific for your Sent

	*/
	public (bool Ok, string? Msg) RegisterNonStorageDevice( object? ent )
	{
		if ( !IsValidEnt( ent ) ) return (false, "Not a valid entity");
		if ( !ent_table.ContainsKey( EntIndexOf( ent ) ) )
		{
			ent_table[EntIndexOf( ent )] = new RdEntTable();
			var index = ent_table[EntIndexOf( ent )];
			index.resources = new();
			index.network = 0;
			index.clear = false;
			index.haschanged = false;
			index.@new = true;
			index.ent = ent;
		}
		else if ( !ReferenceEquals( ent_table[EntIndexOf( ent )].ent, ent ) )
		{
			ent_table[EntIndexOf( ent )] = new RdEntTable();
			var index = ent_table[EntIndexOf( ent )];
			index.resources = new();
			index.network = 0;
			index.clear = false;
			index.haschanged = false;
			index.@new = true;
			index.ent = ent;
		}
		return (true, null); // (the Lua function returns nothing on success)
	}

	/// <summary>nettable[index.network].resources[resource]: a nil slot is an "attempt to index a nil value" error in the Lua.</summary>
	RdResource NetRes( int netid, string resource )
	{
		if ( nettable.TryGetValue( netid, out var n ) && n.resources.TryGetValue( resource, out var r ) ) return r;
		throw new InvalidOperationException( "attempt to index a nil value (nettable[" + netid + "].resources[" + resource + "])" );
	}

	/*
		AddResource(entity, resource, maximum amount, default value)

			Add a resource to the Entity, you can use this for any amount, but it's recomended to only call this if your entity can store resources (max amount > 0 )
				Even if it requires multiple resources, registering the ones that can store resources is enough.

				Note: If your device doesn't store anything just use RegisterNonStorageDevice instead of this, it's more optimized for it
	*/
	public (bool Ok, string? Msg) AddResource( object? ent, string? resource, double? maxamount = null, double? defaultvalue = null )
	{
		if ( !IsValidEnt( ent ) ) return (false, "Not a valid entity");
		if ( resource == null ) return (false, "No resource given");
		defaultvalue ??= 0;
		maxamount ??= 0;
		if ( !resources.Contains( resource ) )
		{
			resources.Add( resource );
		}
		var entid = EntIndexOf( ent );
		if ( ent_table.ContainsKey( entid ) && ReferenceEquals( ent_table[entid].ent, ent ) )
		{
			var index = ent_table[entid];
			if ( index.resources.ContainsKey( resource ) )
			{
				if ( index.network != 0 )
				{
					NetRes( index.network, resource ).maxvalue = NetRes( index.network, resource ).maxvalue - index.resources[resource].maxvalue;
					if ( NetRes( index.network, resource ).value > NetRes( index.network, resource ).maxvalue )
					{
						NetRes( index.network, resource ).value = NetRes( index.network, resource ).maxvalue;
					}
				}
			}
			else
			{
				index.resources[resource] = new RdResource();
			}
			index.resources[resource].maxvalue = maxamount.Value;
			index.resources[resource].value = defaultvalue.Value;
			index.resources[resource].haschanged = true;
			if ( index.network != 0 )
			{
				NetRes( index.network, resource ).maxvalue = NetRes( index.network, resource ).maxvalue + maxamount.Value;
				NetRes( index.network, resource ).value = NetRes( index.network, resource ).value + defaultvalue.Value;
				if ( NetRes( index.network, resource ).value > NetRes( index.network, resource ).maxvalue )
				{
					NetRes( index.network, resource ).value = NetRes( index.network, resource ).maxvalue;
					NetRes( index.network, resource ).haschanged = true;
				}
			}
			index.haschanged = true;
		}
		else
		{
			ent_table[entid] = new RdEntTable();
			var index = ent_table[entid];
			index.resources = new();
			index.resources[resource] = new RdResource();
			index.resources[resource].maxvalue = maxamount.Value;
			index.resources[resource].value = defaultvalue.Value;
			index.network = 0;
			index.clear = false;
			index.haschanged = false;
			index.@new = true;
			index.ent = ent;
		}
		return (true, null);
	}

	/*
		AddNetResource(Netid, resource, maximum amount, default value)

			Add a resource to the network with the specified Netid, you can use this for any amount, but it's recomended to only call this if your entity can store resources (max amount > 0 )
				Even if it requires multiple resources, registering the ones that can store resources is enough.

				Note: If your device doesn't store anything just use RegisterNonStorageDevice instead of this, it's more optimized for it
	*/
	public (bool Ok, string? Msg) AddNetResource( int? netid, string? resource, double? maxamount = null, double? defaultvalue = null )
	{
		if ( netid == null || !nettable.ContainsKey( netid.Value ) ) return (false, "Not a valid Network ID");
		if ( resource == null ) return (false, "No resource given");
		defaultvalue ??= 0;
		maxamount ??= 0;
		if ( maxamount < defaultvalue ) defaultvalue = maxamount;
		if ( !resources.Contains( resource ) )
		{
			resources.Add( resource );
		}
		var index = nettable[netid.Value];
		if ( !index.resources.ContainsKey( resource ) )
		{
			index.resources[resource] = new RdResource();
			index.resources[resource].maxvalue = maxamount.Value;
			index.resources[resource].value = defaultvalue.Value;
			index.resources[resource].haschanged = true;
			index.haschanged = true;
		}
		else
		{
			index.resources[resource].maxvalue = index.resources[resource].maxvalue + maxamount.Value;
			index.resources[resource].value = index.resources[resource].value + defaultvalue.Value;
			if ( index.resources[resource].value > index.resources[resource].maxvalue )
			{
				index.resources[resource].value = index.resources[resource].maxvalue;
			}
			index.resources[resource].haschanged = true;
			index.haschanged = true;
		}
		return (true, null);
	}

	/*
		ConsumeNetResource( netid, resource, amount)

			Only use this if you got a special sent (like the Resource Pumps) which don't have direct netinfo stored

			This means not Registered using RegisterNonStorageDevice() or Addresource(), one you used those you definetly don't need to use this one (except for special cases)

			Returns the actual amount consumed!!

	*/
	public double ConsumeNetResource( int netid, string? resource, double? amount )
	{
		if ( !nettable.ContainsKey( netid ) ) return 0; // , "Not a valid network"
		if ( resource == null ) return 0; // , "No resource given"
		if ( amount == null ) return 0; // , "No amount given"
		var origamount = amount.Value;
		double consumed = 0;
		var network = netid; // local index = {}; index.network = netid
		if ( nettable.ContainsKey( network ) && nettable[network].resources != null && nettable[network].resources.ContainsKey( resource ) )
		{
			var r = nettable[network].resources[resource];
			if ( r.maxvalue > 0 )
			{
				if ( r.value >= amount )
				{
					r.value = r.value - amount.Value;
					r.haschanged = true;
					nettable[network].haschanged = true;
				}
				else if ( r.value > 0 )
				{
					amount = r.value;
					r.value = 0;
					r.haschanged = true;
					nettable[network].haschanged = true;
				}
				else
				{
					amount = 0;
				}
				consumed = amount.Value;
			}
		}
		if ( consumed != origamount )
		{
			if ( nettable[network].cons.Count > 0 )
			{
				foreach ( var v in getConnectedNets( network ) )
				{
					amount = origamount - consumed;
					if ( v != network )
					{
						if ( nettable.ContainsKey( v ) && nettable[v].resources != null && nettable[v].resources.ContainsKey( resource ) )
						{
							var r = nettable[v].resources[resource];
							if ( r.maxvalue > 0 )
							{
								if ( r.value >= amount )
								{
									r.value = r.value - amount.Value;
									r.haschanged = true;
									nettable[v].haschanged = true;
								}
								else if ( r.value > 0 )
								{
									amount = r.value;
									r.value = 0;
									r.haschanged = true;
									nettable[v].haschanged = true;
								}
								else
								{
									amount = 0;
								}
								consumed = consumed + amount.Value;
								if ( consumed >= origamount )
								{
									break;
								}
							}
						}
					}
				}
			}
		}
		return consumed;
	}

	/*
		ConsumeResource(entity, resource , amount)

			Use this to consume resource (if you call this from inside the entity use self where the entity needs to be)

			It will return the amount of resources actually consumed!!
	*/
	public double ConsumeResource( object? ent, string? resource, double? amount )
	{
		if ( !IsValidEnt( ent ) ) return 0; // , "Not a valid entity"
		if ( resource == null ) return 0; // , "No resource given"
		if ( amount == null ) return 0; // , "No amount given"
		var origamount = amount.Value;
		double consumed = 0;
		if ( ent_table.ContainsKey( EntIndexOf( ent ) ) )
		{
			var index = ent_table[EntIndexOf( ent )];
			if ( index.network == 0 )
			{
				if ( index.resources.ContainsKey( resource ) )
				{
					var r = index.resources[resource];
					if ( r.maxvalue > 0 )
					{
						if ( r.value >= amount )
						{
							r.value = r.value - amount.Value;
							r.haschanged = true;
							index.haschanged = true;
						}
						else if ( r.value > 0 )
						{
							amount = r.value;
							r.value = 0;
							r.haschanged = true;
							index.haschanged = true;
						}
						consumed = amount.Value;
					}
				}
			}
			else
			{
				consumed = ConsumeNetResource( index.network, resource, amount );
			}
		}
		return consumed;
	}

	/*
		SupplyNetResource(netid, resource, amount)

			Only use this if you got a special sent (like the Resource Pumps) which don't have direct netinfo stored

			This means not Registered using RegisterNonStorageDevice() or Addresource(), one you used those you definetly don't need to use this one (except for special cases)

			Returns the amount of resources it couldn't supply to the network (lack of storage fe)

	*/
	public double SupplyNetResource( int netid, string? resource, double? amount )
	{
		if ( amount == null ) return 0; // , "No amount given"
		if ( !nettable.ContainsKey( netid ) ) return amount.Value; // , "Not a valid network"
		if ( resource == null ) return amount.Value; // , "No resource given"
		var left = amount.Value;
		var network = netid; // local index = {}; index.network = netid
		if ( nettable.ContainsKey( network ) && nettable[network].resources != null && nettable[network].resources.ContainsKey( resource ) )
		{
			var r = nettable[network].resources[resource];
			if ( r.maxvalue > r.value + amount )
			{
				r.value = r.value + amount.Value;
				amount = 0;
				nettable[network].haschanged = true;
				r.haschanged = true;
			}
			else if ( r.maxvalue > r.value )
			{
				amount = r.maxvalue - r.value;
				r.value = r.maxvalue;
				nettable[network].haschanged = true;
				r.haschanged = true;
			}
			left = amount.Value;
		}
		if ( left > 0 )
		{
			if ( nettable[network].cons.Count > 0 )
			{
				foreach ( var v in getConnectedNets( network ) )
				{
					amount = left;
					if ( v != network )
					{
						if ( nettable.ContainsKey( v ) && nettable[v].resources != null && nettable[v].resources.ContainsKey( resource ) )
						{
							var r = nettable[v].resources[resource];
							if ( r.maxvalue > r.value + amount )
							{
								r.value = r.value + amount.Value;
								amount = 0;
								nettable[v].haschanged = true;
								r.haschanged = true;
							}
							else if ( r.maxvalue > r.value )
							{
								amount = r.maxvalue - r.value;
								r.value = r.maxvalue;
								nettable[v].haschanged = true;
								r.haschanged = true;
							}
							left = amount.Value;
							if ( left <= 0 )
							{
								break;
							}
						}
					}
				}
			}
		}
		return left;
	}

	/*
		SupplyResource(entity, resource, amount)

			Supplies the network connected to the specific Entity (mostly self) the specific amount of resources

			Returns the amount of resources it couldn't store

	*/
	public double SupplyResource( object? ent, string? resource, double? amount )
	{
		if ( amount == null ) return 0; // , "No amount given"
		if ( !IsValidEnt( ent ) ) return amount.Value; // , "Not a valid entity"
		if ( resource == null ) return amount.Value; // , "No resource given"
		double left = 0;
		if ( ent_table.ContainsKey( EntIndexOf( ent ) ) )
		{
			var index = ent_table[EntIndexOf( ent )];
			if ( index.network == 0 )
			{
				if ( index.resources.ContainsKey( resource ) )
				{
					var r = index.resources[resource];
					if ( r.maxvalue > r.value + amount )
					{
						r.value = r.value + amount.Value;
						index.haschanged = true;
						r.haschanged = true;
						amount = 0;
					}
					else if ( r.maxvalue > r.value )
					{
						amount = r.maxvalue - r.value;
						r.value = r.maxvalue;
						r.haschanged = true;
						index.haschanged = true;
					}
					left = amount.Value;
				}
			}
			else
			{
				left = SupplyNetResource( index.network, resource, amount );
			}
		}
		return left;
	}

	/*
		Link(entity, netid)

			This function connects the specific (valid) entity to the specific (valid) network

			This is called by the Link tool(s)

	*/
	public void Link( object ent, int netid )
	{
		Unlink( ent ); //Just to be sure
		if ( ent_table.ContainsKey( EntIndexOf( ent ) ) )
		{
			if ( nettable.ContainsKey( netid ) )
			{
				var index = ent_table[EntIndexOf( ent )];
				var netindex = nettable[netid];
				foreach ( var k in index.resources.Keys.ToArray() )
				{
					if ( !netindex.resources.TryGetValue( k, out var resindex ) )
					{
						netindex.resources[k] = new RdResource();
						resindex = netindex.resources[k];
						resindex.maxvalue = 0;
						resindex.value = 0;
					}
					if ( index.resources[k].maxvalue > 0 )
					{
						resindex.maxvalue = resindex.maxvalue + index.resources[k].maxvalue;
						resindex.value = resindex.value + index.resources[k].value;
					}
					resindex.haschanged = true;
				}
				netindex.entities.Add( ent );
				index.network = netid;
				index.haschanged = true;
				netindex.haschanged = true;
			}
		}
	}

	/*
		Unlink(entity)

			This function unlinks the device from it's network

			This is called by the Link tool(s)

	*/
	public void Unlink( object ent )
	{
		if ( ent_table.ContainsKey( EntIndexOf( ent ) ) )
		{
			var index = ent_table[EntIndexOf( ent )];
			if ( index.network != 0 )
			{
				if ( nettable.ContainsKey( index.network ) )
				{
					foreach ( var k in index.resources.Keys.ToArray() )
					{
						if ( index.resources[k].maxvalue > 0 )
						{
							var resindex = NetRes( index.network, k );
							var percent = resindex.value / resindex.maxvalue;
							index.resources[k].value = index.resources[k].maxvalue * percent;
							resindex.maxvalue = resindex.maxvalue - index.resources[k].maxvalue;
							resindex.value = resindex.value - index.resources[k].value;
							index.resources[k].haschanged = true;
							resindex.haschanged = true;
						}
					}
					index.haschanged = true;
					nettable[index.network].haschanged = true;
					var ents = nettable[index.network].entities;
					for ( int k = 0; k < ents.Count; k++ )
					{
						if ( ReferenceEquals( ents[k], ent ) )
						{
							ents.RemoveAt( k );

							//remove beams
							if ( ent is Entity be ) Beam_clear( be );
							break;
						}
					}
				}
				index.network = 0;
			}
		}
	}

	/*
		UnlinkAllFromNode( netid)

			This function disconnects all devices and network connection from the network with that specific netid

			This is called by the Link tool(s)

	*/
	public bool UnlinkAllFromNode( int netid )
	{
		if ( nettable.ContainsKey( netid ) )
		{
			// for k, v in pairs(nettable[netid].cons) do RD.UnlinkNodes(netid, v) end: UnlinkNodes removes the entry being visited
			// (table.remove shifts the rest down, so `next` skips the one that moved into its place)
			var cons = nettable[netid].cons;
			for ( int k = 0; k < cons.Count; k++ )
			{
				var v = cons[k];
				var before = cons.Count;
				UnlinkNodes( netid, v );
				if ( cons.Count < before ) { /* the next one shifted into k: pairs moves on to k + 1 */ }
			}
			var entities = nettable[netid].entities;
			for ( int l = 0; l < entities.Count; l++ )
			{
				var w = entities[l];
				Unlink( w );
				//table.remove(nettable[netid].entities, l)
			}
			nettable[netid].haschanged = true;
			return true;
		}
		return false;
	}

	/*
		UnLinkNodes(netid, netid2)

			This function will break the link between these 2 networks

			This is called by the Link tool(s)

	*/
	public bool UnlinkNodes( int netid, int netid2 )
	{
		if ( nettable.ContainsKey( netid ) && nettable.ContainsKey( netid2 ) )
		{
			var c1 = nettable[netid].cons;
			for ( int k = 0; k < c1.Count; k++ )
			{
				if ( c1[k] == netid2 )
				{
					c1.RemoveAt( k );
				}
			}
			var c2 = nettable[netid2].cons;
			for ( int k = 0; k < c2.Count; k++ )
			{
				if ( c2[k] == netid )
				{
					c2.RemoveAt( k );
				}
			}
			nettable[netid].haschanged = true;
			nettable[netid2].haschanged = true;
			return true;
		}
		return false;
	}

	/*
		linkNodes(netid, netid2)

			This function will create a link between these 2 networks

			This is called by the Link tool(s)

	*/
	public bool linkNodes( int? netid, int? netid2 )
	{
		if ( netid != null && netid2 != null && netid == netid2 ) return false;
		if ( netid != null && netid2 != null && nettable.ContainsKey( netid.Value ) && nettable.ContainsKey( netid2.Value ) )
		{
			if ( !nettable[netid.Value].cons.Contains( netid2.Value ) )
			{
				nettable[netid.Value].cons.Add( netid2.Value );
				nettable[netid2.Value].cons.Add( netid.Value );
				nettable[netid.Value].haschanged = true;
				nettable[netid2.Value].haschanged = true;
				return true;
			}
		}
		return false;
	}

	/*
	nettable[netid] = {}
		nettable[netid].resources = {}
		nettable[netid].resources[resource] = {}
		nettable[netid].resources[resource] .value = value
		nettable[netid].resources[resource] .maxvalue = value
		nettable[netid].resources[resource].haschanged = true/false
		nettable[netid].entities = {}
		nettable[netid].haschanged = true/false
		nettable[netid].clear = true/false
		nettable[netid].new = true/false

	*/

	/*
		CreateNetwork(entity)

		Used to register a Resource Node with the system

			Returns the id of the network
	*/
	public int CreateNetwork( object? ent )
	{
		var nextid = nextnetid;
		nextnetid = nextnetid + 1;
		nettable[nextid] = new RdNetTable();
		var index = nettable[nextid];
		index.resources = new();
		index.entities = new();
		index.cons = new();
		index.haschanged = false;
		index.clear = false;
		index.@new = true;
		index.nodeent = ent;
		return nextid;
	}

	// [[ Save Stuff  - Testing]]

	void MySaveFunction( object save )
	{
		print( "Calling RD Save method" );
		var data = new Dictionary<string, object?>
		{
			["net"] = nettable,
			["ents"] = ent_table,
			["res_names"] = resourcenames,
			["res"] = resources,
		};
		saverestore.WriteTable( data, save );
	}

	void MyRestoreFunction( object restore )
	{
		print( "Calling RD Restore method" );
		var data = (Dictionary<string, object?>)saverestore.ReadTable( restore )!;
		PrintTable( data );
		nettable = (Dictionary<int, RdNetTable>)data["net"]!;
		ent_table = (Dictionary<int, RdEntTable>)data["ents"]!;
		foreach ( var v in nettable.Values ) // needed?
		{
			v.haschanged = true;
			v.@new = true;
		}
		foreach ( var v in ent_table.Values ) // needed?
		{
			v.haschanged = true;
			v.@new = true;
		}
		resourcenames = (Dictionary<string, string>)data["res_names"]!;
		resources = (List<string>)data["res"]!;
	}

	// [[ Dupe Stuff]]

	public void BuildDupeInfo( Entity ent )
	{
		//save any beams
		Beam_dup_save( ent );

		if ( ent["IsPump"] is true )
		{
			if ( NetIdOfField( ent ) != 0 )
			{
				var nettable = GetNetTable( NetIdOfField( ent ) );
				if ( nettable.nodeent != null )
				{
					var info = new Dictionary<string, object?>();
					info["node"] = EntIndexOf( nettable.nodeent );
					duplicator.ClearEntityModifier( ent, "RDPumpDupeInfo" );
					duplicator.StoreEntityModifier( ent, "RDPumpDupeInfo", info );
				}
			}
			return;
		}

		if ( ent["IsValve"] is true || ent["IsEntityValve"] is true )
		{
			var info = new Dictionary<string, object?>();
			//store active state
			info["active"] = ent["Active"];

			var connected = ent["connected"] as Dictionary<string, object?> ?? new();
			//store node1 info
			if ( connected.TryGetValue( "node1", out var n1 ) && n1 is Entity node1 && NetIdOfField( node1 ) != 0 )
			{
				var nettable1 = GetNetTable( NetIdOfField( node1 ) );
				if ( nettable1.nodeent != null )
				{
					info["node1"] = EntIndexOf( nettable1.nodeent );
				}
			}

			//store node2 info
			if ( connected.TryGetValue( "node2", out var n2 ) && n2 is Entity node2 && NetIdOfField( node2 ) != 0 )
			{
				var nettable2 = GetNetTable( NetIdOfField( node2 ) );
				if ( nettable2.nodeent != null )
				{
					info["node2"] = EntIndexOf( nettable2.nodeent );
				}
			}

			//store node info
			if ( connected.TryGetValue( "node", out var n0 ) && n0 is Entity node && NetIdOfField( node ) != 0 )
			{
				var nettable = GetNetTable( NetIdOfField( node ) );
				if ( nettable.nodeent != null )
				{
					info["node"] = EntIndexOf( nettable.nodeent );
				}
			}

			//store ent info
			if ( connected.TryGetValue( "ent", out var ce ) && ce is Entity ce2 )
			{
				info["ent"] = ce2.EntIndex();
			}

			duplicator.ClearEntityModifier( ent, "RDValveDupeInfo" );
			duplicator.StoreEntityModifier( ent, "RDValveDupeInfo", info );
			return;
		}

		if ( ent["IsNode"] is not true ) return;
		{
			var nettable = GetNetTable( NetIdOfField( ent ) );
			var info = new Dictionary<string, object?>();
			//info.resources = table.Copy(nettable.resources)
			var entids = new List<object?>();
			if ( nettable.entities.Count > 0 )
			{
				foreach ( var v in nettable.entities )
				{
					entids.Add( EntIndexOf( v ) );
				}
			}
			var cons = new List<object?>();
			if ( nettable.cons.Count > 0 )
			{
				foreach ( var v in nettable.cons )
				{
					var nettab = GetNetTable( v );
					if ( nettab != null && nettab.exists && nettab.nodeent != null && IsValidEnt( nettab.nodeent ) )
					{
						cons.Add( EntIndexOf( nettab.nodeent ) );
					}
				}
			}
			info["entities"] = entids;
			info["cons"] = cons;
			if ( info["entities"] != null )
			{
				duplicator.ClearEntityModifier( ent, "RDDupeInfo" );
				duplicator.StoreEntityModifier( ent, "RDDupeInfo", info );
			}
		}
	}

	/// <summary>ent.netid of a shim entity (0 for nil, which the Lua compares with ~= 0 as true: the nil case is not reachable for nodes).</summary>
	static int NetIdOfField( Entity ent ) => ent["netid"] is IConvertible c ? Convert.ToInt32( c ) : 0;

	/// <summary>The entity of CreatedEntities[id].</summary>
	static Entity? Created( Dictionary<int, Entity> CreatedEntities, object? id ) => id is IConvertible c && CreatedEntities.TryGetValue( Convert.ToInt32( c ), out var e ) ? e : null;

	//apply the DupeInfo
	public void ApplyDupeInfo( Entity ent, Dictionary<int, Entity> CreatedEntities )
	{
		if ( ent.EntityMods.TryGetValue( "RDDupeInfo", out var rdd ) && rdd is Dictionary<string, object?> RDDupeInfo && RDDupeInfo.GetValueOrDefault( "entities" ) != null )
		{
			if ( RDDupeInfo["entities"] is List<object?> es && es.Count > 0 )
			{
				foreach ( var ent2ID in es )
				{
					var ent2 = Created( CreatedEntities, ent2ID );
					if ( ent2 != null && ent2.IsValid() )
					{
						Link( ent2, NetIdOfField( ent ) );
					}
				}
			}
			if ( RDDupeInfo.GetValueOrDefault( "cons" ) is List<object?> cs && cs.Count > 0 )
			{
				foreach ( var ent2ID in cs )
				{
					var ent2 = Created( CreatedEntities, ent2ID );
					if ( ent2 != null && ent2.IsValid() )
					{
						linkNodes( NetIdOfField( ent ), NetIdOfField( ent2 ) );
					}
				}
			}
			ent.EntityMods["RDDupeInfo"] = null; //trash this info, we'll never need it again
		}
		else if ( ent.EntityMods.GetValueOrDefault( "RDPumpDupeInfo" ) is Dictionary<string, object?> pump && pump.GetValueOrDefault( "node" ) != null )
		{
			//This entity is a pump and has a network to connect to
			var ent2 = Created( CreatedEntities, pump["node"] ); //Get the new node entity
			if ( ent2 != null )
			{
				ent.Call( "SetNetwork", NetIdOfField( ent2 ) );
				ent.Call( "SetResourceNode", ent2 );
			}
		}
		else if ( ent.EntityMods.GetValueOrDefault( "RDValveDupeInfo" ) is Dictionary<string, object?> valve
			&& ( valve.GetValueOrDefault( "node1" ) != null || valve.GetValueOrDefault( "node2" ) != null || valve.GetValueOrDefault( "node" ) != null || valve.GetValueOrDefault( "ent" ) != null ) )
		{
			//This entity is a valve and has networks to connect to

			//restore node1 connection
			if ( valve.GetValueOrDefault( "node1" ) != null )
			{
				var ent2 = Created( CreatedEntities, valve["node1"] );
				if ( ent2 != null )
				{
					ent.Call( "SetNode1", ent2 );
				}
			}

			//restore node2 connection
			if ( valve.GetValueOrDefault( "node2" ) != null )
			{
				var ent3 = Created( CreatedEntities, valve["node2"] ); //Get the new node2 entity
				if ( ent3 != null )
				{
					ent.Call( "SetNode2", ent3 );
				}
			}

			//restore node connection
			if ( valve.GetValueOrDefault( "node" ) != null )
			{
				var ent2 = Created( CreatedEntities, valve["node"] );
				if ( ent2 != null )
				{
					ent.Call( "SetNode", ent2 );
				}
			}

			//restore ent
			if ( valve.GetValueOrDefault( "ent" ) != null )
			{
				var ent3 = Created( CreatedEntities, valve["ent"] ); //Get the new entity
				if ( ent3 != null )
				{
					ent.Call( "SetRDEntity", ent3 );
				}
			}

			//restore active state
			if ( valve.GetValueOrDefault( "active" ) is IConvertible a && Convert.ToDouble( a ) == 1 )
			{
				ent.Call( "TurnOn" );
			}
			else
			{
				ent.Call( "TurnOff" );
			}
		}

		//restore any beams
		Beam_dup_build( ent, CreatedEntities );
	}

	// [[ Shared stuff ]]

	public List<int> getConnectedNets( int netid )
	{
		var contable = new List<int>();
		var tmpcons = new List<int> { netid };
		while ( tmpcons.Count > 0 )
		{
			// for k, v in pairs(tmpcons) do ... table.remove(tmpcons, k) end: the entry is removed while it is visited, the one that
			// shifted into its place is skipped by this pass (and found by the next one)
			for ( int k = 0; k < tmpcons.Count; k++ )
			{
				var v = tmpcons[k];
				if ( !contable.Contains( v ) )
				{
					contable.Add( v );
					if ( nettable.ContainsKey( v ) && nettable[v].cons != null )
					{
						if ( nettable[v].cons.Count > 0 )
						{
							foreach ( var w in nettable[v].cons )
							{
								tmpcons.Add( w );
							}
						}
					}
				}
				tmpcons.RemoveAt( k );
			}
		}
		return contable;
	}

	public double GetNetResourceAmount( int netid, string? resource, bool? sumconnectednets = null )
	{
		if ( !nettable.ContainsKey( netid ) ) return 0; // , "Not a valid network"
		if ( resource == null ) return 0; // , "No resource given"
		double amount = 0;
		var network = netid;
		var sum = sumconnectednets == true || sumconnectednets == null; // sumconnectednets = sumconnectednets or (sumconnectednets == nil)
		if ( sum && nettable[network].cons.Count > 0 )
		{
			foreach ( var v in getConnectedNets( network ) )
			{
				if ( nettable.ContainsKey( v ) && nettable[v].resources != null && nettable[v].resources.ContainsKey( resource ) )
				{
					amount = amount + nettable[v].resources[resource].value;
				}
			}
		}
		else
		{
			if ( nettable[network].resources.ContainsKey( resource ) )
			{
				amount = nettable[network].resources[resource].value;
			}
		}
		return amount;
	}

	public double GetResourceAmount( object? ent, string? resource, bool? sumconnectednets = null )
	{
		if ( !IsValidEnt( ent ) ) return 0; // , "Not a valid entity"
		if ( resource == null ) return 0; // , "No resource given"
		double amount = 0;
		if ( ent_table.ContainsKey( EntIndexOf( ent ) ) )
		{
			var index = ent_table[EntIndexOf( ent )];
			if ( index.network == 0 )
			{
				if ( index.resources.ContainsKey( resource ) )
				{
					amount = index.resources[resource].value;
				}
			}
			else
			{
				amount = GetNetResourceAmount( index.network, resource, sumconnectednets );
			}
		}
		return amount;
	}

	public double GetUnitCapacity( object? ent, string? resource )
	{
		if ( !IsValidEnt( ent ) ) return 0; // , "Not a valid entity"
		if ( resource == null ) return 0; // , "No resource given"
		double amount = 0;
		if ( ent_table.ContainsKey( EntIndexOf( ent ) ) )
		{
			var index = ent_table[EntIndexOf( ent )];
			if ( index.resources.ContainsKey( resource ) )
			{
				amount = index.resources[resource].maxvalue;
			}
		}
		return amount;
	}

	public double GetNetNetworkCapacity( int netid, string? resource, bool? sumconnectednets = null )
	{
		if ( !nettable.ContainsKey( netid ) ) return 0; // , "Not a valid Network"
		if ( resource == null ) return 0; // , "No resource given"
		double amount = 0;
		var network = netid;
		var sum = sumconnectednets == true || sumconnectednets == null;
		if ( sum && nettable[network].cons.Count > 0 )
		{
			foreach ( var v in getConnectedNets( network ) )
			{
				if ( nettable.ContainsKey( v ) && nettable[v].resources != null && nettable[v].resources.ContainsKey( resource ) )
				{
					amount = amount + nettable[v].resources[resource].maxvalue;
				}
			}
		}
		else
		{
			if ( nettable[network].resources.ContainsKey( resource ) )
			{
				amount = nettable[network].resources[resource].maxvalue;
			}
		}
		return amount;
	}

	public double GetNetworkCapacity( object? ent, string? resource, bool? sumconnectednets = null )
	{
		if ( !IsValidEnt( ent ) ) return 0; // , "Not a valid entity"
		if ( resource == null ) return 0; // , "No resource given"
		double amount = 0;
		if ( ent_table.ContainsKey( EntIndexOf( ent ) ) )
		{
			var index = ent_table[EntIndexOf( ent )];
			if ( index.network == 0 )
			{
				if ( index.resources.ContainsKey( resource ) )
				{
					amount = index.resources[resource].maxvalue;
				}
			}
			else
			{
				amount = GetNetNetworkCapacity( index.network, resource, sumconnectednets );
			}
		}
		return amount;
	}

	public RdEntTable GetEntityTable( object? ent )
	{
		var entid = EntIndexOf( ent );
		return ent_table.TryGetValue( entid, out var t ) ? t : new RdEntTable { ent = null };
	}

	public RdNetTable GetNetTable( int netid )
	{
		return nettable.TryGetValue( netid, out var t ) ? t : new RdNetTable { exists = false };
	}

	public void AddProperResourceName( string? resource, string? name )
	{
		if ( resource == null || name == null ) return;
		if ( !resources.Contains( resource ) )
		{
			resources.Add( resource );
		}
		resourcenames[resource] = name;
	}

	public string GetProperResourceName( string? resource )
	{
		if ( resource == null ) return "";
		if ( resourcenames.ContainsKey( resource ) )
		{
			return resourcenames[resource];
		}
		return resource;
	}

	public Dictionary<string, string> GetAllRegisteredResources()
	{
		if ( resourcenames == null || resourcenames.Count < 0 )
		{
			return new();
		}
		return new( resourcenames );
	}

	public List<string> GetRegisteredResources()
	{
		return new( resources );
	}

	public List<int> GetNetworkIDs()
	{
		var ids = new List<int>();
		if ( nettable.Count > 0 )
		{
			foreach ( var (k, v) in nettable )
			{
				if ( !v.clear )
				{
					ids.Add( k );
				}
			}
		}
		return ids;
	}

	/// <summary>RD.PrintDebug(ent): the text the PrintTable of the original prints.</summary>
	public string PrintDebug( object? ent )
	{
		var sb = new System.Text.StringBuilder();
		if ( ent != null )
		{
			if ( IsNodeEnt( ent ) )
			{
				var nettable = GetNetTable( NetIdOf( ent ) );
				PrintNet( sb, nettable );
			}
			else if ( ent is Entity e && e["IsValve"] is true )
			{
				//
			}
			else if ( ent is Entity p && p["IsPump"] is true )
			{
				//
			}
			else
			{
				var enttable = GetEntityTable( ent );
				PrintEnt( sb, enttable );
			}
		}
		var text = sb.ToString();
		if ( text.Length > 0 ) Msg( text );
		return text;
	}

	static void PrintNet( System.Text.StringBuilder sb, RdNetTable t )
	{
		foreach ( var (k, v) in t.resources ) sb.Append( $"resources\t{k}\tvalue={v.value}\tmaxvalue={v.maxvalue}\n" );
		foreach ( var c in t.cons ) sb.Append( $"cons\t{c}\n" );
		sb.Append( $"haschanged\t{t.haschanged}\n" );
	}

	static void PrintEnt( System.Text.StringBuilder sb, RdEntTable t )
	{
		foreach ( var (k, v) in t.resources ) sb.Append( $"resources\t{k}\tvalue={v.value}\tmaxvalue={v.maxvalue}\n" );
		sb.Append( $"network\t{t.network}\n" );
	}

	/*
	-----------------------------------------
	START BEAMS BY MADDOG
	-----------------------------------------
	*/

	//Name: RD.Beam_settings
	//Desc: Sends beam info to the clientside.
	//Args:
	//	beamMaterial -  the material to use (defualt cable/cable2)
	//	beamSize - the size of the beam, design 2
	//	beamColor - the beam color (default: Color(255, 255, 255, 255)
	public void Beam_settings( Entity ent, string? beamMaterial, double? beamSize, WireColor? beamColor )
	{
		//get beam color
		var c = beamColor ?? new WireColor( 255, 255, 255, 255 );
		double beamR = c.R, beamG = c.G, beamB = c.B, beamA = c.A;

		//send beam info to ent/clientside
		ent.SetNWString( "BeamInfo", ( beamMaterial ?? "cable/cable2" ) + ";" + tostring( beamSize ?? 2 ) + ";" + tostring( beamR ) + ";" + tostring( beamG ) + ";" + tostring( beamB ) + ";" + tostring( beamA ) );
	}

	static string tostring( double d ) => d.ToString( System.Globalization.CultureInfo.InvariantCulture );

	//Name: RD.Beam_add
	//Desc: Add a beam to a ent
	//Args:
	//	sEnt: The ent to save the beam to
	//	eEnt: The entity to base the vector off
	//	beamVec: The local vector (based on eEnt) to place the beam
	public void Beam_add( Entity sEnt, Entity eEnt, Vec3? beamVec )
	{
		//get how many beams there currently are
		var iBeam = sEnt.GetNWInt( "Beams" ) + 1;

		//send beam data
		//clicked entity
		sEnt.SetNWEntity( "BeamEnt" + iBeam, eEnt );
		//clicked local vector
		sEnt.SetNWVector( "Beam" + iBeam, beamVec ?? new Vec3( 0, 0, 0 ) );
		//how many beams (points)
		sEnt.SetNWInt( "Beams", iBeam );
	}

	//Name: RD.Beam_switch
	//Desc: Switches the beam settings from one ent to another.
	//Args:
	//	Ent1: The ent to get the current beams from
	//	Ent2: Where to send the beam settings to
	public void Beam_switch( Entity Ent1, Entity Ent2 )
	{
		//transfer beam data
		Ent2.SetNWString( "BeamInfo", Ent1.GetNWString( "BeamInfo" ) );

		//loop through all beams
		for ( int i = 1; i <= Ent1.GetNWInt( "Beams" ); i++ )
		{
			//transfer beam data
			Ent2.SetNWVector( "Beam" + i, Ent1.GetNWVector( "Beam" + i ) );
			Ent2.SetNWEntity( "BeamEnt" + i, Ent1.GetNWEntity( "BeamEnt" + i ) );
		}

		//how many beam points
		Ent2.SetNWInt( "Beams", Ent1.GetNWInt( "Beams" ) );

		//set beams to zero
		Ent1.SetNWInt( "Beams", 0 );
	}

	//Name: RD.Beam_clear
	//Desc: Sets beams to zero to stop from them rendering
	//Args:
	//	ent - the ent to clean the beams from
	public void Beam_clear( Entity ent )
	{
		ent.SetNWInt( "Beams", 0 );
	}

	//Name: Rd.Beam_get_table
	//Desc: Used to return a table of beam info for adv dup support
	//Args:
	//	ent - the ent to get the beam info from
	public void Beam_dup_save( Entity ent )
	{
		//the table to return
		var beamTable = new Dictionary<string, object?>();
		duplicator.ClearEntityModifier( ent, "RDBeamDupeInfo" );

		//amount of beams to draw
		var Beams = ent.GetNWInt( "Beams" );
		beamTable["Beams"] = Beams;

		//if we have beams, then create them
		if ( Beams != 0 )
		{
			//store beam info
			beamTable["BeamInfo"] = ent.GetNWString( "BeamInfo" );

			//loop through all beams
			for ( int i = 1; i <= Beams; i++ )
			{
				//store beam vector
				beamTable["Beam" + i] = ent.GetNWVector( "Beam" + i );
				//store beam entity
				beamTable["BeamEnt" + i] = ent.GetNWEntity( "BeamEnt" + i )?.EntIndex() ?? throw new InvalidOperationException( "attempt to index a nil value" );
			}
		}
		else
		{
			return; //no beams to save
		}

		//store beam table into duplicator
		duplicator.StoreEntityModifier( ent, "RDBeamDupeInfo", beamTable );
	}

	//Name: Rd.Beam_set_table
	//Desc: Sets beams from a table
	//Args:
	//	ent - the ent to get the beam info from
	public void Beam_dup_build( Entity ent, Dictionary<int, Entity> CreatedEntities )
	{
		//exit if no beam dup info
		if ( ent.EntityMods.GetValueOrDefault( "RDBeamDupeInfo" ) is not Dictionary<string, object?> beamTable ) return;

		//transfer beam data
		ent.SetNWString( "BeamInfo", (string)beamTable["BeamInfo"]! );

		//loop through all beams
		var Beams = Convert.ToInt32( beamTable["Beams"] );
		for ( int i = 1; i <= Beams; i++ )
		{
			//transfer beam data
			ent.SetNWVector( "Beam" + i, (Vec3)beamTable["Beam" + i]! );
			ent.SetNWEntity( "BeamEnt" + i, Created( CreatedEntities, beamTable["BeamEnt" + i] ) );
		}

		//how many beam points
		ent.SetNWInt( "Beams", Beams );
	}

	/*
	-----------------------------------------
	END BEAMS BY MADDOG
	-----------------------------------------
	*/

	//Alternate use code--
	int hookcount = 0;
	/// <summary>This is essentially a controlled ent_fire...I probably overcomplicated it a fuckton right there just too add in that 4th argument. T_T</summary>
	public void InputFromClientMenu( Entity ply, string cmd, string[] args )
	{
		var ent = args.Length > 0 && int.TryParse( args[0], out var idx ) ? ents.GetByIndex( idx ) : null;
		if ( ent == null || ( SourceMath.Distance( ent.GetPos(), ply.GetPos() ) > 750 ) ) { ply.ChatPrint( "You cannot perform that action." ); return; }
		if ( ent["InputsBeingTriggered"] is not Dictionary<string, Dictionary<string, object?>> trig ) { trig = new(); ent["InputsBeingTriggered"] = trig; }
		var input = args[1];
		if ( !trig.ContainsKey( input ) ) trig[input] = new();
		var T = trig[input];
		var valuez = args.Length > 2 ? args[2] : null;
		var arg4 = args.Length > 3 ? args[3] : null;
		if ( arg4 != null && T.GetValueOrDefault( "bool" ) is true && T.GetValueOrDefault( "value" ) is string tv && tv == valuez && T.GetValueOrDefault( "EndTime" ) is double et && et == gmod_CurTime() + tonumber( arg4 ) ) return;
		if ( T.GetValueOrDefault( "hooknum" ) != null ) hook.Remove( "Think", "ButtonHoldThinkNumber" + T["hooknum"] );
		if ( arg4 == null || ( arg4 != null && tonumber( arg4 ) == 0 ) )
		{
			ent.TriggerInput( input, tonumber( valuez ) );
		}
		else if ( tonumber( arg4 ) == -1 )
		{
			hook.Add( "Think", "ButtonHoldThinkNumber" + hookcount, a => { if ( ent != null && ent.IsValid() ) ent.TriggerInput( input, tonumber( valuez ) ); return null; } );
			T["bool"] = true;
			T["value"] = valuez;
			T["hooknum"] = hookcount;
			T["EndTime"] = 0.0;
			hookcount = hookcount + 1;
		}
		else
		{
			hook.Add( "Think", "ButtonHoldThinkNumber" + hookcount, a => { if ( ent != null && ent.IsValid() ) ent.TriggerInput( input, tonumber( valuez ) ); return null; } );
			T["bool"] = true;
			T["value"] = valuez;
			T["hooknum"] = hookcount;
			T["EndTime"] = gmod_CurTime() + tonumber( arg4 );
			timer.Simple( tonumber( arg4 ), () => { hook.Remove( "Think", "ButtonHoldThinkNumber" + hookcount ); T["bool"] = false; } );
			hookcount = hookcount + 1;
		}
	}

	static double gmod_CurTime() => CurTime();

	public void SwapUsage( Entity ply, string cmd, string[] args )
	{
		if ( ply["useaction"] is not bool ) ply["useaction"] = false;
		ply["useaction"] = !(bool)ply["useaction"]!;
	}
}
