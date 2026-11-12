using System;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

[Xunit.Collection( "GlobalLabelSetting" )]
public class VectorGateTests
{
	static Vec3 V( double x, double y, double z ) => new( x, y, z );
	static string Lbl( string key, object o, params object[] a ) => GateActions.Get( key )!.Label!( o, a );

	static void Near( Vec3 expected, object actual )
	{
		var v = (Vec3)actual;
		Assert.Equal( expected.X, v.X, 12 );
		Assert.Equal( expected.Y, v.Y, 12 );
		Assert.Equal( expected.Z, v.Z, 12 );
	}

	static object At( GateHarness h, double t )
	{
		h.World.SetTime( t );
		h.Gate.CalcOutput();
		return h.Out();
	}

	[Fact]
	public void Category() => Assert.Equal( "Vector", GateActions.Get( "vector_clampv" )!.Group );

	[Fact]
	public void Add()
	{
		var h = new GateHarness( "vector_add" ).Set( "A", V( 1, 2, 3 ) ).Set( "C", V( 4, 5, 6 ) );
		Assert.Equal( V( 5, 7, 9 ), h.Out() );
		// string.sub(tip, 3) keeps the space after the first " +".
		Assert.Equal( "Addition\n Constant Value + Constant Value = (5,7,9)", h.Gate.OverlayText );
		WireGate.LabelShowsInputNames = false;
		try
		{
			h.Set( "A", V( 0, 0, 0 ) );
			Assert.Equal( "Addition", h.Gate.OverlayText ); // " + " .. vector is a Lua error
		}
		finally { WireGate.LabelShowsInputNames = true; }
	}

	[Theory]
	[InlineData( "vector_sub", 5, 5, 5, 1, 2, 3, 4, 3, 2 )]
	[InlineData( "vector_mul", 2, 3, 4, 5, 6, -7, 10, 18, -28 )]
	[InlineData( "vector_cross", 1, 0, 0, 0, 1, 0, 0, 0, 1 )]
	[InlineData( "vector_cross", 0, 0, 1, 1, 0, 0, 0, 1, 0 )]
	[InlineData( "vector_max", 3, 4, 0, 0, 0, 6, 0, 0, 6 )]
	[InlineData( "vector_max", 3, 4, 0, 0, 0, 5, 0, 0, 5 )] // equal lengths -> B
	[InlineData( "vector_max", 3, 4, 0, 0, 0, 4, 3, 4, 0 )]
	[InlineData( "vector_min", 3, 4, 0, 0, 0, 4, 0, 0, 4 )]
	[InlineData( "vector_min", 3, 4, 0, 0, 0, 5, 0, 0, 5 )] // equal lengths -> B
	public void BinaryVector( string key, double ax, double ay, double az, double bx, double by, double bz, double ex, double ey, double ez )
		=> Assert.Equal( V( ex, ey, ez ), new GateHarness( key ).Set( "A", V( ax, ay, az ) ).Set( "B", V( bx, by, bz ) ).Out() );

	[Theory]
	[InlineData( "vector_dot", 1, 2, 3, 4, -5, 6, 12 )]
	[InlineData( "vector_compeq", 1, 2, 3, 1, 2, 3, 1 )]
	[InlineData( "vector_compeq", 1, 2, 3, 1, 2, 3.5, 0 )]
	[InlineData( "vector_compineq", 1, 2, 3, 1, 2, 3, 0 )]
	[InlineData( "vector_compineq", 1, 2, 3, 3, 2, 1, 1 )]
	[InlineData( "vector_complt", 1, 0, 0, 0, 2, 0, 1 )]
	[InlineData( "vector_complt", 2, 0, 0, 0, 2, 0, 0 )]
	[InlineData( "vector_complteq", 2, 0, 0, 0, 2, 0, 1 )]
	[InlineData( "vector_complteq", 3, 0, 0, 0, 2, 0, 0 )]
	[InlineData( "vector_compgt", 3, 0, 0, 0, 2, 0, 1 )]
	[InlineData( "vector_compgt", 2, 0, 0, 0, -2, 0, 0 )]
	[InlineData( "vector_compgteq", 2, 0, 0, 0, -2, 0, 1 )]
	[InlineData( "vector_compgteq", 1, 0, 0, 0, -2, 0, 0 )]
	public void BinaryNumber( string key, double ax, double ay, double az, double bx, double by, double bz, double expected )
		=> Assert.Equal( expected, new GateHarness( key ).Set( "A", V( ax, ay, az ) ).Set( "B", V( bx, by, bz ) ).N() );

	[Theory]
	[InlineData( "vector_neg", 1, -2, 3, -1, 2, -3 )]
	[InlineData( "vector_ident", 1, -2, 3, 1, -2, 3 )]
	[InlineData( "vector_norm", 3, 0, 4, 0.6, 0, 0.8 )]
	[InlineData( "vector_norm", 0, 0, 0, 0, 0, 0 )]
	[InlineData( "vector_positive", -1, 2, -0.5, 1, 2, 0.5 )]
	[InlineData( "vector_round", 1.5, -1.5, -0.4, 2, -1, 0 )]
	[InlineData( "vector_shiftl", 1, 2, 3, 2, 3, 1 )]
	[InlineData( "vector_shiftr", 1, 2, 3, 3, 1, 2 )]
	public void Unary( string key, double x, double y, double z, double ex, double ey, double ez )
		=> Near( V( ex, ey, ez ), new GateHarness( key ).Set( "A", V( x, y, z ) ).Out() );

	[Fact]
	public void Divide()
	{
		var h = new GateHarness( "vector_divide" ).Set( "A", V( 2, 4, -6 ) ).Set( "B", 2.0 );
		Assert.Equal( V( 1, 2, -3 ), h.Out() );
		h.Set( "B", 0.0 );
		var r = (Vec3)h.Out();
		Assert.Equal( double.PositiveInfinity, r.X );
		Assert.Equal( double.NegativeInfinity, r.Z );
		h.Set( "A", V( 0, 1, 1 ) );
		Assert.True( double.IsNaN( ((Vec3)h.Out()).X ) );
	}

	[Theory]
	[InlineData( 0, 1, 0, 90, 0 )]
	[InlineData( 1, 0, 1, 0, 315 )] // pitch up 45 -> -45 + 360
	[InlineData( 1, 0, -1, 0, 45 )]
	[InlineData( -1, -1, 0, 225, 0 )]
	[InlineData( 0, 0, 0, 0, 90 )]
	[InlineData( 0, 0, 5, 0, 270 )]
	public void Angles( double x, double y, double z, double yaw, double pitch )
	{
		var h = new GateHarness( "vector_ang" ).Set( "A", V( x, y, z ) );
		Assert.Equal( yaw, h.N( "Yaw" ), 12 );
		Assert.Equal( pitch, h.N( "Pitch" ), 12 );
		var r = new GateHarness( "vector_angrad" ).Set( "A", V( x, y, z ) );
		Assert.Equal( yaw * Math.PI / 180, r.N( "Yaw" ), 12 );
		Assert.Equal( pitch * Math.PI / 180, r.N( "Pitch" ), 12 );
	}

	[Fact]
	public void MagnitudeComposeDecompose()
	{
		Assert.Equal( 13.0, new GateHarness( "vector_mag" ).Set( "A", V( 3, 4, 12 ) ).N() );
		Assert.Equal( V( 1, -2, 3.5 ), new GateHarness( "vector_convto" ).Set( "X", 1.0 ).Set( "Y", -2.0 ).Set( "Z", 3.5 ).Out() );
		var d = new GateHarness( "vector_convfrom" ).Set( "A", V( 4, 5.5, -6 ) );
		Assert.Equal( 4.0, d.N( "X" ) );
		Assert.Equal( 5.5, d.N( "Y" ) );
		Assert.Equal( -6.0, d.N( "Z" ) );
		Assert.Equal( "Decompose\nConstant Value -> X:4 Y:5 Z:-6", d.Gate.OverlayText );
	}

	[Fact]
	public void RandomIsUnitAndTimed()
	{
		var h = new GateHarness( "vector_rand" );
		Assert.True( h.Gate.Action!.Timed );
		h.Tick( 2 );
		var v = (Vec3)h.Out();
		Assert.Equal( 1.0, v.Length, 12 );
		Assert.True( v.X >= 0 && v.Y >= 0 && v.Z >= 0 );
		Assert.Equal( "Random\nRandom Vector", h.Gate.OverlayText );
	}

	[Fact]
	public void Derive()
	{
		var h = new GateHarness( "vector_derive" ).Set( "A", V( 10, -4, 0 ) );
		Assert.Equal( V( 20, -8, 0 ), At( h, 0.5 ) );
		Assert.Equal( V( 0, 0, 0 ), At( h, 0.5 ) );
		h.Set( "A", V( 11, -4, 0 ) );
		Assert.Equal( V( 2, 0, 0 ), At( h, 1.0 ) );
	}

	[Fact]
	public void ComponentIntegral()
	{
		var h = new GateHarness( "vector_cint" ).Set( "A", V( 2, 0, -1 ) );
		Assert.Equal( V( 1, 0, -0.5 ), At( h, 0.5 ) );
		Assert.Equal( V( 3, 0, -1.5 ), At( h, 1.5 ) );
		h.Set( "A", V( 0, 1e6, 0 ) );
		// (3, 1e6, -1.5) is longer than 100000: rescaled to that length.
		var r = (Vec3)At( h, 2.5 );
		Assert.Equal( 100000.0, r.Length, 6 );
		Assert.Equal( 3 * 100000 / new Vec3( 3, 1e6, -1.5 ).Length, r.X, 12 );
	}

	[Fact]
	public void Mux()
	{
		var h = new GateHarness( "vector_mux" ).Set( "Sel", 2.7 ).Set( "A", V( 1, 0, 0 ) ).Set( "B", V( 2, 0, 0 ) );
		Assert.Equal( V( 2, 0, 0 ), h.Out() );
		h.Set( "Sel", 1.0 );
		Assert.Equal( V( 1, 0, 0 ), h.Out() );
		h.Set( "Sel", 3.0 ); // only three compacted inputs: ({...})[3] is nil
		Assert.Equal( V( 0, 0, 0 ), h.Out() );
		h.Set( "Sel", 0.0 );
		Assert.Equal( V( 0, 0, 0 ), h.Out() );

		// Compaction: with only Sel and C wired, C is the first vararg.
		var c = new GateHarness( "vector_mux" ).Set( "Sel", 1.0 ).Set( "C", V( 3, 3, 3 ) );
		Assert.Equal( V( 3, 3, 3 ), c.Out() );
		// Sel unwired: the first vector lands in Sel's slot and the gate outputs zero.
		var u = new GateHarness( "vector_mux" ).Set( "A", V( 1, 1, 1 ) );
		Assert.Equal( V( 0, 0, 0 ), u.Out() );
		Assert.Equal( "Select: Sel  Out: (1,2,3)", Lbl( "vector_mux", V( 1, 2, 3 ), "Sel", "A", "B" ) );
	}

	[Fact]
	public void Demux()
	{
		var h = new GateHarness( "vector_dmx" ).Set( "Sel", 3.9 ).Set( "In", V( 1, 2, 3 ) );
		Assert.Equal( V( 1, 2, 3 ), h.Out( "C" ) );
		Assert.Equal( V( 0, 0, 0 ), h.Out( "A" ) );
		Assert.Equal( V( 0, 0, 0 ), h.Out( "H" ) );
		h.Set( "Sel", 9.0 );
		Assert.Equal( V( 0, 0, 0 ), h.Out( "C" ) );
		Assert.Equal( "Demultiplexer\nSelect: Constant Value, In: (0,0,0)", h.Gate.OverlayText );
		Assert.Equal( "Select: 3, In: (1,2,3)", Lbl( "vector_dmx", new System.Collections.Generic.Dictionary<string, object>(), 3.0, V( 1.5, 2, 3 ) ) );
	}

	[Fact]
	public void Latch()
	{
		var h = new GateHarness( "vector_latch" ).Set( "In", V( 1, 1, 1 ) ).Set( "Clk", 1.0 );
		Assert.Equal( V( 1, 1, 1 ), h.Out() );
		h.Set( "In", V( 2, 2, 2 ) ); // clock still high: only edges store
		Assert.Equal( V( 1, 1, 1 ), h.Out() );
		h.Set( "Clk", 0.0 );
		Assert.Equal( V( 1, 1, 1 ), h.Out() );
		h.Set( "Clk", 5.0 );
		Assert.Equal( V( 2, 2, 2 ), h.Out() );
		Assert.Equal( "Latch Data: 1.000000 0.000000 0.000000  Clock: 1  Out: (2,2,2)", Lbl( "vector_latch", V( 2, 2, 2 ), V( 1, 0, 0 ), 1.0 ) );
	}

	[Fact]
	public void DLatch()
	{
		var h = new GateHarness( "vector_dlatch" ).Set( "In", V( 1, 1, 1 ) ).Set( "Clk", 1.0 );
		Assert.Equal( V( 1, 1, 1 ), h.Out() );
		h.Set( "In", V( 2, 2, 2 ) ); // level-triggered
		Assert.Equal( V( 2, 2, 2 ), h.Out() );
		h.Set( "Clk", 0.0 ).Set( "In", V( 3, 3, 3 ) );
		Assert.Equal( V( 2, 2, 2 ), h.Out() );
	}

	[Fact]
	public void IsInWorldUsesWorldHook()
	{
		var h = new GateHarness( "vector_isinworld" );
		h.World.IsInWorld = v => v.Z < 100;
		h.Set( "A", V( 0, 0, 50 ) );
		Assert.Equal( 1.0, h.N() );
		h.Set( "A", V( 0, 0, 200 ) );
		Assert.Equal( 0.0, h.N() );
		Assert.Equal( "Is In World\nisInWorld(Constant Value) = 0", h.Gate.OverlayText );
	}

	[Fact]
	public void ToStr()
	{
		var h = new GateHarness( "vector_tostr" ).Set( "A", V( 1, -0.5, 1e20 ) );
		Assert.Equal( "[1,-0.5,1e+20]", h.Out() );
		Assert.Equal( "To String\ntoString(Constant Value) = \"[1,-0.5,1e+20]\"", h.Gate.OverlayText );
	}

	[Theory]
	[InlineData( 3, 30 )]
	[InlineData( -1, 10 )]
	[InlineData( 12, 80 )]
	[InlineData( 2.5, 0 )]
	public void Select( double choice, double expectedX )
	{
		var h = new GateHarness( "vector_select" ).Set( "Choice", choice );
		var names = "ABCDEFGH";
		for ( int i = 0; i < 8; i++ ) h.Set( names[i].ToString(), V( 10 * (i + 1), 0, 0 ) );
		Assert.Equal( V( expectedX, 0, 0 ), h.Out() );
		Assert.Equal( "select(1) = 1.000000 2.000000 3.000000", Lbl( "vector_select", V( 1, 2, 3 ), 1.0 ) );
	}

	[Theory]
	[InlineData( 1, 0, 0, 0, 90, 0, 0, 1, 0 )]
	[InlineData( 1, 0, 0, 90, 0, 0, 0, 0, -1 )] // pitch down
	[InlineData( 0, 1, 0, 0, 90, 0, -1, 0, 0 )]
	[InlineData( 0, 1, 0, 0, 0, 90, 0, 0, 1 )] // roll right lifts the left axis
	public void Rotate( double x, double y, double z, double p, double yw, double r, double ex, double ey, double ez )
		=> Near( V( ex, ey, ez ), new GateHarness( "vector_rotate" ).Set( "A", V( x, y, z ) ).Set( "B", new Ang( p, yw, r ) ).Out() );

	[Fact]
	public void RotateLabel()
	{
		var h = new GateHarness( "vector_rotate" ).Set( "A", V( 1, 0, 0 ) ).Set( "B", new Ang( 0, 90, 0 ) );
		Assert.Equal( "Rotate\nrotate(Constant Value, Constant Value) = 0.000000 1.000000 0.000000", h.Gate.OverlayText );
	}

	[Fact]
	public void MulComp()
	{
		var h = new GateHarness( "vector_mulcomp" ).Set( "A", V( 1, 2, 3 ) ).Set( "B", -2.0 );
		Assert.Equal( V( -2, -4, -6 ), h.Out() );
		Assert.Equal( "Multiplication (component)\nConstant Value * Constant Value = (-2,-4,-6)", h.Gate.OverlayText );
	}

	[Fact]
	public void Clamps()
	{
		var n = new GateHarness( "vector_clampn" ).Set( "A", V( -10, 5, 100 ) ).Set( "Min", 50.0 ).Set( "Max", 0.0 );
		Assert.Equal( V( 0, 5, 50 ), n.Out() );
		Assert.Equal( "Clamp (numbers)\nClamp(Constant Value,Constant Value,Constant Value) = 0.000000 5.000000 50.000000", n.Gate.OverlayText );
		var v = new GateHarness( "vector_clampv" ).Set( "A", V( 20, 20, -20 ) ).Set( "Min", V( 0, 10, -5 ) ).Set( "Max", V( 10, 0, 5 ) );
		Assert.Equal( V( 10, 10, -5 ), v.Out() );
	}

	[Fact]
	public void LabelsWithNames()
	{
		Assert.Equal( "A - B = (1,2,-3)", Lbl( "vector_sub", V( 1.9, 2, -3.9 ), "A", "B" ) );
		Assert.Equal( "-A = (1,2,3)", Lbl( "vector_neg", V( 1, 2, 3 ), "A" ) );
		Assert.Equal( "A * B = (1,2,3)", Lbl( "vector_mul", V( 1, 2, 3 ), "A", "B" ) );
		Assert.Equal( "A / 2 = (1,2,3)", Lbl( "vector_divide", V( 1, 2, 3 ), "A", 2.0 ) );
		Assert.Equal( "dot(A, B) = 12", Lbl( "vector_dot", 12.5, "A", "B" ) );
		Assert.Equal( "cross(A, B) = (1,2,3)", Lbl( "vector_cross", V( 1, 2, 3 ), "A", "B" ) );
		var ang = new System.Collections.Generic.Dictionary<string, object> { ["Yaw"] = 90.5, ["Pitch"] = 1.0 };
		Assert.Equal( "ang(A) = 90, 1", Lbl( "vector_ang", ang, "A" ) );
		Assert.Equal( "angr(A) = 90, 1", Lbl( "vector_angrad", ang, "A" ) );
		Assert.Equal( "|A| = 13", Lbl( "vector_mag", 13.0, "A" ) );
		Assert.Equal( "vector(1,2,3) = (1,2,3)", Lbl( "vector_convto", V( 1, 2, 3 ), 1.0, 2.0, 3.0 ) );
		Assert.Equal( "norm(A) = (0,1,0)", Lbl( "vector_norm", V( 0, 1, 0 ), "A" ) );
		Assert.Equal( "A = (1,2,3)", Lbl( "vector_ident", V( 1, 2, 3 ), "A" ) );
		Assert.Equal( "diff(A) = (1,2,3)", Lbl( "vector_derive", V( 1, 2, 3 ), "A" ) );
		Assert.Equal( "int(A) = (1,2,3)", Lbl( "vector_cint", V( 1, 2, 3 ), "A" ) );
		Assert.Equal( "Latch Data: In  Clock: Clk  Out: (1,2,3)", Lbl( "vector_dlatch", V( 1, 2, 3 ), "In", "Clk" ) );
		Assert.Equal( "(A == B) = 1", Lbl( "vector_compeq", 1.0, "A", "B" ) );
		Assert.Equal( "(A != B) = 0", Lbl( "vector_compineq", 0.0, "A", "B" ) );
		Assert.Equal( "(|A| < |B|) = 0", Lbl( "vector_complt", 0.0, "A", "B" ) );
		Assert.Equal( "(|A| <= |B|) = 1", Lbl( "vector_complteq", 1.0, "A", "B" ) );
		Assert.Equal( "(|A| > |B|) = 1", Lbl( "vector_compgt", 1.0, "A", "B" ) );
		Assert.Equal( "(|A| >= |B|) = 1", Lbl( "vector_compgteq", 1.0, "A", "B" ) );
		Assert.Equal( "abs(A) = (1,2,3)", Lbl( "vector_positive", V( 1, 2, 3 ), "A" ) );
		Assert.Equal( "round(A) = (1,2,3)", Lbl( "vector_round", V( 1, 2, 3 ), "A" ) );
		Assert.Equal( "max(A , B) = (1,2,3)", Lbl( "vector_max", V( 1, 2, 3 ), "A", "B" ) );
		Assert.Equal( "min(A , B) = (1,2,3)", Lbl( "vector_min", V( 1, 2, 3 ), "A", "B" ) );
		Assert.Equal( "shiftL(A) = (1,2,3)", Lbl( "vector_shiftl", V( 1, 2, 3 ), "A" ) );
		Assert.Equal( "shiftR(A) = (1,2,3)", Lbl( "vector_shiftr", V( 1, 2, 3 ), "A" ) );
		Assert.Equal( "Clamp(A,Min,Max) = 1.000000 2.000000 3.000000", Lbl( "vector_clampv", V( 1, 2, 3 ), "A", "Min", "Max" ) );
	}
}
