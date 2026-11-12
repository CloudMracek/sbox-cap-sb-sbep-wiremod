using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>core/unitconv.lua; factors from WireLib.UnitConv (units per inch / inch per second / kilogram).</summary>
public class UnitConvLibTests
{
	public static readonly TheoryData<string, string, double> Cases = new()
	{
		{ "number toUnit(string rv1, rv2)", "toUnit(\"in\", 12)", 12 },
		{ "number toUnit(string rv1, rv2)", "toUnit(\"ft\", 24)", 2 },
		{ "number toUnit(string rv1, rv2)", "toUnit(\"g\", 2)", 2000 },
		{ "number toUnit(string rv1, rv2)", "toUnit(\"u\", 3)", 4 },
		{ "number toUnit(string rv1, rv2)", "toUnit(\"parsec\", 3)", -1 },
		{ "number fromUnit(string rv1, rv2)", "fromUnit(\"ft\", 2)", 24 },
		{ "number fromUnit(string rv1, rv2)", "fromUnit(\"in/m\", 120)", 2 },
		{ "number fromUnit(string rv1, rv2)", "fromUnit(\"\", 1)", -1 },
		// tbl[to] / tbl[from]: 1 ft = 12 in
		{ "number convertUnit(string rv1, string rv2, rv3)", "convertUnit(\"ft\", \"in\", 2)", 24 },
		{ "number convertUnit(string rv1, string rv2, rv3)", "convertUnit(\"kg\", \"g\", 1.5)", 1500 },
		// different tables
		{ "number convertUnit(string rv1, string rv2, rv3)", "convertUnit(\"kg\", \"m\", 1)", -1 },
		{ "number convertUnit(string rv1, string rv2, rv3)", "convertUnit(\"x\", \"m\", 1)", -1 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Functions( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr ), 9 );
	}
}
