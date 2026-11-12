using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/bitwise.lua (LuaJIT bit library: 32-bit signed results, Lua.ToBit inputs).</summary>
static class BitwiseGates
{
	static readonly string[] AB = { "A", "B" };

	static double Bit( int v ) => v;

	public static void Register( GateGroup g )
	{
		g.Category( "Bitwise" );

		g.Add( new GateAction
		{
			Key = "bnot", Name = "Not",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => Bit( ~Lua.ToBit( N( a[0] ) ) ),
			Label = ( o, a ) => "not " + S( a[0] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "bor", Name = "Or",
			Inputs = AB,
			Output = ( gate, a ) => Bit( Lua.ToBit( N( a[0] ) ) | Lua.ToBit( N( a[1] ) ) ),
			Label = ( o, a ) => S( a[0] ) + " or " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "band", Name = "And",
			Inputs = AB,
			Output = ( gate, a ) => Bit( Lua.ToBit( N( a[0] ) ) & Lua.ToBit( N( a[1] ) ) ),
			Label = ( o, a ) => S( a[0] ) + " and " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "bxor", Name = "Xor",
			Inputs = AB,
			Output = ( gate, a ) => Bit( Lua.ToBit( N( a[0] ) ) ^ Lua.ToBit( N( a[1] ) ) ),
			Label = ( o, a ) => S( a[0] ) + " xor " + S( a[1] ) + " = " + S( o ),
		} );

		// bit.rshift is a logical shift; the count uses its low 5 bits.
		g.Add( new GateAction
		{
			Key = "bshr", Name = "Bit shift right",
			Inputs = AB,
			Output = ( gate, a ) => Bit( (int)((uint)Lua.ToBit( N( a[0] ) ) >> (Lua.ToBit( N( a[1] ) ) & 31)) ),
			Label = ( o, a ) => S( a[0] ) + " >> " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "bshl", Name = "Bit shift left",
			Inputs = AB,
			Output = ( gate, a ) => Bit( Lua.ToBit( N( a[0] ) ) << (Lua.ToBit( N( a[1] ) ) & 31) ),
			Label = ( o, a ) => S( a[0] ) + " << " + S( a[1] ) + " = " + S( o ),
		} );

		g.Category();
	}
}
