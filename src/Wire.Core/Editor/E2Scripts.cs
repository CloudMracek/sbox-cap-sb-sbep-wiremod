using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Editor;

/// <summary>Where saved scripts live; the S&amp;box side backs it with FileSystem.Data, tests with memory. Paths use '/' and are relative to the store.</summary>
public interface IScriptStore
{
	bool FileExists( string path );
	string ReadAllText( string path );
	void WriteAllText( string path, string text );
	void DeleteFile( string path );
	void CreateDirectory( string path );
	/// <summary>Names (not paths) of the files and folders directly in the directory.</summary>
	IEnumerable<string> FindFiles( string dir );
	IEnumerable<string> FindDirectories( string dir );
}

public sealed class MemoryScriptStore : IScriptStore
{
	public readonly Dictionary<string, string> Files = new( StringComparer.OrdinalIgnoreCase );
	public readonly HashSet<string> Dirs = new( StringComparer.OrdinalIgnoreCase );
	static string Norm( string p ) => p.Trim( '/' );
	public bool FileExists( string path ) => Files.ContainsKey( Norm( path ) );
	public string ReadAllText( string path ) => Files[Norm( path )];
	public void WriteAllText( string path, string text ) { Files[Norm( path )] = text; }
	public void DeleteFile( string path ) => Files.Remove( Norm( path ) );
	public void CreateDirectory( string path ) => Dirs.Add( Norm( path ) );
	static string Parent( string p ) { var i = p.LastIndexOf( '/' ); return i < 0 ? "" : p.Substring( 0, i ); }
	static string Leaf( string p ) => p.Substring( p.LastIndexOf( '/' ) + 1 );
	public IEnumerable<string> FindFiles( string dir ) => Files.Keys.Where( k => Parent( k ) == Norm( dir ) ).Select( Leaf );
	public IEnumerable<string> FindDirectories( string dir )
		=> Files.Keys.Select( Parent ).Concat( Dirs ).SelectMany( Ancestors ).Where( d => d != "" && Parent( d ) == Norm( dir ) ).Select( Leaf ).Distinct();
	static IEnumerable<string> Ancestors( string p ) { while ( p != "" ) { yield return p; p = Parent( p ); } }
}

/// <summary>A row of the file browser.</summary>
public sealed record ScriptEntry( string Name, string Path, bool IsFolder, int Depth );

/// <summary>
/// The editor's saved scripts, GMod's data/expression2 folder: "name.txt" files in folders. Names are cleaned the way the editor's
/// file dialog does (no path tricks, no characters a file system rejects).
/// </summary>
public sealed class E2Scripts
{
	public const string Root = "expression2";
	public const string Extension = ".txt";
	readonly IScriptStore store;

	public E2Scripts( IScriptStore store ) { this.store = store; }

	/// <summary>A safe file name for the script: separators and illegal characters become '_', the .txt extension is added.</summary>
	public static string CleanName( string name )
	{
		var chars = ( name ?? "" ).Trim().Select( c => c < 32 || "\\/:*?\"<>|".IndexOf( c ) >= 0 ? '_' : c ).ToArray();
		var clean = new string( chars ).Trim( '.', ' ' );
		if ( clean.EndsWith( Extension, StringComparison.OrdinalIgnoreCase ) ) clean = clean.Substring( 0, clean.Length - Extension.Length ).TrimEnd( '.', ' ' );
		return clean.Length == 0 ? "" : clean + Extension;
	}

	/// <summary>The store path of a script in a folder ("" is the root); null when the name or folder is not usable.</summary>
	public static string? PathOf( string folder, string name )
	{
		var file = CleanName( name );
		if ( file.Length == 0 ) return null;
		var parts = ( folder ?? "" ).Split( new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries );
		if ( parts.Any( p => p == ".." || p == "." ) ) return null;
		return string.Join( "/", new[] { Root }.Concat( parts ).Append( file ) );
	}

	/// <summary>The browser rows: folders first (A to Z) then scripts, folders expanded when listed in <paramref name="open"/>.</summary>
	public List<ScriptEntry> List( ISet<string> open, string filter = "" )
	{
		var rows = new List<ScriptEntry>();
		Walk( Root, "", 0, open, filter ?? "", rows );
		return rows;
	}

	void Walk( string dir, string rel, int depth, ISet<string> open, string filter, List<ScriptEntry> rows )
	{
		bool filtering = filter.Length > 0;
		foreach ( var d in store.FindDirectories( dir ).OrderBy( x => x, StringComparer.OrdinalIgnoreCase ) )
		{
			var path = rel.Length == 0 ? d : rel + "/" + d;
			var sub = new List<ScriptEntry>();
			if ( open.Contains( path ) || filtering ) Walk( dir + "/" + d, path, depth + 1, open, filter, sub );
			if ( filtering && sub.Count == 0 ) continue;
			rows.Add( new ScriptEntry( d, path, true, depth ) );
			rows.AddRange( sub );
		}
		foreach ( var f in store.FindFiles( dir ).Where( f => f.EndsWith( Extension, StringComparison.OrdinalIgnoreCase ) ).OrderBy( x => x, StringComparer.OrdinalIgnoreCase ) )
		{
			if ( filtering && f.IndexOf( filter, StringComparison.OrdinalIgnoreCase ) < 0 ) continue;
			rows.Add( new ScriptEntry( f.Substring( 0, f.Length - Extension.Length ), rel.Length == 0 ? f : rel + "/" + f, false, depth ) );
		}
	}

	public string? Load( string relPath ) => store.FileExists( Root + "/" + relPath ) ? store.ReadAllText( Root + "/" + relPath ) : null;

	/// <summary>Saves under folder/name; returns the relative path, or null when the name is unusable.</summary>
	public string? Save( string folder, string name, string code )
	{
		var path = PathOf( folder, name );
		if ( path is null ) return null;
		var dir = path.Substring( 0, path.LastIndexOf( '/' ) );
		store.CreateDirectory( dir );
		store.WriteAllText( path, code );
		return path.Substring( Root.Length + 1 );
	}

	public bool Delete( string relPath )
	{
		var p = Root + "/" + relPath;
		if ( !store.FileExists( p ) ) return false;
		store.DeleteFile( p );
		return true;
	}

	public bool Exists( string folder, string name ) => PathOf( folder, name ) is { } p && store.FileExists( p );

	/// <summary>The @name of the script, the editor's tab title ("" when none).</summary>
	public static string ScriptName( string code )
	{
		foreach ( var raw in code.Split( '\n' ) )
		{
			var line = raw.Trim();
			if ( line.StartsWith( "@name", StringComparison.Ordinal ) ) return line.Substring( 5 ).Trim();
			if ( line.Length > 0 && !line.StartsWith( "@" ) && !line.StartsWith( "#" ) ) break;
		}
		return "";
	}

	/// <summary>The starting text of "New Expression".</summary>
	public const string NewScript = "@name \n@inputs \n@outputs \n@persist \n@trigger \n\n";
}
