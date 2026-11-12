// Runs S&box's code-access check (Sandbox.AccessWalker, the SB500 "Prohibited API" rule) over C# sources,
// the same check the engine runs before it loads game code. The walker is internal, hence reflection.
// Usage: accesscheck <refs.txt> <source dir or .cs file>...   (refs.txt: one assembly path per line)
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

if ( args.Length < 2 ) { Console.Error.WriteLine( "usage: accesscheck <refs.txt> <dir|file.cs>..." ); return 2; }

var refs = File.ReadAllLines( args[0] ).Where( l => l.Trim().Length > 0 ).Select( l => MetadataReference.CreateFromFile( l.Trim() ) ).ToList();
var files = args.Skip( 1 ).SelectMany( p => Directory.Exists( p )
	? Directory.EnumerateFiles( p, "*.cs", SearchOption.AllDirectories ).Where( f => !f.Contains( "/obj/" ) && !f.Contains( "/bin/" ) )
	: new[] { p } ).OrderBy( f => f, StringComparer.Ordinal ).ToList();

var parse = new CSharpParseOptions( LanguageVersion.Preview, preprocessorSymbols: new[] { "SANDBOX", "SERVER" } );
var trees = files.Select( f => CSharpSyntaxTree.ParseText( File.ReadAllText( f ), parse, f ) ).ToList();
var comp = CSharpCompilation.Create( Environment.GetEnvironmentVariable( "ACCESSCHECK_ASSEMBLY" ) ?? "package.local.accesscheck", trees, refs, new CSharpCompilationOptions( OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Disable ) );

var errors = comp.GetDiagnostics().Where( d => d.Severity == DiagnosticSeverity.Error ).ToList();
foreach ( var e in errors.Take( 20 ) ) Console.WriteLine( "compile: " + e );
if ( errors.Count > 0 ) { Console.WriteLine( $"{errors.Count} compile errors; access check needs a binding compilation" ); return 1; }

var asm = typeof( Sandbox.Compiler ).Assembly;
var walkerType = asm.GetType( "Sandbox.AccessWalker", throwOnError: true )!;
var ctor = walkerType.GetConstructors( BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public ).Single();
var diagProp = walkerType.GetProperty( "Diagnostics" )!;

int count = 0;
foreach ( var tree in trees )
{
	var walker = (CSharpSyntaxWalker)ctor.Invoke( new object?[] { comp.GetSemanticModel( tree ), null, null } );
	walker.Visit( tree.GetRoot() );
	foreach ( var d in (IEnumerable<Diagnostic>)diagProp.GetValue( walker )! ) { Console.WriteLine( d ); count++; }
}
Console.WriteLine( $"{files.Count} files, {count} access violations" );
return count == 0 ? 0 : 1;
