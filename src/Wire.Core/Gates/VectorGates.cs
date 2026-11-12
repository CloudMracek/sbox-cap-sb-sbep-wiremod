using System;
using System.Linq;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/vector.lua</summary>
static class VectorGates
{
	static readonly string[] AtoH = { "A", "B", "C", "D", "E", "F", "G", "H" };
	static readonly string[] Vectors8 = { "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR" };
	static readonly string[] VecOut = { "VECTOR" };
	static readonly string[] VecIn = { "VECTOR" };
	static readonly string[] VecVecIn = { "VECTOR", "VECTOR" };
	static readonly string[] AB = { "A", "B" };

	/// <summary>The label's format arguments followed by Out.x, Out.y, Out.z.</summary>
	static object?[] Xyz( object o, params object?[] head )
	{
		var v = V( o );
		return head.Concat( new object?[] { v.X, v.Y, v.Z } ).ToArray();
	}

	/// <summary>"Clamp(" .. A .. "," .. Min .. "," .. Max .. ") = " .. tostring(Out)</summary>
	static string ClampLabel( object o, object[] a ) => "Clamp(" + Cat( a[0] ) + "," + Cat( a[1] ) + "," + Cat( a[2] ) + ") = " + Tostr( o );

	public static void Register( GateGroup g )
	{
		g.Category( "Vector" );

		g.Add( new GateAction
		{
			Key = "vector_add", Name = "Addition",
			Inputs = AtoH, InputTypes = Vectors8, CompactInputs = 2, OutputTypes = VecOut,
			Output = ( gate, a ) =>
			{
				var sum = Vec3.Zero;
				foreach ( var v in a ) sum += V( v );
				return sum;
			},
			Label = ( o, a ) =>
			{
				var tip = "";
				foreach ( var v in a ) tip = tip + " + " + Cat( v );
				return Fmt( "%s = (%d,%d,%d)", Xyz( o, Lua.Sub( tip, 3 ) ) );
			},
		} );

		g.Add( new GateAction
		{
			Key = "vector_sub", Name = "Subtraction",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => V( a[0] ) - V( a[1] ),
			Label = ( o, a ) => Fmt( "%s - %s = (%d,%d,%d)", Xyz( o, a[0], a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_neg", Name = "Negate",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => { var x = V( a[0] ); return new Vec3( -x.X, -x.Y, -x.Z ); },
			Label = ( o, a ) => Fmt( "-%s = (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_mul", Name = "Multiplication",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => { var x = V( a[0] ); var y = V( a[1] ); return new Vec3( x.X * y.X, x.Y * y.Y, x.Z * y.Z ); },
			Label = ( o, a ) => Fmt( "%s * %s = (%d,%d,%d)", Xyz( o, a[0], a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_divide", Name = "Division",
			Inputs = AB, InputTypes = new[] { "VECTOR", "NORMAL" }, OutputTypes = VecOut,
			Output = ( gate, a ) => V( a[0] ) / N( a[1] ),
			Label = ( o, a ) => Fmt( "%s / %s = (%d,%d,%d)", Xyz( o, a[0], a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_dot", Name = "Dot Product",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => V( a[0] ).Dot( V( a[1] ) ),
			Label = ( o, a ) => Fmt( "dot(%s, %s) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_cross", Name = "Cross Product",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => V( a[0] ).Cross( V( a[1] ) ),
			Label = ( o, a ) => Fmt( "cross(%s, %s) = (%d,%d,%d)", Xyz( o, a[0], a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_ang", Name = "Angles (Degree)",
			Inputs = new[] { "A" }, InputTypes = VecIn,
			Outputs = new[] { "Yaw", "Pitch" }, OutputTypes = new[] { "NORMAL", "NORMAL" },
			OutputMulti = ( gate, a ) => { var ang = VectorAngle( V( a[0] ) ); return new object?[] { ang.Y, ang.P }; },
			Label = ( o, a ) => Fmt( "ang(%s) = %d, %d", a[0], O( o, "Yaw" ), O( o, "Pitch" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_angrad", Name = "Angles (Radian)",
			Inputs = new[] { "A" }, InputTypes = VecIn,
			Outputs = new[] { "Yaw", "Pitch" }, OutputTypes = new[] { "NORMAL", "NORMAL" },
			OutputMulti = ( gate, a ) =>
			{
				var ang = VectorAngle( V( a[0] ) );
				return new object?[] { ang.Y * Math.PI / 180, ang.P * Math.PI / 180 };
			},
			Label = ( o, a ) => Fmt( "angr(%s) = %d, %d", a[0], O( o, "Yaw" ), O( o, "Pitch" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_mag", Name = "Magnitude",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => V( a[0] ).Length,
			Label = ( o, a ) => Fmt( "|%s| = %d", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_convto", Name = "Compose", Description = "Combines three numbers into a vector.",
			Inputs = new[] { "X", "Y", "Z" }, InputTypes = new[] { "NORMAL", "NORMAL", "NORMAL" }, OutputTypes = VecOut,
			Output = ( gate, a ) => new Vec3( N( a[0] ), N( a[1] ), N( a[2] ) ),
			Label = ( o, a ) => Fmt( "vector(%s,%s,%s) = (%d,%d,%d)", Xyz( o, a[0], a[1], a[2] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_convfrom", Name = "Decompose", Description = "Splits an vector into three numbers.",
			Inputs = new[] { "A" }, InputTypes = VecIn,
			Outputs = new[] { "X", "Y", "Z" }, OutputTypes = new[] { "NORMAL", "NORMAL", "NORMAL" },
			OutputMulti = ( gate, a ) => { var v = V( a[0] ); return new object?[] { v.X, v.Y, v.Z }; },
			Label = ( o, a ) => Fmt( "%s -> X:%d Y:%d Z:%d", a[0], O( o, "X" ), O( o, "Y" ), O( o, "Z" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_norm", Name = "Normalise", Description = "Outputs the vector adjusted to have a magnitude of 1.",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => Normalized( V( a[0] ) ),
			Label = ( o, a ) => Fmt( "norm(%s) = (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_ident", Name = "Identity",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => V( a[0] ),
			Label = ( o, a ) => Fmt( "%s = (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_rand", Name = "Random",
			OutputTypes = VecOut, Timed = true,
			Output = ( gate, a ) => Normalized( new Vec3( Rng.NextDouble(), Rng.NextDouble(), Rng.NextDouble() ) ),
			Label = ( o, a ) => "Random Vector",
		} );

		g.Add( new GateAction
		{
			Key = "vector_derive", Name = "Delta", Description = "Outputs the rate of change of the vector.",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = VecOut, Timed = true,
			Output = ( gate, a ) =>
			{
				double t = gate.World.CurTime;
				var x = V( a[0] );
				double dT = t - N( gate["LastT"] );
				var dA = x - V( gate["LastA"] );
				gate["LastT"] = t;
				gate["LastA"] = x;
				if ( dT != 0 ) return new Vec3( dA.X / dT, dA.Y / dT, dA.Z / dT );
				return Vec3.Zero;
			},
			Reset = gate => { gate["LastT"] = gate.World.CurTime; gate["LastA"] = Vec3.Zero; },
			Label = ( o, a ) => Fmt( "diff(%s) = (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_cint", Name = "Component Integral", Description = "Integrates the vector.",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = VecOut, Timed = true,
			Output = ( gate, a ) =>
			{
				double t = gate.World.CurTime;
				var x = V( a[0] );
				double dT = t - (gate["LastT"] is double lt ? lt : t);
				gate["LastT"] = t;
				var integral = (gate["Integral"] is Vec3 iv ? iv : Vec3.Zero) + x * dT;
				double tempInt = integral.Length;
				if ( tempInt > 100000 ) integral = Normalized( integral ) * 100000;
				if ( tempInt < -100000 ) integral = Normalized( integral ) * -100000;
				gate["Integral"] = integral;
				return integral;
			},
			Reset = gate => { gate["Integral"] = Vec3.Zero; gate["LastT"] = gate.World.CurTime; },
			Label = ( o, a ) => Fmt( "int(%s) = (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_mux", Name = "Multiplexer", Description = "Selects between 8 different vectors based on a number.",
			Inputs = new[] { "Sel", "A", "B", "C", "D", "E", "F", "G", "H" },
			InputTypes = new[] { "NORMAL", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR" },
			CompactInputs = 3, OutputTypes = VecOut,
			Output = ( gate, a ) =>
			{
				// With Sel unwired, compaction moves the first vector into Sel's place.
				if ( a[0] is double sel )
				{
					sel = Math.Floor( sel );
					if ( sel > 0 && sel <= 8 ) return Pick( a, sel );
				}
				return Vec3.Zero;
			},
			Label = ( o, a ) => Fmt( "Select: %s  Out: (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_dmx", Name = "Demultiplexer", Description = "Outputs a vector to one of 8 outputs based on a number.",
			Inputs = new[] { "Sel", "In" }, InputTypes = new[] { "NORMAL", "VECTOR" },
			Outputs = AtoH, OutputTypes = Vectors8,
			OutputMulti = ( gate, a ) =>
			{
				var outs = Enumerable.Repeat<object?>( Vec3.Zero, 8 ).ToArray();
				double sel = Math.Floor( N( a[0] ) );
				if ( sel > 0 && sel <= 8 ) outs[(int)sel - 1] = a[1];
				return outs;
			},
			Label = ( o, a ) =>
			{
				var v = a[1] is Vec3 x ? x : Vec3.Zero;
				return Fmt( "Select: %s, In: (%d,%d,%d)", a[0], v.X, v.Y, v.Z );
			},
		} );

		g.Add( new GateAction
		{
			Key = "vector_latch", Name = "Latch", Description = "Stores a vector when Clk is nonzero.",
			Inputs = new[] { "In", "Clk" }, InputTypes = new[] { "VECTOR", "NORMAL" }, OutputTypes = VecOut,
			Output = ( gate, a ) =>
			{
				bool clk = N( a[1] ) > 0;
				if ( !Eq( gate["PrevClk"], clk ) )
				{
					gate["PrevClk"] = clk;
					if ( clk ) gate["LatchStore"] = V( a[0] );
				}
				return gate["LatchStore"] ?? Vec3.Zero;
			},
			Reset = gate => { gate["LatchStore"] = Vec3.Zero; gate["PrevValue"] = 0.0; },
			Label = ( o, a ) => Fmt( "Latch Data: %s  Clock: %s  Out: (%d,%d,%d)", Xyz( o, a[0], a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_dlatch", Name = "D-Latch", Description = "Stores a vector when Clk changes and is nonzero.",
			Inputs = new[] { "In", "Clk" }, InputTypes = new[] { "VECTOR", "NORMAL" }, OutputTypes = VecOut,
			Output = ( gate, a ) =>
			{
				if ( N( a[1] ) > 0 ) gate["LatchStore"] = V( a[0] );
				return gate["LatchStore"] ?? Vec3.Zero;
			},
			Reset = gate => gate["LatchStore"] = Vec3.Zero,
			Label = ( o, a ) => Fmt( "Latch Data: %s  Clock: %s  Out: (%d,%d,%d)", Xyz( o, a[0], a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_compeq", Name = "Equal",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => VEq( V( a[0] ), V( a[1] ) ) ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "(%s == %s) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_compineq", Name = "Not Equal",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => VEq( V( a[0] ), V( a[1] ) ) ? 0.0 : 1.0,
			Label = ( o, a ) => Fmt( "(%s != %s) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_complt", Name = "Less Than",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = new[] { "NORMAL" },
			// Returns nil (-> 0) when not less.
			Output = ( gate, a ) => V( a[0] ).Length < V( a[1] ).Length ? 1.0 : null,
			Label = ( o, a ) => Fmt( "(|%s| < |%s|) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_complteq", Name = "Less Than or Equal To",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => V( a[0] ).Length <= V( a[1] ).Length ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "(|%s| <= |%s|) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_compgt", Name = "Greater Than",
			Inputs = AB, InputTypes = VecVecIn,
			Output = ( gate, a ) => V( a[0] ).Length > V( a[1] ).Length ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "(|%s| > |%s|) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_compgteq", Name = "Greater Than or Equal To",
			Inputs = AB, InputTypes = VecVecIn,
			Output = ( gate, a ) => V( a[0] ).Length >= V( a[1] ).Length ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "(|%s| >= |%s|) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_positive", Name = "Positive",
			Description = "Outputs a vector with its components converted to positive numbers.",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => { var x = V( a[0] ); return new Vec3( Math.Abs( x.X ), Math.Abs( x.Y ), Math.Abs( x.Z ) ); },
			Label = ( o, a ) => Fmt( "abs(%s) = (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_round", Name = "Round",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => { var x = V( a[0] ); return new Vec3( Round( x.X ), Round( x.Y ), Round( x.Z ) ); },
			Label = ( o, a ) => Fmt( "round(%s) = (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_max", Name = "Largest",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => V( a[0] ).Length > V( a[1] ).Length ? V( a[0] ) : V( a[1] ),
			Label = ( o, a ) => Fmt( "max(%s , %s) = (%d,%d,%d)", Xyz( o, a[0], a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_min", Name = "Smallest",
			Inputs = AB, InputTypes = VecVecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => V( a[0] ).Length < V( a[1] ).Length ? V( a[0] ) : V( a[1] ),
			Label = ( o, a ) => Fmt( "min(%s , %s) = (%d,%d,%d)", Xyz( o, a[0], a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_shiftl", Name = "Shift Components Left",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => { var x = V( a[0] ); return new Vec3( x.Y, x.Z, x.X ); },
			Label = ( o, a ) => Fmt( "shiftL(%s) = (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_shiftr", Name = "Shift Components Right",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = VecOut,
			Output = ( gate, a ) => { var x = V( a[0] ); return new Vec3( x.Z, x.X, x.Y ); },
			Label = ( o, a ) => Fmt( "shiftR(%s) = (%d,%d,%d)", Xyz( o, a[0] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_isinworld", Name = "Is In World", Description = "Outputs 1 if a vector is within the world bounds.",
			Inputs = new[] { "A" }, InputTypes = VecIn,
			Output = ( gate, a ) => gate.World.IsInWorld( V( a[0] ) ) ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "isInWorld(%s) = %d", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_tostr", Name = "To String",
			Inputs = new[] { "A" }, InputTypes = VecIn, OutputTypes = new[] { "STRING" },
			Output = ( gate, a ) => { var x = V( a[0] ); return "[" + Lua.Num( x.X ) + "," + Lua.Num( x.Y ) + "," + Lua.Num( x.Z ) + "]"; },
			// Out is spliced into the format string itself.
			Label = ( o, a ) => Fmt( "toString(%s) = \"" + Cat( o ) + "\"", a[0] ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_select", Name = "Select",
			Inputs = new[] { "Choice", "A", "B", "C", "D", "E", "F", "G", "H" },
			InputTypes = new[] { "NORMAL", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR", "VECTOR" },
			OutputTypes = VecOut,
			Output = ( gate, a ) => Pick( a, Clamp( N( a[0] ), 1, 8 ) ),
			Label = ( o, a ) => Fmt( "select(%s) = %s", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_rotate", Name = "Rotate", Description = "Rotates a vector by the given angle.",
			Inputs = AB, InputTypes = new[] { "VECTOR", "ANGLE" }, OutputTypes = VecOut,
			Output = ( gate, a ) => Rotate( V( a[0] ), A( a[1] ) ),
			Label = ( o, a ) => Fmt( "rotate(%s, %s) = " + Tostr( o ), a[0], a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_mulcomp", Name = "Multiplication (component)", Description = "Multiplies a vector by a number.",
			Inputs = AB, InputTypes = new[] { "VECTOR", "NORMAL" }, OutputTypes = VecOut,
			Output = ( gate, a ) => { var x = V( a[0] ); double b = N( a[1] ); return new Vec3( x.X * b, x.Y * b, x.Z * b ); },
			Label = ( o, a ) => Fmt( "%s * %s = (%d,%d,%d)", Xyz( o, a[0], a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "vector_clampn", Name = "Clamp (numbers)", Description = "Clamps the vector's components between numbers Min and Max.",
			Inputs = new[] { "A", "Min", "Max" }, InputTypes = new[] { "VECTOR", "NORMAL", "NORMAL" }, OutputTypes = VecOut,
			Output = ( gate, a ) =>
			{
				var x = V( a[0] ); double min = N( a[1] ), max = N( a[2] );
				if ( min > max ) (min, max) = (max, min);
				return new Vec3( Clamp( x.X, min, max ), Clamp( x.Y, min, max ), Clamp( x.Z, min, max ) );
			},
			Label = ClampLabel,
		} );

		g.Add( new GateAction
		{
			Key = "vector_clampv", Name = "Clamp (vectors)", Description = "Clamps the vector between vectors Min and Max.",
			Inputs = new[] { "A", "Min", "Max" }, InputTypes = new[] { "VECTOR", "VECTOR", "VECTOR" }, OutputTypes = VecOut,
			Output = ( gate, a ) =>
			{
				// Lua swaps the components in place on the input objects; the result is the same.
				var x = V( a[0] ); var min = V( a[1] ); var max = V( a[2] );
				double x0 = min.X, x1 = max.X, y0 = min.Y, y1 = max.Y, z0 = min.Z, z1 = max.Z;
				if ( x0 > x1 ) (x0, x1) = (x1, x0);
				if ( y0 > y1 ) (y0, y1) = (y1, y0);
				if ( z0 > z1 ) (z0, z1) = (z1, z0);
				return new Vec3( Clamp( x.X, x0, x1 ), Clamp( x.Y, y0, y1 ), Clamp( x.Z, z0, z1 ) );
			},
			Label = ClampLabel,
		} );

		g.Category();
	}
}
