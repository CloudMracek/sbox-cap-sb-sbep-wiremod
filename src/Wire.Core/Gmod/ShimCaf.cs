using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Wire.Gmod;

// The GMod library calls the Custom Addon Framework and Resource Distribution of Spacebuild make and the shim did not have yet:
// sql.*, hook.Remove, util.PrecacheSound, file.Read/Write, saverestore.*, GetConVarString / RunConsoleCommand, ErrorNoHalt / Msg / print,
// Entity:ChatPrint, duplicator.ClearEntityModifier, os.clock, PrintTable. What the engine has to answer is a delegate the engine layer sets.

/// <summary>sql.* of GMod: the sqlite database of the server. GAP: the default <see cref="Backend"/> is an in-memory table store that understands the statement shapes
/// CAF uses (CREATE TABLE IF NOT EXISTS, INSERT INTO t(a, b) VALUES(x, y), UPDATE t SET c=v WHERE k=x, SELECT * FROM t WHERE k = x); nothing persists
/// across a server start: each world (a server start) has its own store. The engine layer can assign a real backend.
/// GAP: GMod's client writes cl.db and the server sv.db; here the client CAF (CAF2.OfClient) runs in the same world as the server one and shares its store.</summary>
public static class sql
{
	/// <summary>sql.TableExists(name) / sql.Query(query) (rows as column -> text, null for false/nil) / sql.LastError().</summary>
	public interface IBackend
	{
		bool TableExists( string name );
		List<Dictionary<string, string>>? Query( string query );
		string LastError();
	}

	[ThreadStatic] static IBackend? backend, noWorld;
	/// <summary>The store sql.* uses: the backend the engine layer assigned, else the one of the current world (code run outside a world gets a store of its thread).</summary>
	public static IBackend Backend
	{
		get => backend ?? ( GmodWorld.CurrentOrNull is { } w ? w.SqlStore ??= new Memory() : noWorld ??= new Memory() );
		set => backend = value;
	}

	public static bool TableExists( string name ) => Backend.TableExists( name );
	public static List<Dictionary<string, string>>? Query( string query ) => Backend.Query( query );
	public static string LastError() => Backend.LastError();
	/// <summary>sql.SQLStr(str): the string in single quotes, quotes doubled (numbers as their text).</summary>
	public static string SQLStr( object? str )
	{
		var s = str is double d ? Lua.Num( d ) : str?.ToString() ?? "";
		return "'" + s.Replace( "'", "''" ) + "'";
	}

	sealed class Memory : IBackend
	{
		readonly Dictionary<string, (List<string> Cols, List<Dictionary<string, string>> Rows)> tables = new( StringComparer.OrdinalIgnoreCase );
		readonly Dictionary<string, string> primaryKeys = new( StringComparer.OrdinalIgnoreCase );
		string last = "";
		public bool TableExists( string name ) => tables.ContainsKey( name );
		public string LastError() => last;
		static string Unq( string v ) { v = v.Trim(); return v.Length >= 2 && v[0] == '\'' ? v.Substring( 1, v.Length - 2 ).Replace( "''", "'" ) : v; }
		public List<Dictionary<string, string>>? Query( string q )
		{
			last = "";
			Match m;
			if ( (m = Regex.Match( q, @"^\s*CREATE TABLE IF NOT EXISTS (\w+)\s*\((.*)\);?\s*$", RegexOptions.Singleline | RegexOptions.IgnoreCase )).Success )
			{
				if ( !tables.ContainsKey( m.Groups[1].Value ) )
				{
					var cols = new List<string>();
					foreach ( var c in m.Groups[2].Value.Split( ',' ) ) cols.Add( c.Trim().Split( ' ' )[0] );
					tables[m.Groups[1].Value] = (cols, new());
				}
				return null;
			}
			// CREATE TABLE name ( a TYPE PRIMARY KEY, b TYPE ): an existing table is sqlite's "table name already exists" (false)
			if ( (m = Regex.Match( q, @"^\s*CREATE TABLE (\w+)\s*\((.*)\);?\s*$", RegexOptions.Singleline | RegexOptions.IgnoreCase )).Success )
			{
				if ( tables.ContainsKey( m.Groups[1].Value ) ) { last = "table " + m.Groups[1].Value + " already exists"; return null; }
				var cols = new List<string>();
				foreach ( var c in m.Groups[2].Value.Split( ',' ) ) cols.Add( c.Trim().Split( ' ' )[0] );
				tables[m.Groups[1].Value] = (cols, new());
				var pk = Regex.Match( m.Groups[2].Value, @"(\w+)\s+\w+(?:\(\d+\))?\s+PRIMARY KEY", RegexOptions.IgnoreCase );
				if ( pk.Success ) primaryKeys[m.Groups[1].Value] = pk.Groups[1].Value;
				return null;
			}
			// REPLACE INTO name ( a, b ) VALUES ( x, y ): the row with the same primary key is replaced
			if ( (m = Regex.Match( q, @"^\s*REPLACE INTO (\w+)\s*\(([^)]*)\)\s*VALUES\s*\((.*)\);?\s*$", RegexOptions.Singleline | RegexOptions.IgnoreCase )).Success && tables.TryGetValue( m.Groups[1].Value, out var rep ) )
			{
				var names = m.Groups[2].Value.Split( ',' );
				var vals = Regex.Matches( m.Groups[3].Value, @"'(?:[^']|'')*'|[^,\s][^,]*" );
				var row = new Dictionary<string, string>();
				for ( int i = 0; i < names.Length && i < vals.Count; i++ ) row[names[i].Trim()] = Unq( vals[i].Value );
				if ( primaryKeys.TryGetValue( m.Groups[1].Value, out var key ) && row.TryGetValue( key, out var kv ) )
					rep.Rows.RemoveAll( r => r.TryGetValue( key, out var k ) && k == kv );
				rep.Rows.Add( row );
				return null;
			}
			if ( (m = Regex.Match( q, @"^\s*SELECT \* FROM (\w+);?\s*$", RegexOptions.Singleline | RegexOptions.IgnoreCase )).Success && tables.TryGetValue( m.Groups[1].Value, out var all ) )
				return all.Rows.Count == 0 ? null : all.Rows.ToList();
			if ( (m = Regex.Match( q, @"^\s*INSERT INTO (\w+)\(([^)]*)\) VALUES\((.*)\);?\s*$", RegexOptions.Singleline | RegexOptions.IgnoreCase )).Success && tables.TryGetValue( m.Groups[1].Value, out var ins ) )
			{
				var names = m.Groups[2].Value.Split( ',' );
				var vals = Regex.Matches( m.Groups[3].Value, @"'(?:[^']|'')*'|[^,\s][^,]*" );
				var row = new Dictionary<string, string>();
				for ( int i = 0; i < names.Length && i < vals.Count; i++ ) row[names[i].Trim()] = Unq( vals[i].Value );
				ins.Rows.Add( row );
				return null;
			}
			if ( (m = Regex.Match( q, @"^\s*UPDATE (\w+) SET (\w+)=('(?:[^']|'')*'|[^\s]+) WHERE (\w+)=('(?:[^']|'')*'|[^;\s]+);?\s*$", RegexOptions.Singleline | RegexOptions.IgnoreCase )).Success && tables.TryGetValue( m.Groups[1].Value, out var upd ) )
			{
				foreach ( var r in upd.Rows ) if ( r.TryGetValue( m.Groups[4].Value, out var k ) && k == Unq( m.Groups[5].Value ) ) r[m.Groups[2].Value] = Unq( m.Groups[3].Value );
				return null;
			}
			if ( (m = Regex.Match( q, @"^\s*SELECT \* FROM (\w+) WHERE (\w+) = ('(?:[^']|'')*'|[^;\s]+);?\s*$", RegexOptions.Singleline | RegexOptions.IgnoreCase )).Success && tables.TryGetValue( m.Groups[1].Value, out var sel ) )
			{
				var rows = sel.Rows.FindAll( r => r.TryGetValue( m.Groups[2].Value, out var k ) && k == Unq( m.Groups[3].Value ) );
				return rows.Count == 0 ? null : rows;
			}
			last = "unsupported query: " + q;
			return null;
		}
	}
}

public static partial class duplicator
{
	/// <summary>duplicator.ClearEntityModifier(ent, name).</summary>
	public static void ClearEntityModifier( Entity e, string name ) => e.EntityMods.Remove( name );

	/// <summary>
	/// duplicator.RegisterEntityClass(class, func, ...): the function that makes the class on a paste and the keys of the saved entity it is called with.
	/// GAP: the engine layer's duplicator reads this table; the shim only keeps what was registered.
	/// </summary>
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (Delegate Func, string[] Args)> EntityClasses = new();
	public static void RegisterEntityClass( string cls, Delegate func, params string[] args ) => EntityClasses[cls] = (func, args);
}

public partial class Entity
{
	/// <summary>Entity:GetTable(): the table of the entity (what `ent.field` reads and writes).</summary>
	public Dictionary<string, object?> GetTable() => Tbl;
	/// <summary>Player:ChatPrint(msg): goes to the engine layer as the usermessage "ChatPrint".</summary>
	public void ChatPrint( string msg ) => World.RaiseUmsg( "ChatPrint", this, new object[] { msg } );
}

/// <summary>file.Read / file.Write of the data folder (C# reserves the name `file`, so the class is gmfile): GAP: in memory unless the engine layer sets <see cref="ReadFile"/>/<see cref="WriteFile"/>.</summary>
public static partial class gmfile
{
	// the data folder is one per machine (a listen server's client and server state share garrysmod/data), so the in-memory files are process
	// wide; the worlds of parallel tests write and read them on their own threads, so the stores are concurrent (a plain Dictionary corrupted)
	static readonly FileStore files = new();
	sealed class FileStore : System.Collections.Concurrent.ConcurrentDictionary<string, string> { public bool Remove( string path ) => TryRemove( path, out _ ); }
	public static Func<string, string?>? ReadFile;
	public static Action<string, string>? WriteFile;
	public static string? Read( string path ) => ReadFile != null ? ReadFile( path ) : files.TryGetValue( path, out var s ) ? s : null;
	public static void Write( string path, string content ) { if ( WriteFile != null ) WriteFile( path, content ); else files[path] = content; }

	/// <summary>The engine layer's file.Read(path, pathId) (pathId "LUA", "GAME", "DATA"); null: the in-memory files answer for any pathId.</summary>
	public static Func<string, string, string?>? ReadFileIn;
	/// <summary>The engine layer's file.Exists(path, pathId); null: the in-memory files answer.</summary>
	public static Func<string, string, bool>? ExistsIn;
	/// <summary>The engine layer's file.Find(pattern, pathId): (files, directories); null: the in-memory files answer (no directories).</summary>
	public static Func<string, string, (List<string> Files, List<string> Directories)>? FindIn;
	/// <summary>file.Read(path, pathId).</summary>
	public static string? Read( string path, string pathId ) => ReadFileIn != null ? ReadFileIn( path, pathId ) : Read( path ) ?? (pathId == "LUA" && luaFiles.TryGetValue( path, out var l ) ? l : null) ?? (pathId == "GAME" && gameFiles.TryGetValue( path, out var g ) ? g : null);
	static readonly FileStore luaFiles = new();
	static readonly FileStore gameFiles = new();
	/// <summary>A file of the addon in the GAME path (lua/data/language/en/stargate.lua ...): data the Lua reads with file.Read(path, "GAME").</summary>
	public static void AddGame( string path, string content ) => gameFiles[path] = content;
	/// <summary>A file of the addon's lua folder (the "LUA" path of file.Read) that is data, not code; a file written with file.Write answers first.</summary>
	public static void AddLua( string path, string content ) => luaFiles[path] = content;
	/// <summary>file.Exists(path, pathId).</summary>
	public static bool Exists( string path, string pathId ) => ExistsIn != null ? ExistsIn( path, pathId ) : Read( path ) != null || pathId == "GAME" && gameFiles.ContainsKey( path );
	/// <summary>file.Find(pattern, pathId): the files and the directories that match the pattern ("*" is any run of characters).</summary>
	public static (List<string> Files, List<string> Directories) Find( string pattern, string pathId )
	{
		if ( FindIn != null ) return FindIn( pattern, pathId );
		if ( pathId == "GAME" && gameFiles.Count > 0 )
		{
			// the files of the addon's GAME path: a name matching the last component of the pattern directly in its folder, and the sub folders that match
			var slash = pattern.LastIndexOf( '/' );
			var dir = slash < 0 ? "" : pattern.Substring( 0, slash + 1 );
			var grx = new System.Text.RegularExpressions.Regex( "^" + System.Text.RegularExpressions.Regex.Escape( pattern.Substring( slash + 1 ) ).Replace( "\\*", "[^/]*" ) + "$" );
			var gf = new List<string>(); var gd = new List<string>();
			foreach ( var k in System.Linq.Enumerable.OrderBy( gameFiles.Keys, x => x, StringComparer.Ordinal ) )
			{
				if ( !k.StartsWith( dir, StringComparison.Ordinal ) ) continue;
				var rest = k.Substring( dir.Length );
				var i = rest.IndexOf( '/' );
				if ( i < 0 ) { if ( grx.IsMatch( rest ) ) gf.Add( rest ); }
				else { var d = rest.Substring( 0, i ); if ( grx.IsMatch( d ) && !gd.Contains( d ) ) gd.Add( d ); }
			}
			return (gf, gd);
		}
		var rx = new System.Text.RegularExpressions.Regex( "^" + System.Text.RegularExpressions.Regex.Escape( pattern ).Replace( "\\*", "[^/]*" ) + "$" );
		var found = new List<string>();
		foreach ( var k in files.Keys ) if ( rx.IsMatch( k ) ) found.Add( System.IO.Path.GetFileName( k ) );
		return (found, new List<string>());
	}
}

/// <summary>string.* of GMod that the translated files call by name (C# reserves `string`).</summary>
public static partial class gmstring
{
	/// <summary>string.Explode(separator, str): the pieces of the string between the separator (plain); an empty separator gives the characters.</summary>
	public static List<object?> Explode( string separator, string str )
	{
		var ret = new List<object?>();
		if ( separator == "" ) { foreach ( var c in str ) ret.Add( c.ToString() ); return ret; }
		foreach ( var p in str.Split( separator ) ) ret.Add( p );
		return ret;
	}
	/// <summary>string.Trim(s): the white space of both ends removed (GMod: pattern "^%s*(.-)%s*$").</summary>
	public static string Trim( string s ) => LuaPattern.Match( s, "^%s*(.-)%s*$" ) is { } m ? (string)m[0] : s;
	/// <summary>string.lower(s).</summary>
	public static string lower( string s ) => Lua.Lower( s ); // C-locale tolower: only ASCII letters
	/// <summary>string.Replace(str, find, replace): every plain occurrence of find.</summary>
	public static string Replace( string str, string find, string replace ) => find == "" ? str : str.Replace( find, replace );
	/// <summary>string.match(s, pattern): the first match's captures (null: no match).</summary>
	public static object[]? match( string s, string pattern ) => LuaPattern.Match( s, pattern );
	/// <summary>string.gmatch(s, pattern).</summary>
	public static IEnumerable<object[]> gmatch( string s, string pattern ) => LuaPattern.Gmatch( s, pattern );
}

/// <summary>saverestore.AddSaveHook / AddRestoreHook / WriteTable / ReadTable. GAP: the engine's save game does not exist here; the hooks are kept for the engine layer
/// and WriteTable/ReadTable hand the table over in memory.</summary>
public static class saverestore
{
	public static readonly Dictionary<string, Action<object>> SaveHooks = new(), RestoreHooks = new();
	public static void AddSaveHook( string id, Action<object> fn ) => SaveHooks[id] = fn;
	public static void AddRestoreHook( string id, Action<object> fn ) => RestoreHooks[id] = fn;
	public sealed class Buffer { public object? Table; }
	public static void WriteTable( object? data, object save ) { if ( save is Buffer b ) b.Table = data; }
	public static object? ReadTable( object restore ) => (restore as Buffer)?.Table;
}

public static partial class Gmod
{
		/// <summary>RunConsoleCommand(cmd, args): the engine layer's side; the shim keeps the string convar it is told (GetConVarString reads it back).</summary>
	[ThreadStatic] public static Action<string, string[]>? RunConsoleCommandHook;
	public static void RunConsoleCommand( string cmd, params string[] args ) { if ( args.Length > 0 ) GmodWorld.Current.ClientConVarDefaults[cmd] = args[0]; RunConsoleCommandHook?.Invoke( cmd, args ); }
	/// <summary>Msg(text) / print(...) / ErrorNoHalt(text): the console of the server (the log of the wire world).</summary>
	public static void Msg( string text ) => GmodWorld.CurrentOrNull?.Wire.Log?.Invoke( text.TrimEnd( '\n' ) );
	/// <summary>MsgN(...): every argument written one after the other (tostring), then a new line.</summary>
	public static void MsgN( params object?[] args ) => Msg( string.Concat( Array.ConvertAll( args, a => a is double d ? Lua.Num( d ) : a?.ToString() ?? "nil" ) ) + "\n" );
	public static void print( params object?[] args ) => Msg( string.Join( "\t", Array.ConvertAll( args, a => a is double d ? Lua.Num( d ) : a?.ToString() ?? "nil" ) ) + "\n" );
	public static void ErrorNoHalt( string text ) => Msg( text );
	/// <summary>ErrorNoHaltWithStack(...): the arguments (tostring, concatenated) to the console. GAP: no Lua stack trace follows them.</summary>
	public static void ErrorNoHaltWithStack( params object?[] args ) => Msg( string.Concat( Array.ConvertAll( args, Lua.ToStr ) ) + "\n" );
	/// <summary>MsgAll(text): the text to every console; the server console of the wire world is the only one (GAP: no per-player consoles).</summary>
	public static void MsgAll( string text ) => Msg( text );
	/// <summary>PrintTable(t): the keys and values of a table to the console.</summary>
	public static void PrintTable( object? t ) => PrintTable( t, 0, new HashSet<object>( ReferenceEqualityComparer.Instance ) );
	/// <summary>PrintTable(t, indent, done) of lua/includes/util.lua: the keys sorted, a table value printed below its key indented two tabs further.</summary>
	public static void PrintTable( object? t, int indent, HashSet<object> done )
	{
		var pairs = new List<KeyValuePair<object, object?>>();
		if ( t is System.Collections.IDictionary d ) { foreach ( System.Collections.DictionaryEntry e in d ) pairs.Add( new( e.Key, e.Value ) ); }
		else if ( t is System.Collections.IList l ) { for ( var i = 0; i < l.Count; i++ ) if ( l[i] != null ) pairs.Add( new( (double)(i + 1), l[i] ) ); }
		else throw new InvalidOperationException( "bad argument #1 to 'GetKeys' (table expected, got " + Wire.Gmod.Gmod.type( t ) + ")" );
		pairs.Sort( ( a, b ) => a.Key is double x && b.Key is double y ? x.CompareTo( y ) : string.CompareOrdinal( Lua.ToStr( a.Key ), Lua.ToStr( b.Key ) ) );
		foreach ( var kv in pairs )
		{
			var tabs = new string( '\t', indent );
			if ( kv.Value is System.Collections.IList or System.Collections.IDictionary && !done.Contains( kv.Value ) )
			{
				done.Add( kv.Value );
				Msg( tabs + Lua.ToStr( kv.Key ) + ":\n" );
				PrintTable( kv.Value, indent + 2, done );
				done.Remove( kv.Value );
			}
			else Msg( tabs + Lua.ToStr( kv.Key ) + "\t=\t" + Lua.ToStr( kv.Value ) + "\n" );
		}
	}
	/// <summary>os.clock().</summary>
	public static double os_clock() => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;
	/// <summary>ent:EntIndex() of an entity the translated Spacebuild cores are handed: a shim Entity or a WireNode device (until the devices run on the shim).</summary>
	public static int EntIndexOf( object? e ) => e switch { Entity s => s.EntIndex(), IWireEntity n => n.EntIndex, _ => 0 };
	/// <summary>IsValid(ent) of those.</summary>
	public static bool IsValidEnt( object? e ) => e switch { Entity s => s.IsValid(), IWireEntity n => n.IsValid, _ => false };
	/// <summary>ent:GetClass() of those.</summary>
	public static string ClassOf( object? e ) => e switch { Entity s => s.GetClass(), IWireEntity n => n.ClassName, _ => "" };
}

public partial class Entity
{
	/// <summary>ent:Name(args): the dynamic method call of Lua. A delegate stored in the table answers; the classes that Lua code calls by name (valves, pumps) override this (S&box prohibits reflection).</summary>
	public virtual object? Call( string name, params object?[] args )
	{
		// ent:TriggerInput is called both ways here: with the name first (WireLib.TriggerInput) and with self first (CAF's setValue); the name is a string
		if ( name == "TriggerInput" && args.Length > 0 && args[0] is Entity ) args = args[1..];
		if ( Tbl.TryGetValue( name, out var f ) && f is Delegate d )
		{
			if ( name == "TriggerInput" ) return CallTableTriggerInput( d, args );
			return d.DynamicInvoke( args );
		}
		if ( name == "IsValid" ) return IsValid(); // the engine's Entity:IsValid
		if ( name == "TriggerInput" ) { TriggerInput( (string)args[0]!, args.Length > 1 ? args[1] : null ); return null; } // ENT:TriggerInput of the class
		throw new InvalidOperationException( "attempt to call method '" + name + "' (a nil value)" );
	}

	/// <summary>ent:TriggerInput(name, value, ...) when the instance's table holds the function: a Lua method taking self (CAF's autorun/inputs.lua) gets self back; any other function gets the arguments as the caller gave them (name, value[, iter]).</summary>
	object? CallTableTriggerInput( Delegate d, object?[] args )
	{
		// the exact type: Func is contravariant, so `is` would also take a (name, value, iter) closure typed on object
		if ( d.GetType() == typeof( Func<object?, string, object?, object?> ) ) return ((Func<object?, string, object?, object?>)d)( this, (string)args[0]!, args.Length > 1 ? args[1] : null );
		return d.DynamicInvoke( args );
	}
}

public sealed partial class GmodWorld
{
	/// <summary>`ents.Create = function(class) ... end`: a script replaced the global ents.Create (CAF's sv_caf_autostart does); null is the original.</summary>
	public Func<string, Entity>? EntsCreate;
}

public sealed partial class GmodWorld
{
	/// <summary>The sql.* store of this world (see <see cref="sql.Backend"/>).</summary>
	internal sql.IBackend? SqlStore;
}
