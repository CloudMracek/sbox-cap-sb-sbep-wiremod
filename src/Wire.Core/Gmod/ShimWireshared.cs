using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Shim calls of lua/wire/wireshared.lua that the earlier shims did not have: the table / string extensions the file adds (they are in the file
// itself and live in wireshared.lua's C#), string.Explode with a pattern, string.Trim* with a character, math.Round with decimals, bit.*, utf8.char,
// cookie.*, physenv.GetPerformanceSettings, input.LookupKeyBinding, the TYPE_* / BUTTON_CODE_* / MAX_EDICT_BITS constants, TypeID.
// GAP: the engine layer answers the ones that need the game (physenv settings, key bindings, the notification sounds).

/// <summary>The constants and the global functions wireshared.lua calls by name (<c>using static Wire.Gmod.Gmod;</c>).</summary>
public static partial class Gmod
{
	/// <summary>ProtectedCall(f, ...): runs the function, a raised error is printed (ErrorNoHalt) and false returned.</summary>
	public static bool ProtectedCall( Action f )
	{
		try { f(); return true; }
		catch ( Exception e ) { ErrorNoHalt( e.Message + "\n" ); return false; }
	}

	public const int MAX_EDICT_BITS = 13;
	/// <summary>NOTIFYSOUND_*: the sounds WireLib.AddNotify can play (wireshared.lua).</summary>
	public const int NOTIFYSOUND_NONE = 0, NOTIFYSOUND_DRIP1 = 1, NOTIFYSOUND_DRIP2 = 2, NOTIFYSOUND_DRIP3 = 3, NOTIFYSOUND_DRIP4 = 4, NOTIFYSOUND_DRIP5 = 5,
		NOTIFYSOUND_ERROR1 = 6, NOTIFYSOUND_CONFIRM1 = 7, NOTIFYSOUND_CONFIRM2 = 8, NOTIFYSOUND_CONFIRM3 = 9, NOTIFYSOUND_CONFIRM4 = 10;

	public const int BUTTON_CODE_INVALID = -1, BUTTON_CODE_NONE = 0, BUTTON_CODE_LAST = 159, BUTTON_CODE_COUNT = 161;

	public const int TYPE_NONE = -1, TYPE_NIL = 0, TYPE_BOOL = 1, TYPE_LIGHTUSERDATA = 2, TYPE_NUMBER = 3, TYPE_STRING = 4, TYPE_TABLE = 5,
		TYPE_FUNCTION = 6, TYPE_USERDATA = 7, TYPE_THREAD = 8, TYPE_ENTITY = 9, TYPE_VECTOR = 10, TYPE_ANGLE = 11, TYPE_PHYSOBJ = 12,
		TYPE_SAVE = 13, TYPE_RESTORE = 14, TYPE_DAMAGEINFO = 15, TYPE_EFFECTDATA = 16, TYPE_MOVEDATA = 17, TYPE_RECIPIENTFILTER = 18,
		TYPE_USERCMD = 19, TYPE_SCRIPTEDVEHICLE = 20, TYPE_MATERIAL = 21, TYPE_PANEL = 22, TYPE_PARTICLE = 23, TYPE_PARTICLEEMITTER = 24,
		TYPE_TEXTURE = 25, TYPE_USERMSG = 26, TYPE_CONVAR = 27, TYPE_IMESH = 28, TYPE_MATRIX = 29, TYPE_SOUND = 30, TYPE_PIXELVISHANDLE = 31,
		TYPE_DLIGHT = 32, TYPE_VIDEO = 33, TYPE_FILE = 34, TYPE_LOCOMOTION = 35, TYPE_PATH = 36, TYPE_NAVAREA = 37, TYPE_SOUNDHANDLE = 38,
		TYPE_NAVLADDER = 39, TYPE_PARTICLESYSTEM = 40, TYPE_PROJECTEDTEXTURE = 41, TYPE_PHYSCOLLIDE = 42, TYPE_SURFACEINFO = 43, TYPE_COUNT = 44,
		TYPE_COLOR = 255;

	/// <summary>TypeID(v): the TYPE_* of a value.</summary>
	public static int TypeID( object? v ) => v switch
	{
		null => TYPE_NIL,
		bool => TYPE_BOOL,
		double or int or float or long => TYPE_NUMBER,
		string => TYPE_STRING,
		Entity => TYPE_ENTITY,
		Vec3 => TYPE_VECTOR,
		Ang => TYPE_ANGLE,
		PhysObj => TYPE_PHYSOBJ,
		DamageInfo => TYPE_DAMAGEINFO,
		EffectData => TYPE_EFFECTDATA,
		MaterialRef => TYPE_MATERIAL,
		Panel => TYPE_PANEL,
		ConVar => TYPE_CONVAR,
		Delegate => TYPE_FUNCTION,
		WireColor => TYPE_COLOR,
		IList or IDictionary or WireLib.E2Table => TYPE_TABLE,
		_ => TYPE_USERDATA,
	};

	/// <summary>isnumber(v).</summary>
	public static bool isnumber( object? v ) => v is double or int or float or long;
	/// <summary>isstring(v).</summary>
	public static bool isstring( object? v ) => v is string;
	/// <summary>istable(v).</summary>
	public static bool istable( object? v ) => v is IList or IDictionary or WireLib.E2Table;
}

public static partial class gmstring
{
	/// <summary>string.Explode(separator, str, withpattern): withpattern true takes the separator as a Lua pattern (a pattern that matches the empty string splits into characters).</summary>
	public static List<object?> Explode( string separator, string str, bool withpattern )
	{
		if ( !withpattern ) return Explode( separator, str );
		var ret = new List<object?>();
		var current_pos = 1;
		for ( var i = 1; i <= str.Length + 1; i++ )
		{
			var f = LuaPattern.Find( str, separator, current_pos );
			if ( f == null ) { ret.Add( Lua.Sub( str, current_pos, str.Length ) ); break; }
			var (start_pos, end_pos, _) = f.Value;
			ret.Add( Lua.Sub( str, current_pos, start_pos - 1 ) );
			current_pos = end_pos + 1;
		}
		return ret;
	}

	/// <summary>string.Trim(s, char): lua/includes/extensions/string.lua <c>local char = char:PatternSafe() ... string.match(s, "^"..char.."*(.-)"..char.."*$") or s</c>.</summary>
	public static string Trim( string s, string c )
	{
		var ch = PatternSafe( c );
		return LuaPattern.Match( s, "^" + ch + "*(.-)" + ch + "*$" ) is { } m ? (string)m[0] : s;
	}
	/// <summary>string.TrimRight(s, char): <c>string.sub(s, 1, -2) ... </c> of the extension: a pattern of the character at the end.</summary>
	public static string TrimRight( string s, string c )
	{
		var ch = PatternSafe( c );
		return LuaPattern.Match( s, "^(.-)" + ch + "*$" ) is { } m ? (string)m[0] : s;
	}
	/// <summary>string.TrimLeft(s, char).</summary>
	public static string TrimLeft( string s, string c )
	{
		var ch = PatternSafe( c );
		return LuaPattern.Match( s, "^" + ch + "*(.-)$" ) is { } m ? (string)m[0] : s;
	}
	/// <summary>string.GetNormalizedFilepath(path) (wireshared.lua)</summary>
	public static string GetNormalizedFilepath( string path )
	{
		var @null = LuaPattern.FindPlain( path, "\x00", 1 );
		if ( @null != null ) path = Lua.Sub( path, 1, @null.Value.Start - 1 );

		var tbl = Explode( "[/\\]+", path, true );
		var i = 1;
		while ( i <= tbl.Count )
		{
			if ( (string?)tbl[i - 1] == "." || (string?)tbl[i - 1] == "" )
			{
				tbl.RemoveAt( i - 1 );
			}
			else if ( (string?)tbl[i - 1] == ".." )
			{
				tbl.RemoveAt( i - 1 );
				if ( i > 1 )
				{
					i = i - 1;
					tbl.RemoveAt( i - 1 );
				}
			}
			else
			{
				i = i + 1;
			}
		}
		return string.Join( "/", tbl );
	}

	/// <summary>string.StripExtension(path) (lua/includes/extensions/string.lua)</summary>
	public static string StripExtension( string path )
	{
		var m = LuaPattern.Match( path, ".+()%.%w+$" );
		if ( m != null ) return Lua.Sub( path, 1, Convert.ToInt32( m[0] ) - 1 );
		return path;
	}

	/// <summary>string.PatternSafe(s): the pattern magic characters escaped with %.</summary>
	public static string PatternSafe( string s ) => LuaPattern.Gsub( s, "([%-%^%$%(%)%%%.%[%]%*%+%?])", "%%%1" ).Result;
}

public static partial class table
{
	/// <summary>A table the way table.MakeNonIterable builds it: reads fall through to the original (__index), the table itself holds only what was written to it.</summary>
	public sealed class NonIterable
	{
		readonly object source;
		readonly Dictionary<object, object?> own = new();
		public NonIterable( object source ) { this.source = source; }
		static object Key( object k ) => k is int i ? (double)i : k;
		public object? this[object key]
		{
			get
			{
				if ( own.TryGetValue( Key( key ), out var v ) ) return v;
				switch ( source )
				{
					case IDictionary d: return d.Contains( key ) ? d[key] : d.Contains( Key( key ) ) ? d[Key( key )] : null;
					case IList l: return Key( key ) is double n && n >= 1 && n <= l.Count ? l[(int)n - 1] : null;
					case NonIterable ni: return ni[key];
					default: return null;
				}
			}
			set => own[Key( key )] = value;
		}
	}

	/// <summary>table.MakeNonIterable(tbl): setmetatable({}, { __index = tbl, __setindex = tbl}).</summary>
	public static NonIterable MakeNonIterable( object tbl ) => new( tbl );

	/// <summary>table.Compact(tbl, cb, n): rejects entries of the array according to cb (the nils at the end drop out of the list).</summary>
	public static void Compact( List<object?> tbl, Func<object?, bool> cb, int? n = null )
	{
		var len = n ?? tbl.Count;
		var cpos = 1;
		for ( var i = 1; i <= len; i++ )
		{
			if ( cb( i <= tbl.Count ? tbl[i - 1] : null ) )
			{
				while ( cpos > tbl.Count ) tbl.Add( null );
				tbl[cpos - 1] = tbl[i - 1];
				cpos++;
			}
		}

		while ( cpos <= len )
		{
			if ( cpos <= tbl.Count ) tbl[cpos - 1] = null;
			cpos++;
		}
		while ( tbl.Count > 0 && tbl[^1] == null ) tbl.RemoveAt( tbl.Count - 1 ); // #tbl of an array whose end is nil
	}

	/// <summary>table.RemoveFastByValue(tbl, value): the index of the value, nil when it was not there.</summary>
	public static int? RemoveFastByValue( List<object?> tbl, object? value )
	{
		for ( var i = 1; i <= tbl.Count; i++ )
		{
			var v = tbl[i - 1];
			if ( v == null ) break; // ipairs stops at the first nil
			if ( Lua.RawEq( v, value ) || (v is int vi && value is double dd && vi == dd) )
			{
				tbl[i - 1] = tbl[tbl.Count - 1];
				tbl.RemoveAt( tbl.Count - 1 ); // tbl[#tbl] = nil

				return i;
			}
		}
		return null;
	}
}

public static partial class math
{
	/// <summary>math.Round(num, idp) of GMod: <c>local mult = 10 ^ (idp or 0); return math.floor(num * mult + 0.5) / mult</c>.</summary>
	public static double Round( double num, double idp )
	{
		var mult = Math.Pow( 10, idp );
		return Math.Floor( num * mult + 0.5 ) / mult;
	}
	/// <summary>math.huge.</summary>
	public const double huge = double.PositiveInfinity;
	/// <summary>math.min(a, b, c).</summary>
	public static double min( double a, double b ) => Math.Min( a, b );
	public static double max( double a, double b ) => Math.Max( a, b );
	public static double min( double a, double b, double c ) => Math.Min( Math.Min( a, b ), c );
}

/// <summary>bit.* of LuaJIT (32 bit).</summary>
public static class bit
{
	public static double bor( double a, double b ) => (int)(long)a | (int)(long)b;
	public static double band( double a, double b ) => (int)(long)a & (int)(long)b;
}

/// <summary>utf8.* of Lua.</summary>
public static class utf8
{
	/// <summary>utf8.char(n): GAP, a Lua string holds the bytes of the code point; the shim's strings are chars, so the code point is one char (two for those above 0xFFFF).</summary>
	public static string @char( double n ) => char.ConvertFromUtf32( (int)n );
}

/// <summary>cookie.* of GMod: the persistent key value store of the server (a table per world; the engine layer saves it).</summary>
public static class cookie
{
	/// <summary>cookie.GetString(name): nil when there is none.</summary>
	public static string? GetString( string name ) => GmodWorld.Current.Cookies.TryGetValue( name, out var v ) ? v : null;
	/// <summary>cookie.Set(name, value).</summary>
	public static void Set( string name, string value ) => GmodWorld.Current.Cookies[name] = value;
	/// <summary>cookie.Delete(name).</summary>
	public static void Delete( string name ) => GmodWorld.Current.Cookies.Remove( name );
}

/// <summary>physenv.* of GMod.</summary>
public static class physenv
{
	/// <summary>physenv.GetGravity(): the gravity vector (0, 0, -600) of the world.</summary>
	public static Vec3 GetGravity() => GmodWorld.Current.Game.GetGravity();
	/// <summary>The table physenv.GetPerformanceSettings() returns.</summary>
	public sealed class PerformanceSettings
	{
		public double LookAheadTimeObjectsVsWorld = 1, LookAheadTimeObjectsVsObject = 0.5, MaxVelocity = 4000, MaxAngularVelocity = 3600;
		public double MaxCollisionsPerObjectPerTimestep = 10, MaxCollisionChecksPerTimestep = 50, MinFrictionMass = 10, MaxFrictionMass = 2500;
	}
	/// <summary>physenv.GetPerformanceSettings(): GAP, the engine layer's values (GMod's defaults, MaxVelocity 4000) unless it sets another.</summary>
	public static PerformanceSettings GetPerformanceSettings() => GmodWorld.Current.PerformanceSettings;
}

public sealed partial class GmodWorld
{
	/// <summary>cookie.* store.</summary>
	internal readonly Dictionary<string, string> Cookies = new();
	/// <summary>physenv.GetPerformanceSettings().</summary>
	public physenv.PerformanceSettings PerformanceSettings = new();
	/// <summary>input.LookupKeyBinding(button): the engine layer's key bindings of the local player.</summary>
	public Func<int, string?>? KeyBindingProvider;
	/// <summary>The messages GAMEMODE:AddNotify was given (text, type, length), the newest last; the engine layer shows them.</summary>
	public readonly List<(string Text, int Type, double Length)> GamemodeNotices = new();
	/// <summary>E2Lib.getOwner({}, ent): set by E2Lib.Load() (Wiremod/E2Lib.cs), the function e2lib.lua provides.</summary>
	public Func<Entity, Entity?>? E2LibGetOwner;
	/// <summary>The file locals of e2lib.lua of this world (Wiremod/E2Lib.cs).</summary>
	public Wire.E2Lib.State? E2LibState;
	/// <summary>The file locals and tables of wireshared.lua of this world.</summary>
	public WireSharedState? WireSharedState;
	/// <summary>WireLib.Debugger (wire/server/debuggerlib.lua): nil until that file is loaded.</summary>
	public Dictionary<string, object?>? WireLibDebugger;
	/// <summary>The global e2_tostring_bone of E2's core/bone.lua (nil until that file is translated).</summary>
	public Func<object?, string>? E2TostringBone;
}

public partial class Entity
{
	/// <summary>`self.Name` is a function (the check before ent:Name(...) in `if self.Retransmit then`): a delegate in the table; the classes that override Call by name override this too.</summary>
	/// <remarks>"TriggerInput" is always there: every shim entity has the virtual <see cref="Entity.TriggerInput(string, object?)"/> (empty unless the class defines ENT:TriggerInput), so WireLib.TriggerInput calls it.</remarks>
	public virtual bool Has( string name ) => (Tbl.TryGetValue( name, out var f ) && f is Delegate) || name == "TriggerInput";
}

/// <summary>file.Open(path, "r", "GAME") / file.Time(path, "GAME") of the engine layer. GAP: the shim has no game files; absent until the engine layer sets them.</summary>
public static partial class gmfile
{
	/// <summary>file.Open(path, "r", pathId) read line by line: the lines with their trailing newline; null when the file cannot be opened.</summary>
	public static Func<string, string, List<string>?>? OpenLinesIn;
	public static List<string>? OpenLines( string path, string mode, string pathId ) => OpenLinesIn?.Invoke( path, pathId );
	/// <summary>file.Time(path, pathId): the modification time (unix seconds).</summary>
	public static Func<string, string, double>? TimeIn;
	public static double Time( string path, string pathId ) => TimeIn?.Invoke( path, pathId ) ?? 0;
}

public sealed partial class GmodWorld
{
	/// <summary>sound.GetProperties(name): the soundscript { level, sound } of a sound name; nil when there is none (the engine layer fills it).</summary>
	public Func<string, Dictionary<string, object?>?>? SoundProperties;
	/// <summary>Player:GetUserGroup() (the engine layer / admin mod answers; "user" by default).</summary>
	public Func<Entity, string>? UserGroupProvider;
}

public static class ShimWiresharedExt
{
	/// <summary>Player:GetUserGroup().</summary>
	public static string GetUserGroup( this Entity ply ) => GmodWorld.Current.UserGroupProvider?.Invoke( ply ) ?? "user";
}
