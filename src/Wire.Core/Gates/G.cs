using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Wire.Gates;

/// <summary>Short helpers for gate bodies, which are written against Lua's loose typing.</summary>
static class G
{
	/// <summary>A wire value as a number. Gate inputs are typed, so a non-number here is a port bug: fail loudly.</summary>
	public static double N( object? v ) => v is double d ? d : throw new InvalidCastException( $"expected number, got {v?.GetType().Name ?? "nil"}" );
	public static string Str( object? v ) => v as string ?? throw new InvalidCastException( $"expected string, got {v?.GetType().Name ?? "nil"}" );
	public static Vec3 V( object? v ) => v is Vec3 x ? x : throw new InvalidCastException( $"expected vector, got {v?.GetType().Name ?? "nil"}" );
	public static Ang A( object? v ) => v is Ang x ? x : throw new InvalidCastException( $"expected angle, got {v?.GetType().Name ?? "nil"}" );
	/// <summary>tostring for label concatenation.</summary>
	public static string S( object? v ) => Lua.ToStr( v );
	public static double B( bool b ) => b ? 1.0 : 0.0;
	/// <summary>Lua == for gate state (numbers, booleans, strings, nil): NaN is never equal.</summary>
	public static bool Eq( object? a, object? b )
	{
		if ( a is null || b is null ) return a is null && b is null;
		if ( a is double x && b is double y ) return x == y;
		if ( a is Vec3 v && b is Vec3 w ) return VEq( v, w );
		if ( a is Ang p && b is Ang q ) return AEq( p, q );
		if ( a is string || a is bool || a is WireEntityRef ) return a.Equals( b );
		return ReferenceEquals( a, b );
	}

	/// <summary>GMod Vector __eq: every component equal (so NaN components are never equal).</summary>
	public static bool VEq( Vec3 a, Vec3 b ) => a.X == b.X && a.Y == b.Y && a.Z == b.Z;
	public static bool AEq( Ang a, Ang b ) => a.P == b.P && a.Y == b.Y && a.R == b.R;

	/// <summary>The value's truthiness in a Lua condition.</summary>
	public static bool T( object? v ) => Lua.Truthy( v );

	/// <summary>
	/// The `..` operator: numbers and strings only. Anything else is the Lua error "attempt to
	/// concatenate", raised as InvalidCastException so the overlay drops the label like a failed label call.
	/// </summary>
	public static string Cat( object? v ) => v switch
	{
		double d => Lua.Num( d ),
		string s => s,
		_ => throw new InvalidCastException( $"attempt to concatenate a {LuaType( v )} value" ),
	};

	/// <summary>type(v) for wire values, with GMod's userdata type names.</summary>
	public static string LuaType( object? v ) => v switch
	{
		null => "nil",
		double => "number",
		string => "string",
		bool => "boolean",
		Vec3 => "Vector",
		Ang => "Angle",
		WireEntityRef r => (r.Target as ILuaTypeName)?.LuaTypeName ?? "Entity",
		IWireEntity e => (e as ILuaTypeName)?.LuaTypeName ?? "Entity",
		_ => "table",
	};

	/// <summary>
	/// GMod tostring: numbers as Lua, Vector "%f %f %f", Angle "%.3f %.3f %.3f", entities
	/// "Entity [idx][class]" / "[NULL Entity]", tables "table: 0x...".
	/// </summary>
	public static string Tostr( object? v ) => v switch
	{
		null => "nil",
		double d => Lua.Num( d ),
		string s => s,
		bool b => b ? "true" : "false",
		Vec3 x => $"{CFloat( x.X, 6 )} {CFloat( x.Y, 6 )} {CFloat( x.Z, 6 )}",
		Ang a => $"{CFloat( a.P, 3 )} {CFloat( a.Y, 3 )} {CFloat( a.R, 3 )}",
		WireEntityRef r => r.IsValid ? r.Target!.ToString()! : "[NULL Entity]",
		IWireEntity e => e.IsValid ? e.ToString()! : "[NULL Entity]",
		_ => "table: 0x" + TableId( v ).ToString( "x8" ),
	};

	static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, object> tableIds = new();
	static int nextTableId = 0x100000;

	/// <summary>Stable per-object id standing in for a Lua table address.</summary>
	static int TableId( object v ) => (int)tableIds.GetValue( v, _ => nextTableId += 0x40 );

	/// <summary>C printf "%.{prec}f" (inf, -inf, nan, -nan like LuaJIT's formatter).</summary>
	public static string CFloat( double d, int prec )
	{
		if ( double.IsNaN( d ) ) return double.IsNegative( d ) ? "-nan" : "nan";
		if ( double.IsInfinity( d ) ) return d > 0 ? "inf" : "-inf";
		return d.ToString( "F" + prec, CultureInfo.InvariantCulture );
	}

	static double FmtNum( object? v, int arg )
	{
		if ( v is double d ) return d;
		if ( v is string s && Lua.ToNumber( s ) is double n ) return n;
		throw new InvalidCastException( $"bad argument #{arg} to 'format' (number expected, got {(v is string ? "string" : LuaType( v ))})" );
	}

	/// <summary>%q as LuaJIT's strfmt_putquoted.</summary>
	public static string Quote( string s )
	{
		var sb = new StringBuilder( "\"" );
		for ( int i = 0; i < s.Length; i++ )
		{
			char c = s[i];
			if ( c == '"' || c == '\\' || c == '\n' ) { sb.Append( '\\' ).Append( c ); }
			else if ( c < 32 || c == 127 )
			{
				sb.Append( '\\' );
				bool nextDigit = i + 1 < s.Length && char.IsAsciiDigit( s[i + 1] );
				if ( c >= 100 || nextDigit ) sb.Append( ((int)c).ToString( "000", CultureInfo.InvariantCulture ) );
				else sb.Append( ((int)c).ToString( CultureInfo.InvariantCulture ) );
			}
			else sb.Append( c );
		}
		return sb.Append( '"' ).ToString();
	}

	/// <summary>
	/// string.format as LuaJIT 2.1: %d/%i (int64 truncation), %u %x %X %o %c, %f %e %g (C formatting),
	/// %s (tostring incl. __tostring), %q and %%, with flags, width and precision.
	/// </summary>
	public static string Fmt( string fmt, params object?[] args )
	{
		var sb = new StringBuilder();
		int ai = 0;
		for ( int i = 0; i < fmt.Length; i++ )
		{
			char c = fmt[i];
			if ( c != '%' ) { sb.Append( c ); continue; }
			if ( ++i >= fmt.Length ) throw new InvalidCastException( "invalid option '%' to 'format'" );
			if ( fmt[i] == '%' ) { sb.Append( '%' ); continue; }
			int start = i;
			while ( i < fmt.Length && "-+ #0".IndexOf( fmt[i] ) >= 0 ) i++;
			var flags = fmt.Substring( start, i - start );
			int width = 0;
			while ( i < fmt.Length && char.IsAsciiDigit( fmt[i] ) ) width = width * 10 + (fmt[i++] - '0');
			int prec = -1;
			if ( i < fmt.Length && fmt[i] == '.' )
			{
				i++; prec = 0;
				while ( i < fmt.Length && char.IsAsciiDigit( fmt[i] ) ) prec = prec * 10 + (fmt[i++] - '0');
			}
			if ( i >= fmt.Length ) throw new InvalidCastException( "invalid option to 'format'" );
			char conv = fmt[i];
			int argn = ai + 2;
			if ( ai >= args.Length ) throw new InvalidCastException( $"bad argument #{argn} to 'format' (no value)" );
			var arg = args[ai++];
			string body;
			bool numeric = true, negative = false;
			switch ( conv )
			{
				case 'd': case 'i':
				{
					long k = Lua.ToLong( FmtNum( arg, argn ) );
					negative = k < 0;
					body = negative ? ((ulong)(-(k + 1)) + 1).ToString( CultureInfo.InvariantCulture ) : k.ToString( CultureInfo.InvariantCulture );
					if ( prec >= 0 ) body = body.PadLeft( prec, '0' );
					break;
				}
				case 'u': case 'x': case 'X': case 'o':
				{
					ulong k = (ulong)Lua.ToLong( FmtNum( arg, argn ) );
					body = conv switch
					{
						'x' => k.ToString( "x" ),
						'X' => k.ToString( "X" ),
						'o' => Convert.ToString( (long)k, 8 ),
						_ => k.ToString( CultureInfo.InvariantCulture ),
					};
					if ( prec >= 0 ) body = body.PadLeft( prec, '0' );
					if ( flags.Contains( '#' ) && k != 0 ) body = conv == 'o' ? "0" + body : conv == 'x' ? "0x" + body : conv == 'X' ? "0X" + body : body;
					break;
				}
				case 'c':
					body = ((char)(Lua.ToInt( FmtNum( arg, argn ) ) & 0xFF)).ToString();
					numeric = false;
					break;
				case 'f': case 'F': case 'e': case 'E': case 'g': case 'G':
				{
					double d = FmtNum( arg, argn );
					negative = double.IsNegative( d );
					body = CNumber( Math.Abs( d ), conv, prec < 0 ? 6 : prec, flags.Contains( '#' ) );
					if ( double.IsNaN( d ) ) body = char.IsUpper( conv ) ? "NAN" : "nan";
					break;
				}
				case 's':
				{
					body = Tostr( arg );
					if ( prec >= 0 && body.Length > prec ) body = body.Substring( 0, prec );
					numeric = false;
					break;
				}
				case 'q':
					if ( arg is not string && arg is not double ) throw new InvalidCastException( $"bad argument #{argn} to 'format' (string expected, got {LuaType( arg )})" );
					sb.Append( Quote( Tostr( arg ) ) );
					continue;
				default:
					throw new InvalidCastException( $"invalid option '%{conv}' to 'format'" );
			}
			string sign = numeric ? (negative ? "-" : flags.Contains( '+' ) ? "+" : flags.Contains( ' ' ) ? " " : "") : "";
			bool finite = !(body.StartsWith( "inf" ) || body.StartsWith( "nan" ) || body.StartsWith( "INF" ) || body.StartsWith( "NAN" ));
			int pad = width - sign.Length - body.Length;
			if ( pad <= 0 ) sb.Append( sign ).Append( body );
			else if ( flags.Contains( '-' ) ) sb.Append( sign ).Append( body ).Append( ' ', pad );
			else if ( numeric && finite && flags.Contains( '0' ) && !((conv == 'd' || conv == 'i' || conv == 'x' || conv == 'X' || conv == 'o' || conv == 'u') && prec >= 0) )
				sb.Append( sign ).Append( '0', pad ).Append( body );
			else sb.Append( ' ', pad ).Append( sign ).Append( body );
		}
		return sb.ToString();
	}

	/// <summary>C %f / %e / %g of a non-negative value.</summary>
	static string CNumber( double d, char conv, int prec, bool alt )
	{
		bool upper = char.IsUpper( conv );
		if ( double.IsInfinity( d ) ) return upper ? "INF" : "inf";
		if ( double.IsNaN( d ) ) return upper ? "NAN" : "nan";
		switch ( char.ToLowerInvariant( conv ) )
		{
			case 'f':
			{
				var s = d.ToString( "F" + prec, CultureInfo.InvariantCulture );
				return alt && prec == 0 ? s + "." : s;
			}
			case 'e':
				return CExp( d, prec, upper, alt );
			default:
			{
				int p = prec == 0 ? 1 : prec;
				int x = d == 0 ? 0 : (int)Math.Floor( Math.Log10( d ) );
				// The exponent after rounding to p significant digits decides the style.
				var e = CExp( d, p - 1, false, false );
				x = int.Parse( e.Substring( e.IndexOf( 'e' ) + 1 ), CultureInfo.InvariantCulture );
				string r;
				if ( x < -4 || x >= p ) r = CExp( d, p - 1, upper, alt );
				else r = d.ToString( "F" + (p - 1 - x), CultureInfo.InvariantCulture );
				if ( !alt )
				{
					int ei = r.IndexOfAny( new[] { 'e', 'E' } );
					string mant = ei >= 0 ? r.Substring( 0, ei ) : r, rest = ei >= 0 ? r.Substring( ei ) : "";
					if ( mant.Contains( '.' ) ) mant = mant.TrimEnd( '0' ).TrimEnd( '.' );
					r = mant + rest;
				}
				return r;
			}
		}
	}

	static string CExp( double d, int prec, bool upper, bool alt )
	{
		var s = d.ToString( (upper ? "E" : "e") + prec, CultureInfo.InvariantCulture ); // 1.5e+003
		int ei = s.IndexOfAny( new[] { 'e', 'E' } );
		var mant = s.Substring( 0, ei );
		int exp = int.Parse( s.Substring( ei + 1 ), CultureInfo.InvariantCulture );
		if ( alt && prec == 0 ) mant += ".";
		return mant + (upper ? "E" : "e") + (exp < 0 ? "-" : "+") + Math.Abs( exp ).ToString( "00", CultureInfo.InvariantCulture );
	}

	/// <summary>GMod math.Clamp(v, lo, hi) = math.min(math.max(v, lo), hi), with LuaJIT NaN behaviour.</summary>
	public static double Clamp( double v, double lo, double hi ) => Lua.Min( Lua.Max( v, lo ), hi );

	/// <summary>GMod math.Round(x, idp) = math.floor(x * 10^idp + 0.5) / 10^idp.</summary>
	public static double Round( double x, double idp = 0 )
	{
		double mult = Math.Pow( 10, idp );
		return Math.Floor( x * mult + 0.5 ) / mult;
	}

	/// <summary>math.NormalizeAngle: (a + 180) % 360 - 180 with Lua's floored %.</summary>
	public static double NormalizeAngle( double a ) => Lua.Mod( a + 180, 360 ) - 180;

	/// <summary>math.AngleDifference.</summary>
	public static double AngleDifference( double a, double b )
	{
		double diff = NormalizeAngle( a - b );
		return diff < 180 ? diff : diff - 360;
	}

	/// <summary>LuaJIT math.deg / math.rad multiply by a constant.</summary>
	public static double Deg( double r ) => r * 57.29577951308232;
	public static double Rad( double d ) => d * 0.017453292519943295;

	/// <summary>math.random(): the server's RNG. Replaceable for deterministic tests.</summary>
	public static Random Rng { get; set; } = new();

	/// <summary>Reads a Lua table with number keys (gate.LatchStore[k]): -0 is 0, NaN finds nothing.</summary>
	public static object? TGet( Dictionary<double, object> t, double k )
	{
		if ( double.IsNaN( k ) ) return null;
		return t.TryGetValue( k == 0 ? 0.0 : k, out var v ) ? v : null;
	}

	/// <summary>t[k] = v for a number key. NaN keys are a Lua error; assigning nil removes.</summary>
	public static void TSet( Dictionary<double, object> t, double k, object? v )
	{
		if ( double.IsNaN( k ) ) throw new WireException( "table index is NaN" );
		if ( v == null ) t.Remove( k == 0 ? 0.0 : k ); else t[k == 0 ? 0.0 : k] = v;
	}

	/// <summary>Source AngleVectors: (forward, right, up) of an angle.</summary>
	public static (Vec3 Forward, Vec3 Right, Vec3 Up) AngleVectors( Ang a )
	{
		double sy = Math.Sin( Rad( a.Y ) ), cy = Math.Cos( Rad( a.Y ) );
		double sp = Math.Sin( Rad( a.P ) ), cp = Math.Cos( Rad( a.P ) );
		double sr = Math.Sin( Rad( a.R ) ), cr = Math.Cos( Rad( a.R ) );
		var forward = new Vec3( cp * cy, cp * sy, -sp );
		var right = new Vec3( -1 * sr * sp * cy + -1 * cr * -sy, -1 * sr * sp * sy + -1 * cr * cy, -1 * sr * cp );
		var up = new Vec3( cr * sp * cy + -sr * -sy, cr * sp * sy + -sr * cy, cr * cp );
		return (forward, right, up);
	}

	/// <summary>Vector:Rotate(ang) (Source VectorRotate): x * forward + y * left + z * up.</summary>
	public static Vec3 Rotate( Vec3 v, Ang a )
	{
		var (f, r, u) = AngleVectors( a );
		return new Vec3(
			v.X * f.X - v.Y * r.X + v.Z * u.X,
			v.X * f.Y - v.Y * r.Y + v.Z * u.Y,
			v.X * f.Z - v.Y * r.Z + v.Z * u.Z );
	}

	/// <summary>Vector:Angle() (Source VectorAngles): pitch and yaw in [0, 360), roll 0.</summary>
	public static Ang VectorAngle( Vec3 v )
	{
		double yaw, pitch;
		if ( v.Y == 0 && v.X == 0 )
		{
			yaw = 0;
			pitch = v.Z > 0 ? 270 : 90;
		}
		else
		{
			yaw = Math.Atan2( v.Y, v.X ) * 180 / Math.PI;
			if ( yaw < 0 ) yaw += 360;
			double tmp = Math.Sqrt( v.X * v.X + v.Y * v.Y );
			pitch = Math.Atan2( -v.Z, tmp ) * 180 / Math.PI;
			if ( pitch < 0 ) pitch += 360;
		}
		return new Ang( pitch, yaw, 0 );
	}

	/// <summary>Vector:GetNormalized(): zero stays zero.</summary>
	public static Vec3 Normalized( Vec3 v )
	{
		double l = v.Length;
		return l == 0 ? Vec3.Zero : v / l;
	}

	/// <summary>A WIRELINK input as something with ReadCell/WriteCell, or null (nil, NULL or no memory).</summary>
	public static IWireMemory? Mem( object? v ) => v switch
	{
		IWireEntity { IsValid: false } => null,
		IWireMemory m => m,
		WireEntityRef r => r.IsValid ? r.Target as IWireMemory : null,
		_ => null,
	};

	/// <summary>
	/// ({...})[k] for a gate body's varargs after the first argument (a[1..]): only integral k in
	/// 1..#varargs finds a value, anything else (fractions, NaN) is nil.
	/// </summary>
	public static object? Pick( object[] a, double k )
	{
		if ( !(k >= 1 && k <= a.Length - 1) || k != Math.Floor( k ) ) return null;
		return a[(int)k];
	}

	/// <summary>Output map of a multi-output gate as passed to its label (Out.Name in Lua).</summary>
	public static object? O( object outs, string name ) => ((IDictionary<string, object>)outs)[name];
}

/// <summary>Optional: an engine entity whose Lua type() is not "Entity" (Player, NPC, Weapon...).</summary>
public interface ILuaTypeName
{
	string LuaTypeName { get; }
}
