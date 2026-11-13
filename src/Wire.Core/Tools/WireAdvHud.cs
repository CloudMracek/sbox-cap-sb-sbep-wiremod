using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Tools;

/// <summary>How a HUD row is marked (wire_adv DrawList: the rounded box behind the row).</summary>
public enum AdvHighlight
{
	None,
	/// <summary>Color(0,150,0,192): the selected port.</summary>
	Green,
	/// <summary>Color(0,0,150,192): an input already picked.</summary>
	Picked,
	/// <summary>Color(100,100,175,192): a picked input that is also the current index (or Alt held).</summary>
	PickedCurrent,
}

/// <summary>One line of a HUD list.</summary>
public sealed class AdvHudRow
{
	public string Name = "";
	/// <summary>"xN" counter for equal picked inputs (0 or 1: none).</summary>
	public int Count;
	/// <summary>Description lines drawn in a box beside the row (empty: none).</summary>
	public List<string> Desc = new();
	public AdvHighlight Highlight;
	/// <summary>Greyed out: nothing picked can be wired to it.</summary>
	public bool Blocked;
	/// <summary>Drawn red: the input already has a wire.</summary>
	public bool Wired;
}

/// <summary>One of the three boxes of the wiring tool's HUD: Inputs, Outputs, Selected.</summary>
public sealed class AdvHudList
{
	public string Title = "";
	public List<AdvHudRow> Rows = new();
	/// <summary>Trebuchet size picked by fitFont (24 down to 14).</summary>
	public int FontSize = 24;
	/// <summary>Height of one line in pixels for that font.</summary>
	public int LineHeight;
}

/// <summary>What wire_adv:DrawHUD draws for the current frame.</summary>
public sealed class AdvHudModel
{
	public AdvHudList? Inputs, Outputs, Selected;
	public int Stage;
	public bool Any => Inputs != null || Outputs != null || Selected != null;
}

public sealed partial class WireAdvSession<TEnt> where TEnt : class
{
	/// <summary>Source font heights of "Trebuchet MS" (draw.GetFontHeight) for the sizes the tool picks from.</summary>
	public static int FontHeight( int size ) => (int)Math.Ceiling( size * 1.17 );

	/// <summary>fitFont: the largest font (24..14, step 2) in which <paramref name="lines"/> lines fit in <paramref name="maxSize"/> pixels.</summary>
	public static int FitFont( int lines, int maxSize )
	{
		for ( int size = 24; size > 14; size -= 2 )
			if ( FontHeight( size ) * lines <= maxSize ) return size;
		return 14;
	}

	/// <summary>
	/// DrawHUD: the Inputs list (stage 0), the Outputs list (stage 1 and 2) and the Selected list of the entity under the crosshair
	/// (at stage 2 the entity the output is picked on). <paramref name="alt"/> is the Walk key, <paramref name="screenW"/>/<paramref name="screenH"/> the screen size.
	/// </summary>
	public AdvHudModel BuildHud( TEnt? aimed, bool alt, int screenW, int screenH )
	{
		var m = new AdvHudModel { Stage = Stage };
		var ent = Stage == 2 ? CurrentEntity : aimed;
		if ( ent == null || !isValid( ent ) ) return m;
		var inputs = Inputs( ent );
		var outputs = Outputs( ent );
		bool constValue = classOf( ent ) == "gmod_wire_value";

		if ( inputs.Count > 0 && Stage == 0 ) m.Inputs = BuildList( "Inputs", inputs, ent, alt, screenW, screenH, constValue );
		if ( outputs.Count > 0 && Stage > 0 ) m.Outputs = BuildList( "Outputs", outputs, ent, alt, screenW, screenH, constValue );
		if ( wiring.Count > 0 )
		{
			var sel = Selected().Select( s => new AdvPort( s.Name, s.Type ) ).ToList();
			var counts = Selected().ToDictionary( s => (s.Name, s.Type), s => s.Count );
			m.Selected = BuildList( "Selected", sel, ent, alt, screenW, screenH, false, counts );
		}
		return m;
	}

	AdvHudList BuildList( string title, IReadOnlyList<AdvPort> ports, TEnt ent, bool alt, int screenW, int screenH, bool constValue,
		Dictionary<(string, string), int>? counts = null )
	{
		int size = FitFont( ports.Count, screenH - 32 );
		var list = new AdvHudList { Title = title, FontSize = size, LineHeight = FontHeight( size ) };
		for ( int i = 0; i < ports.Count; i++ )
		{
			var p = ports[i];
			var (hl, diff) = IsHighlighted( title, ports, ent, i, alt );
			var row = new AdvHudRow
			{
				Name = p.Name + (p.Type != "NORMAL" ? " [" + p.Type + "]" : ""),
				Count = counts != null && counts.TryGetValue( (p.Name, p.Type), out var c ) ? c : 0,
				Wired = p.Wired,
				Blocked = IsBlockedRow( title, ports, ent, i, alt ),
			};
			if ( hl )
			{
				row.Highlight = diff ? (Index == i || alt ? AdvHighlight.PickedCurrent : AdvHighlight.Picked) : AdvHighlight.Green;
			}
			if ( !string.IsNullOrEmpty( p.Desc ) && (Stage == 0 || Stage == 2 || constValue) && ((Index == i && !alt) || constValue) )
				row.Desc = DescLines( p.Desc!, constValue, size, screenW );
			list.Rows.Add( row );
		}
		return list;
	}

	/// <summary>The description box text: split at newlines, halved while it would run off the right of the screen (constant values: one line, never wrapped).</summary>
	static List<string> DescLines( string desc, bool constValue, int size, int screenW )
	{
		var lines = constValue ? new List<string> { desc.Trim() } : desc.Split( '\n' ).Select( l => l.Trim() ).ToList();
		if ( constValue ) return lines;
		double cw = size * 0.5;
		for ( int guard = 0; guard < 10 && lines.Max( l => l.Length ) * cw + 400 > screenW; guard++ )
		{
			var next = new List<string>();
			foreach ( var l in lines ) { next.Add( l[..(l.Length / 2)] ); next.Add( l[(l.Length / 2)..] ); }
			lines = next;
		}
		return lines;
	}

	/// <summary>IsHighlighted: whether the row gets a box, and whether it is the "different colour" one (an input already picked).</summary>
	(bool, bool) IsHighlighted( string list, IReadOnlyList<AdvPort> tbl, TEnt ent, int idx, bool alt )
	{
		if ( list == "Outputs" && Stage == 2 )
		{
			if ( alt ) // everything that will be wired to
			{
				var o = tbl[idx];
				foreach ( var w in Selected() )
				{
					if ( IsMatch( w.Name, w.Type, o.Name, o.Type, true ) ) return (true, false);
					if ( autoLookup.TryGetValue( w.Type, out var a ) && a is { } ai && tbl[ai].Type == o.Type ) return (true, false);
				}
				return (false, false);
			}
			return (Index == idx, false);
		}
		if ( list == "Selected" && Stage == 2 && alt )
		{
			var outputs = Outputs( ent );
			var s = tbl[idx];
			if ( outputs.Any( o => IsMatch( s.Name, s.Type, o.Name, o.Type, true ) ) ) return (true, false);
			if ( autoLookup.TryGetValue( s.Type, out var a ) && a != null ) return (true, false);
			return (false, false);
		}
		if ( list == "Inputs" && Stage == 0 )
		{
			if ( FindWiring( ent, tbl[idx].Name, tbl[idx].Type ) != null ) return (true, true);
			return (Index == idx || alt, false);
		}
		return (false, false);
	}

	bool IsBlockedRow( string list, IReadOnlyList<AdvPort> tbl, TEnt ent, int idx, bool alt )
	{
		if ( list == "Outputs" && Stage > 0 ) return IsBlocked( tbl[idx] );
		if ( list == "Selected" && Stage == 2 )
		{
			var outputs = Outputs( ent );
			if ( outputs.Count == 0 ) return false;
			if ( alt ) return !outputs.Any( o => o.Type == tbl[idx].Type );
			return tbl[idx].Type != outputs[Math.Clamp( Index, 0, outputs.Count - 1 )].Type;
		}
		return false;
	}
}
