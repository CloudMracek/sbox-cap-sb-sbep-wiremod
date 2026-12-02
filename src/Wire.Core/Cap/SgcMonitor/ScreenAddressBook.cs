#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>lua/entities/sgc_monitor/screens/address_book.lua: the "Address book" screen (ID 2), the server and the client half in one class.</summary>
public sealed class ScreenAddressBook : SgcMonitorScreen
{
	public ScreenAddressBook() { Name = "Address book"; ID = 2; }

	// if SERVER then
	public double Selected, Scroll, OldScroll;
	/// <summary>self.Scrolling: false (null), or the direction; 0 is a truthy number in the Lua.</summary>
	public double? Scrolling;
	public double Count;

	// client
	public List<string?> Symbols = new();
	public double SymbolsTimer;
	/// <summary>self.Scrooling (sic): the time of the last scroll sound; false when none.</summary>
	public double? Scrooling;

	public override void Bind()
	{
		if ( SERVER ) return;
		BindMonitorVar( "ABScroll", "Sound", ( _, _, _, _ ) => { Scrooling = CurTime(); } );
	}

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER )
		{
			Selected = 0;
			Scroll = 0;
			OldScroll = 0;
			Scrolling = null;
		}
		else
		{
			Symbols = new();
			SymbolsTimer = CurTime() - 1;
		}
	}

	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER )
		{
			if ( !curr ) return;
			var count = GetServerBool( "Connected", false ) ? GetServerInt( "AddressCount", 0 ) : 0;
			if ( Scrolling != null )
			{
				Scroll = math.Clamp( Scroll + dT * 4 * Scrolling.Value, 0, count - 1 );
				SetMonitorFloat( "ABScroll", Scroll );
			}
			else if ( count == 0 && ( Scroll != 0 || Selected != 0 ) )
			{
				Scrolling = 0;
				Selected = 0;
			}
			if ( Selected < Math.Floor( Scroll ) && Math.Floor( Scroll ) < count )
			{
				Selected = Math.Floor( Scroll );
			}
			var max = Math.Floor( Scroll ) != Scroll ? 7 : 6;
			if ( Selected > Math.Floor( Scroll ) + max )
			{
				Selected = Math.Floor( Scroll ) + max;
			}
			if ( Selected > count - 1 )
			{
				Selected = count - 1;
			}
			if ( Scroll > count && count < Count )
			{
				var min = Count - Scroll;
				Scroll = count - min;
				SetMonitorFloat( "ABScroll", Scroll );
			}
			Count = count;
			SetMonitorInt( "ABSelected", (int)Selected );
			//self:SetMonitorBool("ABScrolling", self.OldScroll ~= self.Scroll)
			//self.OldScroll = self.Scroll
			//
		}
		else
		{
			if ( !curr ) return;
			if ( CurTime() - SymbolsTimer > 0.1 )
			{
				var str = "";
				for ( var i = 1; i <= 14; i++ )
				{
					if ( math.random() > 0.5 ) { while ( Symbols.Count < i ) Symbols.Add( null ); Symbols[i - 1] = randstr[math.random( 1, randstr.Length ) - 1].ToString(); }
				}
				SymbolsTimer = CurTime();
			}

			if ( Scrooling != null && CurTime() - Scrooling.Value > 0.15 ) Scrooling = null;
		}
	}

	public override bool Trigger( bool curr, int key, bool value )
	{
		if ( !curr ) return false;
		var count = GetServerBool( "Connected", false ) ? GetServerInt( "AddressCount", 0 ) : 0;
		if ( count == 0 )
		{
			return false;
		}
		if ( GetMonitorBool( "ServerConnected", false ) )
		{
			// \, iris toggle
			if ( key == 92 && value ) SgcServerLink.Call( Entity.Server!, "ToggleIris" );
			// Backspace, close gate
			if ( key == 127 && GetServerBool( "Connected", false ) && GetServerBool( "Active", false ) && value ) SgcServerLink.Call( SgcServerLink.Ent( Entity.Server!, "LockedGate" )!, "AbortDialling" );
		}
		if ( key == StarGate.KeysConst[KEY_ENTER] && value )
		{
			( (ScreenDialComp)Entity.Screens[1] ).EnteredAddress = GetServerString( "Address" + ( GetMonitorInt( "ABSelected", 0 ) + 1 ), "" );
			Entity.Screen = 1;
		}
		if ( key == 17 && value ) Selected = math.Clamp( Selected - 1, 0, count - 1 );
		if ( key == 18 && value ) Selected = math.Clamp( Selected + 1, 0, count - 1 );
		if ( key == 151 && value ) Scrolling = 1;
		if ( key == 151 && !value ) Scrolling = null;
		if ( key == 152 && value ) Scrolling = -1;
		if ( key == 152 && !value ) Scrolling = null;

		return false;
	}

	// else
	static readonly int MainFrame = surface.GetTextureID( "glebqip/address_book_1/mainframe" );
	static readonly int Address7 = surface.GetTextureID( "glebqip/address_book_1/address" );
	static readonly int Address8 = surface.GetTextureID( "glebqip/address_book_1/address8" );
	static readonly int Address9 = surface.GetTextureID( "glebqip/address_book_1/address9" );

	static readonly WireColor Red = Color( 239, 0, 0 );

	static readonly string[] gates = { "STD", "MOV", "INF", "ATL", "TOL", "UNI" };

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );

		var count = GetServerBool( "Connected", false ) ? GetServerInt( "AddressCount", 0 ) : 0;
		var scr = Mod( GetMonitorFloat( "ABScroll", 0 ), 1 );
		var scrg = Math.Floor( GetMonitorFloat( "ABScroll", 0 ) );
		var add = scrg - GetMonitorInt( "ABSelected", 0 );
		for ( var i = 0; i <= Math.Min( 7, count - scrg - 1 ); i++ )
		{

			render.SetScissorRect( 14, 54, 413, 302, true );
			var id = ( i + scrg + 1 );
			var min = GetServerString( "Address" + Lua.Num( id ), "" ).Length - 6;
			if ( min > 2 ) surface.SetTexture( Address9 ); else if ( min == 2 ) surface.SetTexture( Address8 ); else surface.SetTexture( Address7 );
			surface.DrawTexturedRectRotated( 212, 73 + ( i - scr ) * 35, 512, 32, 0 );

			var addr = GetServerString( "Address" + Lua.Num( id ), "" );
			for ( var i1 = 1; i1 <= addr.Length; i1++ ) draw.SimpleText( addr[i1 - 1].ToString(), "SGC_ABS1", 293 + ( i1 - 1 - min ) * 21, 79 + ( i - scr ) * 35, Color( 255, 255, 255 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			var text = TextEllipsis( GetServerString( "AddressName" + Lua.Num( id ), "" ), 90, "Marlett_15" );
			draw.SimpleText( text ?? "", "Marlett_15", 19, 65 + ( i - scr ) * 35, Color( 255, 255, 255 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			if ( GetServerBool( "AddressBlocked" + Lua.Num( id ), false ) )
			{
				draw.SimpleText( "BLOCKED!", "Marlett_12", 19, 80 + ( i - scr ) * 35, Red, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
				surface.SetDrawColor( Red );
			}
			else
			{
				surface.SetDrawColor( MainColor );
			}
			draw.SimpleText( "Dist:", "Marlett_12", 113, 63 + ( i - scr ) * 35, Color( 255, 255, 255 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			draw.SimpleText( "Group:", "Marlett_12", 113, 72 + ( i - scr ) * 35, Color( 255, 255, 255 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			draw.SimpleText( "Type:", "Marlett_12", 113, 81 + ( i - scr ) * 35, Color( 255, 255, 255 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			draw.SimpleText( Wire.Gates.G.Fmt( "%.02f kU", GetServerInt( "AddressDistance" + Lua.Num( id ), 0 ) / 1000.0 ), "Marlett_12", 147, 63 + ( i - scr ) * 35, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			draw.SimpleText( GetServerString( "AddressGalaxy" + Lua.Num( id ), "" ), "Marlett_12", 147, 72 + ( i - scr ) * 35, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			var gt = GetServerInt( "AddressType" + Lua.Num( id ), 1 );
			draw.SimpleText( gt >= 1 && gt <= gates.Length ? gates[gt - 1] : "", "Marlett_12", 147, 81 + ( i - scr ) * 35, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );

			render.SetScissorRect( 419, 54, 470, 302, true );
			draw.SimpleText( Wire.Gates.G.Fmt( "0x%08X", Math.Truncate( GetServerInt( "AddressCRC" + Lua.Num( id ), 0 ) / 2.0 ) ), "Marlett_10", 421, 65 + ( i - scr ) * 35, MainColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		}
		if ( count > 0 )
		{
			if ( GetServerBool( "AddressBlocked" + ( GetMonitorInt( "ABSelected", 0 ) + 1 ), false ) )
			{
				surface.SetDrawColor( SecondColor );
			}
			else
			{
				surface.SetDrawColor( Red );
			}
		}
		render.SetScissorRect( 14, 54, 413, 302, true );
		SgcDraw.OutlinedBox( 14, 57 + ( 0 - scr - add ) * 35, 396, 32, 1 );
		render.SetScissorRect( 0, 0, 0, 0, false );
		for ( var i = 1; i <= Symbols.Count; i++ )
		{
			if ( Symbols[i - 1] != null )
			{
				if ( i < 8 )
				{
					draw.SimpleText( Symbols[i - 1]!, "SGC_ABS", 1 + i * 28, 352, Color( 255, 255, 255 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				}
				else
				{
					draw.SimpleText( Symbols[i - 1]!, "SGC_ABS", 262 + ( i - 7 ) * 28, 352, Color( 255, 255, 255 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				}
			}
		}

		draw.SimpleText( "BILINEAR SEARCH ALGORITHM", "Marlett_15", 18, 333, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_BOTTOM );
		draw.SimpleText( os.date( "!%d.%m.%y %H:%M:%S" ), "Marlett_12", 473, 30, MainColor, TEXT_ALIGN_RIGHT, TEXT_ALIGN_BOTTOM );
		draw.SimpleText( "1", "Marlett_12", 226, 346, SecondColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		draw.SimpleText( "2", "Marlett_12", 261, 357, SecondColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
	}

	static readonly string randstr = BuildRandstr();
	static string BuildRandstr()
	{
		var s = "#?";
		for ( var i = 48; i <= 57; i++ ) s = s + (char)i;
		for ( var i = 64; i <= 90; i++ ) s = s + (char)i;
		return s;
	}
	// end
}
