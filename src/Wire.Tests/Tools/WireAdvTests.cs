using System.Collections.Generic;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class WireAdvTests
{
	sealed class E
	{
		public string Class = "x";
		public AdvPort[] In = new AdvPort[0], Out = new AdvPort[0];
	}

	static WireAdvSession<E> Mk() => new( e => e.In, e => e.Out, e => e.Class );
	static E Dst() => new() { Class = "dst", In = new[] { new AdvPort( "A", "NORMAL" ), new AdvPort( "B", "STRING" ), new AdvPort( "C", "NORMAL" ) } };
	static E Src() => new() { Class = "src", Out = new[] { new AdvPort( "X", "STRING" ), new AdvPort( "Out", "NORMAL" ), new AdvPort( "Y", "ARRAY" ) } };

	[Fact]
	public void SelectInputThenOutputUploadsOneWiring()
	{
		var s = Mk(); var d = Dst(); var o = Src();
		s.Think( d, false );
		s.LeftClick( d, Vec3.Zero, false, false );
		Assert.Equal( 1, s.Stage );
		s.LeftClick( o, Vec3.Zero, false, false ); // stage 1 -> 2
		Assert.Equal( 2, s.Stage );
		Assert.Equal( 1, s.Index ); // first output of the input's type (NORMAL)
		s.LeftClick( null, Vec3.Zero, false, false );
		var up = s.Think( null, false );
		Assert.NotNull( up );
		var w = Assert.Single( up! );
		Assert.Equal( ("A", "Out"), (w.InputName, w.OutputName) );
		Assert.Same( o, w.OutputEnt );
		Assert.Equal( 0, s.Stage );
		Assert.Empty( s.Wiring );
	}

	[Fact]
	public void WheelAndRightClickWalkTheInputs()
	{
		var s = Mk(); var d = Dst();
		s.Think( d, false );
		Assert.True( s.Scroll( d, 1 ) ); Assert.Equal( 1, s.Index );
		s.RightClick( d, Vec3.Zero ); Assert.Equal( 2, s.Index );
		s.Scroll( d, 1 ); Assert.Equal( 0, s.Index );
		s.Scroll( d, -1 ); Assert.Equal( 2, s.Index );
		s.LeftClick( d, Vec3.Zero, false, false );
		Assert.Equal( "C", s.Wiring[0].InputName );
	}

	[Fact]
	public void ShiftSelectsSeveralAndSecondPickCancels()
	{
		var s = Mk(); var d = Dst();
		s.Think( d, true );
		s.LeftClick( d, Vec3.Zero, true, false );
		Assert.Equal( 0, s.Stage ); // shift keeps picking inputs
		s.Scroll( d, 1 );
		s.LeftClick( d, Vec3.Zero, true, false );
		Assert.Equal( 2, s.Wiring.Count );
		s.Scroll( d, -1 );
		s.LeftClick( d, Vec3.Zero, true, false ); // A again: cancels it
		Assert.Single( s.Wiring );
		s.Think( d, false );
		Assert.Equal( 1, s.Stage ); // releasing shift moves on
	}

	[Fact]
	public void TypeMismatchIsReportedAndOnlyMatchingAreWired()
	{
		var s = Mk(); var d = Dst(); var o = Src();
		s.Think( d, true );
		s.LeftClick( d, Vec3.Zero, true, true ); // alt: all inputs
		Assert.Equal( 3, s.Wiring.Count );
		s.Think( o, false );
		s.LeftClick( o, Vec3.Zero, false, false );
		s.Scroll( o, -1 ); // X (STRING)
		Assert.Equal( 0, s.Index );
		s.LeftClick( null, Vec3.Zero, false, false );
		var up = s.Think( null, false )!;
		var b = Assert.Single( up ); // the two NORMAL inputs have no wire to a STRING output
		Assert.Equal( ("B", "X"), (b.InputName, b.OutputName) );
		Assert.Contains( s.Messages, m => m.StartsWith( "The type did not match for 2" ) );
	}

	[Fact]
	public void AltAutoWiresByNameThenSingleType()
	{
		var s = Mk(); var d = Dst(); var o = Src();
		o.Out = new[] { new AdvPort( "B", "STRING" ), new AdvPort( "Q", "NORMAL" ), new AdvPort( "Z", "VECTOR" ) };
		s.Think( d, true );
		s.LeftClick( d, Vec3.Zero, true, true );
		s.Think( o, false );
		s.LeftClick( o, Vec3.Zero, false, false );
		s.LeftClick( null, Vec3.Zero, false, true );
		var up = s.Think( null, false )!;
		Assert.Equal( "B", up.Find( w => w.InputName == "B" )!.OutputName );
		Assert.Equal( "Q", up.Find( w => w.InputName == "A" )!.OutputName ); // single NORMAL output
		Assert.Equal( "Q", up.Find( w => w.InputName == "C" )!.OutputName );
	}

	[Fact]
	public void SingleOutputWiresAtOnceAndWirepointsAreKept()
	{
		var s = Mk(); var d = Dst(); var o = new E { Out = new[] { new AdvPort( "v", "NORMAL" ) } };
		s.Think( d, false );
		s.LeftClick( d, Vec3.Zero, false, false );
		s.RightClick( o, new Vec3( 1, 2, 3 ) );
		Assert.Single( s.Wiring[0].Nodes );
		Assert.True( s.UndoWirepoint() );
		s.RightClick( o, new Vec3( 1, 2, 3 ) );
		s.LeftClick( o, Vec3.Zero, false, false );
		var up = s.Think( null, false )!;
		Assert.Equal( "v", up[0].OutputName );
		Assert.Single( up[0].Nodes );
	}

	[Fact]
	public void ReloadUnlinksSelectedInputThenCancels()
	{
		var s = Mk(); var d = Dst();
		s.Think( d, false );
		s.Scroll( d, 1 );
		var r = s.Reload( d, false, false );
		Assert.Equal( WireAdvSession<E>.ReloadKind.Unwire, r.Kind );
		Assert.Equal( new[] { "B" }, r.Names );
		Assert.Equal( 3, s.Reload( d, false, true ).Names.Length );
		Assert.Equal( WireAdvSession<E>.ReloadKind.RemoveSpecialOutputs, s.Reload( d, true, false ).Kind );
		s.LeftClick( d, Vec3.Zero, false, false );
		Assert.Equal( WireAdvSession<E>.ReloadKind.Cancel, s.Reload( d, false, false ).Kind );
		Assert.Equal( 0, s.Stage );
		Assert.Empty( s.Wiring );
	}

	[Fact]
	public void IndexIsRememberedPerEntityAndClass()
	{
		var s = Mk(); var a = Dst(); var b = Dst();
		s.Think( a, false );
		s.Scroll( a, 1 ); s.Scroll( a, 1 );
		s.Think( b, false ); // leaving a stores 2 for a and the class
		Assert.Equal( 2, s.Index );
		s.Think( null, false );
		s.Think( a, false );
		Assert.Equal( 2, s.Index );
	}

	[Fact]
	public void HudListsInputsWithSelectedRowAndDescription()
	{
		var s = Mk();
		var d = new E { Class = "dst", In = new[] { new AdvPort( "A", "NORMAL", "first\nsecond" ), new AdvPort( "B", "STRING", null, true ) } };
		s.Think( d, false );
		var m = s.BuildHud( d, false, 1920, 1080 );
		Assert.NotNull( m.Inputs ); Assert.Null( m.Outputs ); Assert.Null( m.Selected );
		Assert.Equal( AdvHighlight.Green, m.Inputs!.Rows[0].Highlight );
		Assert.Equal( new[] { "first", "second" }, m.Inputs.Rows[0].Desc );
		Assert.Equal( "B [STRING]", m.Inputs.Rows[1].Name );
		Assert.True( m.Inputs.Rows[1].Wired );
		Assert.Equal( 24, m.Inputs.FontSize );
		s.LeftClick( d, Vec3.Zero, true, false ); // shift: stay at stage 0
		m = s.BuildHud( d, false, 1920, 1080 );
		Assert.Equal( AdvHighlight.PickedCurrent, m.Inputs!.Rows[0].Highlight );
		Assert.Equal( "A", m.Selected!.Rows[0].Name );
	}

	[Fact]
	public void HudOutputsGreyOutTypesNothingPickedCanTake()
	{
		var s = Mk(); var d = Dst(); var o = Src();
		s.Think( d, false );
		s.LeftClick( d, Vec3.Zero, false, false );
		s.LeftClick( o, Vec3.Zero, false, false );
		var m = s.BuildHud( null, false, 1920, 1080 );
		Assert.Equal( 2, m.Stage );
		Assert.Null( m.Inputs );
		Assert.True( m.Outputs!.Rows[0].Blocked ); // STRING output, NORMAL input picked
		Assert.False( m.Outputs.Rows[1].Blocked );
		Assert.Equal( AdvHighlight.Green, m.Outputs.Rows[1].Highlight );
	}

	[Fact]
	public void WirelinkInputOffersCreateWirelinkOutput()
	{
		var s = Mk();
		var d = new E { Class = "dst", In = new[] { new AdvPort( "Link", "WIRELINK" ) } };
		var o = new E { Class = "src", Out = new[] { new AdvPort( "X", "NORMAL" ) } };
		s.Think( d, false );
		s.LeftClick( d, Vec3.Zero, false, false );
		Assert.Contains( s.Listed( o ), p => p.Name == "Create Wirelink" );
	}

	[Fact]
	public void FontFitsLargestThatFits()
	{
		Assert.Equal( 24, WireAdvSession<E>.FitFont( 5, 1048 ) );
		Assert.Equal( 14, WireAdvSession<E>.FitFont( 500, 1048 ) );
		Assert.True( WireAdvSession<E>.FitFont( 40, 1048 ) < 24 );
	}
}

public class WireDebuggerHudTests
{
	[Fact]
	public void FormatsPortValuesAsDebuggerlib()
	{
		Assert.Equal( "1.500", WireDebuggerHud.FormatPort( "NORMAL", 1.5, false ) );
		Assert.Equal( "\"hi\"", WireDebuggerHud.FormatPort( "STRING", "hi", false ) );
		Assert.Equal( "(1.0,2.0,3.0)", WireDebuggerHud.FormatPort( "VECTOR", new Vec3( 1, 2, 3 ), false ) );
		Assert.Equal( "WIRELINK", WireDebuggerHud.FormatPort( "WIRELINK", null, false ) );
	}

	[Fact]
	public void LayoutIndentsContinuationLinesAndAlternatesColour()
	{
		var l = WireDebuggerHud.Build( new[] { "a (1) - \nIN: \nx:1.000\n", "b (2) - No info" }, true, s => s.Length * 6 );
		Assert.Equal( 4, l.LineCount );
		Assert.Equal( 17, l.Entries[0].Lines[1].X );
		Assert.Equal( 42, l.Entries[0].Lines[2].X );
		Assert.False( l.Entries[0].Alt ); Assert.True( l.Entries[1].Alt );
	}
}
