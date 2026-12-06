// C# side of the stool differential test: the typed tools of Tools/ToolRegistry in the line format of stools.lua.
using System.Globalization;
using System.Reflection;
using Wire.Tools;

static string Q( string s ) => "\"" + s.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ).Replace( "\n", "\\n" ) + "\"";
static string N( double d ) => double.IsInteger( d ) && Math.Abs( d ) < 1e15 ? ((long)d).ToString( CultureInfo.InvariantCulture ) : d.ToString( "G14", CultureInfo.InvariantCulture ).Replace( "E+", "e+" ).Replace( "E-", "e-" );
static string F( object? v ) => v switch { null => "nil", bool b => b ? "true" : "false", double d => N( d ), int i => N( i ), long l => N( l ), float f => N( f ), string s => Q( s ), _ => "?" };

var argsMode = args.Length > 0 && args[0] == "--args";
foreach ( var name in ToolRegistry.Names )
{
	var t = ToolRegistry.Create( name )!;
	var cvars = t.ClientConVar.OrderBy( k => k.Key, StringComparer.Ordinal ).Select( k => k.Key + "=" + Q( k.Value ) );
	var proxy = DispatchProxy.Create<IToolEnv, EnvProxy>();
	((EnvProxy)(object)proxy).Cv = new ToolConVars( t.ClientConVar );
	t.Env = proxy;
	if ( argsMode )
	{
		try { Console.WriteLine( t.WireClass + "\t" + string.Join( ",", t.GetConVars().Select( kv => kv.Key + (kv.Value is string ? "" : "#n") ) ) ); } catch ( Exception ) { }
		continue;
	}
	string get;
	try { get = string.Join( ";", (t is Wire.WireToolObj { GetConVarsFn: { } raw } wt ? raw( wt ) : t.GetConVars().Values.ToArray()).Select( F ).OrderBy( x => x, StringComparer.Ordinal ) ); if ( get == "" ) get = "-"; }
	catch ( Exception ) { get = "ERR"; }
	Console.WriteLine( string.Join( "\t", t.Mode, "name=" + F( t.DisplayName ), "plural=" + F( t.PluralName ), "class=" + F( t.WireClass ), "cat=" + F( t.Category ), "multi=" + string.Join( ",", t.MultiCategories ?? Array.Empty<string>() ),
		"limit=" + F( t.MaxLimitName ), "max=" + F( t.MaxDefault ), "single=" + F( t.SingleLink ), "linked=" + F( t.SingleLink == null ? null : t.LinkedName ),
		"cvars=" + string.Join( ",", cvars ), "get=" + get ) );
}

public class EnvProxy : DispatchProxy
{
	public ToolConVars Cv = null!;
	protected override object? Invoke( MethodInfo? m, object?[]? args )
	{
		if ( m!.Name == "get_ConVars" ) return Cv;
		return m.ReturnType.IsValueType && m.ReturnType != typeof( void ) ? Activator.CreateInstance( m.ReturnType ) : null;
	}
}
