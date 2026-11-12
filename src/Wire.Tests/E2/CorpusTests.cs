using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Wire.E2;
using Xunit;
using Xunit.Abstractions;

namespace Wire.Tests.E2;

/// <summary>
/// Runs the front end over upstream's data_static/expression2/tests corpus (fetched into sources/ by
/// tools/fetch-sources.sh). Headers are read as core/e2tests.lua does: ^## SHOULD_(%w+):(%w+).
/// </summary>
public class CorpusTests
{
	readonly ITestOutputHelper output;
	public CorpusTests( ITestOutputHelper output ) => this.output = output;

	static string? FindCorpus()
	{
		for ( var dir = new DirectoryInfo( AppContext.BaseDirectory ); dir != null; dir = dir.Parent )
		{
			var p = Path.Combine( dir.FullName, "sources", "wiremod_wire", "data_static", "expression2", "tests" );
			if ( Directory.Exists( p ) ) return p;
		}
		return null;
	}

	sealed record Case( string Name, string Should, string Step, E2ParseResult Result );

	static List<Case> Run( string root, string sub )
	{
		var dir = Path.Combine( root, sub );
		var cases = new List<Case>();
		foreach ( var file in Directory.EnumerateFiles( dir, "*.txt", SearchOption.AllDirectories ).OrderBy( f => f, StringComparer.Ordinal ) )
		{
			// e2tests.lua runs "*.lua.txt" files as Lua, not E2.
			if ( file.EndsWith( ".lua.txt", StringComparison.Ordinal ) ) continue;

			// E2 code is a byte string: one char per byte.
			var code = Encoding.Latin1.GetString( File.ReadAllBytes( file ) );
			var m = Regex.Match( code, @"\A## SHOULD_([A-Za-z0-9]+):([A-Za-z0-9]+)" );
			Assert.True( m.Success, $"{file}: no ## SHOULD_ header" );

			var name = Path.GetRelativePath( root, file ).Replace( '\\', '/' );
			cases.Add( new Case( name, m.Groups[1].Value, m.Groups[2].Value, E2Frontend.Parse( code, new FakeRegistry() ) ) );
		}
		return cases;
	}

	static string Describe( E2ParseResult r ) => r.Ok ? "accepted" : "rejected: " + r.Error!.Display();

	/// <summary>
	/// compiler/parser and compiler/preprocessor test the front end, so the upstream COMPILE expectation must
	/// hold exactly: PASS parses, FAIL is rejected.
	/// </summary>
	[Theory]
	[InlineData( "compiler/parser" )]
	[InlineData( "compiler/preprocessor" )]
	public void FrontEndCorpusMatchesUpstream( string sub )
	{
		var root = FindCorpus();
		if ( root == null ) { output.WriteLine( "corpus not fetched; skipped" ); return; }

		var cases = Run( root, sub );
		Assert.NotEmpty( cases );
		var mismatches = new List<string>();
		foreach ( var c in cases )
		{
			Assert.Equal( "COMPILE", c.Step );
			bool expectOk = c.Should == "PASS";
			output.WriteLine( $"{c.Name}: SHOULD_{c.Should} -> {Describe( c.Result )}" );
			if ( c.Result.Ok != expectOk ) mismatches.Add( $"{c.Name}: SHOULD_{c.Should} but {Describe( c.Result )}" );
		}

		output.WriteLine( $"{sub}: {cases.Count} files, {cases.Count - mismatches.Count} as expected" );
		Assert.True( mismatches.Count == 0, string.Join( "\n", mismatches ) );
	}

	/// <summary>
	/// The other folders test the compiler and runtime. Everything upstream expects to compile (PASS:*, and
	/// FAIL:EXECUTE) must at least parse; files expected to fail compiling may go either way and are logged.
	/// </summary>
	[Theory]
	[InlineData( "runtime" )]
	[InlineData( "regressions" )]
	[InlineData( "compiler/compiler" )]
	public void CompilerCorpusParses( string sub )
	{
		var root = FindCorpus();
		if ( root == null ) { output.WriteLine( "corpus not fetched; skipped" ); return; }

		var cases = Run( root, sub );
		Assert.NotEmpty( cases );
		var mismatches = new List<string>();
		int mustParse = 0, failAccepted = 0, failRejected = 0;
		foreach ( var c in cases )
		{
			bool shouldCompile = !(c.Should == "FAIL" && c.Step == "COMPILE");
			output.WriteLine( $"{c.Name}: SHOULD_{c.Should}:{c.Step} -> {Describe( c.Result )}" );
			if ( shouldCompile )
			{
				mustParse++;
				if ( !c.Result.Ok ) mismatches.Add( $"{c.Name}: {Describe( c.Result )}" );
			}
			else if ( c.Result.Ok ) failAccepted++;
			else failRejected++;
		}

		output.WriteLine( $"{sub}: {cases.Count} files; {mustParse} expected to compile, {mustParse - mismatches.Count} parse; "
			+ $"{failAccepted + failRejected} expected to fail compiling: {failAccepted} accepted by the front end (fail later, in the compiler), {failRejected} rejected" );
		Assert.True( mismatches.Count == 0, string.Join( "\n", mismatches ) );
	}
}
