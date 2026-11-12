using System.Linq;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/logic.lua</summary>
static class LogicGates
{
	static readonly string[] AtoH = { "A", "B", "C", "D", "E", "F", "G", "H" };

	static string Chain( object[] a, string op, int cut, object outv )
		=> Lua.Sub( string.Concat( a.Select( v => S( v ) + " " + op + " " ) ), 1, -cut ) + " = " + S( outv );

	public static void Register( GateGroup g )
	{
		g.Category( "Logic" );

		g.Add( new GateAction
		{
			Key = "not", Name = "Not (Invert)",
			Description = "Outputs 0 for inputs greater than 0, otherwise outputs 1.",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => N( a[0] ) > 0 ? 0.0 : 1.0,
			Label = ( o, a ) => "not " + S( a[0] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "and", Name = "And (All)", Description = "Outputs 1 if all inputs are greater than 0.",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => a.Any( v => N( v ) <= 0 ) ? 0.0 : 1.0,
			Label = ( o, a ) => Chain( a, "and", 6, o ),
		} );

		g.Add( new GateAction
		{
			Key = "or", Name = "Or (Any)",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => a.Any( v => N( v ) > 0 ) ? 1.0 : 0.0,
			Label = ( o, a ) => Chain( a, "or", 5, o ),
		} );

		g.Add( new GateAction
		{
			Key = "xor", Name = "Exclusive Or (Odd)", Description = "Outputs 1 if there is an odd amount of nonzero inputs.",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => a.Count( v => N( v ) > 0 ) % 2 == 1 ? 1.0 : 0.0,
			Label = ( o, a ) => Chain( a, "xor", 6, o ),
		} );

		g.Add( new GateAction
		{
			Key = "nand", Name = "Not And (Not All)", Description = "Outputs 1 if there is 1 or 0 nonzero inputs.",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => a.Any( v => N( v ) <= 0 ) ? 1.0 : 0.0,
			Label = ( o, a ) => Chain( a, "nand", 7, o ),
		} );

		g.Add( new GateAction
		{
			Key = "nor", Name = "Not Or (None)", Description = "Outputs 1 if there are no inputs greater than 0.",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => a.Any( v => N( v ) > 0 ) ? 0.0 : 1.0,
			Label = ( o, a ) => Chain( a, "nor", 6, o ),
		} );

		g.Add( new GateAction
		{
			Key = "xnor", Name = "Exclusive Not Or (Even)", Description = "Outputs 1 if there are an even amount of nonzero inputs.",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => a.Count( v => N( v ) > 0 ) % 2 == 0 ? 1.0 : 0.0,
			Label = ( o, a ) => Chain( a, "xnor", 7, o ),
		} );

		g.Category();
	}
}
