using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Wire.Gmod;

namespace Wire.Cap.Stargate;

/// <summary>
/// What a client knows of one scripted entity of a gate or DHD (the entity itself or a prop the Lua made for it): the state GMod networks for an
/// entity (class, model, skin, colour, material, render mode, the parent and the pose relative to it, the networked variables NWInt / NWBool /
/// NWEntity ... and the keyvalues the map or the Lua gave it). The text form is what the engine layer replicates to every machine
/// (<see cref="GateHost.Snapshot"/> writes it, <see cref="GateClient"/> reads it).
/// GAP: GMod's own network tables do this for a dedicated server; the shim has none, so the state is written out here, on the names the
/// Entity members have in the Lua (GetModel, GetSkin, GetColor, GetNWBool ...).
/// </summary>
public sealed class PartState
{
	/// <summary>EntIndex of a scripted prop (positive); the engine entity of a gate or DHD is <c>-(EntIndex + 1)</c>; 0 is none.</summary>
	public int Id, Parent;
	public string Class = "", Model = "", Material = "";
	public int Skin, RenderMode;
	public bool NoDraw;
	/// <summary>Fire("SetAnimation", name) of the prop: the sequence and the count of starts.</summary>
	public string Anim = "";
	public int AnimSeq;
	public WireColor Color = new( 255, 255, 255, 255 );
	/// <summary>The pose relative to the parent (the world pose of a part without one).</summary>
	public Vec3 Pos;
	public Ang Ang;
	public readonly SortedDictionary<string, string> KeyValues = new( StringComparer.Ordinal );
	/// <summary>Networked variables: key, then the typed text of the value ("b1", "i5", "d1.5", "sText", "v1,2,3", "e-5", "n").</summary>
	public readonly SortedDictionary<string, string> Nw = new( StringComparer.Ordinal );

	/// <summary>The id a networked entity reference of the shim travels as.</summary>
	public static int RefId( Entity? e, Func<Entity, bool> isRoot )
	{
		if ( e == null || !e.IsValid() ) return 0;
		if ( e.Backing == null ) return e.EntIndex();
		return isRoot( e ) ? RootId( e ) : 0;
	}

	public static int RootId( Entity e ) => -( e.EntIndex() + 1 );

	public static PartState Of( Entity e, int id, int parent, Func<Entity, bool> isRoot )
	{
		var s = new PartState { Id = id, Parent = parent, Class = e.GetClass(), Model = e.GetModel(), Material = e.GetMaterial(), Skin = e.GetSkin(), RenderMode = e.GetRenderMode(), NoDraw = e.NoDraw, Color = e.GetColor(), Anim = e.AnimName, AnimSeq = e.AnimSeq };
		// the engine entity of a device is placed by the engine on every machine: its pose is not part of the state
		if ( e.Backing != null ) { s.Pos = Vec3.Zero; s.Ang = new Ang( 0, 0, 0 ); }
		else if ( parent != 0 ) { var l = e.LocalPose(); s.Pos = l.Pos; s.Ang = l.Ang; }
		else { s.Pos = e.GetPos(); s.Ang = e.GetAngles(); }
		foreach ( var (k, v) in e.KeyValues ) s.KeyValues[k] = v;
		foreach ( var (k, v) in e.NWVars ) s.Nw[k] = EncodeNw( v, isRoot );
		return s;
	}

	static string D( double d ) => d.ToString( "R", CultureInfo.InvariantCulture );
	static double P( string s ) => double.Parse( s, NumberStyles.Float, CultureInfo.InvariantCulture );

	static string EncodeNw( object? v, Func<Entity, bool> isRoot ) => v switch
	{
		null => "n",
		bool b => b ? "b1" : "b0",
		int i => "i" + i.ToString( CultureInfo.InvariantCulture ),
		double d => "d" + D( d ),
		string s => "s" + s,
		Vec3 p => "v" + D( p.X ) + "," + D( p.Y ) + "," + D( p.Z ),
		Entity e => "e" + RefId( e, isRoot ).ToString( CultureInfo.InvariantCulture ),
		_ => "n",
	};

	/// <summary>The value of a networked variable as the Lua reads it; entity references are looked up by <paramref name="byId"/>.</summary>
	public static object? DecodeNw( string t, Func<int, Entity?> byId )
	{
		if ( t.Length == 0 ) return null;
		var body = t.Substring( 1 );
		switch ( t[0] )
		{
			case 'b': return body == "1";
			case 'i': return int.Parse( body, CultureInfo.InvariantCulture );
			case 'd': return P( body );
			case 's': return body;
			case 'v': { var c = body.Split( ',' ); return new Vec3( P( c[0] ), P( c[1] ), P( c[2] ) ); }
			case 'e': return byId( int.Parse( body, CultureInfo.InvariantCulture ) );
			default: return null;
		}
	}

	static string Esc( string s ) => s.Replace( "%", "%25" ).Replace( "\t", "%09" ).Replace( "\n", "%0A" ).Replace( "\u0001", "%01" ).Replace( "\u0002", "%02" );
	static string Unesc( string s ) => s.Replace( "%01", "\u0001" ).Replace( "%02", "\u0002" ).Replace( "%0A", "\n" ).Replace( "%09", "\t" ).Replace( "%25", "%" );

	/// <summary>One line, tab separated; equal states give equal text (the engine layer diffs by it).</summary>
	public string Encode()
	{
		var sb = new StringBuilder();
		void F( string s ) { sb.Append( Esc( s ) ).Append( '\t' ); }
		F( Id.ToString( CultureInfo.InvariantCulture ) ); F( Parent.ToString( CultureInfo.InvariantCulture ) ); F( Class ); F( Model ); F( Material );
		F( Skin.ToString( CultureInfo.InvariantCulture ) ); F( RenderMode.ToString( CultureInfo.InvariantCulture ) ); F( NoDraw ? "1" : "0" );
		F( D( Color.R ) + "," + D( Color.G ) + "," + D( Color.B ) + "," + D( Color.A ) );
		F( D( Pos.X ) + "," + D( Pos.Y ) + "," + D( Pos.Z ) ); F( D( Ang.P ) + "," + D( Ang.Y ) + "," + D( Ang.R ) );
		sb.Append( string.Join( "\u0001", KeyValues.Select( kv => Esc( kv.Key ) + "\u0002" + Esc( kv.Value ) ) ) ).Append( '\t' );
		sb.Append( string.Join( "\u0001", Nw.Select( kv => Esc( kv.Key ) + "\u0002" + Esc( kv.Value ) ) ) ).Append( '\t' );
		F( Anim ); sb.Append( AnimSeq.ToString( CultureInfo.InvariantCulture ) );
		return sb.ToString();
	}

	public static PartState Decode( string line )
	{
		var f = line.Split( '\t' );
		var c = f[8].Split( ',' ).Select( P ).ToArray(); var p = f[9].Split( ',' ).Select( P ).ToArray(); var a = f[10].Split( ',' ).Select( P ).ToArray();
		var s = new PartState
		{
			Id = int.Parse( f[0], CultureInfo.InvariantCulture ), Parent = int.Parse( f[1], CultureInfo.InvariantCulture ), Class = Unesc( f[2] ), Model = Unesc( f[3] ), Material = Unesc( f[4] ),
			Skin = int.Parse( f[5], CultureInfo.InvariantCulture ), RenderMode = int.Parse( f[6], CultureInfo.InvariantCulture ), NoDraw = f[7] == "1",
			Anim = Unesc( f[13] ), AnimSeq = int.Parse( f[14], CultureInfo.InvariantCulture ),
			Color = new WireColor( c[0], c[1], c[2], c[3] ), Pos = new Vec3( p[0], p[1], p[2] ), Ang = new Ang( a[0], a[1], a[2] ),
		};
		foreach ( var kv in f[11].Split( '\u0001', StringSplitOptions.RemoveEmptyEntries ) ) { var k = kv.Split( '\u0002' ); s.KeyValues[Unesc( k[0] )] = Unesc( k[1] ); }
		foreach ( var kv in f[12].Split( '\u0001', StringSplitOptions.RemoveEmptyEntries ) ) { var k = kv.Split( '\u0002' ); s.Nw[Unesc( k[0] )] = Unesc( k[1] ); }
		return s;
	}

	public static List<PartState> DecodeAll( string text ) => text.Split( '\n', StringSplitOptions.RemoveEmptyEntries ).Select( Decode ).ToList();
}
