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

	/// <summary>
	/// Files that cannot pass here, with the reason. Everything else in the corpus must match upstream's
	/// runE2Test (core/e2tests.lua) verdict.
	/// </summary>
	public static readonly Dictionary<string, string> Skipped = new()
	{
		["compiler/compiler/restrictions/fn_override_pass.txt"] = "print (debug.lua) not ported",
		["compiler/compiler/varargs/override/bad.txt"] = "needs print (debug.lua) to exist; passes spuriously otherwise",
		["compiler/parser/call.txt"] = "print (debug.lua) not ported",
		["compiler/parser/events.txt"] = "tick event (timer.lua) not ported",
		["compiler/parser/foreach.txt"] = "array iteration (array.lua) not ported",
		["compiler/parser/index.txt"] = "array indexing (array.lua) not ported",
		["compiler/parser/ops.txt"] = "bitwise operators (bitwise.lua) not ported",
		["compiler/preprocessor/commands/ifdef.txt"] = "#ifdef print(...) needs debug.lua",
		["compiler/preprocessor/commands/ifndef.txt"] = "#ifndef print(...) needs debug.lua",
		["regressions/1975.txt"] = "vector.lua not ported",
		["regressions/2420.txt"] = "angle.lua not ported",
		["regressions/2803.txt"] = "table iteration (table.lua) not ported",
		["regressions/2876.txt"] = "angle.lua not ported",
		["regressions/2958.txt"] = "soundDuration (sound.lua) not ported",
		["regressions/3195.txt"] = "table.lua not ported",
		["regressions/3325.txt"] = "vector.lua not ported",
		["runtime/base/if.txt"] = "vector.lua not ported",
		["runtime/base/loops/for.txt"] = "print (debug.lua) not ported",
		["runtime/base/loops/foreach.txt"] = "array.lua not ported",
		["runtime/base/operators.txt"] = "bitwise.lua not ported",
		["runtime/base/scoping.txt"] = "array.lua not ported",
		["runtime/base/stringcall/builtins.txt"] = "print (debug.lua) not ported",
		["runtime/base/stringcall/userfunctions.txt"] = "array.lua not ported",
		["runtime/base/switch.txt"] = "vector.lua not ported",
		["runtime/base/userfunctions/functions.txt"] = "array.lua not ported",
		["runtime/base/userfunctions/functions_const.txt"] = "array.lua not ported",
		["runtime/base/userfunctions/methods.txt"] = "array.lua not ported",
		["runtime/base/userfunctions/methods_const.txt"] = "array.lua not ported",
		["runtime/base/userfunctions/variadic.txt"] = "table.lua not ported",
		["runtime/libraries/debug.txt"] = "debug.lua / vector.lua not ported",
		["runtime/libraries/serialization.txt"] = "serialization.lua not ported",
		["runtime/strict.txt"] = "entity.lua not ported",
		["runtime/types/angle.txt"] = "angle.lua not ported",
		["runtime/types/array.txt"] = "array.lua not ported",
		["runtime/types/array/indexof.txt"] = "array.lua / vector2.lua not ported",
		["runtime/types/entity.txt"] = "entity.lua not ported",
		["runtime/types/number/binary.txt"] = "bitwise.lua not ported",
		["runtime/types/number/index.txt"] = "wirelink.lua not ported",
		["runtime/types/quaternion.txt"] = "quaternion.lua not ported",
		["runtime/types/string.txt"] = "array indexing (array.lua) not ported",
		["runtime/types/table.txt"] = "table.lua not ported",
		["runtime/types/vector.txt"] = "vector.lua not ported",
		["runtime/types/vector2.txt"] = "vector2.lua not ported",
		["runtime/types/vector4.txt"] = "vector2.lua (vec4) not ported",
	};

	/// <summary>
	/// The whole corpus end to end, as core/e2tests.lua's runE2Test: E2Lib.compileScript, then for EXECUTE the
	/// construct hooks, the script and the destruct hooks in a fresh context. The builtins resolved by passing
	/// scripts are written to parity/e2-corpus-coverage.txt for tools/sync-status.py.
	/// </summary>
	[Fact]
	public void CorpusRunsLikeE2Tests()
	{
		var root = FindCorpus();
		if ( root == null ) { output.WriteLine( "corpus not fetched; skipped" ); return; }

		var registry = Wire.E2.E2Registry.Standard;
		var mismatches = new List<string>();
		var covered = new SortedSet<string>( StringComparer.Ordinal );
		int total = 0, passed = 0, skipped = 0;
		foreach ( var file in Directory.EnumerateFiles( root, "*.txt", SearchOption.AllDirectories ).OrderBy( f => f, StringComparer.Ordinal ) )
		{
			if ( file.EndsWith( ".lua.txt", StringComparison.Ordinal ) ) continue;
			var name = Path.GetRelativePath( root, file ).Replace( '\\', '/' );
			total++;
			if ( Skipped.TryGetValue( name, out var why ) ) { skipped++; output.WriteLine( $"SKIP {name}: {why}" ); continue; }

			var code = Encoding.Latin1.GetString( File.ReadAllBytes( file ) );
			var m = Regex.Match( code, @"\A## SHOULD_([A-Za-z0-9]+):([A-Za-z0-9]+)" );
			string should = m.Groups[1].Value, step = m.Groups[2].Value;

			var (ok, err, run, used) = Wire.E2.E2Script.CompileWithUsage( code, registry );
			string? failure = null;
			if ( step == "COMPILE" )
			{
				if ( should == "FAIL" && ok ) failure = "Should have failed to compile";
				else if ( should == "PASS" && !ok ) failure = "compile: " + err;
			}
			else if ( step == "EXECUTE" )
			{
				if ( !ok ) failure = "compile: " + err;
				else
				{
					var (rok, rerr) = run!();
					if ( should == "FAIL" && rok ) failure = "Should have failed to execute";
					else if ( should == "PASS" && !rok ) failure = "execute: " + rerr;
					else if ( !rok ) output.WriteLine( $"{name}: failed as expected: {rerr}" );
				}
			}
			else failure = "unhandled combination " + should + " + " + step;

			if ( failure != null ) { mismatches.Add( $"{name} (SHOULD_{should}:{step}): {failure}" ); continue; }
			passed++;
			if ( used != null )
				foreach ( var f in used )
					if ( f.Header != null ) covered.Add( f.Header );
		}

		output.WriteLine( $"corpus: {total} files, {passed} pass, {mismatches.Count} mismatch, {skipped} skipped" );
		foreach ( var mm in mismatches ) output.WriteLine( "MISMATCH " + mm );

		// root is <repo>/sources/wiremod_wire/data_static/expression2/tests
		var parity = Path.GetFullPath( Path.Combine( root, "..", "..", "..", "..", "..", "parity" ) );
		if ( Directory.Exists( parity ) )
			File.WriteAllText( Path.Combine( parity, "e2-corpus-coverage.txt" ),
				"# e2function headers resolved by corpus scripts that pass (generated by CorpusTests.CorpusRunsLikeE2Tests)\n"
				+ string.Concat( covered.Select( h => h + "\n" ) ) );

		Assert.True( mismatches.Count == 0, string.Join( "\n", mismatches ) );
	}
}
