using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/string.lua</summary>
public static class StringGates
{
	/// <summary>max string length of 64k</summary>
	const int MaxLen = 64 * 1024;

	static readonly string[] S1 = { "STRING" };
	static readonly string[] S2 = { "STRING", "STRING" };
	static readonly string[] StrOut = { "STRING" };

	/// <summary>GMod string.Explode(separator, str) without the pattern flag (plain find).</summary>
	public static List<object> Explode( string separator, string str )
	{
		var ret = new List<object>();
		if ( separator == "" )
		{
			foreach ( var c in str ) ret.Add( c.ToString() );
			return ret;
		}
		int currentPos = 1;
		for ( int i = 1; i <= str.Length; i++ )
		{
			var f = LuaPattern.FindPlain( str, separator, currentPos );
			if ( f == null ) break;
			ret.Add( Lua.Sub( str, currentPos, f.Value.Start - 1 ) );
			currentPos = f.Value.End + 1;
		}
		ret.Add( Lua.Sub( str, currentPos ) );
		return ret;
	}

	/// <summary>WireLib.Trim(line): strips bytes 9-13 and 32 from both ends.</summary>
	static string Trim( string s )
	{
		static bool Ws( char b ) => b == 32 || (b >= 9 && b <= 13);
		int first = 0;
		while ( first < s.Length && Ws( s[first] ) ) first++;
		if ( first == s.Length ) return "";
		int last = s.Length - 1;
		while ( Ws( s[last] ) ) last--;
		return s.Substring( first, last - first + 1 );
	}

	/// <summary>local regex_limits = {[0] = 50000000, 15000, 500, 150, 70, 40}</summary>
	static readonly double[] RegexLimits = { 50000000, 15000, 500, 150, 70, 40 };

	/// <summary>WireLib.CheckRegex(data, pattern): false where it would raise "Regex is too complex!".</summary>
	public static bool CheckRegex( string data, string pattern )
	{
		var (stripped, nrepl) = LuaPattern.Gsub( pattern, "%%.", "" );
		int nrepl2;
		(stripped, nrepl2) = LuaPattern.Gsub( stripped, "%[.-%]", "" );
		stripped = LuaPattern.Gsub( stripped, "[()]", "" ).Result;
		int n = LuaPattern.Gsub( stripped, "[%+%-%*]", "" ).Count;
		if ( n <= RegexLimits.Length - 1 )
			return !((double)data.Length * (stripped.Length + nrepl - n + nrepl2) > RegexLimits[n]);
		return false;
	}

	/// <summary>gate.Outputs[name].Value</summary>
	static object OutVal( WireGate gate, string name ) => gate.Outputs![name].Value;

	public static void Register( GateGroup g )
	{
		g.Category( "String" );

		g.Add( new GateAction
		{
			Key = "string_ceq", Name = "Equal",
			Inputs = new[] { "A", "B" }, InputTypes = S2,
			Output = ( gate, a ) => Str( a[0] ) == Str( a[1] ) ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "(%s == %s) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_cineq", Name = "Inequal",
			Inputs = new[] { "A", "B" }, InputTypes = S2,
			Output = ( gate, a ) => Str( a[0] ) != Str( a[1] ) ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "(%s != %s) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_index", Name = "Index", Description = "Gets the character at the index.",
			Inputs = new[] { "A", "Index" }, InputTypes = new[] { "STRING", "NORMAL" }, OutputTypes = StrOut,
			Output = ( gate, a ) => { int b = Lua.ToInt( N( a[1] ) ); return Lua.Sub( Str( a[0] ), b, b ); },
			Label = ( o, a ) => Fmt( "index(%s , %s) = %q", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_length", Name = "Length",
			Inputs = new[] { "A" }, InputTypes = S1,
			Output = ( gate, a ) => (double)Str( a[0] ).Length,
			Label = ( o, a ) => Fmt( "length(%s) = %d", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_upper", Name = "Uppercase",
			Inputs = new[] { "A" }, InputTypes = S1, OutputTypes = StrOut,
			Output = ( gate, a ) => Lua.Upper( Str( a[0] ) ),
			Label = ( o, a ) => Fmt( "upper(%s) = %q", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_lower", Name = "Lowercase",
			Inputs = new[] { "A" }, InputTypes = S1, OutputTypes = StrOut,
			Output = ( gate, a ) => Lua.Lower( Str( a[0] ) ),
			Label = ( o, a ) => Fmt( "lower(%s) = %q", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_sub", Name = "Substring", Description = "Gets a part of the string between the start and end indices (inclusive).",
			Inputs = new[] { "A", "Start", "End" }, InputTypes = new[] { "STRING", "NORMAL", "NORMAL" }, OutputTypes = StrOut,
			Output = ( gate, a ) => Lua.Sub( Str( a[0] ), Lua.ToInt( N( a[1] ) ), Lua.ToInt( N( a[2] ) ) ),
			Label = ( o, a ) => Fmt( "%s:sub(%s , %s) = %q", a[0], a[1], a[2], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_explode", Name = "Explode", Description = "Splits a string into an array by the separator pattern.",
			Inputs = new[] { "A", "Separator" }, InputTypes = S2, OutputTypes = new[] { "ARRAY" },
			Output = ( gate, a ) =>
			{
				string s = Str( a[0] ), sep = Str( a[1] );
				if ( s.Length + sep.Length > MaxLen ) return null; // false -> the type's zero
				return Explode( sep, s );
			},
			Label = ( o, a ) => Fmt( "explode(%s , %s)", a[0], a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "string_find", Name = "Find", Description = "Finds a substring within the string and outputs the position it begins.",
			Inputs = new[] { "A", "B", "StartIndex" }, InputTypes = S2,
			Outputs = new[] { "Out" }, OutputTypes = new[] { "NORMAL" },
			OutputMulti = ( gate, a ) =>
			{
				var r = LuaPattern.FindPlain( Str( a[0] ), Str( a[1] ), N( a[2] ) );
				return new object?[] { r is { } f ? (double)f.Start : 0.0 };
			},
			Label = ( o, a ) => Fmt( "find(%s , %s) = %d", a[0], a[1], o is IDictionary<string, object> ? O( o, "Out" ) : o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_concat", Name = "Concatenate", Description = "Combines multiple strings together into one string.",
			Inputs = new[] { "A", "B", "C", "D", "E", "F", "G", "H" }, CompactInputs = 2,
			InputTypes = new[] { "STRING", "STRING", "STRING", "STRING", "STRING", "STRING", "STRING", "STRING" },
			OutputTypes = StrOut,
			Output = ( gate, a ) =>
			{
				if ( a.Sum( v => Str( v ).Length ) > MaxLen ) return null;
				return string.Concat( a.Select( Str ) );
			},
			Label = ( o, a ) => Fmt( "concat = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_trim", Name = "Trim", Description = "Removes trailing and leading whitespace from the string.",
			Inputs = new[] { "A" }, InputTypes = S1, OutputTypes = StrOut,
			Output = ( gate, a ) => Trim( Str( a[0] ) ),
			Label = ( o, a ) => Fmt( "trim(%s) = %q", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_replace", Name = "Replace", Description = "Replaces each occurance of the ToBeReplaced pattern with the Replacer pattern.",
			Inputs = new[] { "String", "ToBeReplaced", "Replacer" }, InputTypes = new[] { "STRING", "STRING", "STRING" }, OutputTypes = StrOut,
			Output = ( gate, a ) =>
			{
				string s = Str( a[0] ), p = Str( a[1] ), r = Str( a[2] );
				if ( s.Length + p.Length + r.Length > MaxLen ) return null;
				if ( !CheckRegex( s, p ) ) return null;
				return LuaPattern.Gsub( s, p, r ).Result;
			},
			Label = ( o, a ) => Fmt( "%s:replace(%s , %s) = %q", a[0], a[1], a[2], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_reverse", Name = "Reverse",
			Inputs = new[] { "A" }, InputTypes = S1, OutputTypes = StrOut,
			Output = ( gate, a ) => { var c = Str( a[0] ).ToCharArray(); Array.Reverse( c ); return new string( c ); },
			Label = ( o, a ) => Fmt( "reverse(%s) = %q", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_tonum", Name = "To Number", Description = "Tries to convert the string to a number.",
			Inputs = new[] { "A" }, InputTypes = S1, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => Lua.ToNumber( Str( a[0] ) ),
			Label = ( o, a ) => Fmt( "tonumber(%s) = %d", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_tostr", Name = "Number to String", Description = "Converts the number to a string.",
			Inputs = new[] { "A" }, InputTypes = new[] { "NORMAL" }, OutputTypes = StrOut,
			Output = ( gate, a ) => Lua.Num( N( a[0] ) ),
			Label = ( o, a ) => Fmt( "tostring(%s) = %q", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_tobyte", Name = "To Byte", Description = "Converts a character to a number representation.",
			Inputs = new[] { "A" }, InputTypes = S1, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => Lua.Byte( Str( a[0] ), 1 ),
			Label = ( o, a ) => Fmt( "tobyte(%s) = %d", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_tochar", Name = "To Character", Description = "Tries to convert a number to a character.",
			Inputs = new[] { "A" }, InputTypes = new[] { "NORMAL" }, OutputTypes = StrOut,
			Output = ( gate, a ) =>
			{
				double x = N( a[0] );
				if ( x < 0 || x > 255 ) x = 0;
				return Lua.Char( x ); // NaN passes the range test and errors in string.char
			},
			Label = ( o, a ) => Fmt( "tochar(%s) = %q", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_repeat", Name = "Repeat", Description = "Repeats a string by Num times.",
			Inputs = new[] { "A", "Num" }, InputTypes = new[] { "STRING", "NORMAL" }, OutputTypes = StrOut,
			Output = ( gate, a ) =>
			{
				string s = Str( a[0] );
				double b = N( a[1] );
				if ( b < 0 ) b = 0;
				if ( b * s.Length > MaxLen ) return null;
				int k = Lua.ToInt( b );
				if ( k <= 0 || s.Length == 0 ) return "";
				return new StringBuilder( s.Length * k ).Insert( 0, s, k ).ToString();
			},
			Label = ( o, a ) => Fmt( "repeat(%s) = %q", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_ident", Name = "Identity",
			Inputs = new[] { "A" }, InputTypes = S1, OutputTypes = StrOut,
			Output = ( gate, a ) => a[0],
			Label = ( o, a ) => Fmt( "%s = %s", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_select", Name = "Select",
			Inputs = new[] { "Choice", "A", "B", "C", "D", "E", "F", "G", "H" },
			InputTypes = new[] { "NORMAL", "STRING", "STRING", "STRING", "STRING", "STRING", "STRING", "STRING", "STRING" },
			OutputTypes = StrOut,
			Output = ( gate, a ) => Pick( a, Clamp( N( a[0] ), 1, 8 ) ),
			Label = ( o, a ) => Fmt( "select(%s) = %s", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "string_to_memory", Name = "String => Memory",
			Inputs = new[] { "A" }, InputTypes = S1,
			Outputs = new[] { "Memory" },
			Reset = gate =>
			{
				gate["stringQueued"] = false;
				gate["stringChanged"] = false;
				gate["currentString"] = "";
			},
			OutputMulti = ( gate, a ) =>
			{
				var s = Str( a[0] );
				if ( !Eq( s, gate["currentString"] ) )
				{
					if ( !T( gate["stringChanged"] ) )
					{
						gate["stringChanged"] = true;
						gate["currentString"] = s;
						gate["stringQueued"] = false;
					}
					else gate["stringQueued"] = true;
				}
				return new object?[] { OutVal( gate, "Memory" ) }; // This will prevent Wire_TriggerOutput from changing anything
			},
			ReadCell = ( gate, address ) =>
			{
				var cur = Str( gate["currentString"] );
				if ( address == 0 ) return T( gate["stringChanged"] ) ? 1 : 0; // Clk
				if ( address == 1 ) return cur.Length; // String length
				double index = address - 1;
				if ( index > cur.Length ) return 0; // outside the string
				return Lua.Byte( cur, index );
			},
			WriteCell = ( gate, address, value ) =>
			{
				if ( address == 0 && value == 0 ) // String got accepted
				{
					gate["stringChanged"] = false;
					if ( T( gate["stringQueued"] ) ) // Get queued string
					{
						gate["stringQueued"] = false;
						gate["currentString"] = gate.Inputs!["A"].Value;
						gate["stringChanged"] = true;
					}
					return true;
				}
				return false;
			},
		} );

		g.Add( new GateAction
		{
			Key = "string_from_memory", Name = "Memory => String",
			Outputs = new[] { "Out", "Memory" }, OutputTypes = new[] { "STRING", "NORMAL" },
			Reset = gate =>
			{
				gate["memory"] = new Dictionary<double, object>();
				gate["stringLength"] = 0.0;
				gate["currentString"] = "";
				gate["ready"] = true;
			},
			OutputMulti = ( gate, a ) => new object?[] { gate["currentString"], OutVal( gate, "Memory" ) },
			ReadCell = ( gate, address ) =>
			{
				if ( address == 0 ) return 0;
				if ( address == 1 ) return N( gate["stringLength"] );
				return TGet( (Dictionary<double, object>)gate["memory"]!, address - 1 ) is double d ? d : 0;
			},
			WriteCell = ( gate, address, value ) =>
			{
				if ( value >= 0 )
				{
					var memory = (Dictionary<double, object>)gate["memory"]!;
					if ( address == 0 && value == 1 ) // Clk has been set
					{
						double len = N( gate["stringLength"] ), maxIndex = len;
						for ( double i = 1; i <= len; i++ )
						{
							if ( TGet( memory, i ) == null ) { maxIndex = i - 1; break; }
						}
						var sb = new StringBuilder();
						for ( double i = 1; i <= maxIndex; i++ ) sb.Append( Lua.Char( N( TGet( memory, i ) ) ) );
						gate["currentString"] = sb.ToString();
						gate.CalcOutput();
						return true;
					}
					if ( address == 1 ) // Set string length
					{
						gate["stringLength"] = Math.Floor( value );
						return true;
					}
					if ( address > 1 ) // Set memory cell
					{
						TSet( memory, address - 1, Math.Floor( value ) );
						return true;
					}
				}
				return false; // if (value < 0) or ((address == 0) and (value != 1))
			},
		} );

		g.Category();
	}
}
