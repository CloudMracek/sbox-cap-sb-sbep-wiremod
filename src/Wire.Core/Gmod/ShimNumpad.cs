using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// lua/includes/modules/numpad.lua of GMod (github.com/Facepunch/garrysmod, not under sources/): the functions the translated wire entities call.
// The impulse tables (keys_in / keys_out) are the world's Wire.Entities.WireNumpad, which the engine layer presses (sbox/Code/WireNumpad.cs, the
// numpad console command) and the not yet translated devices register on, so there is one numpad per world. The Save/Restore saverestore hooks
// are not translated (no save games). GAPs: the `all` impulses of an invalid player (index 0) fire only for an invalid presser; the engine
// layer's press does not go through Activate's keystate check (its console command fires on the edges only).

public static partial class numpad
{
	static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Func<Entity?, object?[], object?>> functions = new();
	[ThreadStatic] static bool button_fired;

	public static bool FromButton()
	{
		return button_fired == true;
	}

	/// <summary>Returns a unique index based on a player.</summary>
	static object GetPlayerIndex( Entity? ply )
	{
		if ( !Gmod.IsValid( ply ) ) return 0.0;

		return ((IGamePlayer)ply!.Backing!).SteamID64();
	}

	static Wire.Entities.WireNumpad Keys => GmodWorld.Current.Wire.Numpad;

	/// <summary>Console Command</summary>
	public static void Activate( Entity? pl, double num, bool bIsButton = false )
	{
		var key = (int)math.Clamp( num, 0, 256 );

		// Hack. Kinda. Don't call it again until the key has been lifted.
		// When holding down 9 or 3 on the numpad it will repeat. Ignore that.
		if ( Gmod.IsValid( pl ) )
		{
			var keystate = pl!["keystate"] as HashSet<int> ?? new HashSet<int>();
			pl["keystate"] = keystate;
			if ( keystate.Contains( key ) ) return;
			keystate.Add( key );
		}

		button_fired = bIsButton;

		Keys.Press( pl?.Backing, key ); // FireImpulse( keys_in[ key ], pl, nil ) and the `all` ones

		button_fired = false;
	}

	/// <summary>Console Command</summary>
	public static void Deactivate( Entity? pl, double num, bool bIsButton = false )
	{
		var key = (int)math.Clamp( num, 0, 256 );

		if ( Gmod.IsValid( pl ) )
		{
			var keystate = pl!["keystate"] as HashSet<int> ?? new HashSet<int>();
			pl["keystate"] = keystate;
			keystate.Remove( key );
		}

		button_fired = bIsButton;

		Keys.Release( pl?.Backing, key ); // FireImpulse( keys_out[ key ], pl, nil ) and the `all` ones

		button_fired = false;
	}

	/// <summary>The impulse { name, arg } of AddImpulse: FireImpulse calls functions[name]( pl, unpack( arg ) ) and removes it when that returns false.</summary>
	static int AddImpulse( Entity? ply, int key, bool down, string name, object?[] args )
	{
		var arg = new List<object?>( args );
		arg.Add( GetPlayerIndex( ply ) ); // table.insert( impulse.arg, GetPlayerIndex( ply ) )
		var a = arg.ToArray();

		int id = 0;
		bool Fire()
		{
			if ( !functions.TryGetValue( name, out var func ) ) throw new InvalidOperationException( "attempt to call a nil value (numpad function '" + name + "')" );
			var retval = func( ply, a );

			// Remove hook
			if ( retval is false )
			{
				Keys.Remove( id );
			}
			return true;
		}
		id = down ? Keys.OnDown( ply?.Backing, key, Fire ) : Keys.OnUp( ply?.Backing, key, Fire );
		return id;
	}

	/// <summary>Adds a function to call when ply presses key</summary>
	public static int? OnDown( Entity? ply, double key, string name, params object?[] args )
	{
		if ( double.IsNaN( key ) ) { Gmod.ErrorNoHalt( "bad argument #2 to 'numpad.OnDown' (number expected, got number)\n" ); return null; }
		if ( key == 0 ) return null; // KEY_NONE

		return AddImpulse( ply, (int)key, true, name, args );
	}

	/// <summary>Adds a function to call when ply releases key</summary>
	public static int? OnUp( Entity? ply, double key, string name, params object?[] args )
	{
		if ( double.IsNaN( key ) ) { Gmod.ErrorNoHalt( "bad argument #2 to 'numpad.OnUp' (number expected, got number)\n" ); return null; }
		if ( key == 0 ) return null; // KEY_NONE

		return AddImpulse( ply, (int)key, false, name, args );
	}

	/// <summary>Removes key (by unique index)</summary>
	public static void Remove( int? idx )
	{
		if ( idx == null ) return;

		Keys.Remove( idx.Value ); // RemoveFromKeyTable( keys_out, idx ) and keys_in
	}

	/// <summary>Register a function: func( pl, ... ) gets the arguments OnDown / OnUp were given, then the player index.</summary>
	public static void Register( string name, Func<Entity?, object?[], object?> func )
	{
		functions[name] = func;
	}
}
