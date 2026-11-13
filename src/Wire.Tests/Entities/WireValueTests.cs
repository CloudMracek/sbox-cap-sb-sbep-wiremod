using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class WireValueTests
{
	[Fact]
	public void ParsesEachTypeAndFlagsBadValues()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var v = Dev.Own( new WireValue( w ), p );
		Assert.Equal( "gmod_wire_value", v.ClassName );
		v.Setup( new List<ValueEntry>
		{
			new( "number", "3.5" ), new( "vector", "1, 2,3" ), new( "STRING", "a\\nb" ), new( "VECTOR2", "x" ), new( "ANGLE", " 10 ,20,30 " ), new( "bogus", "1" ),
		} );
		Assert.Equal( 3.5, Dev.N( v, "1" ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), Dev.Out( v, "2" ) );
		Assert.Equal( "a\nb", Dev.Out( v, "3" ) );
		Assert.Equal( new double[] { 0, 0 }, (double[])Dev.Out( v, "4" ) );
		Assert.Equal( new Ang( 10, 20, 30 ), Dev.Out( v, "5" ) );
		Assert.Equal( "INVALID TYPE SPECIFIED", Dev.Out( v, "6" ) );
		Assert.Equal( "1 [NORMAL]: 3.5\n2 [VECTOR]: 1, 2,3\n3 [STRING]: a\\nb\n4 [VECTOR2]: x\n5 [ANGLE]:  10 ,20,30 \n6 [STRING]: *ERROR*", v.OverlayText );
		Assert.Equal( new[] { "Constant Value: Unable to parse value 'x' as type 'VECTOR2'.", "Constant Value: Invalid type 'BOGUS' specified." }, p.Notifies.ConvertAll( n => n.Text ) );
	}

	[Fact]
	public void LegacyValuesAreNamedValueN()
	{
		var w = new WireWorld();
		var v = new WireValue( w );
		v.SetupLegacy( new[] { "vector:1,2,3", "7", "string:hi" } );
		Assert.Equal( new Vec3( 1, 2, 3 ), Dev.Out( v, "Value1" ) );
		Assert.Equal( 7.0, Dev.N( v, "Value2" ) );
		Assert.Equal( "hi", Dev.Out( v, "Value3" ) );
	}

	[Fact]
	public void ReadCellReturnsOnlyNumbers()
	{
		var w = new WireWorld();
		var v = new WireValue( w );
		v.Setup( new List<ValueEntry> { new( "NORMAL", "4" ), new( "STRING", "s" ) } );
		Assert.Equal( 4.0, v.ReadCell( 0.7 ) );
		Assert.Equal( 0.0, v.ReadCell( 1 ) );
	}

	[Fact]
	public void EmptyListNotifiesAndKeepsPorts()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var v = Dev.Own( new WireValue( w ), p );
		v.Setup( new List<ValueEntry>() );
		Assert.Equal( "Constant Value: No values found!", p.Notifies[0].Text );
		Assert.True( v.Outputs!.ContainsKey( "Out" ) );
	}
}

public class WireTextTests
{
	[Theory]
	[InlineData( "a\\tb", "a\tb" )]
	[InlineData( "\\65\\066x", "AB" + "x" )]
	[InlineData( "\\x41z", "Az" )]
	[InlineData( "\\q", "\\q" )]
	[InlineData( "\\999", "\\999" )]
	[InlineData( "end\\", "end\\" )]
	[InlineData( "\\u{48}i", "Hi" )]
	public void ParseEscapes( string input, string expected ) => Assert.Equal( expected, WireText.ParseEscapes( input ) );
}
