using System;
using System.Collections.Generic;

namespace Wire.Egp;

/// <summary>A poly vertex: x, y and the optional texture coordinates u, v (egpPoly with vector4 vertices).</summary>
public sealed class EgpVertex
{
	public double X, Y;
	public double? U, V;
	public EgpVertex( double x, double y, double? u = null, double? v = null ) { X = x; Y = y; U = u; V = v; }
	public EgpVertex Clone() => new( X, Y, U, V );
}

public enum EgpContains { None, Box, Circle, Rounded, Poly }

/// <summary>
/// One EGP object class (lib/objects/*.lua through EGP.NewObject / ObjectInherit): its ID in load order, the default fields an
/// instance starts with, and the flags the shared code looks at.
/// </summary>
public sealed class EgpClass
{
	public string Name { get; private set; } = "";
	public int Id { get; private set; }
	public Dictionary<string, object?> Defaults { get; private set; } = new();
	public bool CanTopLeft, HasUV, NeedsConstantUpdate;
	/// <summary>verticesindex as a field name ("vertices").</summary>
	public string? VerticesField;
	/// <summary>verticesindex as coordinate field pairs ({ {"x","y"}, {"x2","y2"} }).</summary>
	public string[][]? VerticesPairs;
	public EgpContains ContainsKind;
	public bool IsLine, IsPoly;

	public bool HasVertices => VerticesField != null || VerticesPairs != null;

	static readonly List<EgpClass> all = new();
	static readonly Dictionary<string, EgpClass> byName = new( StringComparer.Ordinal );

	/// <summary>EGP.Objects in ID order (ID 1 first).</summary>
	public static IReadOnlyList<EgpClass> All => all;
	public static EgpClass? Get( string name ) => byName.TryGetValue( name, out var c ) ? c : null;
	public static EgpClass? Get( double id ) => id >= 1 && id <= all.Count && id == Math.Floor( id ) ? all[(int)id - 1] : null;

	static EgpClass Base()
	{
		var c = new EgpClass();
		c.Defaults = new()
		{
			["x"] = 0.0, ["y"] = 0.0, ["angle"] = 0.0, ["r"] = 255.0, ["g"] = 255.0, ["b"] = 255.0, ["a"] = 255.0,
			["filtering"] = 3.0, ["parent"] = 0.0, ["material"] = "",
		};
		return c;
	}

	static EgpClass New( string name, EgpClass? super, Action<EgpClass> tweak )
	{
		var c = new EgpClass();
		var sup = super ?? Base();
		c.Defaults = CopyDefaults( sup.Defaults );
		c.CanTopLeft = sup.CanTopLeft; c.HasUV = sup.HasUV; c.NeedsConstantUpdate = sup.NeedsConstantUpdate;
		c.VerticesField = sup.VerticesField; c.VerticesPairs = sup.VerticesPairs;
		c.ContainsKind = sup.ContainsKind; c.IsLine = sup.IsLine; c.IsPoly = sup.IsPoly;
		c.Name = name;
		c.Id = all.Count + 1;
		tweak( c );
		all.Add( c );
		byName[name] = c;
		return c;
	}

	static Dictionary<string, object?> CopyDefaults( Dictionary<string, object?> d )
	{
		var r = new Dictionary<string, object?>();
		foreach ( var (k, v) in d ) r[k] = v is List<EgpVertex> l ? new List<EgpVertex>() : v;
		return r;
	}

	static EgpClass()
	{
		// the load order of lib/objects (file.Find sorts alphabetically; inheriting objects wait for their parent)
		var tracker = New( "3DTracker", null, c =>
		{
			var d = c.Defaults;
			d.Remove( "material" ); d.Remove( "filtering" ); d.Remove( "r" ); d.Remove( "g" ); d.Remove( "b" ); d.Remove( "a" );
			d["target_x"] = 0.0; d["target_y"] = 0.0; d["target_z"] = 0.0; d["parententity"] = Wire.WireEntityRef.Null; d["directionality"] = 0.0;
			c.NeedsConstantUpdate = true;
		} );
		_ = tracker;
		var box = New( "Box", null, c => { c.CanTopLeft = true; c.Defaults["w"] = 0.0; c.Defaults["h"] = 0.0; c.ContainsKind = EgpContains.Box; } );
		New( "BoxOutline", box, c => c.Defaults["size"] = 1.0 );
		var circle = New( "Circle", box, c => { c.Defaults["angle"] = 0.0; c.Defaults["fidelity"] = 180.0; c.CanTopLeft = false; c.ContainsKind = EgpContains.Circle; } );
		New( "CircleOutline", circle, c => c.Defaults["size"] = 1.0 );
		New( "Line", null, c =>
		{
			c.Defaults.Remove( "material" ); c.Defaults.Remove( "filtering" );
			c.Defaults["x2"] = 0.0; c.Defaults["y2"] = 0.0; c.Defaults["size"] = 1.0;
			c.VerticesPairs = new[] { new[] { "x", "y" }, new[] { "x2", "y2" } };
			c.IsLine = true;
		} );
		var poly = New( "Poly", null, c =>
		{
			c.Defaults["vertices"] = new List<EgpVertex>();
			c.VerticesField = "vertices"; c.HasUV = true; c.IsPoly = true; c.ContainsKind = EgpContains.Poly;
		} );
		var polyOutline = New( "PolyOutline", poly, c => { c.Defaults["size"] = 1.0; c.HasUV = false; c.ContainsKind = EgpContains.None; } );
		var rounded = New( "RoundedBox", box, c => { c.Defaults["radius"] = 16.0; c.Defaults["fidelity"] = 36.0; c.ContainsKind = EgpContains.Rounded; } );
		New( "RoundedBoxOutline", rounded, c => { c.Defaults["size"] = 1.0; c.Defaults.Remove( "filtering" ); } );
		var text = New( "Text", null, c =>
		{
			c.Defaults.Remove( "material" );
			c.Defaults["text"] = ""; c.Defaults["font"] = "WireGPU_ConsoleFont"; c.Defaults["size"] = 18.0;
			c.Defaults["valign"] = 0.0; c.Defaults["halign"] = 0.0;
		} );
		New( "TextLayout", text, c => { c.Defaults["h"] = 512.0; c.Defaults["w"] = 512.0; c.CanTopLeft = true; } );
		var wedge = New( "Wedge", circle, c => c.Defaults["size"] = 45.0 );
		New( "WedgeOutline", wedge, _ => { } );
		New( "LineStrip", polyOutline, _ => { } );
	}
}

/// <summary>
/// An EGP object: a bag of fields (x, y, w, r, text, vertices, ...) with the behaviour of lib/egplib/objects.lua and the object
/// files. <see cref="Class"/> is null for the NULL object and for one emptied by egpobject:remove().
/// </summary>
public class EgpObject
{
	public static readonly EgpObject Null = new();

	public EgpClass? Class { get; private set; }
	public Dictionary<string, object?> F { get; private set; } = new();
	/// <summary>The screen the object belongs to (obj.EGP); null once removed.</summary>
	public Entities.EgpScreen? Egp { get; set; }
	public int Index { get; set; }
	public bool NoDraw, IsParented, VerticesUpdate, Remove;
	public (double Target, double Dir)? ChangeOrder;

	public bool IsValid => Class != null;
	public int Id => Class?.Id ?? 0;
	public string? Name => Class?.Name;

	protected EgpObject() { }

	public static EgpObject MakeRemoval( int index ) => new() { Index = index, Remove = true };

	/// <summary>table.Copy(class): a fresh instance with the class defaults.</summary>
	public static EgpObject Instance( EgpClass c )
	{
		EgpObject o = c.IsLine ? new EgpLine() : c.IsPoly ? new EgpPoly() : new EgpObject();
		o.Class = c;
		foreach ( var (k, v) in c.Defaults ) o.F[k] = v is List<EgpVertex> l ? Clone( l ) : v;
		if ( c.IsPoly ) o.VerticesUpdate = true;
		return o;
	}

	public static List<EgpVertex> Clone( List<EgpVertex> l )
	{
		var r = new List<EgpVertex>( l.Count );
		foreach ( var v in l ) r.Add( v.Clone() );
		return r;
	}

	/// <summary>table.Copy(obj).</summary>
	public EgpObject Copy()
	{
		EgpObject o = this is EgpLine ? new EgpLine() : this is EgpPoly ? new EgpPoly() : new EgpObject();
		o.Class = Class; o.Egp = Egp; o.Index = Index; o.NoDraw = NoDraw; o.IsParented = IsParented;
		o.VerticesUpdate = VerticesUpdate; o.ChangeOrder = ChangeOrder; o.Remove = Remove;
		foreach ( var (k, v) in F ) o.F[k] = v is List<EgpVertex> l ? Clone( l ) : v;
		return o;
	}

	/// <summary>table.Empty(obj): the object turns invalid (and matches nothing).</summary>
	public void Empty()
	{
		Class = null; F = new(); Egp = null; Index = 0; NoDraw = false; IsParented = false; ChangeOrder = null; VerticesUpdate = false;
	}

	// ---- field access ----
	public bool Has( string k ) => F.TryGetValue( k, out var v ) && v != null && v is not false;
	public double? Num( string k ) => F.TryGetValue( k, out var v ) && v is double d ? d : null;
	public string? Str( string k ) => F.TryGetValue( k, out var v ) ? v as string : null;
	public double NumOr( string k, double def ) => Num( k ) ?? def;

	static bool Same( object? a, object? b )
	{
		if ( a is double x && b is double y ) return x == y;
		if ( a is string s && b is string t ) return s == t;
		return ReferenceEquals( a, b ) || (a != null && a.Equals( b ));
	}

	/// <summary>baseObj:EditObject(args): the keys that exist on the object and differ are set; position goes through SetPos.</summary>
	public virtual bool EditObject( Dictionary<string, object?> args )
	{
		var ret = false;
		if ( args.ContainsKey( "x" ) || args.ContainsKey( "y" ) || args.ContainsKey( "angle" ) )
		{
			ret = SetPos( ArgNum( args, "x" ) ?? Num( "x" ), ArgNum( args, "y" ) ?? Num( "y" ), ArgNum( args, "angle" ) ?? Num( "angle" ) );
			args.Remove( "x" ); args.Remove( "y" ); args.Remove( "angle" );
		}
		return ApplyRest( args, ret );
	}

	protected bool ApplyRest( Dictionary<string, object?> args, bool ret )
	{
		foreach ( var (k, v) in args )
		{
			if ( F.TryGetValue( k, out var cur ) && cur != null && !Same( cur, v ) )
			{
				F[k] = v;
				ret = true;
			}
		}
		return ret;
	}

	protected static double? ArgNum( Dictionary<string, object?> a, string k ) => a.TryGetValue( k, out var v ) && v is double d ? d : null;

	public bool EditObject( params (string Key, object? Value)[] args )
	{
		var d = new Dictionary<string, object?>();
		foreach ( var (k, v) in args ) d[k] = v;
		return EditObject( d );
	}

	/// <summary>baseObj:SetPos(x, y, angle)</summary>
	public virtual bool SetPos( double? x, double? y, double? angle, double? x2 = null, double? y2 = null )
	{
		var ret = false;
		if ( x != null && Num( "x" ) != x ) { F["x"] = x.Value; ret = true; }
		if ( y != null && Num( "y" ) != y ) { F["y"] = y.Value; ret = true; }
		if ( angle != null )
		{
			var a = Lua.Mod( angle.Value, 360 );
			if ( Num( "angle" ) != a ) { F["angle"] = a; ret = true; }
		}
		if ( F.ContainsKey( "_x" ) )
		{
			if ( x != null ) F["_x"] = x.Value;
			if ( y != null ) F["_y"] = y.Value;
			if ( angle != null ) F["_angle"] = Lua.Mod( angle.Value, 360 );
		}
		return ret;
	}

	/// <summary>baseObj:Set(k, v): needs an existing truthy field with a different value.</summary>
	public virtual bool Set( string k, object? v )
	{
		bool kx = k == "x", ky = k == "y", ka = k == "angle";
		if ( kx || ky || ka )
			return SetPos( kx ? v as double? : Num( "x" ), ky ? v as double? : Num( "y" ), ka ? v as double? : Num( "angle" ) );
		if ( Has( k ) && !Same( F[k], v ) )
		{
			F[k] = v;
			return true;
		}
		return false;
	}

	/// <summary>The ParentingFuncs.getCenterFrom of a polygon.</summary>
	public static (double X, double Y) CenterOf( List<EgpVertex> vs )
	{
		double cx = 0, cy = 0;
		foreach ( var v in vs ) { cx += v.X; cy += v.Y; }
		return (cx / vs.Count, cy / vs.Count);
	}

	/// <summary>The EGP:AddParentIndexes copy of the original positions.</summary>
	public void AddParentIndexes()
	{
		if ( Class!.VerticesField != null )
			F["_" + Class.VerticesField] = Clone( (List<EgpVertex>)F[Class.VerticesField]! );
		else if ( Class.VerticesPairs != null )
			foreach ( var p in Class.VerticesPairs )
			{
				SetOrNil( "_" + p[0], F.GetValueOrDefault( p[0] ) );
				SetOrNil( "_" + p[1], F.GetValueOrDefault( p[1] ) );
			}
		SetOrNil( "_x", F.GetValueOrDefault( "x" ) );
		SetOrNil( "_y", F.GetValueOrDefault( "y" ) );
		SetOrNil( "_angle", F.GetValueOrDefault( "angle" ) );
		IsParented = true;
	}

	void SetOrNil( string k, object? v ) { if ( v == null ) F.Remove( k ); else F[k] = v; }

	/// <summary>EGP:RemoveParentIndexes</summary>
	public void RemoveParentIndexes( bool hasVertices )
	{
		if ( hasVertices )
		{
			if ( Class!.VerticesField != null ) F.Remove( "_" + Class.VerticesField );
			else if ( Class.VerticesPairs != null )
				foreach ( var p in Class.VerticesPairs ) { F.Remove( "_" + p[0] ); F.Remove( "_" + p[1] ); }
		}
		F.Remove( "_x" ); F.Remove( "_y" ); F.Remove( "_angle" );
		IsParented = false;
	}

	/// <summary>obj:Contains(x, y)</summary>
	public bool Contains( double x, double y )
	{
		if ( Class == null || Egp == null ) return false;
		switch ( Class.ContainsKind )
		{
			case EgpContains.Box:
			{
				(x, y) = EgpOps.WorldToLocal( this, x, y );
				double w = NumOr( "w", 0 ) / 2, h = NumOr( "h", 0 ) / 2;
				if ( Egp.TopLeft ) { x -= w; y -= h; }
				return -w <= x && x <= w && -h <= y && y <= h;
			}
			case EgpContains.Circle:
			{
				var g = EgpOps.GetGlobalPos( Egp, this ).Pos;
				x = (x - g.X) / NumOr( "w", 0 ); y = (y - g.Y) / NumOr( "h", 0 );
				return x * x + y * y <= 1;
			}
			case EgpContains.Rounded:
			{
				(x, y) = EgpOps.WorldToLocal( this, x, y );
				double w = NumOr( "w", 0 ) / 2, h = NumOr( "h", 0 ) / 2;
				if ( Egp.TopLeft ) { x -= w; y -= h; }
				var r = Math.Min( Math.Min( w, h ), NumOr( "radius", 0 ) );
				x = Math.Abs( x ); y = Math.Abs( y );
				if ( x > w || y > h ) return false;
				x = x - w + r; y = y - h + r;
				if ( x < 0 || y < 0 ) return true;
				x /= h; y /= h;
				return x * x + y * y <= 1;
			}
			case EgpContains.Poly:
				return EgpPoly.PolyContains( this, x, y );
			default:
				return false;
		}
	}

	public override string ToString() => "[EGPObject] " + (Name ?? "NULL");
}

/// <summary>object Line: x, y, x2, y2 with its own SetPos / EditObject (lib/objects/line.lua).</summary>
public sealed class EgpLine : EgpObject
{
	public override bool EditObject( Dictionary<string, object?> args )
	{
		var ret = false;
		if ( args.ContainsKey( "x" ) || args.ContainsKey( "y" ) || args.ContainsKey( "angle" ) || args.ContainsKey( "x2" ) || args.ContainsKey( "y2" ) )
		{
			ret = SetPos( ArgNum( args, "x" ) ?? Num( "x" ), ArgNum( args, "y" ) ?? Num( "y" ), ArgNum( args, "angle" ) ?? Num( "angle" ),
				ArgNum( args, "x2" ) ?? Num( "x2" ), ArgNum( args, "y2" ) ?? Num( "y2" ) );
			args.Remove( "x" ); args.Remove( "x2" ); args.Remove( "y" ); args.Remove( "y2" ); args.Remove( "angle" );
			if ( args.ContainsKey( "_x" ) ) { args.Remove( "_x" ); args.Remove( "_x2" ); args.Remove( "_y" ); args.Remove( "_y2" ); args.Remove( "_angle" ); }
		}
		return ApplyRest( args, ret );
	}

	public override bool SetPos( double? x, double? y, double? angle, double? x2 = null, double? y2 = null )
	{
		double sx = NumOr( "x", 0 ), sx2 = NumOr( "x2", 0 ), sy = NumOr( "y", 0 ), sy2 = NumOr( "y2", 0 ), sa = NumOr( "angle", 0 );
		x ??= sx; y ??= sy;
		angle = angle == null ? sa : Lua.Mod( angle.Value, 360 );
		if ( sx == x && sy == y && sa == angle && x2 != null && sx2 == x2 && y2 != null && sy2 == y2 ) return false;

		x = Math.Clamp( x.Value, -32768, 32767 );
		y = Math.Clamp( y.Value, -32768, 32767 );

		if ( x2 == null && y2 == null )
		{
			x2 = sx2; y2 = sy2;
			var (p, _) = SourceMath.LocalToWorld( new Vec3( sx2 - sx, sy2 - sy, 0 ), new Ang( 0, 0, 0 ), new Vec3( x.Value, y.Value, 0 ), new Ang( 0, sa - angle.Value, 0 ) );
			F["x2"] = p.X; F["y2"] = p.Y;
		}
		else
		{
			F["x2"] = x2 ?? sx2; F["y2"] = y2 ?? sy2;
		}

		F["x"] = x.Value; F["y"] = y.Value; F["angle"] = angle.Value;
		if ( F.ContainsKey( "_x" ) )
		{
			F["_x"] = x.Value; F["_y"] = y.Value; F["_angle"] = angle.Value;
			F["_x2"] = F["x2"]; F["_y2"] = F["y2"];
		}
		return true;
	}
}

/// <summary>object Poly (and PolyOutline, LineStrip): vertices with their own EditObject / SetPos / Set (lib/objects/poly.lua).</summary>
public sealed class EgpPoly : EgpObject
{
	public List<EgpVertex> Vertices => (List<EgpVertex>)F["vertices"]!;

	void SetVertices( List<EgpVertex> vs )
	{
		F["vertices"] = vs;
		var (cx, cy) = CenterOf( vs );
		F["x"] = cx; F["y"] = cy;
		if ( IsParented ) { F["_x"] = cx; F["_y"] = cy; }
		F["angle"] = 0.0;
		VerticesUpdate = true;
	}

	public override bool EditObject( Dictionary<string, object?> args )
	{
		var ret = false;
		if ( args.TryGetValue( "vertices", out var vo ) && vo is List<EgpVertex> vs )
		{
			SetVertices( vs );
			args.Remove( "vertices" );
			ret = true;
		}
		if ( args.ContainsKey( "x" ) || args.ContainsKey( "y" ) || args.ContainsKey( "angle" ) )
		{
			ret = ret || SetPos( ArgNum( args, "x" ) ?? Num( "x" ), ArgNum( args, "y" ) ?? Num( "y" ), ArgNum( args, "angle" ) ?? Num( "angle" ) );
			args.Remove( "x" ); args.Remove( "y" ); args.Remove( "angle" );
			if ( F.ContainsKey( "_x" ) ) { args.Remove( "_x" ); args.Remove( "_y" ); args.Remove( "_angle" ); }
		}
		return ApplyRest( args, ret );
	}

	public override bool SetPos( double? x, double? y, double? angle, double? x2 = null, double? y2 = null )
	{
		double sx = NumOr( "x", 0 ), sy = NumOr( "y", 0 ), sa = NumOr( "angle", 0 );
		x ??= sx; y ??= sy;
		angle = angle == null ? sa : Lua.Mod( angle.Value, 360 );
		if ( sx == x && sy == y && sa == angle ) return false;

		y = Math.Clamp( y.Value, -32768, 32767 );

		var delta = new Ang( 0, sa - angle.Value, 0 );
		var pos = new Vec3( x.Value, y.Value, 0 );
		foreach ( var v in Vertices )
		{
			var (p, _) = SourceMath.LocalToWorld( new Vec3( v.X - sx, v.Y - sy, 0 ), new Ang( 0, 0, 0 ), pos, delta );
			v.X = p.X; v.Y = p.Y;
		}
		F["x"] = x.Value; F["y"] = y.Value; F["angle"] = angle.Value;
		if ( F.ContainsKey( "_x" ) ) { F["_x"] = x.Value; F["_y"] = y.Value; F["_angle"] = angle.Value; }
		return true;
	}

	public override bool Set( string key, object? value )
	{
		if ( key == "vertices" )
		{
			if ( value is not List<EgpVertex> vs ) return false;
			SetVertices( vs );
			return true;
		}
		if ( key == "x" ) return SetPos( value as double?, Num( "y" ), Num( "angle" ) );
		if ( key == "y" ) return SetPos( Num( "x" ), value as double?, Num( "angle" ) );
		if ( key == "angle" ) return SetPos( Num( "x" ), Num( "y" ), value as double? );
		if ( F.TryGetValue( key, out var cur ) && cur != null && !Equals( cur, value ) )
		{
			F[key] = value;
			return true;
		}
		return false;
	}

	static bool Ccw( EgpVertex a, EgpVertex b, EgpVertex c ) => (a.X - c.X) * (b.Y - c.Y) - (b.X - c.X) * (a.Y - c.Y) > 0;

	/// <summary>Poly:Contains: the convex polygon test on the global vertices.</summary>
	public static bool PolyContains( EgpObject o, double x, double y )
	{
		var self = (EgpPoly)o;
		if ( self.Vertices.Count < 3 ) return false;
		var point = new EgpVertex( x, y );
		var vertices = EgpOps.GetGlobalVertices( o.Egp!, o )?.Vertices;
		if ( vertices == null || vertices.Count < 3 ) return false;
		Func<EgpVertex, EgpVertex, EgpVertex, bool> inside = Ccw( vertices[0], vertices[1], vertices[2] ) ? Ccw : (a, b, c) => Ccw( b, a, c );
		for ( int i = 0; i < vertices.Count - 1; i++ )
			if ( !inside( vertices[i], vertices[i + 1], point ) ) return false;
		return inside( vertices[^1], vertices[0], point );
	}
}
