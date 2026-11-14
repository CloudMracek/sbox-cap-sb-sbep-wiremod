using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;

namespace Wire.Space;

/// <summary>The data of a cache entry "entity_<entid>" / "network_<netid>" (the `data` table of AddEntityToCache / AddNetworkToCache); an empty one is the `{}` the getters answer.</summary>
public sealed class RdCacheData
{
	public int entid, netid, network;
	public Dictionary<string, RdResource>? resources;
	public List<int>? cons;
	/// <summary>False for the `{}` of `data or {}` (table.Count(data) == 0).</summary>
	public bool exists = true;

	/// <summary>The table as PrintTable shows it.</summary>
	public Dictionary<string, object?> ToTable()
	{
		var t = new Dictionary<string, object?>();
		if ( !exists ) return t;
		if ( cons != null ) { t["netid"] = (double)netid; t["cons"] = cons.Select( c => (object?)(double)c ).ToList(); }
		else { t["entid"] = (double)entid; t["network"] = (double)network; }
		if ( resources != null )
		{
			var r = new Dictionary<string, object?>();
			foreach ( var (k, v) in resources )
			{
				var rr = new Dictionary<string, object?> { ["value"] = v.value, ["maxvalue"] = v.maxvalue };
				if ( cons != null ) { rr["localvalue"] = v.localvalue; rr["localmaxvalue"] = v.localmaxvalue; }
				r[k] = rr;
			}
			t["resources"] = r;
		}
		return t;
	}
}

/// <summary>
/// lua/caf/addons/client/resourcedistribution.lua. The `RD` table of the client Custom Addon Framework, one per world (<see cref="Of"/>).
/// The server file is ResourceDistributionServer.cs (class RD). The globals of this file (RD_OverLay_Distance, RD_OverLay_Mode, beamMat)
/// are fields of the instance, reached by the cl_init.lua files through <see cref="CurrentOrNull"/>.
/// </summary>
public sealed class RdClient : CafAddon
{
	public static string Key = "caf.RD.client";

	/// <summary>The client RD table of a world; the world's client CAF (cl_caf_autostart) has included this file.</summary>
	public static RdClient Of( WireWorld w )
	{
		CAF2.OfClient( w );
		return (RdClient)w.Globals[Key];
	}

	/// <summary>The client RD of the world being run, null while the file has not been included (a nil global in the Lua).</summary>
	public static RdClient? CurrentOrNull => GmodWorld.Current.Wire.Globals.TryGetValue( Key, out var o ) ? (RdClient)o : null;

	/// <summary>The include of caf/addons/client/resourcedistribution.lua: the chunk of the file, run once per world by the client CAF.</summary>
	public static void Include( CAF2 caf )
	{
		var w = GmodWorld.Current.Wire;
		var rd = new RdClient();
		w.Globals[Key] = rd;
		rd.Chunk( caf );
	}

	// local RD = {}
	//local nettable = {};
	//local ent_table = {};
	Dictionary<string, string> resourcenames = new(); // local resourcenames = {}
	List<string> resources = new(); // local resources = {}
	bool status = false; // local status = false

	cache.list rd_cache = null!; // local rd_cache = cache.create(1, false) --Store data for 1 second

	//local functions

	/// <summary>RD_OverLay_Distance (global)</summary>
	public ConVar RD_OverLay_Distance = null!;
	/// <summary>RD_OverLay_Mode (global)</summary>
	public ConVar RD_OverLay_Mode = null!;
	ConVar client_chosen_number = null!; // local client_chosen_number
	ConVar client_chosen_hold = null!; // local client_chosen_hold

	CAF2 CAF = null!;
	ConVar dev = null!; // local dev = GetConVar("developer")

	/// <summary>beamMat (global): holds the materials</summary>
	public Dictionary<string, MaterialRef> beamMat = new();
	MaterialRef xbeam = null!; // local xbeam = Material("cable/xbeam")

	void Chunk( CAF2 CAF )
	{
		this.CAF = CAF;
		rd_cache = cache.create( 1, false ); //Store data for 1 second

		RD_OverLay_Distance = CreateClientConVar( "rd_overlay_distance", "512", false, false );
		RD_OverLay_Mode = CreateClientConVar( "rd_overlay_mode", "-1", false, false );
		client_chosen_number = CreateClientConVar( "number_to_send", "1", false, false );
		client_chosen_hold = CreateClientConVar( "number_to_hold", "0", false, false );

		//----------NetTable functions
		// (CreateNetTable and every usermessage of the nettable / ent_table family are commented out in the Lua)

		usermessage.Hook( "RD_ClearNets", ClearNets );

		dev = GetConVar( "developer" );
		net.Receive( "RD_Entity_Data", AddEntityToCache );
		net.Receive( "RD_Network_Data", AddNetworkToCache );

		//end local functions

		CAF.RegisterAddon( "Resource Distribution", this, 1 ); // (the Lua passes the string "1")

		list.Add( "BeamMaterials", "cable/rope_icon" );
		list.Add( "BeamMaterials", "cable/cable2" );
		list.Add( "BeamMaterials", "cable/xbeam" );
		list.Add( "BeamMaterials", "cable/redlaser" );
		list.Add( "BeamMaterials", "cable/blue_elec" );
		list.Add( "BeamMaterials", "cable/physbeam" );
		list.Add( "BeamMaterials", "cable/hydra" );

		//holds the materials
		beamMat = new();

		foreach ( var mat in list.GetAdded( "BeamMaterials" ) )
		{
			beamMat[(string)mat!] = Material( (string)mat! );
		}

		xbeam = Material( "cable/xbeam" );

		usermessage.Hook( "RD_AddInputToMenu", RecieveInputs );
	}

	//[[
	//	umsg.Start("RD_ClearNets")
	//		umsg.End()
	//]]
	void ClearNets( UserMessage um )
	{
		//nettable = {}
		//ent_table = {}
		rd_cache.clear();
	}

	//[[
	//umsg.Start("RD_Entity_Data", ply)
	//	umsg.Short(entid) --send key to update
	//	umsg.Short(rddata.network) --send network used in entity
	//	... (the resources: umsg.String(l) umsg.Long(w.maxvalue) umsg.Long(w.value))
	//umsg.End()
	//]]

	static bool ReadBool()
	{
		return net.ReadBit(); // net.ReadBit() == 1
	}

	static int ReadShort()
	{
		return net.ReadInt( 16 );
	}

	static int ReadLong()
	{
		return net.ReadInt( 32 );
	}

	void AddEntityToCache( int nrofbytes )
	{
		if ( dev.GetBool() ) print( "RD_Entity_Data #", nrofbytes, " bytes received" );
		var data = new RdCacheData();

		data.entid = ReadShort(); //Key
		var up_to_date = ReadBool();
		if ( up_to_date )
		{
			rd_cache.update( "entity_" + tostring( data.entid ) );
		}
		data.network = ReadShort(); //network key

		data.resources = new();
		var nr_of_resources = ReadShort();
		if ( nr_of_resources > 0 )
		{
			//print("nr_of_sources", nr_of_resources)
			string resource;
			int maxvalue;
			int value;
			for ( int i = 1; i <= nr_of_resources; i++ )
			{
				//print(i)
				resource = net.ReadString();
				maxvalue = ReadLong();
				value = ReadLong();

				data.resources[resource] = new RdResource { value = value, maxvalue = maxvalue };
			}
		}

		rd_cache.add( "entity_" + tostring( data.entid ), data );
	}

	//[[
	//umsg.Start("RD_Network_Data", ply)
	//		umsg.Short(netid) --send key to update
	//		... (the resources, then the connections: umsg.Short(w))
	//umsg.End()
	//]]

	void AddNetworkToCache( int nrofbytes )
	{
		if ( dev.GetBool() ) print( "RD_Network_Data #", nrofbytes, " bytes received" );
		var data = new RdCacheData();

		data.netid = ReadShort(); //network key
		var up_to_date = ReadBool();
		if ( up_to_date )
		{
			rd_cache.update( "network_" + tostring( data.netid ) );
		}

		data.resources = new();
		var nr_of_resources = ReadShort();
		if ( nr_of_resources > 0 )
		{
			//print("nr_of_sources", nr_of_resources)
			string resource;
			int maxvalue;
			int value;
			int localmaxvalue;
			int localvalue;
			for ( int i = 1; i <= nr_of_resources; i++ )
			{
				//print(i)
				resource = net.ReadString();
				maxvalue = ReadLong();
				value = ReadLong();
				localmaxvalue = ReadLong();
				localvalue = ReadLong();

				data.resources[resource] = new RdResource { value = value, maxvalue = maxvalue, localvalue = localvalue, localmaxvalue = localmaxvalue };
			}
		}

		data.cons = new();
		var nr_of_cons = ReadShort();
		if ( nr_of_cons > 0 )
		{
			//print("nr_of_cons", nr_of_cons)
			for ( int i = 1; i <= nr_of_cons; i++ )
			{
				//print(i)
				var con = ReadShort(); // `con` is a global in the Lua
				data.cons.Add( con ); // table.insert(data.cons, con)
			}
		}

		rd_cache.add( "network_" + tostring( data.netid ), data );
	}

	static string tostring( int i ) => Lua.Num( i );

	//The Class
	/*
		The Constructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Construct()
	{
		status = true;
		return (true, null);
		//return false , "No Implementation yet"
	}

	/*
		The Destructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Destruct()
	{
		status = false;
		return (true, null);
		//return false , "No Implementation yet"
	}

	/*
		Get the required Addons for this Addon Class
	*/
	public override List<string> GetRequiredAddons()
	{
		return new();
	}

	/*
		Get the Boolean Status from this Addon Class
	*/
	public override bool GetStatus()
	{
		return status;
	}

	/*
		Get the Version of this Custom Addon Class
	*/
	public override (double Version, string Str) GetVersion()
	{
		return (3.1, "Alpha");
	}

	bool? isuptodatecheck; // local isuptodatecheck;
	/*
		Update check
	*/
	public void IsUpToDate( Action<bool> callBackfn )
	{
		if ( !CAF.HasInternet )
		{
			return;
		}
		if ( isuptodatecheck != null )
		{
			callBackfn( isuptodatecheck.Value );
			return;
		}
		//[[http.Get("http://www.snakesvx.net/versions/rd.txt","",
		//	function(html,size)
		//		local version = tonumber(html);
		//		if(version) then
		//			local latest = version;
		//			if(latest > RD.GetVersion()) then
		//				isuptodatecheck = false;
		//				callBackfn(false)
		//			else
		//				isuptodatecheck = true;
		//				callBackfn(true)
		//			end
		//		end
		//	end
		//); ]]
	}

	/*
		Get any custom options this Custom Addon Class might have
	*/
	public override Dictionary<string, CafExtraOption> GetExtraOptions()
	{
		return new();
	}

	/*
		Gets a menu from this Custom Addon Class
	*/
	public override bool HasGetMenu => true;
	public override Dictionary<string, Dictionary<string, object?>> GetMenu( string? menutype = null, string? menuname = null ) //Name is nil for main menu, String for others
	{
		var data = new Dictionary<string, Dictionary<string, object?>>();
		return data;
	}

	/*
		Get the Custom String Status from this Addon Class
	*/
	public override string GetCustomStatus()
	{
		return ""; // return ; --CAF.GetLangVar("Not Implemented Yet")  (nil)
	}

	/*
		Returns a table containing the Description of this addon
	*/
	public override List<string>? GetDescription()
	{
		return new()
		{
			"Resource Distribution",
			"",
			"",
		};
	}

	//[[ Shared stuff ]]

	//TODO UPDATE FROM HERE

	//RD.GetEntityTable(ent)
	//RD.GetNetTable(netid)

	public (double Amount, string? Msg) GetNetResourceAmount( int netid, string? resource )
	{
		if ( resource == null ) return (0, "No resource given");
		var data = GetNetTable( netid );
		if ( !data.exists ) return (0, "Not a valid network");
		if ( data.resources == null || data.resources.Count == 0 ) return (0, "No resources available");
		if ( !data.resources.ContainsKey( resource ) ) return (0, "Resource not available");

		double amount = 0;
		amount = data.resources[resource].value;
		return (amount, null);
	}

	public (double Amount, string? Msg) GetResourceAmount( Entity? ent, string? resource )
	{
		if ( !IsValid( ent ) ) return (0, "Not a valid entity");
		if ( resource == null ) return (0, "No resource given");
		var data = GetEntityTable( ent! );
		if ( data.resources == null || data.resources.Count == 0 ) return (0, "No resources available");
		if ( !data.resources.ContainsKey( resource ) ) return (0, "Resource not available");

		double amount = 0;
		amount = data.resources[resource].value;
		return (amount, null);
	}

	public (double Amount, string? Msg) GetNetNetworkCapacity( int netid, string? resource )
	{
		if ( resource == null ) return (0, "No resource given");
		var data = GetNetTable( netid );
		if ( !data.exists ) return (0, "Not a valid network");
		if ( data.resources == null || data.resources.Count == 0 ) return (0, "No resources available");
		if ( !data.resources.ContainsKey( resource ) ) return (0, "Resource not available");

		double amount = 0;
		amount = data.resources[resource].maxvalue;
		return (amount, null);
	}

	public (double Amount, string? Msg) GetNetworkCapacity( Entity? ent, string? resource )
	{
		if ( !IsValid( ent ) ) return (0, "Not a valid entity");
		if ( resource == null ) return (0, "No resource given");
		var data = GetEntityTable( ent! );
		if ( !data.exists ) return (0, "Not a valid network");
		if ( data.resources == null || data.resources.Count == 0 ) return (0, "No resources available");
		if ( !data.resources.ContainsKey( resource ) ) return (0, "Resource not available");

		double amount = 0;
		if ( data.resources.ContainsKey( resource ) )
		{
			amount = data.resources[resource].maxvalue;
		}
		return (amount, null);
	}

	readonly Dictionary<string, double> requests = new(); // local requests = {}
	const double ttl = 0.2; //Wait 0.2 second before doing a new request

	public RdCacheData GetEntityTable( Entity ent )
	{
		var entid = ent.EntIndex();
		var id = "entity_" + tostring( entid );
		var (data, needs_update) = rd_cache.get( id );
		if ( data == null || needs_update )
		{
			if ( !requests.TryGetValue( id, out var req ) || req < CurTime() )
			{
				//Do (new) request
				requests[id] = CurTime() + ttl;
				// RunConsoleCommand("RD_REQUEST_RESOURCE_DATA", "ENT", entid, needs_update and "UPDATE"): `false` is no argument for the console
				if ( needs_update ) RunConsoleCommand( "RD_REQUEST_RESOURCE_DATA", "ENT", tostring( entid ), "UPDATE" );
				else RunConsoleCommand( "RD_REQUEST_RESOURCE_DATA", "ENT", tostring( entid ) );
			}
		}
		//PrintTable(data)
		return data as RdCacheData ?? new RdCacheData { exists = false };
	}

	public RdCacheData GetNetTable( int netid )
	{
		var id = "network_" + tostring( netid );
		var (data, needs_update) = rd_cache.get( id );
		if ( data == null || needs_update )
		{
			if ( !requests.TryGetValue( id, out var req ) || req < CurTime() )
			{
				//Do (new) request
				requests[id] = CurTime() + ttl;
				if ( needs_update ) RunConsoleCommand( "RD_REQUEST_RESOURCE_DATA", "NET", tostring( netid ), "UPDATE" );
				else RunConsoleCommand( "RD_REQUEST_RESOURCE_DATA", "NET", tostring( netid ) );
			}
		}
		return data as RdCacheData ?? new RdCacheData { exists = false };
	}

	//TODO UPDATE TO HERE

	public void AddProperResourceName( string? resource, string? name )
	{
		if ( resource == null || name == null ) return;
		if ( !table.HasValue( resources, resource ) )
		{
			resources.Add( resource ); // table.insert(resources, resource)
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
		return new Dictionary<string, string>( resourcenames );
	}

	public List<string> GetRegisteredResources()
	{
		return new List<string>( resources );
	}

	public void PrintDebug( Entity? ent )
	{
		if ( ent != null )
		{
			if ( ent is IRdNode node )
			{
				var nettable = GetNetTable( node.netid );
				PrintTable( nettable.ToTable() );
			}
			else if ( ent["IsValve"] is true )
			{
				//
			}
			else if ( ent["IsPump"] is true )
			{
				//
			}
			else
			{
				var enttable = GetEntityTable( ent );
				PrintTable( enttable.ToTable() );
			}
		}
	}

	//-----------------------------------------
	//START BEAMS BY MADDOG
	//-----------------------------------------

	// Desc: draws beams on ents
	public void Beam_Render( Entity ent )
	{
		//get the number of beams to use
		var intBeams = ent.GetNWInt( "Beams" );

		//if we have beams, then create them
		if ( intBeams != 0 )
		{
			//make some vars we are about to use
			var start = ent.GetNWVector( "Beam1" );
			var scroll = CurTime() * 0.5;

			//get beam info and explode into a table
			var beamInfo = StringExplode( ";", ent.GetNWString( "BeamInfo" ) );

			//get beam info from table (1: beamMaterial 2: beamSize 3: beamR 4: beamG 5: beamB 6: beamAlpha)
			// (a field is a string in the Lua and a number where the engine takes it; a missing one takes the default)
			double N( int i, double def ) => i < beamInfo.Length ? tonumber( beamInfo[i] ) ?? 0 : def;
			var beamMaterial = beamMat.TryGetValue( beamInfo[0], out var bm ) ? bm : xbeam;
			var beamSize = N( 1, 2 );
			var color = Color( N( 2, 255 ), N( 3, 255 ), N( 4, 255 ), N( 5, 255 ) );

			// set material
			render.SetMaterial( beamMaterial );
			render.StartBeam( intBeams ); //how many links (points) the beam has

			//loop through all beams
			for ( int i = 1; i <= intBeams; i++ )
			{
				//get beam data
				var beam = ent.GetNWVector( "Beam" + tostring( i ) );
				var bent = ent.GetNWEntity( "BeamEnt" + tostring( i ) ); // `local beam, ent = ...`: this `ent` shadows the argument in the loop body

				//if no beam break for statement
				if ( bent == null || !bent.IsValid() )
				{
					// ent:SetNWInt("Beams", 0) on the shadowing (invalid) entity: NULL answers every call, nothing is set
					bent?.SetNWInt( "Beams", 0 );
					break;
				}

				//get beam world vector
				var pos = bent.LocalToWorld( beam );

				//update scroll
				scroll = scroll - (pos - start).Length / 10;

				// add point
				render.AddBeam( pos, beamSize, scroll, color );

				//reset start postion
				start = pos;
			}

			//beam done
			render.EndBeam();
		}
	}
	//-----------------------------------------
	//END BEAMS BY MADDOG
	//-----------------------------------------

	//Alternate Use Code--

	void GenUseMenu( Entity ent )
	{
		var Inputs = (List<object?>)ent["Inputs"]!;
		var SmallFrame = vgui.Create( "DFrame" );
		SmallFrame.SetPos( (ScrW() / 2) - 110, (ScrH() / 2) - 100 );
		SmallFrame.SetSize( 220, (Inputs.Count * 40) + 90 );
		SmallFrame.SetTitle( ent is Ent.BaseRd3Entity b ? b.PrintName : (string?)ent["PrintName"] ?? "" );

		double ypos = 30;

		var HoldSlider = vgui.Create( "DNumSlider", SmallFrame );
		HoldSlider.SetPos( 10, ypos );
		HoldSlider.SetSize( 200, 30 );
		HoldSlider.SetText( "Time to Hold:" );
		HoldSlider.SetMin( 0 );
		HoldSlider.SetMax( 10 );
		HoldSlider.SetDecimals( 1 );
		HoldSlider.SetConVar( "number_to_hold" );

		ypos = ypos + 40;
		foreach ( var v0 in Inputs.ToArray() )
		{
			var v = (string)v0!;
			var NumSliderThingy = vgui.Create( "DNumSlider", SmallFrame );
			NumSliderThingy.SetPos( 10, ypos );
			NumSliderThingy.SetSize( 120, 30 );
			NumSliderThingy.SetText( v + " :" );
			NumSliderThingy.SetMin( 0 );
			NumSliderThingy.SetMax( 10 );
			NumSliderThingy.SetDecimals( 0 );
			NumSliderThingy.SetConVar( "number_to_send" );

			var SendButton = vgui.Create( "DButton", SmallFrame );
			SendButton.SetPos( 140, ypos );
			SendButton.SetText( "Send Command" );
			SendButton.SizeToContents();
			SendButton.DoClick = _ =>
			{
				RunConsoleCommand( "send_input_selection_to_server", Lua.Num( (double)ent["serverindex"]! ), v, Lua.Num( client_chosen_number.GetInt() ), Lua.Num( client_chosen_hold.GetFloat() ) );
			};

			ypos = ypos + 40;
		}

		SmallFrame.MakePopup();
	}

	void RecieveInputs( UserMessage um )
	{
		var last = um.ReadBool();
		var input = um.ReadString();
		var index = um.ReadShort();
		var ent = ents.GetByIndex( index )!;
		ent["serverindex"] = (double)index;
		if ( ent["Inputs"] == null ) ent["Inputs"] = new List<object?>();
		var Inputs = (List<object?>)ent["Inputs"]!;
		if ( !table.HasValue( Inputs, input ) ) table.insert( Inputs, input );
		if ( last )
		{
			GenUseMenu( ent );
		}
	}
}
