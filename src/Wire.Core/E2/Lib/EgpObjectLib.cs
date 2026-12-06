using System;
using System.Collections.Generic;
using Wire.Egp;
using Wire.Entities;

namespace Wire.E2.Lib;

/// <summary>core/egpobjects.lua: the egpobject type and the object-oriented EGP functions.</summary>
public static class EgpObjectLib
{
	static readonly Dictionary<string, string> Allowed = new()
	{
		["x"] = "n", ["x2"] = "n", ["y"] = "n", ["y2"] = "n", ["z"] = "n", ["w"] = "n", ["h"] = "n", ["r"] = "n", ["g"] = "n", ["b"] = "n", ["a"] = "n",
		["size"] = "n", ["angle"] = "n", ["fidelity"] = "n", ["radius"] = "n", ["valign"] = "n", ["halign"] = "n",
		["text"] = "s", ["font"] = "s", ["material"] = "s",
	};

	static EgpObject O( object? v ) => (EgpObject)v!;
	static double N( object? v ) => (double)v!;
	static double[] V2( object? v ) => (double[])v!;
	static double B( bool b ) => b ? 1.0 : 0.0;
	static object? Throw( E2Context s, string msg ) => s.Throw<object?>( msg, null );
	static Dictionary<string, object?> D( params (string, object?)[] kv ) => EgpLib.D( kv );

	/// <summary>The shared setter shape: valid object, allowed screen, then change and send.</summary>
	static object? Mut( E2Context s, object? self, Func<EgpObject, bool> change )
	{
		var o = O( self );
		if ( !o.IsValid ) return Throw( s, "Invalid EGP Object" );
		var e = o.Egp;
		if ( !EgpOps.IsAllowed( s, e ) ) return null;
		if ( change( o ) ) EgpLib.Send( s, e!, o );
		return null;
	}

	static object? Setv( E2Context s, object? self, List<EgpVertex> vs )
	{
		var o = O( self );
		if ( !o.IsValid ) return Throw( s, "Invalid EGP Object" );
		if ( !o.Class!.HasVertices ) return null;
		if ( o.Set( "vertices", vs ) )
		{
			var e = o.Egp!;
			EgpState.Of( e.World ).InsertQueue( e, s.Player!, "SetVertex", o.Index, true );
			EgpLib.Upd( s, e );
		}
		return null;
	}

	static List<object?> Verts( EgpObject o ) => EgpLib.VertexArray( o );

	static string Mat( object? m ) => m switch { string str => str, null => "", WireEntityRef r => "Entity [" + (r.Target?.EntIndex ?? -1) + "][" + (r.Target?.ClassName ?? "NULL") + "]", _ => Lua.ToStr( m ) };

	public static void Register( E2Registry r )
	{
		r.RegisterType( "egpobject", "xeo", () => EgpObject.Null, null, null, v => v is not EgpObject );
		r.SetCost( 2 );
		// registerOperator("ass", "xeo", "xeo", ...): sets Scopes[scope][lhs], vclk[lhs]; the C# compiler assigns every type itself, so only the registry row exists
		r.RegisterOperator( "ass", "xeo", "xeo", null );

		r.Def( "number operator_is(egpobject egpo)", ( s, a, t ) => B( O( a[0] ).IsValid ) );
		r.Def( "number operator==(egpobject lhs, egpobject rhs)", ( s, a, t ) => B( ReferenceEquals( a[0], a[1] ) ) );

		r.SetCost( 10 );
		r.Def( "egpobject egpobject:modify(table arguments)", ( s, a, t ) =>
		{
			var o = O( a[0] );
			var tb = (E2Table)a[1]!;
			var conv = new Dictionary<string, object?>();
			foreach ( var (k, v) in tb.S )
				if ( Allowed.TryGetValue( k, out var ty ) && tb.STypes.TryGetValue( k, out var st ) && ty == st ) conv[k] = v;
			var e = o.Egp;
			if ( e != null && o.EditObject( conv ) ) EgpLib.Send( s, e, o );
			return o;
		} );

		r.SetCost( 15 );
		r.Def( "void egpobject:setOrder(order)", ( s, a, t ) =>
		{
			var o = O( a[0] ); var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			var (ok, k, _) = EgpOps.HasObject( e!, (double)o.Index );
			if ( ok && EgpOps.SetOrder( e!, k, N( a[1] ) ) ) EgpLib.Send( s, e!, o );
			return null;
		} );
		r.Def( "number egpobject:getOrder()", ( s, a, t ) =>
		{
			var o = O( a[0] ); var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return -1.0;
			var (ok, k, _) = EgpOps.HasObject( e!, (double)o.Index );
			return ok ? (double)k : -1.0;
		} );
		object? above( E2Context s, object?[] a, double dir )
		{
			var o = O( a[0] ); var other = O( a[1] ); var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			if ( !(o.IsValid || other.IsValid) ) return Throw( s, "Invalid EGP Object" );
			var (ok, k, _) = EgpOps.HasObject( e!, (double)o.Index );
			if ( ok && EgpOps.HasObject( e!, (double)other.Index ).Ok && EgpOps.SetOrder( e!, k, other.Index, dir ) ) EgpLib.Send( s, e!, o );
			return null;
		}
		r.Def( "void egpobject:setOrderAbove(egpobject abovethis)", ( s, a, t ) => above( s, a, 1 ) );
		r.Def( "void egpobject:setOrderBelow(egpobject belowthis)", ( s, a, t ) => above( s, a, -1 ) );

		r.SetCost( 7 );
		r.Def( "void egpobject:setText(string text)", ( s, a, t ) => Mut( s, a[0], o => o.Set( "text", a[1] ) ) );
		r.Def( "void egpobject:setText(string text, string font, number size)", ( s, a, t ) =>
			Mut( s, a[0], o => o.EditObject( D( ("text", a[1]), ("font", a[2]), ("size", a[3]) ) ) ) );
		r.Def( "void egpobject:setAlign(number halign)", ( s, a, t ) => Mut( s, a[0], o => o.Set( "halign", Math.Clamp( N( a[1] ), 0, 2 ) ) ) );
		r.Def( "void egpobject:setAlign(number halign, number valign)", ( s, a, t ) =>
			Mut( s, a[0], o => o.EditObject( D( ("valign", Math.Clamp( N( a[2] ), 0, 2 )), ("halign", Math.Clamp( N( a[1] ), 0, 2 )) ) ) ) );
		r.Def( "void egpobject:setFiltering(number filtering)", ( s, a, t ) => Mut( s, a[0], o => o.Set( "filtering", Math.Clamp( N( a[1] ), 0, 3 ) ) ) );
		r.Def( "void egpobject:setFont(string font)", ( s, a, t ) =>
		{
			if ( ((string)a[1]!).Length > 30 && O( a[0] ).IsValid && EgpOps.IsAllowed( s, O( a[0] ).Egp ) ) return Throw( s, "Font string is too long!" );
			return Mut( s, a[0], o => o.Set( "font", a[1] ) );
		} );
		r.Def( "void egpobject:setFont(string font, number size)", ( s, a, t ) =>
		{
			if ( ((string)a[1]!).Length > 30 && O( a[0] ).IsValid && EgpOps.IsAllowed( s, O( a[0] ).Egp ) ) return Throw( s, "Font string is too long!" );
			return Mut( s, a[0], o => o.EditObject( D( ("font", a[1]), ("size", a[2]) ) ) );
		} );

		r.SetCost( 10 );
		r.Def( "void egpobject:setPos(vector pos)", ( s, a, t ) =>
		{
			var p = (Vec3)a[1]!;
			return Mut( s, a[0], o => o.EditObject( D( ("target_x", p.X), ("target_y", p.Y), ("target_z", p.Z) ) ) );
		} );

		r.SetCost( 7 );
		r.Def( "void egpobject:setSize(vector2 size)", ( s, a, t ) => Mut( s, a[0], o => o.EditObject( D( ("w", V2( a[1] )[0]), ("h", V2( a[1] )[1]) ) ) ) );
		r.Def( "void egpobject:setSize(width, height)", ( s, a, t ) => Mut( s, a[0], o => o.EditObject( D( ("w", a[1]), ("h", a[2]) ) ) ) );
		r.Def( "void egpobject:setSize(number size)", ( s, a, t ) => Mut( s, a[0], o => o.Set( "size", a[1] ) ) );
		r.Def( "void egpobject:setPos(vector2 pos)", ( s, a, t ) => Mut( s, a[0], o => o.SetPos( V2( a[1] )[0], V2( a[1] )[1], null ) ) );
		r.Def( "void egpobject:setPos(x, y)", ( s, a, t ) => Mut( s, a[0], o => o.SetPos( N( a[1] ), N( a[2] ), null ) ) );
		r.Def( "void egpobject:setPos(x, y, x2, y2)", ( s, a, t ) => Mut( s, a[0], o => o.SetPos( N( a[1] ), N( a[2] ), null, N( a[3] ), N( a[4] ) ) ) );
		r.Def( "void egpobject:setAngle(number angle)", ( s, a, t ) => Mut( s, a[0], o => o.Set( "angle", a[1] ) ) );
		r.Def( "void egpobject:setPos(x, y, angle)", ( s, a, t ) => Mut( s, a[0], o => o.SetPos( N( a[1] ), N( a[2] ), N( a[3] ) ) ) );
		r.Def( "void egpobject:rotateAroundAxis(vector2 worldpos, vector2 axispos, number angle)", ( s, a, t ) =>
			Mut( s, a[0], o =>
			{
				if ( !o.Has( "x" ) || !o.Has( "y" ) ) return false;
				var (vec, ang) = SourceMath.LocalToWorld( new Vec3( V2( a[2] )[0], V2( a[2] )[1], 0 ), new Ang( 0, 0, 0 ), new Vec3( V2( a[1] )[0], V2( a[1] )[1], 0 ), new Ang( 0, -N( a[3] ), 0 ) );
				return o.SetPos( vec.X, vec.Y, -ang.Y );
			} ) );

		r.Def( "void egpobject:setVertices(array verts)", ( s, a, t ) =>
		{
			var arr = (List<object?>)a[1]!;
			if ( !O( a[0] ).IsValid ) return Throw( s, "Invalid EGP Object" );
			if ( !O( a[0] ).Class!.HasVertices || arr.Count < 3 ) return null;
			return Setv( s, a[0], EgpLib.VertsFromArray( arr ) );
		} );
		r.Def( "void egpobject:setVertices(...args)", ( s, a, t ) =>
		{
			if ( !O( a[0] ).IsValid ) return Throw( s, "Invalid EGP Object" );
			if ( !O( a[0] ).Class!.HasVertices || a.Length - 1 < 3 ) return null;
			return Setv( s, a[0], EgpLib.VertsFromArgs( a, t, 1 ) );
		} );

		r.Def( "void egpobject:setColor(vector4 color)", ( s, a, t ) =>
			Mut( s, a[0], o => { var c = V2( a[1] ); return o.EditObject( D( ("r", c[0]), ("g", c[1]), ("b", c[2]), ("a", c[3]) ) ); } ) );
		r.Def( "void egpobject:setColor(vector color)", ( s, a, t ) =>
			Mut( s, a[0], o => { var c = (Vec3)a[1]!; return o.EditObject( D( ("r", c.X), ("g", c.Y), ("b", c.Z) ) ); } ) );
		r.Def( "void egpobject:setColor(r, g, b, a)", ( s, a, t ) =>
			Mut( s, a[0], o => o.EditObject( D( ("r", a[1]), ("g", a[2]), ("b", a[3]), ("a", a[4]) ) ) ) );
		r.Def( "void egpobject:setAlpha(number a)", ( s, a, t ) => Mut( s, a[0], o => o.Set( "a", a[1] ) ) );
		r.Def( "void egpobject:setMaterial(string material)", ( s, a, t ) => Mut( s, a[0], o => o.Set( "material", EntityLib.IsValidMaterial( (string)a[1]! ) ) ) );
		r.Def( "void egpobject:setMaterialFromScreen(entity gpu)", ( s, a, t ) =>
			Mut( s, a[0], o => ((WireEntityRef)a[1]!).IsValid && o.Set( "material", a[1] ) ) );
		r.Def( "void egpobject:setFidelity(number fidelity)", ( s, a, t ) =>
			Mut( s, a[0], o => o.EditObject( D( ("fidelity", Math.Clamp( N( a[1] ), 3, 180 )) ) ) ) );
		r.Def( "number egpobject:getFidelity()", ( s, a, t ) => O( a[0] ).Num( "fidelity" ) ?? -1.0 , "[nodiscard]");

		// ---- parenting ----
		r.Def( "void egpobject:parentTo(egpobject parent)", ( s, a, t ) =>
		{
			var o = O( a[0] ); var p = O( a[1] );
			if ( !o.IsValid || !p.IsValid ) return Throw( s, "Invalid EGP Object" );
			var e = o.Egp;
			if ( !ReferenceEquals( e, p.Egp ) ) return Throw( s, "Invalid EGP Object" );
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			var (ok, _) = EgpOps.SetParent( e!, (double)o.Index, (double)p.Index );
			if ( ok ) EgpLib.Send( s, e!, o );
			return null;
		} );
		r.Def( "void egpobject:parentTo(number parentindex)", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return Throw( s, "Invalid EGP Object" );
			var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			var (ok, _) = EgpOps.SetParent( e!, (double)o.Index, a[1]! );
			if ( ok ) EgpLib.Send( s, e!, o );
			return null;
		} );
		r.Def( "void wirelink:egpParent(egpobject child, egpobject parent)", ( s, a, t ) =>
		{
			var e = a[0] as EgpScreen;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			if ( !EgpOps.ValidEgp( e ) ) return Throw( s, "Invalid wirelink!" );
			var c = O( a[1] ); var p = O( a[2] );
			if ( !(c.IsValid || p.IsValid) ) return Throw( s, "Invalid EGP Object" );
			var (ok, _) = EgpOps.SetParent( e!, (double)c.Index, (double)p.Index );
			if ( ok ) EgpLib.Send( s, e!, c );
			return null;
		} );
		r.Def( "void egpobject:trackerParent(entity parent)", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return Throw( s, "Invalid EGP Object" );
			var parent = (WireEntityRef)a[1]!;
			if ( !parent.IsValid ) return null;
			var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			if ( o.Class!.NeedsConstantUpdate && !(o.F.TryGetValue( "parententity", out var cur ) && Equals( cur, parent )) )
			{
				o.F["parententity"] = parent;
				EgpLib.Send( s, e!, o );
			}
			return null;
		} );
		r.Def( "entity egpobject:trackerParent()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return s.Throw<object?>( "Invalid EGP Object", WireEntityRef.Null );
			return o.F.TryGetValue( "parententity", out var p ) && p is WireEntityRef pr && pr.IsValid ? pr : WireEntityRef.Null;
		}, "[nodiscard]" );
		r.Def( "void egpobject:parentToCursor()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return Throw( s, "Invalid EGP Object" );
			var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			var (ok, _) = EgpOps.SetParent( e!, (double)o.Index, -1.0 );
			if ( ok ) EgpLib.Send( s, e!, o );
			return null;
		} );
		r.Def( "void egpobject:unparent()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return Throw( s, "Invalid EGP Object" );
			var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			if ( EgpOps.UnParent( e!, o ) ) EgpLib.Send( s, e!, o );
			return null;
		} );
		r.Def( "number egpobject:parentIndex()", ( s, a, t ) =>
			O( a[0] ).IsValid ? O( a[0] ).Num( "parent" ) ?? 0.0 : s.Throw( "Invalid EGP Object", 0.0 ) , "[nodiscard]");
		r.Def( "egpobject egpobject:parent()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return s.Throw<object?>( "Invalid EGP Object", EgpObject.Null );
			var p = o.Num( "parent" );
			if ( p == null || o.Egp == null ) return EgpObject.Null;
			return EgpOps.HasObject( o.Egp, p ).Obj ?? EgpObject.Null;
		} , "[nodiscard]");

		// ---- remove ----
		r.Def( "void wirelink:egpRemove(egpobject obj)", ( s, a, t ) =>
		{
			var e = a[0] as EgpScreen;
			if ( !EgpOps.IsAllowed( s, e ) || !EgpOps.ValidEgp( e ) ) return null;
			var o = O( a[1] );
			if ( o.IsValid )
			{
				EgpOps.DoAction( e!, s, "RemoveObject", (double)o.Index );
				o.Empty();
				EgpLib.Upd( s, e! );
			}
			return null;
		} );
		r.Def( "void egpobject:remove()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return null;
			var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			EgpOps.DoAction( e!, s, "RemoveObject", (double)o.Index );
			o.Empty();
			EgpLib.Upd( s, e! );
			return null;
		} );
		r.Def( "void egpobject:draw()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.NoDraw ) return null;
			var e = o.Egp;
			o.NoDraw = false;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			var d = new Dictionary<string, object?>( o.F ) { ["index"] = (double)o.Index };
			var (ok, obj) = EgpOps.Create( e!, o.Class!, d );
			if ( ok && obj != null ) EgpLib.Send( s, e!, obj );
			return null;
		} );
		r.Def( "void egpobject:hide()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid || o.NoDraw ) return null;
			var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			EgpOps.DoAction( e!, s, "RemoveObject", (double)o.Index );
			o.NoDraw = true;
			EgpLib.Upd( s, e! );
			return null;
		} );
		r.Def( "number egpobject:isVisible()", ( s, a, t ) => B( O( a[0] ).IsValid && !O( a[0] ).NoDraw ) , "[nodiscard]");

		// ---- getters ----
		r.SetCost( 20 );
		r.Def( "vector egpobject:globalPos()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return s.Throw( "Invalid EGP Object", Vec3.Zero );
			var (_, p, _) = EgpOps.GetGlobalPos( o.Egp!, o );
			return new Vec3( p.X, p.Y, p.Angle );
		} , "[nodiscard]");
		r.Def( "array egpobject:globalVertices()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return s.Throw( "Invalid EGP Object", new List<object?>() );
			if ( !o.Class!.HasVertices ) return new List<object?>();
			return EgpLib.GlobalVertexArray( s, o.Egp!, o, new List<object?>() );
		} , "[nodiscard]");
		r.Def( "number wirelink:egpHasObject(egpobject object)", ( s, a, t ) => B( ReferenceEquals( a[0], O( a[1] ).Egp ) && a[0] != null ) , "[nodiscard]");

		r.SetCost( 3 );
		r.Def( "vector2 egpobject:getPos()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return s.Throw( "Invalid EGP Object", new[] { -1.0, -1.0 } );
			return o.Num( "x" ) is { } x && o.Num( "y" ) is { } y ? new[] { x, y } : new[] { -1.0, -1.0 };
		} , "[nodiscard]");
		r.Def( "vector egpobject:getPosAng()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return s.Throw( "Invalid EGP Object", new Vec3( -1, -1, -1 ) );
			return o.Num( "x" ) is { } x && o.Num( "y" ) is { } y && o.Num( "angle" ) is { } g ? new Vec3( x, y, g ) : new Vec3( -1, -1, -1 );
		} , "[nodiscard]");
		r.Def( "vector2 egpobject:getSize()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return s.Throw( "Invalid EGP Object", new[] { -1.0, -1.0 } );
			return o.Num( "w" ) is { } w && o.Num( "h" ) is { } h ? new[] { w, h } : new[] { -1.0, -1.0 };
		} , "[nodiscard]");
		r.Def( "number egpobject:getSizeNum()", ( s, a, t ) => O( a[0] ).IsValid ? O( a[0] ).Num( "size" ) ?? -1.0 : s.Throw( "Invalid EGP Object", -1.0 ) , "[nodiscard]");
		r.Def( "vector4 egpobject:getColor4()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return s.Throw( "Invalid EGP Object", new[] { -1.0, -1.0, -1.0, -1.0 } );
			return o.Num( "r" ) is { } cr && o.Num( "g" ) is { } cg && o.Num( "b" ) is { } cb && o.Num( "a" ) is { } ca ? new[] { cr, cg, cb, ca } : new[] { -1.0, -1.0, -1.0, -1.0 };
		} , "[nodiscard]");
		r.Def( "vector egpobject:getColor()", ( s, a, t ) =>
		{
			var o = O( a[0] );
			if ( !o.IsValid ) return s.Throw( "Invalid EGP Object", new Vec3( -1, -1, -1 ) );
			return o.Num( "r" ) is { } cr && o.Num( "g" ) is { } cg && o.Num( "b" ) is { } cb ? new Vec3( cr, cg, cb ) : new Vec3( -1, -1, -1 );
		} , "[nodiscard]");
		r.Def( "number egpobject:getAlpha()", ( s, a, t ) => O( a[0] ).IsValid ? O( a[0] ).Num( "a" ) ?? -1.0 : s.Throw( "Invalid EGP Object", -1.0 ) , "[nodiscard]");
		r.Def( "number egpobject:getAngle()", ( s, a, t ) => O( a[0] ).IsValid ? O( a[0] ).Num( "angle" ) ?? -1.0 : s.Throw( "Invalid EGP Object", -1.0 ) , "[nodiscard]");
		r.Def( "string egpobject:getMaterial()", ( s, a, t ) =>
			O( a[0] ).IsValid ? (O( a[0] ).Has( "material" ) ? Mat( O( a[0] ).F["material"] ) : "nil") : s.Throw( "Invalid EGP Object", "" ) , "[nodiscard]");
		r.Def( "number egpobject:getRadius()", ( s, a, t ) => O( a[0] ).IsValid ? O( a[0] ).Num( "radius" ) ?? -1.0 : s.Throw( "Invalid EGP Object", -1.0 ) , "[nodiscard]");

		r.SetCost( 10 );
		r.Def( "array egpobject:getVertices()", ( s, a, t ) => Verts( O( a[0] ) ) , "[nodiscard]");

		r.SetCost( 4 );
		r.Def( "string egpobject:getObjectType()", ( s, a, t ) => O( a[0] ).Name ?? "Unknown" , "[nodiscard]");

		r.SetCost( 15 );
		r.Def( "egpobject wirelink:egpCopy(number index, egpobject from)", ( s, a, t ) =>
		{
			var e = a[0] as EgpScreen;
			if ( !EgpOps.IsAllowed( s, e ) ) return EgpObject.Null;
			if ( !EgpOps.ValidEgp( e ) ) return s.Throw<object?>( "Invalid wirelink!", EgpObject.Null );
			var from = O( a[2] );
			if ( !from.IsValid ) return s.Throw<object?>( "Invalid EGPObject", EgpObject.Null );
			return EgpLib.CopyTo( s, e!, from, a[1] );
		} , "[nodiscard]");
		r.Def( "void egpobject:copyFrom(egpobject from)", ( s, a, t ) =>
		{
			var o = O( a[0] );
			var e = o.Egp;
			if ( !EgpOps.IsAllowed( s, e ) ) return null;
			var from = O( a[1] );
			if ( !from.IsValid ) return Throw( s, "Invalid EGPObject" );
			EgpLib.CopyTo( s, e!, from, (double)o.Index );
			return null;
		} );

		r.SetCost( 10 );
		r.Def( "number egpobject:containsPoint(vector2 point)", ( s, a, t ) => B( O( a[0] ).IsValid && O( a[0] ).Contains( V2( a[1] )[0], V2( a[1] )[1] ) ) , "[nodiscard]");

		r.SetCost( 5 );
		r.Def( "egpobject wirelink:egpobject(number index)", ( s, a, t ) =>
		{
			var e = a[0] as EgpScreen;
			if ( !EgpOps.IsAllowed( s, e ) ) return EgpObject.Null;
			if ( !EgpOps.ValidEgp( e ) ) return s.Throw<object?>( "Invalid wirelink!", EgpObject.Null );
			return EgpOps.HasObject( e, a[1] ).Obj ?? EgpObject.Null;
		} , "[nodiscard]");

		r.SetCost( 1 );
		r.Def( "egpobject noegpobject()", ( s, a, t ) => EgpObject.Null , "[nodiscard]");
		r.Def( "string toString(egpobject egpo)", ( s, a, t ) => O( a[0] ).ToString() , "[nodiscard]");
		r.Def( "string egpobject:toString() = e2function string toString(egpobject egpo)", ( s, a, t ) => O( a[0] ).ToString() , "[nodiscard]");
	}

	public static void PostInit( E2Registry r )
	{
		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			var tc = type.TypeCheck;

			r.SetCost( 5 );
			r.RegisterOperator( "indexget", "xeos" + id, id, ( s, a, t ) =>
			{
				var o = O( a[0] );
				var key = (string)a[1]!;
				if ( !Allowed.TryGetValue( key, out var ty ) ) return type.Default();
				if ( !o.F.TryGetValue( key, out var v ) || v == null || id != ty ) return type.Default();
				if ( tc != null && tc( v ) ) return type.Default();
				return v;
			}, 5 );

			r.RegisterOperator( "indexset", "xeos" + id, id, ( s, a, t ) =>
			{
				var key = (string)a[1]!;
				if ( !Allowed.ContainsKey( key ) ) return type.Default();
				var o = O( a[0] );
				if ( !o.IsValid ) return Throw( s, "Tried to acces invalid EGP Object" );
				var e = o.Egp;
				if ( !EgpOps.IsAllowed( s, e ) ) return type.Default();
				if ( o.Set( key, a[2] ) ) { EgpLib.Send( s, e!, o ); s.GlobalScope.Vclk.Add( o ); }
				return a[2];
			}, 5 );

			r.RegisterOperator( "indexset", "xeos", id, ( s, a, t ) =>
			{
				var key = (string)a[1]!;
				if ( !Allowed.TryGetValue( key, out var ty ) ) return null;
				if ( ty != id ) s.ForceThrow( $"EGP Object expected '{ty}' type but got '{id}'!" );
				var o = O( a[0] );
				if ( !o.IsValid ) return Throw( s, "Tried to acces invalid EGP Object" );
				var e = o.Egp;
				if ( !EgpOps.IsAllowed( s, e ) ) return null;
				if ( o.Set( key, a[2] ) ) { EgpLib.Send( s, e!, o ); s.GlobalScope.Vclk.Add( o ); }
				return null;
			}, 5 );
		}

		foreach ( var c in EgpClass.All )
		{
			var cls = c;
			r.RegisterFunction( "egp" + cls.Name, "xwl:nt", "xeo", ( s, a, t ) =>
			{
				var e = a[0] as EgpScreen;
				if ( !EgpOps.IsAllowed( s, e ) ) return EgpObject.Null;
				var tb = (E2Table)a[2]!;
				var conv = new Dictionary<string, object?>();
				foreach ( var (k, v) in tb.S )
					if ( Allowed.TryGetValue( k, out var ty ) && tb.STypes.TryGetValue( k, out var st ) && ty == st ) conv[k] = v;
				conv["index"] = a[1];
				var (ok, obj) = EgpOps.Create( e!, cls, conv );
				if ( ok && obj != null ) EgpLib.Send( s, e!, obj );
				return obj ?? EgpObject.Null;
			}, 10, new[] { "index", "args" }, new E2Attrs { Legacy = false } );
		}
	}
}
