// Prints the dump format of tools/e2diff/dumplib.lua for the C# E2 front end.
// usage: E2Dump <tokens|parse|pp> <list of files, one per line>
using System.Globalization;
using System.Text;
using Wire.E2;

var mode = args[0];
E2Registry? compRegistry = null;
var lat1 = Encoding.Latin1;
var stdout = new StreamWriter( Console.OpenStandardOutput(), lat1 ) { NewLine = "\n" };

if ( mode == "ext" ) { Ext( stdout ); stdout.Flush(); return; }
if ( mode == "call" ) { Call( stdout, args[1] ); stdout.Flush(); return; }

foreach ( var path in File.ReadAllLines( args[1] ) )
{
	if ( path.Length == 0 ) continue;
	var code = lat1.GetString( File.ReadAllBytes( path ) );
	stdout.WriteLine( "## " + path );
	var lines = new List<string>();
	switch ( mode )
	{
		case "tokens": Tokens( code, lines ); break;
		case "parse": Parse( code, lines ); break;
		case "front": Front( code, lines ); break;
		case "comp": Comp( code, lines, compRegistry ??= E2Registry.CreateStandard() ); break;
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
static string Tr( Trace? t ) => t == null ? "nil" : t.Unset ? "partial(nil,nil,nil,nil)" : $"{t.StartLine}:{t.StartCol}-{t.EndLine}:{t.EndCol}";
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

static string OpName( Operator o ) => "op:" + (E2Lexicon.OperatorName( o ) ?? "?");
static string Tk( Token? t ) => t == null ? "nil" : "<" + TokLine( t ) + ">";
static string L( IEnumerable<string> xs ) => "{" + string.Join( ", ", xs ) + "}";
static string Params( List<Parameter> ps ) => L( ps.Select( p => "{name=" + Tk( p.Name ) + (p.Type != null ? ", type=" + Tk( p.Type ) : "") + ", variadic=" + (p.Variadic ? "true" : "false") + "}" ) );
static string Idx( List<Wire.E2.Index> ix ) => L( ix.Select( i => $"{{{N( i.Key )}, {Tk( i.Type )}, @{Tr( i.Trace )}}}" ) );
static string Q( string x ) => "\"" + Esc( x ) + "\"";

static string N( Node? n )
{
	if ( n == null ) return "nil";
	string body = n switch
	{
		BlockNode b => L( b.Stmts.Select( N ) ),
		IfNode i => L( i.Chain.Select( c => $"{{{N( c.Cond )}, {N( c.Block )}}}" ) ),
		WhileNode w => $"{{{N( w.Cond )}, {N( w.Block )}, {(w.IsDoWhile ? "true" : "false")}}}",
		ForNode f => $"{{{Tk( f.Var )}, {N( f.Start )}, {N( f.Stop )}, {N( f.Step )}, {N( f.Block )}}}",
		ForeachNode f => $"{{{Tk( f.Key )}, {Tk( f.KeyType )}, {Tk( f.Value )}, {Tk( f.ValueType )}, {N( f.Table )}, {N( f.Block )}}}",
		SimpleNode => "nil",
		ReturnNode r => N( r.Expr ),
		IncDecNode i => Tk( i.Var ),
		CompoundArithmeticNode c => $"{{{Tk( c.Var )}, {OpName( c.Op )}, {N( c.Expr )}}}",
		AssignmentNode a => $"{{{Tk( a.Local )}, {L( a.Targets.Select( t => $"{{{Tk( t.Ident )}, {Idx( t.Indices )}, @{Tr( t.Trace )}}}" ) )}, {N( a.Value )}}}",
		ConstNode c => $"{{{Tk( c.Name )}, {N( c.Value )}}}",
		SwitchNode sw => $"{{{N( sw.Expr )}, {L( sw.Cases.Select( c => $"{{{N( c.Expr )}, {N( c.Block )}}}" ) )}, {N( sw.Default )}}}",
		FunctionNode f => $"{{{Tk( f.ReturnType )}, {Tk( f.MetaType )}, {Tk( f.Name )}, {Params( f.Parameters )}, {N( f.Block )}}}",
		IncludeNode i => Q( i.Path ),
		TryNode t => $"{{{N( t.TryBlock )}, {Tk( t.ErrIdent )}, {Tk( t.ErrType )}, {N( t.CatchBlock )}}}",
		EventNode e => $"{{{Tk( e.Name )}, {Params( e.Parameters )}, {N( e.Block )}}}",
		TernaryNode t => $"{{{N( t.Cond )}, {N( t.IfTrue )}, {N( t.IfFalse )}}}",
		DefaultNode d => $"{{{N( d.Cond )}, {N( d.Rhs )}}}",
		BinaryNode b => $"{{{N( b.Lhs )}, {OpName( b.Op )}, {N( b.Rhs )}}}",
		UnaryOpNode u => $"{{{OpName( u.Op )}, {N( u.Expr )}}}",
		MethodCallNode m => $"{{{N( m.Expr )}, {Tk( m.Method )}, {L( m.Args.Select( N ) )}}}",
		IndexNode i => $"{{{N( i.Expr )}, {Idx( i.Indices )}}}",
		CallNode c => $"{{{Tk( c.Name )}, {L( c.Args.Select( N ) )}}}",
		DynCallNode d => $"{{{N( d.Expr )}, {L( d.Args.Select( N ) )}, {Tk( d.ReturnType )}}}",
		UnaryWireNode u => $"{{{OpName( u.Op )}, {Tk( u.Ident )}}}",
		CollectionNode c => c.Values != null ? L( c.Values.Select( N ) ) : L( c.Pairs!.Select( p => $"{{{N( p.Key )}, {N( p.Value )}}}" ) ),
		LambdaNode l => $"{{{Params( l.Parameters )}, {N( l.Block )}}}",
		LiteralNode l => $"{{{Q( l.Type )}, {(l.Value switch { double d => Num( d ), string str => Q( str ), double[] arr => L( arr.Select( Num ) ), _ => "?" })}}}",
		IdentNode i => Tk( i.Token ),
		_ => "?" + n.GetType().Name,
	};
	return $"({n.Variant} @{Tr( n.Trace )} {body})";
}

static void Msgs( List<string> o, string kind, IEnumerable<(string Message, Trace? Trace, IReadOnlyList<QuickFix>? Qf)> ms )
{
	foreach ( var m in ms ) o.Add( $"{kind} {Esc( m.Message )} @{Tr( m.Trace )}{Qf( m.Qf )}" );
}
static IEnumerable<(string, Trace?, IReadOnlyList<QuickFix>?)> Ws( IEnumerable<E2Warning> w ) => w.Select( x => (x.Message, (Trace?)x.Trace, x.QuickFix) );
static IEnumerable<(string, Trace?, IReadOnlyList<QuickFix>?)> Es( IEnumerable<E2Error> w ) => w.Select( x => (x.Message, x.Trace, x.QuickFix) );

static void Parse( string code, List<string> o )
{
	var (ok, toks, tk) = Tokenizer.Execute( code );
	if ( !ok ) { o.Add( "tokenizer failed" ); return; }
	ParseStage( toks, o );
}

static void ParseStage( List<Token> toks, List<string> o )
{
	var (pok, ast, err, p) = Parser.Execute( toks );
	Msgs( o, "W", Ws( p.Warnings ) );
	if ( pok )
	{
		o.Add( "AST " + N( ast ) );
		o.Add( "DELTA " + string.Join( ",", p.DeltaVars.OrderBy( x => x, StringComparer.Ordinal ) ) );
		o.Add( "INCLUDE " + string.Join( ",", p.IncludeFiles ) );
	}
	else Msgs( o, "E", Es( new[] { err! } ) );
}

static void IoDump( string name, IODirective io, List<string> o )
{
	var types = io.Types.Select( t => t ?? "nil" );
	o.Add( $"D {name} names=[{string.Join( ",", io.Names )}] types=[{string.Join( ",", types )}]" );
	var desc = new List<string>();
	if ( io.Descriptions != null )
		for ( int i = 0; i < io.Descriptions.Count; i++ ) if ( io.Descriptions[i] != null ) desc.Add( $"{i + 1}={Esc( io.Descriptions[i]! )}" );
	o.Add( $"D {name} desc=[{string.Join( ",", desc )}]" );
	o.Add( $"D {name} lookup=[{string.Join( ",", io.Lookup.OrderBy( k => k.Key, StringComparer.Ordinal ).Select( k => k.Key + "=" + k.Value ) )}]" );
	o.Add( $"D {name} traces=[{string.Join( ",", io.Traces.OrderBy( k => k.Key, StringComparer.Ordinal ).Select( k => k.Key + "=" + Tr( k.Value ) ) )}]" );
}

static void Front( string code, List<string> o )
{
	var (ppok, dirs, processed, pp) = PreProcessor.Execute( code, new FrontRegistry() );
	Msgs( o, "W", Ws( pp.Warnings ) );
	if ( !ppok ) { Msgs( o, "E", Es( pp.Errors ) ); return; }
	o.Add( $"D name={(dirs.Name == null ? "nil" : Q( dirs.Name ))} model={(dirs.Model == null ? "nil" : Q( dirs.Model ))} strict={(dirs.Strict ? "true" : "false")} autoupdate={(dirs.Autoupdate ? "true" : "false")} trigger={(dirs.TriggerAll == null ? "nil" : dirs.TriggerAll.Value ? "true" : "false")} [{string.Join( ",", dirs.TriggerNames.OrderBy( x => x, StringComparer.Ordinal ) )}]" );
	IoDump( "inputs", dirs.Inputs, o ); IoDump( "outputs", dirs.Outputs, o ); IoDump( "persist", dirs.Persist, o );
	o.Add( "CODE " + Esc( processed ) );
	var (ok, toks, tk) = Tokenizer.Execute( processed );
	Msgs( o, "W", Ws( tk.Warnings ) );
	if ( !ok ) { Msgs( o, "E", Es( tk.Errors ) ); return; }
	ParseStage( toks, o );
}

// What tools/e2diff/comp_part.lua dumps: the whole chain (preprocessor, tokenizer, parser, compiler) against the full registry.
static void Comp( string code, List<string> o, E2Registry registry )
{
	var (ppok, dirs, processed, _) = PreProcessor.Execute( code, registry );
	if ( !ppok ) return;
	var (ok, toks, _) = Tokenizer.Execute( processed );
	if ( !ok ) return;
	var (pok, ast, _, p) = Parser.Execute( toks );
	if ( !pok ) return;
	var (cok, _, err, inst) = E2Compiler.Execute( registry, (BlockNode)ast!, dirs, p.DeltaVars, new() );
	var ws = new List<string>(); Msgs( ws, "W", Ws( inst.Warnings ) ); ws.Sort( StringComparer.Ordinal ); o.AddRange( ws ); // sorted, as in comp_part.lua
	if ( !cok ) { Msgs( o, "E", Es( new[] { err! } ) ); return; }
	o.Add( "OK globals=[" + string.Join( ",", inst.GlobalVars.OrderBy( v => v.Key, StringComparer.Ordinal ).Select( v => v.Key + ":" + v.Value.Type ) ) + "]" );
	foreach ( var (name, sigs) in inst.UserFunctions.OrderBy( f => f.Key, StringComparer.Ordinal ) )
		o.Add( "FN " + name + " " + string.Join( ";", sigs.OrderBy( s => s.Key, StringComparer.Ordinal ).Select( s => s.Key + "->" + (s.Value.Ret ?? "nil") ) ) );
	foreach ( var (meta, byName) in inst.UserMethods.OrderBy( m => m.Key, StringComparer.Ordinal ) )
		foreach ( var (name, sigs) in byName.OrderBy( f => f.Key, StringComparer.Ordinal ) )
			o.Add( "METHOD " + meta + ":" + name + " " + string.Join( ";", sigs.OrderBy( s => s.Key, StringComparer.Ordinal ).Select( s => s.Key + "->" + (s.Value.Ret ?? "nil") ) ) );
	o.Add( "EVENTS " + string.Join( ",", inst.RegisteredEvents.Keys.OrderBy( k => k, StringComparer.Ordinal ) ) );
}

// What tools/e2diff/lua_ext.lua dumps for the original extensions: types, then function/operator signatures.
static void Ext( StreamWriter o )
{
	var r = E2Registry.CreateStandard();
	var rows = new List<string>();
	foreach ( var t in r.Types.OrderBy( t => t.Name.ToUpperInvariant(), StringComparer.Ordinal ) )
		rows.Add( $"TYPE {t.Name.ToUpperInvariant()} {t.Id}" );
	foreach ( var f in r.Funcs.Values.OrderBy( f => f.Signature, StringComparer.Ordinal ) )
	{
		var at = new List<string>();
		if ( f.Attrs.Deprecated != null ) at.Add( "deprecated=" + (f.Attrs.Deprecated is string ds ? ds : "true") );
		if ( f.Attrs.Legacy ) at.Add( "legacy=true" ); else at.Add( "legacy=false" );
		if ( f.Attrs.Nodiscard ) at.Add( "nodiscard=true" );
		if ( f.Attrs.Noreturn ) at.Add( "noreturn=true" );
		rows.Add( $"FUNC {f.Signature} ret={f.Ret} cost={(f.Cost.HasValue ? Num( f.Cost.Value ) : "nil")} ext={(string.IsNullOrEmpty( f.Extension ) ? "nil" : f.Extension)} args={(f.ArgNames == null ? "-" : string.Join( ",", f.ArgNames ))} attrs={string.Join( ",", at )}" );
	}
	o.WriteLine( string.Join( "\n", rows ) );
}

// The C# side of tools/e2diff/call_part.lua: runs the cases of gen_cases.py through the registry and prints the same line format.
static void Call( StreamWriter o, string casefile )
{
	var reg = E2Registry.CreateStandard();
	static string NumFmt( double x )
	{
		if ( double.IsNaN( x ) ) return "nan";
		if ( double.IsPositiveInfinity( x ) ) return "inf";
		if ( double.IsNegativeInfinity( x ) ) return "-inf";
		var e = x.ToString( "E11", CultureInfo.InvariantCulture ); // d.ddddddddddddE+XXX
		var i = e.IndexOf( 'E' );
		int ex = int.Parse( e[(i + 1)..], CultureInfo.InvariantCulture );
		var m = e[..i];
		if ( x == 0 && double.IsNegative( x ) && !m.StartsWith( "-" ) ) m = "-" + m;
		return $"{m}e{(ex < 0 ? '-' : '+')}{Math.Abs( ex ):00}";
	}
	static string Hex( string s ) => string.Concat( s.Select( c => ((int)c & 255).ToString( "x2" ) ) );
	static string Fmt( string ty, object? v )
	{
		switch ( ty )
		{
			case "n": return v is double d ? NumFmt( d ) : "!" + v?.GetType().Name;
			case "s": return v is string s ? "x" + Hex( s ) : "!" + v?.GetType().Name;
			case "v": return v is Wire.Vec3 vv ? $"v[{NumFmt( vv.X )},{NumFmt( vv.Y )},{NumFmt( vv.Z )}]" : "!" + v?.GetType().Name;
			case "a": return v is Wire.Ang aa ? $"a[{NumFmt( aa.P )},{NumFmt( aa.Y )},{NumFmt( aa.R )}]" : "!" + v?.GetType().Name;
			case "r":
				if ( v is not List<object?> l ) return "!" + v?.GetType().Name;
				if ( l.Count > 10000 ) return "r[too long: " + l.Count + "]";
				return "r[" + string.Join( ",", l.Select( e => e is double ed ? "n" + NumFmt( ed ) : e is string es ? "s" + Hex( es ) : e == null ? "?nil" : e is double[] ? "?table" : e is Wire.Vec3 ? "?Vector" : e is Wire.Ang ? "?Angle" : "?" + e.GetType().Name ) ) + "]";
			default:
				if ( v is not double[] arr ) return "!" + v?.GetType().Name;
				return "[" + string.Join( ",", arr.Select( NumFmt ) ) + "]";
		}
	}
	static List<string> Tokens( string p )
	{
		var r = new List<string>();
		for ( int i = 0; i < p.Length; ) { if ( p[i] == 'x' ) { r.Add( p.Substring( i, 3 ) ); i += 3; } else { r.Add( p[i].ToString() ); i++; } }
		return r;
	}
	static double[] Nums( string t ) => t.Split( ',', StringSplitOptions.RemoveEmptyEntries ).Select( x => x switch { "nan" => double.NaN, "inf" => double.PositiveInfinity, "-inf" => double.NegativeInfinity, _ => double.Parse( x, CultureInfo.InvariantCulture ) } ).ToArray();
	static string Unhex( string h ) { var sb = new StringBuilder(); for ( int i = 0; i + 1 < h.Length; i += 2 ) sb.Append( (char)Convert.ToInt32( h.Substring( i, 2 ), 16 ) ); return sb.ToString(); }
	static object? Parse( string a )
	{
		switch ( a[0] )
		{
			case 'x': return Unhex( a[1..] );
			case 'v': { var n = Nums( a[2..^1] ); return new Wire.Vec3( (float)n[0], (float)n[1], (float)n[2] ); } // GMod Vector/Angle hold 32-bit floats
			case 'a': { var n = Nums( a[2..^1] ); return new Wire.Ang( (float)n[0], (float)n[1], (float)n[2] ); }
			case '[': return Nums( a[1..^1] );
			case 'r':
				var l = new List<object?>();
				foreach ( var item in a[2..^1].Split( ',', StringSplitOptions.RemoveEmptyEntries ) ) l.Add( item[0] == 's' ? Unhex( item[1..] ) : Nums( item[1..] )[0] );
				return l;
			default: return Nums( a )[0];
		}
	}
	foreach ( var line in File.ReadAllLines( casefile, Encoding.Latin1 ) )
	{
		var tab = line.IndexOf( '\t' );
		if ( tab < 0 ) continue;
		var sig = line[..tab]; var argstr = line[(tab + 1)..];
		var f = reg.Funcs[sig];
		var ps = sig[(sig.IndexOf( '(' ) + 1)..^1];
		var colon = ps.IndexOf( ':' );
		var types = Tokens( colon >= 0 ? ps[..colon] + ps[(colon + 1)..] : ps );
		var raw = types.Count == 0 ? new string[0] : argstr.Split( ';' );
		var args = raw.Select( Parse ).ToArray();
		string status, res = "";
		try
		{
			var ctx = new E2Context( reg ) { Strict = Environment.GetEnvironmentVariable( "E2DIFF_STRICT" ) == "1" };
			try { reg.CallHook( "construct", ctx ); } catch ( Exception ) { }
			try { reg.CallHook( "preexecute", ctx ); } catch ( Exception ) { }
			object? r = f.Op != null ? f.Op( ctx, args, types.ToArray() ) : "NOOP";
			status = "OK"; res = string.IsNullOrEmpty( f.Ret ) ? "void" : Fmt( f.Ret, r );
		}
		catch ( Exception ex ) { status = "ERR"; res = ex.Message.Split( '\n' )[0]; }
		o.WriteLine( string.Join( "\t", sig, argstr, status, res, string.Join( ";", args.Select( ( a, i ) => Fmt( types[i], a ) ) ) ) );
	}
}

sealed class FrontRegistry : IE2Registry
{
	static readonly Dictionary<string, string> Types = new()
	{
		["NORMAL"] = "n", ["STRING"] = "s", ["ENTITY"] = "e", ["VECTOR"] = "v", ["VECTOR2"] = "xv2", ["VECTOR4"] = "xv4",
		["ANGLE"] = "a", ["TABLE"] = "t", ["ARRAY"] = "r", ["QUATERNION"] = "q", ["COMPLEX"] = "c", ["MATRIX"] = "m",
		["MATRIX2"] = "xm2", ["MATRIX4"] = "xm4", ["WIRELINK"] = "xwl", ["RANGER"] = "xrd", ["BONE"] = "b",
		["DAMAGE"] = "xdm", ["EFFECT"] = "xef", ["GTABLE"] = "xgt", ["EGPOBJECT"] = "xeo", ["USERCMD"] = "xuc",
		["MOVEDATA"] = "xmv", ["FUNCTION"] = "f", ["COLLISION"] = "xcd",
	};
	public string? TypeId( string upperName ) => Types.TryGetValue( upperName, out var id ) ? id : null;
	public bool HasFunction( string signature ) => signature is "print(...)" or "pos(e:)" or "entity()";
	public bool IsValidModel( string model ) => false;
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

