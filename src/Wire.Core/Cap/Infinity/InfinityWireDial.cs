using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Infinity;

/// <summary>lua/entities/stargate_infinity/modules/wire_dial.lua: the wire dialling members of ENT.Sequence (see InfinityDialling.cs).</summary>
public partial class InfinitySequence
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
		action.Add( Sound( s, 0.4 ) ); // Chevron Locked
		action.Add( C7() ); // Animate chevron 7
		action.Add( Chevs( 7, 1 ) ); // Wire
		action.Add( ActChev( 7, true, 1.3 ) ); // Chevron7 lights up
		action.Add( ChevWire( dialchev ) );
		action.Add( Chevs( s, 1 ) ); // Wire
		action.Add( W( "Chevron", dialchev ) ); // Wire
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		action.Add( W( "Dialing Symbol", "" ) ); // Wire
		action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
		action.Add( ActChev( s, true, 0.4 ) ); // The new chevron is getting locked in
		action.Add( Chevs( 7, 0 ) ); // Wire
		action.Add( ActChev( 7, false, 0.4 ) ); // Chevron 7 goes off
		action.Add( Act.Of<bool>( Ent.BlockWire, 0, false ) ); // Block wire

		return action;
	}

	//################# Chevron 7 lock sequence by AlexALX
	public override ActionList SeqChevron7Lock( int dialchev, List<string> address, bool fail = false, bool busy = false )
	{
		var action = New();
		var dialaddress = "";
		var dialsymbol = "";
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
		if ( !fail || busy )
		{
			action.Add( ActChev( 7, true ) ); // Chevron7 lights up
			action.Add( Chevs( 7, 1 ) ); // Wire
			if ( !fail )
			{
				action.Add( W( "Chevron Locked", 1 ) ); // Wire
				action.Add( W( "Chevron", dialchev ) ); // Wire
			}
		}
		action.Add( C7( 0, true ) ); // Animate chevron 7
		if ( !fail )
			action.Add( ChevWire( dialchev ) );
		action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
		action.Add( Sound( 7, 2.0 ) ); // Chevron Locked
		if ( fail )
			action.Add( W( "Chevron", -dialchev ) ); // Wire
		if ( !fail )
		{
			action.Add( W( "Dialing Symbol", "" ) ); // Wire
			action.Add( W( "Dialing Address", dialaddress ) ); // Wire
			action.Add( ChevWire( dialchev + 1 ) );
		}
		return action;
	}
}
