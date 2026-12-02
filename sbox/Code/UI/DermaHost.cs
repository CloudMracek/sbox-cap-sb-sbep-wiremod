using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.UI;
using Sandbox.UI.Construct;
using Wire.Gmod;
using DPanel = Wire.Gmod.Panel;
using UIPanel = Sandbox.UI.Panel;

namespace Wire.Sbox;

/// <summary>
/// The screen of the GMod vgui panels of this machine (the Derma the client Lua makes: the stargate menus, DFrames of the tools ...).
/// Every frame, inside the client world: the cursor and the queued mouse and keyboard events go to <see cref="VguiEngine"/> (Think, layout, hover,
/// capture, focus, typing), then every visible panel is painted (vgui.Paint: the skin's GWEN pieces, rects, rounded boxes, the label and text
/// entry text) and the recorded calls become S&amp;box UI boxes in screen pixels: a textured rect is a box showing its UV piece of the texture
/// (background size and position), clipped to the panel as vgui clips a child to its parent.
/// GAPS: the fonts are the S&amp;box fonts of the GMod family names (Tahoma for DermaDefault); text is measured with those fonts (surface.TextSizeProvider); the background
/// blur is the S&amp;box backdrop blur; the wheel is one notch per event, its sign inferred (S&amp;box scrolls content down on a positive y).
/// </summary>
public sealed class DermaHost : PanelComponent
{
	static DermaHost instance;

	/// <summary>The panels exist or one is drawn: the host is made on first use.</summary>
	public static void Frame()
	{
		// before any panel is made: the skin (derma.GetDefaultSkin on the first panel) reads its colours from the GWEN texture
		MaterialRef.ImageProvider ??= Image;
		surface.TextSizeProvider ??= Measure;
		var roots = vgui.LiveRoots();
		if ( roots.Length == 0 && !instance.IsValid() ) return;
		if ( !instance.IsValid() )
		{
			var scene = Game.ActiveScene;
			if ( scene is null ) return;
			var go = scene.CreateObject();
			go.Name = "GMod vgui";
			go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			var sp = go.AddComponent<ScreenPanel>();
			sp.ZIndex = 3000;
			sp.AutoScreenScale = false; // vgui works in screen pixels
			instance = go.AddComponent<DermaHost>();
		}
		instance.Run();
	}

	// ---- input: the UI events of the screen box are queued and run inside the client world next frame ----

	readonly Queue<Action> events = new();
	InputBox input;
	bool cursorShown;

	sealed class InputBox : UIPanel
	{
		public DermaHost Host;
		public InputBox() { AcceptsFocus = true; }
		static int Code( MouseButtons b ) => b switch { MouseButtons.Right => GmodConst.MOUSE_RIGHT, MouseButtons.Middle => GmodConst.MOUSE_MIDDLE, _ => GmodConst.MOUSE_LEFT };
		protected override void OnMouseDown( MousePanelEvent e ) { var c = Code( e.MouseButton ); Host.events.Enqueue( () => VguiEngine.MousePressed( c ) ); e.StopPropagation(); }
		protected override void OnMouseUp( MousePanelEvent e ) { var c = Code( e.MouseButton ); Host.events.Enqueue( () => VguiEngine.MouseReleased( c ) ); e.StopPropagation(); }
		public override void OnKeyTyped( char k ) => Host.events.Enqueue( () => VguiEngine.KeyTyped( k ) );
		public override void OnButtonTyped( ButtonEvent e ) { var key = e.Button; Host.events.Enqueue( () => VguiEngine.KeyPressed( key ) ); }
		public override void OnButtonEvent( ButtonEvent e ) { e.StopPropagation = true; }
		/// <summary>The wheel: PANEL:OnMouseWheeled(delta), +1 a notch up (GMod), so a positive S&amp;box y (down) is -1.</summary>
		public override void OnMouseWheel( Vector2 value ) { var d = -Math.Sign( value.y ); if ( d != 0 ) Host.events.Enqueue( () => VguiEngine.MouseWheeled( d ) ); }
	}

	// ---- the boxes of the panels ----

	sealed class Node
	{
		public UIPanel Box, Paint, Kids;
		public readonly List<UIPanel> Prims = new();
		public int Used, Order;
		public bool Seen;
		public DPanel[] KidOrder = Array.Empty<DPanel>();
	}

	readonly Dictionary<DPanel, Node> nodes = new();
	static readonly Dictionary<string, Texture> textures = new( StringComparer.OrdinalIgnoreCase );
	UIPanel layer;
	DPanel[] rootOrder = Array.Empty<DPanel>();

	static UIPanel Box( UIPanel parent, string cls )
	{
		var p = parent.Add.Panel( cls );
		p.Style.Position = PositionMode.Absolute;
		p.Style.PointerEvents = PointerEvents.None;
		return p;
	}

	void Run()
	{
		if ( Panel == null ) return;
		if ( layer == null )
		{
			Panel.Style.Position = PositionMode.Absolute;
			Panel.Style.Left = 0; Panel.Style.Top = 0; Panel.Style.Width = Length.Percent( 100 ); Panel.Style.Height = Length.Percent( 100 );
			input = Panel.AddChild<InputBox>();
			input.Host = this;
			input.Style.Position = PositionMode.Absolute;
			input.Style.Left = 0; input.Style.Top = 0; input.Style.Width = Length.Percent( 100 ); input.Style.Height = Length.Percent( 100 );
			layer = Box( Panel, "vgui" );
			layer.Style.Left = 0; layer.Style.Top = 0; layer.Style.Width = Length.Percent( 100 ); layer.Style.Height = Length.Percent( 100 );
		}

		Gmod.Gmod.ScreenW = Screen.Width;
		Gmod.Gmod.ScreenH = Screen.Height;
		// gui.SetMousePos: the real cursor moves
		if ( gui.MoveRequest is { } move ) { Mouse.Position = new Vector2( (float)move.X, (float)move.Y ); gui.MoveRequest = null; }
		while ( events.Count > 0 ) events.Dequeue()();
		VguiEngine.Frame( Mouse.Position.x, Mouse.Position.y );

		// a popup with mouse input shows the cursor and takes the clicks; with keyboard input it takes the keys
		var wantCursor = VguiEngine.WantsCursor();
		input.Style.PointerEvents = wantCursor ? PointerEvents.All : PointerEvents.None;
		if ( wantCursor ) { Mouse.Visibility = MouseVisibility.Visible; cursorShown = true; }
		else if ( cursorShown ) { Mouse.Visibility = MouseVisibility.Auto; cursorShown = false; }
		// the focus is given back with the popup: a focused input box keeps eating every button (OnButtonEvent), so the game never got the keys again
		if ( VguiEngine.WantsKeyboard() ) { if ( !input.HasFocus ) input.Focus(); }
		else if ( input.HasFocus ) input.Blur();
		input.Style.Cursor = CursorName( VguiEngine.Cursor() );

		foreach ( var n in nodes.Values ) n.Seen = false;
		var order = VguiEngine.DrawOrder();
		for ( var i = 0; i < order.Length; i++ ) Sync( order[i], layer, i );
		if ( !order.SequenceEqual( rootOrder ) )
		{
			rootOrder = order;
			layer.SortChildren( p => nodes.Values.FirstOrDefault( n => n.Box == p )?.Order ?? 0 );
		}
		foreach ( var (p, n) in nodes.ToArray() )
			if ( !n.Seen ) { n.Box.Delete( true ); nodes.Remove( p ); }
	}

	void Sync( DPanel p, UIPanel parent, int index )
	{
		if ( nodes.TryGetValue( p, out var n ) && n.Box.IsValid() && n.Box.Parent != parent ) n.Box.Parent = parent; // Panel:SetParent
		if ( n == null || !n.Box.IsValid() )
		{
			n = new Node { Box = Box( parent, "vgui-panel" ) };
			n.Box.Style.Overflow = OverflowMode.Hidden;
			n.Paint = Box( n.Box, "vgui-paint" );
			n.Paint.Style.Left = 0; n.Paint.Style.Top = 0; n.Paint.Style.Width = Length.Percent( 100 ); n.Paint.Style.Height = Length.Percent( 100 );
			n.Kids = Box( n.Box, "vgui-kids" );
			n.Kids.Style.Left = 0; n.Kids.Style.Top = 0; n.Kids.Style.Width = Length.Percent( 100 ); n.Kids.Style.Height = Length.Percent( 100 );
			nodes[p] = n;
		}
		n.Seen = true;
		n.Order = index;
		var visible = p.IsVisible();
		n.Box.Style.Display = visible ? DisplayMode.Flex : DisplayMode.None;
		if ( !visible ) { MarkSeen( p ); return; }
		n.Box.Style.Left = (float)p.X; n.Box.Style.Top = (float)p.Y;
		n.Box.Style.Width = (float)Math.Max( 0, p.W ); n.Box.Style.Height = (float)Math.Max( 0, p.H );
		n.Box.Style.Opacity = (float)Math.Clamp( p.Alpha / 255, 0, 1 );

		n.Used = 0;
		var (calls, _) = vgui.Paint( p );
		foreach ( var c in calls ) Draw( n, c, p );
		for ( var i = n.Used; i < n.Prims.Count; i++ ) n.Prims[i].Style.Display = DisplayMode.None;

		var kids = p.Children.Where( c => !c.Popup ).ToArray(); // a popup child is a top level panel, synced on the layer at its screen position
		for ( var i = 0; i < kids.Length; i++ ) Sync( kids[i], n.Kids, i );
		if ( !kids.SequenceEqual( n.KidOrder ) )
		{
			n.KidOrder = kids;
			n.Kids.SortChildren( b => nodes.Values.FirstOrDefault( k => k.Box == b )?.Order ?? 0 );
		}
	}

	void MarkSeen( DPanel p )
	{
		foreach ( var c in p.Children ) if ( !c.Popup && nodes.TryGetValue( c, out var n ) ) { n.Seen = true; MarkSeen( c ); }
	}

	UIPanel Prim( Node n, bool label )
	{
		while ( n.Prims.Count <= n.Used ) n.Prims.Add( null );
		var p = n.Prims[n.Used];
		if ( p != null && p.IsValid() && ( p is Label ) != label ) { p.Delete( true ); p = null; }
		if ( p == null || !p.IsValid() )
		{
			p = label ? n.Paint.Add.Label( "", "vgui-text" ) : n.Paint.Add.Panel( "vgui-prim" );
			p.Style.Position = PositionMode.Absolute;
			p.Style.PointerEvents = PointerEvents.None;
			n.Prims[n.Used] = p;
		}
		n.Used++;
		// a reused box: everything the last call set is reset
		p.Style.Display = DisplayMode.Flex;
		p.Style.BackgroundImage = null;
		p.Style.BackgroundColor = null;
		p.Style.BackgroundTint = null;
		p.Style.BorderWidth = null;
		p.Style.BorderColor = null;
		p.Style.BorderTopLeftRadius = null; p.Style.BorderTopRightRadius = null; p.Style.BorderBottomLeftRadius = null; p.Style.BorderBottomRightRadius = null;
		p.Style.BackdropFilterBlur = null;
		p.Style.JustifyContent = null; p.Style.AlignItems = null;
		p.Style.PaddingLeft = null;
		return p;
	}

	static Color Col( WireColor c ) => new( (float)( c.R / 255 ), (float)( c.G / 255 ), (float)( c.B / 255 ), (float)( c.A / 255 ) );

	static void Rect( UIPanel p, double x, double y, double w, double h )
	{
		p.Style.Left = (float)x; p.Style.Top = (float)y;
		p.Style.Width = (float)Math.Max( 0, w ); p.Style.Height = (float)Math.Max( 0, h );
	}

	void Draw( Node n, RenderCall c, DPanel owner )
	{
		switch ( c.Name )
		{
			case "TexturedRectUV":
			{
				// surface.DrawTexturedRectUV(x, y, w, h, u0, v0, u1, v1): the box shows the UV piece, the whole texture scaled so that piece fills it
				if ( c.W <= 0 || c.H <= 0 || TextureOf( c.Material ) is not { } tex ) return;
				double du = c.TexStart - c.B.X, dv = c.TexEnd - c.B.Y;
				if ( du == 0 || dv == 0 ) return;
				var p = Prim( n, false );
				Rect( p, c.A.X, c.A.Y, c.W, c.H );
				double bw = c.W / du, bh = c.H / dv;
				p.Style.BackgroundImage = tex;
				p.Style.BackgroundSizeX = Length.Pixels( (float)bw );
				p.Style.BackgroundSizeY = Length.Pixels( (float)bh );
				p.Style.BackgroundPositionX = Length.Pixels( (float)( -c.B.X * bw ) );
				p.Style.BackgroundPositionY = Length.Pixels( (float)( -c.B.Y * bh ) );
				p.Style.BackgroundRepeat = BackgroundRepeat.NoRepeat;
				p.Style.BackgroundTint = Col( c.Color );
				break;
			}
			case "DrawRect":
			{
				var p = Prim( n, false );
				Rect( p, c.A.X, c.A.Y, c.W, c.H );
				p.Style.BackgroundColor = Col( c.Color );
				break;
			}
			case "DrawOutlinedRect":
			{
				var p = Prim( n, false );
				Rect( p, c.A.X, c.A.Y, c.W, c.H );
				p.Style.BorderWidth = 1;
				p.Style.BorderColor = Col( c.Color );
				break;
			}
			case "RoundedBox":
			{
				// draw.RoundedBox(bordersize, x, y, w, h, color): corners of the bordersize radius (draw.lua draws them with the corner8/16 textures)
				var p = Prim( n, false );
				Rect( p, c.A.X, c.A.Y, c.W, c.H );
				p.Style.BackgroundColor = Col( c.Color );
				var r = Length.Pixels( (float)c.B.X );
				p.Style.BorderTopLeftRadius = r; p.Style.BorderTopRightRadius = r; p.Style.BorderBottomLeftRadius = r; p.Style.BorderBottomRightRadius = r;
				break;
			}
			case "LabelText":
			{
				// the engine Label: the text at its content alignment (numpad: 7 8 9 top, 4 5 6 middle, 1 2 3 bottom), moved by the text inset
				var p = (Label)Prim( n, true );
				Rect( p, c.A.X, c.A.Y, owner.W, owner.H );
				var a = (int)c.B.X;
				p.Style.JustifyContent = ( a % 3 ) switch { 1 => Justify.FlexStart, 2 => Justify.Center, _ => Justify.FlexEnd };
				p.Style.AlignItems = a >= 7 ? Align.FlexStart : a >= 4 ? Align.Center : Align.FlexEnd;
				Text( p, c.Text, c.Font, c.Color );
				break;
			}
			case "TextEntryText":
			{
				// TextEntry:DrawTextEntryText(text, highlight, cursor): the text from the left, the caret where it is while the entry has the focus
				var p = (Label)Prim( n, true );
				Rect( p, 0, 0, c.W, c.H );
				p.Style.AlignItems = Align.Center;
				p.Style.PaddingLeft = 3;
				var t = c.Text ?? "";
				if ( vgui.KeyboardFocus == owner && ( (int)( RealTime.Now * 2 ) & 1 ) == 0 )
				{
					var caret = Math.Clamp( owner.CaretPos, 0, t.Length );
					t = t.Insert( caret, "|" );
				}
				Text( p, t, c.Font, c.Color );
				break;
			}
			case "SimpleText":
			{
				// draw.SimpleText(text, font, x, y, color, xalign, yalign) on the panel: W H are the aligns (TEXT_ALIGN_LEFT 0, CENTER 1, RIGHT 2, TOP 3, BOTTOM 4)
				var p = (Label)Prim( n, true );
				Text( p, c.Text, c.Font, c.Color );
				p.Style.Left = (float)c.A.X; p.Style.Top = (float)c.A.Y;
				p.Style.Width = null; p.Style.Height = null;
				var tx = c.W == 1 ? -50f : c.W == 2 ? -100f : 0f;
				var ty = c.H == 1 ? -50f : c.H == 4 ? -100f : 0f;
				var tr = new PanelTransform();
				tr.AddTranslate( Length.Percent( tx ), Length.Percent( ty ) );
				p.Style.Transform = tr;
				break;
			}
			case "BackgroundBlur":
			{
				// Derma_DrawBackgroundBlur(panel, starttime): the screen behind blurred, then darkened by 200 * the fade in over a second
				var fraction = Math.Clamp( ( Gmod.Gmod.SysTime() - c.TexStart ) / 1, 0, 1 );
				var (sx, sy) = owner.LocalToScreen( 0, 0 );
				var p = Prim( n, false );
				Rect( p, -sx, -sy, Screen.Width, Screen.Height );
				p.Style.BackdropFilterBlur = Length.Pixels( (float)( 8 * fraction ) );
				p.Style.BackgroundColor = new Color( 10 / 255f, 10 / 255f, 10 / 255f, (float)( 200 * fraction / 255 ) );
				break;
			}
		}
	}

	/// <summary>
	/// The GMod fonts: the surface.CreateFont tables (GMod's own from derma/init.lua, DermaInitLua, and the Lua's). An unknown name draws in DermaDefault
	/// (UNCONFIRMED: what Source draws a missing font with). GAP: S&amp;box loads a font by its family name; a family it does not ship falls back to its default.
	/// </summary>
	static Dictionary<string, object> FontTable( string name )
		=> name != null && surface.Fonts.TryGetValue( name, out var f ) ? f : surface.Fonts.TryGetValue( "DermaDefault", out var d ) ? d : null;

	static (string Family, float Size, int Weight) Font( string name )
	{
		var f = FontTable( name );
		return (f != null && f.TryGetValue( "font", out var fam ) && fam is string s ? s : "Tahoma",
			(float)( surface.FontNumber( f, "size" ) ?? 13 ),
			(int)( surface.FontNumber( f, "weight" ) ?? 500 ));
	}

	/// <summary>surface.TextSizeProvider: the S&amp;box text block of the family, size and weight (Graphics.MeasureText, no render needed).</summary>
	static (double W, double H) Measure( string family, double size, double weight, bool italic, string text )
	{
		var scope = new TextRendering.Scope( text ?? "", Color.White, (float)size, family, (int)weight );
		var r = Graphics.MeasureText( new Rect( 0, 0, 8192, 8192 ), scope, TextFlag.LeftTop );
		return (r.Width, r.Height);
	}

	static void Text( Label p, string text, string font, WireColor color )
	{
		var (family, size, weight) = Font( font );
		var f = FontTable( font );
		p.Text = text ?? "";
		p.Style.FontFamily = family;
		p.Style.FontSize = size;
		p.Style.FontWeight = weight;
		p.Style.FontColor = Col( color );
		p.Style.WhiteSpace = WhiteSpace.Pre;
		// the flags of the font table: italic, underline, strikeout; shadow and outline are a 1 px black drop shadow / stroke (UNCONFIRMED: Source's
		// m_iDropShadowOffset and m_iOutlineSize of 1); blursize is a blurred shadow. GAP: additive, scanlines, rotary, symbol and antialias are not applied.
		p.Style.FontStyle = surface.FontFlag( f, "italic" ) ? FontStyle.Italic : FontStyle.None;
		p.Style.TextDecorationLine = ( surface.FontFlag( f, "underline" ) ? TextDecoration.Underline : TextDecoration.None )
			| ( surface.FontFlag( f, "strikeout" ) ? TextDecoration.LineThrough : TextDecoration.None );
		p.Style.TextStrokeWidth = surface.FontFlag( f, "outline" ) ? Length.Pixels( 1 ) : null;
		p.Style.TextStrokeColor = surface.FontFlag( f, "outline" ) ? Color.Black : null;
		p.Style.TextShadow.Clear();
		if ( surface.FontFlag( f, "shadow" ) ) p.Style.TextShadow.Add( new Shadow { OffsetX = 1, OffsetY = 1, Color = Color.Black } );
		if ( surface.FontNumber( f, "blursize" ) is { } blur && blur > 0 ) p.Style.TextShadow.Add( new Shadow { Blur = (float)blur, Color = Col( color ) } );
	}

	/// <summary>Panel:SetCursor names against the CSS cursor names S&amp;box shows.</summary>
	static string CursorName( string gmod ) => gmod switch
	{
		"hand" => "pointer",
		"beam" => "text",
		"sizeall" => "move",
		"sizenwse" => "nwse-resize",
		"sizenesw" => "nesw-resize",
		"sizewe" => "ew-resize",
		"sizens" => "ns-resize",
		"no" => "not-allowed",
		"waitarrow" or "hourglass" => "wait",
		"crosshair" => "crosshair",
		"blank" => "none",
		_ => "default",
	};

	// ---- textures: Material(name) of the panels is the converted image under gmod/materials ----

	static string PathOf( string name )
	{
		var n = name.Replace( '\\', '/' ).ToLowerInvariant();
		if ( !n.EndsWith( ".png" ) && !n.EndsWith( ".jpg" ) ) n = System.IO.Path.ChangeExtension( n, null ) + ".png";
		return "gmod/materials/" + n;
	}

	static Texture TextureOf( MaterialRef m )
	{
		if ( m == null ) return null;
		if ( textures.TryGetValue( m.Name, out var t ) ) return t;
		Texture tex = null;
		try { tex = Texture.Load( FileSystem.Mounted, PathOf( m.Name ), false ); } catch ( Exception ) { }
		return textures[m.Name] = tex != null && tex.IsValid() && tex.Width > 0 ? tex : null;
	}

	/// <summary>MaterialRef.ImageProvider: the size and pixels of a material's texture (IMaterial:GetColor of the skin colours).</summary>
	static (int W, int H, Func<int, int, WireColor> Pixel)? Image( string name )
	{
		var tex = TextureOf( new MaterialRef { Name = name } );
		if ( tex == null ) return null;
		var pixels = tex.GetPixels( 0 );
		int w = tex.Width, h = tex.Height;
		return (w, h, ( x, y ) => { var c = pixels[y * w + x]; return new WireColor( c.r, c.g, c.b, c.a ); });
	}

	protected override void OnDestroy()
	{
		if ( cursorShown ) Mouse.Visibility = MouseVisibility.Auto;
		base.OnDestroy();
	}
}
