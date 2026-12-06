using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// lua/stargate/server/cap.lua (the shield related functions, lines 110-180)
public static partial class StarGate
{
	public static Entity? FindShield( Entity ent )
	{
		Entity? gate = null;
		double dist = 10000;
		var pos = ent.GetPos();
		foreach ( var v in ents.FindByClass( "shield_core_button" ) )
		{
			var sg_dist = (pos - v.GetPos()).Length;
			if ( dist >= sg_dist )
			{
				dist = sg_dist;
				gate = v;
			}
		}
		return gate;
	}

	// StarGate.IsInsideShieldCore(ent, core): lives in ShimShieldCoreProvisional.cs until agent A's file is merged; see there.

	// added by AlexALX for nuke explosions
	// anywat it bit buggy with shield core somewhy, wrong angles or so
	public static bool IsInShield( Entity ent )
	{
		var pos = ent.GetPos();
		var shields = new[] { "shield", "ship_shield", "shield_core_buble" };

		foreach ( var s in shields )
		{
			foreach ( var v in ents.FindByClass( s ) )
			{
				var sh_dist = (pos - v.GetPos()).Length;
				if ( s == "shield" )
				{
					var sh = (IShieldEntity)v;
					if ( sh_dist <= sh.Size && !sh.IsContainment() )
					{
						return true;
					}
				}
				else if ( s == "ship_shield" )
				{
					double Size = 200;
					if ( sh_dist <= Size )
					{
						return true;
					}
				}
				else
				{
					var core = (IShieldCoreShape)v;
					if ( !core.CoreDepleted && core.HasEnabled && IsInsideShieldCore( ent, v ) )
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	public static Entity? GetMultipleOwner( Entity ent ) // Ugly, no validation, but works :p
	{
		var own = ent;
		if ( Gmod.IsValid( own ) )
		{
			if ( own.IsPlayer() ) return own;
			if ( own.Owner != null && own.Owner.IsPlayer() ) return own.Owner;

			own = ent.GetOwner()!;
			if ( Gmod.IsValid( own ) )
			{
				if ( own.IsPlayer() ) return own;
				if ( own.Owner != null && own.Owner.IsPlayer() ) return own.Owner;

				own = ent.GetOwner()!;
				if ( Gmod.IsValid( own ) )
				{
					if ( own.IsPlayer() ) return own;
					if ( own.Owner != null && own.Owner.IsPlayer() ) return own.Owner;
				}
			}
		}
		return null;
	}

	// ---- ramdom_names.lua (cap.lua lines 777-877) ----
	// This code makes it so gates get random names when they spawn! :D
	// Created by cartman300, edited by AlexALX

	// local function RandomAddress(max,exclude)
	static string RandomAddress( int max, string exclude )
	{
		var chr = "ABCDEFGHIJKLMNOPQRSTUVWXYZ@1234567890";
		var ret = "";
		while ( ret.Length < max )
		{
			var ll = math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			// local match = "[^"..ret..exclude.."%z]"; if !r:match(match) then continue end   (r is in ret..exclude)
			if ( (ret + exclude).Contains( r ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	// local function RandomNumber(max)
	static string RandomNumber( int max )
	{
		var exclude = "";
		var chr = "0123456789";
		var ret = "";
		while ( ret.Length < max )
		{
			var ll = math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			if ( (ret + exclude).Contains( r ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	// local function RandomString(max)
	static string RandomString( int max )
	{
		var exclude = "";
		var chr = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
		var ret = "";
		while ( ret.Length < max )
		{
			var ll = math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			if ( (ret + exclude).Contains( r ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	// local function RandomAll(max)
	static string RandomAll( int max )
	{
		var chr = "1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ";
		var ret = "";
		var exclude = "";
		while ( ret.Length < max )
		{
			var ll = math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			if ( (ret + exclude).Contains( r ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	/// <summary>Lua truthiness of an argument the hook passed (nil and false are false, 0 is true).</summary>
	static bool Truthy( object? o ) => o != null && o is not false;

	// function StarGate.RandomGateName(ply,ent,count,wire,mode)
	public static void RandomGateName( object? ply, object? ent_, object? count_ = null, object? wire = null, object? mode_ = null )
	{
		var conv = GetConVar( "stargate_random_address" );
		if ( conv != null && conv.GetBool() || Truthy( wire ) )
		{
			if ( ent_ is Cap.Stargate.StargateBase ent && Gmod.IsValid( ent ) && ent.IsStargate && ent.GetClass() != "stargate_orlin" )
			{
				double? mode = mode_ == null ? null : Convert.ToDouble( mode_ );
				if ( mode == null || mode <= 1 )
				{
					var randadr = "";
					if ( GetConVar( "stargate_group_system" ).GetBool() )
					{
						randadr = RandomAddress( 6, ent.GetGateGroup() );
					}
					else
					{
						randadr = RandomAddress( 6, "@0" );
					}
					var valid = false;
					foreach ( var v in ents.FindByClass( "stargate_*" ) )
					{
						if ( v is Cap.Stargate.StargateBase sg && sg.IsStargate )
						{
							if ( sg.GetGateGroup() == ent.GetGateGroup() && randadr == sg.GetGateAddress() )
							{
								valid = true; break;
							}
						}
					}
					var count = count_ == null ? 1 : Convert.ToDouble( count_ );
					if ( valid )
					{
						if ( count > 5 ) return; // fix infinity loop
						RandomGateName( ply, ent, count + 1, wire, mode_ ); return;
					}
					ent.SetGateAddress( randadr );
				}
				if ( mode == null || mode <= 0 || mode >= 2 )
				{
					if ( ent.GetClass() == "stargate_atlantis" )
					{
						ent.SetGateName( "M" + RandomNumber( 1 ) + RandomString( 1 ) + "-" + RandomNumber( 1 ) + RandomAll( 2 ) );
					}
					else if ( ent.GetClass() == "stargate_supergate" )
					{
						ent.SetGateName( RandomAll( 7 ) );
					}
					else if ( ent.GetClass() == "stargate_universe" )
					{
						ent.SetGateName( "U-" + RandomNumber( 5 ) );
					}
					else
					{
						ent.SetGateName( "P" + RandomNumber( 1 ) + RandomString( 1 ) + "-" + RandomNumber( 1 ) + RandomAll( 2 ) );
					}
				}
			}
		}
	}

	public static void PTrace( Entity ent, Entity p )
	{
		// local trace = util.GetPlayerTrace(p); local t=util.TraceLine(trace);
		// Msg("Player trace for "..p:GetName().."/n"); Msg("HitPos "..ent:WorldToLocal(t.HitPos).."/n"); Msg("HitNormal "..t.HitNormal.."/n");
		// GAP: util.GetPlayerTrace is not in the shim; and "HitPos "..vector is a Lua error (a vector is not concatenable)
		throw new LuaError( "attempt to call field 'GetPlayerTrace' (a nil value)" );
	}

	public static void Debug( Entity ent, string msg )
	{
		Msg( "Error in " + ent.GetClass() + " - " + msg + "/n" );
	}

	public static void Debug2( string msg1, string msg2 )
	{
		Msg( msg1 + " - " + msg2 + "/n" );
	}

	public static (int, List<Entity>) FindKino( Entity p )
	{
		var number = 0;
		var KinoEnt = new List<Entity>();
		foreach ( var v in ents.FindByClass( "kino_ball*" ) )
		{
			if ( v["Owner"] == (object?)p || v.Owner == p )
			{
				KinoEnt.Add( v );
				number = number + 1;
			}
		}
		return (number, KinoEnt);
	}

	// Jams the given gate, preventing it from closing the current connection
	// Also overrides USE key behaviour on the gate so that this key instead toggles the iris
	// Returns: whether the gate could be jammed
	// GAP: the Lua rebinds instance functions (gate.Close = DummyFunction ...); see the Dummy* flags of StargateBase. Jam* here is the same mechanism
	// for the local gate whose ActivateStargate is replaced by a function that un-jams the remote gate first (<see cref="StargateBase.JamUnjamsOnActivate"/>).
	public static bool JamRemoteGate( Entity? gate_ )
	{
		if ( gate_ == null || gate_.IsValid() == false )
		{
			Msg( "The stargate passed to JamRemoteGate(gate) is not valid.\n" );
			return false;
		}
		var gate = (StargateBase)gate_;
		if ( IsStargateOpen( gate ) == false ||
			IsStargateOutbound( gate ) )
		{
			Msg( "The stargate passed to JamRemoteGate(gate) does not have an outbound wormhole open.\n" );
			return false;
		}
		else if ( gate.jammed == true )
		{
			return true;
		}

		// function DummyFunction(...) return false end  (a global of the Lua: nothing else reads it)

		// Override remote gate's functions to prevent shutdown

		gate.backups = new GateBackups();

		// gate.backups.AcceptInput = gate.AcceptInput; gate.AcceptInput = DummyFunction  (no flag: stargate_base has no ENT:AcceptInput)

		// Do not simply disable pressing the 'use' key on a gate - instead make this toggle the iris (the one function of the remote gate that should not be disabled)
		/*gate.backups.Use = gate.Use
		gate.Use = function() ... end */

		gate.DummyEmergencyShutdown = true; // gate.backups.EmergencyShutdown = gate.EmergencyShutdown; gate.EmergencyShutdown = DummyFunction
		gate.DummyDeactivateStargate = true; // gate.backups.DeactivateStargate = gate.DeactivateStargate; gate.DeactivateStargate = DummyFunction
		gate.DummyClose = true; // gate.backups.Close = gate.Close; gate.Close = DummyFunction
		gate.DummyActivateStargate = true; // gate.backups.ActivateStargate = gate.ActivateStargate; gate.ActivateStargate = DummyFunction
		gate.DummyOpen = true; // gate.backups.Open = gate.Open; gate.Open = DummyFunction

		gate.backups.auto_close = gate.auto_close;
		gate.auto_close = false;

		gate.jammed = true;

		var localGate = (StargateBase)GetRemoteStargate( gate )!;

		localGate.backups = new GateBackups();

		// Override local gate's functions to un-jam the remote gate when the connection is closed locally

		// localGate.backups.AcceptInput = localGate.AcceptInput; localGate.AcceptInput = function(name, activator, caller) ... end
		// (no flag: nothing calls an AcceptInput of a stargate_base)

		// For compatibility with UnJamGate
		//localGate.backups.Use = localGate.Use

		localGate.DummyEmergencyShutdown = true; // localGate.backups.EmergencyShutdown = localGate.EmergencyShutdown; localGate.EmergencyShutdown = DummyFunction
		localGate.DummyDeactivateStargate = true; // localGate.backups.DeactivateStargate = localGate.DeactivateStargate; localGate.DeactivateStargate = DummyFunction

		// localGate.backups.ActivateStargate = localGate.ActivateStargate; localGate.ActivateStargate = function(inbound, fast) ... end
		localGate.JamUnjamsOnActivate = true;

		localGate.DummyOpen = true; // localGate.backups.Open = localGate.Open; localGate.Open = DummyFunction
		localGate.DummyClose = true; // localGate.backups.Close = localGate.Close; localGate.Close = DummyFunction

		localGate.backups.auto_close = localGate.auto_close;
		localGate.auto_close = false;

		localGate.jammed = true;

		return true;
	}

	public static bool UnJamGate( Entity? gate_ )
	{
		if ( gate_ == null )
		{
			Msg( "The stargate passed to UnJamGate(gate) cannot be nil.\n" );
			return false;
		}
		else if ( gate_.IsValid() == false )
		{
			return false;
		}
		var gate = (StargateBase)gate_;
		if ( gate.jammed != true || gate.backups == null )
		{
			return true;
		}

		// gate.AcceptInput = gate.backups.AcceptInput
		//gate.Use = gate.backups.Use -- create crash now when activate gate after UnJamGate, havn't ideas why
		gate.DummyEmergencyShutdown = false; // gate.EmergencyShutdown = gate.backups.EmergencyShutdown
		gate.DummyDeactivateStargate = false; // gate.DeactivateStargate = gate.backups.DeactivateStargate
		gate.DummyClose = false; // gate.Close = gate.backups.Close
		gate.DummyActivateStargate = false; // gate.ActivateStargate = gate.backups.ActivateStargate
		gate.JamUnjamsOnActivate = false; // (the same assignment when the function was the un-jamming one of the local gate)
		gate.DummyOpen = false; // gate.Open = gate.backups.Open
		gate.auto_close = gate.backups.auto_close;

		gate.jammed = false;

		return UnJamGate( GetRemoteStargate( gate ) );
	}

	public static bool JamDHD( Entity? dhd, double duration )
	{
		if ( dhd == null )
		{
			Msg( "The DHD passed to JamDHD(dhd) cannot be nil.\n" );
			return false;
		}
		else if ( dhd.IsValid() == false )
		{
			return false;
		}

		if ( dhd is Wire.Cap.Dhd.DhdBase d )
		{
			d.SetBusy( duration );
		}
		else
		{
			dhd["busy"] = true;
		}

		return true;
	}

	public static bool UnJamDHD( Entity? dhd )
	{
		if ( dhd == null )
		{
			Msg( "The DHD passed to UnJamDHD(dhd) cannot be nil.\n" );
			return false;
		}
		else if ( dhd.IsValid() == false )
		{
			return false;
		}

		if ( dhd is Wire.Cap.Dhd.DhdBase d ) d.busy = false; else dhd["busy"] = false;
		return true;
	}

	public static Entity? GetGateMarker( Entity? gate )
	{
		if ( gate == null )
		{
			Msg( "Gate passed to GetGateMarker(gate) cannot be nil.\n" );
			return null;
		}

		if ( gate["centreMarker"] == null )
		{
			var m = ents.Create( "info_target" );
			gate["centreMarker"] = m;
			m.SetPos( GetEntityCentre( gate )!.Value );
			m.SetName( "GateMarker" + gate.EntIndex() );
			m.Spawn();
			m.SetParent( gate );
		}

		return gate["centreMarker"] as Entity;
	}

	public static double? GetStargateEnergyCapacity( Entity gate )
	{
		if ( HasResourceDistribution && ( gate["resources"] != null || gate["resources2"] != null ) )
		{
			return gate.GetUnitCapacity( "energy" );
		}
		else
		{
			return gate["capacity"] as double?;
		}
	}

	public static void SetStargateEnergyCapacity( Entity gate, double capacity )
	{
		if ( HasResourceDistribution )
		{
			gate.AddResource( "energy", capacity );
		}

		gate["capacity"] = capacity;
	}

	// StarGate.MakeStargateUseEnergy(gate): nothing in the CAP Lua calls it (it rebinds gate.Think / gate.ActivateStargate and needs gate.backups.Think).
	// GAP: not translated; the call site would be the only way to reach it.

	// Credit to aVoN for this function originally
	// Has since been cleaned up and modified to work with both old and new gates
	public static void DestroyStargate( Entity gate_ )
	{
		var gate = (StargateBase)gate_;
		if ( !IsStargateDialling( gate ) &&
			( gate["last_vaporize"] == null || (double)gate["last_vaporize"]! + 10 < CurTime() ) )
		{
			gate["last_vaporize"] = CurTime();

			if ( gate["use_nuke"] == null || gate["use_nuke"] is true )
			{
				var nuke = (Wire.Cap.Ents.GateNuke?)ents.Create( "gate_nuke" );

				if ( nuke != null && nuke.IsValid() )
				{
					nuke.Setup( GetEntityCentre( gate )!.Value, 100 );
					nuke.Spawn();
					nuke.Activate();
				}
			}
			else
			{
				var gatePos = GetEntityCentre( gate )!.Value;

				var fx = new EffectData();
				fx.SetOrigin( gatePos );
				util.Effect( "Unstable_Explosion", fx );

				// util.BlastDamage(gate.Entity, gate, gatePos, 2048, 1000)
				util.BlastDamage( gate, gate, gatePos, 2048, 1000 );
			}

			UnJamGate( gate );
			if ( IsValid( GetRemoteStargate( gate ) ) )
			{
				( (StargateBase)GetRemoteStargate( gate )! ).DeactivateStargate( true );
			}
			gate.DeactivateStargate( true );

			if ( IsProtectedByGateSpawner( gate ) == false )
			{
				foreach ( var dhd in gate.FindDHD() )
				{
					if ( IsProtectedByGateSpawner( (Entity)dhd ) == false )
					{
						( (Entity)dhd ).Remove();
					}
				}

				timer.Simple( 1, () => { if ( IsValid( gate ) ) gate.Remove(); } );
			}
			else
			{
				gate["excessPower"] = 0.0;
				gate["isOverloading"] = false; // Reset this so that the gate can be overloaded again in the future
			}
		}
	}

	// -- IsJammingOnline(pos,ent) is inside a /* this will be added later when finish function */ comment block of cap.lua (it does not even parse): not code.

	// From stargate group system by AlexALX
	// messageblock = messageblock or {};
	static readonly Dictionary<string, bool> messageblock = new();

	public static void ReloadSystem( bool groupsystem )
	{
		if ( messageblock.TryGetValue( groupsystem.ToString().ToLower(), out var blocked ) && blocked ) { return; }
		var system = "Galaxy System";
		if ( groupsystem )
		{
			system = "Group System";
		}
		foreach ( var v in player.GetHumans() )
		{
			v.SendLua( "LocalPlayer():ChatPrint(SGLanguage.GetMessage(\"stargate_reload\",\"" + system + "\"))" );
		}
		RunConsoleCommand( "stargate_reload" );
		if ( groupsystem.ToString().ToLower() == "true" )
		{
			messageblock["false"] = false;
		}
		else if ( groupsystem.ToString().ToLower() == "false" )
		{
			messageblock["true"] = false;
		}
		messageblock[groupsystem.ToString().ToLower()] = true;
		timer.Remove( "_StarGate.ReloadSystemMessage" );
		timer.Create( "_StarGate.ReloadSystemMessage", 5.25, 1,
			() =>
			{
				messageblock[groupsystem.ToString().ToLower()] = false;
				ReloadedSystemMessage();
			}
		);
	}

	public static void ReloadedSystemMessage()
	{
		foreach ( var v in player.GetHumans() )
		{
			v.SendLua( "LocalPlayer():ChatPrint(SGLanguage.GetMessage(\"stargate_reloaded\"))" );
		}
	}

	// hook.Add("PlayerAuthed","CAP_PlayerAuthedMSG",function(ply) ... end)  (registered by RegisterServerCapHooks)
	static object? CAP_PlayerAuthedMSG( object?[] a )
	{
		var ply = (Entity)a[0]!;
		if ( game.SinglePlayer() ) return null;
		var tbl = new[] { "STEAM_0:0:15310103", "STEAM_0:1:44681506", "STEAM_0:0:30148988" };
		if ( Array.IndexOf( tbl, ply.AsPlayer?.SteamID() ) >= 0 )
		{
			PrintMessage( HUD_PRINTTALK, ply.Name() + ", one of the creators of the Carter Addon Pack has joined the game." );
			PrintMessage( HUD_PRINTTALK, "Great him welcome and feel free to ask any questions regarding the addon." );
		}
		return null;
	}

	//####################
	// stargateextras.lua
	//####################

	// Registers an entity with the system
	public static bool RegisterWithDamageSystem( Entity entity )
	{
		// if(CombatDamageSystem) then CDS_Spawned(entity) return true
		// elseif(gcombat) then gcombat.registerent(entity, entity:Health()) return true
		// GAP: neither CombatDamageSystem nor gcombat exist in S&box (both globals are nil), so the Lua answers false here too
		return false;
	}

	/// <summary>The file level of cap.lua: hook.Add("PlayerSpawnedSENT","RandomGateName",StarGate.RandomGateName).</summary>
	public static void RegisterServerCapHooks()
	{
		hook.Add( "PlayerSpawnedSENT", "RandomGateName", a => { RandomGateName( a.Length > 0 ? a[0] : null, a.Length > 1 ? a[1] : null, a.Length > 2 ? a[2] : null, a.Length > 3 ? a[3] : null, a.Length > 4 ? a[4] : null ); return null; } );
		hook.Add( "PlayerAuthed", "CAP_PlayerAuthedMSG", CAP_PlayerAuthedMSG );
		RegisterSharedInitHooks(); // shared/init.lua weapon.lua part
		hook.Add( "InitPostEntity", "LoadPhysicsModule", a => { InitPostEntity(); return null; } ); // shared/cap.lua
	}
}
