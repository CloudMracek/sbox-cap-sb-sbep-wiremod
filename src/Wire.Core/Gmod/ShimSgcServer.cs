using System.Collections;
using System.Collections.Generic;
using Wire.E2.Lib;

namespace Wire.Gmod;

// What lua/entities/sgc_server.lua calls that no other port needed: util.CRC, util.JSONToTable / util.TableToJSON on plain tables
// (Dictionary<object, object?>, numbers as double), and the use type ONOFF_USE.

public static partial class GmodConst
{
	/// <summary>ONOFF_USE: ENT:Use gets value 1 on the press and 0 on the release of the use key.</summary>
	public const int ONOFF_USE = 1;
}

public static partial class util
{
	/// <summary>util.CRC(str): the CRC32 of the bytes of the string, as a decimal string.</summary>
	public static string CRC( string s )
	{
		uint crc = 0xFFFFFFFF;
		foreach ( var b in System.Text.Encoding.UTF8.GetBytes( s ) )
		{
			crc ^= b;
			for ( var k = 0; k < 8; k++ ) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
		}
		return (~crc).ToString( System.Globalization.CultureInfo.InvariantCulture );
	}

	/// <summary>
	/// util.JSONToTable(str): the table (a Dictionary with keys that look like numbers turned into numbers, as GMod does), or null when the
	/// text is no JSON table. The reader is the one of E2's jsonDecode (SerializationLib), which follows GMod's.
	/// </summary>
	public static Dictionary<object, object?>? JSONToTable( string str ) => SerializationLib.JsonToTable( str ) is { } t ? ToDict( t ) : null;

	static Dictionary<object, object?> ToDict( SerializationLib.LuaTable t )
	{
		var d = new Dictionary<object, object?>();
		foreach ( var (k, v) in t.Pairs() ) d[k] = v is SerializationLib.LuaTable sub ? ToDict( sub ) : v;
		return d;
	}

	/// <summary>util.TableToJSON(tbl, pretty): the writer of E2's jsonEncode (SerializationLib), which follows GMod's.</summary>
	public static string TableToJSON( IDictionary tbl, bool pretty = false ) => SerializationLib.TableToJson( ToLuaTable( tbl ), pretty );

	static SerializationLib.LuaTable ToLuaTable( IDictionary d )
	{
		var t = new SerializationLib.LuaTable();
		foreach ( DictionaryEntry kv in d )
		{
			var k = kv.Key is int i ? (double)i : kv.Key;
			var v = kv.Value switch { IDictionary sub => ToLuaTable( sub ), int n => (double)n, var o => o };
			t.TrySet( k, v );
		}
		return t;
	}
}
