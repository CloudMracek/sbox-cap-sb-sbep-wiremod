using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Wire.Gmod;

// What lua/stargate/shared/keyboard.lua and lua/stargate/client/keyboard.lua call that the shim did not have: the input library of the local
// player (GetKeyName, IsKeyDown, IsMouseDown, LookupBinding), vgui.CursorVisible, file.IsDir / file.CreateDir, util.TableToKeyValues,
// the Player:KeyDown(name, key) overload of keyboard.lua. GAP: the keys of the local player are the engine layer's (the Funcs are set by it).

public static partial class input
{
	/// <summary>input.GetKeyName(key): the name of the key code ("" for a code that is no key). GAP: the engine layer's key table.</summary>
	public static Func<int, string?>? KeyNameProvider;
	public static string? GetKeyName( int key ) => KeyNameProvider?.Invoke( key );
	/// <summary>input.IsKeyDown(key). GAP: the engine layer reads the keyboard.</summary>
	public static Func<int, bool>? KeyDownProvider;
	public static bool IsKeyDown( int key ) => KeyDownProvider?.Invoke( key ) ?? false;
	/// <summary>input.IsMouseDown(button). GAP: the engine layer reads the mouse.</summary>
	public static Func<int, bool>? MouseDownProvider;
	public static bool IsMouseDown( int button ) => MouseDownProvider?.Invoke( button ) ?? false;
	/// <summary>input.IsButtonDown(button): a key or a mouse button (the MOUSE_ codes are 107..113). GAP: the engine layer reads both.</summary>
	public static bool IsButtonDown( int button ) => button >= GmodConst.MOUSE_LEFT && button <= GmodConst.MOUSE_WHEEL_DOWN ? IsMouseDown( button ) : IsKeyDown( button );
	/// <summary>input.LookupBinding(bind): the name of the key the bind is on, nil without one. GAP: the engine layer knows the bindings.</summary>
	public static Func<string, string?>? BindingProvider;
	public static string? LookupBinding( string bind ) => BindingProvider?.Invoke( bind );
}

public static partial class vgui
{
	/// <summary>vgui.CursorVisible(): a panel holds the mouse cursor. GAP: the engine layer's answer.</summary>
	public static Func<bool>? CursorVisibleProvider;
	public static bool CursorVisible() => CursorVisibleProvider?.Invoke() ?? false;
}

public static partial class gmfile
{
	static readonly HashSet<string> dirs = new();
	/// <summary>file.IsDir(path, pathId). GAP: the engine layer's DATA folder; the in-memory folders answer.</summary>
	public static Func<string, string, bool>? IsDirIn;
	public static bool IsDir( string path, string pathId ) => IsDirIn != null ? IsDirIn( path, pathId ) : dirs.Contains( path );
	/// <summary>file.CreateDir(path).</summary>
	public static Action<string>? CreateDirIn;
	public static void CreateDir( string path ) { if ( CreateDirIn != null ) CreateDirIn( path ); else dirs.Add( path ); }
}

public static partial class util
{
	/// <summary>util.TableToKeyValues(tbl, root): the table as Valve KeyValues text, the root section named "Out" as GMod does.</summary>
	public static string TableToKeyValues( IDictionary<int, string> t )
	{
		var sb = new StringBuilder();
		sb.Append( "\"Out\"\n{\n" );
		foreach ( var kv in t ) sb.Append( "\t\"" ).Append( kv.Key ).Append( "\"\t\"" ).Append( kv.Value ).Append( "\"\n" );
		sb.Append( "}\n" );
		return sb.ToString();
	}
}

public sealed partial class GmodWorld
{
	/// <summary>The world is a client's (the CLIENT global of the Lua files that run on both sides).</summary>
	public bool IsClient;
}

public partial class Entity
{
	/// <summary>
	/// Player:KeyDown(name, key) as lua/stargate/shared/keyboard.lua overwrites it: with a name and a key the StarGate keyboard answers.
	/// (The one argument form is Player:KeyDown(IN_*) of the engine, <see cref="KeyDown(int)"/>.)
	/// </summary>
	public bool KeyDown( object name, string key ) => StarGateKeyBoard.Pressed( this, name ).TryGetValue( key, out var down ) && down;
}

public static partial class input
{
	/// <summary>input.StartKeyTrapping(): the next key press is held for input.CheckKeyTrapping(). GAP: the engine layer traps the key; the Func / Funcs are its.</summary>
	public static Action? StartKeyTrappingProvider;
	public static void StartKeyTrapping() => StartKeyTrappingProvider?.Invoke();
	/// <summary>input.IsKeyTrapping(): true while a key is being trapped.</summary>
	public static Func<bool>? IsKeyTrappingProvider;
	public static bool IsKeyTrapping() => IsKeyTrappingProvider?.Invoke() ?? false;
	/// <summary>input.CheckKeyTrapping(): the code of the trapped key, nil while there is none.</summary>
	public static Func<int?>? CheckKeyTrappingProvider;
	public static int? CheckKeyTrapping() => CheckKeyTrappingProvider?.Invoke();
}
