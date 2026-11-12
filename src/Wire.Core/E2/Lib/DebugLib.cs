using System;
using System.Collections.Generic;
using System.Text;
using Wire.Gates;

namespace Wire.E2.Lib;

/// <summary>
/// core/debug.lua. Everything that reaches the player (net messages, PrintMessage, notifications, the client's
/// convars) goes through <see cref="IGamePlayer"/>; the per-player print charges live in <see cref="WireWorld.Globals"/>.
/// </summary>
public static class DebugLib
{
	const string File = "entities/gmod_wire_expression2/core/debug.lua:";

	// Server convars at their defaults.
	/// <summary>wire_expression2_print_max_length (0..65532).</summary>
	public static int PrintMaxLength = 10000;
	/// <summary>wire_expression2_clipboard_character_limit.</summary>
	public static int ClipboardCharacterLimit = 512;
	/// <summary>wire_expression2_clipboard_cooldown, seconds.</summary>
	public static int ClipboardCooldownSeconds = 1;

	const double DefaultPrintDelay = 0.3;
	const double DefaultMaxPrints = 15;

	public const int HUD_PRINTNOTIFY = 1, HUD_PRINTCONSOLE = 2, HUD_PRINTTALK = 3, HUD_PRINTCENTER = 4;
	const int NOTIFY_GENERIC = 0;
	const double MAX_CAPTION_DURATION = 7;

	sealed class PrintDelay
	{
		public double NumCharges, LastTime;
	}

	static IGameWorld Game( E2Context s ) => s.Entity?.World.GameOrEmpty ?? EmptyGameWorld.Instance;
	static double CurTime( E2Context s ) => s.Entity?.World.CurTime ?? 0;

	/// <summary>defaultMaxLength: game.SinglePlayer() and 10000 or 1000.</summary>
	static double DefaultMaxLength( E2Context s ) => Game( s ).MaxPlayers() == 1 ? 10000 : 1000;

	static Dictionary<object, PrintDelay> PrintDelays( E2Context s )
	{
		var world = s.Entity?.World;
		if ( world == null ) return new( ReferenceEqualityComparer.Instance );
		if ( !world.Globals.TryGetValue( "printDelays", out var d ) ) world.Globals["printDelays"] = d = new Dictionary<object, PrintDelay>( ReferenceEqualityComparer.Instance );
		return (Dictionary<object, PrintDelay>)d;
	}

	/// <summary>hook "PlayerDisconnected": printDelays[ply] = nil.</summary>
	public static void PlayerDisconnected( WireWorld world, IGamePlayer ply )
	{
		if ( world.Globals.TryGetValue( "printDelays", out var d ) ) ((Dictionary<object, PrintDelay>)d).Remove( ply );
	}

	static PrintDelay GetDelaysOrCreate( E2Context s, IGamePlayer ply, double maxCharges )
	{
		var delays = PrintDelays( s );
		if ( !delays.TryGetValue( ply, out var pd ) ) delays[ply] = pd = new PrintDelay { NumCharges = maxCharges, LastTime = CurTime( s ) };
		return pd;
	}

	static bool CanPrint( E2Context s, IGamePlayer ply )
	{
		var maxCharges = ply.GetInfoNum( "wire_expression2_print_max", DefaultMaxPrints );
		var chargesDelay = ply.GetInfoNum( "wire_expression2_print_delay", DefaultPrintDelay );
		var pd = GetDelaysOrCreate( s, ply, maxCharges );
		var currentTime = CurTime( s );
		if ( pd.NumCharges < maxCharges )
		{
			var timePassed = currentTime - pd.LastTime;
			if ( timePassed > chargesDelay )
			{
				if ( chargesDelay == 0 )
				{
					pd.LastTime = currentTime;
					pd.NumCharges = maxCharges;
				}
				else
				{
					var chargesToAdd = Math.Floor( timePassed / chargesDelay );
					pd.LastTime = currentTime - Lua.Mod( timePassed, chargesDelay );
					pd.NumCharges += chargesToAdd;
				}
			}
		}
		if ( pd.NumCharges > maxCharges )
		{
			pd.NumCharges = maxCharges;
			pd.LastTime = currentTime;
		}
		return pd.NumCharges > 0;
	}

	static bool CheckDelay( E2Context s, IGamePlayer ply )
	{
		if ( !CanPrint( s, ply ) ) return false;
		var maxCharges = ply.GetInfoNum( "wire_expression2_print_max", DefaultMaxPrints );
		GetDelaysOrCreate( s, ply, maxCharges ).NumCharges--;
		return true;
	}

	/// <summary>checkOwner(self): IsValid(self.player).</summary>
	static IGamePlayer? Owner( E2Context s ) => s.Player is IGamePlayer p && p.IsValid ? p : null;

	/// <summary>self.player where the Lua code indexes it unchecked.</summary>
	static IGamePlayer Player( E2Context s, int line ) => s.Player as IGamePlayer
		?? throw new E2InternalException( File + line + ": attempt to index field 'player' (a nil value)" );

	static bool Valid( IGameEntity? e ) => e != null && e.IsValid;

	static bool CheckVehicle( E2Context s, IGameEntity? e )
	{
		if ( !Valid( e ) ) return s.Throw( "Invalid entity!", false );
		if ( !e!.IsVehicle() ) return s.Throw( "Expected Vehicle, got Entity", false );
		if ( !ColorLib.IsOwner( s, e ) ) return s.Throw( "You do not own this vehicle!", false );
		return true;
	}

	static IGamePlayer? Driver( IGameEntity vehicle ) => vehicle.GetDriver() is IGamePlayer p && p.IsValid ? p : null;

	static string Left( string text, int n ) => Lua.Sub( text, 1, n );

	/// <summary>Lua's (int) view of a length argument to string.sub (truncation).</summary>
	static int Len( double n ) => double.IsNaN( n ) ? 0 : n >= int.MaxValue ? int.MaxValue : n <= int.MinValue ? int.MinValue : (int)n;

	/// <summary>E2Lib.limitString(text, length)</summary>
	static string LimitString( string? text, double length )
	{
		if ( text == null ) throw new E2InternalException( "bad argument #1 to 'limitString' (string expected, got nil)" );
		return text.Length <= length ? text : Lua.Sub( text, 1, Len( length ) ) + "...";
	}

	/// <summary>repr(self, value, typeid): the type's toString, the string itself, or the type name.</summary>
	static string? Repr( E2Context s, object? value, string typeid )
	{
		var fn = s.Registry.GetFunction( "toString(" + typeid + ")" ) ?? s.Registry.GetFunction( "toString(" + typeid + ":)" );
		if ( fn != null && fn.Ret == "s" && fn.Op != null )
		{
			s.Prf += fn.Cost ?? 20;
			return (string?)fn.Op( s, new[] { value }, new[] { typeid } );
		}
		if ( typeid == "s" ) return (string?)value;
		return s.Registry.TypeById( typeid )?.Name ?? throw new E2InternalException( File + "124: attempt to index a nil value" );
	}

	public static void Register( E2Registry r )
	{
		r.SetCost( 2 );

		r.Def( "number playerCanPrint()", ( s, a, t ) =>
		{
			var ply = Owner( s );
			if ( ply == null ) return null;
			return CanPrint( s, ply ) ? 1.0 : 0.0;
		} );

		r.SetCost( 40 );

		r.Def( "void print(...args)", ( s, a, t ) =>
		{
			var ply = Owner( s );
			if ( ply == null || !CheckDelay( s, ply ) ) return null;
			int nargs = a.Length;
			s.Prf += nargs;
			if ( nargs > 0 )
			{
				var maxLen = Lua.Min( PrintMaxLength, ply.GetInfoNum( "wire_expression2_print_max_length", DefaultMaxLength( s ) ) );
				var parts = new string[nargs];
				for ( int i = 0; i < nargs; i++ ) parts[i] = LimitString( Repr( s, a[i], t[i] ), maxLen / nargs );
				var text = string.Join( "\t", parts );
				if ( text.Length > 0 )
				{
					var limited = LimitString( text, maxLen );
					s.Prf += limited.Length / 5.0;
					ply.E2Print( limited );
				}
			}
			return null;
		} );

		r.SetCost( 30 );

		r.Def( "number entity:printDriver(string text)", ( s, a, t ) =>
		{
			var e = ColorLib.Ent( a[0] );
			if ( !CheckVehicle( s, e ) ) return 0.0;
			var text = (string)a[1]!;
			if ( text.Contains( '"' ) ) return 0.0;
			var driver = Driver( e! );
			if ( driver == null || !CheckDelay( s, driver ) ) return 0.0;
			driver.ChatPrint( Left( text, 249 ) );
			return 1.0;
		} );

		r.SetCost( 30 );

		r.Def( "void hint(string text, duration)", ( s, a, t ) =>
		{
			var ply = Owner( s );
			if ( ply == null || !CheckDelay( s, ply ) ) return null;
			ply.AddNotify( Left( (string)a[0]!, 249 ), NOTIFY_GENERIC, G.Clamp( (double)a[1]!, 0.7, 7 ) );
			return null;
		} );

		r.Def( "number entity:hintDriver(string text, duration)", ( s, a, t ) =>
		{
			var e = ColorLib.Ent( a[0] );
			if ( !CheckVehicle( s, e ) ) return 0.0;
			var driver = Driver( e! );
			if ( driver == null || !CheckDelay( s, driver ) ) return 0.0;
			driver.AddNotify( Left( (string)a[1]!, 249 ), NOTIFY_GENERIC, G.Clamp( (double)a[2]!, 0.7, 7 ) );
			return 1.0;
		} );

		r.RegisterConstant( "HUD_PRINTNOTIFY", (double)HUD_PRINTNOTIFY );
		r.RegisterConstant( "HUD_PRINTCONSOLE", (double)HUD_PRINTCONSOLE );
		r.RegisterConstant( "HUD_PRINTTALK", (double)HUD_PRINTTALK );
		r.RegisterConstant( "HUD_PRINTCENTER", (double)HUD_PRINTCENTER );

		r.SetCost( 30 );

		r.Def( "void print(print_type, string text)", ( s, a, t ) =>
		{
			var ply = Owner( s );
			if ( ply == null ) return null;
			if ( PrintType( a[0] ) is not { } type ) return null;
			if ( !CheckDelay( s, ply ) ) return null;
			ply.PrintMessage( type, Left( (string)a[1]!, 249 ) );
			return null;
		} );

		r.Def( "number entity:printDriver(print_type, string text)", ( s, a, t ) =>
		{
			var e = ColorLib.Ent( a[0] );
			if ( !CheckVehicle( s, e ) ) return 0.0;
			if ( PrintType( a[1] ) is not { } type ) return s.Throw<object?>( "Invalid print type " + Lua.Num( (double)a[1]! ), null );
			var text = (string)a[2]!;
			if ( text.Contains( '"' ) ) return 0.0;
			var driver = Driver( e! );
			if ( driver == null || !CheckDelay( s, driver ) ) return 0.0;
			driver.PrintMessage( type, Left( text, 249 ) );
			return 1.0;
		} );

		r.SetCost( 150 );

		r.Def( "void printTable(array arr)", ( s, a, t ) =>
		{
			var ply = Owner( s );
			if ( ply == null || !CheckDelay( s, ply ) ) return null;
			foreach ( var line in PrintTableToString( a[0]! ).Split( '\n' ) ) ply.ChatPrint( line );
			return null;
		} );

		r.SetCost( 150 );

		r.Def( "void printColor(...args)", ( s, a, t ) => { PrintColorVarArg( s, s.Player as IGamePlayer, false, t, a ); return null; } );
		r.Def( "void printColor(array arr)", ( s, a, t ) => { PrintColorArray( s, s.Player as IGamePlayer, false, (List<object?>)a[0]! ); return null; } );
		r.Def( "void printColorC(...args)", ( s, a, t ) => { PrintColorVarArg( s, s.Player as IGamePlayer, true, t, a ); return null; } );
		r.Def( "void printColorC(array arr)", ( s, a, t ) => { PrintColorArray( s, s.Player as IGamePlayer, true, (List<object?>)a[0]! ); return null; } );

		r.Def( "void entity:printColorDriver(...args)", ( s, a, t ) =>
		{
			var e = ColorLib.Ent( a[0] );
			if ( !CheckVehicle( s, e ) ) return null;
			var driver = Driver( e! );
			if ( driver == null || !CheckDelay( s, driver ) ) return null;
			// extpp: args = { unpack(args, 2) }, typeids = { unpack(typeids, 1) } (the method's typeids exclude `this`)
			var args = new object?[a.Length - 1];
			Array.Copy( a, 1, args, 0, args.Length );
			PrintColorVarArg( s, driver, false, t, args );
			return null;
		} );

		r.Def( "void entity:printColorDriver(array arr)", ( s, a, t ) =>
		{
			var e = ColorLib.Ent( a[0] );
			if ( !CheckVehicle( s, e ) ) return null;
			var driver = Driver( e! );
			if ( driver == null || !CheckDelay( s, driver ) ) return null;
			PrintColorArray( s, driver, false, (List<object?>)a[1]! );
			return null;
		} );

		r.RegisterCallback( "destruct", s =>
		{
			if ( s.Entity != null ) ClipboardCooldowns( s ).Remove( s.Entity );
			return null;
		} );

		r.SetCost( 100 );

		r.Def( "void setClipboardText(string text)", ( s, a, t ) =>
		{
			var ply = Player( s, 502 );
			var text = (string)a[0]!;
			if ( ply.GetInfoNum( "wire_expression2_clipboard_allow", 0 ) == 0 )
				return s.Throw<object?>( "setClipboardText is not enabled. You need to change the convar \"wire_expression2_clipboard_allow\" to enable it", null );
			if ( text.Length > ClipboardCharacterLimit )
				return s.Throw<object?>( "setClipboardText exceeding string limit of " + ClipboardCharacterLimit + " characters", null );
			var cooldowns = ClipboardCooldowns( s );
			var now = CurTime( s );
			object key = (object?)s.Entity ?? s;
			if ( cooldowns.TryGetValue( key, out var cooldown ) && now < cooldown )
				return s.Throw<object?>( "You must wait " + ClipboardCooldownSeconds + " second(s) before calling setClipboardText again.", null );
			cooldowns[key] = now + ClipboardCooldownSeconds;
			ply.E2SetClipboardText( text );
			return null;
		} );

		r.SetCost( 100 );

		r.Def( "void printCaption(string text, number duration, number fromPlayer)", ( s, a, t ) =>
		{
			// net.WriteBool(fromPlayer): any number is truthy
			SendCaption( s, (string)a[0]!, (double)a[1]!, true );
			return null;
		} );

		r.Def( "void printCaption(string text, number duration)", ( s, a, t ) =>
		{
			SendCaption( s, (string)a[0]!, (double)a[1]!, false );
			return null;
		} );
	}

	/// <summary>valid_print_types[print_type]</summary>
	static int? PrintType( object? v ) => v is double d && d is >= 1 and <= 4 && d == Math.Floor( d ) ? (int)d : null;

	static Dictionary<object, double> ClipboardCooldowns( E2Context s )
	{
		var world = s.Entity?.World;
		if ( world == null ) return new();
		if ( !world.Globals.TryGetValue( "clipboardCooldown", out var d ) ) world.Globals["clipboardCooldown"] = d = new Dictionary<object, double>( ReferenceEqualityComparer.Instance );
		return (Dictionary<object, double>)d;
	}

	static void SendCaption( E2Context s, string text, double duration, bool fromPlayer )
	{
		if ( duration < 0 ) return;
		var ply = Player( s, 533 );
		if ( !CheckDelay( s, ply ) ) return;
		var maxLen = Lua.Min( PrintMaxLength, ply.GetInfoNum( "wire_expression2_print_max_length", DefaultMaxLength( s ) ) );
		text = Lua.Sub( text, 1, Len( maxLen ) );
		duration = Lua.Min( duration, MAX_CAPTION_DURATION );
		s.Prf += text.Length / 8.0;
		ply.E2Caption( text, duration, fromPlayer );
	}

	// ---- printColor ----

	/// <summary>The state of one printColor message (the file-local bytes / max_len).</summary>
	sealed class ColorWriter
	{
		public double Bytes, MaxLen;
		public readonly List<object?> Parts = new();

		public void Number( double n ) { Bytes += 8; Parts.Add( n ); }

		public void String( string text )
		{
			var len = Bytes + text.Length;
			Parts.Add( len >= MaxLen ? Lua.Sub( text, 1, Len( MaxLen - Bytes ) ) : text );
			Bytes = len + 1;
		}

		public void Entity( object? e ) { Bytes += 2; Parts.Add( ColorLib.Ent( e ) is { IsValid: true } x ? x : null ); }

		/// <summary>net.WriteUInt(x, 8) for each of r, g, b: the integer part, its low 8 bits.</summary>
		public void Color( double r, double g, double b ) { Bytes += 24; Parts.Add( new WireColor( U8( r ), U8( g ), U8( b ), 255 ) ); }

		static double U8( double x ) => double.IsNaN( x ) || double.IsInfinity( x ) ? 0 : (double)(unchecked((ulong)(long)Math.Truncate( x )) & 0xFF);
	}

	/// <summary>max_len for one message: min(convar, the owner's wire_expression2_print_max_length), plus a third, at most 65532.</summary>
	static double ColorMaxLen( E2Context s )
	{
		var maxLen = Lua.Min( PrintMaxLength, Player( s, 391 ).GetInfoNum( "wire_expression2_print_max_length", DefaultMaxLength( s ) ) );
		return Lua.Min( maxLen + Math.Floor( maxLen / 3 ), 65532 );
	}

	static void PrintColorVarArg( E2Context s, IGamePlayer? ply, bool console, string[] typeids, object?[] args )
	{
		if ( ply == null || !ply.IsValid ) return;
		if ( !CheckDelay( s, ply ) ) return;
		var w = new ColorWriter { MaxLen = ColorMaxLen( s ) };
		for ( int i = 0; i < typeids.Length; i++ )
		{
			var v = args[i];
			switch ( typeids[i] )
			{
				case "n": w.Number( (double)v! ); break;
				case "s": w.String( (string)v! ); break;
				case "v": { var x = (Vec3)v!; w.Color( x.X, x.Y, x.Z ); break; }
				case "e": w.Entity( v ); break;
				case "xv4": { var x = (double[])v!; w.Color( x[0], x[1], x[2] ); break; }
				default: w.String( Repr( s, v, typeids[i] ) ?? throw new E2InternalException( File + "325: attempt to get length of local 'text' (a nil value)" ) ); break;
			}
			if ( w.Bytes >= w.MaxLen ) break;
		}
		ply.E2PrintColor( s.Player as IGamePlayer, console, w.Parts );
		s.Prf += w.Bytes / 8;
	}

	static void PrintColorArray( E2Context s, IGamePlayer? ply, bool console, List<object?> arr )
	{
		if ( ply == null || !ply.IsValid ) return;
		if ( !CheckDelay( s, ply ) ) return;
		var w = new ColorWriter { MaxLen = ColorMaxLen( s ) };
		foreach ( var v in arr )
		{
			if ( v == null ) break; // ipairs
			switch ( v )
			{
				case double n: w.Number( n ); break;
				case string str: w.String( str ); break;
				case Vec3 x: w.Color( x.X, x.Y, x.Z ); break;
				case WireEntityRef: w.Entity( v ); break;
				default:
					if ( LuaTable( v ) is { } entries ) TableColor( w, entries );
					else w.String( G.Tostr( v ) );
					break;
			}
			if ( w.Bytes >= w.MaxLen ) break;
		}
		ply.E2PrintColor( s.Player as IGamePlayer, console, w.Parts );
		s.Prf += w.Bytes / 8;
	}

	/// <summary>The TYPE_TABLE writer: only tables of numbers at keys 1..4 are written, as a colour from t[1..3].</summary>
	static void TableColor( ColorWriter w, List<(object Key, object? Value)> entries )
	{
		foreach ( var (k, v) in entries )
		{
			if ( k is not double i || v is not double ) return;
			if ( i < 1 || i > 4 ) return;
		}
		double? At( double i ) { foreach ( var (k, v) in entries ) if ( k is double d && d == i ) return (double)v!; return null; }
		var c = new double[3];
		for ( int i = 0; i < 3; i++ )
			c[i] = At( i + 1 ) ?? throw new E2InternalException( File + (366 + i) + ": bad argument #1 to 'WriteUInt' (number expected, got nil)" );
		w.Color( c[0], c[1], c[2] );
	}

	// ---- printTable ----

	/// <summary>
	/// The Lua table behind an E2 value (pairs order not modelled), or null when the value is not a table:
	/// arrays and the numeric types are sequences, an E2 table is { n, ntypes, s, stypes, size }.
	/// </summary>
	static List<(object Key, object? Value)>? LuaTable( object? v )
	{
		var r = new List<(object, object?)>();
		switch ( v )
		{
			case List<object?> list:
				for ( int i = 0; i < list.Count; i++ ) if ( list[i] != null ) r.Add( ((double)(i + 1), list[i]) );
				return r;
			case double[] arr:
				for ( int i = 0; i < arr.Length; i++ ) r.Add( ((double)(i + 1), arr[i]) );
				return r;
			case E2Table t:
				r.Add( ("n", t.N ) );
				r.Add( ("ntypes", t.NTypes ) );
				r.Add( ("s", t.S ) );
				r.Add( ("stypes", t.STypes ) );
				r.Add( ("size", (double)t.Size ) );
				return r;
			case GTable g:
				foreach ( var (k, x) in g.Values ) r.Add( (k, x) );
				return r;
			case Dictionary<double, object> d: foreach ( var (k, x) in d ) r.Add( (k, x) ); return r;
			case Dictionary<double, string> d: foreach ( var (k, x) in d ) r.Add( (k, x) ); return r;
			case Dictionary<string, object> d: foreach ( var (k, x) in d ) r.Add( (k, x) ); return r;
			case Dictionary<string, string> d: foreach ( var (k, x) in d ) r.Add( (k, x) ); return r;
			case E2Lambda f:
				r.Add( ("arg_sig", f.ArgSig) );
				if ( f.Ret != null ) r.Add( ("ret", f.Ret) );
				r.Add( ("fn", f.Fn) );
				return r;
			default:
				return null;
		}
	}

	static string KeyString( object k ) => k is double d ? Lua.Num( d ) : (string)k;

	/// <summary>PrintTableToString: GMod's PrintTable (util.lua at ced7ae2) into a string.</summary>
	public static string PrintTableToString( object t )
	{
		var sb = new StringBuilder();
		PrintTable( sb, t, 0, new HashSet<object>( ReferenceEqualityComparer.Instance ) );
		return sb.ToString();
	}

	static void PrintTable( StringBuilder sb, object t, int indent, HashSet<object> done )
	{
		var entries = LuaTable( t )!;
		entries.Sort( ( a, b ) =>
		{
			if ( a.Key is double x && b.Key is double y ) return x < y ? -1 : x > y ? 1 : 0;
			return string.CompareOrdinal( KeyString( a.Key ), KeyString( b.Key ) );
		} );
		foreach ( var (key, value) in entries )
		{
			sb.Append( '\t', indent );
			if ( value != null && LuaTable( value ) != null && !done.Contains( value ) )
			{
				done.Add( value );
				sb.Append( KeyString( key ) ).Append( ":\n" );
				PrintTable( sb, value, indent + 2, done );
				done.Remove( value );
			}
			else
			{
				sb.Append( KeyString( key ) ).Append( "\t=\t" );
				sb.Append( G.Tostr( value ) ).Append( '\n' );
			}
		}
	}
}
