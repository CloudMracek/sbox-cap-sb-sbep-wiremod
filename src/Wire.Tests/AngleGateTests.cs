using System;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

[Xunit.Collection( "GlobalLabelSetting" )]
public class AngleGateTests
{
	static Ang Ang( double p, double y, double r ) => new( p, y, r );
	static string Lbl( string key, object o, params object[] a ) => GateActions.Get( key )!.Label!( o, a );

	static void Near( Vec3 expected, object actual )
	{
		var v = (Vec3)actual;
		Assert.Equal( expected.X, v.X, 12 );
		Assert.Equal( expected.Y, v.Y, 12 );
		Assert.Equal( expected.Z, v.Z, 12 );
	}

	[Fact]
	public void AllInAngleCategory()
	{
		foreach ( var key in new[] { "angle_add", "angle_clampa" } )
			Assert.Equal( "Angle", GateActions.Get( key )!.Group );
	}

	[Fact]
	public void Add()
	{
		var h = new GateHarness( "angle_add" ).Set( "A", Ang( 1, 2, 3 ) ).Set( "B", Ang( 10, 20, 30 ) ).Set( "D", Ang( 100, 0, 0 ) );
		Assert.Equal( Ang( 111, 22, 33 ), h.Out() );
		Assert.Equal( "Addition\nAddition = (111,22,33)", h.Gate.OverlayText );
	}

	[Theory]
	[InlineData( "angle_sub", 5, 5, 5, 1, 2, 3, 4, 3, 2 )]
	[InlineData( "angle_mul", 2, 3, 4, 5, 6, 7, 10, 18, 28 )]
	[InlineData( "angle_divide", 10, 20, 30, 2, 4, -5, 5, 5, -6 )]
	[InlineData( "angle_divide", 10, 20, 30, 0, 0, 0, 0, 0, 0 )]
	[InlineData( "angle_divide", 10, -20, 30, 0, 1, 1, double.PositiveInfinity, -20, 30 )]
	[InlineData( "angle_compeq", 1, 2, 3, 1, 2, 3, 1, 0, 0 )]
	[InlineData( "angle_compeq", 1, 2, 3, 1, 2, 4, 0, 0, 0 )]
	[InlineData( "angle_compineq", 1, 2, 3, 1, 2, 3, 0, 0, 0 )]
	[InlineData( "angle_compineq", 1, 2, 3, 1, 2, 4, 1, 0, 0 )]
	public void Binary( string key, double ap, double ay, double ar, double bp, double by, double br, double ep, double ey, double er )
	{
		var h = new GateHarness( key ).Set( "A", Ang( ap, ay, ar ) ).Set( "B", Ang( bp, by, br ) );
		if ( h.Out() is double d ) Assert.Equal( ep, d );
		else Assert.Equal( Ang( ep, ey, er ), h.Out() );
	}

	[Fact]
	public void DivideZeroByZeroIsNaN()
	{
		var h = new GateHarness( "angle_divide" ).Set( "A", Ang( 0, 1, 1 ) ).Set( "B", Ang( 0, 1, 1 ) );
		Assert.True( double.IsNaN( ((Ang)h.Out()).P ) );
	}

	[Theory]
	[InlineData( "angle_neg", 1, -2, 3, -1, 2, -3 )]
	[InlineData( "angle_ident", 1, -2, 3, 1, -2, 3 )]
	[InlineData( "angle_shiftl", 1, 2, 3, 2, 3, 1 )]
	[InlineData( "angle_shiftr", 1, 2, 3, 3, 1, 2 )]
	[InlineData( "angle_norm", 190, -190, 540, -170, 170, -180 )]
	[InlineData( "angle_norm", 180, -180, 359, -180, -180, -1 )]
	[InlineData( "angle_round", 1.5, -1.5, 2.4, 2, -1, 2 )]
	public void Unary( string key, double p, double y, double r, double ep, double ey, double er )
		=> Assert.Equal( Ang( ep, ey, er ), new GateHarness( key ).Set( "A", Ang( p, y, r ) ).Out() );

	[Fact]
	public void ComposeDecompose()
	{
		var h = new GateHarness( "angle_convto" ).Set( "Pitch", 1.0 ).Set( "Yaw", 2.0 ).Set( "Roll", -3.0 );
		Assert.Equal( Ang( 1, 2, -3 ), h.Out() );
		Assert.Equal( "angle(1,2,-3) = (1,2,-3)", Lbl( "angle_convto", Ang( 1, 2, -3 ), 1.0, 2.0, -3.0 ) );

		var d = new GateHarness( "angle_convfrom" ).Set( "A", Ang( 4, 5.5, 6 ) );
		Assert.Equal( 4.0, d.N( "Pitch" ) );
		Assert.Equal( 5.5, d.N( "Yaw" ) );
		Assert.Equal( 6.0, d.N( "Roll" ) );
		Assert.Equal( "Decompose\nConstant Value -> Pitch:4 Yaw:5 Roll:6", d.Gate.OverlayText );
	}

	[Fact]
	public void Derive()
	{
		var h = new GateHarness( "angle_derive" ); // reset at t=0
		Assert.True( h.Gate.Action!.Timed );
		h.Set( "A", Ang( 10, -4, 0 ) );
		Assert.Equal( global::Wire.Ang.Zero, h.Out() ); // waits for Think
		h.World.SetTime( 0.5 );
		h.Gate.CalcOutput();
		Assert.Equal( Ang( 20, -8, 0 ), h.Out() );
		h.Gate.CalcOutput(); // dT == 0
		Assert.Equal( Ang( 0, 0, 0 ), h.Out() );
		h.World.SetTime( 1.0 );
		h.Set( "A", Ang( 11, -4, 0 ) );
		h.Gate.CalcOutput();
		Assert.Equal( Ang( 2, 0, 0 ), h.Out() );
	}

	[Fact]
	public void DirectionVectors()
	{
		var h = new GateHarness( "angle_fruvecs" ).Set( "A", Ang( 0, 90, 0 ) );
		h.Tick( 2 );
		Near( new Vec3( 0, 1, 0 ), h.Out( "Forward" ) );
		Near( new Vec3( 1, 0, 0 ), h.Out( "Right" ) ); // yaw left 90: right points along +x
		Near( new Vec3( 0, 0, 1 ), h.Out( "Up" ) );

		h.Set( "A", Ang( 90, 0, 0 ) ); // pitch down
		h.Tick( 2 );
		Near( new Vec3( 0, 0, -1 ), h.Out( "Forward" ) );
		Near( new Vec3( 0, -1, 0 ), h.Out( "Right" ) );
		Near( new Vec3( 1, 0, 0 ), h.Out( "Up" ) );

		h.Set( "A", Ang( 0, 0, 90 ) ); // roll right
		h.Tick( 2 );
		Near( new Vec3( 1, 0, 0 ), h.Out( "Forward" ) );
		Near( new Vec3( 0, 0, -1 ), h.Out( "Right" ) );
		Near( new Vec3( 0, -1, 0 ), h.Out( "Up" ) );

		var outs = new System.Collections.Generic.Dictionary<string, object>
		{
			["Forward"] = new Vec3( 1, 0, 0 ), ["Up"] = new Vec3( 0, 0, 1 ), ["Right"] = new Vec3( 0, -1, 0.5 ),
		};
		Assert.Equal( "Forward = (1.000000 , 0.000000 , 0.000000)\nUp = (0.000000 , 0.000000 , 1.000000)\nRight = (0.000000 , -1.000000 , 0.500000)",
			Lbl( "angle_fruvecs", outs, Ang( 0, 0, 0 ) ) );
	}

	[Fact]
	public void ToStr()
	{
		var h = new GateHarness( "angle_tostr" ).Set( "A", Ang( 1.5, -2, 0.1 ) );
		Assert.Equal( "[1.5,-2,0.1]", h.Out() );
		Assert.Equal( "To String\ntoString(Constant Value) = \"[1.5,-2,0.1]\"", h.Gate.OverlayText );
		Assert.Equal( "toString(1.000 2.000 3.000) = \"x\"", Lbl( "angle_tostr", "x", Ang( 1, 2, 3 ) ) );
	}

	[Theory]
	[InlineData( 2, 20 )]
	[InlineData( 0, 10 )]
	[InlineData( -5, 10 )]
	[InlineData( 8, 80 )]
	[InlineData( 100, 80 )]
	[InlineData( 1.5, 0 )] // ({...})[1.5] is nil -> zero angle
	public void Select( double choice, double expectedP )
	{
		var h = new GateHarness( "angle_select" ).Set( "Choice", choice );
		var names = "ABCDEFGH";
		for ( int i = 0; i < 8; i++ ) h.Set( names[i].ToString(), Ang( 10 * (i + 1), 0, 0 ) );
		Assert.Equal( Ang( expectedP, 0, 0 ), h.Out() );
	}

	[Fact]
	public void SelectLabel() => Assert.Equal( "select(2) = 1.000 2.500 -3.000", Lbl( "angle_select", Ang( 1, 2.5, -3 ), 2.0 ) );

	[Fact]
	public void MulComp()
	{
		var h = new GateHarness( "angle_mulcomp" ).Set( "A", Ang( 1, 2, 3 ) ).Set( "B", 2.0 );
		Assert.Equal( Ang( 2, 4, 6 ), h.Out() );
		Assert.Equal( "Multiplication (component)\nConstant Value * Constant Value = 2.000 4.000 6.000", h.Gate.OverlayText );
	}

	[Fact]
	public void ClampNumbersSwapsBounds()
	{
		var h = new GateHarness( "angle_clampn" ).Set( "A", Ang( -10, 5, 100 ) ).Set( "Min", 50.0 ).Set( "Max", 0.0 );
		Assert.Equal( Ang( 0, 5, 50 ), h.Out() );
		Assert.Equal( "Clamp (numbers)\nClamp(Constant Value,Constant Value,Constant Value) = 0.000 5.000 50.000", h.Gate.OverlayText );
		WireGate.LabelShowsInputNames = false;
		try
		{
			// "Clamp(" .. A errors on an Angle value: the label is dropped.
			h.Set( "Min", 49.0 );
			Assert.Equal( "Clamp (numbers)", h.Gate.OverlayText );
		}
		finally { WireGate.LabelShowsInputNames = true; }
	}

	[Fact]
	public void ClampAnglesPerComponent()
	{
		var h = new GateHarness( "angle_clampa" ).Set( "A", Ang( 20, 20, -20 ) ).Set( "Min", Ang( 0, 10, -5 ) ).Set( "Max", Ang( 10, 0, 5 ) );
		Assert.Equal( Ang( 10, 10, -5 ), h.Out() );
	}

	[Fact]
	public void LabelsWithValues()
	{
		Assert.Equal( "1.000 2.000 3.000 - 0.000 0.000 0.000 = (1,2,3)", Lbl( "angle_sub", Ang( 1, 2, 3 ), Ang( 1, 2, 3 ), Ang( 0, 0, 0 ) ) );
		Assert.Equal( "-A = (1,-2,2)", Lbl( "angle_neg", Ang( 1.9, -2.9, 2 ), "A" ) );
		Assert.Equal( "A * B = (1,2,3)", Lbl( "angle_mul", Ang( 1, 2, 3 ), "A", "B" ) );
		Assert.Equal( "A / B = (1,2,3)", Lbl( "angle_divide", Ang( 1, 2, 3 ), "A", "B" ) );
		Assert.Equal( "diff(A) = (1,2,3)", Lbl( "angle_derive", Ang( 1, 2, 3 ), "A" ) );
		Assert.Equal( "A = (1,2,3)", Lbl( "angle_ident", Ang( 1, 2, 3 ), "A" ) );
		Assert.Equal( "shiftL(A) = (1,2,3)", Lbl( "angle_shiftl", Ang( 1, 2, 3 ), "A" ) );
		Assert.Equal( "shiftR(A) = (1,2,3)", Lbl( "angle_shiftr", Ang( 1, 2, 3 ), "A" ) );
		Assert.Equal( "normalize(A) = (1,2,3)", Lbl( "angle_norm", Ang( 1, 2, 3 ), "A" ) );
		Assert.Equal( "round(A) = (1,2,3)", Lbl( "angle_round", Ang( 1, 2, 3 ), "A" ) );
		Assert.Equal( "(A == B) = 1", Lbl( "angle_compeq", 1.0, "A", "B" ) );
		Assert.Equal( "(A != B) = 0", Lbl( "angle_compineq", 0.0, "A", "B" ) );
		Assert.Equal( "Clamp(A,Min,Max) = 1.000 2.000 3.000", Lbl( "angle_clampa", Ang( 1, 2, 3 ), "A", "Min", "Max" ) );
	}
}
