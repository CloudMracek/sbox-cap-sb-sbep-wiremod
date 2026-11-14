using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Movie;

/// <summary>lua/entities/stargate_movie/modules/wire_dial.lua: the wire dialling members of ENT.Sequence (see MovieDialling.cs).</summary>
public partial class MovieSequence
{
	/*
		Wire dialling by AlexALX (c) 2011
	*/

	//################# Before first chevron sequence by AlexALX
	public override ActionList SeqFirstActivation()
	{
		var action = New();
		action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0, false, false, false, true, false ) );
		for ( var i = 1; i <= 9; i++ )
			action.Add( ActChev( i, false ) );
		action.Add( Chevs( 0, 0 ) ); // Wire
		return action;
	}

	//################# Encode chevron sequence by AlexALX
	public override ActionList SeqEncodeChevron( int dialchev, List<string> address )
	{
		var action = New();
		var dialaddress = "";
		var dialsymbol = "";
		var classicmode = false;
		var chevlight = false;
		var sgctype = false;
		if ( dialchev == 1 )
		{
			if ( Ent.Classic ) { classicmode = true; Ent.ClassicMode = true; } else Ent.ClassicMode = false;
			if ( classicmode ) Ent.Sounds = Ent.SoundsClassic; else Ent.Sounds = Ent.SoundsBak;
			if ( Ent.ChevLight ) { chevlight = true; Ent.LightMode = true; } else Ent.LightMode = false;
		}
		else if ( dialchev == 0 )
		{
			Ent.ClassicMode = false;
			Ent.LightMode = false;
		}
		else
		{
			classicmode = Ent.ClassicMode;
			chevlight = Ent.LightMode;
		}
		if ( classicmode && Ent.RingInbound )
			sgctype = true;
		for ( var i = 1; i <= dialchev; i++ )
		{
			if ( At( address, i ) != null )
			{
				dialaddress = dialaddress + At( address, i );
				if ( i == dialchev )
					dialsymbol = At( address, i )!;
			}
		}
		action.Add( Act.Of<bool>( Ent.BlockWire, 0, true ) ); // Block wire
		action.Add( Ring( false ) ); // Stop the ring
		var s = dialchev;
		if ( dialchev == 7 || dialchev == 8 )
			s = s + 1;
		if ( sgctype )
		{
			action.Add( Sound( s, 0.4, false, false, false, true ) ); // Chevron Locked
			action.Add( DialSym( dialsymbol, s ) );
			action.Add( ChevAnim( s, classicmode ) ); // Animate chevron
			action.Add( W( "Chevron", dialchev ) ); // Wire
			action.Add( W( "Dialing Address", dialaddress ) ); // Wire
			action.Add( W( "Dialing Symbol", "" ) ); // Wire
			action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
			action.Add( ChevWire( dialchev ) );
			action.Add( Chevs( s, 1 ) ); // Wire
			action.Add( ChevLight( s, true, 1.8 ) ); // Chevron lights up
		}
		else
		{
			action.Add( DialSym( dialsymbol, s ) );
			action.Add( ChevAnim( s, classicmode ) ); // Animate chevron
			action.Add( W( "Chevron", dialchev ) ); // Wire
			action.Add( W( "Dialing Address", dialaddress ) ); // Wire
			action.Add( W( "Dialing Symbol", "" ) ); // Wire
			action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
			action.Add( ChevWire( dialchev ) );
			action.Add( Chevs( s, 1 ) ); // Wire
		}
		if ( classicmode )
		{
			if ( !sgctype )
			{
				action.Add( Sound( s, 1.7, false, false, false, true ) ); // Chevron Locked
				action.Add( ChevLight( s, true, 0.8 ) ); // Chevron lights up
			}
		}
		else
		{
			if ( chevlight )
			{
				action.Add( Sound( s, 1.7 ) ); // Chevron Locked
				action.Add( ChevLight( s, true, 0.8 ) );
			}
			else
				action.Add( Sound( s, 2.5 ) ); // Chevron Locked
		}
		action.Add( Act.Of<bool>( Ent.BlockWire, 0, false ) ); // Block wire

		return action;
	}

	//################# Chevron 7 lock sequence by AlexALX
	public override ActionList SeqChevron7Lock( int dialchev, List<string> address, bool fail = false, bool busy = false )
	{
		var action = New();
		var dialaddress = "";
		var dialsymbol = "";
		var classicmode = false;
		var chevlight = false;
		var sgctype = false;
		if ( dialchev == 1 )
		{
			if ( Ent.Classic ) { classicmode = true; Ent.ClassicMode = true; } else Ent.ClassicMode = false;
			if ( classicmode ) Ent.Sounds = Ent.SoundsClassic; else Ent.Sounds = Ent.SoundsBak;
			if ( Ent.ChevLight ) { chevlight = true; Ent.LightMode = true; } else Ent.LightMode = false;
		}
		else if ( dialchev == 0 )
		{
			Ent.ClassicMode = false;
			Ent.LightMode = false;
		}
		else
		{
			classicmode = Ent.ClassicMode;
			chevlight = Ent.LightMode;
		}
		if ( classicmode && Ent.RingInbound )
			sgctype = true;
		for ( var i = 1; i <= dialchev; i++ )
		{
			if ( At( address, i ) != null )
			{
				dialaddress = dialaddress + At( address, i );
				if ( i == dialchev )
					dialsymbol = At( address, i )!;
			}
		}
		action.Add( Act.Of<bool>( Ent.BlockWire, 0, true ) ); // Block wire
		action.Add( DialSym( dialsymbol, dialchev ) );
		action.Add( Ring( false ) ); // Stop the ring
		action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
		action.Add( ChevWire( dialchev ) );
		if ( !fail || busy )
		{
			action.Add( Chevs( 7, 1 ) ); // Wire
			if ( classicmode )
			{
				action.Add( ChevAnim( 7, true ) ); // Animate chevron
				if ( !fail || busy )
				{
					action.Add( W( "Chevron", dialchev ) ); // Wire
					action.Add( W( "Chevron Locked", 1 ) ); // Wire
				}
				if ( sgctype )
				{
					action.Add( Sound( 7, 0, false, false, false, true ) ); // Chevron Locked
					action.Add( ChevLight( 7, true, 2.0 ) ); // Chevron lights up
				}
				else
				{
					action.Add( Sound( 7, 1.5, false, false, false, true ) ); // Chevron Locked
					action.Add( ChevLight( 7, true, 0.5 ) ); // Chevron lights up
				}
			}
			else
			{
				for ( var c = 1; c <= dialchev; c++ )
					action.Add( ActChev( c, true ) );
				if ( chevlight )
					action.Add( ChevLight( 7, true ) );
				action.Add( W( "Chevron", dialchev ) ); // Wire
				action.Add( W( "Chevron Locked", 1, 2.0 ) ); // Wire
			}
			action.Add( W( "Chevron", -dialchev ) ); // Wire
		}
		else
		{
			if ( classicmode )
			{
				action.Add( ChevAnim( 7, true ) ); // Animate chevron
				action.Add( Sound( 7, 2.0, false, false, false, true ) ); // Chevron Locked
			}
			else
			{
				for ( var c = 1; c <= dialchev; c++ )
					action.Add( ActChev( c, true ) );
				action.Add( Fake( 1.5 ) ); // Wire
			}
			action.Add( W( "Chevron", -dialchev ) ); // Wire
		}
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire

		if ( !fail )
		{
			action.Add( ChevWire( dialchev + 1 ) );
			action.Add( W( "Dialing Symbol", "" ) ); // Wire
		}
		return action;
	}
}
