using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Infinity;
using Wire.Cap.Movie;
using Wire.Cap.Sg1;
using Wire.Cap.Stargate;
using Wire.Cap.Universe;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>dupeInfo of PreEntityCopy / PostEntityPaste (the "StarGateSGCServerInfo" entity modifier).</summary>
public sealed class SgcServerDupeInfo
{
	public Dictionary<object, object?>? SelfDestructCodes, SelfDestructResetCodes;
	public bool? RequireTwoPlayers;
	public bool? FindGate, FindIDC, FindBomb;
	public int? LockedGate, IDCReceiver, Bomb;
}

/// <summary>
/// lua/entities/sgc_server.lua (Copyright (C) 2016 by glebqip): the shared part (properties.Add) and the SERVER block. The CLIENT block is
/// <see cref="SgcServerCl"/> in this file.
/// GAPs: naquadah_bomb is not ported, so the bomb's methods (StartDetonation, AbortDetonation) go through <c>World.EntityCall</c> and its fields
/// (detonationCode, abortCode) through the entity table; ent.SGCServer / ent.SGCScreen on the gate, iris computer and bomb are fields of their tables.
/// </summary>
public class SgcServer : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "SGC Computer server";
	public string Author = "glebqip / AlexALX";
	public string Category = "Stargate Carter Addon Pack";

	//list.Set("CAP.Entity", ENT.PrintName, ENT);

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	/// <summary>
	/// properties.Add( "SGCScreen.CodeMenu", {...} ): MenuLabel stool_sgcscreen_menu, Order -10, MenuIcon icon16/page_key.png. GAP: the context menu is
	/// the engine layer's; it reads the table from properties.List.
	/// </summary>
	public static void AddProperties()
	{
		properties.Add( "SGCScreen.CodeMenu", new Dictionary<string, object?>
		{
			["MenuLabel"] = SGLanguage.GetMessage( "stool_sgcscreen_menu" ),
			["Order"] = -10.0,
			["MenuIcon"] = "icon16/page_key.png",

			["Filter"] = (Func<object?, Entity?, Entity?, bool>)CodeMenuFilter,

			["Action"] = (Action<object?, Entity>)( ( self, ent ) =>
			{
				// self:MsgStart(): net.Start("properties") and the id of the property (properties.lua of GMod)
				net.Start( "properties" );
				net.WriteString( "SGCScreen.CodeMenu" );
				net.WriteEntity( ent );
				// self:MsgEnd(): net.SendToServer()
				net.SendToServer();
			} ),

			["Receive"] = (Func<object?, int, Entity?, bool>)CodeMenuReceive,
		} );
	}

	static bool CodeMenuFilter( object? self, Entity? ent, Entity? ply )
	{
		if ( !IsValid( ent ) || !IsValid( ply ) || ent!.GetClass() != "sgc_server" || ent.GetNWBool( "GateSpawnerProtected", false ) || ent.GetNWBool( "DisMenu", false ) || ply != ent.GetNWEntity( "Owner" ) ) return false;
		// gamemode.Call: nil when no hook answers stands for GAMEMODE:CanProperty of sandbox (the shim has no base gamemode), which allows it
		if ( gamemode.Call( "CanProperty", ply, "sgcscreenmodify", ent ) is false ) return false;
		return true;
	}

	/// <summary>Receive(self, length, player): local ent = net.ReadEntity() is the entity argument.</summary>
	static bool CodeMenuReceive( object? self, int length, Entity? player )
	{
		var ent = net.ReadEntity();
		if ( !CodeMenuFilter( self, ent, player ) ) return false;

		( (SgcServer)ent! ).InitCodes( player, true );
		return true;
	}

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see SgcMonitorClasses.Register)
	// AddCSLuaFile();

	public int ServerVer = 1;

	public static readonly Dictionary<string, bool> ValidGates = new()
	{
		["stargate_sg1"] = true,
		["stargate_infinity"] = true,
		["stargate_movie"] = true,
	};

	// util.AddNetworkString("SGCScreen");   (done in Register)

	public Entity? LockedGate, IDCReceiver, Bomb;
	public string DialingAddress = "";
	public int DCError;
	public bool On;
	public double AutoConn;
	public double AddressCheck;
	public Dictionary<object, object?> Addresses = new();
	/// <summary>self.StartTimer: false until the first power on, then the CurTime of it (false reads as 0 nowhere: State is nil until then).</summary>
	public double StartTimer;
	public double StartState;
	/// <summary>self.State: nil until the server is powered (Initialize does not set it).</summary>
	public int? State;
	/// <summary>The code tables: code to description (keys are strings, or numbers after util.JSONToTable).</summary>
	public Dictionary<object, object?> SelfDestructCodes = new(), SelfDestructResetCodes = new();
	public bool RequireTwoPlayers;
	/// <summary>self.SelfDestructClients: the monitors whose operators entered a code (monitor to true).</summary>
	public Dictionary<object, object?> SelfDestructClients = new();
	public bool SelfDestruct;
	public double SelfDestructTimer;
	public bool Iris;
	public double OldTime, DeltaTime;
	public double? OffTimer;
	public bool DisableUse;
	public bool FindGate, FindIDC, FindBomb;
	public List<Entity>? Gates;

	// the dial and GDO state of Think
	public bool DialErr, LockErr, EnerEerr;
	public string? LastDialSymb, ErrorSymb;
	public double DCErrorTimer;
	public bool ErrorAnim;
	public bool SymbolAnim, SymbolAnim2;
	public double? SA2Timer;
	public bool? Inbound;
	public Entity? LastIDC;
	/// <summary>self.IDCCode: nil, 0 or the code the iris computer received (its wireCode: 0 or a string).</summary>
	public object? IDCCode;
	public string? IDCReceivedCode;
	public int? IDCState, IDCCodeState, IDCShowState;
	public double IDCTimer, LinesTimer;
	public string? IDCName;

	/// <summary>The fields other scripts read off the server (the sgc_monitor files: server.On, server.State, server.SelfDestructCodes ...).</summary>
	protected override object? TblMember( string key ) => key switch
	{
		"On" => On,
		"State" => State is { } s ? (double)s : null,
		"SelfDestruct" => SelfDestruct,
		"LockedGate" => LockedGate,
		"IDCReceiver" => IDCReceiver,
		"Bomb" => Bomb,
		"ServerVer" => (double)ServerVer,
		"SelfDestructCodes" => SelfDestructCodes,
		"SelfDestructResetCodes" => SelfDestructResetCodes,
		"SelfDestructClients" => SelfDestructClients,
		"RequireTwoPlayers" => RequireTwoPlayers,
		"FindGate" => FindGate ? true : null,
		"FindIDC" => FindIDC ? true : null,
		"FindBomb" => FindBomb ? true : null,
		_ => null,
	};

	public override void Initialize()
	{
		LockedGate = null; // self.LockedGate = false
		SetModel( "models/props_lab/harddrive02.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( ONOFF_USE );

		DialingAddress = "";
		DCError = 0;
		On = false;
		AutoConn = 0;

		AddressCheck = CurTime() - 7;
		Addresses = new();

		StartTimer = 0; // false
		StartState = 0;
		/*
		self.SelfDestructCodes = {
			{"12345678","Test1"},
			{"98765432","Test2"},
		}
		self.SelfDestructResetCodes = {
			{"12345678","Test1"},
			{"98765432","Test2"},
		}*/

		CreateWireInputs( "Power", "Reset", "Disable Use" );
		CreateWireOutputs( "On", "Self-destruct" );

		SelfDestructCodes = new();
		SelfDestructResetCodes = new();
		RequireTwoPlayers = true;

		LockedGate = null; // NULL
		IDCReceiver = null;
		Bomb = null;

		SelfDestructClients = new();
		SelfDestruct = false;
		SelfDestructTimer = CurTime();
		Iris = false;
		/*
		self.TeleEnts = {}
		self.Teleported = {}
		self.TeleportedT = {}
		*/
		OldTime = CurTime();
	}
	/*
	hook.Remove("StarGate.Teleport", "SGC_Computer_v1",function(ent,gate,test,blk)
		if gate:GetClass() == "event_horizon" then gate = gate:GetParent() end
		for k,v in pairs(ents.FindByClass("sgc_server")) do
			if gate == self.LockedGate then
				--table.insert(self.Teleported,ent)
			end
		end
	end)   */

	public void InitCodes( Entity? ply, bool menu = false )
	{
		if ( IsValid( ply ) )
		{
			net.Start( "SGCScreen" );
			net.WriteEntity( this );
			net.WriteBit( menu );
			if ( menu )
			{
				net.WriteTable( new Dictionary<object, object?>
				{
					["codes"] = SelfDestructCodes,
					["reset_codes"] = SelfDestructResetCodes,
					["two_players"] = RequireTwoPlayers ? 1.0 : 0.0,
				} );
			}
			net.Send( ply );
		}
	}

	/// <summary>net.Receive( "SGCScreen", function( len, ply ) ... ) of the SERVER block.</summary>
	static void ReceiveCodes( int len, Entity? ply )
	{
		var ent = net.ReadEntity();
		if ( !IsValid( ent ) || ply != ent!.Owner ) return;
		var tbl = net.ReadTable() as IDictionary;
		if ( ent is not SgcServer srv ) return; // ent.SelfDestructCodes = ... (only an sgc_server sends this message)
		srv.SelfDestructCodes = Table( tbl?["codes"] );
		srv.SelfDestructResetCodes = Table( tbl?["reset_codes"] );
		srv.RequireTwoPlayers = util.tobool( tbl?["two_players"] );
	}

	/// <summary>tbl.x or {}: the table as the code dictionary.</summary>
	static Dictionary<object, object?> Table( object? v )
	{
		if ( v is Dictionary<object, object?> d ) return d;
		var res = new Dictionary<object, object?>();
		if ( v is IDictionary o ) foreach ( DictionaryEntry kv in o ) res[kv.Key] = kv.Value;
		return res;
	}

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ang = Entity.Angle( ply.GetAimVector() );
		ang = ang with { P = 0, R = 0, Y = ( ang.Y + 180 ) % 360 }; // ang.p,ang.r = 0,0; ang.y = (ang.y+180)%360

		var ent = ents.Create( "sgc_server" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos + new Vec3( 0, 0, 20 ) );
		ent.Spawn();
		ent.Activate();

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );

		return ent;
	}

	// local stargate_group_system = GetConVar("stargate_group_system")
	static ConVar stargate_group_system => GetConVar( "stargate_group_system" );

	//No, builtin functions are total crap of tables and repeates
	public string GetFineAddress( StargateBase gate, StargateBase? ogate_ = null )
	{
		var ogate = ogate_ ?? (StargateBase)LockedGate!;

		var grouped = stargate_group_system.GetBool();
		var address = gate.GateAddress;
		if ( address.Length == 0 ) return "";

		var range = ( ogate.GetPos() - gate.GetPos() ).Length;
		var c_range = ogate.GetNetworkedInt( "SGU_FIND_RANDE" );
		if ( grouped )
		{
			var group = gate.GateGroup;
			var mgroup = ogate.GateGroup;
			if ( mgroup != group && ( !gate.IsUniverseGate || !ogate.IsUniverseGate ) || c_range > 0 && range > c_range && mgroup.Length == 3 )
			{
				if ( group.Length == mgroup.Length && group.Length >= 2 )
				{
					address = address + Lua.Sub( group, 1, 1 );
				}
				else
				{
					address = address + group;
				}
			}
			if ( group.Length == 2 && mgroup.Length == 3 )
			{
				address = address + "#";
			}
		}
		else
		{
			if ( ( gate.GetClass() == "stargate_universe" && ogate.GetClass() != "stargate_universe" ) || ( gate.GetClass() != "stargate_universe" && ogate.GetClass() == "stargate_universe" ) )
			{
				address = address + "@!";
			}
			else if ( gate.GetClass() == "stargate_atlantis" && ogate.GetClass() == "stargate_atlantis" && address.Length == 7 && ogate.GetGalaxy() && gate.GetGalaxy() )
			{
			}
			else if ( address.Length == 7 && ogate.GetGalaxy() && gate.GetGalaxy() && ( ( gate.GetClass() != "stargate_atlantis" && ogate.GetClass() != "stargate_atlantis" ) && ( gate.GetClass() != "stargate_universe" && ogate.GetClass() != "stargate_universe" ) ) )
			{
			}
			else if ( gate.GetGalaxy() || ogate.GetGalaxy() || gate.IsUniverseGate && ogate.IsUniverseGate && c_range > 0 && range > c_range )
			{
				address = address + "@";
			}
		}
		return address;
	}

	//This function is fine copy of stargate:WireGetAddresses()
	public List<Entity>? FindFineGates( StargateBase? gate_ = null )
	{
		var gate = gate_ ?? (StargateBase)LockedGate!;
		if ( !gate.IsStargate ) return null; //If our gate is supergate - do some	it
		var supergate = !gate.IsGroupStargate;
		var grouped = stargate_group_system.GetBool();

		var gates = new List<Entity>();
		var gaddress = gate.GateAddress ?? "";
		var glocale = grouped && gate.GateLocal;
		var ggroup = grouped ? gate.GateGroup : "";
		foreach ( var e in ents.FindByClass( "stargate_*" ) )
		{
			// v.GateAddress / v.IsGroupStargate are nil on a stargate_* entity that is no gate: every branch below skips it
			if ( e is not StargateBase v ) continue;
			var address = v.GateAddress ?? "";
			if ( supergate )
			{
				if ( address.Length != 0 && v != gate && !v.IsGroupStargate && !v.GatePrivat ) gates.Add( v ); //it's good supergate!
				continue;
			}
			var group = grouped ? v.GateGroup : "";
			var locale = v.GateLocal;
			if ( address.Length == 0 || group.Length == 0 && grouped ) continue; //if target gate is not setup - ignore it
			if ( address == gaddress && group == ggroup ) continue; //remove self and gate-duplicates
			if ( grouped )
			{
				//Check, if our gate a priate, local and not in our group
				if ( v.GatePrivat || ( glocale || locale ) && ( ggroup != group && !( gate.IsUniverseGate && v.IsUniverseGate && group.Length == 3 ) ) ) continue;

				var range = ( gate.GetPos() - v.GetPos() ).Length;
				var c_range = gate.GetNWInt( "SGU_FIND_RANDE", -1 );
				//remove distant local SGU gates
				if ( ( gate.GateLocal || v.GateLocal ) && v.IsUniverseGate && gate.IsUniverseGate && ( c_range < range ) ) continue;
				gates.Add( v );
			}
			else
			{
				//local address = v.GateAddress; local locale = v.GateLocal;   (unused)
				if ( v.GatePrivat || !v.IsGroupStargate ) continue;
				gates.Add( v ); //insert all nonprivat gates
			}
		}

		return gates;
	}

	public Entity? FindNearestClass( string @class, Vec3 pos, double? dist_ = null )
	{
		var dist = dist_ ?? 2000;
		var ents_ = ents.FindByClass( @class );
		Entity? fent = null;
		var ldist = dist;
		foreach ( var v in ents_ )
		{
			var e_pos = v.GetPos();
			if ( ( e_pos - pos ).Length <= dist )
			{
				var dist2 = ( e_pos - pos ).Length;
				if ( dist2 < ldist )
				{
					fent = v;
					ldist = dist2;
				}
			}
		}
		return fent;
	}

	public Entity? FindNearestGate( Vec3 pos, double? dist_ = null )
	{
		var dist = dist_ ?? 2000;
		var ents_ = ents.FindInSphere( pos, dist );
		Entity? gate = null;
		var ldist = dist;
		foreach ( var v in ents_ )
		{
			if ( v is StargateBase { IsGroupStargate: true } && ValidGates.ContainsKey( v.GetClass() ) )
			{
				var e_pos = v.GetPos();
				var dist2 = ( e_pos - pos ).Length;
				if ( dist2 < ldist )
				{
					gate = v;
					ldist = dist2;
				}
			}
		}
		return gate;
	}

	public void AutoConnect()
	{
		if ( FindGate && !IsValid( LockedGate ) )
		{
			var gate = FindNearestGate( GetPos() );
			if ( IsValid( gate ) )
			{
				LockedGate = gate;
				LockedGate!.TriggerInput( "SGC Type", 1.0 );
				SetNW2Entity( "Gate", gate );
				gate!["SGCScreen"] = this;
			}
		}

		if ( FindIDC && !IsValid( IDCReceiver ) )
		{
			var fent = FindNearestClass( "iris_computer", GetPos() );
			if ( IsValid( fent ) )
			{
				IDCReceiver = fent;
				SetIdc( IDCReceiver!, "ManualOpen", true );
				fent!["SGCScreen"] = this;
			}
		}

		if ( FindBomb && !IsValid( Bomb ) )
		{
			var fent = FindNearestClass( "naquadah_bomb", GetPos() );
			if ( IsValid( fent ) )
			{
				Bomb = fent;
				fent!["SGCScreen"] = this;
			}
		}

		AutoConn = CurTime() + 2;
	}

	// ---- what Think reads and writes on other entities ----

	/// <summary>A field of the iris computer (self.IDCReceiver.x): the members of <see cref="IrisComputer"/>, the entity table of anything else.</summary>
	static object? GetIdc( Entity e, string k ) => e is IrisComputer ic ? k switch
	{
		"wireCode" => ic.wireCode,
		"wireDesc" => ic.wireDesc,
		"Codes" => ic.Codes,
		"GDOStatus" => ic.GDOStatus,
		"GDOText" => ic.GDOText,
		"donotautoopen" => ic.donotautoopen,
		"ManualOpen" => ic.ManualOpen,
		_ => e[k],
	} : e[k];

	static void SetIdc( Entity e, string k, object? v )
	{
		if ( e is IrisComputer ic )
		{
			switch ( k )
			{
				case "GDOStatus": ic.GDOStatus = Lua.Truthy( v ) ? Convert.ToDouble( v ) : 0; return;
				case "GDOText": ic.GDOText = v as string ?? ""; return;
				case "ManualOpen": ic.ManualOpen = v is true; return;
			}
		}
		e[k] = v;
	}

	/// <summary>
	/// INFERRED: Entity:SetNW2Int with a value that is no number (the nil State before the first power on, gate.GateGroup, a dial symbol, the
	/// decimal string of util.CRC) networks tonumber of it, 0 when that is nil, and raises no error (the server Think runs with State nil every
	/// tick while it is off; an error there would stop it). The number is truncated to the 32 bit integer of the networked int.
	/// </summary>
	static int NW2Int( object? v )
	{
		double? d = v switch { double x => x, int i => i, string s => tonumber( s ), _ => null };
		if ( d is not { } n || double.IsNaN( n ) || double.IsInfinity( n ) ) return 0;
		return unchecked((int)(long)n);
	}

	/// <summary>t[i] of a Lua array (1-based): nil out of range or for an index that is no integer.</summary>
	static string? At( List<string> t, double i ) => i == Math.Floor( i ) && i >= 1 && i <= t.Count ? t[(int)i - 1] : null;

	/// <summary>gate:GetRingAng() of stargate_sg1 / movie / infinity / universe. GAP: the other gate classes define no GetRingAng; the Lua call errors there.</summary>
	static double? GetRingAng( StargateBase g ) => g switch
	{
		StargateSg1 s => s.GetRingAng(),
		StargateMovie m => m.GetRingAng(),
		StargateInfinity i => i.GetRingAng(),
		StargateUniverse u => u.GetRingAng(),
		_ => null,
	};

	static double Num( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, string s => tonumber( s ) ?? 0, _ => 0 };

	public override bool Think()
	{
		//for i=1,#self.Teleported do
			//self:SetNW2Bool("Tele"..i,true)
			//if not self.TeleportedT[i] then self.TeleportedT = CurTime() end
		//end
		if ( OffTimer != null && CurTime() - OffTimer > 0.8 )
		{
			On = false;
			OffTimer = null;
			SetWire( "On", On );
			//self.OffSound:Play()
		}
		SetNW2Bool( "On", On );

		if ( AutoConn <= CurTime() )
		{
			AutoConnect();
		}

		//Start emulation
		if ( On && State != -1 )
		{
			var time = CurTime() - StartTimer;
			if ( State > 0 && math.random() > 0.95 ) EmitSound( "glebqip/hdd_" + math.random( 1, 6 ) + ".wav", 55, 100, 0.3 );
			if ( time > 2 && State == 0 ) State = -2;
			if ( time > 3 && State == -2 )
			{
				EmitSound( "glebqip/computer_beep.wav", 55 );
				State = 1;
			}
			if ( time > 4 && State == 1 ) State = 2;
			if ( time > 7 && State == 2 ) State = 3;
			if ( time > 7.3 && State == 3 ) State = 4;
			if ( time > 11 && State == 4 ) State = 5;
			if ( time > 15 && State == 5 ) State = 6;
			if ( time > 17 && State == 6 )
			{
				State = -1;
				Iris = false;
			}
		}
		SetNW2Int( "LoadState", NW2Int( State is { } st ? (double)st : null ) );
		var gate = LockedGate as StargateBase;
		if ( gate != null && IsValid( gate ) && On && State == -1 ) // gate != null: IsValid(nil) is false
		{
			if ( CurTime() - AddressCheck > 10 )
			{
				Gates = FindFineGates();
				AddressCheck = CurTime();
				SetNW2Int( "AddressCount", Gates!.Count );
				var pos = GetPos();
				double xmin = pos.X, xmax = pos.X, ymin = pos.Y, ymax = pos.Y;
				foreach ( var g in Gates ) //First iteration for find bounding box of all gates
				{
					var gpos = g.GetPos();
					if ( xmin > gpos.X ) xmin = gpos.X; // if not xmin or xmin > pos.x
					if ( xmax < gpos.X ) xmax = gpos.X;
					if ( ymin > gpos.Y ) ymin = gpos.Y;
					if ( ymax < gpos.Y ) ymax = gpos.Y;
				}
				var addr0 = GetFineAddress( gate! );
				if ( addr0.Length < 9 && !addr0.Contains( '#' ) ) addr0 = addr0 + "#";
				SetNW2String( "AddressName0", gate!.GateName != "" ? gate.GateName : "N/A" );
				SetNW2String( "Address0", addr0 );
				SetNW2Float( "AddressX0", ( pos.X - xmin ) / ( xmax - ymin ) );
				SetNW2Float( "AddressY0", ( pos.Y - ymin ) / ( ymax - ymin ) );
				for ( var i = 1; i <= Gates.Count; i++ )
				{
					var g = (StargateBase)Gates[i - 1];
					var addr = GetFineAddress( g );
					if ( addr.Length < 9 && !addr.Contains( '#' ) ) addr = addr + "#";
					SetNW2String( "Address" + i, addr );
					SetNW2String( "AddressName" + i, g.GateName != "" ? g.GateName : "N/A" );
					SetNW2Bool( "AddressBlocked" + i, g.GetBlocked() );
					SetNW2Int( "AddressDistance" + i, NW2Int( g.GetPos().Distance( LockedGate!.GetPos() ) ) );
					SetNW2Int( "AddressGalaxy" + i, NW2Int( g.GateGroup ) );
					if ( g.IsUniverseGate )
					{
						SetNW2Int( "AddressType" + i, 6 );
					}
					else if ( g.GetClass() == "stargate_tollan" )
					{
						SetNW2Int( "AddressType" + i, 5 );
					}
					else if ( g.GetClass() == "stargate_atlantis" )
					{
						SetNW2Int( "AddressType" + i, 4 );
					}
					else if ( g.GetClass() == "stargate_infinity" )
					{
						SetNW2Int( "AddressType" + i, 3 );
					}
					else if ( g.GetClass() == "stargate_movie" )
					{
						SetNW2Int( "AddressType" + i, 2 );
					}
					else
					{
						SetNW2Int( "AddressType" + i, 1 );
					}
					var gpos = g.GetPos();
					SetNW2Int( "AddressCRC" + i, NW2Int( util.CRC( addr ) ) );
					SetNW2Float( "AddressX" + i, ( gpos.X - xmin ) / ( xmax - ymin ) );
					SetNW2Float( "AddressY" + i, ( gpos.Y - ymin ) / ( ymax - ymin ) );
					//print(self:FindGateBuAddress(addr))
					//local address = string.Explode("",addr);table.insert(address,"DIAL");
					//print(gate:FindGate(true,address))
					//self:SetNW2Int("AddressX"..i,)
				}
			}

			var enter = 0;
			var need = 2;
			if ( !RequireTwoPlayers || !SelfDestruct && table.Count( SelfDestructCodes ) == 1 || SelfDestruct && table.Count( SelfDestructResetCodes ) == 1 ) need = 1;
			foreach ( var key in SelfDestructClients.Keys.ToList() )
			{
				var ent = key as Entity;
				// ent.Server ~= self: the field of the sgc_monitor (nil on anything else)
				if ( !IsValid( ent ) || ent is not SgcMonitor mon || mon.Server != this || ent.GetNW2Int( "SDState", 0 ) == 0 && !SelfDestruct || ent.GetNW2Int( "SDRState", 0 ) == 0 && SelfDestruct )
				{
					SelfDestructClients.Remove( key );
				}
				else
				{
					if ( SelfDestruct || mon.IsHoldDKey() )
					{
						enter = enter + 1;
					}
				}
			}
			if ( enter == need && !SelfDestruct )
			{
				if ( IsValid( Bomb ) )
				{
					World.EntityCall?.Invoke( Bomb!, "StartDetonation", new[] { Bomb!["detonationCode"] } ); // self.Bomb:StartDetonation(self.Bomb.detonationCode)
				}
				SelfDestruct = true;
				SelfDestructTimer = CurTime() + 120 + 3;
				SetWire( "Self-destruct", 1.0 );
			}
			else if ( enter == need && SelfDestruct )
			{
				if ( IsValid( Bomb ) ) World.EntityCall?.Invoke( Bomb!, "AbortDetonation", new[] { Bomb!["abortCode"] } ); // self.Bomb:AbortDetonation(self.Bomb.abortCode)
				SelfDestruct = false;
				SelfDestructTimer = CurTime();
				SetWire( "Self-destruct", 0.0 );
			}
			SetNW2Bool( "SelfDestruct", SelfDestruct );
			SetNW2Int( "SDTimer", IsValid( Bomb ) ? Bomb!.GetNWInt( "BombOverlayTime", 0 ) : 0 );
			if ( math.random() > 0.99 )
			{
				EmitSound( "glebqip/hdd_" + math.random( 1, 6 ) + ".wav", 55, 100, 0.3 );
			}
			var active = gate.NewActive;
			var open = gate.IsOpen;
			var inbound = gate.Active && !gate.Outbound;
			var ringrot = gate.GetWire( "Ring Rotation", 0.0, true ) != 0;
			object locked = gate.GetWire( "Chevron Locked", 0.0, true ) > 0; // a boolean, or the number 1 the hack below puts in
			var chevron = gate.GetWire( "Chevron", 0.0, true );
			var dialsymb = gate.GetWire( "Dialing Symbol", (object?)"", true ) as string ?? "";
			var dialdsymb = gate.GetWire( "Dialed Symbol", (object?)"", true ) as string ?? "";
			var ringsymb = gate.GetWire( "Ring Symbol", (object?)"", true ) as string ?? "";
			var dialadd = gate.GetWire( "Dialing Address", (object?)"", true ) as string ?? "";

			var targeraddr = gate.DialledAddress;
			var arrrsize = gate.DialledAddress.Count - 1;
			//Some shit hack
			var last = At( targeraddr, arrrsize );
			var LastChev = dialsymb == last || dialdsymb == last || LastDialSymb == last;
			if ( LastChev && dialsymb == "" && !ringrot && chevron != 0 && !Lua.Truthy( locked ) )
			{
				locked = 1.0;
			}
			// print(gate.Chevron[7])
			//print(gate.ScrAddress)
			SetNW2Int( "RingAngle", NW2Int( GetRingAng( gate ) ) );
			SetNW2Bool( "Active", active );
			SetNW2Bool( "Open", open );
			SetNW2Bool( "Inbound", inbound );
			//print(gate:GetNW2Bool("ActChevronsL"))
			SetNW2Bool( "RingRotation", ringrot );
			SetNW2Bool( "RingDir", gate.GetWire( "Ring Rotation", 0.0, true ) == 1 );
			SetNW2Bool( "ChevronLocked", Lua.Truthy( locked ) );
			SetNW2Int( "Chevron", NW2Int( chevron ) );
			SetNW2String( "Chevrons", gate.GetWire( "Chevrons", (object?)"", true ) as string ?? "" );
			//self:SetNW2String("DialingAddress", gate:GetWire("Dialing Address", "", true))
			SetNW2String( "DialingSymbol", dialsymb );
			SetNW2String( "DialedSymbol", dialdsymb );
			SetNW2String( "RingSymbol", ringsymb );
			SetNW2Bool( "Local", gate.GateLocal );
			SetNW2Bool( "Fast", gate.DialType.Fast );
			SetNW2Bool( "HaveEnergy", gate.CheckEnergy( true, true ) );

			//Add trigger to error
			if ( !inbound && !open && ( active || chevron > 0 ) && LastChev )
			{
				DialErr = true;
				if ( locked is true )
				{
					LockErr = true;
				}
				if ( !gate.HaveEnergy() )
				{
					EnerEerr = true;
				}
				if ( dialsymb != "" )
				{
					LastDialSymb = dialsymb;
				}
				if ( Lua.Truthy( locked ) )
				{
					ErrorSymb = last;
				}
			}
			else if ( DialErr || LockErr )
			{
				if ( !open && !inbound && chevron <= 0 && DialingAddress.Length >= 6 ) // we fail dial
				{
					DCError = EnerEerr ? 5 : LockErr ? 2 : 1;
					DCErrorTimer = CurTime();

					if ( ErrorSymb != null )
					{
						if ( Lua.Sub( DialingAddress, DialingAddress.Length, DialingAddress.Length ) == LastDialSymb ) // self.DialingAddress[#self.DialingAddress]
						{
							DialingAddress = Lua.Sub( DialingAddress, 1, -2 );
						}
						ErrorAnim = true;
					}
					else
					{
						ErrorAnim = false;
					}
				}
				DialErr = false;
				LockErr = false;
				EnerEerr = false;
			}
			//print(gate.Shutingdown)
			//Dial error check
			if ( chevron == 0 && ErrorSymb != null && DCError == 0 ) //Reset err symbol if we don't need it
			{
				ErrorSymb = null;
			}
			if ( DCError != 0 && CurTime() - DCErrorTimer > 10 || active && chevron >= 0 )
			{
				DCError = 0;
			}

			var movie = LockedGate!.GetClass() == "stargate_movie";
			SetNW2Bool( "IsMovie", movie );
			//Symbol animation triggers
			var LastSecond = !open && LastChev && Lua.Truthy( locked );
			var FirstRight = At( targeraddr, chevron + 1 ) == ringsymb && ( !ringrot || LastChev );
			var SecondRight = ( At( targeraddr, chevron ) == dialsymb && !LastChev ) || Lua.Truthy( locked );
			if ( movie )
			{
				FirstRight = At( targeraddr, chevron + 1 ) == ringsymb;
			}

			if ( active && !open && SecondRight && SymbolAnim && !SymbolAnim2 && ( SA2Timer == null && !movie || LastSecond || SA2Timer != null && CurTime() - SA2Timer > 0.9 ) )
			{
				SA2Timer = null;
				//if active and not open and SecondRight and self.SymbolAnim and not self.SymbolAnim2 then
				SymbolAnim2 = true;
				SymbolAnim = false;
			}
			else if ( active && !open && SecondRight && SymbolAnim && !SymbolAnim2 && SA2Timer == null )
			{
				SA2Timer = CurTime();
			}
			else if ( active && !open && FirstRight && !SymbolAnim && !SymbolAnim2 )
			{
				SymbolAnim = true;
			}
			else if ( ( !active || open || inbound || !FirstRight && !SecondRight ) && ( SymbolAnim || SymbolAnim2 ) )
			{
				SymbolAnim2 = false;
				SymbolAnim = false;
			}
			if ( !SymbolAnim && !SymbolAnim2 && DCError == 0 )
			{
				DialingAddress = dialadd;
				var smadd = "";
				if ( active && !open && Lua.Truthy( locked ) )
				{
					if ( dialsymb != "" )
					{
						smadd = dialsymb;
					}
					else if ( dialdsymb != "" && !open && !gate.DialType.Fast )
					{
						smadd = dialdsymb;
					}
					else if ( LastDialSymb != Lua.Sub( DialingAddress, DialingAddress.Length, DialingAddress.Length ) ) // self.DialingAddress[#self.DialingAddress]
					{
						smadd = LastDialSymb ?? "";
					}
					DialingAddress = DialingAddress + smadd;
				}
			}

			SetNW2Bool( "LastChev", LastChev );
			SetNW2Bool( "ChevronFirst", SymbolAnim );
			SetNW2Int( "DCError", DCError * ( ErrorAnim ? -1 : 1 ) );
			SetNW2Int( "DCErrorSymbol", NW2Int( ErrorSymb ?? LastDialSymb ) );
			SetNW2Bool( "ChevronSecond", SymbolAnim2 );
			SetNW2String( "DialingAddress", DialingAddress );
			// LastSecond and (dialsymb ~= "" and dialsymb or dialdsymb ~= "" and dialdsymb or self.LastDialSymb) or ""
			var dadddelta = LastSecond ? ( dialsymb != "" ? dialsymb : dialdsymb != "" ? dialdsymb : LastDialSymb ) ?? "" : "";
			if ( DialingAddress.Length < dialadd.Length )
			{
				dadddelta = Lua.Sub( dialadd, DialingAddress.Length + 1, dialadd.Length );
			}
			if ( movie && SymbolAnim2 && !LastSecond ) dadddelta = dadddelta + dialdsymb;
			SetNW2String( "DialingAddress", DialingAddress );
			SetNW2String( "DialingAddressDelta", dadddelta );
			if ( Inbound != inbound )
			{
				Iris = inbound;
				Inbound = inbound;
			}
			//GDO scripts
			if ( inbound && IsValid( IDCReceiver )/* and self.IDCReceiver.LockedGate ~= self.IDCReceiver.Entity*/ )
			{
				var idc = IDCReceiver!;
				var code = GetIdc( idc, "wireCode" );
				if ( idc != LastIDC )
				{
					LastIDC = idc;
					SetIdc( idc, "GDOStatus", 3.0 );
					SetIdc( idc, "GDOText", "CODE CHECK" );
				}
				if ( Lua.RawEq( IDCCode, 0.0 ) && !Lua.RawEq( code, IDCCode ) )
				{
					IDCCode = code;
					IDCReceivedCode = !Lua.RawEq( code, 0.0 ) ? Lua.ToStr( code ) : IDCReceivedCode;
					if ( !Lua.RawEq( code, 0.0 ) )
					{
						IDCState = 1;
						IDCTimer = CurTime() + 0.8;
						var desc = GetIdc( idc, "wireDesc" ) as string ?? "";
						// self.IDCReceiver.Codes[code]
						var codes = GetIdc( idc, "Codes" );
						var known = code is string cs && ( codes is Dictionary<string, string> cd ? cd.ContainsKey( cs ) : codes is IDictionary od && od.Contains( cs ) && od[cs] != null );
						if ( !known )
						{
							IDCCodeState = 2;
						}
						else if ( Lua.Sub( desc, 1, 1 ) == "!" ) // desc[1]
						{
							IDCCodeState = 1;
							IDCName = Lua.Sub( desc, 2, -1 );
						}
						else
						{
							IDCCodeState = 0;
							IDCName = desc;
						}
					}
				}
				if ( IDCState == 1 && CurTime() > IDCTimer )
				{
					IDCState = 2;
					IDCTimer = CurTime() + 2.2;
				}
				if ( IDCState == 2 && CurTime() > IDCTimer )
				{
					IDCState = 3;
					IDCShowState = 0;
					IDCTimer = CurTime();
					LinesTimer = CurTime() - 0.1;
				}
				if ( IDCState == 3 && CurTime() - IDCTimer > IDCReceivedCode!.Length * 0.1 + 0.1 )
				{
					IDCState = 4;
					IDCTimer = CurTime() + 5;
					if ( IDCCodeState == 0 )
					{
						SetIdc( idc, "GDOText", "ACCEPT" );
					}
					else if ( IDCCodeState == 1 )
					{
						SetIdc( idc, "GDOText", "EXPIRED" );
					}
					else
					{
						SetIdc( idc, "GDOText", "UNKNOWN" );
					}
					Iris = Iris && IDCCodeState != 0;
					if ( IDCCodeState == 0 )
					{
						if ( Lua.Truthy( GetIdc( idc, "donotautoopen" ) ) && gate.IsBlocked( true, true ) ) // gate:IsBlocked(1,1)
						{
							SetIdc( idc, "GDOText", "STAND-BY" );
							IDCTimer = CurTime() + 0.5;
						}
						else
						{
							SetIdc( idc, "GDOStatus", -1.0 );
							idc.TriggerInput( "Iris Control", 0.0 );
						}
					}
					else
					{
						SetIdc( idc, "GDOStatus", -1.0 );
					}
				}
				if ( IDCState == 4 && CurTime() > IDCTimer )
				{
					if ( GetIdc( idc, "GDOText" ) as string == "STAND-BY" )
					{
						if ( gate.IsBlocked( true, true ) )
						{
							IDCTimer = CurTime() + 0.5;
							allow = false;
						}
						else
						{
							IDCTimer = CurTime() + 5;
							SetIdc( idc, "GDOStatus", -1.0 );
							SetIdc( idc, "GDOText", "OPEN" );
						}
					}
					else
					{
						IDCState = 6;
						IDCCode = 0.0;
						IDCReceivedCode = "";
						IDCCodeState = 0;
						SetIdc( idc, "GDOStatus", 3.0 );
						SetIdc( idc, "GDOText", "CODE CHECK" );
					}
				}
			}
			else
			{
				IDCState = 0;
				if ( IsValid( IDCReceiver ) )
				{
					SetIdc( IDCReceiver!, "GDOStatus", 3.0 );
					SetIdc( IDCReceiver!, "GDOText", "CODE CHECK" );
				}
				IDCCode = 0.0;
			}
			SetNW2Int( "IDCShowState", NW2Int( IDCShowState is { } ss ? (double)ss : null ) );
			SetNW2Int( "IDCState", NW2Int( IDCState is { } ids ? (double)ids : null ) );
			SetNW2String( "IDCCode", IDCReceivedCode ?? "" );
			SetNW2String( "IDCName", IDCName ?? "" );
			SetNW2Int( "IDCCodeState", NW2Int( IDCCodeState is { } ics ? (double)ics : null ) );
			//self.DirBuffer = {}
			//self:SetNWString("SGAddress", gate:GetWire("Dialing Address", "", true))
			// (the commented TeleEnts / DecCount block of the Lua: event horizon buffer list, never active)
		}
		else
		{
			Iris = true;
		}
		/*
		if IsValid(self.IDCReceiver) and IsValid(self.IDCReceiver.LockedIris) and self.IDCReceiver.LockedIris.Toggle and self.IDCReceiver.LockedIris.IsActivated ~= self.Iris then
			self.IDCReceiver.LockedIris:Toggle()
		end*/
		SetNW2Bool( "Connected", IsValid( gate ) );

		DeltaTime = CurTime() - OldTime;
		OldTime = CurTime();
		NextThink( CurTime() + 0.075 );
		return true;
	}

	/// <summary>allow = false of the STAND-BY branch: a global of the Lua (no local declares it), read nowhere.</summary>
	public static bool allow;

	public void ToggleIris()
	{
		if ( IsValid( LockedGate ) )
		{
			Iris = ( (StargateBase)LockedGate! ).IrisToggle();
		}
	}

	public override void TriggerInput( string key, object? value )
	{
		if ( key == "Power" )
		{
			if ( Num( value ) > 0 )
			{
				if ( On )
				{
					On = false;
					OffTimer = null;
				}
				else
				{
					On = true;
					StartTimer = CurTime();
					State = 0;
				}
				SetWire( "On", On );
			}
		}
		else if ( key == "Reset" && Num( value ) > 0 )
		{
			StartTimer = CurTime();
			State = 0;
		}
		else if ( key == "Disable Use" )
		{
			DisableUse = util.tobool( value );
		}
	}

	public void Dial( string addr )
	{
		if ( !IsValid( LockedGate ) ) return;
		var g = (StargateBase)LockedGate!;
		g.DialledAddress = new List<string>();
		for ( var i = 1; i <= addr.Length; i++ )
		{
			g.DialledAddress.Add( Lua.Sub( addr, i, i ) ); // addr[i]
		}
		g.DialledAddress.Add( "DIAL" );
		g.SetDialMode( false, false );
		g.StartDialling();
	}

	public override void Touch( Entity ent )
	{
		if ( !IsValid( LockedGate ) && ent is StargateBase { IsGroupStargate: true } && !IsValid( ent["SGCServer"] as Entity ) && ValidGates.ContainsKey( ent.GetClass() ) )
		{
			LockedGate = ent;
			LockedGate.TriggerInput( "SGC Type", 1.0 );
			ent["SGCServer"] = this;
			SetNW2Entity( "Gate", ent );
			var ed = new EffectData();
			ed.SetEntity( this );
			util.Effect( "propspawn", ed, true, true );
		}
		else if ( !IsValid( IDCReceiver ) && Lua.Truthy( GetIdc( ent, "GDOStatus" ) ) && !IsValid( ent["SGCServer"] as Entity ) )
		{
			IDCReceiver = ent;
			ent["SGCServer"] = this;
			SetIdc( ent, "ManualOpen", true );
			var ed = new EffectData();
			ed.SetEntity( this );
			util.Effect( "propspawn", ed, true, true );
		}
		else if ( !IsValid( Bomb ) && ent.GetClass() == "naquadah_bomb" && !IsValid( ent["SGCServer"] as Entity ) )
		{
			Bomb = ent;
			ent["SGCServer"] = this;
			var ed = new EffectData();
			ed.SetEntity( this );
			util.Effect( "propspawn", ed, true, true );
		}
	}

	public override void OnRemove()
	{
		if ( IsValid( LockedGate ) )
		{
			LockedGate!["SGCServer"] = null;
		}
		if ( IsValid( IDCReceiver ) )
		{
			IDCReceiver!["SGCServer"] = null;
			SetIdc( IDCReceiver!, "ManualOpen", false );
		}
		if ( IsValid( Bomb ) )
		{
			Bomb!["SGCServer"] = null;
		}
	}

	/// <summary>
	/// ENT:Use with the use value of ONOFF_USE. GAP: the engine layer delivers a use as one press (<see cref="Use(Entity?)"/>, value 1); the release
	/// (value 0) that clears OffTimer never comes, so holding the key is not seen and a press on a running server always switches it off after 0.8 s.
	/// </summary>
	public override void Use( Entity? ply ) => Use( ply, ply, 1 );

	public void Use( Entity? _, Entity? __, double val )
	{
		if ( DisableUse ) return;
		if ( val > 0 )
		{
			if ( On )
			{
				OffTimer = CurTime();
			}
			else
			{
				On = true;
				StartTimer = CurTime();
				State = 0;
				SetWire( "On", On );
			}
		}
		else
		{
			if ( OffTimer != null ) OffTimer = null;
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new SgcServerDupeInfo();

		dupeInfo.SelfDestructCodes = SelfDestructCodes;
		dupeInfo.SelfDestructResetCodes = SelfDestructResetCodes;
		dupeInfo.RequireTwoPlayers = RequireTwoPlayers;

		dupeInfo.FindGate = FindGate ? true : null;
		dupeInfo.FindIDC = FindIDC ? true : null;
		dupeInfo.FindBomb = FindBomb ? true : null;

		dupeInfo.LockedGate = LockedGate?.EntIndex() ?? 0; // NULL:EntIndex() is 0
		dupeInfo.IDCReceiver = IDCReceiver?.EntIndex() ?? 0;
		dupeInfo.Bomb = Bomb?.EntIndex() ?? 0;

		duplicator.StoreEntityModifier( this, "StarGateSGCServerInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( "sgc_screen", ply, "tool" ) ) { Ent.Remove(); return; }

		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "CAP_sgc_servers" ) >= GetConVar( "sbox_maxsgc_server" ).GetInt() )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_sgcscreen_limit_sv\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Ent.Remove();
				return;
			}
			ply.AddCount( "CAP_sgc_servers", Ent );
		}

		var dupeInfo = (SgcServerDupeInfo)Ent.EntityMods["StarGateSGCServerInfo"]!;
		var created = (Dictionary<int, Entity>)CreatedEntities!;

		if ( dupeInfo.SelfDestructCodes != null )
		{
			SelfDestructCodes = dupeInfo.SelfDestructCodes;
		}
		if ( dupeInfo.SelfDestructResetCodes != null )
		{
			SelfDestructResetCodes = dupeInfo.SelfDestructResetCodes;
		}
		if ( dupeInfo.RequireTwoPlayers != null )
		{
			RequireTwoPlayers = dupeInfo.RequireTwoPlayers.Value;
		}

		if ( dupeInfo.FindGate == true )
		{
			FindGate = dupeInfo.FindGate.Value;
		}
		if ( dupeInfo.FindIDC == true )
		{
			FindIDC = dupeInfo.FindIDC.Value;
		}
		if ( dupeInfo.FindBomb == true )
		{
			FindBomb = dupeInfo.FindBomb.Value;
		}

		if ( dupeInfo.LockedGate != null && created.ContainsKey( dupeInfo.LockedGate.Value ) )
		{
			LockedGate = created[dupeInfo.LockedGate.Value];
			LockedGate.TriggerInput( "SGC Type", 1.0 );
			SetNW2Entity( "Gate", LockedGate );
			LockedGate["SGCScreen"] = Ent;
		}
		if ( dupeInfo.IDCReceiver != null && created.ContainsKey( dupeInfo.IDCReceiver.Value ) )
		{
			IDCReceiver = created[dupeInfo.IDCReceiver.Value];
			SetIdc( IDCReceiver, "ManualOpen", true );
			created[dupeInfo.IDCReceiver.Value]["SGCScreen"] = Ent;
		}
		if ( dupeInfo.Bomb != null && created.ContainsKey( dupeInfo.Bomb.Value ) )
		{
			Bomb = created[dupeInfo.Bomb.Value];
			created[dupeInfo.Bomb.Value]["SGCScreen"] = Ent;
		}

		if ( IsValid( ply ) )
		{
			Owner = ply;
			SetNWEntity( "Owner", ply );
		}

		StarGate.WireRDPostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then
	// duplicator.RegisterEntityClass( "sgc_server", StarGate.CAP_GmodDuplicator, "Data" )   -- GAP: the Gmod duplicator class registration is the engine layer's
	// end

	// (--FUNC CHECK-- block of the Lua: a commented debug comparison of FindFineGates with WireGetAddresses)

	/// <summary>The file body (SERVER): properties.Add, util.AddNetworkString("SGCScreen") and net.Receive("SGCScreen").</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		AddProperties();
		util.AddNetworkString( "SGCScreen" );
		net.Receive( "SGCScreen", ReceiveCodes );
	}
}

/// <summary>The CLIENT block of lua/entities/sgc_server.lua.</summary>
public class SgcServerCl : Entity
{
	public static string ClientCategory = "SGC Computer server", ClientPrintName = "Stargate Carter Addon Pack";

	/// <summary>The CLIENT block at load: Category / PrintName, properties.Add, concommand "sgc_screen_menu" and net.Receive("SGCScreen").</summary>
	public static void LoadClient( GmodWorld w )
	{
		w.Enter();
		SgcServer.AddProperties();
		// if (SGLanguage ~=nil and SGLanguage.GetMessage ~=nil) then
		ClientCategory = SGLanguage.GetMessage( "entity_main_cat" );
		ClientPrintName = SGLanguage.GetMessage( "sgc_computer" );
		// end
		concommand.Add( "sgc_screen_menu", ( _, _, _ ) => SGC_Codes_Mgr( null, null ) );
		net.Receive( "SGCScreen", ReceiveCodes );
	}

	// local sprite = Material("sprites/glow04_noz")
	static readonly MaterialRef sprite = Material( "sprites/glow04_noz" );

	public override void Draw()
	{
		DrawModel();
		render.SetMaterial( sprite );
		if ( GetNW2Bool( "On", false ) )
		{
			if ( !GetNW2Bool( "Connected", false ) )
			{
				render.DrawSprite( LocalToWorld( new Vec3( 9.9, 2.4, 0.4 ) ), 3, 3, Color( 200, 0, 0 ) );
			}
			render.DrawSprite( LocalToWorld( new Vec3( 9.9, 2.4, -0.4 ) ), 3, 3, Color( 0, 200, 0 ) );
		}
		// return true
	}

	public CSoundPatch OnSound = null!;
	public bool On;

	public override void Initialize()
	{
		OnSound = CreateSound( this, "glebqip/computer_loop.wav" )!;
		OnSound!.SetSoundLevel( 55 );
	}

	public override bool Think()
	{
		if ( On )
		{
			OnSound.PlayEx( 0.6, 100 );
		}
		if ( On != GetNW2Bool( "On", false ) )
		{
			if ( On )
			{
				OnSound.Stop();
				EmitSound( "glebqip/computer_end.wav", 55 );
			}
			On = GetNW2Bool( "On", false );
		}
		return false;
	}

	sealed class Bind { public Action<Entity, string, object?, object?> Func = null!; public Entity Ent = null!; }
	Dictionary<string, Dictionary<string, Bind>>? HookBinds;
	Dictionary<string, object?>? HookCleanups;

	public void SolveHook( string name, object? old, object? @new )
	{
		if ( HookBinds == null || !HookBinds.TryGetValue( name, out var binds ) ) return;
		foreach ( var (id, tbl) in binds.ToList() )
		{
			if ( !IsValid( tbl.Ent ) )
			{
				//print("Removing hook",name,id)
				binds.Remove( id );
				continue;
			}
			tbl.Func( this, name, old, @new );
		}
	}

	public void BindNW2Hook( Entity ent, string hookname, string name, Action<Entity, string, object?, object?> func )
	{
		if ( HookBinds == null )
		{
			HookBinds = new();
			HookCleanups = new();
		}
		if ( !HookBinds.ContainsKey( hookname ) )
		{
			SetNWVarProxy( hookname, ( self, n, o, v ) => ( (SgcServerCl)self ).SolveHook( n, o, v ) ); // self:SetNWVarProxy(hookname,self.SolveHook)
			HookBinds[hookname] = new(); //create table with funcs
		}
		HookBinds[hookname][name + "." + ent.EntIndex()] = new Bind { Func = func, Ent = ent };
		//print(ent,hookname)
	}

	public override void OnRemove()
	{
		OnSound.Stop();
		EmitSound( "glebqip/computer_end.wav", 55 );
	}

	/// <summary>The last code menu built (the engine layer shows its panel tree).</summary>
	public static Panel? Menu;

	// function updateCodes() / updateResetCodes() / saveCodes(): globals of the Lua (no local), so the last menu opened owns them
	public static Action? updateCodes, updateResetCodes, saveCodes;

	/// <summary>code:GetValue():gsub("[^1-9]","")</summary>
	static string Digits( string s ) => new string( s.Where( c => c >= '1' && c <= '9' ).ToArray() );

	static void SGC_Codes_Mgr( Dictionary<object, object?>? otbl, Entity? ent )
	{
		/*local tbl = presets.GetTable("SGCScreen") -- this shit not work correct at all.
		if (table.Count(tbl)==0) then -- bug, table is empty after reload gmod
			tbl = LoadPresets()
			if (tbl and tbl.sgcscreen) then tbl = tbl.sgcscreen end
		end*/
		var tbl = otbl;
		if ( otbl == null )
		{
			tbl = util.JSONToTable( gmfile.Read( "stargate/sgcscreen.txt" ) ?? "" ) ?? new(); // file.Read("stargate/sgcscreen.txt",gtbl): gtbl is a nil global, the DATA path
		}

		var codes = tbl!.GetValueOrDefault( "codes" ) as Dictionary<object, object?> ?? new();
		var reset_codes = tbl!.GetValueOrDefault( "reset_codes" ) as Dictionary<object, object?> ?? new();
		var two_players = tbl!.GetValueOrDefault( "two_players" ) ?? 1.0;

		var DermaPanel = vgui.Create( "DFrame" );
		Menu = DermaPanel;
		DermaPanel.SetSize( 530, 280 );
		DermaPanel.Center();
		//DermaPanel:SetTitle( SGLanguage.GetMessage("iriscomp_title") )
		DermaPanel.SetTitle( "" );
		DermaPanel.SetVisible( true );
		DermaPanel.SetDraggable( false );
		DermaPanel.ShowCloseButton( true );
		DermaPanel.MakePopup();
		DermaPanel.Paint = () =>
		{
			var w = DermaPanel.W; var h = DermaPanel.H;
			surface.SetDrawColor( 80, 80, 80, 185 );
			surface.DrawRect( 0, 0, w, h );
		};

		var image = vgui.Create( "DImage", DermaPanel );
		image.SetSize( 16, 16 );
		image.SetPos( 5, 5 );
		image.SetImage( "gui/cap_logo" );

		var title = vgui.Create( "DLabel", DermaPanel );
		title.SetText( SGLanguage.GetMessage( "sgcscreen_title" ) );
		title.SetPos( 25, 0 );
		title.SetSize( 400, 25 );

		var codeLabel = vgui.Create( "DLabel", DermaPanel );
		codeLabel.SetPos( 10, 185 );
		codeLabel.SetText( SGLanguage.GetMessage( "sgcscreen_code" ) );

		var descLabel = vgui.Create( "DLabel", DermaPanel );
		descLabel.SetPos( 100, 185 );
		descLabel.SetText( SGLanguage.GetMessage( "sgcscreen_desc" ) );

		var code = vgui.Create( "DTextEntry", DermaPanel );
		code.SetPos( 10, 205 );
		code.SetSize( 80, 20 );
		code.SetText( "" );
		code.OnTextChanged = ( TextEntry ) =>
		{
			var pos = TextEntry.GetCaretPos();
			var len = TextEntry.GetValueString().Length;
			var letters = Lua.Sub( Digits( TextEntry.GetValueString() ), 1, 8 );
			TextEntry.SetText( letters );
			TextEntry.SetCaretPos( (int)math.Clamp( pos - ( len - letters.Length ), 0, letters.Length ) ); // Reset the caretpos!
		};

		var desc = vgui.Create( "DTextEntry", DermaPanel );
		desc.SetPos( 100, 205 );
		desc.SetSize( 95, 20 );
		desc.SetText( "" );
		desc.SetAllowNonAsciiCharacters( true );

		var addButton = vgui.Create( "DButton", DermaPanel );
		addButton.SetParent( DermaPanel );
		addButton.SetText( "" );
		addButton.SetImage( "icon16/add.png" );
		addButton.SetPos( 205, 205 );
		addButton.SetSize( 25, 20 );
		{
			var code1 = code; var desc1 = desc; // the closure keeps the first code / desc locals
			addButton.DoClick = ( btn1 ) =>
			{
				var found = false;
				foreach ( var (k, v) in codes.ToList() )
				{
					if ( Lua.RawEq( k, code1.GetValueString() ) || Lua.RawEq( v, desc1.GetValueString() ) )
					{
						found = true;
					}
				}

				if ( !found && Digits( code1.GetValueString() ) != "" && desc1.GetValueString() != "" )
				{
					codes[Digits( code1.GetValueString() )] = desc1.GetValueString();
					updateCodes!();
				}
			};
		}

		var remButton = vgui.Create( "DButton", DermaPanel );
		remButton.SetParent( DermaPanel );
		remButton.SetText( "" );
		remButton.SetImage( "icon16/delete.png" );
		remButton.SetPos( 235, 205 );
		remButton.SetSize( 25, 20 );
		{
			var code1 = code; var desc1 = desc;
			remButton.DoClick = ( btn2 ) =>
			{
				var found = false;
				foreach ( var (k, v) in codes.ToList() )
				{
					if ( Lua.RawEq( k, code1.GetValueString() ) || Lua.RawEq( v, desc1.GetValueString() ) )
					{
						found = true;
						codes.Remove( k );
					}
				}

				if ( found )
				{
					code1.SetText( "" );
					desc1.SetText( "" );
					updateCodes!();
				}
			};
		}

		var codeList = (DListView)vgui.Create( "DListView", DermaPanel );
		codeList.SetPos( 10, 30 );
		codeList.SetSize( 250, 150 );
		codeList.AddColumn( SGLanguage.GetMessage( "sgcscreen_dcode" ) );
		codeList.AddColumn( SGLanguage.GetMessage( "sgcscreen_desc" ) );
		codeList.SortByColumn( 1, true );

		{
			var list1 = codeList;
			updateCodes = () =>
			{
				list1.Clear();
				foreach ( var (k, v) in codes.ToList() )
				{
					list1.AddLine( k, v );
				}
			};
		}

		updateCodes();

		{
			var code1 = code; var desc1 = desc;
			codeList.OnRowSelected = ( self, id, selected ) =>
			{
				var codeSs = selected.GetColumnText( 1 );
				var descSs = selected.GetColumnText( 2 );
				code1.SetText( Lua.ToStr( codeSs ) );
				desc1.SetText( Lua.ToStr( descSs ) );
			};
		}

		//-------------------------------------------------------------

		codeLabel = vgui.Create( "DLabel", DermaPanel );
		codeLabel.SetPos( 270, 185 );
		codeLabel.SetText( SGLanguage.GetMessage( "sgcscreen_code" ) );

		descLabel = vgui.Create( "DLabel", DermaPanel );
		descLabel.SetPos( 360, 185 );
		descLabel.SetText( SGLanguage.GetMessage( "sgcscreen_desc" ) );

		code = vgui.Create( "DTextEntry", DermaPanel );
		code.SetPos( 270, 205 );
		code.SetSize( 80, 20 );
		code.SetText( "" );
		code.OnTextChanged = ( TextEntry ) =>
		{
			var pos = TextEntry.GetCaretPos();
			var len = TextEntry.GetValueString().Length;
			var letters = Lua.Sub( Digits( TextEntry.GetValueString() ), 1, 8 );
			TextEntry.SetText( letters );
			TextEntry.SetCaretPos( (int)math.Clamp( pos - ( len - letters.Length ), 0, letters.Length ) ); // Reset the caretpos!
		};

		desc = vgui.Create( "DTextEntry", DermaPanel );
		desc.SetPos( 360, 205 );
		desc.SetSize( 100, 20 );
		desc.SetText( "" );
		desc.SetAllowNonAsciiCharacters( true );

		// local addButton = ...: a second local of the same name; saveCodes (defined below both) sees this one
		addButton = vgui.Create( "DButton", DermaPanel );
		addButton.SetParent( DermaPanel );
		addButton.SetText( "" );
		addButton.SetImage( "icon16/add.png" );
		addButton.SetPos( 470, 205 );
		addButton.SetSize( 25, 20 );
		{
			var code2 = code; var desc2 = desc;
			addButton.DoClick = ( btn1 ) =>
			{
				var found = false;
				foreach ( var (k, v) in reset_codes.ToList() )
				{
					if ( Lua.RawEq( k, code2.GetValueString() ) || Lua.RawEq( v, desc2.GetValueString() ) )
					{
						found = true;
					}
				}

				if ( !found && Digits( code2.GetValueString() ) != "" && desc2.GetValueString() != "" )
				{
					reset_codes[Digits( code2.GetValueString() )] = desc2.GetValueString();
					updateResetCodes!();
				}
			};
		}
		var addButton2 = addButton;

		remButton = vgui.Create( "DButton", DermaPanel );
		remButton.SetParent( DermaPanel );
		remButton.SetText( "" );
		remButton.SetImage( "icon16/delete.png" );
		remButton.SetPos( 500, 205 );
		remButton.SetSize( 25, 20 );
		{
			var code2 = code; var desc2 = desc;
			remButton.DoClick = ( btn2 ) =>
			{
				var found = false;
				foreach ( var (k, v) in reset_codes.ToList() )
				{
					if ( Lua.RawEq( k, code2.GetValueString() ) || Lua.RawEq( v, desc2.GetValueString() ) )
					{
						found = true;
						reset_codes.Remove( k );
					}
				}

				if ( found )
				{
					code2.SetText( "" );
					desc2.SetText( "" );
					updateResetCodes!();
				}
			};
		}

		codeList = (DListView)vgui.Create( "DListView", DermaPanel );
		codeList.SetPos( 270, 30 );
		codeList.SetSize( 250, 150 );
		codeList.AddColumn( SGLanguage.GetMessage( "sgcscreen_rcode" ) );
		codeList.AddColumn( SGLanguage.GetMessage( "sgcscreen_desc" ) );
		codeList.SortByColumn( 1, true );

		{
			var list2 = codeList;
			updateResetCodes = () =>
			{
				list2.Clear();
				foreach ( var (k, v) in reset_codes.ToList() )
				{
					list2.AddLine( k, v );
				}
			};
		}

		updateResetCodes();

		{
			var code2 = code; var desc2 = desc;
			codeList.OnRowSelected = ( self, id, selected ) =>
			{
				var codeSs = selected.GetColumnText( 1 );
				var descSs = selected.GetColumnText( 2 );
				code2.SetText( Lua.ToStr( codeSs ) );
				desc2.SetText( Lua.ToStr( descSs ) );
			};
		}

		var saveClose = vgui.Create( "DButton", DermaPanel );
		saveClose.SetParent( DermaPanel );
		saveClose.SetText( SGLanguage.GetMessage( "sgcscreen_save" ) );
		saveClose.SetPos( 410, 240 );
		saveClose.SetSize( 110, 25 );
		saveClose.DoClick = ( btn3 ) =>
		{
			saveCodes!();
			DermaPanel.Close();
		};
		saveClose.SetImage( "icon16/disk.png" );

		var cancelButton = vgui.Create( "DButton", DermaPanel );
		cancelButton.SetParent( DermaPanel );
		cancelButton.SetText( SGLanguage.GetMessage( "sgcscreen_cancel" ) );
		cancelButton.SetPos( 10, 240 );
		cancelButton.SetSize( 110, 25 );
		cancelButton.DoClick = ( btn4 ) =>
		{
			DermaPanel.Close();
		};
		cancelButton.SetImage( "icon16/database_delete.png" );

		var checkLabel = (DCheckBoxLabel)vgui.Create( "DCheckBoxLabel", DermaPanel ); // local descLabel (a third local of the name)
		//descLabel:SetPos(140,240)
		checkLabel.SetText( SGLanguage.GetMessage( "sgcscreen_info" ) );
		checkLabel.SizeToContents();
		checkLabel.SetChecked( tobool( two_players ) ); // SetChecked is a FORCE_BOOL accessor
		var (x, y) = checkLabel.GetSize();
		checkLabel.SetPos( 130, 253 - ( y / 2 ) );
		checkLabel.OnChange = ( self, val ) =>
		{
			two_players = val ? 1.0 : 0.0;
		};

		var addButtonLast = addButton; // addButton in saveCodes is the second local
		saveCodes = () =>
		{
			addButtonLast.DoClick!( addButtonLast );
			addButton2.DoClick!( addButton2 );
			var stbl = new Dictionary<object, object?>
			{
				["codes"] = codes,
				["reset_codes"] = reset_codes,
				["two_players"] = two_players,
			};
			if ( otbl != null )
			{
				net.Start( "SGCScreen" );
				net.WriteEntity( ent );
				net.WriteTable( stbl );
				net.SendToServer();
			}
			else
			{
				var gtbl = util.TableToJSON( stbl, true );
				gmfile.Write( "stargate/sgcscreen.txt", gtbl );
			}
		};
	}

	/// <summary>net.Receive( "SGCScreen", function( len ) ... ) of the CLIENT block.</summary>
	static void ReceiveCodes( int len )
	{
		var ent = net.ReadEntity();
		var menu = util.tobool( net.ReadBit() );
		if ( menu )
		{
			SGC_Codes_Mgr( net.ReadTable() as Dictionary<object, object?>, ent );
		}
		else
		{
			net.Start( "SGCScreen" );
			net.WriteEntity( ent );
			/*local tbl = presets.GetTable("SGCScreen")
			if (table.Count(tbl)==0) then -- bug, table is empty after reload gmod
				tbl = LoadPresets()
				if (tbl and tbl.sgcscreen) then tbl = tbl.sgcscreen end
			end*/
			var tbl = util.JSONToTable( gmfile.Read( "stargate/sgcscreen.txt" ) ?? "" ) ?? new();

			net.WriteTable( tbl );
			net.SendToServer();
		}
	}
}
