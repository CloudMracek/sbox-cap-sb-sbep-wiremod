using System.Collections.Generic;
using G = Wire.Gates.G;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/damage.lua: the damage type (a CTakeDamageInfo, <see cref="GameDamage"/>), the DMG_* constants, takeDamage /
/// blastDamage, and the entityDamage event. The PostEntityTakeDamage hook is the public static entry point.
/// </summary>
public static class DamageLib
{
	/// <summary>wire_expression2_damage_enabled (FCVAR_ARCHIVE, default 0).</summary>
	public static bool Enabled = false;
	/// <summary>wire_expression2_damage_maxradius (default 2000).</summary>
	public static int MaxRadius = 2000;

	/// <summary>hook "PostEntityTakeDamage"(victim, dmg): the "entityDamage" event.</summary>
	public static void PostEntityTakeDamage( WireWorld w, IGameEntity victim, GameDamage dmg )
		=> TriggerEvent( w, "entityDamage", new object?[] { victim, dmg } );

	static readonly (string, double)[] Constants =
	{
		("DMG_GENERIC", 0), ("DMG_CRUSH", 1), ("DMG_BULLET", 2), ("DMG_SLASH", 4), ("DMG_BURN", 8), ("DMG_VEHICLE", 16),
		("DMG_FALL", 32), ("DMG_BLAST", 64), ("DMG_CLUB", 128), ("DMG_SHOCK", 256), ("DMG_SONIC", 512),
		("DMG_ENERGYBEAM", 1024), ("DMG_PREVENT_PHYSICS_FORCE", 2048), ("DMG_NEVERGIB", 4096), ("DMG_ALWAYSGIB", 8192),
		("DMG_DROWN", 16384), ("DMG_PARALYZE", 32768), ("DMG_NERVEGAS", 65536), ("DMG_POISON", 131072),
		("DMG_RADIATION", 262144), ("DMG_DROWNRECOVER", 524288), ("DMG_ACID", 1048576), ("DMG_SLOWBURN", 2097152),
		("DMG_REMOVENORAGDOLL", 4194304), ("DMG_PHYSGUN", 8388608), ("DMG_PLASMA", 16777216), ("DMG_AIRBOAT", 33554432),
		("DMG_DISSOLVE", 67108864), ("DMG_BLAST_SURFACE", 134217728), ("DMG_DIRECT", 268435456),
		("DMG_BUCKSHOT", 536870912), ("DMG_SNIPER", 1073741824), ("DMG_MISSILEDEFENSE", 2147483648),
	};

	const string Disabled = "Dealing damage is disabled via wire_expression2_damage_enabled";

	static GameDamage D( object? v ) => (GameDamage)v!;

	/// <summary>The checks of takeDamage after the arguments' own: damageable, and a player must be a friend or toolable.</summary>
	static bool CanHurt( E2Context s, IGameEntity target )
	{
		if ( s.Player is not IGamePlayer ply || !Game( s ).CanDamage( ply, target ) ) { s.Throw<object?>( "You cannot damage this entity!", null ); return false; }
		if ( target.IsPlayer() && !IsFriend( s.Player, target ) && !Game( s ).CanTool( ply, target, "wire_expression2" ) )
		{
			s.Throw<object?>( "You cannot damage this player!", null );
			return false;
		}
		return true;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "damage", true );
		r.RegisterType( "damage", "xdm", () => null, typeCheck: v => v is not GameDamage );
		foreach ( var (name, value) in Constants ) r.RegisterConstant( name, value );

		r.SetCost( 1 );
		r.Def( "number operator_is(damage dmg)", ( s, a, t ) => a[0] != null ? 1.0 : 0.0 );
		r.Def( "number damage:getDamageType()", ( s, a, t ) => (double)D( a[0] ).DamageType, "[nodiscard]" );
		r.Def( "number damage:isType(number type)", ( s, a, t ) => D( a[0] ).IsDamageType( (long)(double)a[1]! ) ? 1.0 : 0.0, "[nodiscard]" );
		r.Def( "number damage:getAmount()", ( s, a, t ) => D( a[0] ).Damage, "[nodiscard]" );
		r.Def( "number damage:getMaxAmount()", ( s, a, t ) => D( a[0] ).MaxDamage, "[nodiscard]" );
		r.Def( "vector damage:getPosition()", ( s, a, t ) => D( a[0] ).Position, "[nodiscard]" );
		r.Def( "vector damage:getForce()", ( s, a, t ) => D( a[0] ).Force, "[nodiscard]" );
		r.Def( "entity damage:getInflictor()", ( s, a, t ) => Ref( s, D( a[0] ).Inflictor ), "[nodiscard]" );
		r.Def( "entity damage:getAttacker()", ( s, a, t ) => Ref( s, D( a[0] ).Attacker ), "[nodiscard]" );
		r.Def( "entity damage:getWeapon()", ( s, a, t ) => Ref( s, D( a[0] ).Weapon ), "[nodiscard]" );
		r.Def( "number damage:getAmmoType()", ( s, a, t ) => (double)D( a[0] ).AmmoType, "[nodiscard]" );

		r.SetCost( 20 );

		r.Def( "void entity:takeDamage(number amount)", ( s, a, t ) =>
		{
			if ( !Enabled ) return s.Throw<object?>( Disabled, null );
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !CanHurt( s, e! ) ) return null;
			e!.TakeDamage( (double)a[1]!, s.Player as IGameEntity, s.Entity?.GameEntity );
			return null;
		} );

		r.Def( "void entity:takeDamage(number amount, entity attacker)", ( s, a, t ) =>
		{
			if ( !Enabled ) return s.Throw<object?>( Disabled, null );
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			var attacker = Resolve( a[2] );
			if ( !Valid( attacker ) ) return s.Throw<object?>( "Invalid attacker entity!", null );
			if ( !IsOwner( s, attacker ) ) return s.Throw<object?>( "You do not own the attacker entity!", null );
			if ( !CanHurt( s, e! ) ) return null;
			e!.TakeDamage( (double)a[1]!, attacker, s.Entity?.GameEntity );
			return null;
		} );

		r.Def( "void entity:takeDamage(number amount, entity attacker, entity inflictor)", ( s, a, t ) =>
		{
			if ( !Enabled ) return s.Throw<object?>( Disabled, null );
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			var attacker = Resolve( a[2] );
			if ( !Valid( attacker ) ) return s.Throw<object?>( "Invalid attacker entity!", null );
			if ( !IsOwner( s, attacker ) ) return s.Throw<object?>( "You do not own the attacker entity!", null );
			var inflictor = Resolve( a[3] );
			if ( !Valid( inflictor ) ) return s.Throw<object?>( "Invalid inflictor entity!", null );
			if ( !IsOwner( s, inflictor ) ) return s.Throw<object?>( "You do not own the inflictor entity!", null );
			if ( !CanHurt( s, e! ) ) return null;
			e!.TakeDamage( (double)a[1]!, attacker, inflictor );
			return null;
		} );

		r.SetCost( 10 );

		r.Def( "void blastDamage(vector origin, number radius, number damage)", ( s, a, t ) =>
		{
			if ( !Enabled ) return s.Throw<object?>( Disabled, null );
			double radius = G.Clamp( (double)a[1]!, 0, MaxRadius );
			Game( s ).BlastDamage( s.Entity?.GameEntity, s.Player as IGamePlayer, (Vec3)a[0]!, radius, (double)a[2]! );
			return null;
		} );

		r.RegisterEvent( "entityDamage", new[] { ("Victim", "e"), ("Damage", "xdm") } );
	}
}
