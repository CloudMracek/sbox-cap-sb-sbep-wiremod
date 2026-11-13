using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Cap.Stargate;

/// <summary>One line of the address book (SAddressSelect's DListView): glyph address with origin, address with group suffix, group / type name, gate name, blocked.</summary>
public sealed record DhdMenuRow( string Glyphs, string Address, string Group, string Name, bool Blocked );

/// <summary>
/// The list the DHD dial menu shows (stargatemenus.lua SAddressSelect:AddGatesToList): every other public gate of the same kind,
/// with the group suffix that must be dialled from this gate's group, filtered by the search words.
/// </summary>
public static class DhdMenu
{
	public static string GroupName( string g ) => g switch
	{
		"M@" => "Milky Way", "P@" => "Pegasus", "I@" => "Ida (asgard)", "OT" => "Othala galaxy", "O@" => "Ori galaxy",
		"U@#" => "Universe", "SGI" => "Seed ship", "DST" => "Destiny",
		_ => "Custom",
	};

	/// <summary>PANEL:Find, words mode: every word of the needle occurs in the haystack.</summary>
	public static bool Find( string h, string n )
	{
		h = h.ToUpperInvariant();
		foreach ( var w in n.ToUpperInvariant().Split( new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries ) ) if ( !h.Contains( w ) ) return false;
		return true;
	}

	public static List<DhdMenuRow> Rows( SgNetwork net, SgGate self, string search )
	{
		var rows = new List<DhdMenuRow>();
		var seen = new HashSet<string>();
		bool super = self.Kind == GateKind.Supergate;
		bool groupAllowed = !super && net.Cfg.GroupSystem;
		bool canDialGroups = net.Cfg.CanDialGroupsDhd;
		bool localGate = self.Local || !canDialGroups;
		bool sguSelf = self.Kind == GateKind.Universe;
		search ??= "";
		foreach ( var v in net.Gates )
		{
			if ( v == self || v.Private || (v.Kind == GateKind.Supergate) != super ) continue;
			var address = v.Address; var name = v.Name ?? "";
			if ( address.Length == 0 ) continue;
			if ( super )
			{
				if ( search.Length == 0 || Find( address, search ) || name.Length > 0 && Find( name, search ) )
					rows.Add( new DhdMenuRow( address, address, "", name.Length == 0 ? "N/A" : name, false ) );
				continue;
			}
			if ( groupAllowed )
			{
				var group = v.Group;
				bool sguV = v.Kind == GateKind.Universe;
				if ( group.Length == 0 ) continue;
				if ( !((!v.Local && !self.Local && !localGate) || self.Group == group || sguV && sguSelf) ) continue;
				if ( address == self.Address && group == self.Group ) continue;
				double range = (self.Pos - v.Pos).Length, cRange = net.Cfg.SguFindRange;
				if ( self.Group != group && (!sguV || !sguSelf) || cRange > 0 && range > cRange && self.Group.Length == 3 )
				{
					if ( v.Local || self.Local ) continue;
					address += self.Group.Length == 3 && group.Length == 3 || self.Group.Length == 2 && group.Length == 2 ? group[..1] : group;
					if ( group.Length == 2 && self.Group.Length == 3 ) address += "#";
				}
				var a2 = (address.Replace( "#", "" ) + "#"); if ( a2.Length > 9 ) a2 = a2[..9];
				if ( seen.Contains( address ) ) continue;
				if ( search.Length > 0 && !(Find( address, search ) || name.Length > 0 && Find( name, search )) ) continue;
				seen.Add( address );
				rows.Add( new DhdMenuRow( a2, address, GroupName( group ), name.Length == 0 ? "N/A" : name, v.Blocked ) );
			}
			else
			{
				if ( search.Length > 0 && !(Find( address, search ) || name.Length > 0 && Find( name, search )) ) continue;
				var a2 = (address.Replace( "#", "" ) + "#"); if ( a2.Length > 9 ) a2 = a2[..9];
				if ( canDialGroups || address.Length == 6 ) rows.Add( new DhdMenuRow( a2, address, "", name.Length == 0 ? "N/A" : name, v.Blocked ) );
			}
		}
		return rows;
	}

	/// <summary>The address field's input rule (SAddressSelect TextEntry.OnTextChanged): upper case, only the allowed symbols, no repeats, at most max.
	/// Group system: 0-9 A-Z @ (and # unless local); galaxy mode: 1-9 A-Z @ ! with '@' as 7th and '!' as 8th symbol only.</summary>
	public static string Filter( string text, bool groupSystem, bool local, int max )
	{
		var sb = new System.Text.StringBuilder();
		foreach ( var c0 in (text ?? "").ToUpperInvariant() )
		{
			bool ok = groupSystem
				? c0 is >= '0' and <= '9' or >= 'A' and <= 'Z' or '@' || c0 == '#' && !local
				: c0 is >= '1' and <= '9' or >= 'A' and <= 'Z' or '@' or '!';
			if ( ok && sb.ToString().IndexOf( c0 ) < 0 ) sb.Append( c0 );
		}
		var t = sb.ToString();
		if ( groupSystem ) return t.Length > max ? t[..max] : t;
		for ( int i = 0; i < 6 && i < t.Length; i++ ) if ( t[i] is '@' or '!' ) { t = t[..i]; break; }
		t = t.Length >= 8 && t[7] == '!' ? t[..8] : t.Length >= 7 && t[6] == '@' ? t[..7] : t.Length > 6 ? t[..6] : t;
		return max == 6 && t.Length > 6 ? t[..6] : t;
	}

	/// <summary>What is dialled for a typed or listed address: the symbols without '#', then '#', cut to 9 (the "address2" column).</summary>
	public static string DialString( string address )
	{
		var a = (address ?? "").ToUpperInvariant().Replace( " ", "" ).Replace( "#", "" ) + "#";
		return a.Length > 9 ? a[..9] : a;
	}
}
