using System.Collections.Generic;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/memory.lua</summary>
static class MemoryGates
{
	static Dictionary<double, object> Store( WireGate gate ) => (Dictionary<double, object>)gate["LatchStore"]!;
	static void NewStore( WireGate gate ) => gate["LatchStore"] = new Dictionary<double, object>();

	static string RamLabel( object o, object[] a )
		=> "WriteAddr:" + S( a[2] ) + "  Data:" + S( a[3] ) + "  Clock:" + S( a[0] ) + "  Reset:" + S( a[4] )
			+ "\nReadAddr:" + S( a[1] ) + " = " + S( o );

	/// <summary>ram64 / ram1k / ram32k / ram128k: writes only check the upper bound, reads none.</summary>
	static GateAction Ram( string key, string name, double size, bool resetInLabel = true ) => new()
	{
		Key = key, Name = name,
		Inputs = new[] { "Clk", "AddrRead", "AddrWrite", "Data", "Reset" },
		Output = ( gate, a ) =>
		{
			if ( N( a[4] ) > 0 ) NewStore( gate );
			double addrRead = System.Math.Floor( N( a[1] ) );
			double addrWrite = System.Math.Floor( N( a[2] ) );
			if ( N( a[0] ) > 0 && addrWrite < size ) TSet( Store( gate ), addrWrite, a[3] );
			return TGet( Store( gate ), addrRead ) ?? 0.0;
		},
		Reset = NewStore,
		Label = resetInLabel ? RamLabel : ( o, a ) => "WriteAddr:" + S( a[2] ) + "  Data:" + S( a[3] ) + "  Clock:" + S( a[0] )
			+ "\nReadAddr:" + S( a[1] ) + " = " + S( o ),
		ReadCell = ( gate, addr ) => ReadCell( gate, addr, size ),
		WriteCell = ( gate, addr, v ) => WriteCell( gate, addr, v, size ),
	};

	static double? ReadCell( WireGate gate, double addr, double size )
	{
		if ( addr < 0 || addr >= size ) return 0.0;
		return (double)(TGet( Store( gate ), addr ) ?? 0.0);
	}

	static bool WriteCell( WireGate gate, double addr, double value, double size )
	{
		if ( addr < 0 || addr >= size ) return false;
		TSet( Store( gate ), addr, value );
		return true;
	}

	public static void Register( GateGroup g )
	{
		g.Category( "Memory" );

		g.Add( new GateAction
		{
			Key = "latch", Name = "Latch (Edge triggered)", Description = "Updates its value to Data when Clk changes and is greater than 0.",
			Inputs = new[] { "Data", "Clk" },
			Output = ( gate, a ) =>
			{
				bool clk = N( a[1] ) > 0;
				if ( !Eq( gate["PrevValue"], clk ) )
				{
					gate["PrevValue"] = clk;
					if ( clk ) gate["LatchStore"] = a[0];
				}
				return gate["LatchStore"] ?? 0.0;
			},
			Reset = gate => { gate["LatchStore"] = 0.0; gate["PrevValue"] = null; },
			Label = ( o, a ) => "Latch Data:" + S( a[0] ) + "  Clock:" + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "dlatch", Name = "D-Latch", Description = "Updates its value to Data when Clk is greater than 0.",
			Inputs = new[] { "Data", "Clk" },
			Output = ( gate, a ) =>
			{
				if ( N( a[1] ) > 0 ) gate["LatchStore"] = a[0];
				return gate["LatchStore"] ?? 0.0;
			},
			Reset = gate => gate["LatchStore"] = 0.0,
			Label = ( o, a ) => "D-Latch Data:" + S( a[0] ) + "  Clock:" + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "srlatch", Name = "SR-Latch", Description = "Outputs 1 when set (S) until it gets reset (R).",
			Inputs = new[] { "S", "R" },
			Output = ( gate, a ) =>
			{
				double s = N( a[0] ), r = N( a[1] );
				if ( s > 0 && r <= 0 ) gate["LatchStore"] = 1.0;
				else if ( s <= 0 && r > 0 ) gate["LatchStore"] = 0.0;
				return gate["LatchStore"];
			},
			Reset = gate => gate["LatchStore"] = 0.0,
			Label = ( o, a ) => "S:" + S( a[0] ) + " R:" + S( a[1] ) + " == " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "rslatch", Name = "RS-Latch", Description = "Outputs 1 when set (S) and not reset (R).",
			Inputs = new[] { "S", "R" },
			Output = ( gate, a ) =>
			{
				double s = N( a[0] ), r = N( a[1] );
				if ( s > 0 && r < 1 ) gate["LatchStore"] = 1.0;
				else if ( r > 0 ) gate["LatchStore"] = 0.0;
				return gate["LatchStore"];
			},
			Reset = gate => gate["LatchStore"] = 0.0,
			Label = ( o, a ) => "S:" + S( a[0] ) + " R:" + S( a[1] ) + " == " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "toggle", Name = "Toggle (Edge triggered)", Description = "Toggles its output between two values when Clk changes.",
			Inputs = new[] { "Clk", "OnValue", "OffValue" },
			Output = ( gate, a ) =>
			{
				bool clk = N( a[0] ) > 0;
				if ( !Eq( gate["PrevValue"], clk ) )
				{
					gate["PrevValue"] = clk;
					if ( clk ) gate["LatchStore"] = !T( gate["LatchStore"] );
				}
				return T( gate["LatchStore"] ) ? a[1] : a[2];
			},
			Reset = gate => { gate["LatchStore"] = false; gate["PrevValue"] = null; },
			Label = ( o, a ) => "Off:" + S( a[2] ) + "  On:" + S( a[1] ) + "  Clock:" + S( a[0] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "wom4", Name = "Write Only Memory(4 store)",
			Inputs = new[] { "Clk", "AddrWrite", "Data" },
			Output = ( gate, a ) =>
			{
				double addrWrite = System.Math.Floor( N( a[1] ) );
				if ( N( a[0] ) > 0 && addrWrite >= 0 && addrWrite < 4 ) TSet( Store( gate ), addrWrite, a[2] );
				return 0.0;
			},
			Reset = gate =>
			{
				NewStore( gate );
				for ( int i = 0; i <= 3; i++ ) Store( gate )[i] = 0.0;
			},
			Label = ( o, a ) => "Write Only Memory - 4 store",
		} );

		g.Add( new GateAction
		{
			Key = "ram8", Name = "RAM(8 store)",
			Inputs = new[] { "Clk", "AddrRead", "AddrWrite", "Data", "Reset" },
			Output = ( gate, a ) =>
			{
				if ( N( a[4] ) > 0 ) NewStore( gate );
				double addrRead = System.Math.Floor( N( a[1] ) );
				double addrWrite = System.Math.Floor( N( a[2] ) );
				if ( N( a[0] ) > 0 && addrWrite >= 0 && addrWrite < 8 ) TSet( Store( gate ), addrWrite, a[3] );
				if ( addrRead < 0 || addrRead >= 8 ) return 0.0;
				return TGet( Store( gate ), addrRead ) ?? 0.0;
			},
			Reset = NewStore,
			Label = RamLabel,
			ReadCell = ( gate, addr ) => ReadCell( gate, addr, 8 ),
			WriteCell = ( gate, addr, v ) => WriteCell( gate, addr, v, 8 ),
		} );

		g.Add( Ram( "ram64", "RAM(64 store)", 64 ) );
		g.Add( Ram( "ram1k", "RAM(1kb)", 1024 ) );
		g.Add( Ram( "ram32k", "RAM(32kb)", 32768 ) );
		g.Add( Ram( "ram128k", "RAM(128kb)", 131072, resetInLabel: false ) );

		g.Add( new GateAction
		{
			Key = "ram64x64", Name = "RAM(64x64 store)",
			Inputs = new[] { "Clk", "AddrReadX", "AddrReadY", "AddrWriteX", "AddrWriteY", "Data", "Reset" },
			Output = ( gate, a ) =>
			{
				if ( N( a[6] ) > 0 ) NewStore( gate );
				double rx = System.Math.Floor( N( a[1] ) ), ry = System.Math.Floor( N( a[2] ) );
				double wx = System.Math.Floor( N( a[3] ) ), wy = System.Math.Floor( N( a[4] ) );
				// Upstream uses "or" between the X and Y checks, so one valid coordinate is enough to write.
				if ( N( a[0] ) > 0 && (wx >= 0 && wx < 64 || wy >= 0 && wy < 64) )
					TSet( Store( gate ), wx + wy * 64, a[5] );
				if ( rx < 0 || rx >= 64 || ry < 0 || ry >= 64 ) return 0.0;
				return TGet( Store( gate ), rx + ry * 64 ) ?? 0.0;
			},
			Reset = NewStore,
			Label = ( o, a ) => "WriteAddr:" + S( a[3] ) + ", " + S( a[4] ) + "  Data:" + S( a[5] ) + "  Clock:" + S( a[0] )
				+ "  Reset:" + S( a[6] ) + "\nReadAddr:" + S( a[1] ) + ", " + S( a[2] ) + " = " + S( o ),
			ReadCell = ( gate, addr ) => ReadCell( gate, addr, 4096 ),
			WriteCell = ( gate, addr, v ) => WriteCell( gate, addr, v, 4096 ),
		} );

		g.Add( new GateAction
		{
			Key = "udcounter", Name = "Up/Down Counter", Description = "Increases or decreases on Clk.",
			Inputs = new[] { "Increment", "Decrement", "Clk", "Reset" },
			Output = ( gate, a ) =>
			{
				bool inc = N( a[0] ) > 0, dec = N( a[1] ) > 0, clk = N( a[2] ) > 0, reset = N( a[3] ) > 0;
				if ( (!Eq( gate["PrevInc"], inc ) || !Eq( gate["PrevDec"], dec ) || !Eq( gate["PrevClk"], clk )) && clk )
				{
					if ( inc && !dec && !reset ) gate["countStore"] = (gate["countStore"] is double c ? c : 0.0) + 1;
					else if ( !inc && dec && !reset ) gate["countStore"] = (gate["countStore"] is double c ? c : 0.0) - 1;
					gate["PrevInc"] = inc;
					gate["PrevDec"] = dec;
					gate["PrevClk"] = clk;
				}
				if ( reset ) gate["countStore"] = 0.0;
				return gate["countStore"];
			},
			Label = ( o, a ) => "Increment:" + S( a[0] ) + " Decrement:" + S( a[1] ) + " Clk:" + S( a[2] ) + " Reset:" + S( a[3] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "togglewhile", Name = "Toggle While(Edge triggered)",
			Description = "Toggles its output between two values when Clk changes and While is nonzero.",
			Inputs = new[] { "Clk", "OnValue", "OffValue", "While" },
			Output = ( gate, a ) =>
			{
				bool clk = N( a[0] ) > 0;
				if ( N( a[3] ) <= 0 )
				{
					clk = false;
					gate["LatchStore"] = false;
				}
				if ( !Eq( gate["PrevValue"], clk ) )
				{
					gate["PrevValue"] = clk;
					if ( clk ) gate["LatchStore"] = !T( gate["LatchStore"] );
				}
				return T( gate["LatchStore"] ) ? a[1] : a[2];
			},
			// 0 is truthy in Lua, so a fresh gate counts as "on" until While drops to 0.
			Reset = gate => { gate["LatchStore"] = 0.0; gate["PrevValue"] = null; },
			Label = ( o, a ) => "Off:" + S( a[2] ) + "  On:" + S( a[1] ) + "  Clock:" + S( a[0] ) + "  While:" + S( a[3] ) + " = " + S( o ),
		} );

		g.Category();
	}
}
