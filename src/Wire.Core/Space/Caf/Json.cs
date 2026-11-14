using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

//
//
// JSON Encoder and Parser for Lua 5.1
//
// Copyright © 2007 Shaun Brown (http://www.chipmunkav.com).
// All Rights Reserved.
//
// Permission is hereby granted, free of charge, to any person
// obtaining a copy of this software to deal in the Software without
// restriction, including without limitation the rights to use,
// copy, modify, merge, publish, distribute, sublicense, and/or
// sell copies of the Software, and to permit persons to whom the
// Software is furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
// If you find this software useful please give www.chipmunkav.com a mention.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES
// OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.
// IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR
// ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF
// CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
// CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
//
// Usage:
//
// -- Lua script:
// local t = {
//	["name1"] = "value1",
//	["name2"] = {1, false, true, 23.54, "a \021 string"},
//	name3 = Json.Null()
// }
//
// local json = Json.Encode (t)
// print (json)
// --> {"name1":"value1","name3":null,"name2":[1,false,true,23.54,"a \u0015 string"]}
//
// local t = Json.Decode(json)
// print(t.name2[4])
// --> 23.54
//
// Notes:
// 1) Encodable Lua types: string, number, boolean, table, nil
// 2) Use Json.Null() to insert a null value into a Json object
// 3) All control chars are encoded to \uXXXX format eg "\021" encodes to "\u0015"
// 4) All Json \uXXXX chars are decoded to chars (0-255 byte range only)
// 5) Json single line // and /* */ block comments are discarded during decoding
// 6) Numerically indexed Lua arrays are encoded to Json Lists eg [1,2,3]
// 7) Lua dictionary tables are converted to Json objects eg {"one":1,"two":2}
// 8) Json nulls are decoded to Lua nil and treated by Lua in the normal way
//

/// <summary>lua/includes/modules/json.lua (module "Json"). Lua tables are List&lt;object?&gt; (array) and Dictionary (hash), see ShimLua.cs.</summary>
public static class Json
{
	sealed class StringBuilder_
	{
		public List<string> buffer = new();

		public static StringBuilder_ New()
		{
			var o = new StringBuilder_();
			o.buffer = new();
			return o;
		}

		public void Append( string s )
		{
			buffer.Add( s );
		}

		public string ToString_()
		{
			return string.Concat( buffer );
		}
	}

	sealed class JsonWriter
	{
		public static readonly Dictionary<string, string> backslashes = new()
		{
			["\b"] = "\\b",
			["\t"] = "\\t",
			["\n"] = "\\n",
			["\f"] = "\\f",
			["\r"] = "\\r",
			["\""] = "\\\"",
			["\\"] = "\\\\",
			["/"] = "\\/",
		};

		public StringBuilder_ writer = null!;

		public static JsonWriter New()
		{
			var o = new JsonWriter();
			o.writer = StringBuilder_.New();
			return o;
		}

		public void Append( string s )
		{
			writer.Append( s );
		}

		public string ToString_()
		{
			return writer.ToString_();
		}

		public void Write( object? o )
		{
			var t = Wire.Gmod.Gmod.type( o );
			if ( t == "nil" )
			{
				WriteNil();
			}
			else if ( t == "boolean" )
			{
				WriteString( o );
			}
			else if ( t == "number" )
			{
				WriteString( o );
			}
			else if ( t == "string" )
			{
				ParseString( (string)o! );
			}
			else if ( t == "table" )
			{
				WriteTable( o! );
			}
			else if ( t == "function" )
			{
				WriteFunction( o! );
			}
			else
			{
				// thread / userdata
				WriteError( o );
			}
		}

		public void WriteNil()
		{
			Append( "null" );
		}

		public void WriteString( object? o )
		{
			Append( o switch { bool b => b ? "true" : "false", double d => Lua.Num( d ), int i => Lua.Num( i ), _ => o?.ToString() ?? "nil" } ); // tostring(o)
		}

		public void ParseString( string s )
		{
			Append( "\"" );
			// string.gsub(s, "[%z%c\\\"/]", function(n) ... end): the control characters (%z, %c), backslash, quote and slash
			Append( Regex.Replace( s, "[\u0000-\u001f\u007f\\\\\"/]", m =>
			{
				var n = m.Value;
				if ( backslashes.TryGetValue( n, out var c ) ) return c;
				return "\\u" + ((int)n[0]).ToString( "X4" ); // string.format("\\u%.4X", string.byte(n))
			} ) );
			Append( "\"" );
		}

		public (bool, string, string, double) IsArray( object t )
		{
			double count = 0;
			Func<object?, bool> isindex = k =>
			{
				if ( Wire.Gmod.Gmod.type( k ) == "number" && Convert.ToDouble( k ) > 0 )
				{
					if ( Math.Floor( Convert.ToDouble( k ) ) == Convert.ToDouble( k ) )
					{
						return true;
					}
				}
				return false;
			};
			if ( t is IDictionary d )
			{
				foreach ( DictionaryEntry e in d ) // for k, v in pairs(t)
				{
					if ( e.Value == null ) continue;
					if ( !isindex( e.Key ) )
					{
						return (false, "{", "}", 0);
					}
					else
					{
						count = Math.Max( count, Convert.ToDouble( e.Key ) );
					}
				}
			}
			else if ( t is IList l )
			{
				for ( int i = 0; i < l.Count; i++ )
				{
					if ( l[i] == null ) continue;
					count = Math.Max( count, i + 1 );
				}
			}
			return (true, "[", "]", count);
		}

		static object? Index( object t, double i )
		{
			if ( t is IList l ) return i >= 1 && i <= l.Count ? l[(int)i - 1] : null;
			var d = (IDictionary)t;
			foreach ( DictionaryEntry e in d ) if ( e.Key is not string && Convert.ToDouble( e.Key ) == i ) return e.Value;
			return null;
		}

		public void WriteTable( object t )
		{
			var (ba, st, et, n) = IsArray( t );
			Append( st );
			if ( ba )
			{
				for ( double i = 1; i <= n; i++ )
				{
					Write( Index( t, i ) );
					if ( i < n )
					{
						Append( "," );
					}
				}
			}
			else
			{
				var first = true;
				foreach ( DictionaryEntry e in (IDictionary)t ) // for k, v in pairs(t)
				{
					if ( e.Value == null ) continue;
					if ( !first )
					{
						Append( "," );
					}
					first = false;
					ParseString( e.Key is double kd ? Lua.Num( kd ) : e.Key.ToString()! );
					Append( ":" );
					Write( e.Value );
				}
			}
			Append( et );
		}

		public void WriteError( object? o )
		{
			throw new InvalidOperationException( "Encoding of " + (o?.ToString() ?? "nil") + " unsupported" ); // error(string.format("Encoding of %s unsupported", tostring(o)))
		}

		public void WriteFunction( object o )
		{
			if ( Equals( o, NullFn ) )
			{
				WriteNil();
			}
			else
			{
				WriteError( o );
			}
		}
	}

	sealed class StringReader
	{
		public string s = "";
		public int i = 0;

		public static StringReader New( string? s )
		{
			var o = new StringReader();
			o.s = s ?? o.s;
			return o;
		}

		public string? Peek()
		{
			var i = this.i + 1;
			if ( i <= s.Length )
			{
				return Lua.Sub( s, i, i );
			}
			return null;
		}

		public string? Next()
		{
			i = i + 1;
			if ( i <= s.Length )
			{
				return Lua.Sub( s, i, i );
			}
			return null;
		}

		public string All()
		{
			return s;
		}
	}

	sealed class JsonReader
	{
		public static readonly Dictionary<string, string> escapes = new()
		{
			["t"] = "\t",
			["n"] = "\n",
			["f"] = "\f",
			["r"] = "\r",
			["b"] = "\b",
		};

		public StringReader reader = null!;

		public static JsonReader New( string? s )
		{
			var o = new JsonReader();
			o.reader = StringReader.New( s );
			return o;
		}

		public object? Read()
		{
			SkipWhiteSpace();
			var peek = Peek();
			if ( peek == null )
			{
				throw new InvalidOperationException( "Nil string: '" + All() + "'" );
			}
			else if ( peek == "{" )
			{
				return ReadObject();
			}
			else if ( peek == "[" )
			{
				return ReadArray();
			}
			else if ( peek == "\"" )
			{
				return ReadString();
			}
			else if ( Regex.IsMatch( peek, "[+\\-0-9]" ) ) // string.find(peek, "[%+%-%d]")
			{
				return ReadNumber();
			}
			else if ( peek == "t" )
			{
				return ReadTrue();
			}
			else if ( peek == "f" )
			{
				return ReadFalse();
			}
			else if ( peek == "n" )
			{
				return ReadNull();
			}
			else if ( peek == "/" )
			{
				ReadComment();
				return Read();
			}
			else
			{
				throw new InvalidOperationException( "Invalid input: '" + All() + "'" );
			}
		}

		public bool ReadTrue()
		{
			TestReservedWord( new[] { "t", "r", "u", "e" } );
			return true;
		}

		public bool ReadFalse()
		{
			TestReservedWord( new[] { "f", "a", "l", "s", "e" } );
			return false;
		}

		public object? ReadNull()
		{
			TestReservedWord( new[] { "n", "u", "l", "l" } );
			return null;
		}

		public void TestReservedWord( string[] t )
		{
			foreach ( var v in t )
			{
				if ( Next() != v )
				{
					throw new InvalidOperationException( "Error reading '" + string.Concat( t ) + "': " + All() );
				}
			}
		}

		public double ReadNumber()
		{
			var result = Next();
			var peek = Peek();
			while ( peek != null && Regex.IsMatch( peek, "[+\\-0-9.eE]" ) ) // string.find(peek, "[%+%-%d%.eE]")
			{
				result = result + Next();
				peek = Peek();
			}
			var n = tonumber( result );
			if ( n == null )
			{
				throw new InvalidOperationException( "Invalid number: '" + "nil" + "'" ); // result is nil here: string.format("%s", nil)
			}
			else
			{
				return n.Value;
			}
		}

		/// <summary>tonumber(s) of a string made of + - digits . e E: the number or nil.</summary>
		static double? tonumber( string? s )
		{
			if ( s != null && double.TryParse( s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d ) && !s.StartsWith( "+" ) ) return d;
			return null;
		}

		// Lua: returns string.gsub(...) i.e. the string and the number of replacements; Read() hands both on, only the string is ever used
		public string ReadString()
		{
			var result = "";
			Assert( Next() == "\"" );
			while ( Peek() != "\"" )
			{
				var ch = Next();
				if ( ch == "\\" )
				{
					ch = Next();
					if ( ch != null && escapes.TryGetValue( ch, out var esc ) )
					{
						ch = esc;
					}
				}
				if ( ch == null ) throw new InvalidOperationException( "attempt to concatenate local 'ch' (a nil value)" );
				result = result + ch;
			}
			Assert( Next() == "\"" );
			Func<string, string> fromunicode = m =>
			{
				return Lua.Char( Convert.ToInt32( m, 16 ) );
			};
			return Regex.Replace( result, "u[0-9A-Fa-f]{2}([0-9A-Fa-f]{2})", mm => fromunicode( mm.Groups[1].Value ) ); // "u%x%x(%x%x)"
		}

		public void ReadComment()
		{
			Assert( Next() == "/" );
			var second = Next();
			if ( second == "/" )
			{
				ReadSingleLineComment();
			}
			else if ( second == "*" )
			{
				ReadBlockComment();
			}
			else
			{
				throw new InvalidOperationException( "Invalid comment: " + All() );
			}
		}

		public void ReadBlockComment()
		{
			var done = false;
			while ( !done )
			{
				var ch = Next();
				if ( ch == "*" && Peek() == "/" )
				{
					done = true;
				}
				if ( !done && ch == "/" && Peek() == "*" )
				{
					throw new InvalidOperationException( "Invalid comment: " + All() + ", '/*' illegal." );
				}
			}
			Next();
		}

		public void ReadSingleLineComment()
		{
			var ch = Next();
			while ( ch != "\r" && ch != "\n" )
			{
				ch = Next();
			}
		}

		public List<object?> ReadArray()
		{
			var result = new List<object?>();
			Assert( Next() == "[" );
			var done = false;
			if ( Peek() == "]" )
			{
				done = true;
			}
			while ( !done )
			{
				var item = Read();
				if ( item != null ) result.Add( item ); // result[#result + 1] = item (a nil item adds nothing)
				SkipWhiteSpace();
				if ( Peek() == "]" )
				{
					done = true;
				}
				if ( !done )
				{
					var ch = Next();
					if ( ch != "," )
					{
						throw new InvalidOperationException( "Invalid array: '" + All() + "' due to: '" + (ch ?? "nil") + "'" );
					}
				}
			}
			Assert( "]" == Next() );
			return result;
		}

		public Dictionary<string, object?> ReadObject()
		{
			var result = new Dictionary<string, object?>();
			Assert( Next() == "{" );
			var done = false;
			if ( Peek() == "}" )
			{
				done = true;
			}
			while ( !done )
			{
				var key = Read();
				if ( Wire.Gmod.Gmod.type( key ) != "string" )
				{
					throw new InvalidOperationException( "Invalid non-string object key: " + (key is double kd ? Lua.Num( kd ) : key is bool kb ? (kb ? "true" : "false") : "nil") );
				}
				SkipWhiteSpace();
				var ch = Next();
				if ( ch != ":" )
				{
					throw new InvalidOperationException( "Invalid object: '" + All() + "' due to: '" + (ch ?? "nil") + "'" );
				}
				SkipWhiteSpace();
				var val = Read();
				if ( val == null ) result.Remove( (string)key! ); else result[(string)key!] = val;
				SkipWhiteSpace();
				if ( Peek() == "}" )
				{
					done = true;
				}
				if ( !done )
				{
					ch = Next();
					if ( ch != "," )
					{
						throw new InvalidOperationException( "Invalid array: '" + All() + "' near: '" + (ch ?? "nil") + "'" );
					}
				}
			}
			Assert( Next() == "}" );
			return result;
		}

		public void SkipWhiteSpace()
		{
			var p = Peek();
			while ( p != null && Regex.IsMatch( p, "[\\s/]" ) ) // string.find(p, "[%s/]")
			{
				if ( p == "/" )
				{
					ReadComment();
				}
				else
				{
					Next();
				}
				p = Peek();
			}
		}

		public string? Peek()
		{
			return reader.Peek();
		}

		public string? Next()
		{
			return reader.Next();
		}

		public string All()
		{
			return reader.All();
		}

		static void Assert( bool v ) { if ( !v ) throw new InvalidOperationException( "assertion failed!" ); }
	}

	public static string Encode( object? o )
	{
		var writer = JsonWriter.New();
		writer.Write( o );
		return writer.ToString_();
	}

	/// <summary>Json.Decode(s): the Lua value (the string case of Read also returns the count of gsub replacements, not used).</summary>
	public static object? Decode( string? s )
	{
		var reader = JsonReader.New( s );
		return reader.Read();
	}

	/// <summary>Json.Null() returns itself: the function Null is the null value.</summary>
	static readonly Func<object?> NullFn = Null;
	public static object? Null()
	{
		return NullFn;
	}
}
