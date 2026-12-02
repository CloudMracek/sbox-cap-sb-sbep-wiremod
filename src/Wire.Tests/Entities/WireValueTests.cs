using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

/// <summary>lua/entities/gmod_wire_value.lua, through the engine path (registry device + translated entity).</summary>
public class WireValueTests
{
	static (WireEntDevice D, GmodWireValue E) Make( WireWorld w, object? value, IGamePlayer? owner = null )
	{
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_value", new Dictionary<string, object> { ["value"] = value! }, owner )!;
		return (d, Assert.IsType<GmodWireValue>( d.Scripted ));
	}

	[Fact]
	public void ParsesEachTypeAndFlagsBadValues()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var rows = new List<ValueEntry>
		{
			new( "number", "3.5" ), new( "vector", "1, 2,3" ), new( "STRING", "a\\nb" ), new( "VECTOR2", "x" ), new( "ANGLE", " 10 ,20,30 " ), new( "bogus", "1" ),
			new( "VECTOR4", "1,2,3,4" ),
		};
		var (v, e) = Make( w, rows, p );
		Assert.Equal( "gmod_wire_value", v.ClassName );
		Assert.Equal( "Value", v.WireDebugName );
		Assert.Equal( 3.5, Dev.N( v, "1" ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), Dev.Out( v, "2" ) );
		Assert.Equal( "a\nb", Dev.Out( v, "3" ) );
		Assert.Equal( new double[] { 0, 0 }, (double[])Dev.Out( v, "4" ) );
		Assert.Equal( new Ang( 10, 20, 30 ), Dev.Out( v, "5" ) );
		Assert.Equal( "INVALID TYPE SPECIFIED", Dev.Out( v, "6" ) );
		Assert.Equal( new double[] { 1, 2, 3, 4 }, (double[])Dev.Out( v, "7" ) );
		Assert.False( v.Outputs!.ContainsKey( "Out" ) );
		Assert.Equal( "1 [NORMAL]: 3.5\n2 [VECTOR]: 1, 2,3\n3 [STRING]: a\\nb\n4 [VECTOR2]: x\n5 [ANGLE]:  10 ,20,30 \n6 [STRING]: *ERROR*\n7 [VECTOR4]: 1,2,3,4", v.OverlayText );
		Assert.Equal( new[] { "Constant Value: Unable to parse value 'x' as type 'VECTOR2'.", "Constant Value: Invalid type 'BOGUS' specified." }, p.Notifies.ConvertAll( n => n.Text ) );
		// v.DataType = string.upper( v.DataType ): the rows the entity keeps (and the tool copies) are upper-cased in place
		Assert.Equal( "NORMAL", rows[0].DataType );
		Assert.Same( rows, e.value );
	}

	[Fact]
	public void LegacyValuesAreNamedValueN()
	{
		var w = new WireWorld();
		var (v, e) = Make( w, new List<object> { "vector:1,2,3", "7", "string:hi" } );
		Assert.True( e.LegacyOutputs );
		Assert.Equal( new Vec3( 1, 2, 3 ), Dev.Out( v, "Value1" ) );
		Assert.Equal( 7.0, Dev.N( v, "Value2" ) );
		Assert.Equal( "hi", Dev.Out( v, "Value3" ) );
	}

	[Fact]
	public void ReadCellReturnsOnlyNumbers()
	{
		var w = new WireWorld();
		var (v, _) = Make( w, new List<ValueEntry> { new( "NORMAL", "4" ), new( "STRING", "s" ) } );
		Assert.True( v.HasReadCell );
		Assert.Equal( 4.0, v.ReadCell( 0.7 ) );
		Assert.Equal( 0.0, v.ReadCell( 1 ) );
		Assert.Equal( 0.0, v.ReadCell( 5 ) );
	}

	[Fact]
	public void EmptyListNotifiesAndKeepsPorts()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (v, _) = Make( w, new List<ValueEntry>(), p );
		Assert.Equal( "Constant Value: No values found!", p.Notifies[0].Text );
		Assert.True( v.Outputs!.ContainsKey( "Out" ) );
	}

	[Fact]
	public void DupeKeepsTheValueTableAndPastesIt()
	{
		var w = new WireWorld();
		var (v, _) = Make( w, new List<ValueEntry> { new( "NORMAL", "2" ), new( "VECTOR", "1,1,1" ) } );
		var copy = v.Settings;
		var rows = Assert.IsAssignableFrom<IReadOnlyList<ValueEntry>>( copy["value"] );
		Assert.Equal( 2, rows.Count );
		var (pasted, _) = Make( w, copy["value"] );
		Assert.Equal( 2.0, Dev.N( pasted, "1" ) );
		Assert.Equal( new Vec3( 1, 1, 1 ), Dev.Out( pasted, "2" ) );
	}

	[Fact]
	public void ToolUpdateReSetsUpTheSameEntity()
	{
		var w = new WireWorld();
		var (v, e) = Make( w, new List<ValueEntry> { new( "NORMAL", "2" ) } );
		v.ApplySettings( new Dictionary<string, object> { ["value"] = new List<ValueEntry> { new( "STRING", "x" ), new( "NORMAL", "8" ) } } );
		Assert.Same( e, v.Scripted );
		Assert.Equal( "x", Dev.Out( v, "1" ) );
		Assert.Equal( 8.0, Dev.N( v, "2" ) );
		Assert.Equal( "1 [STRING]: x\n2 [NORMAL]: 8", v.OverlayText );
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
