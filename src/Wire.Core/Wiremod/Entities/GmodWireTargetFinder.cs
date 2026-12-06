using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_target_finder.lua, whole, in the order of the Lua file.
// `tab` of the Lua (self:GetTable()) is the entity itself here: the fields are C# members under the Lua names, and the functions the Lua calls
// as tab.F(self, ...) are the methods F of the class.

public class GmodWireTargetFinder : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireTargetFinder()
	{
		PrintName = "Wire Target Finder";
		WireDebugName = "Target Finder";
	}

	// if CLIENT then return end

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		Inputs = WireLib.CreateInputs( this, new[] { "Hold", "Ignore [ARRAY]" } );
		Outputs = WireLib.CreateSpecialOutputs( this, new[] { "Out" }, new string?[] { "ENTITY" } );
	}

	// local MaxBogeys = GetConVar("wire_target_finders_maxbogeys")
	// local MaxTargets = GetConVar("wire_target_finders_maxtargets")
	static ConVar MaxBogeysCvar => GetConVar( "wire_target_finders_maxbogeys" );
	static ConVar MaxTargetsCvar => GetConVar( "wire_target_finders_maxtargets" );

	// the fields Setup merges into the table (the duplicator keys)
	public object? range, players, npcs, npcname, beacons, hoverballs, thrusters, props, propmodel, vehicles, playername, steamname, colorcheck, colortarget;
	public object? pcolR, pcolG, pcolB, pcolA, casesen, rpgs, painttarget, minrange, maxtargets, maxbogeys, notargetowner, notownersstuff, checkbuddylist, onbuddylist, entity;

	public double MaxRange, MinRange;
	public bool TargetPlayer, NoTargetOwner, NoTargetOwnersStuff, TargetNPC, TargetBeacon, TargetHoverballs, TargetThrusters, TargetProps, TargetVehicles;
	public bool ColorCheck, ColorTarget, CaseSen, TargetRPGs, CheckBuddyList, OnBuddyList, PaintTarget;
	public string? NPCName, PropModel, PlayerName, SteamName, EntFil;
	public double? PcolR, PcolG, PcolB, PcolA;
	public int? MaxTargets;
	public int MaxBogeys;

	public Dictionary<int, Entity?>? SelectedTargets;
	public Dictionary<int, int>? SelectedTargetsSel;
	public Selector_? Selector;
	public List<Entity>? Bogeys;
	public Dictionary<int, bool>? InRange;
	public HashSet<Entity>? Ignored;
	public WireColor? WireTargetOldColor;

	/// <summary>tab.Selector = { Next = {}, Prev = {}, Hold = {} }</summary>
	public sealed class Selector_
	{
		public Dictionary<string, int> Next = new(), Prev = new(), Hold = new();
	}

	static string? S( object? v ) => v as string;
	static bool B( object? v ) => Lua.Truthy( v );
	static double? N( object? v ) => Lua.ToNumber( v );

	public void Setup( object? maxrange, object? players, object? npcs, object? npcname, object? beacons, object? hoverballs, object? thrusters, object? props, object? propmodel, object? vehicles, object? playername, object? casesen, object? rpgs, object? painttarget, object? minrange, object? maxtargets, object? maxbogeys, object? notargetowner, object? entity, object? notownersstuff, object? steamidfilter, object? colorcheck, object? colortarget, object? pcolR, object? pcolG, object? pcolB, object? pcolA, object? checkbuddylist, object? onbuddylist )
	{
		// For dupe support
		// table.Merge(tab, { range = maxrange, ... })
		this.range = maxrange;
		this.players = players;
		this.npcs = npcs;
		this.npcname = npcname;
		this.beacons = beacons;
		this.hoverballs = hoverballs;
		this.thrusters = thrusters;
		this.props = props;
		this.propmodel = propmodel;
		this.vehicles = vehicles;
		this.playername = playername;
		this.steamname = steamidfilter;
		this.colorcheck = colorcheck;
		this.colortarget = colortarget;
		this.pcolR = pcolR;
		this.pcolG = pcolG;
		this.pcolB = pcolB;
		this.pcolA = pcolA;
		this.casesen = casesen;
		this.rpgs = rpgs;
		this.painttarget = painttarget;
		this.minrange = minrange;
		this.maxtargets = maxtargets;
		this.maxbogeys = maxbogeys;
		this.notargetowner = notargetowner;
		this.notownersstuff = notownersstuff;
		this.checkbuddylist = checkbuddylist;
		this.onbuddylist = onbuddylist;
		this.entity = entity;

		MaxRange = N( maxrange ) ?? 10;
		MinRange = N( minrange ) ?? 1;
		TargetPlayer = B( players );
		NoTargetOwner = B( notargetowner );
		NoTargetOwnersStuff = B( notownersstuff );
		TargetNPC = B( npcs );
		NPCName = S( npcname );
		TargetBeacon = B( beacons );
		TargetHoverballs = B( hoverballs );
		TargetThrusters = B( thrusters );
		TargetProps = B( props );
		PropModel = S( propmodel );
		TargetVehicles = B( vehicles );
		PlayerName = S( playername );
		SteamName = S( steamidfilter );
		ColorCheck = B( colorcheck );
		ColorTarget = B( colortarget );
		PcolR = N( pcolR );
		PcolG = N( pcolG );
		PcolB = N( pcolB );
		PcolA = N( pcolA );
		CaseSen = B( casesen );
		TargetRPGs = B( rpgs );
		EntFil = S( entity );
		CheckBuddyList = B( checkbuddylist );
		OnBuddyList = B( onbuddylist );
		PaintTarget = B( painttarget );
		MaxTargets = (int)math.floor( math.Clamp( N( maxtargets ) ?? 1, 1, MaxTargetsCvar.GetInt() ) );
		MaxBogeys = (int)math.floor( math.Clamp( N( maxbogeys ) ?? 1, MaxTargets.Value, MaxBogeysCvar.GetInt() ) );

		if ( SelectedTargets != null ) // Unpaint before clearing
		{
			foreach ( var ent in new List<Entity?>( SelectedTargets.Values ) )
			{
				TargetPainter( ent, false );
			}
		}

		SelectedTargets = new();
		SelectedTargetsSel = new();

		var AdjOutputs = new List<string>();
		var AdjOutputsT = new List<string?>();

		for ( var i = 1; i <= MaxTargets; i++ )
		{
			var i_string = Lua.Num( i );
			AdjOutputs.Add( i_string );
			AdjOutputsT.Add( "NORMAL" );
			AdjOutputs.Add( i_string + "_Ent" );
			AdjOutputsT.Add( "ENTITY" );
		}

		Outputs = WireLib.AdjustSpecialOutputs( this, AdjOutputs, AdjOutputsT );

		Selector = new Selector_();

		var AdjInputs = new List<string>();

		for ( var i = 1; i <= MaxTargets; i++ )
		{
			var i_string = Lua.Num( i );
			var inputnext = i_string + "-NextTarget";
			var inputhold = i_string + "-HoldTarget";
			Selector.Next[inputnext] = i;

			AdjInputs.Add( inputnext );
			AdjInputs.Add( inputhold );
		}

		AdjInputs.Add( "Hold" );
		AdjInputs.Add( "Ignore [ARRAY]" );

		Inputs = WireLib.AdjustInputs( this, AdjInputs );
	}

	/// <summary>self.Inputs[name].Value as a number, null when the input does not exist (`inputs[name] and inputs[name].Value > 0`).</summary>
	double? InValue( string name ) => Inputs != null && Inputs.TryGetValue( name, out var p ) && p is Dictionary<string, object?> d ? Lua.ToNumber( d["Value"] ) : null;

	public override void TriggerInput( string name, object? value )
	{
		if ( name == "Ignore" )
		{
			var ignored_hash = new HashSet<Entity>();
			Ignored = ignored_hash;

			foreach ( var ent in (System.Collections.IEnumerable)value! )
			{
				if ( ent is Entity e ) ignored_hash.Add( e );
			}
		}
		else
		{
			var select_next = Selector!.Next.TryGetValue( name, out var sn ) ? sn : (int?)null;

			if ( N( value ) > 0 && select_next != null )
			{
				SelectorNext( select_next.Value );
			}
		}
	}

	/// <summary>local ch = 1; if inputs and inputs.Target.SrcId then ch = tonumber(inputs.Target.SrcId) end: null is the nil a non-numeric SrcId gives.</summary>
	static double? BeaconChannel( Entity sensor )
	{
		double? ch = 1;
		var inputs = sensor.Inputs;

		if ( inputs != null && ((Dictionary<string, object?>)inputs["Target"]!).TryGetValue( "SrcId", out var srcId ) && Lua.Truthy( srcId ) )
		{
			ch = Lua.ToNumber( srcId );
		}
		return ch;
	}
	/// <summary>selected_targets[ch]: only a whole number can be a key the Lua stored at.</summary>
	Entity? Selected( double? ch ) => ch is { } c && c == System.Math.Floor( c ) && SelectedTargets!.TryGetValue( (int)c, out var s ) ? s : null;

	public Vec3 GetBeaconPos( Entity sensor )
	{
		var ch = BeaconChannel( sensor );

		var selected_targets = SelectedTargets!;
		var selected = Selected( ch );

		if ( selected != null )
		{
			if ( !selected.IsValid() )
			{
				selected_targets.Remove( (int)ch!.Value );
				WireLib.TriggerOutput( this, Lua.Num( ch.Value ), 0.0 );
				return sensor.GetPos();
			}

			return selected.GetPos();
		}

		return sensor.GetPos();
	}

	public Vec3 GetBeaconVelocity( Entity sensor )
	{
		var ch = BeaconChannel( sensor );

		var selected_targets = SelectedTargets!;
		var selected = Selected( ch );

		if ( selected != null )
		{
			if ( !selected.IsValid() )
			{
				selected_targets.Remove( (int)ch!.Value );
				WireLib.TriggerOutput( this, Lua.Num( ch.Value ), 0.0 );
				return sensor.GetVelocity();
			}

			return selected.GetVelocity();
		}

		return sensor.GetVelocity();
	}


	public void SelectorNext( int ch )
	{
		var bogeys = Bogeys;

		if ( bogeys != null && bogeys.Count > 0 )
		{
			var selected_targets_sel = SelectedTargetsSel!;
			if ( !selected_targets_sel.ContainsKey( ch ) ) selected_targets_sel[ch] = 1;

			var sel = selected_targets_sel[ch];
			if ( sel > bogeys.Count ) sel = 1;

			var paint_target = PaintTarget;
			var selected_targets = SelectedTargets!;
			selected_targets.TryGetValue( ch, out var target );

			if ( target != null && target.IsValid() )
			{
				if ( paint_target ) TargetPainter( target, false );
				bogeys.Add( target ); // Put old target back

				target = TableRemove( bogeys, sel ); // Pull next target
				selected_targets[ch] = target;

				if ( paint_target ) TargetPainter( selected_targets[ch], true );
			}
			else
			{
				selected_targets[ch] = TableRemove( bogeys, sel ); // Pull next target
				if ( paint_target ) TargetPainter( selected_targets[ch], true );
			}

			selected_targets_sel[ch] = sel + 1;

			// Put the channel on hold so it wont change in the next scan
			((Dictionary<string, object?>)Inputs![ch + "-HoldTarget"]!)["Value"] = 1.0;

			var ch_string = Lua.Num( ch );
			WireLib.TriggerOutput( this, ch_string, 1.0 );
			WireLib.TriggerOutput( this, ch_string + "_Ent", selected_targets[ch] );
		}
	}

	/// <summary>table.remove(t, pos): the element at the 1-based pos, the ones above it move down; nil when pos is past the end.</summary>
	static Entity? TableRemove( List<Entity> t, int pos )
	{
		if ( pos < 1 || pos > t.Count ) return null;
		var v = t[pos - 1];
		t.RemoveAt( pos - 1 );
		return v;
	}

	//function ENT:SelectorPrev(ch) end --TODO if needed

	public bool FindColor( Entity contact )
	{
		if ( !ColorCheck ) return true;
		var color = contact.GetColor();

		if ( color.R == PcolR && color.G == PcolG && color.B == PcolB && color.A == PcolA )
		{
			return ColorTarget;
		}
		else
		{
			return !ColorTarget;
		}
	}

	public bool CheckTheBuddyList( Entity ply )
	{
		if ( !CPPI || !CheckBuddyList ) return true;

		var owner = GetPlayer();
		// GAP: owner:IsValid() on a nil owner is a Lua error; a finder without a player counts as an invalid owner here.
		if ( owner == null || !owner.IsValid() ) return false;

		var friends = owner.CPPIGetFriends();

		if ( friends != null ) // istable(friends)
		{
			foreach ( var friend in friends )
			{
				if ( friend == ply )
				{
					return OnBuddyList;
				}
			}
		}

		return !OnBuddyList;
	}

	// Like the old FindInValue but without string.find() and for multiple values split by either a space or a comma.
	static bool isOneOf( object? value, object? values_str, bool case_sensitive = false )
	{
		if ( value is not string || values_str is not string ) return false;
		var v = (string)value;
		var vs = (string)values_str;
		if ( vs == "" ) return true; // Why :/

		if ( !case_sensitive )
		{
			v = Lua.Lower( v );
			vs = Lua.Lower( vs );
		}

		foreach ( var possible in vs.Split( new[] { ',', ' ' }, System.StringSplitOptions.RemoveEmptyEntries ) ) // values_str:gmatch("[^, ]+")
		{
			if ( possible == v ) return true;
		}
		return false;
	}

	bool CheckPlayers( Entity contact )
	{
		if ( NoTargetOwner && GetPlayer() == contact ) return false;
		if ( !isOneOf( contact.GetName(), PlayerName, CaseSen ) ) return false;

		// Check if the player's steamid/steamid64 matches the SteamIDs
		if ( WireLib.Trim( SteamName! ) != "" )
		{
			var contact_steamid = contact.SteamID();
			var contact_steamid64 = contact.SteamID64();

			if ( !(isOneOf( contact_steamid, SteamName, CaseSen ) || isOneOf( contact_steamid64, SteamName, CaseSen )) )
			{
				return false;
			}
		}

		return FindColor( contact ) && CheckTheBuddyList( contact );
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		if ( !(InValue( "Hold" ) is { } hold && hold > 0) )
		{
			// Find targets that meet requirements
			var bogeys = new Dictionary<double, Entity>();
			var dists = new List<object?>();
			var ndists = 0;

			var pos = GetPos();
			var max_range = MaxRange;
			var min_range = MinRange;
			var ignored = Ignored;
			var no_target_owner = NoTargetOwnersStuff;
			var target_npc = TargetNPC;
			var target_player = TargetPlayer;
			var target_beacon = TargetBeacon;
			var target_rpgs = TargetRPGs;
			var target_hoverballs = TargetHoverballs;
			var target_thrusters = TargetThrusters;
			var target_props = TargetProps;
			var target_vehicles = TargetVehicles;
			var ent_filter = EntFil;
			var prop_model = PropModel;
			var npc_name = NPCName;

			foreach ( var contact in ents.FindInSphere( pos, max_range ) )
			{
				var @class = contact.GetClass();
				if (
					// Ignore array of entities if provided
					(ignored == null || !ignored.Contains( contact )) &&
					// Ignore owned stuff if checked
					((!no_target_owner || (@class == "player") || (WireLib.GetOwner( contact ) != GetPlayer())) &&
					// NPCs
					((target_npc && (contact.IsNPC()) && (isOneOf( @class, npc_name, false ))) ||
					// Players
					(target_player && (@class == "player") && CheckPlayers( contact ) ||
					// Locators
					(target_beacon && (@class == "gmod_wire_locator")) ||
					// RPGs
					(target_rpgs && (@class == "rpg_missile")) ||
					// Hoverballs
					(target_hoverballs && (@class == "gmod_hoverball" || @class == "gmod_wire_hoverball")) ||
					// Thruster
					(target_thrusters && (@class == "gmod_thruster" || @class == "gmod_wire_thruster" || @class == "gmod_wire_vectorthruster")) ||
					// Props
					(target_props && (@class == "prop_physics") && (isOneOf( contact.GetModel(), prop_model ))) ||
					// Vehicles
					(target_vehicles && contact.IsVehicle()) ||
					// Entity classnames
					(ent_filter != "" && isOneOf( @class, ent_filter, false ))))) )
				{
					var dist = contact.GetPos().Distance( pos );

					if ( dist >= min_range )
					{
						// Put targets in a table index by the distance from the finder
						ndists = ndists + 1;
						bogeys[dist] = contact;
						dists.Add( dist ); // dists[ndists] = dist
					}
				}
			}

			// Sort the list of bogeys by key (distance)
			Bogeys = new List<Entity>();
			InRange = new Dictionary<int, bool>();
			table.sort( dists );

			var k = 1;
			var ent_bogeys = Bogeys;
			var max_bogeys = MaxBogeys;

			var i_ = 0;
			foreach ( double d in dists ) // for i, d in ipairs(dists) do
			{
				i_++;
				if ( !IsTargeted( bogeys[d], i_ ) )
				{
					ent_bogeys.Add( bogeys[d] ); // ent_bogeys[k] = bogeys[d]
					k = k + 1;

					if ( k > max_bogeys )
					{
						break;
					}
				}
			}

			// Check that the selected targets are valid
			var max_targets = MaxTargets!.Value;
			var paint_target = PaintTarget;
			var selected_targets = SelectedTargets!;
			var in_range = InRange;

			for ( var i = 1; i <= max_targets; i++ )
			{
				if ( IsOnHold( i ) )
				{
					in_range[i] = true;
				}

				if ( !in_range.GetValueOrDefault( i ) || !selected_targets.TryGetValue( i, out var sel_i ) || sel_i == null || !sel_i.IsValid() )
				{
					var i_string = Lua.Num( i );

					if ( paint_target )
					{
						TargetPainter( selected_targets.GetValueOrDefault( i ), false );
					}

					if ( ent_bogeys.Count > 0 )
					{
						selected_targets[i] = TableRemove( ent_bogeys, 1 );

						if ( paint_target )
						{
							TargetPainter( selected_targets[i], true );
						}

						WireLib.TriggerOutput( this, i_string, 1.0 );
						WireLib.TriggerOutput( this, i_string + "_Ent", selected_targets[i] );
					}
					else
					{
						selected_targets.Remove( i ); // selected_targets[i] = nil
						WireLib.TriggerOutput( this, i_string, 0.0 );
						WireLib.TriggerOutput( this, i_string + "_Ent", NULL );
					}
				}
			}
		}

		NextThink( CurTime() + 1 );

		return true;
	}

	public bool IsTargeted( Entity bogey, int bogeynum )
	{
		var max_targets = MaxTargets!.Value;
		var paint_target = PaintTarget;
		var selected_targets = SelectedTargets!;
		var in_range = InRange!;

		for ( var i = 1; i <= max_targets; i++ )
		{
			selected_targets.TryGetValue( i, out var target );

			if ( target != null && target == bogey )
			{
				// Hold this target
				var i_string = Lua.Num( i ) + "-HoldTarget";

				if ( InValue( i_string ) > 0 )
				{
					in_range[i] = true;
					return true;
				}

				// This bogey is not as close as others, untarget it and let it be add back to the list
				if ( bogeynum > max_targets )
				{
					selected_targets.Remove( i ); // selected_targets[i] = nil

					if ( paint_target )
					{
						TargetPainter( bogey, false );
					}

					return false;
				}

				in_range[i] = true;

				return true;
			}
		}

		return false;
	}

	public bool IsOnHold( int ch )
	{
		var ch_string = Lua.Num( ch ) + "-HoldTarget";

		return InValue( ch_string ) > 0;
	}


	public override void OnRemove()
	{
		base.OnRemove(); // BaseClass.OnRemove(self)

		// Unpaint all our targets
		if ( PaintTarget )
		{
			foreach ( var ent in new List<Entity?>( SelectedTargets!.Values ) )
			{
				TargetPainter( ent, false );
			}
		}
	}

	public override void OnRestore()
	{
		base.OnRestore(); // BaseClass.OnRestore(self)
		MaxTargets = MaxTargets ?? 1;
	}

	public void TargetPainter( Entity? tt, bool targeted )
	{
		var ply = GetPlayer();

		// GAP: ply:IsValid() on a nil player is a Lua error; a finder without a player paints nothing here.
		if ( IsValid( tt ) && !tt!.IsEFlagSet( EFL_SERVER_ONLY ) && ply != null && ply.IsValid() && WireLib.CanTool( ply, tt, "colour" ) )
		{
			if ( targeted )
			{
				WireTargetOldColor = tt.GetColor();
				tt.SetColor( new WireColor( 255, 0, 0 ) );
			}
			else
			{
				var color = tt.GetColor();

				// Do not change color back if the target color changed in the meantime
				if ( color.R != 255 || color.G != 0 || color.B != 0 || color.A != 255 )
				{
					WireTargetOldColor = color;
				}

				if ( WireTargetOldColor == null )
				{
					WireTargetOldColor = new WireColor( 255, 255, 255 );
				}

				tt.SetColor( WireTargetOldColor.Value );
			}
		}
	}

	public override bool HasPrepareOverlayData => true;
	public override void PrepareOverlayData()
	{
		var txt = SelectedTargets!.GetValueOrDefault( 1 ) != null ? "Target Acquired" : "No Target";
		if ( InValue( "Hold" ) > 0 ) txt = txt + " - Locked";

		SetOverlayText( txt );
	}

	// the fields of the entity table the duplicator saves and the tools / tests read
	protected override object? TblMember( string key ) => key switch
	{
		"range" => range, "players" => players, "npcs" => npcs, "npcname" => npcname, "beacons" => beacons, "hoverballs" => hoverballs, "thrusters" => thrusters,
		"props" => props, "propmodel" => propmodel, "vehicles" => vehicles, "playername" => playername, "casesen" => casesen, "rpgs" => rpgs,
		"painttarget" => painttarget, "minrange" => minrange, "maxtargets" => maxtargets, "maxbogeys" => maxbogeys, "notargetowner" => notargetowner,
		"entity" => entity, "notownersstuff" => notownersstuff, "steamname" => steamname, "colorcheck" => colorcheck, "colortarget" => colortarget,
		"pcolR" => pcolR, "pcolG" => pcolG, "pcolB" => pcolB, "pcolA" => pcolA, "checkbuddylist" => checkbuddylist, "onbuddylist" => onbuddylist,
		"MaxTargets" => (double?)MaxTargets, "MaxBogeys" => (double)MaxBogeys, "SelectedTargets" => SelectedTargets, "Bogeys" => Bogeys, _ => null,
	};

	// ent:Setup / GetBeaconPos / GetBeaconVelocity by name (WireLib.MakeWireEnt, the sensor)
	public override bool Has( string name ) => name is "Setup" or "GetBeaconPos" or "GetBeaconVelocity" or "SelectorNext" or "TargetPainter" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" )
		{
			var a = new object?[29];
			for ( var i = 0; i < a.Length && i < args.Length; i++ ) a[i] = args[i];
			Setup( a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7], a[8], a[9], a[10], a[11], a[12], a[13], a[14], a[15], a[16], a[17], a[18], a[19], a[20], a[21], a[22], a[23], a[24], a[25], a[26], a[27], a[28] );
			return null;
		}
		if ( name == "GetBeaconPos" ) return GetBeaconPos( (Entity)args[0]! );
		if ( name == "GetBeaconVelocity" ) return GetBeaconVelocity( (Entity)args[0]! );
		if ( name == "SelectorNext" ) { SelectorNext( (int)System.Convert.ToDouble( args[0] ) ); return null; }
		if ( name == "TargetPainter" ) { TargetPainter( args[0] as Entity, Lua.Truthy( args[1] ) ); return null; }
		return base.Call( name, args );
	}

	/// <summary>
	/// The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_target_finder", WireLib.MakeWireEnt, "Data", "range", ...).
	/// wire/stools/target_finder.lua makes the two ConVars (CreateConVar("wire_target_finders_maxtargets",10) and ("wire_target_finders_maxbogeys",30));
	/// they are made here too so a finder works where the stool file has not run (CreateConVar of a made one answers it).
	/// </summary>
	public static void Load()
	{
		CreateConVar( "wire_target_finders_maxtargets", "10" );
		CreateConVar( "wire_target_finders_maxbogeys", "30" );
		GmodWorld.Current.Register( "gmod_wire_target_finder", () => new GmodWireTargetFinder() );
		duplicator.RegisterEntityClass( "gmod_wire_target_finder", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "range", "players", "npcs", "npcname", "beacons", "hoverballs", "thrusters", "props", "propmodel", "vehicles", "playername", "casesen", "rpgs", "painttarget", "minrange", "maxtargets", "maxbogeys", "notargetowner", "entity", "notownersstuff", "steamname", "colorcheck", "colortarget", "pcolR", "pcolG", "pcolB", "pcolA", "checkbuddylist", "onbuddylist" );
	}
}
