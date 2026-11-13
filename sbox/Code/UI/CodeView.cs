using System;
using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;
using Wire.Editor;

namespace Wire.Sbox;

/// <summary>
/// The Expression 2 editor's text area (WireTextEditor of texteditor.lua): a monospace code view with line numbers, a real caret and
/// selection, mouse and keyboard editing and scrolling, built from pooled line labels so only the visible lines exist as panels.
/// </summary>
public sealed class CodeView : Panel
{
	public CodeBuffer Buffer;
	/// <summary>Raised after the text was edited.</summary>
	public Action Edited;
	/// <summary>Editor level shortcuts (save, find, ...); return true when handled.</summary>
	public Func<ButtonEvent, bool> Shortcut;
	public int ErrorRow = -1;
	public float ScrollY, ScrollX;
	public float LineHeight = 17;
	public int FontSize = 13;
	public bool BracketMatch = true, HighlightCopies = true, ShowWhitespace;

	readonly Panel gutter, content, inner, rectLayer, caretBar, lineHi, vbar, vthumb, hbar, hthumb;
	readonly List<Label> lines = new(), numbers = new();
	readonly List<(Panel P, int Row, int Ver)> rects = new();
	readonly Label meter;
	readonly int[] lineVer = new int[256];
	float charW = 8;
	float gutterW = 48;
	int lastState = -1, lastVersion = -1, lastCaretKey;
	float lastScrollY = -1, lastScrollX = -1, lastW, lastH;
	bool followCaret = true;
	float caretMoved;
	bool dragging;
	int paintedRows;
	readonly List<(int Row, int Ver)> lineKeys = new();

	static readonly Dictionary<HlClass, Styles> styles = new();
	static Styles StyleFor( HlClass c )
	{
		if ( styles.TryGetValue( c, out var s ) ) return s;
		static Color C( int r, int g, int b ) => new( r / 255f, g / 255f, b / 255f );
		var color = c switch
		{
			HlClass.Directive => C( 240, 240, 160 ),
			HlClass.Number => C( 240, 160, 160 ),
			HlClass.Function => C( 160, 160, 240 ),
			HlClass.NotFound => C( 240, 96, 96 ),
			HlClass.Variable => C( 160, 240, 160 ),
			HlClass.String => C( 128, 128, 128 ),
			HlClass.Keyword => C( 160, 240, 240 ),
			HlClass.Operator => C( 224, 224, 224 ),
			HlClass.Comment => C( 128, 128, 128 ),
			HlClass.PpCommand => C( 240, 96, 240 ),
			HlClass.Type => C( 240, 160, 96 ),
			HlClass.Constant => C( 240, 160, 240 ),
			HlClass.UserFunction => C( 102, 122, 102 ),
			HlClass.EventName => C( 74, 194, 116 ),
			_ => C( 255, 255, 255 ),
		};
		return styles[c] = new Styles { FontColor = color };
	}

	public CodeView()
	{
		AddClass( "cv" );
		AcceptsFocus = true;
		gutter = AddChild<Panel>( "cv-gutter" );
		content = AddChild<Panel>( "cv-content" );
		lineHi = content.AddChild<Panel>( "cv-linehi" );
		rectLayer = content.AddChild<Panel>( "cv-inner" );
		inner = content.AddChild<Panel>( "cv-inner" );
		caretBar = content.AddChild<Panel>( "cv-caret" );
		vbar = AddChild<Panel>( "cv-vbar" );
		vthumb = vbar.AddChild<Panel>( "cv-thumb" );
		hbar = AddChild<Panel>( "cv-hbar" );
		hthumb = hbar.AddChild<Panel>( "cv-thumb" );
		meter = AddChild<Label>( "cv-meter" );
		meter.Text = new string( 'M', 100 );
	}

	// ---- geometry ----

	float ToUnits( float px ) => px * ScaleFromScreen;
	float ViewW => Math.Max( 1, ToUnits( content.Box.Rect.Width ) );
	float ViewH => Math.Max( 1, ToUnits( content.Box.Rect.Height ) );

	Vector2 LocalMouse()
	{
		var m = content.MousePosition;
		return new Vector2( ToUnits( m.x ), ToUnits( m.y ) );
	}

	TextPos PosAt( Vector2 m, bool clampRow = true )
	{
		int row = (int)Math.Floor( ( m.y + ScrollY ) / LineHeight );
		row = Math.Clamp( row, 0, Buffer.LineCount - 1 );
		int col = (int)Math.Round( ( m.x + ScrollX ) / charW );
		return new TextPos( row, Math.Clamp( col, 0, Buffer.Line( row ).Length ) );
	}

	public void ScrollToCaret() { followCaret = true; }

	public void CenterOn( int row )
	{
		ScrollY = Math.Max( 0, row * LineHeight - ViewH / 2 );
		lastScrollY = -1;
	}

	// ---- input ----

	protected override void OnMouseDown( MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( Buffer is null || e.MouseButton != MouseButtons.Left ) return;
		Focus();
		var local = LocalMouse();
		var vb = vbar.Box.Rect; var hb = hbar.Box.Rect;
		var mp = MousePosition;
		if ( vb.IsInside( mp + Box.Rect.Position ) ) { StartBarDrag( true ); return; }
		if ( hb.IsInside( mp + Box.Rect.Position ) ) { StartBarDrag( false ); return; }
		var p = PosAt( local );
		if ( e.ClickCount >= 3 ) Buffer.SelectLine( p.Row );
		else if ( e.ClickCount == 2 ) Buffer.SelectWord( p );
		else Buffer.SetCaret( p, e.HasShift );
		var anchor = Buffer.Anchor;
		dragging = true;
		E2EditorHost.BeginDrag( () =>
		{
			var q = PosAt( LocalMouse() );
			if ( e.ClickCount >= 2 ) { return; }
			Buffer.SetSelection( anchor, q );
		}, () => dragging = false );
		followCaret = true;
		caretMoved = RealTime.Now;
	}

	void StartBarDrag( bool vertical )
	{
		var start = LocalMouse();
		var s0 = vertical ? ScrollY : ScrollX;
		E2EditorHost.BeginDrag( () =>
		{
			var m = LocalMouse();
			if ( vertical )
			{
				float total = Math.Max( 1, TotalHeight() ), view = ViewH;
				ScrollY = s0 + ( m.y - start.y ) * total / view;
			}
			else
			{
				float total = Math.Max( 1, TotalWidth() ), view = ViewW;
				ScrollX = s0 + ( m.x - start.x ) * total / view;
			}
		}, null );
	}

	public override void OnMouseWheel( Vector2 value )
	{
		bool shift = Input.Down( "Run" ) || Input.Keyboard.Down( "shift" );
		if ( shift ) ScrollX += value.y * 3 * charW + value.x * 3 * charW;
		else ScrollY += value.y * LineHeight * 3;
		ScrollX += shift ? 0 : value.x * 3 * charW;
	}

	public override void OnButtonEvent( ButtonEvent e ) { e.StopPropagation = true; }

	public override void OnKeyTyped( char k, KeyboardModifiers modifiers )
	{
		if ( Buffer is null ) return;
		bool ctrl = modifiers.Contains( KeyboardModifiers.Ctrl ), alt = modifiers.Contains( KeyboardModifiers.Alt );
		if ( k < 32 || k == 127 || ( ctrl && !alt ) ) return;
		Buffer.Type( k );
		Changed();
	}

	public override void OnKeyTyped( char k ) { }

	public override void OnPaste( string text )
	{
		if ( Buffer is null || string.IsNullOrEmpty( text ) ) return;
		Buffer.Paste( text );
		Changed();
	}

	public override string GetClipboardValue( bool cut )
	{
		if ( Buffer is null || !Buffer.HasSelection ) return null;
		var t = Buffer.SelectedText;
		if ( cut ) { Buffer.Cut(); Changed(); }
		return t;
	}

	void Changed()
	{
		followCaret = true;
		caretMoved = RealTime.Now;
		Edited?.Invoke();
	}

	public override void OnButtonTyped( ButtonEvent e )
	{
		e.StopPropagation = true;
		if ( Buffer is null || !e.Pressed ) return;
		bool ctrl = e.HasCtrl, shift = e.HasShift;
		var b = e.Button;
		if ( Shortcut?.Invoke( e ) == true ) return;

		int page = Math.Max( 1, (int)( ViewH / LineHeight ) - 1 );
		switch ( b )
		{
			case "left": Buffer.MoveLeft( shift, ctrl ); break;
			case "right": Buffer.MoveRight( shift, ctrl ); break;
			case "up": if ( ctrl ) { ScrollY -= LineHeight; return; } Buffer.MoveVertical( -1, shift ); break;
			case "down": if ( ctrl ) { ScrollY += LineHeight; return; } Buffer.MoveVertical( 1, shift ); break;
			case "pageup": Buffer.MoveVertical( -page, shift ); break;
			case "pagedown": Buffer.MoveVertical( page, shift ); break;
			case "home": if ( ctrl ) Buffer.DocumentStart( shift ); else Buffer.Home( shift ); break;
			case "end": if ( ctrl ) Buffer.DocumentEnd( shift ); else Buffer.EndOfLine( shift ); break;
			case "enter": case "pad_enter": Buffer.Newline(); Changed(); return;
			case "backspace": Buffer.Backspace( ctrl ); Changed(); return;
			case "delete": Buffer.DeleteForward( ctrl ); Changed(); return;
			case "tab": Buffer.Tab( shift ); Changed(); return;
			case "a" when ctrl: Buffer.SelectAll(); break;
			case "z" when ctrl: if ( shift ) Buffer.Redo(); else Buffer.Undo(); Changed(); return;
			case "y" when ctrl: Buffer.Redo(); Changed(); return;
			case "d" when ctrl: Buffer.DuplicateLine(); Changed(); return;
			case "l" when ctrl: { var t = Buffer.DeleteLine(); if ( !shift ) Clipboard.SetText( t ); Changed(); return; }
			case "k" when ctrl: Buffer.CommentSelection( shift ); Changed(); return;
			default: return;
		}
		followCaret = true;
		caretMoved = RealTime.Now;
	}

	// ---- painting ----

	float TotalHeight() => Buffer.LineCount * LineHeight + ViewH * 0.5f;
	float TotalWidth()
	{
		int max = 0;
		for ( int i = 0; i < Buffer.LineCount; i++ ) max = Math.Max( max, Buffer.Line( i ).Length );
		return max * charW + 40;
	}

	public override void Tick()
	{
		base.Tick();
		if ( Buffer is null ) return;

		float m = meter.Box.Rect.Width;
		if ( m > 0 ) charW = Math.Max( 4, ToUnits( m ) / 100f );

		int digits = Math.Max( 3, Buffer.LineCount.ToString().Length );
		float gw = digits * charW + 16;
		if ( Math.Abs( gw - gutterW ) > 0.5f ) { gutterW = gw; lastState = -1; }

		float w = ViewW, h = ViewH;
		if ( followCaret ) { FollowCaret( w, h ); followCaret = false; }

		float maxY = Math.Max( 0, TotalHeight() - h ), maxX = Math.Max( 0, TotalWidth() - w );
		ScrollY = Math.Clamp( ScrollY, 0, maxY );
		ScrollX = Math.Clamp( ScrollX, 0, maxX );

		int caretKey = HashCode.Combine( Buffer.Caret, ErrorRow, FontSize, BracketMatch, HighlightCopies, ShowWhitespace );
		bool dirty = Buffer.StateVersion != lastState || ScrollY != lastScrollY || ScrollX != lastScrollX || Math.Abs( w - lastW ) > 0.5f || Math.Abs( h - lastH ) > 0.5f || caretKey != lastCaretKey;
		if ( dirty )
		{
			lastState = Buffer.StateVersion; lastScrollY = ScrollY; lastScrollX = ScrollX; lastW = w; lastH = h; lastCaretKey = caretKey;
			Paint( w, h, maxX, maxY );
		}

		bool on = ( ( RealTime.Now - caretMoved ) < 0.5f ) || ( (int)( RealTime.Now * 2 ) % 2 == 0 );
		caretBar.Style.Opacity = on && HasFocus ? 1f : ( HasFocus ? 0f : 0.35f );
	}

	void FollowCaret( float w, float h )
	{
		float y = Buffer.Caret.Row * LineHeight;
		if ( y < ScrollY ) ScrollY = y;
		else if ( y + LineHeight > ScrollY + h ) ScrollY = y + LineHeight - h;
		float x = Buffer.Caret.Col * charW;
		if ( x < ScrollX ) ScrollX = Math.Max( 0, x - charW * 4 );
		else if ( x + charW > ScrollX + w ) ScrollX = x + charW * 4 - w;
	}

	Label Line( List<Label> pool, Panel parent, int i, string cls )
	{
		while ( pool.Count <= i ) { var l = parent.AddChild<Label>( cls ); l.Tokenize = false; pool.Add( l ); }
		return pool[i];
	}

	Panel Rect( int i, string cls )
	{
		while ( rects.Count <= i ) rects.Add( (rectLayer.AddChild<Panel>( "cv-rect" ), -1, 0) );
		var p = rects[i].P;
		return p;
	}

	void Paint( float w, float h, float maxX, float maxY )
	{
		Style.FontSize = FontSize;
		gutter.Style.Width = gutterW;
		content.Style.Left = gutterW;
		int first = Math.Max( 0, (int)Math.Floor( ScrollY / LineHeight ) );
		int count = (int)Math.Ceiling( h / LineHeight ) + 1;
		int shown = 0;

		for ( int i = 0; i < count; i++ )
		{
			int row = first + i;
			var lab = Line( lines, inner, i, "cv-line" );
			var num = Line( numbers, gutter, i, "cv-num" );
			if ( row >= Buffer.LineCount ) { lab.Style.Display = DisplayMode.None; num.Style.Display = DisplayMode.None; continue; }
			shown++;
			lab.Style.Display = DisplayMode.Flex; num.Style.Display = DisplayMode.Flex;
			float y = row * LineHeight - ScrollY;
			lab.Style.Top = y; lab.Style.Left = -ScrollX;
			num.Style.Top = y;
			num.Style.Height = LineHeight;
			lab.Style.Height = LineHeight;
			var key = ( row, Buffer.Version );
			while ( lineKeys.Count <= i ) lineKeys.Add( (-1, -1) );
			if ( lineKeys[i] != key )
			{
				lineKeys[i] = key;
				var text = Buffer.Line( row );
				lab.Text = text.Length == 0 ? " " : text;
				lab.ClearStyleSpans();
				foreach ( var r in Buffer.RunsFor( row ) )
					if ( r.Class != HlClass.Plain && r.Start + r.Length <= text.Length )
						lab.SetStyleSpan( r.Start, r.Start + r.Length, StyleFor( r.Class ) );
				num.Text = ( row + 1 ).ToString();
			}
			num.SetClass( "cur", row == Buffer.Caret.Row );
			num.SetClass( "err", row == ErrorRow );
		}
		for ( int i = count; i < lines.Count; i++ ) { lines[i].Style.Display = DisplayMode.None; numbers[i].Style.Display = DisplayMode.None; }

		// current line highlight, caret
		lineHi.Style.Top = Buffer.Caret.Row * LineHeight - ScrollY;
		lineHi.Style.Height = LineHeight;
		caretBar.Style.Left = Buffer.Caret.Col * charW - ScrollX - 1;
		caretBar.Style.Top = Buffer.Caret.Row * LineHeight - ScrollY;
		caretBar.Style.Height = LineHeight;

		// rects: selection, word copies, bracket pair, error line
		int n = 0;
		void Put( int row, int c0, int c1, string cls, bool extend = false )
		{
			if ( row < first - 1 || row > first + count ) return;
			var p = Rect( n++, cls );
			p.Style.Display = DisplayMode.Flex;
			p.SetClass( "sel", cls == "sel" ); p.SetClass( "copy", cls == "copy" ); p.SetClass( "br", cls == "br" ); p.SetClass( "err", cls == "err" );
			p.Style.Left = c0 * charW - ScrollX;
			p.Style.Top = row * LineHeight - ScrollY;
			p.Style.Width = Math.Max( 2, ( c1 - c0 ) * charW + ( extend ? charW * 0.6f : 0 ) );
			p.Style.Height = LineHeight;
		}
		if ( ErrorRow >= 0 && ErrorRow < Buffer.LineCount ) Put( ErrorRow, 0, Math.Max( 1, Buffer.Line( ErrorRow ).Length ), "err" );
		if ( HighlightCopies ) foreach ( var (a, b) in Buffer.WordCopies() ) Put( a.Row, a.Col, b.Col, "copy" );
		if ( Buffer.HasSelection )
		{
			var (s, e) = Buffer.Selection;
			for ( int r = Math.Max( s.Row, first ); r <= Math.Min( e.Row, first + count ); r++ )
			{
				int c0 = r == s.Row ? s.Col : 0;
				int c1 = r == e.Row ? e.Col : Buffer.Line( r ).Length;
				Put( r, c0, c1, "sel", r < e.Row );
			}
		}
		else if ( BracketMatch && Buffer.BracketMatch() is { } pair )
		{
			Put( pair.A.Row, pair.A.Col, pair.A.Col + 1, "br" );
			Put( pair.B.Row, pair.B.Col, pair.B.Col + 1, "br" );
		}
		for ( int i = n; i < rects.Count; i++ ) rects[i].P.Style.Display = DisplayMode.None;

		// scroll bars
		float total = TotalHeight();
		vbar.Style.Display = maxY > 0 ? DisplayMode.Flex : DisplayMode.None;
		if ( maxY > 0 )
		{
			float th = Math.Max( 24, h * h / total );
			vthumb.Style.Height = th;
			vthumb.Style.Top = ( h - th ) * ( ScrollY / maxY );
		}
		hbar.Style.Display = maxX > 0 ? DisplayMode.Flex : DisplayMode.None;
		if ( maxX > 0 )
		{
			float tw = Math.Max( 24, w * w / TotalWidth() );
			hthumb.Style.Width = tw;
			hthumb.Style.Left = ( w - tw ) * ( ScrollX / maxX );
		}
	}

	protected override void OnFocus( PanelEvent e ) { base.OnFocus( e ); caretMoved = RealTime.Now; }
}
