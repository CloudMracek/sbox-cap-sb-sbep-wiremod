using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Wire.Gmod;

/// <summary>
/// The bytes of a net / usermessage between the server world and a client world (GMod's network channel): the values written in order, an entity
/// as its EntIndex (net.WriteEntity sends the index; the client reads the entity of that index it knows, NULL when it has none).
/// Tables go as their key / value pairs (net.WriteTable).
/// </summary>
public static class NetWire
{
	static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	public static string Encode( IReadOnlyList<object?> values )
	{
		var sb = new StringBuilder();
		foreach ( var v in values ) Put( sb, v );
		return sb.ToString();
	}

	/// <summary>The values again; <paramref name="entity"/> gives the entity of an index on the reading side (null: NULL).</summary>
	public static object?[] Decode( string text, Func<int, Entity?> entity )
	{
		var list = new List<object?>();
		var i = 0;
		while ( i < text.Length ) list.Add( Get( text, ref i, entity ) );
		return list.ToArray();
	}

	static void Num( StringBuilder sb, double d ) => sb.Append( d.ToString( "R", Inv ) ).Append( ';' );

	static void Put( StringBuilder sb, object? v )
	{
		switch ( v )
		{
			case null: sb.Append( 'n' ); break;
			case bool b: sb.Append( b ? "T" : "F" ); break;
			case int n: sb.Append( 'i' ).Append( n.ToString( Inv ) ).Append( ';' ); break;
			case double d: sb.Append( 'd' ); Num( sb, d ); break;
			case float f: sb.Append( 'd' ); Num( sb, f ); break;
			case string s: sb.Append( 's' ).Append( s.Length.ToString( Inv ) ).Append( ':' ).Append( s ); break;
			case Vec3 p: sb.Append( 'v' ); Num( sb, p.X ); Num( sb, p.Y ); Num( sb, p.Z ); break;
			case Ang a: sb.Append( 'a' ); Num( sb, a.P ); Num( sb, a.Y ); Num( sb, a.R ); break;
			case Entity e: sb.Append( 'e' ).Append( ( e.IsValid() ? e.EntIndex() : -1 ).ToString( Inv ) ).Append( ';' ); break;
			case IDictionary d:
				sb.Append( 't' ).Append( d.Count.ToString( Inv ) ).Append( ';' );
				foreach ( DictionaryEntry kv in d ) { Put( sb, kv.Key ); Put( sb, kv.Value ); }
				break;
			case IList l:
				// a Lua array: the keys 1..n
				sb.Append( 't' ).Append( l.Count.ToString( Inv ) ).Append( ';' );
				for ( var k = 0; k < l.Count; k++ ) { Put( sb, (double)( k + 1 ) ); Put( sb, l[k] ); }
				break;
			case IConvertible c: sb.Append( 'd' ); Num( sb, c.ToDouble( Inv ) ); break;
			default: throw new ArgumentException( "net: a value the channel cannot carry: " + v.GetType().Name );
		}
	}

	static string Until( string t, ref int i, char end )
	{
		var j = t.IndexOf( end, i );
		var s = t.Substring( i, j - i );
		i = j + 1;
		return s;
	}

	static double D( string t, ref int i ) => double.Parse( Until( t, ref i, ';' ), Inv );

	static object? Get( string t, ref int i, Func<int, Entity?> entity )
	{
		var tag = t[i++];
		switch ( tag )
		{
			case 'n': return null;
			case 'T': return true;
			case 'F': return false;
			case 'i': return int.Parse( Until( t, ref i, ';' ), Inv );
			case 'd': return D( t, ref i );
			case 's':
			{
				var len = int.Parse( Until( t, ref i, ':' ), Inv );
				var s = t.Substring( i, len );
				i += len;
				return s;
			}
			case 'v': return new Vec3( D( t, ref i ), D( t, ref i ), D( t, ref i ) );
			case 'a': return new Ang( D( t, ref i ), D( t, ref i ), D( t, ref i ) );
			case 'e':
			{
				var idx = int.Parse( Until( t, ref i, ';' ), Inv );
				return idx < 0 ? null : entity( idx );
			}
			case 't':
			{
				var n = int.Parse( Until( t, ref i, ';' ), Inv );
				var d = new Dictionary<object, object?>();
				for ( var k = 0; k < n; k++ )
				{
					var key = Get( t, ref i, entity );
					var val = Get( t, ref i, entity );
					if ( key != null ) d[key] = val;
				}
				return d;
			}
			default: throw new FormatException( "net: unknown value tag " + tag );
		}
	}
}
