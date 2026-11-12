using System;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/highspeed.lua</summary>
static class HighspeedGates
{
	public static void Register( GateGroup g )
	{
		g.Category( "Highspeed" );

		g.Add( new GateAction
		{
			Key = "highspeed_write", Name = "Highspeed Write",
			Inputs = new[] { "Clk", "Memory", "Address", "Data" },
			InputTypes = new[] { "NORMAL", "WIRELINK", "NORMAL", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var mem = Mem( a[1] );
				if ( mem == null || !mem.HasWriteCell ) return 0.0;
				if ( N( a[0] ) <= 0 ) return 0.0;
				double address = Math.Floor( N( a[2] ) );
				if ( address < 0 ) return 0.0;
				return mem.WriteCell( address, N( a[3] ) ) ? 1.0 : 0.0;
			},
			Label = ( o, a ) => Fmt( "Clock:%s Memory:%s Address:%s Data:%s = %s", a[0], a[1], a[2], a[3], o ),
		} );

		g.Add( new GateAction
		{
			Key = "highspeed_read", Name = "Highspeed Read",
			Inputs = new[] { "Clk", "Memory", "Address" },
			InputTypes = new[] { "NORMAL", "WIRELINK", "NORMAL" },
			Output = ( gate, a ) =>
			{
				if ( N( a[0] ) <= 0 ) return gate["Memory"] ?? 0.0;
				double address = Math.Floor( N( a[2] ) );
				var mem = Mem( a[1] );
				if ( mem == null || !mem.HasReadCell || address < 0 )
				{
					gate["Memory"] = 0.0;
					return 0.0;
				}
				gate["Memory"] = mem.ReadCell( address );
				return gate["Memory"] ?? 0.0;
			},
			Label = ( o, a ) => Fmt( "Clock:%s Memory:%s Address:%s = %s", a[0], a[1], a[2], o ),
		} );

		g.Category();
	}
}
