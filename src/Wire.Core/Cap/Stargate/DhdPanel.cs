using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;

namespace Wire.Cap.Stargate;

/// <summary>
/// Logic of the DHD dial menu (StarGate.VGUI.Menu type 2, opened by the central button while nothing is entered):
/// the 36 glyphs, address entry (6 to 8 symbols, no repeats, '#' the point of origin), and the dial.
/// </summary>
public sealed class DhdPanel
{
	public const string Glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
	public const char Origin = '#';

	public bool AllowGroups = true;
	public bool Local;
	public string Address { get; private set; } = "";

	/// <summary>Symbols the address may hold: 6 locally, 9 with the group system (7 or 8 plus the origin).</summary>
	public int MaxSymbols => AllowGroups && !Local ? 8 : 6;

	public bool Has( char c ) => Address.IndexOf( c ) >= 0;
	public bool HasOrigin => Has( Origin );

	public bool Add( char c )
	{
		c = char.ToUpperInvariant( c );
		if ( Has( c ) || HasOrigin ) return false;
		if ( c == Origin ) { if ( Address.Length < 6 ) return false; Address += c; return true; }
		if ( Glyphs.IndexOf( c ) < 0 || Address.Length >= MaxSymbols ) return false;
		Address += c;
		return true;
	}

	/// <summary>Clicking a glyph that is already entered removes it (as pressing it again on the DHD does).</summary>
	public bool Toggle( char c )
	{
		c = char.ToUpperInvariant( c );
		if ( !Has( c ) ) return Add( c );
		Address = Address.Remove( Address.IndexOf( c ), 1 );
		return true;
	}

	public void Backspace() { if ( Address.Length > 0 ) Address = Address[..^1]; }
	public void Clear() => Address = "";
	public void Set( string a ) { Clear(); foreach ( var c in a ) if ( !Add( c ) ) break; }

	public bool CanDial => Address.Replace( "#", "" ).Length >= 6;

	/// <summary>What is sent to the gate: the address with its origin symbol.</summary>
	public string DialString() => HasOrigin ? Address : Address + Origin;

	/// <summary>The red button: dial the entered address on the DHD's gate (chevron lock sequence). False when the dial is refused.</summary>
	public bool Dial( StargateHost host, CapEntityDevice dhd )
	{
		if ( !CanDial ) return false;
		var ok = host.DialFromPanel( dhd, DialString() );
		if ( ok ) Clear();
		return ok;
	}
}
