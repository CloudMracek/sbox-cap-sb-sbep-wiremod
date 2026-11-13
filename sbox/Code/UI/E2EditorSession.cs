using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Editor;

namespace Wire.Sbox;

/// <summary>One open script of the editor (a tab).</summary>
public sealed class E2Doc
{
	public readonly CodeBuffer Buf;
	/// <summary>Path of the saved file relative to the expression2 folder, "" when it was never saved.</summary>
	public string Path = "";
	public string Saved;
	public float ScrollY, ScrollX;
	public E2Doc( string text, string path )
	{
		Buf = new CodeBuffer( text );
		Path = path ?? "";
		Saved = Buf.Text;
	}
	public bool Dirty => Buf.Text != Saved;
	public string Title
	{
		get
		{
			if ( Path.Length > 0 ) { var n = Path.Substring( Path.LastIndexOf( '/' ) + 1 ); return n.EndsWith( ".txt" ) ? n.Substring( 0, n.Length - 4 ) : n; }
			var name = E2Scripts.ScriptName( Buf.Text );
			return name.Length > 0 ? name : "generic";
		}
	}
}

/// <summary>A floating window's frame.</summary>
public sealed class WinState
{
	public float X, Y, W, H;
	public bool Open, Minimized, Maximized;
	public float MinW = 420, MinH = 240;
	public (float X, float Y, float W, float H) Restore;
}

/// <summary>
/// The Expression 2 editor's state, kept between openings: tabs, the file browser, options, the status of the last validation and
/// the editor's actions (new, open, save, validate, upload) the toolbar and the shortcuts call.
/// </summary>
public static class E2EditorSession
{
	public static readonly List<E2Doc> Docs = new();
	public static int Active;
	public static int Version;
	public static readonly E2Scripts Scripts = new( new FsScriptStore() );
	public static readonly HashSet<string> OpenFolders = new( StringComparer.OrdinalIgnoreCase );
	public static string TreeFilter = "";
	public static string SelectedFolder = "";

	public static readonly WinState Editor = new() { X = 90, Y = 50, W = 1000, H = 640, Open = false };
	public static readonly WinState Helper = new() { X = 1110, Y = 90, W = 430, H = 540, MinW = 300, MinH = 200, Open = false };
	public static bool ShowOptions, ShowHelp, ShowFind, ShowReplace, ShowGoto;
	public static string Dialog = "";   // "saveas", "open" (the file picker is the tree), "new folder"
	public static string DialogText = "";

	// validation / status line
	public static string StatusText = "";
	public static bool StatusError;
	public static int StatusLine, StatusCol;
	public static List<E2Diagnostic> Diags = new();

	// find / replace
	public static string FindText = "", ReplaceText = "", GotoText = "";
	public static readonly FindOptions Find = new();

	// options (the editor's options tab)
	public static bool AutoIndent = true, BracketMatch = true, HighlightCopies = true, ShowWhitespace;
	public static int FontSize = 13;

	// helper
	public static string HelperSearch = "", HelperExtension = "";
	public static E2HelperRow HelperSelected;

	public static E2Doc Doc => Docs.Count == 0 ? null : Docs[Math.Clamp( Active, 0, Docs.Count - 1 )];

	static E2EditorSession() { LoadOptions(); }

	static void LoadOptions()
	{
		try
		{
			AutoIndent = Game.Cookies.Get( "e2editor.autoindent", true );
			BracketMatch = Game.Cookies.Get( "e2editor.bracket", true );
			HighlightCopies = Game.Cookies.Get( "e2editor.copies", true );
			ShowWhitespace = Game.Cookies.Get( "e2editor.whitespace", false );
			FontSize = Math.Clamp( Game.Cookies.Get( "e2editor.fontsize", 13 ), 9, 24 );
		}
		catch ( Exception ) { }
	}

	public static void SaveOptions()
	{
		try
		{
			Game.Cookies.Set( "e2editor.autoindent", AutoIndent );
			Game.Cookies.Set( "e2editor.bracket", BracketMatch );
			Game.Cookies.Set( "e2editor.copies", HighlightCopies );
			Game.Cookies.Set( "e2editor.whitespace", ShowWhitespace );
			Game.Cookies.Set( "e2editor.fontsize", FontSize );
		}
		catch ( Exception ) { }
		foreach ( var d in Docs ) d.Buf.AutoIndent = AutoIndent;
		Touch();
	}

	public static void Touch() { Version++; }

	public static void Say( string text, bool error, int line = 0, int col = 0 )
	{
		StatusText = text; StatusError = error; StatusLine = line; StatusCol = col;
		Touch();
	}

	// ---- documents ----

	public static E2Doc NewDoc( string text, string path )
	{
		var d = new E2Doc( text, path );
		d.Buf.AutoIndent = AutoIndent;
		Docs.Add( d );
		Active = Docs.Count - 1;
		Diags = new();
		Touch();
		return d;
	}

	public static void New() { NewDoc( E2Scripts.NewScript, "" ); Say( "", false ); }

	/// <summary>Shows a script in the editor (a chip's download or the tool's right click); an unsaved empty tab is reused.</summary>
	public static void Show( string code, string path )
	{
		Editor.Open = true;
		if ( code is null ) { if ( Docs.Count == 0 ) New(); Touch(); return; }
		var cur = Doc;
		if ( cur is not null && cur.Path.Length == 0 && !cur.Dirty && cur.Buf.Text.Trim() == E2Scripts.NewScript.Trim() ) { Docs.Remove( cur ); }
		NewDoc( code, path ?? "" );
		Say( "", false );
	}

	public static void OpenFile( string rel )
	{
		var existing = Docs.FindIndex( d => d.Path.Equals( rel, StringComparison.OrdinalIgnoreCase ) );
		if ( existing >= 0 ) { Active = existing; Touch(); return; }
		var text = Scripts.Load( rel );
		if ( text is null ) { Say( "Could not read " + rel, true ); return; }
		NewDoc( text, rel );
		Say( "Opened " + rel, false );
	}

	public static void CloseDoc( int index )
	{
		if ( index < 0 || index >= Docs.Count ) return;
		Docs.RemoveAt( index );
		if ( Docs.Count == 0 ) NewDoc( E2Scripts.NewScript, "" );
		Active = Math.Clamp( index >= Active ? Active : Active - 1, 0, Docs.Count - 1 );
		Diags = new();
		Touch();
	}

	public static void Select( int index ) { if ( index >= 0 && index < Docs.Count ) { Active = index; Diags = new(); Touch(); } }

	public static void NextTab( int dir ) { if ( Docs.Count > 1 ) Select( ( Active + dir + Docs.Count ) % Docs.Count ); }

	/// <summary>Save: to the file the tab came from, else asks for a name.</summary>
	public static void Save()
	{
		var d = Doc;
		if ( d is null ) return;
		if ( d.Path.Length == 0 ) { SaveAsDialog(); return; }
		var folder = d.Path.Contains( '/' ) ? d.Path.Substring( 0, d.Path.LastIndexOf( '/' ) ) : "";
		var name = d.Path.Substring( d.Path.LastIndexOf( '/' ) + 1 );
		var saved = Scripts.Save( folder, name, d.Buf.Text );
		if ( saved is null ) { Say( "That file name is not usable", true ); return; }
		d.Path = saved; d.Saved = d.Buf.Text;
		Say( "Saved " + saved, false );
	}

	public static void SaveAsDialog()
	{
		var d = Doc;
		if ( d is null ) return;
		Dialog = "saveas";
		var n = d.Path.Length > 0 ? d.Path.Replace( ".txt", "" ) : ( SelectedFolder.Length > 0 ? SelectedFolder + "/" : "" ) + E2Scripts.ScriptName( d.Buf.Text );
		DialogText = n;
		Touch();
	}

	public static void SaveAs( string name )
	{
		var d = Doc;
		if ( d is null ) return;
		name = ( name ?? "" ).Trim();
		var folder = "";
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) { folder = name.Substring( 0, slash ); name = name.Substring( slash + 1 ); }
		if ( name.Length == 0 ) { Say( "Give the script a file name first", true ); return; }
		var saved = Scripts.Save( folder, name, d.Buf.Text );
		if ( saved is null ) { Say( "That file name is not usable", true ); return; }
		d.Path = saved; d.Saved = d.Buf.Text;
		Dialog = "";
		Say( "Saved " + saved, false );
	}

	public static void DeleteFile( string rel )
	{
		if ( Scripts.Delete( rel ) ) Say( "Deleted " + rel, false );
		foreach ( var d in Docs.Where( d => d.Path == rel ) ) d.Path = "";
		Touch();
	}

	// ---- validate / upload ----

	public static bool Validate( bool announce = true )
	{
		var d = Doc;
		if ( d is null ) return false;
		Diags = E2Syntax.Validate( d.Buf.Text );
		var err = Diags.FirstOrDefault( x => x.IsError );
		if ( err is not null ) { Say( err.Display, true, err.Line, err.Col ); return false; }
		if ( announce ) Say( "Validation successful", false );
		return true;
	}

	public static void Upload()
	{
		var d = Doc;
		if ( d is null ) return;
		if ( !Validate( false ) ) return;
		E2EditorHub.RaiseUpload( d.Buf.Text );
		Say( "Uploaded " + d.Buf.Text.Length + " characters as the Expression 2 tool's script", false );
	}

	public static E2Diagnostic ErrorOf( E2Doc d ) => Doc == d ? Diags.FirstOrDefault( x => x.IsError ) : null;
}
