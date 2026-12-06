using System;
using System.Collections.Generic;
using Wire.Egp;
using Wire.Entities;

namespace Wire.E2.Lib;

/// <summary>core/egpfunctions.lua: the egp* functions that draw on and read from a wirelinked EGP screen.</summary>
public static class EgpLib
{
	// ---- helpers shared with EgpObjectLib ----
	internal static EgpChipData Cd( E2Context s )
	{
		if ( !s.Data.TryGetValue( "EGP", out var o ) || o is not EgpChipData d ) s.Data["EGP"] = d = new EgpChipData();
		return d;
	}

	/// <summary>Update(self, this): marks the screen for a queue send after the execution.</summary>
	internal static void Upd( E2Context s, EgpScreen e )
	{
		var l = Cd( s ).UpdatesNeeded;
		if ( !l.Contains( e ) ) l.Add( e );
	}

	internal static EgpScreen? W( object? o ) => o as EgpScreen;
	internal static bool Ok( E2Context s, object? w ) => EgpOps.IsAllowed( s, w as EgpScreen );

	internal static void Send( E2Context s, EgpScreen e, EgpObject o )
	{
		EgpOps.DoAction( e, s, "SendObject", o );
		Upd( s, e );
	}

	internal static Dictionary<string, object?> D( params (string, object?)[] kv )
	{
		var d = new Dictionary<string, object?>();
		foreach ( var (k, v) in kv ) d[k] = v;
		return d;
	}

	static double N( object? v ) => (double)v!;
	static double[] V2( object? v ) => (double[])v!;

	internal static EgpObject Make( E2Context s, object? w, string cls, Dictionary<string, object?> settings )
	{
		var e = W( w );
		if ( e == null || !EgpOps.ValidEgp( e ) ) return EgpObject.Null;
		var (ok, obj) = EgpOps.Create( e, EgpClass.Get( cls )!, settings );
		if ( ok && obj != null ) Send( s, e, obj );
		return obj ?? EgpObject.Null;
	}

	/// <summary>Edits an object and sends it when something changed.</summary>
	static void Edit( E2Context s, EgpScreen e, EgpObject v, Dictionary<string, object?> d )
	{
		if ( v.EditObject( d ) ) Send( s, e, v );
	}

	/// <summary>The index-based setters: IsAllowed, hasObject, then EditObject.</summary>
	static object? EditAt( E2Context s, object?[] a, Func<Dictionary<string, object?>> d )
	{
		if ( !Ok( s, a[0] ) ) return null;
		var e = W( a[0] )!;
		var (ok, _, v) = EgpOps.HasObject( e, a[1] );
		if ( ok ) Edit( s, e, v!, d() );
		return null;
	}

	static string Text( string text ) => text.Length > EgpState.TextLimit ? text.Substring( 0, EgpState.TextLimit ) : text;

	internal static EgpVertex? ArrayVertex( object? v )
	{
		if ( v is not double[] d ) return null;
		if ( d.Length == 2 ) return new EgpVertex( d[0], d[1] );
		if ( d.Length == 4 ) return new EgpVertex( d[0], d[1], d[2], d[3] );
		return null;
	}

	/// <summary>The vertex list of a poly array: vector2 and vector4 entries, cut at the vertex limit.</summary>
	internal static List<EgpVertex> VertsFromArray( List<object?> arr )
	{
		var r = new List<EgpVertex>();
		foreach ( var v in arr )
		{
			var vx = ArrayVertex( v );
			if ( vx == null ) continue;
			if ( r.Count > EgpState.MaxVertices ) break;
			r.Add( vx );
		}
		return r;
	}

	/// <summary>The vertex list of the vararg form: <paramref name="first"/> is the position of the first variadic value in <paramref name="a"/> (its type is t[first - 1]).</summary>
	internal static List<EgpVertex> VertsFromArgs( object?[] a, string[] t, int first )
	{
		var r = new List<EgpVertex>();
		for ( int k = first; k < a.Length; k++ )
		{
			var ty = t[k - 1];
			if ( ty != "xv2" && ty != "xv4" ) continue;
			if ( r.Count > EgpState.MaxVertices ) break;
			var v = (double[])a[k]!;
			r.Add( ty == "xv4" ? new EgpVertex( v[0], v[1], v[2], v[3] ) : new EgpVertex( v[0], v[1] ) );
		}
		return r;
	}

	static List<object?> Pairs( List<EgpVertex> vs )
	{
		var r = new List<object?>();
		foreach ( var v in vs ) r.Add( new[] { v.X, v.Y } );
		return r;
	}

	internal static List<object?> VertexArray( EgpObject v )
	{
		if ( v.F.TryGetValue( "vertices", out var o ) && o is List<EgpVertex> l ) return Pairs( l );
		var r = new List<object?>();
		if ( v.Num( "x" ) is { } x && v.Num( "y" ) is { } y && v.Num( "x2" ) is { } x2 && v.Num( "y2" ) is { } y2 )
		{
			if ( v.Num( "x3" ) is { } x3 && v.Num( "y3" ) is { } y3 ) return new() { new[] { x, y }, new[] { x2, y2 }, new[] { x3, y3 } };
			return new() { new[] { x, y }, new[] { x2, y2 } };
		}
		return r;
	}

	internal static List<object?> GlobalVertexArray( E2Context s, EgpScreen e, EgpObject o, List<object?> otherwise )
	{
		if ( !o.Class!.HasVertices ) return otherwise;
		var g = EgpOps.GetGlobalVertices( e, o );
		if ( g == null ) return otherwise;
		var r = new List<object?>();
		foreach ( var v in g.Value.Vertices ) { r.Add( new[] { v.X, v.Y } ); s.Prf += 0.1; }
		return r;
	}

	static string MaterialName( object? m ) => m switch { string str => str, null => "", WireEntityRef r => "Entity [" + (r.Target?.EntIndex ?? -1) + "][" + (r.Target?.ClassName ?? "NULL") + "]", _ => Lua.ToStr( m ) };

	internal static double[] ScalePoint( EgpScreen e, double x, double y )
	{
		double xMin = e.XScale[0], xMax = e.XScale[1], yMin = e.YScale[0], yMax = e.YScale[1];
		return new[] { ((x - xMin) * 512) / (xMax - xMin) - xMax, ((y - yMin) * 512) / (yMax - yMin) - yMax };
	}

	static double[] ScaleCursor( EgpScreen e, double x, double y )
	{
		if ( e.Scaling )
		{
			double xMin = e.XScale[0], xMax = e.XScale[1], yMin = e.YScale[0], yMax = e.YScale[1];
			x = (x * (xMax - xMin)) / 512 + xMin;
			y = (y * (yMax - yMin)) / 512 + yMin;
		}
		return new[] { x, y };
	}

	static double[] CursorFailure( EgpScreen e ) => e.Scaling ? new[] { e.XScale[0] - 1, e.YScale[0] - 1 } : new[] { -1.0, -1.0 };

	/// <summary>EGP:EGPCursor(this, ply): where the player's aim ray meets the screen, in screen units.</summary>
	internal static double[] Cursor( EgpScreen? e, IGamePlayer? ply )
	{
		if ( !EgpOps.ValidEgp( e ) ) return new[] { -1.0, -1.0 };
		if ( ply == null || !ply.IsValid || !ply.IsPlayer() ) return CursorFailure( e! );
		var ge = e!.GameEntity;
		if ( ge == null ) return CursorFailure( e );

		Vec3 normal, pos;
		Ang ang = new( 0, 0, 0 );
		WireMonitor? monitor = null;
		if ( e is WireEgpEmitter )
		{
			normal = ge.GetRight();
			pos = ge.LocalToWorld( new Vec3( -64, 0, 135 ) );
		}
		else
		{
			monitor = WireMonitors.Get( ge.GetModel() );
			if ( monitor == null ) return new[] { -1.0, -1.0 };
			ang = ge.LocalToWorldAngles( monitor.Rot );
			pos = ge.LocalToWorld( monitor.Offset );
			normal = SourceMath.AngleVectors( ang ).Up;
		}

		var start = ply.GetShootPos();
		var dir = ply.GetAimVector();
		var aa = SourceMath.Dot( normal, dir );
		if ( aa == 0 || aa > 0 ) return CursorFailure( e );
		var b = SourceMath.Dot( normal, SourceMath.Sub( pos, start ) ) / aa;
		if ( b >= 0 )
		{
			var hit = SourceMath.Add( start, SourceMath.Mul( dir, b ) );
			if ( monitor == null )
			{
				var hp = SourceMath.Sub( ge.WorldToLocal( hit ), new Vec3( -64, 0, 135 ) );
				return ScaleCursor( e, hp.X * (512.0 / 128), hp.Z * -(512.0 / 128) );
			}
			var (lp, _) = SourceMath.WorldToLocal( hit, new Ang( 0, 0, 0 ), pos, ang );
			var x = (0.5 + lp.X / (monitor.RS * 1024 / monitor.RatioX)) * 512;
			var y = (0.5 - lp.Y / (monitor.RS * 1024)) * 512;
			if ( x < 0 || x > 512 || y < 0 || y > 512 ) return CursorFailure( e );
			return ScaleCursor( e, x, y );
		}
		return CursorFailure( e );
	}

	static object? Throw( E2Context s, string msg ) => s.Throw<object?>( msg, null );

	static bool FontOk( string font, E2Context s, out object? err )
	{
		err = null;
		if ( font.Length > 30 ) { err = Throw( s, "Font string is too long!" ); return false; }
		return true;
	}

	static readonly string[] Texfilter = { "NONE", "POINT", "LINEAR", "ANISOTROPIC" };

	static Dictionary<object, double> Antispam( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "egp_antispam", out var o ) || o is not Dictionary<object, double> d )
			w.Globals["egp_antispam"] = d = new Dictionary<object, double>( ReferenceEqualityComparer.Instance );
		return d;
	}

	static object? HudConnect( E2Context s, EgpScreen e, Func<EgpScreen, bool> state )
	{
		var w = EntityLib.World( s );
		var spam = Antispam( w );
		var ply = s.Player!;
		if ( spam.TryGetValue( ply, out var until ) && until > w.CurTime ) return null;
		spam[ply] = w.CurTime + 0.1;
		w.Timers.Simple( 0, () => { if ( ply is IGamePlayer p ) e.Connect( p, state( e ) ); } );
		return null;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterCallback( "construct", s => { s.Data["EGP"] = new EgpChipData(); return null; } );
		r.RegisterCallback( "postexecute", s =>
		{
			var cd = Cd( s );
			if ( cd.UpdatesNeeded.Count == 0 ) return null;
			var st = EgpState.Of( EntityLib.World( s ) );
			foreach ( var k in new List<EgpScreen>( cd.UpdatesNeeded ) )
				if ( k.IsValid && s.Player != null ) st.SendQueueItem( s.Player );
			cd.UpdatesNeeded.Clear();
			return null;
		} );

		for ( int i = 0; i < Texfilter.Length; i++ ) r.RegisterConstant( "TEXFILTER_" + Texfilter[i], (double)i );
		r.RegisterEvent( "egpHudConnect", new[] { ("Screen", "xwl"), ("Player", "e"), ("Connected", "n") } );

		r.SetCost( 15 );

		// ---- frames ----
		E2Fn save( Func<object?[], string> key ) => ( s, a, t ) =>
		{
			var e = W( a[0] );
			if ( !EgpOps.ValidEgp( e ) ) return Throw( s, "Invalid wirelink!" );
			var idx = key( a );
			if ( idx == "" ) return Throw( s, "Invalid index!" );
			var st = EgpState.Of( e!.World );
			var (ok, frame) = EgpOps.LoadFrame( st, s.Player!, idx );
			if ( ok && !EgpOps.IsDifferent( e.RenderTable, frame! ) ) return null;
			EgpOps.DoAction( e, s, "SaveFrame", idx );
			Upd( s, e );
			return null;
		};
		r.Def( "void wirelink:egpSaveFrame( string index )", save( a => (string)a[1]! ) );
		r.Def( "void wirelink:egpSaveFrame( index )", save( a => Lua.Num( N( a[1] ) ) ) );

		E2Fn load( Func<object?[], string> key ) => ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var idx = key( a );
			if ( idx == "" ) return null;
			var st = EgpState.Of( e.World );
			var (ok, frame) = EgpOps.LoadFrame( st, s.Player!, idx );
			if ( ok && EgpOps.IsDifferent( e.RenderTable, frame! ) )
			{
				EgpOps.DoAction( e, s, "LoadFrame", idx );
				Upd( s, e );
			}
			return null;
		};
		r.Def( "void wirelink:egpLoadFrame( string index )", load( a => (string)a[1]! ) );
		r.Def( "void wirelink:egpLoadFrame( number index )", load( a => Lua.Num( N( a[1] ) ) ) );

		// ---- order ----
		r.Def( "void wirelink:egpOrder(number index, number order)", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var (ok, k, v) = EgpOps.HasObject( e, a[1] );
			if ( ok && EgpOps.SetOrder( e, k, N( a[2] ) ) ) Send( s, e, v! );
			return null;
		} );
		r.Def( "number wirelink:egpOrder( number index )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return -1.0;
			var (ok, k, _) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok ? (double)k : -1.0;
		} );
		r.Def( "void wirelink:egpOrderAbove(number index, number abovethis)", ( s, a, t ) => Reorder( s, a, 1 ) );
		r.Def( "void wirelink:egpOrderBelow( number index, number belowthis )", ( s, a, t ) => Reorder( s, a, -1 ) );

		// ---- shapes ----
		object? shape( E2Context s, object?[] a, string cls, params (string, Func<object?[], object?>)[] f )
		{
			if ( !Ok( s, a[0] ) ) return EgpObject.Null;
			var d = D( ("index", a[1]) );
			foreach ( var (k, fn) in f ) d[k] = fn( a );
			return Make( s, a[0], cls, d );
		}
		Func<object?[], object?> X( int i, int c ) => a => V2( a[i] )[c];
		(string, Func<object?[], object?>)[] posSize( int p, int z ) => new (string, Func<object?[], object?>)[] { ("w", X( z, 0 )), ("h", X( z, 1 )), ("x", X( p, 0 )), ("y", X( p, 1 )) };

		r.Def( "egpobject wirelink:egpBox( number index, vector2 pos, vector2 size )", ( s, a, t ) => shape( s, a, "Box", posSize( 2, 3 ) ) );
		r.Def( "egpobject wirelink:egpBoxOutline( number index, vector2 pos, vector2 size )", ( s, a, t ) => shape( s, a, "BoxOutline", posSize( 2, 3 ) ) );
		r.Def( "egpobject wirelink:egpRoundedBox( number index, vector2 pos, vector2 size )", ( s, a, t ) => shape( s, a, "RoundedBox", posSize( 2, 3 ) ) );
		r.Def( "void wirelink:egpRadius( number index, number radius )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return EgpObject.Null;
			EditAt( s, a, () => D( ("radius", a[2]) ) );
			return null;
		} );
		r.Def( "egpobject wirelink:egpRoundedBoxOutline( number index, vector2 pos, vector2 size )", ( s, a, t ) => shape( s, a, "RoundedBoxOutline", posSize( 2, 3 ) ) );

		r.Def( "egpobject wirelink:egpText( number index, string text, vector2 pos )", ( s, a, t ) =>
			shape( s, a, "Text", ("text", x => Text( (string)x[2]! )), ("x", X( 3, 0 )), ("y", X( 3, 1 )) ) );
		r.Def( "egpobject wirelink:egpTextLayout( number index, string text, vector2 pos, vector2 size )", ( s, a, t ) =>
			shape( s, a, "TextLayout", ("text", x => Text( (string)x[2]! )), ("x", X( 3, 0 )), ("y", X( 3, 1 )), ("w", X( 4, 0 )), ("h", X( 4, 1 )) ) );

		r.SetCost( 10 );

		r.Def( "void wirelink:egpSetText( number index, string text )", ( s, a, t ) => EditAt( s, a, () => D( ("text", Text( (string)a[2]! )) ) ) );
		r.Def( "void wirelink:egpAlign( number index, number halign )", ( s, a, t ) => EditAt( s, a, () => D( ("halign", Math.Clamp( N( a[2] ), 0, 2 )) ) ) );
		r.Def( "void wirelink:egpAlign( number index, number halign, number valign )", ( s, a, t ) =>
			EditAt( s, a, () => D( ("valign", Math.Clamp( N( a[3] ), 0, 2 )), ("halign", Math.Clamp( N( a[2] ), 0, 2 )) ) ) );
		r.Def( "void wirelink:egpFiltering( number index, number filtering )", ( s, a, t ) => EditAt( s, a, () => D( ("filtering", Math.Clamp( N( a[2] ), 0, 3 )) ) ) );
		r.Def( "void wirelink:egpGlobalFiltering( number filtering )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			if ( e is WireEgp ) EgpOps.DoAction( e, s, "EditFiltering", Math.Clamp( N( a[1] ), 0, 3 ) );
			return null;
		} );
		r.Def( "void wirelink:egpFont( number index, string font )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			if ( !FontOk( (string)a[2]!, s, out var err ) ) return err;
			return EditAt( s, a, () => D( ("font", a[2]) ) );
		} );
		r.Def( "void wirelink:egpFont( number index, string font, number size )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			if ( !FontOk( (string)a[2]!, s, out var err ) ) return err;
			return EditAt( s, a, () => D( ("font", a[2]), ("size", a[3]) ) );
		} );

		// ---- polys ----
		r.SetCost( 20 );

		object? poly( E2Context s, object?[] a, string cls, int min, List<EgpVertex> vs, int count )
		{
			if ( !Ok( s, a[0] ) ) return EgpObject.Null;
			if ( !EgpOps.ValidEgp( W( a[0] ) ) ) return s.Throw<object?>( "Invalid wirelink!", EgpObject.Null );
			if ( count < min ) return EgpObject.Null;
			return Make( s, a[0], cls, D( ("index", a[1]), ("vertices", vs) ) );
		}
		E2Fn varargs( string c, int m ) => ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return EgpObject.Null;
			if ( !EgpOps.ValidEgp( W( a[0] ) ) ) return s.Throw<object?>( "Invalid wirelink!", EgpObject.Null );
			return poly( s, a, c, m, VertsFromArgs( a, t, 2 ), a.Length - 2 );
		};
		E2Fn arrayForm( string c, int m ) => ( s, a, t ) =>
		{
			var arr = (List<object?>)a[2]!;
			return poly( s, a, c, m, VertsFromArray( arr ), arr.Count );
		};
		r.Def( "egpobject wirelink:egpPoly( number index, ...args )", varargs( "Poly", 3 ) );
		r.Def( "egpobject wirelink:egpPoly( number index, array args )", arrayForm( "Poly", 3 ) );
		r.Def( "egpobject wirelink:egpPolyOutline( number index, ...args )", varargs( "PolyOutline", 3 ) );
		r.Def( "egpobject wirelink:egpPolyOutline( number index, array args )", arrayForm( "PolyOutline", 3 ) );
		r.Def( "void wirelink:egpAddVertices( number index, array args )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			if ( !EgpOps.ValidEgp( e ) ) return Throw( s, "Invalid wirelink!" );
			var arr = (List<object?>)a[2]!;
			if ( arr.Count < 3 ) return null;
			var (ok, _, v) = EgpOps.HasObject( e, a[1] );
			if ( !ok ) return null;
			var vs = VertsFromArray( arr );
			if ( v!.EditObject( D( ("vertices", vs) ) ) )
			{
				EgpState.Of( e.World ).InsertQueue( e, s.Player!, "SetVertex", v.Index, true );
				Upd( s, e );
			}
			return null;
		} );

		r.Def( "egpobject wirelink:egpLineStrip( number index, ...args )", varargs( "LineStrip", 2 ) );
		r.Def( "egpobject wirelink:egpLineStrip( number index, array args )", arrayForm( "LineStrip", 2 ) );

		r.SetCost( 15 );

		r.Def( "egpobject wirelink:egpLine( number index, vector2 pos1, vector2 pos2 )", ( s, a, t ) =>
			shape( s, a, "Line", ("x", X( 2, 0 )), ("y", X( 2, 1 )), ("x2", X( 3, 0 )), ("y2", X( 3, 1 )) ) );
		r.Def( "egpobject wirelink:egpCircle( number index, vector2 pos, vector2 size )", ( s, a, t ) =>
			shape( s, a, "Circle", ("x", X( 2, 0 )), ("y", X( 2, 1 )), ("w", X( 3, 0 )), ("h", X( 3, 1 )) ) );
		r.Def( "egpobject wirelink:egpCircleOutline( number index, vector2 pos, vector2 size )", ( s, a, t ) =>
			shape( s, a, "CircleOutline", ("x", X( 2, 0 )), ("y", X( 2, 1 )), ("w", X( 3, 0 )), ("h", X( 3, 1 )) ) );
		object? triangle( E2Context s, object?[] a, string cls )
		{
			if ( !Ok( s, a[0] ) ) return EgpObject.Null;
			var vs = new List<EgpVertex>();
			for ( int i = 2; i <= 4; i++ ) vs.Add( new EgpVertex( V2( a[i] )[0], V2( a[i] )[1] ) );
			return Make( s, a[0], cls, D( ("index", a[1]), ("vertices", vs) ) );
		}
		r.Def( "egpobject wirelink:egpTriangle( number index, vector2 v1, vector2 v2, vector2 v3 )", ( s, a, t ) => triangle( s, a, "Poly" ) );
		r.Def( "egpobject wirelink:egpTriangleOutline( number index, vector2 v1, vector2 v2, vector2 v3 )", ( s, a, t ) => triangle( s, a, "PolyOutline" ) );
		r.Def( "egpobject wirelink:egpWedge( number index, vector2 pos, vector2 size )", ( s, a, t ) =>
			shape( s, a, "Wedge", ("x", X( 2, 0 )), ("y", X( 2, 1 )), ("w", X( 3, 0 )), ("h", X( 3, 1 )) ) );
		r.Def( "egpobject wirelink:egpWedgeOutline( number index, vector2 pos, vector2 size )", ( s, a, t ) =>
			shape( s, a, "WedgeOutline", ("x", X( 2, 0 )), ("y", X( 2, 1 )), ("w", X( 3, 0 )), ("h", X( 3, 1 )) ) );

		object? tracker( E2Context s, object?[] a, double dir )
		{
			var p = (Vec3)a[2]!;
			if ( !Ok( s, a[0] ) ) return EgpObject.Null;
			return Make( s, a[0], "3DTracker", D( ("index", a[1]), ("target_x", p.X), ("target_y", p.Y), ("target_z", p.Z), ("directionality", dir) ) );
		}
		r.Def( "egpobject wirelink:egp3DTracker( number index, vector pos )", ( s, a, t ) => tracker( s, a, 0 ) );
		r.Def( "egpobject wirelink:egp3DTracker( number index, vector pos, number directionality )", ( s, a, t ) =>
			tracker( s, a, Math.Sign( N( a[3] ) ) ) );

		r.SetCost( 10 );

		r.Def( "void wirelink:egpPos( number index, vector pos )", ( s, a, t ) =>
		{
			var p = (Vec3)a[2]!;
			return EditAt( s, a, () => D( ("target_x", p.X), ("target_y", p.Y), ("target_z", p.Z) ) );
		} );

		// ---- setters ----
		r.Def( "void wirelink:egpSize( number index, vector2 size )", ( s, a, t ) => EditAt( s, a, () => D( ("w", V2( a[2] )[0]), ("h", V2( a[2] )[1]) ) ) );
		r.Def( "void wirelink:egpSize( number index, number size )", ( s, a, t ) => EditAt( s, a, () => D( ("size", a[2]) ) ) );
		r.Def( "void wirelink:egpPos( number index, vector2 pos )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var (ok, _, v) = EgpOps.HasObject( e, a[1] );
			if ( ok && v!.SetPos( V2( a[2] )[0], V2( a[2] )[1], null ) ) Send( s, e, v );
			return null;
		} );
		r.Def( "void wirelink:egpAngle( number index, number angle )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var (ok, _, v) = EgpOps.HasObject( e, a[1] );
			if ( ok && v!.SetPos( null, null, N( a[2] ) ) ) Send( s, e, v );
			return null;
		} );
		r.Def( "void wirelink:egpAngle( number index, vector2 worldpos, vector2 axispos, number angle )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var (ok, _, v) = EgpOps.HasObject( e, a[1] );
			if ( ok && v!.Has( "x" ) && v.Has( "y" ) )
			{
				var (vec, ang) = SourceMath.LocalToWorld( new Vec3( V2( a[3] )[0], V2( a[3] )[1], 0 ), new Ang( 0, 0, 0 ), new Vec3( V2( a[2] )[0], V2( a[2] )[1], 0 ), new Ang( 0, -N( a[4] ), 0 ) );
				var angle = -ang.Y;
				var d = D( ("x", vec.X), ("_x", vec.X), ("y", vec.Y), ("_y", vec.Y) );
				if ( v.Has( "angle" ) ) { d["angle"] = angle; d["_angle"] = angle; }
				Edit( s, e, v, d );
			}
			return null;
		} );
		r.Def( "void wirelink:egpColor( number index, vector4 color )", ( s, a, t ) =>
			EditAt( s, a, () => { var c = V2( a[2] ); return D( ("r", c[0]), ("g", c[1]), ("b", c[2]), ("a", c[3]) ); } ) );
		r.Def( "void wirelink:egpColor( number index, vector color )", ( s, a, t ) =>
			EditAt( s, a, () => { var c = (Vec3)a[2]!; return D( ("r", c.X), ("g", c.Y), ("b", c.Z) ); } ) );
		r.Def( "void wirelink:egpColor( number index, r,g,b,a )", ( s, a, t ) =>
			EditAt( s, a, () => D( ("r", a[2]), ("g", a[3]), ("b", a[4]), ("a", a[5]) ) ) );
		r.Def( "void wirelink:egpAlpha( number index, number a )", ( s, a, t ) => EditAt( s, a, () => D( ("a", a[2]) ) ) );
		r.Def( "void wirelink:egpMaterial( number index, string material )", ( s, a, t ) =>
			EditAt( s, a, () => D( ("material", EntityLib.IsValidMaterial( (string)a[2]! )) ) ) );
		r.Def( "void wirelink:egpMaterialFromScreen( number index, entity gpu )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var gpu = (WireEntityRef)a[2]!;
			var (ok, _, v) = EgpOps.HasObject( e, a[1] );
			if ( ok && gpu.IsValid ) Edit( s, e, v!, D( ("material", gpu) ) );
			return null;
		} );
		r.Def( "void wirelink:egpFidelity( number index, number fidelity )", ( s, a, t ) => EditAt( s, a, () => D( ("fidelity", Math.Clamp( N( a[2] ), 3, 180 )) ) ) );
		r.Def( "number wirelink:egpFidelity( number index )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return -1.0;
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "fidelity" ) is { } f ? f : -1.0;
		} );

		// ---- parenting ----
		r.Def( "void wirelink:egpParent( number index, number parentindex )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var (ok, v) = EgpOps.SetParent( e, a[1]!, a[2]! );
			if ( ok ) Send( s, e, v! );
			return null;
		} );
		r.Def( "void wirelink:egpParent( number index, entity parent )", ( s, a, t ) =>
		{
			var parent = (WireEntityRef)a[2]!;
			if ( !parent.IsValid ) return null;
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var (ok, _, v) = EgpOps.HasObject( e, a[1] );
			if ( ok && v!.Class!.NeedsConstantUpdate )
			{
				if ( v.F.TryGetValue( "parententity", out var cur ) && Equals( cur, parent ) ) return null;
				v.F["parententity"] = parent;
				Send( s, e, v );
			}
			return null;
		} );
		r.Def( "entity wirelink:egpTrackerParent(number index)", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			if ( ok && v!.Class!.NeedsConstantUpdate && v.F.TryGetValue( "parententity", out var p ) && p is WireEntityRef pr && pr.IsValid ) return pr;
			return WireEntityRef.Null;
		} );
		r.Def( "void wirelink:egpParentToCursor( number index )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var (ok, v) = EgpOps.SetParent( e, a[1]!, -1.0 );
			if ( ok ) Send( s, e, v! );
			return null;
		} );
		r.Def( "void wirelink:egpUnParent( number index )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var (ok, v) = EgpOps.UnParent( e, a[1]! );
			if ( ok ) Send( s, e, v! );
			return null;
		} );
		r.Def( "number wirelink:egpParent( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "parent" ) is { } p ? p : -1.0;
		} );

		// ---- clear and remove ----
		r.Def( "void wirelink:egpClear()", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			EgpOps.DoAction( e, s, "ClearScreen" );
			Upd( s, e );
			return null;
		} );
		r.Def( "void wirelink:egpRemove( number index )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			var e = W( a[0] )!;
			var (ok, _, _) = EgpOps.HasObject( e, a[1] );
			if ( ok )
			{
				EgpOps.DoAction( e, s, "RemoveObject", a[1] );
				Upd( s, e );
			}
			return null;
		} );

		// ---- getters ----
		r.SetCost( 5 );

		r.Def( "vector2 wirelink:egpPos( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "x" ) is { } x && v.Num( "y" ) is { } y ? new[] { x, y } : new[] { -1.0, -1.0 };
		} );

		r.SetCost( 20 );
		r.Def( "vector wirelink:egpGlobalPos( number index )", ( s, a, t ) =>
		{
			var e = W( a[0] );
			var (ok, _, v) = EgpOps.HasObject( e, a[1] );
			if ( !ok ) return Vec3.Zero;
			var (_, p, _) = EgpOps.GetGlobalPos( e!, v! );
			return new Vec3( p.X, p.Y, p.Angle );
		} );
		r.Def( "array wirelink:egpGlobalVertices( number index )", ( s, a, t ) =>
		{
			var e = W( a[0] );
			var (ok, _, v) = EgpOps.HasObject( e, a[1] );
			if ( ok && v!.Class!.HasVertices ) return GlobalVertexArray( s, e!, v, new List<object?> { 0.0, 0.0, 0.0 } );
			return new List<object?> { 0.0, 0.0, 0.0 };
		} );

		r.SetCost( 5 );

		r.Def( "vector2 wirelink:egpSize( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "w" ) is { } w && v.Num( "h" ) is { } h ? new[] { w, h } : new[] { -1.0, -1.0 };
		} );
		r.Def( "number wirelink:egpSizeNum( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "size" ) is { } z ? z : -1.0;
		} );
		r.Def( "vector4 wirelink:egpColor4( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "r" ) is { } cr && v.Num( "g" ) is { } cg && v.Num( "b" ) is { } cb && v.Num( "a" ) is { } ca ? new[] { cr, cg, cb, ca } : new[] { -1.0, -1.0, -1.0, -1.0 };
		} );
		r.Def( "vector wirelink:egpColor( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "r" ) is { } cr && v.Num( "g" ) is { } cg && v.Num( "b" ) is { } cb ? new Vec3( cr, cg, cb ) : new Vec3( -1, -1, -1 );
		} );
		r.Def( "number wirelink:egpAlpha( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "a" ) is { } z ? z : -1.0;
		} );
		r.Def( "number wirelink:egpAngle( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "angle" ) is { } z ? z : -1.0;
		} );
		r.Def( "string wirelink:egpMaterial( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Has( "material" ) ? MaterialName( v.F["material"] ) : "";
		} );
		r.Def( "number wirelink:egpRadius( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok && v!.Num( "radius" ) is { } z ? z : -1.0;
		} );

		r.SetCost( 10 );

		r.Def( "array wirelink:egpVertices( number index )", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok ? VertexArray( v! ) : new List<object?>();
		} );

		r.SetCost( 1 );

		r.Def( "array wirelink:egpObjectIndexes()", ( s, a, t ) =>
		{
			var e = W( a[0] );
			if ( !EgpOps.ValidEgp( e ) ) return s.Throw( "Invalid wirelink!", new List<object?>() );
			var r2 = new List<object?>();
			if ( e!.RenderTable.Count == 0 ) return r2;
			foreach ( var v in e.RenderTable ) r2.Add( (double)v.Index );
			s.Prf += r2.Count / 3.0;
			return r2;
		} );
		r.Def( "array wirelink:egpObjectTypes()", ( s, a, t ) =>
		{
			var e = W( a[0] );
			if ( !EgpOps.ValidEgp( e ) ) return s.Throw( "Invalid wirelink!", new List<object?>() );
			var r2 = new List<object?>();
			if ( e!.RenderTable.Count == 0 ) return r2;
			foreach ( var v in e.RenderTable )
			{
				while ( r2.Count < v.Index ) r2.Add( null );
				r2[v.Index - 1] = v.Name ?? "unknown";
			}
			s.Prf += e.RenderTable.Count / 3.0;
			return r2;
		} );

		r.SetCost( 10 );

		r.Def( "string wirelink:egpObjectType(number index)", ( s, a, t ) =>
		{
			var (ok, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return ok ? v!.Name ?? "" : "";
		} );

		r.SetCost( 15 );

		r.Def( "egpobject wirelink:egpCopy( index, fromindex )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return EgpObject.Null;
			var e = W( a[0] )!;
			var (ok, _, v) = EgpOps.HasObject( e, a[2] );
			if ( !ok ) return EgpObject.Null;
			return CopyTo( s, e, v!, a[1] );
		} );

		r.SetCost( 20 );

		r.Def( "vector2 wirelink:egpCursor( entity ply )", ( s, a, t ) => Cursor( W( a[0] ), EntityLib.Resolve( a[1] ) as IGamePlayer ) );

		r.SetCost( 10 );

		double[]? scr( E2Context s, object? ply )
		{
			var p = EntityLib.Resolve( ply ) as IGamePlayer;
			if ( p == null || !p.IsValid || !p.IsPlayer() ) return null;
			return EgpState.Of( EntityLib.World( s ) ).ScrHW.TryGetValue( p, out var hw ) ? hw : null;
		}
		r.Def( "vector2 egpScrSize( entity ply )", ( s, a, t ) => scr( s, a[0] ) is { } hw ? new[] { hw[0], hw[1] } : new[] { -1.0, -1.0 } );
		r.Def( "number egpScrW( entity ply )", ( s, a, t ) => scr( s, a[0] ) is { } hw ? hw[0] : -1.0 );
		r.Def( "number egpScrH( entity ply )", ( s, a, t ) => scr( s, a[0] ) is { } hw ? hw[1] : -1.0 );

		r.SetCost( 15 );

		r.Def( "number wirelink:egpHasObject( index )", ( s, a, t ) => EgpOps.HasObject( W( a[0] ), a[1] ).Ok ? 1.0 : 0.0 );

		r.SetCost( 20 );

		r.Def( "number wirelink:egpObjectContainsPoint(number index, vector2 point)", ( s, a, t ) =>
		{
			var (_, _, v) = EgpOps.HasObject( W( a[0] ), a[1] );
			return v != null && v.Contains( V2( a[2] )[0], V2( a[2] )[1] ) ? 1.0 : 0.0;
		} );

		r.SetCost( 10 );

		static void scaleCheck( double[] x, double[] y )
		{
			if ( x[1] - x[0] == 0 || y[1] - y[0] == 0 ) throw new E2InternalException( "Invalid EGP scale" );
		}
		r.Def( "void wirelink:egpScale( vector2 xScale, vector2 yScale )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			scaleCheck( V2( a[1] ), V2( a[2] ) );
			EgpOps.DoAction( W( a[0] )!, s, "SetScale", V2( a[1] ), V2( a[2] ) );
			return null;
		} );
		r.Def( "void wirelink:egpResolution( vector2 topleft, vector2 bottomright )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			double[] xs = { V2( a[1] )[0], V2( a[2] )[0] }, ys = { V2( a[1] )[1], V2( a[2] )[1] };
			scaleCheck( xs, ys );
			EgpOps.DoAction( W( a[0] )!, s, "SetScale", xs, ys );
			return null;
		} );
		r.Def( "vector2 wirelink:egpOrigin()", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return new[] { 0.0, 0.0 };
			var e = W( a[0] )!;
			return new[] { e.XScale[0] + (e.XScale[1] - e.XScale[0]) / 2, e.YScale[0] + (e.YScale[1] - e.YScale[0]) / 2 };
		} );
		r.Def( "vector2 wirelink:egpSize()", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return new[] { 0.0, 0.0 };
			var e = W( a[0] )!;
			return new[] { Math.Abs( e.XScale[0] - e.XScale[1] ), Math.Abs( e.YScale[0] - e.YScale[1] ) };
		} );
		r.Def( "void wirelink:egpDrawTopLeft( number onoff )", ( s, a, t ) =>
		{
			if ( !Ok( s, a[0] ) ) return null;
			EgpOps.DoAction( W( a[0] )!, s, "MoveTopLeft", N( a[1] ) != 0 );
			return null;
		} );

		r.SetCost( 20 );

		r.Def( "vector wirelink:egpToWorld( vector2 pos )", ( s, a, t ) =>
		{
			var e = W( a[0] );
			if ( !EgpOps.ValidEgp( e ) ) return s.Throw( "Invalid wirelink!", Vec3.Zero );
			var ge = e!.GameEntity;
			var p = V2( a[1] );
			if ( e is WireEgpEmitter )
			{
				double x = p[0] * 0.25, y = p[1] * 0.25;
				if ( e.Scaling ) { var sp = ScalePoint( e, x, y ); x = sp[0]; y = sp[1]; }
				return ge == null ? Vec3.Zero : ge.LocalToWorld( SourceMath.Add( new Vec3( -64, 0, 135 ), new Vec3( x, 0, -y ) ) );
			}
			if ( e is WireEgp )
			{
				var monitor = ge == null ? null : WireMonitors.Get( ge.GetModel() );
				if ( monitor == null ) return Vec3.Zero;
				double x = p[0], y = p[1];
				if ( e.Scaling ) { var sp = ScalePoint( e, x, y ); x = sp[0]; y = sp[1]; }
				else { x -= 256; y -= 256; }
				x = x * monitor.RS / monitor.RatioX;
				y = y * monitor.RS;
				var vec = SourceMath.Rotate( new Vec3( x, -y, 0 ), monitor.Rot );
				return ge!.LocalToWorld( SourceMath.Add( vec, monitor.Offset ) );
			}
			return Vec3.Zero;
		} );

		r.SetCost( 25 );

		r.Def( "void wirelink:egpHudToggle()", ( s, a, t ) =>
		{
			var e = W( a[0] );
			if ( !EgpOps.ValidEgp( e ) ) return Throw( s, "Invalid wirelink!" );
			var ply = s.Player;
			return HudConnect( s, e!, h => !(h.Users.Contains( ply! )) );
		} );
		r.Def( "void wirelink:egpHudEnable(enable)", ( s, a, t ) =>
		{
			var e = W( a[0] );
			if ( !EgpOps.ValidEgp( e ) ) return Throw( s, "Invalid wirelink!" );
			var on = N( a[1] ) != 0;
			return HudConnect( s, e!, _ => on );
		} );
		r.Def( "array wirelink:egpConnectedUsers()", ( s, a, t ) =>
		{
			var e = W( a[0] );
			if ( !EgpOps.ValidEgp( e ) ) return s.Throw( "Invalid wirelink!", new List<object?>() );
			var r2 = new List<object?>();
			foreach ( var u in e!.Users ) r2.Add( EntityLib.Ref( s, u as IGameEntity ) );
			return r2;
		} );

		// ---- convars and queue ----
		r.SetCost( null );
		r.Def( "number wirelink:egpNumObjects()", ( s, a, t ) =>
		{
			var e = W( a[0] );
			if ( !EgpOps.ValidEgp( e ) ) return s.Throw( "Invalid wirelink!", -1.0 );
			return (double)e!.RenderTable.Count;
		} );
		r.Def( "number egpMaxObjects()", ( s, a, t ) => (double)EgpState.MaxObjects );
		r.Def( "number egpMaxUmsgPerSecond()", ( s, a, t ) => (double)EgpState.MaxPerSec );
		r.Def( "number egpBytesLeft()", ( s, a, t ) => EgpState.Of( EntityLib.World( s ) ).BytesLeft( s.Player! ) );

		r.SetCost( 5 );

		r.Def( "number egpCanSendUmsg()", ( s, a, t ) => EgpState.Of( EntityLib.World( s ) ).CheckInterval( s.Player! ) ? 1.0 : 0.0 );
		r.Def( "number egpClearQueue()", ( s, a, t ) =>
		{
			var st = EgpState.Of( EntityLib.World( s ) );
			if ( st.Queue.ContainsKey( s.Player! ) ) { st.Queue[s.Player!] = new(); return 1.0; }
			return 0.0;
		} );

		r.SetCost( 10 );

		r.Def( "number egpQueue()", ( s, a, t ) =>
			EgpState.Of( EntityLib.World( s ) ).Queue.TryGetValue( s.Player!, out var q ) ? (double)q.Count : 0.0 );
		r.Def( "void wirelink:egpRunOnQueue( yesno )", ( s, a, t ) =>
		{
			var e = W( a[0] );
			if ( !EgpOps.ValidEgp( e ) ) return Throw( s, "Invalid wirelink!" );
			if ( N( a[1] ) != 0 ) Cd( s ).RunOnEgp.Add( e! ); else Cd( s ).RunOnEgp.Remove( e! );
			return null;
		} );
		r.Def( "number egpQueueClk()", ( s, a, t ) => EgpState.Of( EntityLib.World( s ) ).RunByQueue ? 1.0 : 0.0 );
		r.Def( "number egpQueueClk( wirelink screen )", ( s, a, t ) =>
		{
			var st = EgpState.Of( EntityLib.World( s ) );
			return st.RunByQueue && ReferenceEquals( st.RunByQueueEnt, a[0] ) ? 1.0 : 0.0;
		} );
		r.Def( "number egpQueueClk( entity screen )", ( s, a, t ) =>
		{
			var st = EgpState.Of( EntityLib.World( s ) );
			return st.RunByQueue && ReferenceEquals( st.RunByQueueEnt, ((WireEntityRef)a[0]!).Target ) ? 1.0 : 0.0;
		} );
		r.Def( "entity egpQueueScreen()", ( s, a, t ) =>
		{
			var st = EgpState.Of( EntityLib.World( s ) );
			return st.RunByQueue ? WireEntityRef.Of( st.RunByQueueEnt ) : WireEntityRef.Null;
		} );
		r.Def( "wirelink egpQueueScreenWirelink()", ( s, a, t ) =>
		{
			var st = EgpState.Of( EntityLib.World( s ) );
			return st.RunByQueue ? st.RunByQueueEnt : null;
		} );
		r.Def( "entity egpQueuePlayer()", ( s, a, t ) =>
		{
			var st = EgpState.Of( EntityLib.World( s ) );
			return st.RunByQueue ? EntityLib.Ref( s, st.RunByQueuePlayer as IGameEntity ) : WireEntityRef.Null;
		} );
		r.Def( "number egpQueueClkPly( entity ply )", ( s, a, t ) =>
		{
			var st = EgpState.Of( EntityLib.World( s ) );
			return st.RunByQueue && ReferenceEquals( st.RunByQueuePlayer, EntityLib.Resolve( a[0] ) ) ? 1.0 : 0.0;
		} );
	}

	/// <summary>egpCopy: creates a copy of <paramref name="from"/> at <paramref name="index"/> on the screen.</summary>
	internal static EgpObject CopyTo( E2Context s, EgpScreen e, EgpObject from, object? index )
	{
		var d = new Dictionary<string, object?>();
		foreach ( var (k, v) in from.F ) d[k] = v is List<EgpVertex> l ? EgpObject.Clone( l ) : v;
		d["index"] = index;
		var (ok, obj) = EgpOps.Create( e, from.Class!, d );
		if ( ok && obj != null ) Send( s, e, obj );
		return obj ?? EgpObject.Null;
	}

	static object? Reorder( E2Context s, object?[] a, double dir )
	{
		if ( !Ok( s, a[0] ) ) return null;
		var e = W( a[0] )!;
		var (ok, k, v) = EgpOps.HasObject( e, a[1] );
		if ( ok && EgpOps.HasObject( e, a[2] ).Ok && EgpOps.SetOrder( e, k, N( a[2] ), dir ) ) Send( s, e, v! );
		return null;
	}
}
