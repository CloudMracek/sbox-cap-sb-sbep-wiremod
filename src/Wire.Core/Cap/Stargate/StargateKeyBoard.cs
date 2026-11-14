using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

/*
	Stargate Lib for GarrysMod10
	Copyright (C); 2007  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/stargate/shared/keyboard.lua).
*/

/// <summary>
/// lua/stargate/shared/keyboard.lua: StarGate.KeyBoard. The table is also the base class of the keyboard schemes the client file makes
/// (setmetatable(t,{__index = self})), so the scheme fields (Name, __Keys, Active, Parent, Vehicle) live in this class too (stargate/client/keyboard.lua).
/// </summary>
public sealed partial class StarGateKeyBoard
{
	// StarGate.KeyBoard = StarGate.KeyBoard or {};
	// (the commented out "Key enumerations" block of the Lua file is dead code in the original: "Now not needed, because now you can use any key
	//  with autodetection @ AlexALX"; the client file builds StarGate.KeyBoard.Keys from input.GetKeyName instead)

	//######################################
	//############# KeyDown-Hooks
	//######################################

	// StarGate.KeyBoard.Pressed = StarGate.KeyBoard.Pressed or {}; -- Stores pressed Keys per player.
	// A recursive-metatable which creates a new "subtable" on StarGate.KeyBoard.Pressed, if it doesn't exist yet and so on.
	static readonly Dictionary<Entity, Dictionary<object, Dictionary<string, bool>>> pressed = new();

	/// <summary>StarGate.KeyBoard.Pressed[p][name]: the keys of the player, the subtables are made when they do not exist yet (the recursive __index).</summary>
	public static Dictionary<string, bool> Pressed( Entity p, object name )
	{
		lock ( pressed )
		{
			if ( !pressed.TryGetValue( p, out var byName ) ) pressed[p] = byName = new();
			if ( !byName.TryGetValue( name, out var keys ) ) byName[name] = keys = new();
			return keys;
		}
	}

	/// <summary>pairs(StarGate.KeyBoard.Pressed[p]): the names of the player.</summary>
	static List<object> PressedNames( Entity p )
	{
		lock ( pressed )
		{
			if ( !pressed.TryGetValue( p, out var byName ) ) pressed[p] = byName = new();
			return byName.Keys.ToList();
		}
	}

	//################### Calls hooks and sets keys pressed or unpressed @aVoN
	public void SetKeyPressed( Entity p, object name, string k )
	{
		if ( hook.Call( "StarGate.Player.KeyEvent", p, name, k, true ) is false ) return;
		if ( hook.Call( "StarGate.Player.KeyPressed", p, name, k ) is false ) return;
		Pressed( p, name )[k] = true;
		if ( GmodWorld.Current.IsClient ) // if CLIENT then
		{
			Gmod.RunConsoleCommand( "_StarGate.KeyPressed", name.ToString()!, k );
		}
	}

	public void SetKeyReleased( Entity p, object name, string k )
	{
		if ( hook.Call( "StarGate.Player.KeyEvent", p, name, k, false ) is false ) return;
		if ( hook.Call( "StarGate.Player.KeyReleased", p, name, k ) is false ) return;
		Pressed( p, name ).Remove( k );
		if ( GmodWorld.Current.IsClient ) // if CLIENT then
		{
			Gmod.RunConsoleCommand( "_StarGate.KeyReleased", name.ToString()!, k );
		}
	}

	public static void ResetKeys( Entity? p, object? name )
	{
		if ( p == null || name == null ) return;
		foreach ( var key in Pressed( p, name ).Keys.ToList() )
		{
			Pressed( p, name ).Remove( key );
		}
	}

	// fix by AlexALX
	static void playerDies( Entity p )
	{
		foreach ( var name in PressedNames( p ) )
		{
			foreach ( var key in Pressed( p, name ).Keys.ToList() )
			{
				Pressed( p, name ).Remove( key );
			}
		}
	}

	/// <summary>
	/// The file level of keyboard.lua of a world: the concommands (SERVER), the PlayerDeath hooks. The meta.KeyDown overwrite is Entity.KeyDown(name, key)
	/// of ShimKeyBoard.cs (the "Backup old" meta.__KeyDown is the engine's KeyDown(int)).
	/// </summary>
	public static void Register()
	{
		// if SERVER then
		concommand.Add( "_StarGate.KeyPressed", ( p, _, args ) =>
		{
			StarGate.KeyBoard.SetKeyPressed( p, args[0], args[1] ); // args[1], args[2] of the Lua (1 based)
		} );

		concommand.Add( "_StarGate.KeyReleased", ( p, _, args ) =>
		{
			StarGate.KeyBoard.SetKeyReleased( p, args[0], args[1] );
		} );
		// end

		hook.Add( "PlayerDeath", "StarGate.KeyBoard.Death", a => { playerDies( (Entity)a[0]! ); return null; } );
		hook.Add( "PlayerSilentDeath", "StarGate.KeyBoard.Death", a => { playerDies( (Entity)a[0]! ); return null; } );
	}
}

public static partial class StarGate
{
	/// <summary>StarGate.KeyBoard.</summary>
	public static readonly StarGateKeyBoard KeyBoard = new();
}
