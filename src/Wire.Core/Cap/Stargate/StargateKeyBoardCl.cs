using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

/*
	Stargate Lib for GarrysMod10
	Copyright (C); 2007  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/stargate/client/keyboard.lua).
*/

/// <summary>lua/stargate/client/keyboard.lua: the keyboard schemes and the key events the client fires at the server.</summary>
public sealed partial class StarGateKeyBoard
{
	// The tables below are globals of the client's Lua state. Every GmodWorld is one Lua state, so they live in the world (Wire.Globals), not in
	// process wide statics: two worlds that load the file at once (parallel tests, a listen server's client and server) wrote one Dictionary
	// from two threads and corrupted it.
	sealed class KeyBoardGlobals
	{
		public readonly Dictionary<string, StarGateKeyBoard> Schemes = new();
		public readonly Dictionary<string, bool> MouseWheel = new();
		public readonly Dictionary<string, int> Keys = new();
		public readonly Dictionary<string, string> BINDS = new();
	}
	static KeyBoardGlobals G
	{
		get
		{
			var g = GmodWorld.Current.Wire.Globals;
			if ( !g.TryGetValue( "StarGate.KeyBoard", out var t ) ) g["StarGate.KeyBoard"] = t = new KeyBoardGlobals();
			return (KeyBoardGlobals)t;
		}
	}

	// Saves all Schemes.
	// StarGate.KeyBoard.Schemes = StarGate.KeyBoard.Schemes or {};
	public static Dictionary<string, StarGateKeyBoard> Schemes => G.Schemes;
	// StarGate.KeyBoard.MouseWheel = {}; -- Used in the PlayerBindPress hook
	public static Dictionary<string, bool> MouseWheel => G.MouseWheel;
	// StarGate.KeyBoard.Keys = {}
	public static Dictionary<string, int> Keys => G.Keys;
	// Load the player's config file, so we won't block the wrong binds, if their key isn't down in PlayerBindPress
	public static Dictionary<string, string> BINDS => G.BINDS;

	// the scheme fields (setmetatable(t,{__index = self}) of New / CreateInstance)
	public string Name = "";
	public Dictionary<int, string> __Keys = new();
	public bool Active;
	public StarGateKeyBoard? Parent;
	public object? Vehicle;
	public object? __ActiveVehicle;

	/// <summary>The file level of client/keyboard.lua (the client world's).</summary>
	public static void LoadClient()
	{
		// automatic keys, i'm not sure how much keys can be, on my side it was 170.
		// i must done this because there is no function "input.GetKeyFromName".
		for ( var k = 1; k <= 300; k++ )
		{
			var name = input.GetKeyName( k );
			if ( !string.IsNullOrEmpty( name ) )
			{
				Keys[name.ToUpperInvariant()] = k;
			}
		}

		//######################################
		//############# Keyboard Layout object
		//######################################

		var CFG = (gmfile.Read( "cfg/config.cfg", "GAME" ) ?? "").Split( '\n' );
		foreach ( var v in CFG )
		{
			if ( Regex.IsMatch( v, @"bind\s" ) )
			{
				var var_ = Regex.Replace( v.Replace( "bind", "" ).Trim(), @"[\s]+", " " ).Split( "\" \"" );
				if ( var_.Length < 2 ) continue; // GAP: the Lua would error on var[2] == nil and stop loading the file
				BINDS[var_[1].Replace( "\"", "" ).Trim().ToLowerInvariant()] = var_[0].Replace( "\"", "" ).ToLowerInvariant();
			}
		}

		if ( !gmfile.IsDir( "stargate/keyboard", "DATA" ) )
		{
			gmfile.CreateDir( "stargate/keyboard" );
		}

		hook.Add( "Think", "StarGate.KeyBoard.Think", _ => { Think( null ); return null; } );
		hook.Add( "PlayerBindPress", "StarGate.KeyBoard.PlayerBindPress", a => PlayerBindPress( (Entity)a[0]!, (string)a[1]! ) ? true : null );
	}

	//################### Creates one new KeyBoard Scheme @aVoN
	public StarGateKeyBoard New( string name )
	{
		if ( Schemes.TryGetValue( name, out var existing ) ) return existing; // It already exists. Return this instead
		var t = new StarGateKeyBoard();
		t.Name = name;
		Schemes[name] = t;
		t.__Keys = new();
		foreach ( var kv in util.KeyValuesToTable( gmfile.Read( "stargate/keyboard/" + name.ToLowerInvariant() + ".txt", "DATA" ) ?? "" ) ) // Load keysettings
		{
			t.__Keys[(int)Gmod.tonumber( kv.Key )!.Value] = (string)kv.Value!;
		}
		t.Active = false; // Default is deactivated
		return t;
	}

	//################### Retrieves any keyboardlayout by name, so you can set new keys on it, if necessary. @aVoN
	// If that layout does not exist, it will be created
	public StarGateKeyBoard Get( string name )
	{
		return Schemes.TryGetValue( name, out var s ) ? s : New( name );
	}

	//################### This creates a new instance of the keyboard layout, bound to given vehicle @aVoN
	/*
	Note: A keyboard-layout can be of course turned on/off and used "as is". But if you have SEVERAL vehicles
	(e.g. in multiplayer, another player spawns a vehicle too), you should create a new instance, bound to every vehicle it uses
	(create a new in ENT:Initialize() by calling this function on an existing KeyBoard layout)
	This avoids issues, where one vehicle by another player turns off the keyboard layout of your vehicle.
	BUT: On a new instance, you can ONLY use instance:SetActive() and instance:GetActive() on. Nothing else! Any tries to bind a new key here will FAIL
	*/
	public StarGateKeyBoard CreateInstance( object? vehicle )
	{
		var t = new StarGateKeyBoard();
		t.Parent = this;
		t.Vehicle = vehicle;
		// setmetatable(t,{__index = self}): the keys and the name of the layout the instance is made of
		t.Name = Name;
		t.__Keys = __Keys;
		// Create an "autodisable" hook, if the given "vehicle" is an entity
		if ( vehicle is Entity v && Gmod.IsValid( v ) )
		{
			// vehicle.__OnRemove = vehicle.OnRemove; vehicle.OnRemove = function(self) self.__OnRemove(self); t:SetActive(false) end
			// (GAP: the OnRemove of a class is its method; the world's OnRemoved event fires after it, the same order)
			Action<Entity>? h = null;
			h = e =>
			{
				if ( e != v ) return;
				GmodWorld.Current.OnRemoved -= h;
				t.SetActive( false ); // Set out instance to disabled
			};
			GmodWorld.Current.OnRemoved += h;
		}
		return t;
	}

	//################### SetActive @aVoN
	public void SetActive( bool b )
	{
		if ( Parent != null )
		{
			Parent.__ActiveVehicle ??= Vehicle; // First comes, first gets
			if ( Equals( Parent.__ActiveVehicle, Vehicle ) )
			{
				Parent.Active = b;
				if ( !b ) Parent.__ActiveVehicle = null;
			}
		}
		else
		{
			Active = b;
		}
	}

	//################### GetActive @aVoN
	public bool GetActive()
	{
		return Active;
	}

	//################### Creates one new KeyBoard Scheme.  @aVoN
	// name is that key's name. Like FWD for forward. Keep this as short as possible! key is the NAME of that key. E.g. KP_INS
	public void SetKey( string name, int key )
	{
		foreach ( var k in __Keys.Keys.ToList() )
		{
			if ( __Keys[k] == name ) __Keys.Remove( k ); // Forbid double binds
		}
		__Keys[key] = name;
		gmfile.Write( "stargate/keyboard/" + Name.ToLowerInvariant() + ".txt", util.TableToKeyValues( __Keys ) );
	}

	//################### Sets a default-key of there isn#t any set yet  @aVoN
	// name is that key's name. Like FWD for forward. Keep this as short as possible! key is the NAME of that key. E.g. KP_INS
	public void SetDefaultKey( string name, string? key )
	{
		if ( !Keys.TryGetValue( (key ?? "").ToUpperInvariant(), out var keyCode ) ) return;
		foreach ( var v in __Keys.Values )
		{
			if ( v == name ) return; // We already have such a bind
		}
		SetKey( name, keyCode );
	}

	//################### Get's the key which is bound to this keystring @aVoN
	public string? GetKey( string key )
	{
		foreach ( var kv in __Keys )
		{
			if ( kv.Value == key )
			{
				return input.GetKeyName( kv.Key );
			}
		}
		return null;
	}

	// Litle helper function, which decides if it's a keyboard key or a mouse key
	static double? LastVGUIOpen;
	static bool IsKeyDown( int k, bool allow_opened_vgui = false )
	{
		// VGUI is opened - Do not allow any hooks to be called
		if ( !allow_opened_vgui )
		{
			if ( vgui.CursorVisible() )
			{
				LastVGUIOpen = Gmod.CurTime();
				return false;
			}
			// This needs some delay. Otherwise, if we press the mouse ona VGUI and this VGUI now closes (e.g. Dialmenu), you imediately start a SHOOT event
			if ( LastVGUIOpen != null )
			{
				if ( LastVGUIOpen + 0.2 > Gmod.CurTime() )
				{
					return false;
				}
				LastVGUIOpen = null;
			}
		}
		if ( k == MOUSE_LEFT || k == MOUSE_RIGHT || k == MOUSE_MIDDLE || k == MOUSE_4 || k == MOUSE_5 )
		{
			return input.IsMouseDown( k );
		// Mousewheel is done at the end of this file in a PlayerBindPress hook
		}
		else if ( k == MOUSE_WHEEL_DOWN )
		{
			return MouseWheel.TryGetValue( "MWHEELDOWN", out var d ) && d;
		}
		else if ( k == MOUSE_WHEEL_UP )
		{
			return MouseWheel.TryGetValue( "MWHEELUP", out var u ) && u;
		}
		return input.IsKeyDown( k );
	}

	//######################################
	//############# Keypress "Hook"
	//######################################

	//################### The Think which will fire an key-event to the server @aVoN
	public static bool Think( string? GetKeyIsDown )
	{
		var p = Gmod.LocalPlayer();
		foreach ( var (name, scheme) in Schemes.ToList() )
		{
			if ( scheme.GetActive() ) // Just do this if the scheme is currently active
			{
				foreach ( var (k, v) in scheme.__Keys.ToList() )
				{
					var down = IsKeyDown( k );
					// This is used in StarGate.KeyBoard.PlayerBindPress to disallow a pressed bind in the case, the pressed key is used in a keyboard layout. Otherwise, you e.g. "get in noclip" and "drive forward" with your ship
					if ( GetKeyIsDown != null )
					{
						if ( down && input.GetKeyName( k ) == GetKeyIsDown ) return true;
					}
					else
					{
						if ( down && !( Pressed( p, name ).TryGetValue( v, out var on ) && on ) )
						{
							StarGate.KeyBoard.SetKeyPressed( p, name, v );
						}
						else if ( !down && Pressed( p, name ).TryGetValue( v, out var on2 ) && on2 )
						{
							StarGate.KeyBoard.SetKeyReleased( p, name, v );
						}
					}
				}
			}
		}
		return false;
	}

	//################### For MouseWheelUp and Down @aVoN
	static void UndoTimer( string key, string? name = null )
	{
		MouseWheel.Remove( key );
		if ( name != null )
		{
			StarGate.KeyBoard.SetKeyReleased( Gmod.LocalPlayer(), name, key );
		}
	}

	public static bool PlayerBindPress( Entity p, string bind )
	{
		bind = bind.Trim().ToLowerInvariant();
		string? key = null;
		if ( bind == "invnext" ) // DOWN
		{
			key = "MWHEELDOWN";
		}
		else if ( bind == "invprev" ) // UP
		{
			key = "MWHEELUP";
		}
		if ( key != null )
		{
			MouseWheel[key] = true;
			var already_undone = false; // Here, to avoid calling the timer twice
			p = Gmod.LocalPlayer();
			foreach ( var (name, scheme) in Schemes.ToList() )
			{
				if ( scheme.GetActive() ) // Just do this if the scheme is currently active
				{
					// if(scheme.__Keys[key]) then: the Lua indexes the key table (its keys are the key codes, numbers) with the wheel's name,
					// which is never a key of it (SetKey is only called with codes), so the branch never runs, as in the original
#pragma warning disable CS0162
					if ( false )
					{
						already_undone = true;
						StarGate.KeyBoard.SetKeyPressed( p, name, key );
						timer.Simple( 0.1, () => UndoTimer( key, name ) ); // Undo this. generally, one mouse-wheel action does not really take longer than 0.1 seconds
						return true;
					}
#pragma warning restore CS0162
				}
			}
			if ( !already_undone )
			{
				timer.Simple( 0.1, () => UndoTimer( key ) ); // Undo this. generally, one mouse-wheel action does not really take longer than 0.1 seconds
			}
		}
		// A key is down in this keyboard-layout. Is it because of this key here? If yes, block this bind. If not, don't do it!
		if ( Think( input.LookupBinding( bind ) ) ) return true;
		return false;
	}
}
