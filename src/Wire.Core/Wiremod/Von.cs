using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Wire.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/von.lua, whole, in the order of the Lua file.
/*	vON 1.3.4

	Copyright 2012-2014 Alexandru-Mihai Maftei
					aka Vercas

	GitHub Repository:
		https://github.com/vercas/vON

	You may use this for any purpose as long as:
	-	You don't remove this copyright notice.
	-	You don't claim this to be your own.
	-	You properly credit the author (Vercas) if you publish your work based on (and/or using) this.

	If you modify the code for any purpose, the above obligations still apply.
	If you make any interesting modifications, try forking the GitHub repository instead.

	Instead of copying this code over for sharing, rather use the link:
		https://github.com/vercas/vON/blob/master/von.lua

	The author may not be held responsible for any damage or losses directly or indirectly caused by
	the use of vON.

	If you disagree with the above, don't use the code.

-----------------------------------------------------------------------------------------------------------------------------

	Thanks to the following people for their contribution:
		-	Divran						Suggested improvements for making the code quicker.
										Suggested an excellent new way of deserializing strings.
										Lead me to finding an extreme flaw in string parsing.
		-	pennerlord					Provided some performance tests to help me improve the code.
		-	Chessnut					Reported bug with handling of nil values when deserializing array components.

		-	People who contributed on the GitHub repository by reporting bugs, posting fixes, etc.

-----------------------------------------------------------------------------------------------------------------------------

	The vanilla types supported in this release of vON are:
		-	table
		-	number
		-	boolean
		-	string
		-	nil

	The Garry's Mod-specific types supported in this release are:
		-	Vector
		-	Angle
		+	Entities:
			-	Entity
			-	Vehicle
			-	Weapon
			-	NPC
			-	Player
			-	NextBot

	These are the types one would normally serialize.

-----------------------------------------------------------------------------------------------------------------------------

	New in this version:
		-	Fixed addition of extra entity types. I messed up really badly.
*/
//
// Tables: a table the deserializer builds is a Dictionary<object, object?> (numeric keys as double), so one object holds the numeric and the
// key:value component and keeps its identity for the table references. The serializer reads any shim table (List<object?> is the array part,
// an IDictionary the hash part). error(msg) is a LuaError with the chunk name and line of the Lua error call in front (level 1).
// Userdata keys (Vector, Angle) compare by value here, by identity in Lua.

/// <summary>The jobstate of one (de)serialization: {refs, flag}. Deserialize: {id -> table, allowIdRewriting}; serialize: {table -> id or false, table -> written}.</summary>
public sealed class VonJobstate
{
	public Dictionary<object, object?>? _1;
	public object? _2;
}

public static class VonLua
{
	const string Chunk = "lua/wire/von.lua:";

	static LuaError Error( int line, string msg ) => new( Chunk + line + ": " + msg );

	delegate (object? Val, int I) Deserializer( string s, int i, int len, bool unnecessaryEnd, VonJobstate jobstate );
	delegate string Serializer( object? data, bool mustInitiate, bool isNumeric, bool isKey, bool isLast, bool first, VonJobstate jobstate );

	static readonly Dictionary<string, Deserializer> _deserialize = new();
	static readonly Dictionary<string, Serializer> _serialize = new();

	static string sub( string s, int i, int j ) => Lua.Sub( s, i, j );
	static int? find( string s, string pattern, int init ) => LuaPattern.Find( s, pattern, init )?.Start;
	static int? findPlain( string s, string p, int init ) => LuaPattern.FindPlain( s, p, init )?.Start;
	static double? tonumber( string s ) => Lua.ToNumber( s );
	static string tostring( object? v ) => v is double d ? Lua.Num( d ) : v is int n ? n.ToString( System.Globalization.CultureInfo.InvariantCulture ) : Lua.ToStr( v );

	/// <summary>A Lua table key: numbers are doubles.</summary>
	static object Key( object k ) => k switch { int n => (double)n, float f => (double)f, long l => (double)l, double d when d == 0 => 0.0, _ => k };

	/// <summary>t[k] of a shim table.</summary>
	internal static object? Index( object t, object? k )
	{
		if ( k == null ) return null;
		if ( t is IList l )
		{
			if ( Key( k ) is double d && d >= 1 && d <= l.Count && d % 1 == 0 ) return l[(int)d - 1];
			return null;
		}
		if ( t is Dictionary<string, object?> ds ) return k is string ks && ds.TryGetValue( ks, out var sv ) ? sv : null;
		if ( t is Dictionary<object, object?> d2 ) return d2.TryGetValue( Key( k ), out var v ) ? v : null;
		if ( t is IDictionary di ) return di.Contains( k ) ? di[k] : null;
		return null;
	}

	/// <summary>t[k] = v (raw) on a table the deserializer built; "table index is nil/NaN" as Lua raises them.</summary>
	static void SetIndex( Dictionary<object, object?> t, object? k, object? v, int line )
	{
		if ( k == null ) throw Error( line, "table index is nil" );
		k = Key( k );
		if ( k is double d && double.IsNaN( d ) ) throw Error( line, "table index is NaN" );
		if ( v == null ) t.Remove( k ); else t[k] = v;
	}

	/// <summary>#t: the border counted from 1.</summary>
	internal static int Len( object t )
	{
		if ( t is IList l )
		{
			int n = l.Count;
			while ( n > 0 && l[n - 1] == null ) n--;
			return n;
		}
		var i = 0;
		while ( Index( t, (double)(i + 1) ) != null ) i++;
		return i;
	}

	/// <summary>next, data: the keys of a shim table.</summary>
	static IEnumerable<object> Keys( object t )
	{
		if ( t is IList l )
		{
			for ( int i = 0; i < l.Count; i++ ) if ( l[i] != null ) yield return (double)(i + 1);
		}
		else if ( t is IDictionary d )
		{
			var ks = new List<object>();
			foreach ( DictionaryEntry e in d ) if ( e.Value != null ) ks.Add( Key( e.Key ) );
			foreach ( var k in ks ) yield return k;
		}
	}

	static Dictionary<object, object?> NewRefs() => new( ReferenceEqualityComparer.Instance );

	/*    This section contains localized functions which (de)serialize
	      variables according to the types found.                          */

	//	This is kept away from the table for speed.
	public static (object? Val, int I, string? LastType) d_findVariable( string s, int? i_, int len, string? lastType, VonJobstate jobstate )
	{
		int i = i_ ?? 1;
		string c;
		bool typeRead = false;
		object? val;

		//	Keep looping through the string.
		while ( true )
		{
			//	Stop at the end. Throw an error. This function MUST NOT meet the end!
			if ( i > len )
			{
				throw Error( 84, "vON: Reached end of string, cannot form proper variable." );
			}

			//	Cache the character. Nobody wants to look for the same character ten times.
			c = sub( s, i, i );

			//	If it just read a type definition, then a variable HAS to come after it.
			if ( typeRead )
			{
				//	Attempt to deserialize a variable of the freshly read type.
				(val, i) = _deserialize[lastType!]( s, i, len, false, jobstate );
				//	Return the value read, the index of the last processed character, and the type of the last read variable.
				return (val, i, lastType);
			}
			//	@ means nil. It should not even appear in the output string of the serializer. Nils are useless to store.
			else if ( c == "@" )
			{
				return (null, i, lastType);
			}
			//	$ means a table reference will follow - a number basically.
			else if ( c == "$" )
			{
				lastType = "table_reference";
				typeRead = true;
			}
			//	n means a number will follow. Base 10... :C
			else if ( c == "n" )
			{
				lastType = "number";
				typeRead = true;
			}
			//	b means boolean flags.
			else if ( c == "b" )
			{
				lastType = "boolean";
				typeRead = true;
			}
			//	' means the start of a string.
			else if ( c == "'" )
			{
				lastType = "string";
				typeRead = true;
			}
			//	" means the start of a string prior to version 1.2.0.
			else if ( c == "\"" )
			{
				lastType = "oldstring";
				typeRead = true;
			}
			//	{ means the start of a table!
			else if ( c == "{" )
			{
				lastType = "table";
				typeRead = true;
			}

			/*    Garry's Mod types go here    */

			//	e means an entity ID will follow.
			else if ( c == "e" )
			{
				lastType = "Entity";
				typeRead = true;
			}
			/*
			--	c means a vehicle ID will follow.
			elseif c == "c" then
				lastType = "Vehicle"
				typeRead = true

			--	w means a weapon entity ID will follow.
			elseif c == "w" then
				lastType = "Weapon"
				typeRead = true

			--	x means a NPC ID will follow.
			elseif c == "x" then
				lastType = "NPC"
				typeRead = true
			*/
			//	p means a player ID will follow.
			//	Kept for backwards compatibility.
			else if ( c == "p" )
			{
				lastType = "Entity";
				typeRead = true;
			}
			//	v means a vector will follow. 3 numbers.
			else if ( c == "v" )
			{
				lastType = "Vector";
				typeRead = true;
			}
			//	a means an Euler angle will follow. 3 numbers.
			else if ( c == "a" )
			{
				lastType = "Angle";
				typeRead = true;
			}

			/*    Garry's Mod types end here    */

			//	If no type has been found, attempt to deserialize the last type read.
			else if ( lastType != null )
			{
				(val, i) = _deserialize[lastType]( s, i, len, false, jobstate );
				return (val, i, lastType);
			}
			//	This will occur if the very first character in the vON code is wrong.
			else
			{
				throw Error( 180, "vON: Malformed data... Can't find a proper type definition. Char#" + i + ":" + c );
			}

			//	Move the pointer one step forward.
			i = i + 1;
		}
	}

	//	This is kept away from the table for speed.
	//	Yeah, ton of parameters.
	public static (string Val, string LastType) s_anyVariable( object? data, string? lastType, bool isNumeric, bool isKey, bool isLast, VonJobstate jobstate )
	{
		var tp = Gmod.Gmod.type( data );

		if ( jobstate._1 != null && data != null && jobstate._2 is Dictionary<object, object?> written && written.ContainsKey( data ) )
		{
			tp = "table_reference";
		}

		//	Basically, if the type changes.
		if ( lastType != tp )
		{
			//	Remember the new type. Caching the type is useless.
			lastType = tp;

			if ( _serialize.TryGetValue( lastType, out var ser ) )
			{
				//	Return the serialized data and the (new) last type.
				//	The second argument, which is true now, means that the data type was just changed.
				return (ser( data, true, isNumeric, isKey, isLast, false, jobstate ), lastType);
			}
			else
			{
				throw Error( 207, "vON: No serializer defined for type \"" + lastType + "\"!" );
			}
		}

		//	Otherwise, simply serialize the data.
		return (_serialize[lastType]( data, false, isNumeric, isKey, isLast, false, jobstate ), lastType);
	}

	/*    This section contains the tables with the functions necessary
	      for decoding basic Lua data types.                               */

	static VonLua()
	{
		//	Well, tables are very loose...
		//	The first table doesn't have to begin and end with { and }.
		_deserialize["table"] = ( s, i_, len, unnecessaryEnd, jobstate ) =>
		{
			Dictionary<object, object?> ret = NewTable();
			bool numeric = true;
			int i = i_;
			string c;
			string? lastType = null;
			object? val, key = null;
			double ind = 1;
			bool expectValue = false;
			//	Locals, locals, locals, locals, locals, locals, locals, locals and locals.

			if ( sub( s, i, i ) == "#" )
			{
				var e = findPlain( s, "#", i + 2 );

				if ( e != null )
				{
					var id = tonumber( sub( s, i + 1, e.Value - 1 ) );

					if ( id != null )
					{
						var refs = jobstate._1!;
						if ( !double.IsNaN( id.Value ) && Gmod.Gmod.Truthy( refs.GetValueOrDefault( Key( id.Value ) ) ) && !Gmod.Gmod.Truthy( jobstate._2 ) )
						{
							throw Error( 237, "vON: There already is a table of reference #" + tostring( id.Value ) + "! Missing an option maybe?" );
						}

						SetIndex( refs, id.Value, ret, 240 );

						i = e.Value + 1;
					}
					else
					{
						throw Error( 244, "vON: Malformed table! Reference ID starting at char #" + i + " doesn't contain a number!" );
					}
				}
				else
				{
					throw Error( 247, "vON: Malformed table! Cannot find end of reference ID start at char #" + i + "!" );
				}
			}

			//	Keep looping.
			while ( true )
			{
				//	Until it meets the end.
				if ( i > len )
				{
					//	Yeah, if the end is unnecessary, it won't spit an error. The main chunk doesn't require an end, for example.
					if ( unnecessaryEnd )
					{
						return (ret, i);
					}
					//	Otherwise, the data has to be damaged.
					else
					{
						throw Error( 261, "vON: Reached end of string, incomplete table definition." );
					}
				}

				//	Cache the character.
				c = sub( s, i, i );
				//print(i, "table char:", c, tostring(unnecessaryEnd))

				//	If it's the end of a table definition, return.
				if ( c == "}" )
				{
					return (ret, i);
				}
				//	If it's the component separator, switch to key:value pairs.
				else if ( c == "~" )
				{
					numeric = false;
				}
				else if ( c == ";" )
				{
					//	Lol, nothing!
					//	Remenant from numbers, for faster parsing.
				}
				//	OK, now, if it's on the numeric component, simply add everything encountered.
				else if ( numeric )
				{
					//	Find a variable and it's value
					(val, i, lastType) = d_findVariable( s, i, len, lastType, jobstate );
					//	Add it to the table.
					SetIndex( ret, ind, val, 286 );

					ind = ind + 1;
				}
				//	Otherwise, if it's the key:value component...
				else
				{
					//	If a value is expected...
					if ( expectValue )
					{
						//	Read it.
						(val, i, lastType) = d_findVariable( s, i, len, lastType, jobstate );
						//	Add it?
						SetIndex( ret, key, val, 297 );
						//	Clean up.
						(expectValue, key) = (false, null);
					}
					//	If it's the separator...
					else if ( c == ":" )
					{
						//	Expect a value next.
						expectValue = true;
					}
					//	But, if there's a key read already...
					else if ( Gmod.Gmod.Truthy( key ) )
					{
						//	Then this is malformed.
						throw Error( 309, "vON: Malformed table... Two keys declared successively? Char#" + i + ":" + c );
					}
					//	Otherwise the key will be read.
					else
					{
						//	I love multi-return and multi-assignement.
						(key, i, lastType) = d_findVariable( s, i, len, lastType, jobstate );
					}
				}

				i = i + 1;
			}
		};

		//	Just a number which points to a table.
		_deserialize["table_reference"] = ( s, i, len, unnecessaryEnd, jobstate ) =>
		{
			//	Locals, locals, locals, locals

			var a = find( s, "[;:}~]", i );

			if ( a != null )
			{
				var n = tonumber( sub( s, i, a.Value - 1 ) );

				if ( n != null )
				{
					var t = double.IsNaN( n.Value ) ? null : jobstate._1!.GetValueOrDefault( Key( n.Value ) );
					return (t ?? throw Error( 335, "vON: Table reference does not point to a (yet) known table!" ), a.Value - 1);
				}
				else
				{
					throw Error( 337, "vON: Table reference definition does not contain a valid number!" );
				}
			}

			//	Using %D breaks identification of negative numbers. :(

			throw Error( 343, "vON: Number definition started... Found no end." );
		};

		//	Numbers are weakly defined.
		//	The declaration is not very explicit. It'll do it's best to parse the number.
		//	Has various endings: \n, }, ~, : and ;, some of which will force the table deserializer to go one char backwards.
		_deserialize["number"] = ( s, i, len, unnecessaryEnd, jobstate ) =>
		{
			//	Locals, locals, locals, locals

			var a = find( s, "[;:}~]", i );

			if ( a != null )
			{
				var b = a.Value - 1;
				var c = sub( s, i, b );

				object? n = tonumber( c );
				n ??= c == "inf" ? double.PositiveInfinity : null;
				n ??= c == "-inf" ? double.NegativeInfinity : null;
				n ??= c == "nan" || c == "an" ? double.NaN : null;
				return (n ?? throw Error( 364, "vON: Number definition does not contain a valid number!" ), b);
			}

			//	Using %D breaks identification of negative numbers. :(

			throw Error( 370, "vON: Number definition started... Found no end." );
		};

		//	A boolean is A SINGLE CHARACTER, either 1 for true or 0 for false.
		//	Any other attempt at boolean declaration will result in a failure.
		_deserialize["boolean"] = ( s, i, len, unnecessaryEnd, jobstate ) =>
		{
			var c = sub( s, i, i );
			//	Only one character is needed.

			//	If it's 1, then it's true
			if ( c == "1" )
			{
				return (true, i);
			}
			//	If it's 0, then it's false.
			else if ( c == "0" )
			{
				return (false, i);
			}

			//	Any other supposely "boolean" is just a sign of malformed data.
			throw Error( 390, "vON: Invalid value on boolean type... Char#" + i + ": " + c );
		};

		//	Strings prior to 1.2.0
		_deserialize["oldstring"] = ( s, i, len, unnecessaryEnd, jobstate ) =>
		{
			var res = "";
			//	Locals, locals, locals, locals

			while ( true )
			{
				var a = findPlain( s, "\"", i );

				if ( a != null )
				{
					if ( sub( s, a.Value - 1, a.Value - 1 ) == "\\" )
					{
						res = res + sub( s, i, a.Value - 2 ) + "\"";
						i = a.Value + 1;
					}
					else
					{
						return (res + sub( s, i, a.Value - 2 ), a.Value);
					}
				}
				else
				{
					throw Error( 410, "vON: Old string definition started... Found no end." );
				}
			}
		};

		//	Strings after 1.2.0
		_deserialize["string"] = ( s, i, len, unnecessaryEnd, jobstate ) =>
		{
			var res = "";
			//	Locals, locals, locals, locals

			while ( true )
			{
				var a = findPlain( s, "\"", i );

				if ( a != null )
				{
					if ( sub( s, a.Value - 1, a.Value - 1 ) == "\\" )
					{
						res = res + sub( s, i, a.Value - 2 ) + "\"";
						i = a.Value + 1;
					}
					else
					{
						return (res + sub( s, i, a.Value - 1 ), a.Value);
					}
				}
				else
				{
					throw Error( 431, "vON: String definition started... Found no end." );
				}
			}
		};

		//	Uh. Nothing to comment.
		//	Ton of parameters.
		//	Makes stuff faster than simply passing it around in locals.
		//	table.concat works better than normal concatenations WITH LARGE-ISH STRINGS ONLY.
		_serialize["table"] = ( data_, mustInitiate, isNumeric, isKey, isLast, first, jobstate ) =>
		{
			//print(string.format("data: %s; mustInitiate: %s; isKey: %s; isLast: %s; nice: %s; indent: %s; first: %s", tostring(data), tostring(mustInitiate), tostring(isKey), tostring(isLast), tostring(nice), tostring(indent), tostring(first)))

			var data = data_!;
			var result = new StringBuilder();
			var keyvals = new List<object>();
			int len = Len( data ), keyvalsLen, keyvalsProgress = 0;
			string val;
			string? lastType = null;
			//	Locals, locals, locals, locals, locals, locals, locals, locals, locals and locals.

			//	First thing to be done is separate the numeric and key:value components of the given table in two tables.
			//	pairs(data) is slower than next, data as far as my tests tell me.
			foreach ( var k in Keys( data ) )
			{
				//	Skip the numeric keyz.
				if ( k is not double kd || kd < 1 || kd > len || (kd % 1 != 0) ) //	k % 1 == 0 is, as proven by personal benchmarks,
				{
					keyvals.Add( k ); //	the quickest way to check if a number is an integer.
				} //	k % 1 ~= 0 is the fastest way to check if a number
			} //	is NOT an integer. > is proven slower.

			keyvalsLen = keyvals.Count;

			//	Main chunk - no initial character.
			if ( !first )
			{
				result.Append( '{' );
			}

			if ( jobstate._1 != null && Gmod.Gmod.Truthy( jobstate._1.GetValueOrDefault( data ) ) )
			{
				var written = (Dictionary<object, object?>)jobstate._2!;
				if ( written.ContainsKey( data ) )
				{
					throw Error( 468, "vON: Table #" + tostring( jobstate._1[data] ) + " written twice..?" );
				}

				result.Append( '#' );
				result.Append( tostring( jobstate._1[data] ) );
				result.Append( '#' );

				written[data] = true;
			}

			//	Add numeric values.
			if ( len > 0 )
			{
				for ( int i = 1; i <= len; i++ )
				{
					(val, lastType) = s_anyVariable( Index( data, (double)i ), lastType, true, false, i == len && !first, jobstate );
					result.Append( val );
				}
			}

			//	If there are key:value pairs.
			if ( keyvalsLen > 0 )
			{
				//	Insert delimiter.
				result.Append( '~' );

				//	Insert key:value pairs.
				for ( int _i = 1; _i <= keyvalsLen; _i++ )
				{
					keyvalsProgress = keyvalsProgress + 1;

					(val, lastType) = s_anyVariable( keyvals[_i - 1], lastType, false, true, false, jobstate );

					result.Append( val + ":" );

					(val, lastType) = s_anyVariable( Index( data, keyvals[_i - 1] ), lastType, false, false, keyvalsProgress == keyvalsLen && !first, jobstate );

					result.Append( val );
				}
			}

			//	Main chunk needs no ending character.
			if ( !first )
			{
				result.Append( '}' );
			}

			return result.ToString();
		};

		//	Number which points to table.
		_serialize["table_reference"] = ( data, mustInitiate, isNumeric, isKey, isLast, first, jobstate ) =>
		{
			var id = tostring( jobstate._1![data!] );

			//	If a number hasn't been written before, add the type prefix.
			if ( mustInitiate )
			{
				if ( isKey || isLast )
				{
					return "$" + id;
				}
				else
				{
					return "$" + id + ";";
				}
			}

			if ( isKey || isLast )
			{
				return id;
			}
			else
			{
				return id + ";";
			}
		};

		//	Normal concatenations is a lot faster with small strings than table.concat
		//	Also, not so branched-ish.
		_serialize["number"] = ( data, mustInitiate, isNumeric, isKey, isLast, first, jobstate ) =>
		{
			var n = tostring( data );
			//	If a number hasn't been written before, add the type prefix.
			if ( mustInitiate )
			{
				if ( isKey || isLast )
				{
					return "n" + n;
				}
				else
				{
					return "n" + n + ";";
				}
			}

			if ( isKey || isLast )
			{
				return n;
			}
			else
			{
				return n + ";";
			}
		};

		//	I hope gsub is fast enough.
		_serialize["string"] = ( data_, mustInitiate, isNumeric, isKey, isLast, first, jobstate ) =>
		{
			var data = (string)data_!;
			if ( sub( data, data.Length, data.Length ) == "\\" ) //	Hah, old strings fix this best.
			{
				return "\"" + data.Replace( "\"", "\\\"" ) + "v\"";
			}

			return "'" + data.Replace( "\"", "\\\"" ) + "\"";
		};

		//	Fastest.
		_serialize["boolean"] = ( data, mustInitiate, isNumeric, isKey, isLast, first, jobstate ) =>
		{
			//	Prefix if we must.
			if ( mustInitiate )
			{
				if ( data is true )
				{
					return "b1";
				}
				else
				{
					return "b0";
				}
			}

			if ( data is true )
			{
				return "1";
			}
			else
			{
				return "0";
			}
		};

		//	Fastest.
		_serialize["nil"] = ( data, mustInitiate, isNumeric, isKey, isLast, first, jobstate ) =>
		{
			return "@";
		};

		/*    This section handles additions necessary for Garry's Mod.    */

		// if gmod then	--	Luckily, a specific table named after the game is present in Garry's Mod.
		var extra_deserialize = new Dictionary<string, Deserializer>
		{
			//	Entities are stored simply by the ID. They're meant to be transfered, not stored anyway.
			//	Exactly like a number definition, except it begins with "e".
			["Entity"] = ( s, i, len, unnecessaryEnd, jobstate ) =>
			{
				//	Locals, locals, locals, locals

				var a = find( s, "[;:}~]", i );

				if ( a != null )
				{
					return (Entity( tonumber( sub( s, i, a.Value - 1 ) ) ), a.Value - 1);
				}

				throw Error( 613, "vON: Entity ID definition started... Found no end." );
			},

			//	A pair of 3 numbers separated by a comma (,).
			["Vector"] = ( s, i, len, unnecessaryEnd, jobstate ) =>
			{
				double? x = null, y = null, z = null;
				//	Locals, locals, locals, locals

				var a = find( s, ",", i );

				if ( a != null )
				{
					x = tonumber( sub( s, i, a.Value - 1 ) );
					i = a.Value + 1;
				}

				a = find( s, ",", i );

				if ( a != null )
				{
					y = tonumber( sub( s, i, a.Value - 1 ) );
					i = a.Value + 1;
				}

				a = find( s, "[;:}~]", i );

				if ( a != null )
				{
					z = tonumber( sub( s, i, a.Value - 1 ) );
				}

				if ( x != null && y != null && z != null )
				{
					return (new Vec3( x.Value, y.Value, z.Value ), a!.Value - 1);
				}

				throw Error( 646, "vON: Vector definition started... Found no end." );
			},

			//	A pair of 3 numbers separated by a comma (,).
			["Angle"] = ( s, i, len, unnecessaryEnd, jobstate ) =>
			{
				double? p = null, y = null, r = null;
				//	Locals, locals, locals, locals

				var a = find( s, ",", i );

				if ( a != null )
				{
					p = tonumber( sub( s, i, a.Value - 1 ) );
					i = a.Value + 1;
				}

				a = find( s, ",", i );

				if ( a != null )
				{
					y = tonumber( sub( s, i, a.Value - 1 ) );
					i = a.Value + 1;
				}

				a = find( s, "[;:}~]", i );

				if ( a != null )
				{
					r = tonumber( sub( s, i, a.Value - 1 ) );
				}

				if ( p != null && y != null && r != null )
				{
					return (new Ang( p.Value, y.Value, r.Value ), a!.Value - 1);
				}

				throw Error( 679, "vON: Angle definition started... Found no end." );
			},
		};

		var extra_serialize = new Dictionary<string, Serializer>
		{
			//	Same as numbers, except they start with "e" instead of "n".
			["Entity"] = ( data_, mustInitiate, isNumeric, isKey, isLast, first, jobstate ) =>
			{
				var data = EntIndex( data_ ).ToString( System.Globalization.CultureInfo.InvariantCulture );

				if ( mustInitiate )
				{
					if ( isKey || isLast )
					{
						return "e" + data;
					}
					else
					{
						return "e" + data + ";";
					}
				}

				if ( isKey || isLast )
				{
					return data;
				}
				else
				{
					return data + ";";
				}
			},

			//	3 numbers separated by a comma.
			["Vector"] = ( data_, mustInitiate, isNumeric, isKey, isLast, first, jobstate ) =>
			{
				var data = (Vec3)data_!;
				if ( mustInitiate )
				{
					if ( isKey || isLast )
					{
						return "v" + tostring( data.X ) + "," + tostring( data.Y ) + "," + tostring( data.Z );
					}
					else
					{
						return "v" + tostring( data.X ) + "," + tostring( data.Y ) + "," + tostring( data.Z ) + ";";
					}
				}

				if ( isKey || isLast )
				{
					return tostring( data.X ) + "," + tostring( data.Y ) + "," + tostring( data.Z );
				}
				else
				{
					return tostring( data.X ) + "," + tostring( data.Y ) + "," + tostring( data.Z ) + ";";
				}
			},

			//	3 numbers separated by a comma.
			["Angle"] = ( data_, mustInitiate, isNumeric, isKey, isLast, first, jobstate ) =>
			{
				var data = (Ang)data_!;
				if ( mustInitiate )
				{
					if ( isKey || isLast )
					{
						return "a" + tostring( data.P ) + "," + tostring( data.Y ) + "," + tostring( data.R );
					}
					else
					{
						return "a" + tostring( data.P ) + "," + tostring( data.Y ) + "," + tostring( data.R ) + ";";
					}
				}

				if ( isKey || isLast )
				{
					return tostring( data.P ) + "," + tostring( data.Y ) + "," + tostring( data.R );
				}
				else
				{
					return tostring( data.P ) + "," + tostring( data.Y ) + "," + tostring( data.R ) + ";";
				}
			},
		};

		foreach ( var (k, v) in extra_serialize )
		{
			_serialize[k] = v;
		}

		foreach ( var (k, v) in extra_deserialize )
		{
			_deserialize[k] = v;
		}

		var extraEntityTypes = new[] { "Vehicle", "Weapon", "NPC", "Player", "NextBot" };

		for ( int i = 1; i <= extraEntityTypes.Length; i++ )
		{
			_serialize[extraEntityTypes[i - 1]] = _serialize["Entity"];
		}
		// end
	}

	/// <summary>A new Lua table of the deserializer.</summary>
	static Dictionary<object, object?> NewTable() => new();

	/// <summary>Entity(id) of the deserializer: tonumber(nil) passes nil, which GMod's Entity() rejects.</summary>
	static object? Entity( double? id )
	{
		if ( id == null ) throw new LuaError( "bad argument #1 to 'Entity' (number expected, got nil)" );
		return GmodGlobals.Entity( (int)id.Value );
	}

	/// <summary>data:EntIndex() of a shim entity or a wire entity.</summary>
	static int EntIndex( object? data ) => data switch
	{
		Wire.Gmod.Entity e => e.EntIndex(),
		IWireEntity w => w.EntIndex,
		_ => throw new LuaError( "attempt to call method 'EntIndex' (a nil value)" ),
	};

	/*    This section exposes the functions of the library.    */

	static void checkTableForRecursion( object tab, Dictionary<object, object?> @checked, ref double checkedID, Dictionary<object, object?> assoc )
	{
		var id = checkedID;

		if ( !@checked.ContainsKey( tab ) && !assoc.ContainsKey( tab ) )
		{
			assoc[tab] = id;
			checkedID = id + 1;
		}
		else
		{
			@checked[tab] = true;
		}

		foreach ( var k in Keys( tab ) )
		{
			var v = Index( tab, k );
			if ( Gmod.Gmod.type( k ) == "table" && !@checked.ContainsKey( k ) )
			{
				checkTableForRecursion( k, @checked, ref checkedID, assoc );
			}

			if ( Gmod.Gmod.type( v ) == "table" && !@checked.ContainsKey( v! ) )
			{
				checkTableForRecursion( v!, @checked, ref checkedID, assoc );
			}
		}
	}

	/// <summary>_d_meta.__call</summary>
	public static object? Deserialize( object? str, object? allowIdRewriting = null )
	{
		if ( str is string s )
		{
			return _deserialize["table"]( s, 1, s.Length, true, new VonJobstate { _1 = new Dictionary<object, object?>(), _2 = allowIdRewriting } ).Val;
		}

		throw Error( 793, "vON: You must deserialize a string, not a " + Gmod.Gmod.type( str ) );
	}

	/// <summary>_s_meta.__call</summary>
	public static string Serialize( object? data, object? checkRecursion = null )
	{
		if ( Gmod.Gmod.type( data ) == "table" )
		{
			if ( Gmod.Gmod.Truthy( checkRecursion ) )
			{
				Dictionary<object, object?> assoc = NewRefs(), @checked = NewRefs();
				double checkedID = 1;

				checkTableForRecursion( data!, @checked, ref checkedID, assoc );

				return _serialize["table"]( data, false, false, false, false, true, new VonJobstate { _1 = assoc, _2 = NewRefs() } );
			}

			return _serialize["table"]( data, false, false, false, false, true, new VonJobstate { _1 = null } );
		}

		throw Error( 810, "vON: You must serialize a table, not a " + Gmod.Gmod.type( data ) );
	}
}

public static partial class WireLib
{
	/// <summary>WireLib.von</summary>
	public static class von
	{
		public const string version = "1.3.4";
		public const int versionNumber = 1003004; //	Reserving 3 digits per version component.

		/// <summary>WireLib.von.deserialize(str, allowIdRewriting)</summary>
		public static object? deserialize( object? str, object? allowIdRewriting = null ) => VonLua.Deserialize( str, allowIdRewriting );

		/// <summary>WireLib.von.serialize(data, checkRecursion)</summary>
		public static string serialize( object? data, object? checkRecursion = null ) => VonLua.Serialize( data, checkRecursion );
	}
}
