using System.Linq;
using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

// Expectations worked out by hand from base/preprocessor.lua.
public class PreProcessorTests
{
	static (PPDirectives Dirs, string Code, PreProcessor Self) Run( string code )
	{
		var (ok, dirs, outCode, self) = PreProcessor.Execute( code, new FakeRegistry() );
		Assert.True( ok, string.Join( "; ", self.Errors.Select( e => e.Display() ) ) );
		return (dirs, outCode, self);
	}

	static E2Error Fail( string code )
	{
		var (ok, _, _, self) = PreProcessor.Execute( code, new FakeRegistry() );
		Assert.False( ok );
		return self.Errors[0];
	}

	// Original: "A.B" adds the name A but fails before ParsePorts fills types/columns/lines, so handleIO sees
	// lines[3] == nil and raises the differing-types error with Trace.new(nil, nil, nil, nil). Found by tools/e2diff.
	[Fact]
	public void DuplicateNameWithBrokenDeclarationRaisesErrorWithNilTrace()
	{
		var (ok, _, _, self) = PreProcessor.Execute( "@inputs A:number B:string A.B", new FakeRegistry() );
		Assert.False( ok );
		Assert.Equal( "Variable declaration (A.B) contains invalid characters", self.Errors[0].Message );
		var e = self.Errors.Single( x => x.Message == "Directive (@inputs) contains multiple definitions of the same variable with differing types" );
		Assert.True( e.Trace!.Unset );
	}

	[Fact]
	public void DirectivesAreParsedAndBlanked()
	{
		var (d, code, _) = Run( "@name My Chip\n@inputs A B:string [C D]:vector\n@outputs Out:entity\n@persist P:table\n@trigger A\n@strict\nprint(A)" );
		Assert.Equal( "My Chip", d.Name );
		Assert.Equal( new[] { "A", "B", "C", "D" }, d.Inputs.Names );
		Assert.Equal( new string?[] { "n", "s", "v", "v" }, d.Inputs.Types );
		Assert.Equal( "s", d.Inputs.Lookup["B"] );
		Assert.Equal( new[] { "Out" }, d.Outputs.Names );
		Assert.Equal( new string?[] { "e" }, d.Outputs.Types );
		Assert.Equal( new[] { "P" }, d.Persist.Names );
		Assert.Equal( new string?[] { "t" }, d.Persist.Types );
		Assert.False( d.TriggerAll );
		Assert.Contains( "A", d.TriggerNames );
		Assert.True( d.Strict );
		Assert.Equal( "\n\n\n\n\n\nprint(A)", code );
	}

	[Fact]
	public void Defaults()
	{
		var (d, code, _) = Run( "A = 1" );
		Assert.Equal( "", d.Name );
		Assert.True( d.TriggerAll );
		Assert.False( d.Strict );
		Assert.Equal( "A = 1", code );
	}

	[Fact]
	public void CommentsAreRemovedButStringsKept()
	{
		var (_, code, _) = Run( "A = \"#not\" # comment\n#[ block\nstill ]# B = 2" );
		// A block comment's closing line keeps (end - start + 4) spaces in place of the comment, then the rest.
		Assert.Equal( "A = \"#not\" \n\n" + new string( ' ', 10 ) + " B = 2", code );
	}

	[Fact]
	public void NormalTypeIsDeprecated()
	{
		var (d, _, self) = Run( "@inputs A:normal" );
		Assert.Equal( "n", d.Inputs.Types[0] );
		Assert.Equal( "Variable type [normal] is deprecated", Assert.Single( self.Warnings ).Message );
	}

	[Theory]
	[InlineData( "@Name x", "Directive (@Name) must be lowercase" )]
	[InlineData( "@foo", "Unknown directive found (@foo)" )]
	[InlineData( "A = 1\n@name x", "Directive (@name) must appear before code" )]
	[InlineData( "@name a\n@name b", "Directive (@name) must not be specified twice" )]
	[InlineData( "@inputs a", "Variable name (a) must start with an uppercase letter" )]
	[InlineData( "@inputs A:Number", "Variable type [Number] must be lowercase" )]
	[InlineData( "@inputs A:blah", "Unknown variable type [blah]" )]
	[InlineData( "@inputs A A:string", "Directive (@inputs) contains multiple definitions of the same variable with differing types" )]
	[InlineData( "@trigger all\n@trigger none", "Directive (@trigger) conflicts with previous directives" )]
	[InlineData( "#else", "Found #else outside #ifdef/#ifndef block" )]
	[InlineData( "#endif", "Found #endif outside #ifdef/#ifndef block" )]
	[InlineData( "#error Boom", "Boom" )]
	public void Errors( string code, string message )
	{
		Assert.Equal( message, Fail( code ).Message );
	}

	[Fact]
	public void ErrorTraces()
	{
		Assert.Equal( new Trace( 1, 2, 1, 6 ), Fail( "@Name x" ).Trace );
		Assert.Equal( new Trace( 2, 1, 2, 4 ), Fail( "\n@foo" ).Trace );
		// HandlePPCommand: col of '#', through the command name.
		Assert.Equal( new Trace( 1, 1, 1, 7 ), Fail( "#error Boom" ).Trace );
	}

	[Fact]
	public void IfdefSelectsBranchByRegistry()
	{
		var (_, code, _) = Run( "#ifdef print(...)\nA = 1\n#else\nA = 2\n#endif" );
		Assert.Equal( new[] { "", "A = 1", "", "", "" }, code.Split( '\n' ) );

		(_, code, _) = Run( "#ifndef print(...)\nA = 1\n#else\nA = 2\n#endif" );
		Assert.Equal( new[] { "", "", "", "A = 2", "" }, code.Split( '\n' ) );

		(_, code, _) = Run( "#ifdef nope(e)\nA = 1\n#endif" );
		Assert.Equal( new[] { "", "", "" }, code.Split( '\n' ) );
	}

	[Fact]
	public void ErrorInsideDisabledBranchIsIgnored()
	{
		var (_, _, self) = Run( "#ifdef nope()\n#error no\n#warning no\n#endif" );
		Assert.Empty( self.Warnings );
	}

	[Fact]
	public void WarningCommand()
	{
		var (_, _, self) = Run( "#warning Careful" );
		Assert.Equal( "Careful", Assert.Single( self.Warnings ).Message );
	}
}
