using System;
using System.Collections.Generic;
using System.Text;
using Wire.Gates;

namespace Wire.E2.Lib;

/// <summary>
/// core/wirelink.lua. A wirelink value is the <see cref="WireNode"/> itself (an entity with ports in GMod); nil is null.
/// "ent.WriteCell / ent.ReadCell" existence checks are <see cref="IWireMemory.HasWriteCell"/> / HasReadCell.
/// Setting an input is deferred: values are cached per chip and pushed through WireLib.TriggerInput after the
/// chip's execution (the postexecute hook). Port aliases (ENT.InputAliases / OutputAliases) do not exist on wire
/// nodes here, so names are used as given.
/// </summary>
public static class WirelinkLib
{
	const string CacheKey = "triggercache";

	/// <summary>The wirelink type_check (`not IsValid(v)`): true when the value is not a valid wirelink.</summary>
	public static bool NotAWirelink( object? v ) => v is not WireNode n || !n.IsValid;

	/// <summary>A wirelink (or an entity reference to a node) as the node, or null.</summary>
	public static WireNode? Node( object? v ) => v switch
	{
		WireNode n => n,
		WireEntityRef { Target: WireNode n } => n,
		_ => null,
	};

	/// <summary>validWirelink(self, ent): IsValid(ent) and isOwner(self, ent). Returns the node, or null.</summary>
	static WireNode? Valid( E2Context s, object? v )
	{
		var node = Node( v );
		if ( node == null || !node.IsValid ) return null;
		var game = EntityLib.Game( s );
		if ( game.MaxPlayers() == 1 ) return node;
		var ent = game.EntityOf( node );
		if ( ent != null ) return EntityLib.IsOwner( s, ent ) ? node : null;
		// a node without an engine entity: the chip itself, otherwise its recorded owner
		if ( ReferenceEquals( node, s.Entity ) ) return node;
		return EntityLib.IsFriend( node.Owner, s.Player ) && node.Owner != null ? node : null;
	}

	static IWireMemory? Mem( WireNode node ) => node as IWireMemory;
	static IWireMemory? ReadMem( WireNode node ) => node is IWireMemory { HasReadCell: true } m ? m : null;
	static IWireMemory? WriteMem( WireNode node ) => node is IWireMemory { HasWriteCell: true } m ? m : null;

	static Dictionary<string, (WireNode Ent, string Port, object? Value)> Cache( E2Context s )
	{
		if ( s.Data.TryGetValue( CacheKey, out var c ) && c is Dictionary<string, (WireNode, string, object?)> d ) return d;
		var n = new Dictionary<string, (WireNode, string, object?)>();
		s.Data[CacheKey] = n;
		return n;
	}

	/// <summary>local TriggerInput(self, ent, portname, value, typename): queues the write when the port exists with that type.</summary>
	static object? QueueInput( E2Context s, WireNode ent, string portname, object? value, string typename )
	{
		if ( ent.Inputs == null || !ent.Inputs.TryGetValue( portname, out var input ) ) return value;
		if ( input.Type != typename ) return value;
		Cache( s )[ent.EntIndex + "__" + portname] = (ent, portname, value);
		return value;
	}

	static double Floor( double v ) => Math.Floor( v );
	static double Clamp( double v, double lo, double hi ) => Lua.Min( Lua.Max( v, lo ), hi );

	// ---- memory helpers ----

	static double WriteStringZero( IWireMemory e, double address, string str )
	{
		if ( !e.WriteCell( address + str.Length, 0 ) ) return 0;
		for ( int index = 1; index <= str.Length; index++ )
			if ( !e.WriteCell( address + index - 1, str[index - 1] ) ) return 0;
		return address + str.Length + 1;
	}

	static string ReadStringZero( IWireMemory e, double address )
	{
		var sb = new StringBuilder();
		for ( double index = address; index <= address + 16384; index++ )
		{
			var b = e.ReadCell( index );
			if ( b == null ) return "";
			double byt = b.Value;
			if ( byt < 1 ) break;
			if ( byt >= 256 ) byt = 32;
			sb.Append( Lua.Char( Floor( byt ) ) );
		}
		return sb.ToString();
	}

	/// <summary>The Lua sequence a table value stands for under # / ipairs; an E2 table object has no array part.</summary>
	static IList<object?>? Seq( object? v ) => v switch
	{
		List<object?> l => l,
		double[] a => Array.ConvertAll( a, x => (object?)x ),
		E2Table => Array.Empty<object?>(),
		_ => null,
	};

	static double WriteArray( IWireMemory e, double address, IList<object?> data, Dictionary<object, double> lookup )
	{
		int n = data.Count;
		// check if enough space is available
		if ( !e.WriteCell( address + n - 1, 0 ) ) return 0;
		// write the trailing 0 byte
		e.WriteCell( address + n, 0 );
		double free = address + n + 1;

		for ( int index = 1; index <= n; index++ )
		{
			var value = data[index - 1];
			if ( value == null ) break; // ipairs stops at the first nil
			if ( value is double d )
			{
				if ( !e.WriteCell( address + index - 1, d ) ) return 0;
			}
			else if ( value is string str )
			{
				if ( !e.WriteCell( address + index - 1, free ) ) return 0;
				free = WriteStringZero( e, free, str );
				if ( free == 0 ) return 0;
			}
			else if ( value is Vec3 v )
			{
				if ( !e.WriteCell( address + index - 1, free ) ) return 0;
				free = WriteArray( e, free, new object?[] { v.X, v.Y, v.Z }, lookup );
			}
			else if ( Seq( value ) is { } sub )
			{
				if ( lookup.TryGetValue( value, out var at ) )
				{
					if ( !e.WriteCell( address + index - 1, at ) ) return 0;
				}
				else
				{
					lookup[value] = free;
					if ( !e.WriteCell( address + index - 1, free ) ) return 0;
					free = WriteArray( e, free, sub, lookup );
				}
			}
			// other types (angles, entities, ...) are skipped
		}
		return free;
	}

	static double WriteArraySimple( IWireMemory e, IEnumerable<KeyValuePair<double, object?>> data, double address )
	{
		double written = 0;
		foreach ( var (index, value) in data )
		{
			if ( value is not double d ) continue;
			if ( !e.WriteCell( address + index - 1, d ) ) return 0;
			written++;
		}
		return written;
	}

	static IEnumerable<KeyValuePair<double, object?>> Indexed( List<object?> l )
	{
		for ( int i = 0; i < l.Count; i++ ) yield return new KeyValuePair<double, object?>( i + 1, l[i] );
	}

	// ---- console screen text ----

	static double Conv( Vec3 vec )
	{
		double r = Clamp( Floor( vec.X / 28 ), 0, 9 ), g = Clamp( Floor( vec.Y / 28 ), 0, 9 ), b = Clamp( Floor( vec.Z / 28 ), 0, 9 );
		return Floor( r ) * 100 + Floor( g ) * 10 + Floor( b );
	}

	static double Color( object? c ) => c is Vec3 v ? Conv( v ) : (double)c!;

	static double Params( object? textcolor, object? bgcolor, double flash )
	{
		double tc = Clamp( Floor( Color( textcolor ) ), 0, 999 );
		double bg = Clamp( Floor( Color( bgcolor ) ), 0, 999 );
		return (flash != 0 ? 1 : 0) * 1000000 + bg * 1000 + tc;
	}

	static void WriteString( E2Context s, object? self, string text, double x, double y, object? textcolor, object? bgcolor, double flash )
	{
		var node = Valid( s, self );
		if ( node == null || WriteMem( node ) is not { } e ) return;
		double prm = Params( textcolor, bgcolor, flash );
		double xorig = x;
		for ( int i = 0; i < text.Length; i++ )
		{
			int b = text[i];
			if ( b == 10 ) { y++; x = xorig; continue; }
			if ( x >= 30 ) { x = 0; y++; }
			double address = 2 * (y * 30 + x);
			x++;
			if ( address >= 1080 || address < 0 ) return;
			e.WriteCell( address, b );
			e.WriteCell( address + 1, prm );
		}
	}

	static void WriteUnicodeString( E2Context s, object? self, string text, double x, double y, object? textcolor, object? bgcolor, double flash )
	{
		var node = Valid( s, self );
		if ( node == null || WriteMem( node ) is not { } e ) return;
		double prm = Params( textcolor, bgcolor, flash );
		double xorig = x;
		int len = text.Length;
		int i = 1;
		while ( i <= len )
		{
			double b = text[i - 1];
			if ( b == 10 ) { y++; x = xorig; }
			else
			{
				if ( b >= 128 )
				{
					if ( b >= 240 )
					{
						// 4 byte sequence (unsupported by engine, but it should only occupy one character on the console screen)
						if ( i + 3 > len ) b = 0;
						else
						{
							b = (b % 8) * 262144;
							b += (text[i] % 64) * 4096;
							b += (text[i + 1] % 64) * 64;
							b += text[i + 2] % 64;
						}
						i += 3;
					}
					else if ( b >= 224 )
					{
						if ( i + 2 > len ) b = 0;
						else
						{
							b = (b % 16) * 4096;
							b += (text[i] % 64) * 64;
							b += text[i + 1] % 64;
						}
						i += 2;
					}
					else if ( b >= 192 )
					{
						if ( i + 1 > len ) b = 0;
						else
						{
							b = (b % 32) * 64;
							b += text[i] % 64;
						}
						i += 1;
					}
					else b = 0; // invalid sequence
				}
				if ( x >= 30 ) { x = 0; y++; }
				double address = 2 * (y * 30 + x);
				x++;
				if ( address >= 1080 || address < 0 ) return;
				e.WriteCell( address, b );
				e.WriteCell( address + 1, prm );
			}
			i++;
		}
	}

	static object ZeroOf( E2Type t ) => t.Default()!;

	public static void Register( E2Registry r )
	{
		r.RegisterCallback( "construct", s => { s.Data[CacheKey] = new Dictionary<string, (WireNode, string, object?)>(); return null; } );

		r.RegisterCallback( "postexecute", s =>
		{
			var cache = Cache( s );
			foreach ( var (_, (ent, port, value)) in new List<KeyValuePair<string, (WireNode Ent, string Port, object? Value)>>( cache ) )
				WireLib.TriggerInput( ent, port, value!, null );
			s.Data[CacheKey] = new Dictionary<string, (WireNode, string, object?)>();
			return null;
		} );

		r.SetCost( 2 ); // temporary
		r.Def( "number operator_is(wirelink this)", ( s, a, t ) => Valid( s, a[0] ) != null ? 1.0 : 0.0 );

		r.Def( "number wirelink:isHiSpeed()", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null ) return 0.0;
			return n is IWireMemory { HasReadCell: true } || n is IWireMemory { HasWriteCell: true } ? 1.0 : 0.0;
		} );

		r.Def( "entity wirelink:entity()", ( s, a, t ) =>
		{
			var n = Node( a[0] );
			if ( n == null ) return WireEntityRef.Null;
			var ent = EntityLib.Game( s ).EntityOf( n );
			return ent != null ? EntityLib.Ref( s, ent ) : WireEntityRef.Of( n );
		} );

		r.Def( "number wirelink:hasInput(string portname)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || n.Inputs == null ) return 0.0;
			return n.Inputs.ContainsKey( (string)a[1]! ) ? 1.0 : 0.0;
		} );

		r.Def( "number wirelink:hasOutput(string portname)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || n.Outputs == null ) return 0.0;
			return n.Outputs.ContainsKey( (string)a[1]! ) ? 1.0 : 0.0;
		} );

		r.SetCost( 15 ); // temporary
		r.Def( "void wirelink:setXyz(vector value)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null ) return null;
			var v = (Vec3)a[1]!;
			QueueInput( s, n, "X", v.X, "NORMAL" );
			QueueInput( s, n, "Y", v.Y, "NORMAL" );
			QueueInput( s, n, "Z", v.Z, "NORMAL" );
			return null;
		} );

		r.Def( "vector wirelink:xyz()", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || n.Outputs == null ) return Vec3.Zero;
			if ( !n.Outputs.TryGetValue( "X", out var x ) || !n.Outputs.TryGetValue( "Y", out var y ) || !n.Outputs.TryGetValue( "Z", out var z ) ) return Vec3.Zero;
			if ( x.Type != "NORMAL" || y.Type != "NORMAL" || z.Type != "NORMAL" ) return Vec3.Zero;
			return new Vec3( (double)x.Value, (double)y.Value, (double)z.Value );
		} );

		r.SetCost( 5 ); // temporary
		// Return E2 wirelink
		r.Def( "wirelink wirelink()", ( s, a, t ) => s.Entity );

		r.SetCost( 1 );
		r.Def( "wirelink nowirelink()", ( s, a, t ) => null );

		r.SetCost( 15 ); // temporary
		r.Def( "array wirelink:inputs()", ( s, a, t ) =>
		{
			var list = new List<object?>();
			var n = Valid( s, a[0] );
			if ( n == null || n.Inputs == null ) return list;
			var ports = new List<WireInput>( n.Inputs.Values );
			ports.Sort( ( p, q ) => p.Num.CompareTo( q.Num ) );
			foreach ( var p in ports ) list.Add( p.Name );
			return list;
		} );

		r.Def( "array wirelink:outputs()", ( s, a, t ) =>
		{
			var list = new List<object?>();
			var n = Valid( s, a[0] );
			if ( n == null || n.Outputs == null ) return list;
			var ports = new List<WireOutput>( n.Outputs.Values );
			ports.Sort( ( p, q ) => p.Num.CompareTo( q.Num ) );
			foreach ( var p in ports ) list.Add( p.Name );
			return list;
		} );

		static string TypeName( WirePort? p )
		{
			var type = p?.Type ?? "";
			if ( type == "NORMAL" ) type = "number";
			return Lua.Lower( type );
		}

		r.Def( "string wirelink:inputType(string Input)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || n.Inputs == null || !n.Inputs.TryGetValue( (string)a[1]!, out var p ) ) return "";
			return TypeName( p );
		} );

		r.Def( "string wirelink:outputType(string Output)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || n.Outputs == null || !n.Outputs.TryGetValue( (string)a[1]!, out var p ) ) return "";
			return TypeName( p );
		} );

		r.SetCost( 5 ); // temporary
		r.Def( "number wirelink:writeCell(address, value)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || WriteMem( n ) is not { } m ) return 0.0;
			return m.WriteCell( (double)a[1]!, (double)a[2]! ) ? 1.0 : 0.0;
		}, "[deprecated]" );

		r.Def( "number wirelink:readCell(address)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || ReadMem( n ) is not { } m ) return 0.0;
			return m.ReadCell( (double)a[1]! ) ?? 0.0;
		}, "[deprecated, nodiscard]" );

		r.Def( "array wirelink:readArray(start, size)", ( s, a, t ) =>
		{
			double start = (double)a[1]!, size = (double)a[2]!;
			var ret = new List<object?>();
			if ( size < 0 || double.IsNaN( size ) ) return ret;
			var n = Valid( s, a[0] );
			if ( n == null || ReadMem( n ) is not { } m ) return ret;

			s.Prf += size;
			if ( s.Prf > E2Quota.TickQuota ) throw s.ForceThrow( "perf" );

			for ( int i = 1; i <= size; i++ )
			{
				var v = m.ReadCell( start + (i - 1) );
				while ( ret.Count < i - 1 ) ret.Add( null );
				if ( v != null ) ret.Add( v.Value ); else ret.Add( null );
			}
			while ( ret.Count > 0 && ret[^1] == null ) ret.RemoveAt( ret.Count - 1 );
			return ret;
		} );

		r.RegisterOperator( "indexset", "xwlnn", "", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null ) return null;
			WriteMem( n )?.WriteCell( (double)a[1]!, (double)a[2]! );
			return null;
		}, 3 );

		r.RegisterOperator( "indexget", "xwln", "n", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || ReadMem( n ) is not { } m ) return 0.0;
			return m.ReadCell( (double)a[1]! ) ?? 0.0;
		}, 3 );

		r.SetCost( 20 ); // temporary
		r.RegisterOperator( "indexset", "xwlnv", "", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null ) return null;
			if ( WriteMem( n ) is { } m )
			{
				double addr = (double)a[1]!;
				var v = (Vec3)a[2]!;
				m.WriteCell( addr, v.X );
				m.WriteCell( addr + 1, v.Y );
				m.WriteCell( addr + 2, v.Z );
			}
			return null;
		}, 20 );

		// upstream returns nil for an invalid wirelink here; a vector slot cannot hold nil, so it is the zero vector
		r.RegisterOperator( "indexget", "xwlnv", "v", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null ) return Vec3.Zero;
			if ( ReadMem( n ) is { } m )
			{
				double addr = (double)a[1]!;
				return new Vec3( m.ReadCell( addr ) ?? 0, m.ReadCell( addr + 1 ) ?? 0, m.ReadCell( addr + 2 ) ?? 0 );
			}
			return Vec3.Zero;
		}, 20 );

		r.RegisterOperator( "indexset", "xwlns", "", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || WriteMem( n ) is not { } m ) return "";
			WriteStringZero( m, (double)a[1]!, (string)a[2]! );
			return null;
		}, 20 );

		r.RegisterOperator( "indexget", "xwlns", "s", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || ReadMem( n ) is not { } m ) return "";
			return ReadStringZero( m, (double)a[1]! );
		}, 20 );

		r.SetCost( 20 ); // temporary

		// writeString(text, x, y [, textcolor [, bgcolor [, flash]]]) with number or vector colors
		E2Fn writeString = ( s, a, t ) =>
		{
			object? tc = a.Length > 4 ? a[4] : 999.0, bg = a.Length > 5 ? a[5] : 0.0;
			double flash = a.Length > 6 ? (double)a[6]! : 0.0;
			WriteString( s, a[0], (string)a[1]!, (double)a[2]!, (double)a[3]!, tc, bg, flash );
			return null;
		};
		E2Fn writeUnicodeString = ( s, a, t ) =>
		{
			object? tc = a.Length > 4 ? a[4] : 999.0, bg = a.Length > 5 ? a[5] : 0.0;
			double flash = a.Length > 6 ? (double)a[6]! : 0.0;
			WriteUnicodeString( s, a[0], (string)a[1]!, (double)a[2]!, (double)a[3]!, tc, bg, flash );
			return null;
		};
		r.Def( "void wirelink:writeString(string text, x, y, textcolor, bgcolor, flash)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y, textcolor, bgcolor)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y, textcolor)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y, textcolor, vector bgcolor, flash) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor, flash)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y, vector textcolor, bgcolor, flash) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor, flash)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y, vector textcolor, vector bgcolor, flash) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor, flash)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y, textcolor, vector bgcolor) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y, vector textcolor, bgcolor) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y, vector textcolor, vector bgcolor) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor)", writeString );
		r.Def( "void wirelink:writeString(string text, x, y, vector textcolor) = e2function void wirelink:writeString(string text, x, y, textcolor)", writeString );

		r.Def( "void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor, flash)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y, textcolor)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y, textcolor, vector bgcolor, flash) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor, flash)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y, vector textcolor, bgcolor, flash) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor, flash)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y, vector textcolor, vector bgcolor, flash) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor, flash)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y, textcolor, vector bgcolor) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y, vector textcolor, bgcolor) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y, vector textcolor, vector bgcolor) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor)", writeUnicodeString );
		r.Def( "void wirelink:writeUnicodeString(string text, x, y, vector textcolor) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor)", writeUnicodeString );

		// Writes a null-terminated string to the given address. Returns the next free address or 0 on failure.
		r.Def( "number wirelink:writeString(address, string data)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || WriteMem( n ) is not { } m ) return 0.0;
			return WriteStringZero( m, (double)a[1]!, (string)a[2]! );
		} );

		// Reads a null-terminated string from the given address. Returns an empty string on failure.
		r.Def( "string wirelink:readString(address)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || ReadMem( n ) is not { } m ) return "";
			return ReadStringZero( m, (double)a[1]! );
		} );

		r.Def( "number wirelink:writeArray(address, array data)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || WriteMem( n ) is not { } m ) return 0.0;
			return WriteArray( m, (double)a[1]!, (List<object?>)a[2]!, new Dictionary<object, double>( ReferenceEqualityComparer.Instance ) );
		} );

		r.Def( "number wirelink:writeTable(address, table data )", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || WriteMem( n ) is not { } m ) return 0.0;
			var tbl = (E2Table)a[2]!;
			var seq = new List<object?>();
			for ( double k = 1; tbl.N.TryGetValue( k, out var v ); k++ ) seq.Add( v );
			return WriteArray( m, (double)a[1]!, seq, new Dictionary<object, double>( ReferenceEqualityComparer.Instance ) );
		} );

		r.Def( "number wirelink:writeArraySimple(address, array data)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || WriteMem( n ) is not { } m ) return 0.0;
			return WriteArraySimple( m, Indexed( (List<object?>)a[2]! ), (double)a[1]! );
		} );

		r.Def( "number wirelink:writeTableSimple(address, table data)", ( s, a, t ) =>
		{
			var n = Valid( s, a[0] );
			if ( n == null || WriteMem( n ) is not { } m ) return 0.0;
			var pairs = new List<KeyValuePair<double, object?>>();
			foreach ( var kv in ((E2Table)a[2]!).N ) pairs.Add( new KeyValuePair<double, object?>( kv.Key, kv.Value ) );
			return WriteArraySimple( m, pairs, (double)a[1]! );
		} );

		// Events for when THIS e2 is read or written to via wirelink, hispeed, whatever uses read & write cell.
		r.SetCost( 2 );
		r.Def( "void hispeedReturnValue(number value)", ( s, a, t ) =>
		{
			s.Data["hispeedIOError"] = false;
			s.Data["readCellValue"] = a[0];
			return null;
		} );

		r.Def( "void hispeedSetError(number value)", ( s, a, t ) =>
		{
			s.Data["hispeedIOError"] = (double)a[0]! != 0;
			return null;
		} );

		r.RegisterEvent( "readCell", new[] { ("Address", "n") } );
		r.RegisterEvent( "writeCell", new[] { ("Address", "n"), ("Value", "n") } );
	}

	/// <summary>The registerCallback("postinit") getters and setters: one pair of index operators and T:type(port) / T:setType(port, v) per type.</summary>
	public static void PostInit( E2Registry r )
	{
		var deprecated = new E2Attrs { Legacy = false, Deprecated = true };

		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			var typename = type.Name;
			var fname = typename == "NORMAL" ? "NUMBER" : typename;
			var getter = Lua.Lower( fname );
			var setter = "set" + Lua.Upper( Lua.Sub( fname, 1, 1 ) ) + Lua.Lower( Lua.Sub( fname, 2 ) );
			var inSer = type.InputSerialize;
			var outSer = type.OutputSerialize;

			object? Zero( E2Context s ) => inSer != null ? inSer( s, ZeroOf( type ) ) : type.Default();

			object? Getf( E2Context s, object? self, string portname )
			{
				var n = Valid( s, self );
				if ( n == null || n.Outputs == null || !n.Outputs.TryGetValue( portname, out var port ) || port.Type != typename ) return Zero( s );
				return inSer != null ? inSer( s, port.Value ) : port.Value;
			}

			object? Setf( E2Context s, object? self, string portname, object? value )
			{
				var n = Valid( s, self );
				if ( n == null || n.Inputs == null ) return value;
				QueueInput( s, n, portname, outSer != null ? outSer( s, value ) : value, typename );
				return value;
			}

			r.RegisterOperator( "indexget", "xwls" + id, id, ( s, a, t ) => Getf( s, a[0], (string)a[1]! ), 5 );
			r.RegisterFunction( getter, "xwl:s", id, ( s, a, t ) => Getf( s, a[0], (string)a[1]! ), 15, attrs: deprecated );
			r.RegisterOperator( "indexset", "xwls" + id, id, ( s, a, t ) => Setf( s, a[0], (string)a[1]!, a[2] ), 5 );
			r.RegisterFunction( setter, "xwl:s" + id, id, ( s, a, t ) => Setf( s, a[0], (string)a[1]!, a[2] ), 15, attrs: deprecated );
		}
	}
}
