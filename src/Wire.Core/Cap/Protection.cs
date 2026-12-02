using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap;

/// <summary>lua/stargate/shared/protection.lua (aVoN): the protection and restriction hooks, registered once per world by <see cref="Load"/>.</summary>
public static class Protection
{
	// DEBUG: no global of that name is set anywhere in CAP, so the `and not DEBUG` of the Lua is always true.
	const bool DEBUG = false;
	// Environments: the global of the Environments addon, never set here.
	const bool Environments = false;

	// ############### Physgun/Gravgun picking up disabler @aVoN
	public static object? PhysgunPickup( Entity? p, Entity? e )
	{
		if ( IsValid( e ) && ( e!.GetNWBool( "GateSpawnerProtected", false ) || e.Untouchable ) && !DEBUG )
		{
			return false;
		}
		return null;
	}

	// ############### Disallow toolgun @aVoN
	public static object? CanTool( Entity? p, TraceRes t, string? m )
	{
		var e = t.Entity;
		if ( IsValid( e ) && ( e!.GateSpawnerProtected || e.Untouchable ) && !DEBUG )
		{
			m ??= "";
			var allow = hook.Call( "StarGate.Player.CanToolOnProtectedGate", p, e, m );
			if ( allow is true ) return null; // He can!
			if ( allow is false ) return false; // He cant!
			if ( m.Contains( "dev_link" ) || ( m.Contains( "link_tool" ) && Environments ) || ( m == "wire" || m == "wire_adv" || m == "wire_debugger" ) || ( m == "goauld_iris" || m == "stargate_iris" ) ) return null;
			return false;
		}
		return null;
	}

	//################# Sorry guys, this function must break all you other hooks, when he isn't allowed to spawn @aVoN
	public static object? PlayerCanSpawn( Entity? p )
	{
		if ( p != null && Lua.Truthy( p["DisableSpawning"] ) ) return false;
		return null;
	}

	//################# No suicide for you @aVoN
	public static object? PlayerCanSuicide( Entity p )
	{
		if ( Lua.Truthy( p["DisableSuicide"] ) ) return false;
		return null;
	}

	//################# No noclip for you @aVoN
	public static object? PlayerNoClip( Entity p )
	{
		if ( Lua.Truthy( p["DisableNoclip"] ) ) return false;
		return null;
	}

	//################# Protect a player before his own dexgun/staff blasts @aVoN
	public static object? PlayerShouldTakeDamage( Entity p, Entity? a )
	{
		if ( p == a )
		{
			var w = p.GetActiveWeapon();
			if ( !IsValid( w ) ) return null;
			var c = w!.GetClass();
			if ( c == "weapon_dexgun" || c == "weapon_staff" || c == "ori_staff_weapon" || c == "weapon_asura" ) return false;
		}
		return null;
	}

	//################# Fix for pickup disabled/disallowed swep.
	public static object? PlayerCanPickupWeapon( Entity? p, Entity? w )
	{
		if ( !IsValid( p ) || !IsValid( w ) ) return null;
		if ( Lua.Truthy( StarGateCfg.Get<object?>( "cap_disabled_swep", w!.GetClass(), false ) ) ) return false;
		if ( Lua.Truthy( StarGateCfg.Get<object?>( "swep_groups_only", w.GetClass(), false ) ) )
		{
			var tbl = StarGateCfg.TrimExplode( StarGateCfg.Get( "swep_groups_only", w.GetClass(), "" ), "," );
			var disallow = true;
			var exclude = false;
			if ( tbl.Contains( "exclude_mod" ) ) { exclude = true; disallow = false; }
			foreach ( var v in tbl )
			{
				if ( v == "add_shield" || v == "exclude_mod" ) continue;
				if ( p!.IsUserGroup( v ) )
				{
					disallow = exclude;
					break;
				}
			}
			if ( tbl.Length == 0 ) disallow = false;
			if ( disallow ) return false;
		}
		return null;
	}

	static bool CapIsFriend( Entity ply, Entity? owner )
	{
		if ( IsValid( owner ) )
		{
			var tbl = owner!.CPPIGetFriends();
			if ( tbl != null )
			{
				if ( tbl.Contains( ply ) ) return true;
			}
		}
		return false;
	}

	// disable usage C tool menu for gatespawner ents
	public static object? CanProperty( Entity? p, string t, Entity? e )
	{
		if ( IsValid( e ) && ( e!.GetNWBool( "GateSpawnerProtected", false ) || e.Untouchable ) && !DEBUG )
		{
			return false;
		}
		return null;
	}

	/// <summary>The file body at load. GAP: the engine layer raises PhysgunPickup, CanPlayerUnfreeze, GravGunPunt, GravGunPickupAllowed, CanTool, PlayerSpawn*, CanPlayerSuicide, PlayerNoClip, PlayerShouldTakeDamage, PlayerCanPickupWeapon and CanProperty through hook.Call.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		hook.Add( "PhysgunPickup", "StarGate.Hook.PhysgunPickup", a => PhysgunPickup( a[0] as Entity, a[1] as Entity ) );
		hook.Add( "CanPlayerUnfreeze", "StarGate.Hook.CanPlayerUnfreeze", a => PhysgunPickup( a[0] as Entity, a[1] as Entity ) );

		// if (SERVER) then
		hook.Add( "GravGunPunt", "StarGate.Hook.PhysgunPickup", a => PhysgunPickup( a[0] as Entity, a[1] as Entity ) );
		hook.Add( "GravGunPickupAllowed", "StarGate.Hook.PhysgunPickup", a => PhysgunPickup( a[0] as Entity, a[1] as Entity ) );

		hook.Add( "CanTool", "StarGate.Hook.CanTool", a => CanTool( a[0] as Entity, (TraceRes)a[1]!, a.Length > 2 ? a[2] as string : null ) );

		foreach ( var n in new[] { "PlayerSpawnProp", "PlayerSpawnEffect", "PlayerSpawnNPC", "PlayerSpawnVehicle", "PlayerSpawnObject", "PlayerSpawnSENT", "PlayerSpawnRagdoll" } )
			hook.Add( n, "StarGate.Hook.PlayerCanSpawn", a => PlayerCanSpawn( a.Length > 0 ? a[0] as Entity : null ) );

		hook.Add( "CanPlayerSuicide", "StarGate.Hook.PlayerCanSuicide", a => PlayerCanSuicide( (Entity)a[0]! ) );
		hook.Add( "PlayerNoClip", "StarGate.Hook.PlayerNoClip", a => PlayerNoClip( (Entity)a[0]! ) );
		hook.Add( "PlayerShouldTakeDamage", "StarGate.Hook.PlayerShouldTakeDamage", a => PlayerShouldTakeDamage( (Entity)a[0]!, a[1] as Entity ) );
		hook.Add( "PlayerCanPickupWeapon", "StarGate.Hook.PlayerCanPickupWeapon", a => PlayerCanPickupWeapon( a[0] as Entity, a[1] as Entity ) );

		if ( CPPI )
		{
			hook.Add( "StarGate.Player.CanModifyGate", "StarGate.CPPI.CanModify.Gate", a =>
			{
				if ( !( (Entity)a[1]! ).CPPICanTool( (Entity)a[0]!, "stargatemodify" ) ) return false;
				return null;
			} );

			hook.Add( "StarGate.Player.CanModify.Ring", "StarGate.CPPI.CanModify.Ring", a =>
			{
				if ( !( (Entity)a[1]! ).CPPICanTool( (Entity)a[0]!, "ringmodify" ) ) return false;
				return null;
			} );

			hook.Add( "StarGate.Player.CanModify.AtlantisTransporter", "StarGate.CPPI.CanModify.AtlantisTransporter", a =>
			{
				if ( !( (Entity)a[1]! ).CPPICanTool( (Entity)a[0]!, "atlantistransportermodify" ) ) return false;
				return null;
			} );

			hook.Add( "StarGate.AntiPrior.Noclip", "StarGate.CPPI.AntiPrior", a =>
			{
				var ent = (Entity)a[1]!;
				if ( ent["Immunity"] is double or int && System.Convert.ToDouble( ent["Immunity"] ) == 0 && CapIsFriend( (Entity)a[0]!, ent.Owner ) ) return false;
				return null;
			} );
			hook.Add( "StarGate.TollanDisabler.CanBlockWeapon", "StarGate.CPPI.TollanDisabler", a =>
			{
				var ent = (Entity)a[2]!;
				if ( CapIsFriend( (Entity)a[0]!, ent.Owner ) ) return false;
				return null;
			} );
		}
		// end

		hook.Add( "CanProperty", "StarGate.Hook.CanProperty", a => CanProperty( a[0] as Entity, (string)a[1]!, a[2] as Entity ) );
	}
}

public static class ProtectionExt
{
	/// <summary>Player:IsUserGroup(name) of the base gamemode: GetUserGroup() == name.</summary>
	public static bool IsUserGroup( this Entity ply, string name ) => ply.GetUserGroup() == name;

	/// <summary>ent:CPPICanTool(ply, tool): the prop protection of the host (<see cref="IGameWorld.CanTool"/>); true without a world or a player.</summary>
	public static bool CPPICanTool( this Entity ent, Entity ply, string tool )
		=> ent.World.Game == null || ply.Backing is not IGamePlayer p || ent.Backing == null || ent.World.Game.CanTool( p, ent.Backing, tool );
}
