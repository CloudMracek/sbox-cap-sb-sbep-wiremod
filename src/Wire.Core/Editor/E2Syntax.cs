using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Wire.E2;

namespace Wire.Editor;

public enum HlClass { Plain, Comment, String, Number, Keyword, Directive, Type, Function, Variable, Constant, Operator, PpCommand, NotFound, UserFunction, EventName }

/// <summary>A highlighted range of the script text.</summary>
public readonly record struct HlSpan( int Start, int Length, HlClass Class );

/// <summary>A piece of one line of the script with its class (what the editor paints).</summary>
public readonly record struct HlSegment( string Text, HlClass Class );

/// <summary>An error or warning of the validate button; Line and Col are 1-based (0 when the message has no position).</summary>
public sealed record E2Diagnostic( bool IsError, int Line, int Col, int EndLine, int EndCol, string Message )
{
	public string Display => Line == 0 ? Message : $"Line {Line}, col {Col}: {Message}";
}

/// <summary>
/// The Expression 2 editor's engine-free parts. Highlighting runs the real E2 <see cref="Tokenizer"/> over the script with its comments,
/// strings and @directives blanked out (those are classed here), so keywords, operators, numbers and identifiers are what the
/// parser sees. Validation is the front end (preprocessor, tokenizer, parser) followed by the compiler, as E2Lib.Validate does.
/// </summary>
public static class E2Syntax
{
	static readonly string[] ppCommands = { "ifdef", "ifndef", "else", "endif", "include", "error", "warning" };

	public static List<HlSpan> Highlight( string code )
	{
		var spans = new List<HlSpan>();
		var masked = new StringBuilder( code );
		void Mask( int start, int end, HlClass cls )
		{
			if ( end <= start ) return;
			spans.Add( new HlSpan( start, end - start, cls ) );
			for ( int k = start; k < end; k++ ) if ( masked[k] != '\n' && masked[k] != '\r' ) masked[k] = ' ';
		}

		int i = 0;
		bool lineStart = true;
		while ( i < code.Length )
		{
			char c = code[i];
			if ( c == '\n' ) { lineStart = true; i++; continue; }
			if ( c == ' ' || c == '\t' || c == '\r' ) { i++; continue; }
			bool atStart = lineStart;
			lineStart = false;
			if ( c == '#' )
			{
				if ( i + 1 < code.Length && code[i + 1] == '[' )
				{
					int close = code.IndexOf( "]#", i + 2, StringComparison.Ordinal );
					int end = close < 0 ? code.Length : close + 2;
					Mask( i, end, HlClass.Comment );
					i = end;
					continue;
				}
				int w = i + 1;
				while ( w < code.Length && char.IsLetter( code[w] ) ) w++;
				if ( atStart && ppCommands.Contains( code.Substring( i + 1, w - i - 1 ).ToLowerInvariant() ) )
				{
					Mask( i, w, HlClass.PpCommand );
					i = w;
					continue;
				}
				int eol = code.IndexOf( '\n', i );
				int stop = eol < 0 ? code.Length : eol;
				Mask( i, stop, HlClass.Comment );
				i = stop;
				continue;
			}
			if ( c == '@' && atStart )
			{
				int w = i + 1;
				while ( w < code.Length && ( char.IsLetterOrDigit( code[w] ) || code[w] == '_' ) ) w++;
				Mask( i, w, HlClass.Directive );
				i = w;
				continue;
			}
			if ( c == '"' )
			{
				int j = i + 1;
				while ( j < code.Length && code[j] != '"' ) j += code[j] == '\\' ? 2 : 1;
				int end = Math.Min( j + 1, code.Length );
				Mask( i, end, HlClass.String );
				i = end;
				continue;
			}
			i++;
		}

		var tokens = Tokenizer.Execute( masked.ToString() ).Tokens;
		var userFunctions = UserFunctionNames( tokens );
		var lineOffsets = LineOffsets( code );
		for ( int t = 0; t < tokens.Count; t++ )
		{
			var tok = tokens[t];
			if ( tok.Trace is null ) continue;
			int start = Offset( lineOffsets, tok.Trace.StartLine, tok.Trace.StartCol, code.Length );
			int end = Offset( lineOffsets, tok.Trace.EndLine, tok.Trace.EndCol, code.Length );
			if ( end <= start ) continue;
			var cls = tok.Variant switch
			{
				TokenVariant.Hexadecimal or TokenVariant.Binary or TokenVariant.Decimal or TokenVariant.Quat or TokenVariant.Complex => HlClass.Number,
				TokenVariant.String => HlClass.String,
				TokenVariant.Boolean or TokenVariant.Keyword => HlClass.Keyword,
				TokenVariant.Grammar or TokenVariant.Operator => HlClass.Operator,
				TokenVariant.Constant => HlClass.Constant,
				TokenVariant.Ident or TokenVariant.Discard => HlClass.Variable,
				TokenVariant.LowerIdent => ClassifyLower( tokens, t, userFunctions ),
				_ => HlClass.Plain,
			};
			spans.Add( new HlSpan( start, end - start, cls ) );
		}
		spans.Sort( ( a, b ) => a.Start.CompareTo( b.Start ) );
		return spans;
	}

	static HashSet<string>? knownFunctions;

	/// <summary>Every function and method name of the registry (what the editor paints as a known function).</summary>
	static HashSet<string> KnownFunctions => knownFunctions ??= new HashSet<string>( E2Registry.Standard.Funcs.Values.Where( f => !f.Signature.StartsWith( "op:" ) ).Select( f => f.Name ) );

	static HashSet<string> UserFunctionNames( List<Token> tokens )
	{
		var names = new HashSet<string>();
		for ( int t = 0; t < tokens.Count; t++ )
			if ( tokens[t].Variant == TokenVariant.LowerIdent && t + 1 < tokens.Count && tokens[t + 1].Value is Grammar.LParen && AfterFunctionKeyword( tokens, t ) && tokens[t].Str is { } n ) names.Add( n );
		return names;
	}

	/// <summary>True when the identifier at <paramref name="t"/> is the name in "function [ret] [type:] name(" (only identifiers and ':' between).</summary>
	static bool AfterFunctionKeyword( List<Token> tokens, int t )
	{
		for ( int k = t - 1; k >= 0 && k >= t - 4; k-- )
		{
			var p = tokens[k];
			if ( p.Variant == TokenVariant.Keyword && p.Value is Keyword.Function ) return true;
			if ( p.Variant is TokenVariant.LowerIdent or TokenVariant.Ident || p.Variant == TokenVariant.Operator ) continue;
			return false;
		}
		return false;
	}

	static HlClass ClassifyLower( List<Token> tokens, int t, HashSet<string> userFunctions )
	{
		var name = tokens[t].Str;
		bool call = t + 1 < tokens.Count && tokens[t + 1].Value is Grammar.LParen;
		if ( !call ) return IsType( name ) ? HlClass.Type : HlClass.Variable;
		if ( t > 0 && tokens[t - 1].Variant == TokenVariant.Keyword && tokens[t - 1].Value is Keyword.Event ) return HlClass.EventName;
		if ( name is not null && userFunctions.Contains( name ) ) return HlClass.UserFunction;
		if ( name is not null && ( KnownFunctions.Contains( name ) || E2Registry.Standard.Events.ContainsKey( name ) ) ) return HlClass.Function;
		return IsType( name ) ? HlClass.Type : HlClass.NotFound;
	}

	static bool IsType( string? name ) => name is not null && E2Registry.Standard.TypeId( name.ToUpperInvariant() ) is not null;

	static List<int> LineOffsets( string code )
	{
		var l = new List<int> { 0 };
		for ( int i = 0; i < code.Length; i++ ) if ( code[i] == '\n' ) l.Add( i + 1 );
		return l;
	}

	static int Offset( List<int> lines, int line, int col, int max )
	{
		if ( line < 1 ) return 0;
		if ( line > lines.Count ) return max;
		return Math.Min( lines[line - 1] + col - 1, max );
	}

	/// <summary>The script split into lines, each into classed segments (an unclassed gap is Plain), for painting line by line.</summary>
	public static List<List<HlSegment>> Lines( string code )
	{
		var spans = Highlight( code );
		var result = new List<List<HlSegment>>();
		var cur = new List<HlSegment>();
		int pos = 0;
		void Emit( int start, int end, HlClass cls )
		{
			while ( start < end )
			{
				int nl = code.IndexOf( '\n', start, end - start );
				int stop = nl < 0 ? end : nl;
				var text = code.Substring( start, stop - start ).TrimEnd( '\r' );
				if ( text.Length > 0 ) cur.Add( new HlSegment( text, cls ) );
				if ( nl < 0 ) break;
				result.Add( cur );
				cur = new List<HlSegment>();
				start = nl + 1;
			}
		}
		foreach ( var s in spans )
		{
			if ( s.Start < pos ) continue;
			Emit( pos, s.Start, HlClass.Plain );
			Emit( s.Start, s.Start + s.Length, s.Class );
			pos = s.Start + s.Length;
		}
		Emit( pos, code.Length, HlClass.Plain );
		result.Add( cur );
		// a trailing newline Emit leaves yields the empty last line, matching the line count of code.Split('\n')
		return result;
	}

	/// <summary>The validate button: parse errors and warnings with positions, then compile errors.</summary>
	public static List<E2Diagnostic> Validate( string code )
	{
		var list = new List<E2Diagnostic>();
		var registry = E2Registry.Standard;
		E2ParseResult parsed;
		try { parsed = E2Frontend.Parse( code, registry ); }
		catch ( Exception e ) { list.Add( new E2Diagnostic( true, 0, 0, 0, 0, "Internal parser error: " + e.Message ) ); return list; }

		foreach ( var w in parsed.Warnings ) list.Add( From( false, w.Message, w.Trace ) );
		foreach ( var e in parsed.Errors ) list.Add( From( true, e.Message, e.Trace ) );
		if ( !parsed.Ok || parsed.Ast is null || parsed.Directives is null ) return list;
		if ( parsed.IncludeFiles.Count > 0 ) return list; // includes need the script store; the parser accepted the syntax

		try
		{
			var (ok, _, error, _) = E2Compiler.Execute( registry, parsed.Ast, parsed.Directives, parsed.DeltaVars );
			if ( !ok && error is not null ) list.Add( From( true, error.Message, error.Trace ) );
		}
		catch ( E2CompileException e ) { list.Add( From( true, e.Error.Message, e.Error.Trace ) ); }
		catch ( Exception e ) { list.Add( new E2Diagnostic( true, 0, 0, 0, 0, "Compile failed: " + e.Message ) ); }
		return list;
	}

	static E2Diagnostic From( bool error, string message, Trace? t )
		=> t is null ? new E2Diagnostic( error, 0, 0, 0, 0, message ) : new E2Diagnostic( error, t.StartLine, t.StartCol, t.EndLine, t.EndCol, message );
}
