// Generates C# from S&box .razor files with the engine's own RazorProcessor,
// the same call Sandbox.Compiling makes, so the result can be built with plain dotnet.
// Usage: razorgen <codeDir> <outDir> <rootNamespace>
var (codeDir, outDir, rootNs) = (Path.GetFullPath( args[0] ), args[1], args[2]);
Directory.CreateDirectory( outDir );
foreach ( var f in Directory.GetFiles( outDir, "*.razor.g.cs" ) ) File.Delete( f );
int n = 0;
foreach ( var file in Directory.EnumerateFiles( codeDir, "*.razor", SearchOption.AllDirectories ) )
{
	var local = Path.GetRelativePath( codeDir, file ).Replace( '\\', '/' );
	var code = Sandbox.Razor.RazorProcessor.GenerateFromSource( File.ReadAllText( file ), local, rootNs, true );
	File.WriteAllText( Path.Combine( outDir, local.Replace( '/', '_' ) + ".g.cs" ), code );
	n++;
}
Console.WriteLine( $"razorgen: {n} files" );
