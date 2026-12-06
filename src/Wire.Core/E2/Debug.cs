using System;
using System.Collections.Generic;
using System.Text;

namespace Wire.E2;

/// <summary>
/// base/debug.lua Trace. Columns are exclusive at the end: start_col 1, end_col 2 is one character.
/// Mutable like the Lua table (the parser and preprocessor never mutate a shared one on the server).
/// </summary>
public sealed class Trace
{
	public int StartLine, StartCol, EndLine, EndCol;

	/// <summary>True for Trace.new(nil, nil, nil, nil): the Lua table whose four fields are nil (PreProcessor handleIO reads lines[i]/columns[i] past what ParsePorts filled in).</summary>
	public bool Unset { get; private init; }

	public static Trace NilFields() => new( 0, 0, 0, 0 ) { Unset = true };

	public Trace( int startLine, int startCol, int endLine, int endCol )
	{
		StartLine = startLine; StartCol = startCol; EndLine = endLine; EndCol = endCol;
	}

	/// <summary>Trace:stitch(other): from this start to the other's end.</summary>
	public Trace Stitch( Trace other ) => new( StartLine, StartCol, other.EndLine, other.EndCol );

	public override string ToString() => Unset ? throw new InvalidOperationException( "bad argument #2 to 'format' (number expected, got nil)" ) : $"Trace {{ start_col: {StartCol}, end_col: {EndCol}, start_line: {StartLine}, end_line: {EndLine} }}";

	public override bool Equals( object? obj ) => obj is Trace t && t.StartLine == StartLine && t.StartCol == StartCol && t.EndLine == EndLine && t.EndCol == EndCol;
	public override int GetHashCode() => HashCode.Combine( StartLine, StartCol, EndLine, EndCol );
}

/// <summary>A quick fix: replace the text at <see cref="At"/> with <see cref="Replace"/>.</summary>
public sealed record QuickFix( string Replace, Trace At );

/// <summary>base/debug.lua Warning.</summary>
public sealed class E2Warning
{
	public string Message { get; }
	public Trace Trace { get; }
	public IReadOnlyList<QuickFix>? QuickFix { get; }

	public E2Warning( string message, Trace trace, IReadOnlyList<QuickFix>? quickFix = null )
	{
		Message = message; Trace = trace; QuickFix = quickFix;
	}

	/// <summary>Warning:display()</summary>
	public string Display() => $"Warning at line {Trace.StartLine}, char {Trace.StartCol}: {E2Debug.Quote( Message )}";
	public override string ToString() => $"Warning {{ message = {E2Debug.Quote( Message )}, trace = {Trace} }}";
}

/// <summary>base/debug.lua Error. The trace is null for internal errors (Lua runtime errors in the front end).</summary>
public sealed class E2Error
{
	public string Message { get; }
	public Trace? Trace { get; }
	public IReadOnlyList<QuickFix>? QuickFix { get; }

	public E2Error( string message, Trace? trace, IReadOnlyList<QuickFix>? quickFix = null )
	{
		Message = message; Trace = trace; QuickFix = quickFix;
	}

	/// <summary>Error:display()</summary>
	public string Display()
	{
		if ( Trace == null ) return Message;
		var first = Trace.StartLine != Trace.EndLine
			? $"Error from lines {Trace.StartLine} to {Trace.EndLine}"
			: $"Error at line {Trace.StartLine}";
		return $"{first}, chars {Trace.StartCol} to {Trace.EndCol}: {E2Debug.Quote( Message )}";
	}

	public override string ToString() => $"Error {{ message = {E2Debug.Quote( Message )}, trace = {(Trace?.ToString() ?? "nil")} }}";
}

/// <summary>Thrown by the parser (Lua's error(Error.new(...))) and caught by <see cref="Parser.Execute"/>.</summary>
public sealed class E2ParseException : Exception
{
	public E2Error Error { get; }
	public E2ParseException( E2Error error ) : base( error.Message ) => Error = error;
}

public static class E2Debug
{
	/// <summary>
	/// What E2Lib.errorHandler turns a non-E2 Lua error (e.g. indexing nil) into: a message without a trace.
	/// </summary>
	public const string InternalError = "Internal error, see console for more details";

	/// <summary>string.format("%q", s) as LuaJIT 2.1 (lj_strfmt_putquoted).</summary>
	public static string Quote( string s )
	{
		var b = new StringBuilder( s.Length + 2 );
		b.Append( '"' );
		for ( int i = 0; i < s.Length; i++ )
		{
			int c = s[i];
			if ( c == '"' || c == '\\' || c == '\n' ) { b.Append( '\\' ).Append( (char)c ); continue; }
			if ( c < 32 || c == 127 )
			{
				b.Append( '\\' );
				bool nextDigit = i + 1 < s.Length && s[i + 1] >= '0' && s[i + 1] <= '9';
				if ( c >= 100 || nextDigit )
				{
					b.Append( (char)('0' + (c >= 100 ? 1 : 0)) );
					if ( c >= 100 ) c -= 100;
					b.Append( (char)('0' + c / 10) );
				}
				else if ( c >= 10 ) b.Append( (char)('0' + c / 10) );
				b.Append( (char)('0' + c % 10) );
				continue;
			}
			b.Append( (char)c );
		}
		b.Append( '"' );
		return b.ToString();
	}

	/// <summary>E2Lib.limitString(text, length)</summary>
	public static string LimitString( string text, int length ) => text.Length <= length ? text : text.Substring( 0, length ) + "...";

	static bool Ws( char b ) => b == 32 || (b >= 9 && b <= 13);

	/// <summary>WireLib.Trim(line): strips bytes 9-13 and 32 from both ends.</summary>
	public static string Trim( string s )
	{
		int first = 0;
		while ( first < s.Length && Ws( s[first] ) ) first++;
		if ( first == s.Length ) return "";
		int last = s.Length - 1;
		while ( Ws( s[last] ) ) last--;
		return s.Substring( first, last - first + 1 );
	}

	/// <summary>WireLib.TrimLeft(line)</summary>
	public static string TrimLeft( string s )
	{
		for ( int i = 0; i < s.Length; i++ )
			if ( !Ws( s[i] ) ) return s.Substring( i );
		return "";
	}

	/// <summary>WireLib.TrimRight(line)</summary>
	public static string TrimRight( string s )
	{
		int last = s.Length - 1;
		while ( last >= 0 && Ws( s[last] ) ) last--;
		return s.Substring( 0, last + 1 );
	}
}
