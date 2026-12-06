using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace Wire.Tests.Wiremod;

/// <summary>
/// The HL-ZASM compiler (wire/client/hlzasm, translated by tools/lua2cs.py) against the original Lua: hlzasm_golden.json holds what the
/// Lua compiler produced under LuaJIT (tools/hlzasmdiff/golden.py) for the wiremod example programs and the corpus in tools/hlzasmdiff.
/// </summary>
public class HlzasmTests
{
	static string Here( [CallerFilePath] string p = "" ) => Path.GetDirectoryName( p )!;
	static string Repo => Path.GetFullPath( Path.Combine( Here(), "..", "..", ".." ) );
	static string DataStatic => Path.Combine( Repo, "sources", "wiremod_wire", "data_static" );

	readonly ITestOutputHelper o;
	public HlzasmTests( ITestOutputHelper o ) { this.o = o; }

	/// <summary>file.Read("data/..."): data_static, case-insensitive like the GMod filesystem.</summary>
	static string? ReadData( string path )
	{
		var p = path.Replace( '\\', '/' );
		if ( !p.StartsWith( "data/", System.StringComparison.OrdinalIgnoreCase ) ) return null;
		var cur = DataStatic;
		foreach ( var part in p[5..].Split( '/' ) )
		{
			if ( part == "" ) continue;
			if ( !Directory.Exists( cur ) ) return null;
			var hit = Directory.GetFileSystemEntries( cur ).FirstOrDefault( x => string.Equals( Path.GetFileName( x ), part, System.StringComparison.OrdinalIgnoreCase ) );
			if ( hit == null ) return null;
			cur = hit;
		}
		return File.Exists( cur ) ? File.ReadAllText( cur, System.Text.Encoding.Latin1 ) : null;
	}

	static string SourceOf( string name )
	{
		var rel = name.Replace( '/', Path.DirectorySeparatorChar );
		var ex = Path.Combine( DataStatic, rel );
		if ( File.Exists( ex ) ) return File.ReadAllText( ex, System.Text.Encoding.Latin1 );
		return File.ReadAllText( Path.Combine( Repo, "tools", "hlzasmdiff", "corpus", Path.GetFileName( name ) ), System.Text.Encoding.Latin1 );
	}

	[Fact]
	public void MatchesTheOriginalLuaCompiler()
	{
		Lx.FileRead = ReadData;
		var golden = JsonDocument.Parse( File.ReadAllText( Path.Combine( Here(), "hlzasm_golden.json" ) ) ).RootElement;
		var failures = new System.Collections.Generic.List<string>();
		var n = 0;
		foreach ( var g in golden.EnumerateArray() )
		{
			var name = g.GetProperty( "name" ).GetString()!;
			var r = Hlzasm.Compile( SourceOf( name ), name, g.GetProperty( "platform" ).GetString()!, g.GetProperty( "location" ).GetString()! );
			n++;
			if ( g.GetProperty( "ok" ).GetBoolean() != r.Ok ) { failures.Add( name + ": ok " + g.GetProperty( "ok" ) + " vs " + r.Ok + " " + r.Error + "\n" + r.Trace ); continue; }
			if ( !r.Ok )
			{
				var want = g.GetProperty( "error" ).GetString();
				if ( want != r.Error ) failures.Add( name + ": error\n  lua: " + want + "\n  c#:  " + r.Error );
				continue;
			}
			var bytes = g.GetProperty( "bytes" ).EnumerateArray().Select( b => (b[0].GetInt32(), b[1].GetDouble()) ).ToList();
			var got = r.Bytes.Select( b => (b.Key, b.Value) ).ToList();
			// hc_syntax.lua:349 emits the string pool with pairs() over a string-keyed table: Lua leaves that order
			// unspecified (LuaJIT hash order), so the pool layout and the pointers into it may differ. Size must still match.
			if ( name.EndsWith( "udh_test.txt" ) ) { if ( bytes.Count != got.Count ) failures.Add( name + ": size " + bytes.Count + " vs " + got.Count ); continue; }
			if ( !bytes.SequenceEqual( got ) )
			{
				var i = Enumerable.Range( 0, System.Math.Min( bytes.Count, got.Count ) ).FirstOrDefault( k => bytes[k] != got[k], -1 );
				failures.Add( name + ": bytes differ, lua " + bytes.Count + " c# " + got.Count + ", first difference at index " + i
					+ ( i >= 0 ? " lua " + bytes[i] + " c# " + got[i] : "" )
					+ " | all diffs: " + string.Join( " ", Enumerable.Range( 0, System.Math.Min( bytes.Count, got.Count ) ).Where( k => bytes[k] != got[k] ).Take( 40 ).Select( k => k + ":" + bytes[k].Item2 + "/" + got[k].Item2 ) ) );
			}
		}
		foreach ( var f in failures ) o.WriteLine( f );
		Assert.True( failures.Count == 0, failures.Count + " of " + n + " differ:\n" + string.Join( "\n", failures.Take( 8 ) ) );
	}
}
