using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Wire.Zvm;

public sealed class ZvmAsmResult
{
	public double[] Code = Array.Empty<double>();
	public List<string> Errors = new();
	public Dictionary<string, double> Labels = new();
	public bool Ok => Errors.Count == 0;
}

/// <summary>
/// Assembler for low level ZASM (labels, mnemonics with up to two operands, segment prefixes, memory
/// dereference, reg+imm, PORTn, Rn, db/string/alloc/org/offset/define). HL-ZASM is not supported.
/// Produces the variable-size encoding the interpreter in ZvmMachine decodes.
/// </summary>
public static class ZvmAssembler
{
	static readonly string[] GpNames = { "EAX", "EBX", "ECX", "EDX", "ESI", "EDI", "ESP", "EBP" };
	static readonly string[] SegNames = { "CS", "SS", "DS", "ES", "GS", "FS", "KS", "LS" };

	sealed class Operand
	{
		public int Rm;
		public int Seg; // 0 = none, else segment byte
		public string? Expr;
	}

	sealed class Item
	{
		public int Line;
		public double Address;
		public string Kind = ""; // op, data
		public int Opcode;
		public Operand[] Ops = Array.Empty<Operand>();
		public List<string> Data = new();
		public List<string> Strings = new();
		public int Size;
	}

	static int RegIndex( string name, out int kind )
	{
		name = name.ToUpperInvariant();
		kind = 0;
		int i = Array.IndexOf( GpNames, name );
		if ( i >= 0 ) { kind = 1; return i; }
		i = Array.IndexOf( SegNames, name );
		if ( i >= 0 ) { kind = 2; return i; }
		if ( name.Length >= 2 && name[0] == 'R' && int.TryParse( name.AsSpan( 1 ), NumberStyles.None, CultureInfo.InvariantCulture, out int n ) && n >= 0 && n < 32 ) { kind = 3; return n; }
		return -1;
	}

	static int SegByte( string name )
	{
		int i = RegIndex( name, out int kind );
		if ( i < 0 ) return 0;
		return kind == 1 ? 9 + i : kind == 2 ? 1 + i : 17 + i;
	}

	static string StripComments( string s )
	{
		var sb = new StringBuilder();
		bool inStr = false;
		for ( int i = 0; i < s.Length; i++ )
		{
			char c = s[i];
			if ( c == '"' ) inStr = !inStr;
			if ( !inStr && c == '/' && i + 1 < s.Length && s[i + 1] == '/' ) break;
			sb.Append( c );
		}
		return sb.ToString();
	}

	static List<string> SplitTop( string s )
	{
		var r = new List<string>();
		int depth = 0, start = 0;
		bool inStr = false;
		for ( int i = 0; i < s.Length; i++ )
		{
			char c = s[i];
			if ( c == '"' ) inStr = !inStr;
			if ( inStr ) continue;
			if ( c == '(' || c == '[' ) depth++;
			else if ( c == ')' || c == ']' ) depth--;
			else if ( c == ',' && depth == 0 ) { r.Add( s.Substring( start, i - start ).Trim() ); start = i + 1; }
		}
		var last = s.Substring( start ).Trim();
		if ( last.Length > 0 || r.Count > 0 ) r.Add( last );
		return r;
	}

	static Operand ParseOperand( string text )
	{
		var o = new Operand();
		text = text.Trim();
		int colon = text.IndexOf( ':' );
		if ( colon > 0 )
		{
			var head = text.Substring( 0, colon ).Trim();
			int sb = SegByte( head );
			if ( sb != 0 ) { o.Seg = sb; text = text.Substring( colon + 1 ).Trim(); }
		}
		bool deref = false;
		if ( text.StartsWith( "#" ) ) { deref = true; text = text.Substring( 1 ).Trim(); }
		else if ( text.StartsWith( "[" ) && text.EndsWith( "]" ) ) { deref = true; text = text.Substring( 1, text.Length - 2 ).Trim(); }

		if ( !deref && text.StartsWith( "PORT", StringComparison.OrdinalIgnoreCase ) && int.TryParse( text.AsSpan( 4 ), NumberStyles.None, CultureInfo.InvariantCulture, out int port ) )
		{
			o.Rm = 1000 + port; return o;
		}

		// register or register +/- immediate
		int end = 0;
		while ( end < text.Length && char.IsLetterOrDigit( text[end] ) ) end++;
		int reg = end > 0 ? RegIndex( text.Substring( 0, end ), out int kind ) : -1;
		if ( reg >= 0 )
		{
			kind = RegIndex( text.Substring( 0, end ), out kind ) >= 0 ? kind : 0;
			var rest = text.Substring( end ).Trim();
			bool hasImm = rest.Length > 0;
			if ( hasImm && rest[0] != '+' && rest[0] != '-' ) throw new FormatException( "bad operand '" + text + "'" );
			if ( hasImm ) o.Expr = rest[0] == '+' ? rest.Substring( 1 ) : rest;
			if ( kind == 3 )
				o.Rm = ( deref ? ( hasImm ? 2144 : 2080 ) : ( hasImm ? 2176 : 2048 ) ) + reg;
			else if ( kind == 1 )
				o.Rm = deref ? ( hasImm ? 34 : 17 ) + reg : ( hasImm ? 42 : ( o.Seg != 0 ? 26 : 1 ) ) + reg;
			else
			{
				if ( deref || hasImm ) throw new FormatException( "segment register cannot be dereferenced here: '" + text + "'" );
				o.Rm = 9 + reg;
			}
			return o;
		}

		o.Expr = text;
		o.Rm = deref ? 25 : ( o.Seg != 0 ? 50 : 0 );
		return o;
	}

	static bool NeedsImm( int rm ) => rm == 0 || rm == 25 || ( rm >= 34 && rm <= 50 ) || ( rm >= 2144 && rm < 2208 && rm != 0 && false );

	static bool HasImmField( int rm ) => rm == 0 || rm == 25 || ( rm >= 34 && rm <= 50 );

	public static ZvmAsmResult Assemble( string source, double origin = 0 )
	{
		var res = new ZvmAsmResult();
		var items = new List<Item>();
		var defines = new Dictionary<string, string>();
		// strip block comments
		var sbSrc = new StringBuilder();
		for ( int i = 0; i < source.Length; i++ )
		{
			if ( source[i] == '/' && i + 1 < source.Length && source[i + 1] == '*' )
			{
				int e = source.IndexOf( "*/", i + 2, StringComparison.Ordinal );
				int stop = e < 0 ? source.Length : e + 2;
				for ( int k = i; k < stop; k++ ) if ( source[k] == '\n' ) sbSrc.Append( '\n' );
				i = stop - 1;
			}
			else sbSrc.Append( source[i] );
		}
		var lines = sbSrc.ToString().Replace( "\r", "" ).Split( '\n' );
		double pc = origin, off = 0;
		var labels = res.Labels;

		for ( int ln = 0; ln < lines.Length; ln++ )
		{
			var line = StripComments( lines[ln] ).Trim();
			int lineNo = ln + 1;
			try
			{
				// labels
				while ( true )
				{
					int c = line.IndexOf( ':' );
					if ( c <= 0 ) break;
					var name = line.Substring( 0, c ).Trim();
					if ( !IsIdent( name ) || SegByte( name ) != 0 && !LooksLikeLabel( line, c ) ) break;
					if ( labels.ContainsKey( name ) ) { res.Errors.Add( $"line {lineNo}: duplicate label '{name}'" ); }
					labels[name] = pc + off;
					line = line.Substring( c + 1 ).Trim();
				}
				if ( line.Length == 0 ) continue;

				int sp = 0;
				while ( sp < line.Length && !char.IsWhiteSpace( line[sp] ) ) sp++;
				var word = line.Substring( 0, sp );
				var args = line.Substring( sp ).Trim();
				var lw = word.ToLowerInvariant();

				if ( lw == "define" )
				{
					var a = SplitTop( args );
					if ( a.Count == 1 ) { int s2 = a[0].IndexOfAny( new[] { ' ', '\t' } ); a = new List<string> { a[0].Substring( 0, s2 ), a[0].Substring( s2 + 1 ).Trim() }; }
					defines[a[0].Trim()] = a[1];
					continue;
				}
				if ( lw == "org" ) { pc = EvalNow( args, labels, defines ); off = 0; items.Add( new Item { Line = lineNo, Kind = "org", Address = pc } ); continue; }
				if ( lw == "offset" ) { off = EvalNow( args, labels, defines ) - pc; continue; }
				if ( lw == "alloc" )
				{
					var a = SplitTop( args );
					var it = new Item { Line = lineNo, Address = pc, Kind = "data" };
					int count = (int)EvalNow( a[0], labels, defines );
					for ( int i = 0; i < count; i++ ) it.Data.Add( a.Count > 1 ? a[1] : "0" );
					it.Size = count; pc += count; items.Add( it ); continue;
				}
				if ( lw == "db" || lw == "string" )
				{
					var it = new Item { Line = lineNo, Address = pc, Kind = "data" };
					foreach ( var a in SplitTop( args ) )
					{
						if ( a.Length >= 2 && a[0] == '"' && a[a.Length - 1] == '"' )
						{
							foreach ( char ch in a.Substring( 1, a.Length - 2 ) ) it.Data.Add( ( (int)ch ).ToString( CultureInfo.InvariantCulture ) );
							if ( lw == "string" ) it.Data.Add( "0" );
						}
						else it.Data.Add( a );
					}
					it.Size = it.Data.Count; pc += it.Size; items.Add( it ); continue;
				}

				string mn = lw == "end" ? "end" : word;
				ZvmOp info;
				if ( lw == "end" ) info = new ZvmOp( "CPU", 0, "END", 0 );
				else if ( !ZvmOpcodes.TryByName( mn, out info ) ) { res.Errors.Add( $"line {lineNo}: unknown instruction '{word}'" ); continue; }
				var parts = args.Length == 0 ? new List<string>() : SplitTop( args );
				if ( parts.Count != info.Operands ) { res.Errors.Add( $"line {lineNo}: '{word}' takes {info.Operands} operand(s), got {parts.Count}" ); continue; }
				var ins = new Item { Line = lineNo, Address = pc, Kind = "op", Opcode = info.Opcode, Ops = new Operand[parts.Count] };
				for ( int i = 0; i < parts.Count; i++ ) ins.Ops[i] = ParseOperand( ApplyDefines( parts[i], defines ) );
				int size = 1;
				if ( ins.Ops.Length > 0 ) size++;
				foreach ( var o in ins.Ops ) if ( o.Seg != 0 ) size++;
				foreach ( var o in ins.Ops ) if ( HasImmField( o.Rm ) ) size++;
				ins.Size = size; pc += size; items.Add( ins );
			}
			catch ( Exception ex ) when ( ex is FormatException || ex is ArgumentOutOfRangeException || ex is IndexOutOfRangeException )
			{
				res.Errors.Add( $"line {lineNo}: {ex.Message}" );
			}
		}

		if ( res.Errors.Count > 0 ) return res;

		var code = new List<double>();
		double baseAddr = origin;
		foreach ( var it in items )
		{
			try
			{
				if ( it.Kind == "org" ) { while ( baseAddr + code.Count < it.Address ) code.Add( 0 ); continue; }
				if ( it.Kind == "data" )
				{
					foreach ( var d in it.Data ) code.Add( Eval( d, labels, defines ) );
					continue;
				}
				double op = it.Opcode;
				if ( it.Ops.Length > 0 && it.Ops[0].Seg != 0 ) op += 1000;
				if ( it.Ops.Length > 1 && it.Ops[1].Seg != 0 ) op += 10000;
				code.Add( op );
				if ( it.Ops.Length > 0 ) code.Add( it.Ops[0].Rm + ( it.Ops.Length > 1 ? it.Ops[1].Rm * 10000.0 : 0 ) );
				foreach ( var o in it.Ops ) if ( o.Seg != 0 ) code.Add( o.Seg );
				foreach ( var o in it.Ops ) if ( HasImmField( o.Rm ) ) code.Add( o.Expr == null ? 0 : Eval( o.Expr, labels, defines ) );
			}
			catch ( FormatException ex ) { res.Errors.Add( $"line {it.Line}: {ex.Message}" ); }
		}
		res.Code = code.ToArray();
		return res;
	}

	static bool LooksLikeLabel( string line, int colon ) => false;

	static bool IsIdent( string s )
	{
		if ( s.Length == 0 || !( char.IsLetter( s[0] ) || s[0] == '_' ) ) return false;
		foreach ( char c in s ) if ( !( char.IsLetterOrDigit( c ) || c == '_' ) ) return false;
		return true;
	}

	static string ApplyDefines( string s, Dictionary<string, string> defines )
	{
		if ( defines.Count == 0 ) return s;
		var sb = new StringBuilder();
		int i = 0;
		while ( i < s.Length )
		{
			if ( char.IsLetter( s[i] ) || s[i] == '_' )
			{
				int j = i;
				while ( j < s.Length && ( char.IsLetterOrDigit( s[j] ) || s[j] == '_' ) ) j++;
				var id = s.Substring( i, j - i );
				sb.Append( defines.TryGetValue( id, out var v ) ? "(" + v + ")" : id );
				i = j;
			}
			else sb.Append( s[i++] );
		}
		return sb.ToString();
	}

	static double EvalNow( string expr, Dictionary<string, double> labels, Dictionary<string, string> defines ) => Eval( expr, labels, defines );

	static double Eval( string expr, Dictionary<string, double> labels, Dictionary<string, string> defines )
	{
		var p = new ExprParser( ApplyDefines( expr, defines ), labels );
		var v = p.ParseExpr();
		p.ExpectEnd();
		return v;
	}

	sealed class ExprParser
	{
		readonly string s; int i; readonly Dictionary<string, double> labels;
		public ExprParser( string s, Dictionary<string, double> labels ) { this.s = s; this.labels = labels; }
		void Ws() { while ( i < s.Length && char.IsWhiteSpace( s[i] ) ) i++; }
		public void ExpectEnd() { Ws(); if ( i < s.Length ) throw new FormatException( "unexpected '" + s.Substring( i ) + "'" ); }
		public double ParseExpr()
		{
			double v = Term();
			while ( true )
			{
				Ws();
				if ( i < s.Length && s[i] == '+' ) { i++; v += Term(); }
				else if ( i < s.Length && s[i] == '-' ) { i++; v -= Term(); }
				else return v;
			}
		}
		double Term()
		{
			double v = Unary();
			while ( true )
			{
				Ws();
				if ( i < s.Length && s[i] == '*' ) { i++; v *= Unary(); }
				else if ( i < s.Length && s[i] == '/' ) { i++; v /= Unary(); }
				else return v;
			}
		}
		double Unary()
		{
			Ws();
			if ( i < s.Length && s[i] == '-' ) { i++; return -Unary(); }
			if ( i < s.Length && s[i] == '+' ) { i++; return Unary(); }
			return Atom();
		}
		double Atom()
		{
			Ws();
			if ( i >= s.Length ) throw new FormatException( "missing value" );
			char c = s[i];
			if ( c == '(' ) { i++; var v = ParseExpr(); Ws(); if ( i >= s.Length || s[i] != ')' ) throw new FormatException( "missing )" ); i++; return v; }
			if ( c == '\'' && i + 2 < s.Length && s[i + 2] == '\'' ) { var v = s[i + 1]; i += 3; return v; }
			if ( char.IsDigit( c ) || c == '.' )
			{
				int st = i;
				if ( c == '0' && i + 1 < s.Length && ( s[i + 1] == 'x' || s[i + 1] == 'X' ) )
				{
					i += 2; int hs = i;
					while ( i < s.Length && Uri.IsHexDigit( s[i] ) ) i++;
					return (double)long.Parse( s.AsSpan( hs, i - hs ), NumberStyles.HexNumber, CultureInfo.InvariantCulture );
				}
				while ( i < s.Length && ( char.IsDigit( s[i] ) || s[i] == '.' || ( ( s[i] == 'e' || s[i] == 'E' ) && i + 1 < s.Length && ( char.IsDigit( s[i + 1] ) || s[i + 1] == '-' ) ) || ( ( s[i] == '-' ) && ( s[i - 1] == 'e' || s[i - 1] == 'E' ) ) ) ) i++;
				return double.Parse( s.AsSpan( st, i - st ), NumberStyles.Float, CultureInfo.InvariantCulture );
			}
			if ( char.IsLetter( c ) || c == '_' )
			{
				int st = i;
				while ( i < s.Length && ( char.IsLetterOrDigit( s[i] ) || s[i] == '_' ) ) i++;
				var id = s.Substring( st, i - st );
				if ( labels.TryGetValue( id, out var lv ) ) return lv;
				throw new FormatException( "unknown symbol '" + id + "'" );
			}
			throw new FormatException( "unexpected '" + c + "'" );
		}
	}
}
