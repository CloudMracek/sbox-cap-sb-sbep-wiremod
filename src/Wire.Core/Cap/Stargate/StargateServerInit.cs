using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Iris;
using Wire.Cap.Shield;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/stargate/server/init.lua (the parts that are not config files or spawning: StarGate.Hook.PlayerInitialSpawn, the KeyPress hook that
// sends the gate data to a player, stargate_close_all / stargate_open_all_iris / stargate_shutdown_shields).
// StarGate.LoadConfig / LoadGroupConfig (the INI config) are in Gmod/StarGateServerInitConfig.cs (namespace Wire.Gmod, where the StarGate class is). The spawn functions of the file are CapCreator.cs.
// ======================================================================================================================================

public static class StargateServerInit
{
	/// <summary>StarGate.CFG.SYNC: name -> key -> value. Filled by StarGate.LoadConfig.</summary>
	public static Dictionary<string, Dictionary<string, object>> CFG_SYNC = new();
	/// <summary>StarGate.CFG.DTOOL: the disabled tools.</summary>
	public static Dictionary<string, bool> CFG_DTOOL = new();
	/// <summary>StarGate.Hook.PlayerInitialSpawn is defined (it is nil while LoadConfig runs the first time, further down in the file).</summary>
	public static bool HookDefined;

	/// <summary>The file level of the server init: the hooks and console commands.</summary>
	public static void Register()
	{
		util.AddNetworkString( "_SGCUSTOM_GROUPS" );
		StarGate.LoadConfig();
		StarGate.LoadGroupConfig();
		concommand.Add( "stargate_reloadconfig", StarGate.LoadConfig );

		// hook.Add("PlayerInitialSpawn","StarGate.Hook.PlayerInitialSpawn",StarGate.Hook.PlayerInitialSpawn);
		HookDefined = true;
		hook.Add( "PlayerInitialSpawn", "StarGate.Hook.PlayerInitialSpawn", a => { PlayerInitialSpawn( a.Length > 0 ? a[0] as Entity : null, false ); return null; } );
		util.AddNetworkString( "StarGate_CFG" );

		// Sends NWData of the gates to a client@aVoN
		// If a new player joins the server, he normally does not have Networked Data which has been set before he joined. This hook forces to resend the date to everyone if he presses
		// "MoveForward" the first time just after he joined. Before I used a Think, but I think this was useless networked data.
		var joined = new HashSet<Entity>();
		hook.Add( "KeyPress", "StarGate.KeyPress.SendGateData", a =>
		{
			var p = a[0] as Entity;
			var key = Convert.ToInt32( a[1] );
			if ( p != null && !joined.Contains( p ) && key == IN_FORWARD )
			{
				joined.Add( p ); // Do not call this hook twice!
				foreach ( var v in ents.FindByClass( "stargate_*" ) )
				{
					if ( v.IsStargate )
					{
						var g = (StargateBase)v;
						v.SetNetworkedString( "Address", "" ); // "Reset old value" to cause an immediate update in the next step below
						v.SetNWString( "Address", g.GateAddress );
						v.SetNWString( "Group", "" ); // "Reset old value" to cause an immediate update in the next step below
						v.SetNWString( "Group", g.GateGroup );
						v.SetNWString( "Name", "" ); // "Reset old value" to cause an immediate update in the next step below
						v.SetNWString( "Name", g.GateName );
						v.SetNWBool( "Private", !g.GatePrivat ); // "Reset old value" to cause an immediate update in the next step below
						v.SetNWBool( "Private", g.GatePrivat );
						v.SetNWBool( "Locale", !g.GateLocal ); // "Reset old value" to cause an immediate update in the next step below
						v.SetNWBool( "Locale", g.GateLocal );
						v.SetNWBool( "Galaxy", !g.GateGalaxy );
						v.SetNWBool( "Galaxy", g.GateGalaxy );
						v.SetNWBool( "Blocked", !g.GateBlocked );
						v.SetNWBool( "Blocked", g.GateBlocked );
						g.SendGateInfo( p );
						g.ConvarsThink( true );
					}
				}
				foreach ( var v in ents.FindByClass( "atlantis_transporter" ) )
				{
					net.Start( "UpdateAtlTP" );
					net.WriteInt( v.EntIndex(), 16 );
					net.WriteInt( 3, 4 );
					net.WriteString( v["TName"] as string ?? "" );
					net.WriteBit( v["TPrivate"] is true );
					net.Send( p );
				}
			}
			return null;
		} );

		concommand.Add( "cap_giveswep", CAP_CCGiveSWEP );
		concommand.Add( "cap_spawnswep", ( ply, cmd, args ) => CAP_Spawn_Weapon( ply, args.Length > 0 ? args[0] : null, null ) );
		concommand.Add( "cap_spawnnpc", ( ply, cmd, args ) => CAP_Spawn_NPC( ply, args.Length > 0 ? args[0] : null, args.Length > 1 ? args[1] : null, null ) );
		// concommand.Add( "cap_spawnsent", ... CAP_Spawn_SENT ): GAP, CAP_Spawn_SENT is a method of the cap_creator tool (Tools/CapStools/CapCreator.cs)

		concommand.Add( "stargate_close_all", StarGate_CloseAll );
		concommand.Add( "stargate_open_all_iris", StarGate_OpenAll );
		concommand.Add( "stargate_shutdown_shields", StarGate_ShutdownShields );
	}

	/// <summary>Starts syncing the CFG from the server to the client @aVoN (StarGate.Hook.PlayerInitialSpawn(p, reload)).</summary>
	public static void PlayerInitialSpawn( Entity? p, bool reload )
	{
		// Now start syncing the config (also tells the client, SGPack is installed - just to be sure)
		if ( p != null && IsValid( p ) && p.IsPlayer() || reload )
		{
			net.Start( "StarGate_CFG" );
			net.WriteString( "_CFG_RELOAD_" );
			if ( reload ) net.Broadcast(); else net.Send( p );
		}
		foreach ( var (name, data) in CFG_SYNC )
		{
			if ( p != null && IsValid( p ) && p.IsPlayer() || reload ) // Prevents crashing (must be done everytime we send a umsg!)
			{
				net.Start( "StarGate_CFG" );
				net.WriteString( name ); // Tell the client, what CFG node
				net.WriteUInt( data.Count, 8 ); // Tell the client, how much data will follow
				foreach ( var (k, v) in data )
				{
					net.WriteString( k ); // Tell the client, what's the keys name
					if ( v is bool b )
					{
						net.WriteUInt( 0, 8 ); // I'm a bool
						net.WriteBit( b );
					}
					else if ( v is string s )
					{
						net.WriteUInt( 1, 8 ); // I'm a string
						net.WriteString( s );
					}
					else // I'm a sort of number
					{
						var d = Convert.ToDouble( v );
						if ( d != Math.Ceiling( d ) ) // I'm a float
						{
							net.WriteUInt( 2, 8 );
							net.WriteDouble( d );
						}
						else if ( d > -128 && d < 127 ) // I'm a Char
						{
							net.WriteUInt( 3, 8 );
							net.WriteInt( (int)d, 8 );
						}
						else if ( d > -32768 && d < 32767 ) // I'm a short
						{
							net.WriteUInt( 4, 8 );
							net.WriteInt( (int)d, 16 );
						}
						else // I'm a long
						{
							net.WriteUInt( 5, 8 );
							net.WriteInt( (int)d, 32 );
						}
					}
				}
				if ( reload ) net.Broadcast(); else net.Send( p );
			}
		}
	}

	static void StarGate_CloseAll( Entity ply, string cmd, string[] args )
	{
		if ( IsValid( ply ) && !ply.IsAdmin() ) { ply.PrintMessage( HUD_PRINTCONSOLE, "Yor are not admin!" ); return; }
		timer.Simple( 0.1, () =>
		{
			foreach ( var v in ents.FindByClass( "stargate_*" ) )
			{
				if ( v.IsStargate )
				{
					( (StargateBase)v ).AbortDialling();
				}
			}
		} );
		if ( IsValid( ply ) )
			ply.PrintMessage( HUD_PRINTCONSOLE, "All gates closed! (not including blocked stargates by some devices)" );
		else
			print( "All gates closed! (not including blocked stargates by some devices)" );
	}

	static void StarGate_OpenAll( Entity ply, string cmd, string[] args )
	{
		if ( IsValid( ply ) && !ply.IsAdmin() ) { ply.PrintMessage( HUD_PRINTCONSOLE, "Yor are not admin!" ); return; }
		timer.Simple( 0.1, () =>
		{
			foreach ( var v in ents.FindByClass( "*_iris" ) )
			{
				if ( v.IsIris )
				{
					if ( v is StargateIris si ) si.TrueActivate( true );
					else if ( v is GoauldIris gi ) gi.TrueActivate( true );
				}
			}
		} );
		if ( IsValid( ply ) )
			ply.PrintMessage( HUD_PRINTCONSOLE, "All iris is opened!" );
		else
			print( "All iris is opened!" );
	}

	static void StarGate_ShutdownShields( Entity ply, string cmd, string[] args )
	{
		if ( IsValid( ply ) && !ply.IsAdmin() ) { ply.PrintMessage( HUD_PRINTCONSOLE, "Yor are not admin!" ); return; }
		timer.Simple( 0.1, () =>
		{
			foreach ( var v in ents.FindByClass( "shield_generator" ) )
			{
				var g = (ShieldParent)v;
				if ( g.Enabled() )
				{
					g.Status( false );
				}
			}
			foreach ( var v in ents.FindByClass( "shield_core" ) )
			{
				var c = (ShieldCore)v;
				if ( IsValid( c.Shield ) && c.Buble is { Enabled: true } )
				{
					c.Status( false );
				}
			}
		} );
		if ( IsValid( ply ) )
			ply.PrintMessage( HUD_PRINTCONSOLE, "All shields shutdown!" );
		else
			print( "All shields shutdown!" );
	}

	// ---- spawning of the file: weapons and NPCs (CAP_Spawn_SENT is Tools/CapStools/CapCreator.cs) ----

	/// <summary>The "Carter Addon Pack - Unknown Error" / ShowError block that starts CAP_CCGiveSWEP, CAP_Spawn_Weapon and CAP_Spawn_NPC: true when it stops the spawn.</summary>
	static bool GroupErrorStops( Entity player )
	{
		if ( StarGate_Group.Error == true ) { StarGate_Group.ShowError( player ); return true; }
		else if ( StarGate_Group.Error == null )
		{
			Msg( "Carter Addon Pack - Unknown Error\n" );
			player.SendLua( "Msg(\"Carter Addon Pack - Unknown Error\\n\")" );
			player.SendLua( "GAMEMODE:AddNotify(\"Carter Addon Pack: Unknown Error\", NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return true;
		}
		return false;
	}

	/// <summary>The entry of list.Get("CAP.Weapon") whose ClassName is the name.</summary>
	static Swep? FindCapWeapon( string name )
	{
		foreach ( var (k, v) in list.Get( "CAP.Weapon" ) )
		{
			if ( v is Swep sw && sw.GetClass() == name ) return sw;
		}
		return null;
	}

	public static void CAP_CCGiveSWEP( Entity player, string command, string[] arguments )
	{
		if ( arguments.Length == 0 ) return;

		if ( GroupErrorStops( player ) ) return;

		// Make sure this is a SWEP
		var swep = FindCapWeapon( arguments[0] );

		if ( swep == null ) return;

		// You're not allowed to spawn this!
		if ( StarGate.NotSpawnable( arguments[0], player, "swep" ) ) return;

		// if ( !gamemode.Call( "PlayerGiveSWEP", player, arguments[1], swep ) ) then return end: the gamemode's own answer is the engine's; a hook that says false stops it
		if ( gamemode.Call( "PlayerGiveSWEP", player, arguments[0], swep ) is false ) return;

		MsgAll( "Giving " + player.Nick() + " a " + swep.GetClass() + "\n" );
		player.Give( swep.GetClass() );
		// And switch to it
		player.SelectWeapon( swep.GetClass() );
	}

	// Give a swep.. duh.
	public static void CAP_Spawn_Weapon( Entity Player, string? wepname, TraceRes? tr )
	{
		if ( wepname == null ) return;

		if ( GroupErrorStops( Player ) ) return;

		var swep = FindCapWeapon( wepname );

		// Make sure this is a SWEP
		if ( swep == null ) return;

		// You're not allowed to spawn this!
		if ( StarGate.NotSpawnable( wepname, Player, "swep" ) ) return;

		if ( gamemode.Call( "PlayerSpawnSWEP", Player, wepname, swep ) is false ) return;

		if ( tr == null )
		{
			tr = Player.GetEyeTraceNoCursor();
		}

		if ( !tr.Hit ) return;

		var entity = ents.Create( swep.GetClass() );

		if ( IsValid( entity ) )
		{
			entity.SetPos( tr.HitPos + tr.HitNormal * 32 );
			entity.Spawn();

			gamemode.Call( "PlayerSpawnedSWEP", Player, entity );
		}
	}

	/// <summary>An entry of list.Get("CAP.NPC") / list.Get("NPC"): a table of the fields of the Lua (Class, Model, Offset ...).</summary>
	static object? NpcField( object NPCData, string key ) => NPCData is IDictionary<string, object?> d && d.TryGetValue( key, out var v ) ? v : null;
	static bool NpcFlag( object NPCData, string key ) => NpcField( NPCData, key ) is { } v && !(v is bool b && !b);

	static Entity? InternalSpawnNPC( Entity Player, Vec3 Position, Vec3 Normal, string Class, string? Equipment )
	{
		var NPCList = list.Get( "CAP.NPC" );
		if ( !NPCList.TryGetValue( Class, out var NPCData ) || NPCData == null )
		{
			// Don't let them spawn this entity if it isn't in our NPC Spawn list.
			// We don't want them spawning any entity they like!
			return null;
		}

		// we have own check
		//if ( NPCData.AdminOnly && !Player:IsAdmin() ) then return end

		var bDropToFloor = false;

		//
		// This NPC has to be spawned on a ceiling ( Barnacle )
		//
		if ( NpcFlag( NPCData, "OnCeiling" ) && new Vec3( 0, 0, -1 ).Dot( Normal ) < 0.95 )
		{
			return null;
		}

		//
		// This NPC has to be spawned on a floor ( Turrets )
		//
		if ( NpcFlag( NPCData, "OnFloor" ) && new Vec3( 0, 0, 1 ).Dot( Normal ) < 0.95 )
		{
			return null;
		}
		else
		{
			bDropToFloor = true;
		}

		if ( NpcFlag( NPCData, "NoDrop" ) ) bDropToFloor = false;

		//
		// Offset the position
		//
		var Offset = NpcField( NPCData, "Offset" ) is { } o ? Convert.ToDouble( o ) : 32;
		Position = Position + Normal * Offset;

		// fix for some weapons, get best variant between two npc classes @ AlexALX
		var comb_weaps = new[] { "none", "weapon_stunstick", "weapon_smg1", "weapon_ar2", "weapon_shotgun", "weapon_annabelle", "weapon_crossbow", "weapon_rpg" };
		var NPCClass = (string?)NpcField( NPCData, "Class" ) ?? "";
		if ( Equipment != null && Array.IndexOf( comb_weaps, Equipment ) >= 0 && NPCClass == "npc_metropolice" )
		{
			((IDictionary<string, object?>)NPCData)["Class"] = NPCClass = "npc_combine_s";
		}

		// Create NPC
		var NPC = ents.Create( NPCClass );
		if ( !IsValid( NPC ) ) return null;

		NPC.SetPos( Position );

		// Rotate to face player (expected behaviour)
		var Angles = new Ang( 0, 0, 0 );

		if ( IsValid( Player ) )
		{
			Angles = Player.GetAngles();
		}

		Angles = new Ang( 0, Angles.Y + 180, 0 ); // Angles.pitch = 0; Angles.roll = 0; Angles.yaw = Angles.yaw + 180

		if ( NpcField( NPCData, "Rotate" ) is Ang rot ) Angles = Angles + rot;

		NPC.SetAngles( Angles );

		//
		// This NPC has a special model we want to define
		//
		if ( NpcField( NPCData, "Model" ) is string model )
		{
			NPC.SetModel( model );
		}

		//
		// This NPC has a special texture we want to define
		//
		if ( NpcField( NPCData, "Material" ) is string material )
		{
			NPC.SetMaterial( material );
		}

		//
		// Spawn Flags
		//
		var SpawnFlags = bit.bor( 512, 1024 ) /* SF_NPC_FADE_CORPSE, SF_NPC_ALWAYSTHINK */;
		if ( NpcField( NPCData, "SpawnFlags" ) is { } sf ) SpawnFlags = bit.bor( SpawnFlags, Convert.ToDouble( sf ) );
		if ( NpcField( NPCData, "TotalSpawnFlags" ) is { } tsf ) SpawnFlags = Convert.ToDouble( tsf );
		NPC.SetKeyValue( "spawnflags", SpawnFlags );

		//
		// Optional Key Values
		//
		if ( NpcField( NPCData, "KeyValues" ) is IDictionary<string, object?> kvs )
		{
			foreach ( var (k, v) in kvs )
			{
				NPC.SetKeyValue( k, v );
			}
		}

		//
		// This NPC has a special skin we want to define
		//
		if ( NpcField( NPCData, "Skin" ) is { } skin )
		{
			NPC.SetSkin( Convert.ToInt32( skin ) );
		}

		//
		// What weapon should this mother be carrying
		//

		// Check if this is a valid entity from the list, or the user is trying to fool us.
		var valid = false;
		foreach ( var v in list.GetAdded( "NPCUsableWeapons" ) )
		{
			if ( v is NpcWeapon w && w.Class == Equipment ) { valid = true; break; }
		}

		if ( Equipment != null && Equipment != "none" && valid )
		{
			NPC.SetKeyValue( "additionalequipment", Equipment );
			NPC["Equipment"] = Equipment;
		}

		// DoPropSpawnedEffect( NPC ): GAP, the spawn effect of the sandbox gamemode (a client effect)

		NPC.Spawn();
		NPC.Activate();

		// special fix... @ AlexALX
		if ( NpcField( NPCData, "Model" ) is string model2 && NPCClass == "npc_metropolice" )
		{
			NPC.SetModel( model2 );
		}

		if ( bDropToFloor && !NpcFlag( NPCData, "OnCeiling" ) )
		{
			// NPC:DropToFloor(): GAP, no DropToFloor in the shim
		}

		return NPC;
	}

	public static void CAP_Spawn_NPC( Entity player, string? NPCClassName, string? WeaponName, TraceRes? tr )
	{
		if ( NPCClassName == null ) return;

		if ( GroupErrorStops( player ) ) return;

		// Give the gamemode an opportunity to deny spawning
		if ( StarGate.NotSpawnable( NPCClassName, player, "npc" ) ) return;

		if ( gamemode.Call( "PlayerSpawnNPC", player, NPCClassName, WeaponName ) is false ) return;

		if ( tr == null )
		{
			var vStart = player.GetShootPos();
			var vForward = player.GetAimVector();

			var trace = new Trace { start = vStart, endpos = vStart + vForward * 2048 };
			trace.filter.Add( player );

			tr = util.TraceLine( trace );
		}

		// Create the NPC is you can.
		var SpawnedNPC = InternalSpawnNPC( player, tr.HitPos, tr.HitNormal, NPCClassName, WeaponName );
		if ( !IsValid( SpawnedNPC ) ) return;

		// Give the gamemode an opportunity to do whatever
		if ( IsValid( player ) )
		{
			gamemode.Call( "PlayerSpawnedNPC", player, SpawnedNPC );
		}

		// See if we can find a nice name for this NPC..
		var NPCList = list.Get( "NPC" );
		string? NiceName = null;
		if ( NPCList.TryGetValue( NPCClassName, out var nl ) && nl != null )
		{
			NiceName = NpcField( nl, "Name" ) as string;
		}

		// Add to undo list
		undo.Create( "NPC" );
		undo.SetPlayer( player );
		undo.AddEntity( SpawnedNPC );
		if ( NiceName != null )
		{
			undo.SetCustomUndoText( "Undone " + NiceName );
		}
		undo.Finish( "NPC (" + NPCClassName + ")" );

		// And cleanup
		player.AddCleanup( "npcs", SpawnedNPC );

		player.SendLua( "achievements.SpawnedNPC()" );
	}
}
