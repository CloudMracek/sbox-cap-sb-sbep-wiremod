using System;
using System.Collections.Generic;
using System.Text;

namespace Wire.Entities;

/// <summary>String helpers the wire entities share (wireshared.lua).</summary>
public static class WireText
{
	static string? Esc( char c ) => c switch
	{
		'n' => "\n", 'r' => "\r", 't' => "\t", '\\' => "\\", '\'' => "'", '"' => "\"",
		'a' => "\a", 'b' => "\b", 'f' => "\f", 'v' => "\v", _ => null,
	};

	static bool Hex( char c ) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

	/// <summary>WireLib.ParseEscapes: Lua escape sequences are replaced; invalid sequences stay as typed (gsub keeps a match whose callback returns false).</summary>
	public static string ParseEscapes( string s )
	{
		var sb = new StringBuilder();
		int p = 0;
		while ( p < s.Length )
		{
			if ( s[p] != '\\' ) { sb.Append( s[p++] ); continue; }
			// \\(.?)([^\\]?{7}}?)
			int q = p + 1;
			string i = q < s.Length ? s[q].ToString() : "";
			if ( i != "" ) q++;
			int a0 = q, n = 0;
			while ( n < 7 && q < s.Length && s[q] != '\\' ) { q++; n++; }
			if ( q < s.Length && s[q] == '}' ) q++;
			string arg = s.Substring( a0, q - a0 );
			string? rep = null;
			if ( i.Length == 1 && Esc( i[0] ) is { } e ) rep = e + arg;
			else if ( i == "x" )
			{
				if ( arg.Length >= 2 && Hex( arg[0] ) && Hex( arg[1] ) )
					rep = ((char)Convert.ToInt32( arg.Substring( 0, 2 ), 16)).ToString() + arg.Substring( 2 );
			}
			else if ( i.Length == 1 && i[0] >= '0' && i[0] <= '9' )
			{
				int k = 0;
				while ( k < 2 && k < arg.Length && arg[k] >= '0' && arg[k] <= '9' ) k++;
				int v = int.Parse( i + arg.Substring( 0, k ) );
				if ( v < 256 ) rep = ((char)v).ToString() + arg.Substring( k );
			}
			else if ( i == "u" )
			{
				int k = 1;
				while ( k < arg.Length && k <= 6 && Hex( arg[k] ) ) k++;
				if ( arg.Length > 0 && arg[0] == '{' && k > 1 && k < arg.Length && arg[k] == '}' )
				{
					int cp = Convert.ToInt32( arg.Substring( 1, k - 1 ), 16 );
					if ( cp <= 0x10ffff ) rep = Utf8Char( cp ) + arg.Substring( k + 1 );
				}
			}
			sb.Append( rep ?? "\\" + i + arg );
			p = q;
		}
		return sb.ToString();
	}

	/// <summary>utf8.char as Lua bytes (one char per byte).</summary>
	public static string Utf8Char( int cp )
	{
		var sb = new StringBuilder();
		if ( cp < 0x80 ) sb.Append( (char)cp );
		else if ( cp < 0x800 ) { sb.Append( (char)(0xC0 | (cp >> 6)) ).Append( (char)(0x80 | (cp & 0x3F)) ); }
		else if ( cp < 0x10000 ) { sb.Append( (char)(0xE0 | (cp >> 12)) ).Append( (char)(0x80 | ((cp >> 6) & 0x3F)) ).Append( (char)(0x80 | (cp & 0x3F)) ); }
		else { sb.Append( (char)(0xF0 | (cp >> 18)) ).Append( (char)(0x80 | ((cp >> 12) & 0x3F)) ).Append( (char)(0x80 | ((cp >> 6) & 0x3F)) ).Append( (char)(0x80 | (cp & 0x3F)) ); }
		return sb.ToString();
	}

	/// <summary>The keylist of gmod_wire_input / gmod_wire_output (input.GetKeyName for KEY_0 .. KEY_LAST), 1-based in Lua.</summary>
	public static readonly string[] KeyList = { "0","1","2","3","4","5","6","7","8","9","a","b","c","d","e","f","g","h","i","j","k","l","m","n","o","p","q","r","s","t","u","v","w","x","y","z","KP_INS","KP_END","KP_DOWNARROW","KP_PGDN","KP_LEFTARROW","KP_5","KP_RIGHTARROW","KP_HOME","KP_UPARROW","KP_PGUP","KP_SLASH","KP_MULTIPLY","KP_MINUS","KP_PLUS","KP_ENTER","KP_DEL","[","]","SEMICOLON","'","`",",",".","/","\\","-","=","ENTER","SPACE","BACKSPACE","TAB","CAPSLOCK","NUMLOCK","ESCAPE","SCROLLLOCK","INS","DEL","HOME","END","PGUP","PGDN","PAUSE","SHIFT","RSHIFT","ALT","RALT","CTRL","RCTRL","LWIN","RWIN","APP","UPARROW","LEFTARROW","DOWNARROW","RIGHTARROW","F1","F2","F3","F4","F5","F6","F7","F8","F9","F10","F11","F12","CAPSLOCKTOGGLE","NUMLOCKTOGGLE","SCROLLLOCKTOGGLE" };

	/// <summary>keylist[key] or "" (a missing or fractional index is nil).</summary>
	public static string KeyName( double key )
		=> key >= 1 && key <= KeyList.Length && key == Math.Floor( key ) ? KeyList[(int)key - 1] : "";
}
