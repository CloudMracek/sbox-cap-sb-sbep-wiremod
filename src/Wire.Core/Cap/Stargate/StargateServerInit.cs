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
// The spawn functions of the file are CapCreator.cs, the INI config (StarGate.LoadConfig / LoadGroupConfig) is the GAP of ShimCapSettings.cs.
// ======================================================================================================================================

public static class StargateServerInit
{
	/// <summary>StarGate.CFG.SYNC: name -> key -> value. GAP: filled by StarGate.LoadConfig, which is not translated (see <see cref="StarGate.LoadConfigHost"/>).</summary>
	public static readonly Dictionary<string, Dictionary<string, object>> CFG_SYNC = new();

	/// <summary>The file level of the server init: the hooks and console commands.</summary>
	public static void Register()
	{
		// hook.Add("PlayerInitialSpawn","StarGate.Hook.PlayerInitialSpawn",StarGate.Hook.PlayerInitialSpawn);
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
}
