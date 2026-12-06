// C# side of the gate differential test (see gates.lua): the typed Wire.Core gates on the same fixed inputs, same line format.
using System.Reflection;
using System.Text;
using Wire;
using Wire.Gates;

var nums = new double[] { 0, 1, -1, 0.5, 2, 3, -2.5, 10, 100, -7.25, 1e10, 1e-5, 255, 65536 };
var vecs = new object[] { new Vec3( 0, 0, 0 ), new Vec3( 1, 0, 0 ), new Vec3( 1, 2, 3 ), new Vec3( -1, -2.5, 4 ), new Vec3( 10, 0, -10 ), new Vec3( 0.5, 0.5, 0.5 ), new Vec3( 3, 4, 0 ) };
var angs = new object[] { new Ang( 0, 0, 0 ), new Ang( 90, 0, 0 ), new Ang( 0, 90, 0 ), new Ang( 10, 20, 30 ), new Ang( -45, 180, -90 ), new Ang( 0, 270, 45 ) };
var ents = new object[] { WireEntityRef.Of( Mock.Make<IGameEntity>( 1, true ) ), WireEntityRef.Of( Mock.Make<IGamePlayer>( 2, true ) ), WireEntityRef.Null };
var arrs = new object[] { new List<object?>(), new List<object?> { 1.0, 2.0, 3.0 }, new List<object?> { "a", "bc" }, new List<object?> { new Vec3( 1, 2, 3 ), new Vec3( 0, 0, 0 ) }, new List<object?> { new Ang( 1, 2, 3 ) }, new List<object?> { ((WireEntityRef)ents[0]).Target, WireEntityRef.Null } };
var strs = new[] { "", "a", "abc", "Hello World", "123", "A,b,C", "  x " };

// string.format("%q")
string Q( string s )
{
	var sb = new StringBuilder( "\"" );
	foreach ( var c in s )
		sb.Append( c switch { '"' => "\\\"", '\\' => "\\\\", '\n' => "\\\n", '\r' => "\\r", '\0' => "\\0", _ when c < 32 || c == 127 => "\\" + (int)c, _ => c.ToString() } );
	return sb.Append( '"' ).ToString();
}

string Fmt( object? v ) => v switch
{
	null => "nil",
	double d => Lua.Num( d ),
	int i => Lua.Num( i ),
	bool b => b ? "true" : "false",
	string s => Q( s ),
	Vec3 x => "V(" + Lua.Num( x.X ) + "," + Lua.Num( x.Y ) + "," + Lua.Num( x.Z ) + ")",
	Ang x => "A(" + Lua.Num( x.P ) + "," + Lua.Num( x.Y ) + "," + Lua.Num( x.R ) + ")",
	IWireEntity w => w.IsValid ? "E" + w.EntIndex : "nil",
	WireEntityRef r => r.Target is { IsValid: true } t ? "E" + t.EntIndex : "nil",
	System.Collections.IList l => "{" + string.Join( ",", Enumerable.Range( 1, l.Count ).Select( i => i + "=" + Fmt( l[i - 1] ) ).OrderBy( x => x.Split( '=' )[0], StringComparer.Ordinal ) ) + "}",
	System.Collections.IDictionary d => "{" + string.Join( ",", d.Keys.Cast<object>().Select( k => ( k is double kd ? Lua.Num( kd ) : k.ToString()! ) + "=" + Fmt( d[k] ) ).OrderBy( x => x.Split( '=' )[0], StringComparer.Ordinal ) ) + "}",
	_ => "?",
};

var all = GateActions.All.Values.OrderBy( g => g.Key, StringComparer.Ordinal ).ToList();
var world = new WireWorld();
foreach ( var g in all )
{
	var ts = new List<string>();
	for ( int i = 0; i < g.Inputs.Length; i++ )
		ts.Add( ( g.InputTypes != null && i < g.InputTypes.Length ? g.InputTypes[i] : WireLib.ParsePortName( g.Inputs[i], "NORMAL", null ).Type ).ToUpperInvariant() );
	var pools = new List<object[]>();
	bool ok = true;
	foreach ( var t in ts )
	{
		if ( t == "NORMAL" ) pools.Add( nums.Cast<object>().ToArray() );
		else if ( t == "STRING" ) pools.Add( strs );
		else if ( t == "VECTOR" ) pools.Add( vecs );
		else if ( t == "ANGLE" ) pools.Add( angs );
		else if ( t == "ENTITY" ) pools.Add( ents );
		else if ( t == "ARRAY" ) pools.Add( arrs );
		else { ok = false; break; }
	}
	if ( !ok ) { Console.WriteLine( g.Key + " SKIP " + string.Join( ",", ts ) ); continue; }

	var tuples = new List<object[]>();
	int n = ts.Count;
	if ( n == 0 ) { tuples.Add( Array.Empty<object>() ); }
	else if ( n == 1 ) foreach ( var a in pools[0] ) tuples.Add( new[] { a } );
	else if ( n == 2 ) foreach ( var a in pools[0] ) foreach ( var b in pools[1] ) tuples.Add( new[] { a, b } );
	else for ( int i = 1; i <= 60; i++ )
	{
		var tp = new object[n];
		for ( int j = 1; j <= n; j++ ) { var p = pools[j - 1]; tp[j - 1] = p[( i * 7 + j * 3 ) % p.Length]; }
		tuples.Add( tp );
	}

	var gate = new WireGate( world );
	try { g.Reset?.Invoke( gate ); } catch { }
	foreach ( var a in tuples )
	{
		var sb = new StringBuilder( g.Key + " " + ( a.Length == 0 ? "nil" : string.Join( ",", a.Select( Fmt ) ) ) + " => " );
		object?[]? outs = null; string? err = null;
		try
		{
			if ( g.Outputs != null && g.OutputMulti != null ) outs = g.OutputMulti( gate, a );
			else if ( g.Output != null ) outs = new[] { g.Output( gate, a ) };
			else err = "NOOUT";
		}
		catch ( Exception ex ) { err = "ERR"; if ( Environment.GetEnvironmentVariable( "GATEDUMP_ERR" ) != null ) Console.Error.WriteLine( g.Key + ": " + ex.GetType().Name + " " + ex.Message ); }
		if ( err != null ) sb.Append( err );
		else
		{
			int m = g.Outputs?.Length ?? 1;
			var o = new List<string>();
			for ( int i = 0; i < Math.Max( m, 1 ); i++ ) o.Add( Fmt( i < outs!.Length ? outs[i] : null ) );
			sb.Append( string.Join( ";", o ) );
		}
		string lab = "-";
		if ( g.Label != null )
		{
			object outv;
			if ( g.Outputs != null ) { var d = new Dictionary<string, object?>(); for ( int i = 0; i < g.Outputs.Length; i++ ) d[g.Outputs[i]] = err == null && i < outs!.Length ? outs[i] : null; outv = d; }
			else outv = err == null ? outs![0]! : null!;
			try { lab = Fmt( g.Label( outv, a ) ); } catch { lab = "ERR"; }
		}
		sb.Append( " | " + lab );
		Console.WriteLine( sb );
	}
}


/// <summary>The C# side of the entity mock of gates.lua: values derived from the method name and the entity id by the return type.</summary>
public class Mock : DispatchProxy
{
	public int Id; public bool Valid; public bool IsPhys;
	public static T Make<T>( int id, bool valid, bool phys = false ) where T : class
	{
		var p = Create<T, Mock>();
		var m = (Mock)(object)p; m.Id = id; m.Valid = valid; m.IsPhys = phys;
		return p;
	}
	static int Hash( string name ) { int h = 0; foreach ( var c in name ) h += c; return h; }
	protected override object? Invoke( MethodInfo? m, object?[]? args )
	{
		var name = m!.Name;
		if ( name.StartsWith( "get_" ) ) name = name[4..];
		if ( name == "IsValid" ) return IsPhys ? true : Valid;
		if ( name == "EntIndex" ) return Id;
		if ( name == "ClassName" ) return "prop_physics";
		if ( name == "LuaTypeName" ) return Id == 2 ? "Player" : "Entity";
		if ( name == "GetPhysicsObject" ) return Make<IGamePhysics>( Id, true, true );
		if ( name == "IsPlayer" ) return Id == 2;
		if ( name is "GetVehicle" or "GetActiveWeapon" ) return null;
		var rt = m.ReturnType;
		int h = Hash( name ) + Id;
		if ( rt == typeof( void ) ) return null;
		if ( rt == typeof( bool ) ) return h % 2 == 0;
		if ( rt == typeof( int ) ) return h % 5;
		if ( rt == typeof( double ) ) return ( h % 13 ) * 0.75 + 0.5;
		if ( rt == typeof( string ) ) return "s" + h % 97;
		if ( rt == typeof( Vec3 ) )
		{
			var v = new Vec3( h % 7, h % 5 - 2, h % 3 + 1 );
			return name is "LocalToWorld" or "WorldToLocal" ? (Vec3)args![0]! + v : v;
		}
		if ( rt == typeof( Ang ) )
		{
			var a = new Ang( h % 90, h % 180, h % 30 );
			return name is "LocalToWorldAngles" or "WorldToLocalAngles" ? (Ang)args![0]! + a : a;
		}
		if ( rt == typeof( WireColor ) ) return new WireColor( h % 256, ( h * 3 ) % 256, ( h * 7 ) % 256, 255 );
		if ( rt.IsGenericType && rt.GetGenericTypeDefinition() == typeof( IReadOnlyList<> ) ) return Array.CreateInstance( rt.GetGenericArguments()[0], 0 );
		return rt.IsValueType ? Activator.CreateInstance( rt ) : null;
	}
}
