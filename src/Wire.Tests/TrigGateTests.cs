using System;
using System.Collections.Generic;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class TrigGateTests
{
	static double Run( string key, double a ) => new GateHarness( key ).Set( "A", a ).N();
	static double Run( string key, double a, double b ) => new GateHarness( key ).Set( "A", a ).Set( "B", b ).N();

	[Theory]
	[InlineData( "sin", Math.PI / 2, 1 )]
	[InlineData( "sin", 0, 0 )]
	[InlineData( "cos", 0, 1 )]
	[InlineData( "tan", Math.PI / 4, 1 )]
	[InlineData( "asin", 1, Math.PI / 2 )]
	[InlineData( "acos", -1, Math.PI )]
	[InlineData( "atan", 1, Math.PI / 4 )]
	[InlineData( "sin_d", 90, 1 )]
	[InlineData( "sin_d", 30, 0.5 )]
	[InlineData( "cos_d", 180, -1 )]
	[InlineData( "tan_d", 45, 1 )]
	[InlineData( "asin_d", 0.5, 30 )]
	[InlineData( "acos_d", 0, 90 )]
	[InlineData( "atan_d", -1, -45 )]
	[InlineData( "rad2deg", Math.PI, 180 )]
	[InlineData( "deg2rad", 90, Math.PI / 2 )]
	public void Unary( string key, double a, double expected ) => Assert.Equal( expected, Run( key, a ), 12 );

	[Theory]
	[InlineData( "asin", 2 )]
	[InlineData( "acos_d", -1.5 )]
	public void OutOfDomainIsNaN( string key, double a ) => Assert.True( double.IsNaN( Run( key, a ) ) );

	[Fact]
	public void DegConstantsMatchLuaJit()
	{
		// math.deg / math.rad multiply by fixed constants
		Assert.Equal( 2 * 57.29577951308232, Run( "rad2deg", 2 ) );
		Assert.Equal( 3 * 0.017453292519943295, Run( "deg2rad", 3 ) );
	}

	[Theory]
	[InlineData( 10, 350, 20 )]
	[InlineData( 350, 10, -20 )]
	[InlineData( 180, 0, -180 )]
	[InlineData( 0, 180, -180 )]
	[InlineData( 725, 0, 5 )]
	public void AngDiffDeg( double a, double b, double expected ) => Assert.Equal( expected, Run( "angdiff_d", a, b ), 12 );

	[Fact]
	public void AngDiffRad()
	{
		Assert.Equal( 0.2, Run( "angdiff", 0.1, 2 * Math.PI - 0.1 ), 12 );
		Assert.Equal( -Math.PI / 2, Run( "angdiff", 0, Math.PI / 2 ), 12 );
	}

	[Theory]
	[InlineData( 1, 1, Math.PI / 4 )]
	[InlineData( 1, -1, 3 * Math.PI / 4 )]
	[InlineData( 0, -1, Math.PI )]
	public void Atan2( double a, double b, double expected ) => Assert.Equal( expected, Run( "atan2", a, b ), 12 );

	[Fact]
	public void Quadratic()
	{
		var h = new GateHarness( "quadratic" ).Set( "A", 1.0 ).Set( "B", -3.0 ).Set( "C", 2.0 );
		Assert.Equal( 2.0, h.N( "Pos" ) );
		Assert.Equal( 1.0, h.N( "Neg" ) );
		h.Set( "B", 0.0 ).Set( "C", 1.0 ); // no real roots
		Assert.True( double.IsNaN( h.N( "Pos" ) ) );
		h.Set( "A", 0.0 ).Set( "B", 2.0 ).Set( "C", -4.0 ); // 0/0 and -4/0
		Assert.True( double.IsNaN( h.N( "Pos" ) ) );
		Assert.Equal( double.NegativeInfinity, h.N( "Neg" ) );

		var outs = new Dictionary<string, object> { ["Pos"] = 2.0, ["Neg"] = 1.0 };
		Assert.Equal( "AX^2 + BX + C\n(--3 +/- sqrt(-3^2 - 4*1*2)) / (2*1) = 2,1",
			GateActions.Get( "quadratic" )!.Label!( outs, new object[] { 1.0, -3.0, 2.0 } ) );
	}

	[Fact]
	public void Labels()
	{
		string L( string key, object o, params object[] a ) => GateActions.Get( key )!.Label!( o, a );
		Assert.Equal( "sin(1rad) = 0.5", L( "sin", 0.5, 1.0 ) );
		Assert.Equal( "cos(1rad) = 0.5", L( "cos", 0.5, 1.0 ) );
		Assert.Equal( "tan(Arad) = 0.5", L( "tan", 0.5, "A" ) );
		Assert.Equal( "asin(1) = 2rad", L( "asin", 2.0, 1.0 ) );
		Assert.Equal( "acos(1) = 2rad", L( "acos", 2.0, 1.0 ) );
		Assert.Equal( "atan(1) = 2rad", L( "atan", 2.0, 1.0 ) );
		Assert.Equal( "sin(1deg) = 2", L( "sin_d", 2.0, 1.0 ) );
		Assert.Equal( "cos(1deg) = 2", L( "cos_d", 2.0, 1.0 ) );
		Assert.Equal( "tan(1deg) = 2", L( "tan_d", 2.0, 1.0 ) );
		Assert.Equal( "asin(1) = 2deg", L( "asin_d", 2.0, 1.0 ) );
		Assert.Equal( "acos(1) = 2deg", L( "acos_d", 2.0, 1.0 ) );
		Assert.Equal( "atan(1) = 2deg", L( "atan_d", 2.0, 1.0 ) );
		Assert.Equal( "3rad = 4deg", L( "rad2deg", 4.0, 3.0 ) );
		Assert.Equal( "3deg = 4rad", L( "deg2rad", 4.0, 3.0 ) );
		Assert.Equal( "1deg - 2deg = 3deg", L( "angdiff", 3.0, 1.0, 2.0 ) );
		Assert.Equal( "1deg - 2deg = 3deg", L( "angdiff_d", 3.0, 1.0, 2.0 ) );
		Assert.Equal( "atan2(1,2) = 3", L( "atan2", 3.0, 1.0, 2.0 ) );
		Assert.Equal( "Trig", GateActions.Get( "atan2" )!.Group );
	}
}
