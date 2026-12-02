using System.Linq;
using Wire.Editor;
using Wire.Menu;
using Xunit;

namespace Wire.Tests.Ui;

public class EditorUiTests
{
	[Fact]
	public void GateGroupsSortedAndNamed()
	{
		var groups = GateMenu.Groups();
		Assert.True( groups.Count > 5 );
		Assert.Equal( groups.Select( g => g.Name ).OrderBy( n => n, System.StringComparer.Ordinal ), groups.Select( g => g.Name ) );
		var logic = groups.First( g => g.Name == "Logic" );
		Assert.Contains( logic.Gates, g => g.Key == "and" );
		Assert.Equal( logic.Gates.Select( g => g.Name ).OrderBy( n => n, System.StringComparer.Ordinal ), logic.Gates.Select( g => g.Name ) );
		Assert.All( groups.SelectMany( g => g.Gates ), g => Assert.False( Wire.Gates.GateActions.Get( g.Key )!.IsBanned ) );
	}

	[Fact]
	public void GateSearchRanksClosestFirst()
	{
		var r = GateMenu.Search( "add" );
		Assert.Contains( r, g => g.Key == "+" || g.Name == "Add" );
		Assert.Equal( r.Select( g => GateMenu.Levenshtein( "add", g.Name.ToLowerInvariant() ) ).OrderBy( d => d ), r.Select( g => GateMenu.Levenshtein( "add", g.Name.ToLowerInvariant() ) ) );
		Assert.Empty( GateMenu.Search( "zzzzqq" ) );
		Assert.Equal( 3, GateMenu.Levenshtein( "kitten", "sitting" ) );
	}

	[Fact]
	public void ModelTabsFollowTheLuaLists()
	{
		Wire.Gmod.GmodWorld.For( Wire.Tests.Space.Sp.W() ).Enter(); // the file level of cl_modelplug.lua fills the lists
		var button = ToolMenuData.Tools.First( t => t.Mode == "wire_button" );
		var tabs = ModelLists.TabsFor( button );
		Assert.Equal( new[] { "Normal", "Small" }, tabs.Select( t => t.Label ) );
		Assert.True( tabs[0].Models.Length > 10 );
		var gates = ModelLists.TabsFor( ToolMenuData.Tools.First( t => t.Mode == "wire_gates" ) );
		Assert.Contains( "models/jaanus/wiretool/wiretool_gate.mdl", gates.Single().Models );
	}

	[Fact]
	public void ModelMapPicksShapeAndName()
	{
		Assert.Equal( ModelMap.Plane, ModelMap.Resolve( "models/hunter/plates/plate1x1.mdl" ).Path );
		var gate = ModelMap.Resolve( "models/jaanus/wiretool/wiretool_gate.mdl" );
		Assert.Equal( "gmod/models/jaanus/wiretool/wiretool_gate.vmdl", gate.Path );
		Assert.Equal( 1f, gate.Scale );
		Assert.Equal( ModelMap.Box, ModelMap.Resolve( "models/not/in/any/addon.mdl" ).Path );
		Assert.Equal( "plate1x1", ModelMap.DisplayName( "models/hunter/plates/plate1x1.mdl" ) );
	}

	[Fact]
	public void HighlightClassesTokens()
	{
		var code = "@name Test\n# comment\nlocal X = 1 + 2\nprint(\"hi\") #[ block ]#\nif (X) { }";
		var lines = E2Syntax.Lines( code );
		Assert.Equal( 5, lines.Count );
		Assert.Equal( HlClass.Directive, lines[0][0].Class );
		Assert.Equal( HlClass.Comment, lines[1][0].Class );
		Assert.Contains( lines[2], s => s.Class == HlClass.Keyword && s.Text == "local" );
		Assert.Contains( lines[2], s => s.Class == HlClass.Variable && s.Text == "X" );
		Assert.Contains( lines[2], s => s.Class == HlClass.Number && s.Text == "1" );
		Assert.Contains( lines[3], s => s.Class == HlClass.Function && s.Text == "print" );
		Assert.Contains( lines[3], s => s.Class == HlClass.String && s.Text == "\"hi\"" );
		Assert.Contains( lines[3], s => s.Class == HlClass.Comment );
		Assert.Contains( lines[4], s => s.Class == HlClass.Keyword && s.Text == "if" );
	}

	[Fact]
	public void ValidateReportsPositions()
	{
		Assert.DoesNotContain( E2Syntax.Validate( "@name ok\nlocal X = 1\nprint(X)" ), d => d.IsError );
		var bad = E2Syntax.Validate( "@name bad\nlocal X = \nprint(X" );
		var err = Assert.Single( bad, d => d.IsError );
		Assert.True( err.Line >= 2 );
		Assert.True( err.Col >= 1 );
		Assert.Contains( "Line " + err.Line, err.Display );
		var undefined = E2Syntax.Validate( "nosuchfunc(1)" );
		Assert.Contains( undefined, d => d.IsError && d.Line == 1 );
	}

	[Fact]
	public void ScriptStoreRoundTrips()
	{
		var scripts = new E2Scripts( new MemoryScriptStore() );
		Assert.Equal( "a_b.txt", E2Scripts.CleanName( "a/b" ) );
		Assert.Equal( "x.txt", E2Scripts.CleanName( "x.txt" ) );
		Assert.Equal( "", E2Scripts.CleanName( " .. " ) );
		Assert.Null( E2Scripts.PathOf( "../etc", "x" ) );
		Assert.Equal( "sub/s.txt", scripts.Save( "sub", "s", "code" ) );
		Assert.Equal( "z.txt", scripts.Save( "", "z", "zz" ) );
		Assert.Equal( "code", scripts.Load( "sub/s.txt" ) );
		var closed = scripts.List( new System.Collections.Generic.HashSet<string>() );
		Assert.Equal( new[] { "sub", "z" }, closed.Select( e => e.Name ) );
		var open = scripts.List( new System.Collections.Generic.HashSet<string> { "sub" } );
		Assert.Equal( new[] { "sub", "s", "z" }, open.Select( e => e.Name ) );
		Assert.Equal( new[] { "s" }, scripts.List( new System.Collections.Generic.HashSet<string>(), "s" ).Where( e => !e.IsFolder ).Select( e => e.Name ) );
		Assert.True( scripts.Delete( "z.txt" ) );
		Assert.Null( scripts.Load( "z.txt" ) );
		Assert.Equal( "My chip", E2Scripts.ScriptName( "# x\n@name My chip\n@inputs A" ) );
	}
}
