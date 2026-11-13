using System;
using System.Collections.Generic;
using System.Text;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/http.lua: one GET request at a time per player, answered through <see cref="IGameWorld.HttpFetch"/>. The
/// answer re-runs the chip when it called runOnHTTP, otherwise fires httpLoaded / httpErrored.
/// </summary>
public static class HttpLib
{
	/// <summary>wire_expression2_http_delay.</summary>
	public static double Delay = 3;
	/// <summary>wire_expression2_http_timeout.</summary>
	public static double Timeout = 15;

	sealed class Request
	{
		public bool InProgress;
		public double TStart, TEnd;
		public string Url = "";
		public string Data = "";
		public double Success;
	}

	sealed class Store
	{
		public readonly Dictionary<int, Request> Requests = new();
		public readonly HashSet<WireNode> RunOn = new();
	}

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "http", out var st ) ) w.Globals["http"] = st = new Store();
		return (Store)st;
	}

	static int Key( IGamePlayer? ply ) => ply?.EntIndex ?? -1;

	static bool CanRequest( E2Context s )
	{
		var w = World( s );
		if ( !StoreOf( w ).Requests.TryGetValue( Key( Player( s ) ), out var p ) ) return true;
		return (p.InProgress && w.CurTime - p.TStart >= Timeout)
			|| (!p.InProgress && w.CurTime - p.TEnd >= Delay);
	}

	static Request? Mine( E2Context s ) => StoreOf( World( s ) ).Requests.TryGetValue( Key( Player( s ) ), out var p ) ? p : null;

	static string Hex( int b ) => b.ToString( "X" ).PadLeft( 2, '0' );

	public static string UrlEncode( string data )
	{
		var sb = new StringBuilder();
		foreach ( var ch in data )
		{
			if ( ch < 128 && (char.IsAsciiLetterOrDigit( ch ) || ch == '_' || ch == '~' || ch == '.' || ch == '-') ) sb.Append( ch );
			else if ( ch == ' ' ) sb.Append( '+' );
			else foreach ( var b in Encoding.UTF8.GetBytes( ch.ToString() ) ) sb.Append( '%' ).Append( Hex( b ) );
		}
		return sb.ToString();
	}

	public static string UrlDecode( string data )
	{
		data = data.Replace( '+', ' ' );
		var bytes = new List<byte>();
		for ( int i = 0; i < data.Length; i++ )
		{
			if ( data[i] == '%' && i + 2 < data.Length && Uri.IsHexDigit( data[i + 1] ) && Uri.IsHexDigit( data[i + 2] ) )
			{
				bytes.Add( Convert.ToByte( data.Substring( i + 1, 2 ), 16 ) );
				i += 2;
			}
			else bytes.AddRange( Encoding.UTF8.GetBytes( data[i].ToString() ) );
		}
		return Encoding.UTF8.GetString( bytes.ToArray() );
	}

	static void Answer( E2Context s, Request req, bool ok, string eventName, object?[] args )
	{
		var ent = s.Entity;
		if ( ent == null || !ent.IsValid ) return;
		if ( StoreOf( ent.World ).RunOn.Contains( ent ) && ent is E2Chip chip )
		{
			s.Data["httpClk"] = req;
			chip.Execute();
			s.Data.Remove( "httpClk" );
		}
		else if ( ent is E2Chip c2 ) c2.ExecuteEvent( eventName, args );
	}

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "http", false );

		r.SetCost( 20 );
		r.Def( "void httpRequest( string url )", ( s, a, t ) =>
		{
			var ply = Player( s );
			string url = (string)a[0]!;
			if ( !CanRequest( s ) || url == "" ) return s.Throw<object?>( "httpRequest cooldown!", null );

			var w = World( s );
			var store = StoreOf( w );
			var req = new Request { InProgress = true, TStart = w.CurTime, TEnd = 0, Url = url };
			store.Requests[Key( ply )] = req;

			bool Live() => Valid( ply ) && ply!.IsPlayer() && store.Requests.TryGetValue( Key( ply ), out var cur ) && cur != null;
			Game( s ).HttpFetch( url, ( contents, size ) =>
			{
				if ( !Live() ) return;
				var preq = store.Requests[Key( ply )];
				preq.TEnd = w.CurTime;
				preq.InProgress = false;
				preq.Data = contents ?? "";
				preq.Success = 1;
				Answer( s, preq, true, "httpLoaded", new object?[] { contents ?? "", size, preq.Url } );
			}, err =>
			{
				if ( !Live() ) return;
				var preq = store.Requests[Key( ply )];
				preq.TEnd = w.CurTime;
				preq.InProgress = false;
				preq.Data = "";
				preq.Success = 0;
				Answer( s, preq, false, "httpErrored", new object?[] { err, preq.Url } );
			} );
			return null;
		} );

		r.SetCost( 5 );
		r.Def( "number httpCanRequest()", ( s, a, t ) => CanRequest( s ) ? 1.0 : 0.0 );
		r.Def( "number httpClk()", ( s, a, t ) => s.Data.ContainsKey( "httpClk" ) ? 1.0 : 0.0 );
		r.Def( "string httpData()", ( s, a, t ) => Mine( s )?.Data ?? "" );
		r.Def( "number httpSuccess()", ( s, a, t ) => Mine( s )?.Success ?? 0.0 );
		r.Def( "string httpRequestUrl()", ( s, a, t ) => Mine( s )?.Url ?? "" );
		r.Def( "string httpUrlEncode(string data)", ( s, a, t ) => UrlEncode( (string)a[0]! ) );
		r.Def( "string httpUrlDecode(string data)", ( s, a, t ) => UrlDecode( (string)a[0]! ) );
		r.Def( "void runOnHTTP( number rohttp )", ( s, a, t ) =>
		{
			var set = StoreOf( s.Entity!.World ).RunOn;
			if ( (double)a[0]! != 0 ) set.Add( s.Entity ); else set.Remove( s.Entity );
			return null;
		} );

		r.RegisterCallback( "destruct", s => { if ( s.Entity != null ) StoreOf( s.Entity.World ).RunOn.Remove( s.Entity ); return null; } );

		r.RegisterEvent( "httpErrored", new[] { ("Error", "s"), ("Url", "s") } );
		r.RegisterEvent( "httpLoaded", new[] { ("Body", "s"), ("Size", "n"), ("Url", "s") } );
	}
}
