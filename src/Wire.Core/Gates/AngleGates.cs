using System;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/angle.lua</summary>
static class AngleGates
{
	static readonly string[] AtoH = { "A", "B", "C", "D", "E", "F", "G", "H" };
	static readonly string[] Angles8 = { "ANGLE", "ANGLE", "ANGLE", "ANGLE", "ANGLE", "ANGLE", "ANGLE", "ANGLE" };
	static readonly string[] AngleOut = { "ANGLE" };

	/// <summary>Out.p, Out.y, Out.r as label format arguments.</summary>
	static object[] Pyr( object o ) { var a = A( o ); return new object[] { a.P, a.Y, a.R }; }

	static object?[] Args( params object?[] a ) => a;

	static object?[] Cat3( object?[] head, object o )
	{
		var tail = Pyr( o );
		var r = new object?[head.Length + 3];
		head.CopyTo( r, 0 );
		tail.CopyTo( r, head.Length );
		return r;
	}

	/// <summary>"Clamp(" .. A .. "," .. Min .. "," .. Max .. ") = " .. tostring(Out)</summary>
	static string ClampLabel( object o, object[] a ) => "Clamp(" + Cat( a[0] ) + "," + Cat( a[1] ) + "," + Cat( a[2] ) + ") = " + Tostr( o );

	public static void Register( GateGroup g )
	{
		g.Category( "Angle" );

		g.Add( new GateAction
		{
			Key = "angle_add", Name = "Addition",
			Inputs = AtoH, InputTypes = Angles8, CompactInputs = 2, OutputTypes = AngleOut,
			Output = ( gate, a ) =>
			{
				var sum = A( a[0] );
				for ( int i = 1; i < a.Length; i++ ) sum += A( a[i] );
				return sum;
			},
			Label = ( o, a ) => Fmt( "Addition = (%d,%d,%d)", Pyr( o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_sub", Name = "Subtraction",
			Inputs = new[] { "A", "B" }, InputTypes = new[] { "ANGLE", "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => A( a[0] ) - A( a[1] ),
			Label = ( o, a ) => Fmt( "%s - %s = (%d,%d,%d)", Cat3( Args( a[0], a[1] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_neg", Name = "Negate",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => { var x = A( a[0] ); return new Ang( -x.P, -x.Y, -x.R ); },
			Label = ( o, a ) => Fmt( "-%s = (%d,%d,%d)", Cat3( Args( a[0] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_mul", Name = "Multiplication",
			Inputs = new[] { "A", "B" }, InputTypes = new[] { "ANGLE", "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => { var x = A( a[0] ); var y = A( a[1] ); return new Ang( x.P * y.P, x.Y * y.Y, x.R * y.R ); },
			Label = ( o, a ) => Fmt( "%s * %s = (%d,%d,%d)", Cat3( Args( a[0], a[1] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_derive", Name = "Delta", Description = "Outputs the rate of change of the angle.",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" }, OutputTypes = AngleOut, Timed = true,
			Output = ( gate, a ) =>
			{
				double t = gate.World.CurTime;
				var x = A( a[0] );
				double dT = t - N( gate["LastT"] );
				var dA = x - A( gate["LastA"] );
				gate["LastT"] = t;
				gate["LastA"] = x;
				if ( dT != 0 ) return new Ang( dA.P / dT, dA.Y / dT, dA.R / dT );
				return Ang.Zero;
			},
			Reset = gate => { gate["LastT"] = gate.World.CurTime; gate["LastA"] = Ang.Zero; },
			Label = ( o, a ) => Fmt( "diff(%s) = (%d,%d,%d)", Cat3( Args( a[0] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_divide", Name = "Division",
			Inputs = new[] { "A", "B" }, InputTypes = new[] { "ANGLE", "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) =>
			{
				var x = A( a[0] ); var y = A( a[1] );
				if ( AEq( y, Ang.Zero ) ) return Ang.Zero;
				return new Ang( x.P / y.P, x.Y / y.Y, x.R / y.R );
			},
			Label = ( o, a ) => Fmt( "%s / %s = (%d,%d,%d)", Cat3( Args( a[0], a[1] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_convto", Name = "Compose", Description = "Combines three numbers into an angle.",
			Inputs = new[] { "Pitch", "Yaw", "Roll" }, InputTypes = new[] { "NORMAL", "NORMAL", "NORMAL" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => new Ang( N( a[0] ), N( a[1] ), N( a[2] ) ),
			Label = ( o, a ) => Fmt( "angle(%s,%s,%s) = (%d,%d,%d)", Cat3( Args( a[0], a[1], a[2] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_convfrom", Name = "Decompose", Description = "Splits an angle into three numbers.",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" },
			Outputs = new[] { "Pitch", "Yaw", "Roll" },
			OutputMulti = ( gate, a ) => { var x = A( a[0] ); return new object?[] { x.P, x.Y, x.R }; },
			Label = ( o, a ) => Fmt( "%s -> Pitch:%d Yaw:%d Roll:%d", a[0], O( o, "Pitch" ), O( o, "Yaw" ), O( o, "Roll" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_ident", Name = "Identity",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => A( a[0] ),
			Label = ( o, a ) => Fmt( "%s = (%d,%d,%d)", Cat3( Args( a[0] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_shiftl", Name = "Shift Components Left",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => { var x = A( a[0] ); return new Ang( x.Y, x.R, x.P ); },
			Label = ( o, a ) => Fmt( "shiftL(%s) = (%d,%d,%d)", Cat3( Args( a[0] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_shiftr", Name = "Shift Components Right",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => { var x = A( a[0] ); return new Ang( x.R, x.P, x.Y ); },
			Label = ( o, a ) => Fmt( "shiftR(%s) = (%d,%d,%d)", Cat3( Args( a[0] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_fruvecs", Name = "Direction - (forward, up, right)",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" },
			Outputs = new[] { "Forward", "Up", "Right" }, OutputTypes = new[] { "VECTOR", "VECTOR", "VECTOR" },
			Timed = true,
			OutputMulti = ( gate, a ) =>
			{
				var (f, r, u) = AngleVectors( A( a[0] ) );
				return new object?[] { f, u, r };
			},
			Label = ( o, a ) =>
			{
				var f = V( O( o, "Forward" ) ); var u = V( O( o, "Up" ) ); var r = V( O( o, "Right" ) );
				return Fmt( "Forward = (%f , %f , %f)\nUp = (%f , %f , %f)\nRight = (%f , %f , %f)",
					f.X, f.Y, f.Z, u.X, u.Y, u.Z, r.X, r.Y, r.Z );
			},
		} );

		g.Add( new GateAction
		{
			Key = "angle_norm", Name = "Normalize", Description = "Makes the angle fit within +/-180 degrees.",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => { var x = A( a[0] ); return new Ang( NormalizeAngle( x.P ), NormalizeAngle( x.Y ), NormalizeAngle( x.R ) ); },
			Label = ( o, a ) => Fmt( "normalize(%s) = (%d,%d,%d)", Cat3( Args( a[0] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_tostr", Name = "To String",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" }, OutputTypes = new[] { "STRING" },
			Output = ( gate, a ) => { var x = A( a[0] ); return "[" + Lua.Num( x.P ) + "," + Lua.Num( x.Y ) + "," + Lua.Num( x.R ) + "]"; },
			// Out is spliced into the format string itself.
			Label = ( o, a ) => Fmt( "toString(%s) = \"" + Cat( o ) + "\"", a[0] ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_compeq", Name = "Equal",
			Inputs = new[] { "A", "B" }, InputTypes = new[] { "ANGLE", "ANGLE" }, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => AEq( A( a[0] ), A( a[1] ) ) ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "(%s == %s) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_compineq", Name = "Not Equal",
			Inputs = new[] { "A", "B" }, InputTypes = new[] { "ANGLE", "ANGLE" }, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => AEq( A( a[0] ), A( a[1] ) ) ? 0.0 : 1.0,
			Label = ( o, a ) => Fmt( "(%s != %s) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_round", Name = "Round",
			Inputs = new[] { "A" }, InputTypes = new[] { "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => { var x = A( a[0] ); return new Ang( Round( x.P ), Round( x.Y ), Round( x.R ) ); },
			Label = ( o, a ) => Fmt( "round(%s) = (%d,%d,%d)", Cat3( Args( a[0] ), o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_select", Name = "Select",
			Inputs = new[] { "Choice", "A", "B", "C", "D", "E", "F", "G", "H" },
			InputTypes = new[] { "NORMAL", "ANGLE", "ANGLE", "ANGLE", "ANGLE", "ANGLE", "ANGLE", "ANGLE", "ANGLE" },
			OutputTypes = AngleOut,
			Output = ( gate, a ) => Pick( a, Clamp( N( a[0] ), 1, 8 ) ),
			Label = ( o, a ) => Fmt( "select(%s) = %s", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_mulcomp", Name = "Multiplication (component)",
			Inputs = new[] { "A", "B" }, InputTypes = new[] { "ANGLE", "NORMAL" }, OutputTypes = AngleOut,
			Output = ( gate, a ) => { var x = A( a[0] ); double b = N( a[1] ); return new Ang( x.P * b, x.Y * b, x.R * b ); },
			Label = ( o, a ) => Fmt( "%s * %s = " + Tostr( o ), a[0], a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "angle_clampn", Name = "Clamp (numbers)",
			Inputs = new[] { "A", "Min", "Max" }, InputTypes = new[] { "ANGLE", "NORMAL", "NORMAL" }, OutputTypes = AngleOut,
			Output = ( gate, a ) =>
			{
				var x = A( a[0] ); double min = N( a[1] ), max = N( a[2] );
				if ( min > max ) (min, max) = (max, min);
				return new Ang( Clamp( x.P, min, max ), Clamp( x.Y, min, max ), Clamp( x.R, min, max ) );
			},
			Label = ClampLabel,
		} );

		g.Add( new GateAction
		{
			Key = "angle_clampa", Name = "Clamp (angles)",
			Inputs = new[] { "A", "Min", "Max" }, InputTypes = new[] { "ANGLE", "ANGLE", "ANGLE" }, OutputTypes = AngleOut,
			Output = ( gate, a ) =>
			{
				// Lua swaps the components in place on the input objects; the result is the same.
				var x = A( a[0] ); var min = A( a[1] ); var max = A( a[2] );
				double p0 = min.P, p1 = max.P, y0 = min.Y, y1 = max.Y, r0 = min.R, r1 = max.R;
				if ( p0 > p1 ) (p0, p1) = (p1, p0);
				if ( y0 > y1 ) (y0, y1) = (y1, y0);
				if ( r0 > r1 ) (r0, r1) = (r1, r0);
				return new Ang( Clamp( x.P, p0, p1 ), Clamp( x.Y, y0, y1 ), Clamp( x.R, r0, r1 ) );
			},
			Label = ClampLabel,
		} );

		g.Category();
	}
}
