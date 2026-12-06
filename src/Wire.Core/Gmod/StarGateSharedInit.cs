using System;
using System.Collections.Generic;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// lua/stargate/shared/init.lua: print_r, and the weapon.lua part (Copyright (C) 2012 Llapp, AlexALX): dropping the weapon in hand and the
// Atanik armband speed hook. Init / CheckModule / the wire sounds / ramps are in Libs.cs, ShimShield.cs and the Ramps files.
// ======================================================================================================================================

public static partial class StarGate
{
	// -- print_r function by aVoN - use it anywhere you want - Dumps data from all datatypes into console

	// ########## Recursive print @aVoN
	static void do_print_r( object? arg, string spaces, HashSet<object> passed )
	{
		if ( arg is System.Collections.IDictionary tbl )
		{
			// if(arg.r and arg.g and arg.b and arg.a and table.Count(arg) == 4) then Msg("Color(...)")
			if ( tbl.Contains( "r" ) && tbl.Contains( "g" ) && tbl.Contains( "b" ) && tbl.Contains( "a" ) && tbl.Count == 4 )
			{
				Msg( "Color(" + tbl["r"] + "," + tbl["g"] + "," + tbl["b"] + "," + tbl["a"] + ")\n" );
				return;
			}
			passed.Add( arg );
			Msg( "(table) " + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode( arg ).ToString( "x" ) + " { \n" );
			foreach ( System.Collections.DictionaryEntry kv in tbl )
			{
				if ( kv.Value == null || !passed.Contains( kv.Value ) )
				{
					Msg( "  " + spaces + "(" + LuaTypeName( kv.Key ) + ") " + kv.Key + " => " );
					do_print_r( kv.Value, spaces + "  ", passed );
				}
				else
				{
					Msg( "  " + spaces + "(" + LuaTypeName( kv.Key ) + ") " + kv.Key + " => [RECURSIVE TABLE: " + kv.Value + "]\n" );
				}
			}
			Msg( spaces + "}\n" );
		}
		else if ( arg is Delegate )
		{
			Msg( "(function) " + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode( arg ).ToString( "x" ) + "\n" );
		}
		else if ( arg is string s )
		{
			Msg( "(string) '" + s + "'\n" );
		}
		else if ( arg is Vec3 v )
		{
			Msg( "Vector(" + v.X + "," + v.Y + "," + v.Z + ")\n" );
		}
		else if ( arg is Ang a )
		{
			Msg( "Angle(" + a.P + "," + a.Y + "," + a.R + ")\n" );
		}
		else
		{
			Msg( "(" + LuaTypeName( arg ) + ") " + (arg == null ? "nil" : arg is bool b ? (b ? "true" : "false") : arg.ToString()) + "\n" );
		}
	}

	static string LuaTypeName( object? o ) => o switch { null => "nil", bool => "boolean", string => "string", Entity => "Entity", Delegate => "function", System.Collections.IDictionary => "table", _ when o.GetType().IsPrimitive => "number", _ => o.GetType().Name };

	// ########## print_r @aVoN
	public static void print_r( params object?[] arg )
	{
		// Single data input
		var passed = new HashSet<object>(); // Every table, which already got passed is stored in here, so we won't go into an infinite-loop
		if ( arg.Length == 1 )
		{
			do_print_r( arg[0], "", passed );
		}
		else
		{
			for ( var k = 0; k < arg.Length; k++ )
			{
				do_print_r( arg[k], "", passed );
			}
		}
	}

	// -- weapon.lua --

	// if (CLIENT) then local function DropBindPress( ply, bind, pressed ) ... end hook.Add("PlayerBindPress", "DropBindPress", DropBindPress) end
	public static object? DropBindPress( Entity ply, string bind, bool pressed )
	{
		if ( ply.Alive() && StarGate.VisualsMisc( "cl_stargate_dropweapon" ) )
		{
			if ( LuaPattern.Find( bind, "impulse 201" ) != null ) { RunConsoleCommand( "Drop_Weapon" ); return false; }
		}
		return null;
	}

	// damn man, this should be only server-side, or there is lags in mp.
	static void Drop( Entity ply, string cmd, string[] args )
	{
		if ( !StarGateCfg.Get<bool>( "cap_misc", "allow_drop_weapons", true ) ) return;
		var active = ply.GetActiveWeapon();
		if ( !IsValid( active ) || ply.IsTyping() || IsValid( ply["WireKeyboard"] as Entity ) || ply.InVehicle() ) return;
		var allow = hook.Call( "StarGate.Player.DropWeapon", null, ply, active );
		if ( allow is false ) return;
		var tr = ply.GetEyeTraceNoCursor();
		var cls = active!.GetClass();
		if ( cls == "sg_adrenaline" ) // don't know why, but it spawn ivnisible if use class
		{
			var ent = ents.Create( "sg_adrenaline_thrown" );
			ent.SetPos( tr.StartPos + ply.GetAimVector() - new Vec3( 0, 0, 15 ) );
			ent.SetAngles( new Ang( 0, ply.EyeAngles().Y, 0 ) );
			ent.Spawn();
			ent.Activate();
			ent.PhysicsInit( SOLID_VPHYSICS );
			ent.SetMoveType( MOVETYPE_VPHYSICS );
			ent.SetSolid( SOLID_VPHYSICS );
			var phys = ent.GetPhysicsObject();
			if ( phys != null && phys.IsValid() )
			{
				phys.Wake();
				phys.AddAngleVelocity( new Vec3( 100, 50, 100 ) );
				phys.SetVelocity( new Vec3( ply.GetAimVector().X * 250, ply.GetAimVector().Y * 250, 0 ) );
				ply.StripWeapon( cls );
			}
			else
			{
				ent.Remove();
				ply.DropWeapon( ply.GetActiveWeapon() );
			}
		}
		else
		{
			var ent = ents.Create( cls );
			ent.SetPos( tr.StartPos + ply.GetAimVector() - new Vec3( 0, 0, 5 ) );
			ent.SetAngles( new Ang( 0, ply.EyeAngles().Y, 0 ) );
			ent.Spawn();
			ent.Activate();
			ent.PhysicsInit( SOLID_VPHYSICS );
			ent.SetMoveType( MOVETYPE_VPHYSICS );
			ent.SetSolid( SOLID_VPHYSICS );
			ent["PhysFixEnt"] = true;
			var phys = ent.GetPhysicsObject();
			if ( phys != null && phys.IsValid() )
			{
				phys.Wake();
				phys.AddAngleVelocity( new Vec3( 100, 50, 100 ) );
				phys.SetVelocity( new Vec3( ply.GetAimVector().X * 250, ply.GetAimVector().Y * 250, 0 ) );
				ply.StripWeapon( cls );
				// this is fix for player touch
				var ent2 = ents.Create( cls );
				ent2.PhysWake();
				ent2.SetPos( tr.StartPos + ply.GetAimVector() - new Vec3( 0, 0, 5 ) );
				ent2.SetAngles( new Ang( 0, ply.EyeAngles().Y, 0 ) );
				ent2.Spawn();
				ent2.Activate();
				ent2.SetParent( ent );
				ent2.SetColor( Color( 0, 0, 0, 0 ) );
				ent2.SetRenderMode( RENDERMODE_TRANSALPHA );
				ent2["PhysFixEnt"] = true;
				ent["PhysFix"] = ent2;
				timer.Simple( 1.0, () => { if ( IsValid( ent ) ) ent["PhysFixEnt"] = false; } );
			}
			else
			{
				ent.Remove();
				ply.DropWeapon( ply.GetActiveWeapon() );
			}
		}
	}

	/// <summary>The SERVER block of the weapon.lua part: Drop_Weapon, the pickup fix and the Atanik armband speeds on a weapon switch.</summary>
	public static void RegisterSharedInitHooks()
	{
		concommand.Add( "Drop_Weapon", Drop );

		hook.Add( "PlayerCanPickupWeapon", "StarGate.PlayerCanPickupWeapon.PhysFix", a =>
		{
			var wep = (Entity)a[1]!;
			if ( wep["PhysFixEnt"] is true ) return false;
			if ( IsValid( wep["PhysFix"] as Entity ) ) ( (Entity)wep["PhysFix"]! ).Remove();
			return null;
		} );

		// Instead of loading every second, this can be like hook when player changed weapon
		// and this should be also server-side only or we have LAGS in mp.
		hook.Add( "PlayerSwitchWeapon", "StarGate.WeaponCheck.Changed", a =>
		{
			var ply = a[0] as Entity; var weapon1 = a[1] as Entity; var weapon2 = a[2] as Entity;
			if ( ply == null || !IsValid( ply ) || !ply.IsPlayer() || !IsValid( weapon1 ) || !IsValid( weapon2 ) ) return null;
			// if we changed to weapon atanik_armband
			if ( weapon2!.GetClass() == "atanik_armband" )
			{
				ply.SetRunSpeed( 1000 );
				ply.SetJumpPower( 500 );
				ply.SetArmor( 200 );
				ply["CAP_Atanik"] = true;
			}
			// if we changed from weapon atanik_armband to another
			else if ( weapon1!.GetClass() == "atanik_armband" )
			{
				ply.SetRunSpeed( 500 );
				ply.SetJumpPower( 200 );
				ply.SetArmor( 0 );
				ply["CAP_Atanik"] = null;
			}
			// PLEASE DO NOT EDIT! it works perfect in sp and mp! Don't touch code!
			return null;
		} );
	}
}

public sealed partial class GmodWorld
{
	/// <summary>Player:IsTyping(): the engine layer knows whether the chat box of the player is open; unset: false.</summary>
	public Func<Entity, bool>? PlayerIsTyping;
	/// <summary>Player:DropWeapon(weapon): the engine layer drops the weapon where the player stands (it owns the inventory); unset: nothing happens.</summary>
	public Action<Entity, Entity?>? PlayerDropWeapon;
}

public partial class Entity
{
	public bool IsTyping() => World.PlayerIsTyping?.Invoke( this ) ?? false;
	public void DropWeapon( Entity? weapon ) => World.PlayerDropWeapon?.Invoke( this, weapon );
}
