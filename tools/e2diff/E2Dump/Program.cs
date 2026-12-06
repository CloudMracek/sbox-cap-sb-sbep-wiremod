// Prints the dump format of tools/e2diff/dumplib.lua for the C# E2 front end.
// usage: E2Dump <tokens|parse|pp> <list of files, one per line>
using System.Globalization;
using System.Text;
using Wire.E2;

var mode = args[0];
var lat1 = Encoding.Latin1;
var stdout = new StreamWriter( Console.OpenStandardOutput(), lat1 ) { NewLine = "\n" };

foreach ( var path in File.ReadAllLines( args[1] ) )
{
	if ( path.Length == 0 ) continue;
	var code = lat1.GetString( File.ReadAllBytes( path ) );
	stdout.WriteLine( "## " + path );
	var lines = new List<string>();
	switch ( mode )
	{
		case "tokens": Tokens( code, lines ); break;
		default: throw new Exception( "unknown mode " + mode );
	}
	stdout.WriteLine( string.Join( "\n", lines ) );
}
stdout.Flush();

static string Esc( string s )
{
	var b = new StringBuilder();
	foreach ( var c in s )
		if ( c < 128 && (char.IsLetterOrDigit( c ) || char.IsPunctuation( c ) || char.IsSymbol( c ) || c == ' ') ) b.Append( c );
		else b.Append( $"\\x{(int)c:x2}" );
	return b.ToString();
}
static string Tr( Trace? t ) => t == null ? "nil" : $"{t.StartLine}:{t.StartCol}-{t.EndLine}:{t.EndCol}";
static string Num( double n ) => double.IsNaN( n ) ? "nan" : double.IsPositiveInfinity( n ) ? "inf" : double.IsNegativeInfinity( n ) ? "-inf"
	: DumpFormat.G17( n );
static string Qf( IReadOnlyList<QuickFix>? q ) => q == null ? "" : " qf=" + string.Concat( q.Select( f => $"[{Tr( f.At )} -> {Esc( f.Replace )}]" ) );

static string TokVal( Token t ) => t.Variant switch
{
	TokenVariant.Operator => E2Lexicon.OperatorName( (Operator)t.Value! ) ?? "unknown?!",
	TokenVariant.Keyword => E2Lexicon.KeywordName( (Keyword)t.Value! ),
	TokenVariant.Grammar => E2Lexicon.GrammarName( (Grammar)t.Value! ),
	_ => t.Value switch
	{
		double d => Num( d ),
		bool b => b ? "true" : "false",
		string s => "\"" + Esc( s ) + "\"",
		_ => t.Value?.ToString() ?? "nil",
	},
};
static string TokLine( Token t ) => $"{t.Variant} {TokVal( t )} ws={(t.Whitespaced ? "true" : "false")} @{Tr( t.Trace )}";

static void Tokens( string code, List<string> o )
{
	var (ok, toks, tk) = Tokenizer.Execute( code );
	if ( ok ) foreach ( var t in toks ) o.Add( "T " + TokLine( t ) );
	else foreach ( var e in tk.Errors ) o.Add( $"E {Esc( e.Message )} @{Tr( e.Trace )}" );
	foreach ( var w in tk.Warnings ) o.Add( $"W {Esc( w.Message )} @{Tr( w.Trace )}{Qf( w.QuickFix )}" );
}

static class DumpFormat
{
	/// <summary>printf("%.17g")</summary>
	public static string G17( double n )
	{
		if ( n == 0 ) return 1 / n < 0 ? "-0" : "0";
		var e = n.ToString( "E16", CultureInfo.InvariantCulture ); // d.dddddddddddddddde+XXX
		int exp = int.Parse( e[(e.IndexOf( 'E' ) + 1)..], CultureInfo.InvariantCulture );
		if ( exp < -4 || exp >= 17 )
		{
			var mant = e[..e.IndexOf( 'E' )].TrimEnd( '0' ).TrimEnd( '.' );
			return $"{mant}e{(exp < 0 ? '-' : '+')}{Math.Abs( exp ):00}";
		}
		var f = n.ToString( "F" + Math.Max( 0, 16 - exp ), CultureInfo.InvariantCulture );
		if ( f.Contains( '.' ) ) f = f.TrimEnd( '0' ).TrimEnd( '.' );
		return f;
	}
}
