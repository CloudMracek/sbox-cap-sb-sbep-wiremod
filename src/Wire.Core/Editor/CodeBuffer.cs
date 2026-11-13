using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Wire.Editor;

/// <summary>A position in the text, zero based row and column.</summary>
public readonly record struct TextPos( int Row, int Col ) : IComparable<TextPos>
{
	public int CompareTo( TextPos o ) => Row != o.Row ? Row.CompareTo( o.Row ) : Col.CompareTo( o.Col );
	public static bool operator <( TextPos a, TextPos b ) => a.CompareTo( b ) < 0;
	public static bool operator >( TextPos a, TextPos b ) => a.CompareTo( b ) > 0;
	public static bool operator <=( TextPos a, TextPos b ) => a.CompareTo( b ) <= 0;
	public static bool operator >=( TextPos a, TextPos b ) => a.CompareTo( b ) >= 0;
}

/// <summary>A coloured piece of one line.</summary>
public readonly record struct LineRun( int Start, int Length, HlClass Class );

/// <summary>Options of the editor's find and replace window (the find tab's check boxes of texteditor.lua).</summary>
public sealed class FindOptions
{
	public bool IgnoreCase = true;
	public bool WholeWord;
	public bool UsePatterns;
	public bool WrapAround = true;
	public bool Down = true;
}

/// <summary>
/// The text model of the Expression 2 editor (WireTextEditor of texteditor.lua without the vgui): lines, caret and selection, the
/// editing commands with the editor's rules (auto indent, 4 space tabs, 4 space backspace, block comments), undo and redo, find and
/// replace, bracket matching and the per line highlight runs. Everything is engine-free so it can be tested.
/// </summary>
public sealed class CodeBuffer
{
	public const int TabWidth = 4;
	readonly List<string> lines = new() { "" };
	string? cachedText;
	int desiredCol = -1;

	public TextPos Caret { get; private set; }
	public TextPos Anchor { get; private set; }
	/// <summary>Counts every change of the text (not of the caret).</summary>
	public int Version { get; private set; }
	/// <summary>Counts every change of text, caret or selection (what the view repaints on).</summary>
	public int StateVersion { get; private set; }
	public bool AutoIndent { get; set; } = true;

	public int LineCount => lines.Count;
	public string Line( int row ) => lines[Math.Clamp( row, 0, lines.Count - 1 )];
	public bool HasSelection => Caret != Anchor;
	public IReadOnlyList<string> Lines => lines;

	public string Text
	{
		get => cachedText ??= string.Join( "\n", lines );
		set => Load( value );
	}

	public int Length => Text.Length;

	public CodeBuffer( string text = "" ) { Load( text ); }

	/// <summary>Replaces everything, forgetting undo history.</summary>
	public void Load( string text )
	{
		lines.Clear();
		lines.AddRange( Normalize( text ).Split( '\n' ) );
		Caret = Anchor = default;
		undo.Clear(); redo.Clear(); lastKind = null;
		Touch( true );
	}

	static string Normalize( string? text ) => ( text ?? "" ).Replace( "\r\n", "\n" ).Replace( '\r', '\n' ).Replace( "\t", new string( ' ', TabWidth ) );

	void Touch( bool text )
	{
		if ( text ) { Version++; cachedText = null; runs = null; }
		StateVersion++;
	}

	// ---- positions ----

	public TextPos Clamp( TextPos p )
	{
		int r = Math.Clamp( p.Row, 0, lines.Count - 1 );
		return new TextPos( r, Math.Clamp( p.Col, 0, lines[r].Length ) );
	}

	public TextPos End => new( lines.Count - 1, lines[^1].Length );

	public int OffsetOf( TextPos p )
	{
		p = Clamp( p );
		int o = 0;
		for ( int i = 0; i < p.Row; i++ ) o += lines[i].Length + 1;
		return o + p.Col;
	}

	public TextPos PosOf( int offset )
	{
		for ( int i = 0; i < lines.Count; i++ )
		{
			if ( offset <= lines[i].Length ) return new TextPos( i, Math.Max( offset, 0 ) );
			offset -= lines[i].Length + 1;
		}
		return End;
	}

	public (TextPos Start, TextPos End) Selection => Caret < Anchor ? (Caret, Anchor) : (Anchor, Caret);

	public string GetText( TextPos a, TextPos b )
	{
		if ( b < a ) (a, b) = (b, a);
		a = Clamp( a ); b = Clamp( b );
		if ( a.Row == b.Row ) return lines[a.Row].Substring( a.Col, b.Col - a.Col );
		var sb = new StringBuilder();
		sb.Append( lines[a.Row].AsSpan( a.Col ) );
		for ( int r = a.Row + 1; r < b.Row; r++ ) sb.Append( '\n' ).Append( lines[r] );
		sb.Append( '\n' ).Append( lines[b.Row].AsSpan( 0, b.Col ) );
		return sb.ToString();
	}

	public string SelectedText => HasSelection ? GetText( Caret, Anchor ) : "";

	// ---- caret ----

	public void SetCaret( TextPos p, bool extend = false, bool keepDesired = false )
	{
		p = Clamp( p );
		Caret = p;
		if ( !extend ) Anchor = p;
		if ( !keepDesired ) desiredCol = -1;
		lastKind = null;
		Touch( false );
	}

	public void SetSelection( TextPos anchor, TextPos caret )
	{
		Anchor = Clamp( anchor ); Caret = Clamp( caret ); desiredCol = -1; lastKind = null; Touch( false );
	}

	public void SelectAll() { Anchor = default; Caret = End; desiredCol = -1; lastKind = null; Touch( false ); }

	public void GotoLine( int line1, int col1 = 1 ) => SetCaret( new TextPos( line1 - 1, col1 - 1 ) );

	static bool IsWord( char c ) => char.IsLetterOrDigit( c ) || c == '_';

	/// <summary>The start and end of the word under a position (a run of the same kind: word, space or punctuation).</summary>
	public (TextPos Start, TextPos End) WordAt( TextPos p )
	{
		p = Clamp( p );
		var s = lines[p.Row];
		if ( s.Length == 0 ) return (p, p);
		int i = Math.Min( p.Col, s.Length - 1 );
		if ( p.Col >= s.Length || ( p.Col > 0 && !IsWord( s[i] ) && IsWord( s[p.Col - 1] ) ) ) i = Math.Max( p.Col - 1, 0 );
		bool w = IsWord( s[i] ), sp = s[i] == ' ';
		bool Same( char c ) => w ? IsWord( c ) : sp ? c == ' ' : !IsWord( c ) && c != ' ';
		int a = i, b = i + 1;
		while ( a > 0 && Same( s[a - 1] ) ) a--;
		while ( b < s.Length && Same( s[b] ) ) b++;
		return (new TextPos( p.Row, a ), new TextPos( p.Row, b ));
	}

	public void SelectWord( TextPos p ) { var (a, b) = WordAt( p ); SetSelection( a, b ); }
	public void SelectLine( int row ) { row = Math.Clamp( row, 0, lines.Count - 1 ); SetSelection( new TextPos( row, 0 ), row + 1 < lines.Count ? new TextPos( row + 1, 0 ) : new TextPos( row, lines[row].Length ) ); }

	public TextPos WordLeft( TextPos p )
	{
		p = Clamp( p );
		if ( p.Col == 0 ) return p.Row > 0 ? new TextPos( p.Row - 1, lines[p.Row - 1].Length ) : p;
		var s = lines[p.Row];
		int i = p.Col;
		while ( i > 0 && s[i - 1] == ' ' ) i--;
		if ( i == 0 ) return new TextPos( p.Row, 0 );
		bool w = IsWord( s[i - 1] );
		while ( i > 0 && s[i - 1] != ' ' && IsWord( s[i - 1] ) == w ) i--;
		return new TextPos( p.Row, i );
	}

	public TextPos WordRight( TextPos p )
	{
		p = Clamp( p );
		var s = lines[p.Row];
		if ( p.Col >= s.Length ) return p.Row + 1 < lines.Count ? new TextPos( p.Row + 1, 0 ) : p;
		int i = p.Col;
		bool w = IsWord( s[i] );
		if ( s[i] != ' ' ) while ( i < s.Length && s[i] != ' ' && IsWord( s[i] ) == w ) i++;
		while ( i < s.Length && s[i] == ' ' ) i++;
		return new TextPos( p.Row, i );
	}

	TextPos Step( TextPos p, int delta )
	{
		while ( delta > 0 )
		{
			if ( p.Col < lines[p.Row].Length ) p = new TextPos( p.Row, p.Col + 1 );
			else if ( p.Row + 1 < lines.Count ) p = new TextPos( p.Row + 1, 0 );
			else break;
			delta--;
		}
		while ( delta < 0 )
		{
			if ( p.Col > 0 ) p = new TextPos( p.Row, p.Col - 1 );
			else if ( p.Row > 0 ) p = new TextPos( p.Row - 1, lines[p.Row - 1].Length );
			else break;
			delta++;
		}
		return p;
	}

	public void MoveLeft( bool shift, bool ctrl )
	{
		if ( HasSelection && !shift ) { SetCaret( Selection.Start ); return; }
		SetCaret( ctrl ? WordLeft( Caret ) : Step( Caret, -1 ), shift );
	}

	public void MoveRight( bool shift, bool ctrl )
	{
		if ( HasSelection && !shift ) { SetCaret( Selection.End ); return; }
		SetCaret( ctrl ? WordRight( Caret ) : Step( Caret, 1 ), shift );
	}

	public void MoveVertical( int rows, bool shift )
	{
		int want = desiredCol >= 0 ? desiredCol : Caret.Col;
		int r = Caret.Row + rows;
		if ( r < 0 ) { SetCaret( new TextPos( 0, 0 ), shift ); desiredCol = want; return; }
		if ( r >= lines.Count ) { SetCaret( End, shift ); desiredCol = want; return; }
		SetCaret( new TextPos( r, Math.Min( want, lines[r].Length ) ), shift, true );
		desiredCol = want;
	}

	/// <summary>Home: first non blank character, then the line start (texteditor.lua KEY_HOME).</summary>
	public void Home( bool shift )
	{
		var s = lines[Caret.Row];
		int first = 0;
		while ( first < s.Length && s[first] == ' ' ) first++;
		SetCaret( new TextPos( Caret.Row, Caret.Col == first ? 0 : first ), shift );
	}

	public void EndOfLine( bool shift ) => SetCaret( new TextPos( Caret.Row, lines[Caret.Row].Length ), shift );
	public void DocumentStart( bool shift ) => SetCaret( default, shift );
	public void DocumentEnd( bool shift ) => SetCaret( End, shift );

	// ---- editing ----

	readonly record struct Snapshot( string[] Lines, TextPos Caret, TextPos Anchor );
	readonly List<Snapshot> undo = new();
	readonly List<Snapshot> redo = new();
	string? lastKind;
	const int MaxUndo = 300;

	public bool CanUndo => undo.Count > 0;
	public bool CanRedo => redo.Count > 0;

	Snapshot Take() => new( lines.ToArray(), Caret, Anchor );

	/// <summary>Records an undo step; a run of the same <paramref name="kind"/> of typing is one step.</summary>
	void Record( string? kind )
	{
		if ( kind != null && kind == lastKind ) return;
		undo.Add( Take() );
		if ( undo.Count > MaxUndo ) undo.RemoveAt( 0 );
		redo.Clear();
		lastKind = kind;
	}

	public void Undo()
	{
		if ( undo.Count == 0 ) return;
		redo.Add( Take() );
		Restore( undo[^1] ); undo.RemoveAt( undo.Count - 1 );
	}

	public void Redo()
	{
		if ( redo.Count == 0 ) return;
		undo.Add( Take() );
		Restore( redo[^1] ); redo.RemoveAt( redo.Count - 1 );
	}

	void Restore( Snapshot s )
	{
		lines.Clear(); lines.AddRange( s.Lines );
		Caret = s.Caret; Anchor = s.Anchor; lastKind = null; desiredCol = -1;
		Touch( true );
	}

	/// <summary>Replaces the range with text (no undo record); returns the position after the inserted text.</summary>
	TextPos Splice( TextPos a, TextPos b, string text )
	{
		if ( b < a ) (a, b) = (b, a);
		a = Clamp( a ); b = Clamp( b );
		var ins = Normalize( text ).Split( '\n' );
		string head = lines[a.Row].Substring( 0, a.Col ), tail = lines[b.Row].Substring( b.Col );
		lines.RemoveRange( a.Row, b.Row - a.Row + 1 );
		TextPos end;
		if ( ins.Length == 1 ) { lines.Insert( a.Row, head + ins[0] + tail ); end = new TextPos( a.Row, head.Length + ins[0].Length ); }
		else
		{
			var block = new List<string> { head + ins[0] };
			for ( int i = 1; i < ins.Length - 1; i++ ) block.Add( ins[i] );
			block.Add( ins[^1] + tail );
			lines.InsertRange( a.Row, block );
			end = new TextPos( a.Row + ins.Length - 1, ins[^1].Length );
		}
		Touch( true );
		return end;
	}

	/// <summary>Replaces the selection (or inserts at the caret) with the text.</summary>
	public void Insert( string text, string? kind = null )
	{
		if ( text.Length == 0 && !HasSelection ) return;
		Record( kind );
		var (a, b) = Selection;
		var p = Splice( a, b, text );
		Caret = Anchor = p; desiredCol = -1;
		Touch( false );
	}

	/// <summary>A typed character (a run of typing is one undo step).</summary>
	public void Type( char c ) => Insert( c.ToString(), HasSelection ? null : char.IsWhiteSpace( c ) ? "space" : "type" );

	public void Paste( string text ) => Insert( text );

	/// <summary>Enter: keeps the indent of the line, one more after an unclosed '{' (the auto indent option).</summary>
	public void Newline()
	{
		var before = lines[Caret.Row].Substring( 0, Math.Min( Caret.Col, lines[Caret.Row].Length ) );
		int diff = 0;
		while ( diff < before.Length && before[diff] == ' ' ) diff++;
		var indent = new string( ' ', diff / TabWidth * TabWidth );
		if ( AutoIndent )
		{
			var stripped = Regex.Replace( before, "\"[^\"]*\"", "" );
			int depth = 0;
			foreach ( var c in stripped ) { if ( c == '{' ) depth++; else if ( c == '}' && depth > 0 ) depth--; }
			if ( depth > 0 ) indent += new string( ' ', TabWidth );
		}
		Insert( "\n" + indent, "newline" );
		lastKind = null;
	}

	public void Backspace( bool ctrl )
	{
		if ( HasSelection ) { Insert( "" ); return; }
		if ( Caret.Row == 0 && Caret.Col == 0 ) return;
		TextPos to;
		if ( ctrl ) to = WordLeft( Caret );
		else
		{
			var before = lines[Caret.Row].Substring( 0, Caret.Col );
			to = before.Length > 0 && Caret.Col % TabWidth == 0 && before.All( c => c == ' ' ) ? new TextPos( Caret.Row, Caret.Col - TabWidth ) : Step( Caret, -1 );
		}
		Record( "backspace" );
		Caret = Anchor = Splice( to, Caret, "" ); desiredCol = -1;
		Touch( false );
	}

	public void DeleteForward( bool ctrl )
	{
		if ( HasSelection ) { Insert( "" ); return; }
		if ( Caret.Row == lines.Count - 1 && Caret.Col >= lines[Caret.Row].Length ) return;
		TextPos to;
		if ( ctrl ) to = WordRight( Caret );
		else
		{
			var s = lines[Caret.Row];
			bool block = Caret.Col % TabWidth == 0 && s.Length >= Caret.Col + TabWidth && s.Substring( Caret.Col, TabWidth ) == new string( ' ', TabWidth );
			to = block ? new TextPos( Caret.Row, Caret.Col + TabWidth ) : Step( Caret, 1 );
		}
		Record( "delete" );
		var c = Caret;
		Splice( c, to, "" );
		Caret = Anchor = c; desiredCol = -1;
		Touch( false );
	}

	/// <summary>The Tab key: spaces up to the next tab stop, or indent every selected line; shift outdents.</summary>
	public void Tab( bool shift )
	{
		if ( HasSelection && Selection.Start.Row != Selection.End.Row || HasSelection && shift ) { Indent( shift ); return; }
		if ( shift )
		{
			var s = lines[Caret.Row];
			int n = 0;
			while ( n < TabWidth && n < Caret.Col && s[Caret.Col - 1 - n] == ' ' ) n++;
			if ( n == 0 ) return;
			Record( "tab" );
			Caret = Anchor = Splice( new TextPos( Caret.Row, Caret.Col - n ), Caret, "" ); lastKind = null;
			Touch( false );
			return;
		}
		Insert( new string( ' ', TabWidth - Caret.Col % TabWidth ), "tab" );
		lastKind = null;
	}

	/// <summary>Indents (or outdents) every line the selection touches, keeping the selection (EDITOR:Indent).</summary>
	public void Indent( bool outdent )
	{
		var (a, b) = Selection;
		int last = b.Row;
		if ( b.Col == 0 && b.Row > a.Row ) last--;
		Record( null );
		var anchor = Anchor; var caret = Caret;
		for ( int r = a.Row; r <= last; r++ )
		{
			var s = lines[r];
			if ( outdent )
			{
				int n = 0;
				while ( n < TabWidth && n < s.Length && s[n] == ' ' ) n++;
				lines[r] = s.Substring( n );
				if ( anchor.Row == r ) anchor = new TextPos( r, Math.Max( 0, anchor.Col - n ) );
				if ( caret.Row == r ) caret = new TextPos( r, Math.Max( 0, caret.Col - n ) );
			}
			else if ( s.Length > 0 )
			{
				lines[r] = "    " + s;
				if ( anchor.Row == r ) anchor = new TextPos( r, anchor.Col + TabWidth );
				if ( caret.Row == r ) caret = new TextPos( r, caret.Col + TabWidth );
			}
		}
		Anchor = anchor; Caret = caret; lastKind = null;
		Touch( true );
	}

	/// <summary>Ctrl+K / Ctrl+Shift+K: wraps the selection in a block comment (#[ ]#) or removes it; with no selection the line is toggled with '#'.</summary>
	public void CommentSelection( bool remove )
	{
		if ( !HasSelection )
		{
			var s = lines[Caret.Row];
			Record( null );
			lines[Caret.Row] = remove ? ( s.StartsWith( "#" ) ? s.Substring( 1 ) : s ) : "#" + s;
			Caret = Anchor = new TextPos( Caret.Row, Math.Max( 0, Caret.Col + ( remove ? -1 : 1 ) ) );
			Touch( true );
			return;
		}
		var (a, b) = Selection;
		var str = GetText( a, b );
		if ( remove )
		{
			if ( str.Length >= 4 && str.StartsWith( "#[" ) && str.EndsWith( "]#" ) )
			{
				Record( null );
				var end = Splice( a, b, str.Substring( 2, str.Length - 4 ) );
				SetSelectionRaw( a, end );
			}
			return;
		}
		Record( null );
		var e = Splice( a, b, "#[" + str + "]#" );
		SetSelectionRaw( a, e );
	}

	void SetSelectionRaw( TextPos anchor, TextPos caret ) { Anchor = anchor; Caret = caret; desiredCol = -1; lastKind = null; Touch( false ); }

	public void DuplicateLine()
	{
		Record( null );
		if ( HasSelection )
		{
			var (a, b) = Selection; var s = GetText( a, b );
			var oldCaret = Caret; var oldAnchor = Anchor;
			Splice( b, b, s );
			Caret = oldCaret; Anchor = oldAnchor;
		}
		else
		{
			int r = Caret.Row;
			lines.Insert( r + 1, lines[r] );
			Caret = Anchor = new TextPos( r + 1, Caret.Col );
			Touch( true );
		}
		Touch( false );
	}

	/// <summary>Ctrl+L: removes the current line and returns it (the caller puts it on the clipboard unless shift).</summary>
	public string DeleteLine()
	{
		int r = Caret.Row;
		var text = lines[r];
		Record( null );
		if ( lines.Count == 1 ) lines[0] = "";
		else lines.RemoveAt( r );
		Caret = Anchor = new TextPos( Math.Min( r, lines.Count - 1 ), 0 );
		Touch( true );
		return text + "\n";
	}

	public string Cut()
	{
		if ( !HasSelection ) return "";
		var t = SelectedText;
		Insert( "" );
		return t;
	}

	// ---- find / replace ----

	Regex? Build( string pattern, FindOptions o )
	{
		if ( pattern.Length == 0 ) return null;
		try
		{
			var p = o.UsePatterns ? pattern : Regex.Escape( pattern );
			if ( o.WholeWord ) p = @"(?<![A-Za-z0-9_])(?:" + p + @")(?![A-Za-z0-9_])";
			return new Regex( p, ( o.IgnoreCase ? RegexOptions.IgnoreCase : RegexOptions.None ) | RegexOptions.CultureInvariant | RegexOptions.Multiline );
		}
		catch ( ArgumentException ) { return null; }
	}

	/// <summary>Finds the next (or previous) match from the selection, selecting it.</summary>
	public bool Find( string pattern, FindOptions o )
	{
		var rx = Build( pattern, o );
		if ( rx is null ) return false;
		var text = Text;
		var (a, b) = Selection;
		int from = OffsetOf( o.Down ? b : a );
		Match? m = null;
		if ( o.Down )
		{
			m = rx.Match( text, from );
			if ( !m.Success && o.WrapAround ) m = rx.Match( text, 0 );
		}
		else
		{
			var all = rx.Matches( text ).Where( x => x.Index + x.Length <= from && x.Length > 0 ).ToList();
			if ( all.Count > 0 ) m = all[^1];
			else if ( o.WrapAround ) { var every = rx.Matches( text ); if ( every.Count > 0 ) m = every[^1]; }
		}
		if ( m is null || !m.Success ) return false;
		SetSelection( PosOf( m.Index ), PosOf( m.Index + m.Length ) );
		return true;
	}

	public bool SelectionMatches( string pattern, FindOptions o )
	{
		var rx = Build( pattern, o );
		if ( rx is null || !HasSelection ) return false;
		var s = SelectedText;
		var m = rx.Match( Text, OffsetOf( Selection.Start ) );
		return m.Success && m.Index == OffsetOf( Selection.Start ) && m.Length == s.Length;
	}

	/// <summary>Replaces the selected match (when it is one) and moves on to the next match.</summary>
	public bool Replace( string pattern, string replacement, FindOptions o )
	{
		if ( SelectionMatches( pattern, o ) ) Insert( o.UsePatterns ? Build( pattern, o )!.Replace( SelectedText, replacement ) : replacement );
		return Find( pattern, o );
	}

	public int ReplaceAll( string pattern, string replacement, FindOptions o )
	{
		var rx = Build( pattern, o );
		if ( rx is null ) return 0;
		int count = rx.Matches( Text ).Count( m => m.Length > 0 );
		if ( count == 0 ) return 0;
		var result = rx.Replace( Text, o.UsePatterns ? replacement : replacement.Replace( "$", "$$" ) );
		Record( null );
		var caret = Caret;
		Splice( default, End, result );
		Caret = Anchor = Clamp( caret ); lastKind = null;
		Touch( false );
		return count;
	}

	// ---- highlighting and brackets ----

	List<LineRun>[]? runs;
	List<HlSpan>? spans;

	/// <summary>The classed runs of a line (computed for the whole text once per change).</summary>
	public IReadOnlyList<LineRun> RunsFor( int row )
	{
		if ( runs is null ) Highlight();
		return row >= 0 && row < runs!.Length ? runs[row] : Array.Empty<LineRun>();
	}

	void Highlight()
	{
		var text = Text;
		try { spans = E2Syntax.Highlight( text ); }
		catch ( Exception ) { spans = new List<HlSpan>(); }
		runs = new List<LineRun>[lines.Count];
		for ( int i = 0; i < runs.Length; i++ ) runs[i] = new List<LineRun>();
		var starts = new int[lines.Count];
		for ( int i = 1; i < lines.Count; i++ ) starts[i] = starts[i - 1] + lines[i - 1].Length + 1;
		foreach ( var s in spans )
		{
			if ( s.Class == HlClass.Plain ) continue;
			int row = Array.BinarySearch( starts, s.Start );
			if ( row < 0 ) row = ~row - 1;
			int pos = s.Start, end = s.Start + s.Length;
			while ( pos < end && row < lines.Count )
			{
				int lineEnd = starts[row] + lines[row].Length;
				int stop = Math.Min( end, lineEnd );
				if ( stop > pos ) runs[row].Add( new LineRun( pos - starts[row], stop - pos, s.Class ) );
				pos = lineEnd + 1; row++;
			}
		}
	}

	/// <summary>The class of the character at a position (Plain where nothing is highlighted).</summary>
	public HlClass ClassAt( TextPos p )
	{
		foreach ( var r in RunsFor( p.Row ) ) if ( p.Col >= r.Start && p.Col < r.Start + r.Length ) return r.Class;
		return HlClass.Plain;
	}

	static readonly string OpenBrackets = "{[(", CloseBrackets = "}])";

	/// <summary>The brackets to mark next to the caret: the one left of it (else right of it) and its partner, outside strings and comments.</summary>
	public (TextPos A, TextPos B)? BracketMatch()
	{
		foreach ( var col in new[] { Caret.Col - 1, Caret.Col } )
		{
			if ( col < 0 || col >= lines[Caret.Row].Length ) continue;
			var p = new TextPos( Caret.Row, col );
			char c = lines[p.Row][col];
			int open = OpenBrackets.IndexOf( c ), close = CloseBrackets.IndexOf( c );
			if ( open < 0 && close < 0 ) continue;
			if ( ClassAt( p ) is HlClass.Comment or HlClass.String ) continue;
			var match = open >= 0 ? Scan( p, c, CloseBrackets[open], true ) : Scan( p, c, OpenBrackets[close], false );
			if ( match is { } m ) return (p, m);
		}
		return null;
	}

	TextPos? Scan( TextPos from, char self, char other, bool down )
	{
		int depth = 0;
		for ( int r = from.Row; down ? r < lines.Count : r >= 0; r += down ? 1 : -1 )
		{
			var s = lines[r];
			for ( int k = down ? ( r == from.Row ? from.Col : 0 ) : ( r == from.Row ? from.Col : s.Length - 1 ); down ? k < s.Length : k >= 0; k += down ? 1 : -1 )
			{
				char c = s[k];
				if ( c != self && c != other ) continue;
				if ( ClassAt( new TextPos( r, k ) ) is HlClass.Comment or HlClass.String ) continue;
				depth += c == self ? 1 : -1;
				if ( depth == 0 ) return new TextPos( r, k );
			}
		}
		return null;
	}

	/// <summary>Where the other copies of a selected single word are (the "highlight copies of selected word" option).</summary>
	public List<(TextPos Start, TextPos End)> WordCopies()
	{
		var result = new List<(TextPos, TextPos)>();
		if ( !HasSelection || Selection.Start.Row != Selection.End.Row ) return result;
		var word = SelectedText;
		if ( word.Length == 0 || !word.All( IsWord ) ) return result;
		for ( int r = 0; r < lines.Count; r++ )
		{
			var s = lines[r];
			for ( int i = s.IndexOf( word, StringComparison.Ordinal ); i >= 0; i = s.IndexOf( word, i + word.Length, StringComparison.Ordinal ) )
			{
				bool leftOk = i == 0 || !IsWord( s[i - 1] ), rightOk = i + word.Length >= s.Length || !IsWord( s[i + word.Length] );
				if ( leftOk && rightOk && !( r == Selection.Start.Row && i == Selection.Start.Col ) ) result.Add( (new TextPos( r, i ), new TextPos( r, i + word.Length )) );
			}
		}
		return result;
	}
}
