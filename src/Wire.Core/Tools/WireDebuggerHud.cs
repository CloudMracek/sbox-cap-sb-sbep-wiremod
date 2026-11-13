using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Wire.Tools;

/// <summary>
/// The wire debugger tool (wire_debugger.lua + wire/server/debuggerlib.lua): the text of a debugged component
/// (updateForPlayer / formatPort) and the layout of the HUD box that lists them (DebuggerDrawHUD).
/// </summary>
public static class WireDebuggerHud
{
	static string F( string fmt, double v ) => v.ToString( fmt, CultureInfo.InvariantCulture );

	/// <summary>WireLib.Debugger.formatPort[type](value): types without a formatter print their own name.</summary>
	public static string FormatPort( string type, object? value, bool vertical )
	{
		switch ( type )
		{
			case "NORMAL": return F( "0.000", value is IConvertible c ? c.ToDouble( CultureInfo.InvariantCulture ) : 0 );
			case "STRING": return "\"" + value + "\"";
			case "VECTOR": case "ANGLE":
				return value switch
				{
					Vec3 v => $"({F( "0.0", v.X )},{F( "0.0", v.Y )},{F( "0.0", v.Z )})",
					Ang a => $"({F( "0.0", a.P )},{F( "0.0", a.Y )},{F( "0.0", a.R )})",
					_ => "(0.0,0.0,0.0)",
				};
			case "ENTITY": return value == null ? "(null)" : value.ToString() ?? "(null)";
			case "ARRAY":
				if ( value is IList list )
				{
					var sb = new StringBuilder();
					int i = 0;
					foreach ( var el in list )
					{
						if ( ++i > 10 ) break;
						sb.Append( i ).Append( '=' ).Append( el switch
						{
							double or int or float => FormatPort( "NORMAL", el, vertical ),
							Vec3 => FormatPort( "VECTOR", el, vertical ),
							Ang => FormatPort( "ANGLE", el, vertical ),
							string => FormatPort( "STRING", el, vertical ),
							_ => "No Display for " + el?.GetType().Name?.ToLowerInvariant(),
						} ).Append( vertical ? ",\n" : ", " );
					}
					return "{" + (sb.Length >= 2 ? sb.ToString( 0, sb.Length - 2 ) : "") + "}";
				}
				return "{}";
			default: return type;
		}
	}

	/// <summary>updateForPlayer: the info line block for one debugged component.</summary>
	public static string Describe( WireNode cmp, bool vertical )
	{
		var name = cmp.WireDebugName;
		if ( string.IsNullOrEmpty( name ) || name == "No Name" ) name = cmp.ClassName;
		var sb = new StringBuilder( name ).Append( " (" ).Append( cmp.EntIndex ).Append( ") - " );
		bool hasIn = cmp.Inputs is { Count: > 0 }, hasOut = cmp.Outputs is { Count: > 0 };
		if ( hasIn )
		{
			if ( vertical ) sb.Append( '\n' );
			sb.Append( "IN: " );
			if ( vertical ) sb.Append( '\n' );
			foreach ( var p in WireLib.Sorted( cmp.Inputs! ) )
				sb.Append( p.Name ).Append( ':' ).Append( FormatPort( p.Type, p.Value, vertical ) ).Append( vertical ? "\n" : "  " );
		}
		if ( hasOut )
		{
			if ( hasIn ) sb.Append( "\n " );
			if ( cmp.Inputs == null && vertical ) sb.Append( '\n' );
			sb.Append( "OUT: " );
			if ( vertical ) sb.Append( '\n' );
			foreach ( var p in WireLib.Sorted( cmp.Outputs! ) )
				sb.Append( p.Name ).Append( ':' ).Append( FormatPort( p.Type, p.Value, vertical ) ).Append( vertical ? "\n" : " " );
		}
		if ( cmp.Inputs == null && cmp.Outputs == null ) sb.Append( "No info" );
		return sb.ToString();
	}

	public sealed class Line { public string Text = ""; public double X; public int Y; }
	public sealed class Entry { public List<Line> Lines = new(); public bool Alt; }
	public sealed class Layout { public List<Entry> Entries = new(); public int LineCount; public double Width = 300; }

	/// <summary>DebuggerDrawHUD: splits every component text into trimmed lines, indents continuation lines, alternates the colour (white, green).</summary>
	public static Layout Build( IEnumerable<string> texts, bool vertical, Func<string, double> textWidth )
	{
		var layout = new Layout();
		bool alt = false;
		foreach ( var text in texts )
		{
			var entry = new Entry { Alt = alt };
			var parts = text.Split( '\n' );
			for ( int index = 0; index < parts.Length; index++ )
			{
				var t = parts[index].Trim();
				if ( t.Length == 0 ) continue;
				double x = 0;
				if ( index > 0 )
				{
					if ( vertical ) x = t == "OUT:" || t == "IN:" ? 17 : 42;
					else if ( entry.Lines.Count > 0 && entry.Lines[0].Text.IndexOf( "IN:", StringComparison.Ordinal ) is var at and >= 0 )
						x = textWidth( entry.Lines[0].Text[..at] );
				}
				entry.Lines.Add( new Line { Text = t, X = x, Y = layout.LineCount * 14 } );
				layout.LineCount++;
			}
			layout.Entries.Add( entry );
			alt = !alt;
		}
		double longest = 0;
		foreach ( var e in layout.Entries ) foreach ( var l in e.Lines ) longest = Math.Max( longest, textWidth( l.Text ) + l.X );
		layout.Width = longest + 16;
		return layout;
	}
}
