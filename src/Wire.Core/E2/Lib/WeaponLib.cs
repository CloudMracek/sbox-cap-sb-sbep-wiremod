using System.Collections.Generic;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/weapon.lua: player and NPC weapons, clips and ammo, giving / selecting / stripping weapons, and the
/// weaponPickup / weaponSwitched events. The GMod hooks WeaponEquip and PlayerSwitchWeapon are the public static
/// entry points below, which the engine layer calls where it has the signal.
/// </summary>
public static class WeaponLib
{
	// The server convars (FCVAR_ARCHIVE, default 0).

	/// <summary>wire_expression2_weapon_ammo_set_enable: setClip1/2, setAmmo, removeAmmo, removeAllAmmo.</summary>
	public static bool AmmoSetEnable = false;
	/// <summary>wire_expression2_weapon_ammo_give_enable: giveAmmo.</summary>
	public static bool AmmoGiveEnable = false;
	/// <summary>wire_expression2_weapon_give_enable: giveWeapon.</summary>
	public static bool GiveEnable = false;
	/// <summary>wire_expression2_weapon_strip_enable: stripWeapon / stripWeapons.</summary>
	public static bool StripEnable = false;

	// ---- engine hooks ----

	/// <summary>hook "WeaponEquip"(weapon, owner): the "weaponPickup" event.</summary>
	public static void WeaponEquip( WireWorld w, IGameEntity weapon, IGameEntity? owner )
		=> TriggerEvent( w, "weaponPickup", new object?[] { weapon, owner } );

	/// <summary>hook "PlayerSwitchWeapon"(player, oldWeapon, newWeapon): the "weaponSwitched" event (NULL for no weapon).</summary>
	public static void PlayerSwitchWeapon( WireWorld w, IGamePlayer player, IGameEntity? oldWeapon, IGameEntity? newWeapon )
		=> TriggerEvent( w, "weaponSwitched", new object?[] { player, oldWeapon, newWeapon } );

	// ---- e2functions ----

	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;
	static double B( bool b ) => b ? 1.0 : 0.0;
	static int I( object? v ) => Lua.ToInt( (double)v! );

	const string Invalid = "Invalid entity!", NotPlayer = "Expected a Player but got Entity",
		NotWeapon = "Expected a Weapon but got Entity", CannotPlayer = "You cannot target this player";

	/// <summary>
	/// isFriend(self.player, this) or WireLib.CanTool(self.player, this, "wire_expression2"). The engine's CanTool
	/// takes a player, so a chip without one is only its own friend (GMod would run the hook with a nil player).
	/// </summary>
	static bool CanTarget( E2Context s, IGameEntity e )
		=> IsFriend( s.Player, e ) || (Player( s ) is { } p && Game( s ).CanTool( p, e, "wire_expression2" ));

	static IGamePlayer Pl( IGameEntity e ) => (IGamePlayer)e;

	/// <summary>The checks the player-modifying functions share; false once one has thrown.</summary>
	static bool CheckPlayer( E2Context s, object? v, object? def, out IGamePlayer ply )
	{
		ply = null!;
		var e = Resolve( v );
		if ( !Valid( e ) ) { s.Throw( Invalid, def ); return false; }
		if ( !e!.IsPlayer() ) { s.Throw( NotPlayer, def ); return false; }
		if ( !CanTarget( s, e ) ) { s.Throw( CannotPlayer, def ); return false; }
		ply = Pl( e );
		return true;
	}

	static bool CheckAmmoType( E2Context s, string type, object? def )
	{
		foreach ( var t in Game( s ).GetAmmoTypes() ) if ( t == type ) return true;
		s.Throw( "Invalid ammo type: '" + type + "'", def );
		return false;
	}

	static bool CheckClass( E2Context s, string classname, object? def )
	{
		if ( Game( s ).ListHasEntry( "Weapon", classname ) ) return true;
		s.Throw( "Invalid weapon class '" + classname + "'", def );
		return false;
	}

	/// <summary>checkGive(self, target, classname).</summary>
	static bool CheckGive( E2Context s, object? target, string classname, out IGamePlayer ply )
	{
		ply = null!;
		if ( !GiveEnable ) { s.Throw( "The server has disabled giving weapons", false ); return false; }
		if ( !CheckPlayer( s, target, false, out ply ) ) return false;
		if ( !CheckClass( s, classname, false ) ) return false;
		if ( !Game( s ).PlayerGiveSWEP( ply, classname ) ) { s.Throw( "The server blocked the weapon from being given", false ); return false; }
		return true;
	}

	static object? SetClip( E2Context s, object?[] a, bool primary )
	{
		if ( !AmmoSetEnable ) return s.Throw( "The server has disabled setting ammo", 0.0 );
		var e = Resolve( a[0] );
		if ( !Valid( e ) ) return s.Throw( Invalid, 0.0 );
		if ( !e!.IsWeapon() ) return s.Throw( NotWeapon, 0.0 );
		if ( !CanTarget( s, e ) ) return s.Throw( "You cannot target this weapon", 0.0 );
		if ( primary ) e.SetClip1( I( a[1] ) ); else e.SetClip2( I( a[1] ) );
		return null; // `return this:SetClip1(amount)`: SetClip1 returns nothing
	}

	static object? GiveAmmo( E2Context s, object?[] a, bool hidePopUp )
	{
		if ( !AmmoGiveEnable ) return s.Throw( "The server has disabled giving ammo", 0.0 );
		if ( !CheckPlayer( s, a[0], 0.0, out var ply ) ) return 0.0;
		var type = S( a[2] );
		if ( !CheckAmmoType( s, type, -1.0 ) ) return -1.0;
		return (double)ply.GiveAmmo( I( a[1] ), type, hidePopUp );
	}

	public static void Register( E2Registry r )
	{
		r.SetCost( 2 ); // temporary

		r.Def( "entity entity:weapon()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( Invalid, WireEntityRef.Null );
			if ( !e!.IsPlayer() && !e.IsNPC() ) return s.Throw( "Expected a Player or NPC but got Entity", WireEntityRef.Null );
			return Ref( s, e.GetActiveWeapon() );
		}, "[nodiscard]" );

		r.Def( "entity entity:weapon(string weaponclassname)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( Invalid, WireEntityRef.Null );
			if ( !e!.IsPlayer() && !e.IsNPC() ) return s.Throw( "Expected a Player or NPC but got Entity", WireEntityRef.Null );
			return Ref( s, e.GetWeapon( S( a[1] ) ) );
		}, "[nodiscard]" );

		r.Def( "number entity:hasWeapon(string classname)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( Invalid, 0.0 );
			if ( !e!.IsPlayer() ) return s.Throw( NotPlayer, 0.0 );
			return B( Pl( e ).HasWeapon( S( a[1] ) ) );
		}, "[nodiscard]" );

		r.Def( "array entity:weapons()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			var ret = new List<object?>();
			if ( !Valid( e ) || !e!.IsPlayer() ) return ret;
			foreach ( var wep in Pl( e ).GetWeapons() ) ret.Add( Ref( s, wep ) );
			return ret;
		}, "[nodiscard]" );

		r.Def( "string entity:primaryAmmoType()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsWeapon() ) return "";
			return e.GetPrimaryAmmoType() ?? "";
		}, "[nodiscard]" );

		r.Def( "string entity:secondaryAmmoType()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsWeapon() ) return "";
			return e.GetSecondaryAmmoType() ?? "";
		}, "[nodiscard]" );

		r.Def( "number entity:ammoCount(string ammo_type)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsPlayer() ) return 0.0;
			return Pl( e ).GetAmmoCount( S( a[1] ) );
		}, "[nodiscard]" );

		r.Def( "number entity:clip1()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsWeapon() ) return 0.0;
			return (double)e.Clip1();
		}, "[nodiscard]" );

		r.Def( "number entity:clip1Size()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( Invalid, 0.0 );
			if ( !e!.IsWeapon() ) return s.Throw( NotWeapon, 0.0 );
			return (double)e.GetMaxClip1();
		}, "[nodiscard]" );

		r.Def( "number entity:setClip1(amount)", ( s, a, t ) => SetClip( s, a, true ) );

		r.Def( "number entity:clip2()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsWeapon() ) return 0.0;
			return (double)e.Clip2();
		}, "[nodiscard]" );

		r.Def( "number entity:clip2Size()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( Invalid, 0.0 );
			if ( !e!.IsWeapon() ) return s.Throw( NotWeapon, 0.0 );
			return (double)e.GetMaxClip2();
		}, "[nodiscard]" );

		r.Def( "number entity:setClip2(amount)", ( s, a, t ) => SetClip( s, a, false ) );

		r.Def( "string entity:tool()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsPlayer() ) return "";
			var weapon = e.GetActiveWeapon();
			if ( !Valid( weapon ) ) return "";
			if ( weapon!.ClassName != "gmod_tool" ) return "";
			return weapon.GetToolMode() ?? "";
		}, "[nodiscard]" );

		r.Def( "entity entity:giveWeapon(string classname)", ( s, a, t ) =>
		{
			var classname = S( a[1] );
			if ( !CheckGive( s, a[0], classname, out var ply ) ) return WireEntityRef.Null;
			return Ref( s, ply.Give( classname, false ) );
		} );

		r.Def( "entity entity:giveWeapon(string classname, noAmmo)", ( s, a, t ) =>
		{
			var classname = S( a[1] );
			if ( !CheckGive( s, a[0], classname, out var ply ) ) return WireEntityRef.Null;
			return Ref( s, ply.Give( classname, N( a[2] ) != 0 ) );
		} );

		r.Def( "void entity:selectWeapon(string classname)", ( s, a, t ) =>
		{
			var classname = S( a[1] );
			if ( !CheckPlayer( s, a[0], null, out var ply ) ) return null;
			if ( !CheckClass( s, classname, null ) ) return null;
			ply.SelectWeapon( classname );
			return null;
		} );

		r.Def( "number entity:giveAmmo(amount, string type)", ( s, a, t ) => GiveAmmo( s, a, false ) );
		r.Def( "number entity:giveAmmo(amount, string type, hidePopUp)", ( s, a, t ) => GiveAmmo( s, a, N( a[3] ) != 0 ) );

		r.Def( "void entity:setAmmo(ammoCount, string type)", ( s, a, t ) =>
		{
			if ( !AmmoSetEnable ) return s.Throw( "The server has disabled setting ammo", 0.0 );
			if ( !CheckPlayer( s, a[0], null, out var ply ) ) return null;
			var type = S( a[2] );
			if ( !CheckAmmoType( s, type, null ) ) return null;
			ply.SetAmmo( I( a[1] ), type );
			return null;
		} );

		r.Def( "void entity:removeAmmo(ammoCount, string type)", ( s, a, t ) =>
		{
			if ( !AmmoSetEnable ) return s.Throw<object?>( "The server has disabled setting ammo", null );
			if ( !CheckPlayer( s, a[0], null, out var ply ) ) return null;
			var type = S( a[2] );
			if ( !CheckAmmoType( s, type, null ) ) return null;
			ply.RemoveAmmo( I( a[1] ), type );
			return null;
		} );

		r.Def( "void entity:removeAllAmmo()", ( s, a, t ) =>
		{
			if ( !AmmoSetEnable ) return s.Throw<object?>( "The server has disabled setting ammo", null );
			if ( !CheckPlayer( s, a[0], null, out var ply ) ) return null;
			ply.RemoveAllAmmo();
			return null;
		} );

		r.Def( "void entity:stripWeapon(string classname)", ( s, a, t ) =>
		{
			if ( !StripEnable ) return s.Throw<object?>( "The server has disabled stripping weapons", null );
			var classname = S( a[1] );
			if ( !CheckPlayer( s, a[0], null, out var ply ) ) return null;
			if ( !CheckClass( s, classname, null ) ) return null;
			ply.StripWeapon( classname );
			return null;
		} );

		r.Def( "void entity:stripWeapons()", ( s, a, t ) =>
		{
			if ( !StripEnable ) return s.Throw<object?>( "The server has disabled stripping weapons", null );
			if ( !CheckPlayer( s, a[0], null, out var ply ) ) return null;
			ply.StripWeapons();
			return null;
		} );

		r.RegisterEvent( "weaponPickup", new[] { ("Weapon", "e"), ("Owner", "e") } );
		r.RegisterEvent( "weaponSwitched", new[] { ("Player", "e"), ("OldWeapon", "e"), ("NewWeapon", "e") } );
	}
}
