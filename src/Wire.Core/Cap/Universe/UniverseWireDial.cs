using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Universe;

/// <summary>lua/entities/stargate_universe/modules/wire_dial.lua: the wire dialling members of ENT.Sequence (see UniverseDialling.cs).</summary>
public partial class UniverseSequence
{
	/*
		Wire dialling by AlexALX (c) 2011
	*/

	//################# Before first chevron sequence by AlexALX
	public override ActionList SeqFirstActivation()
	{
		var action = New();
		action.Add( Act.Of<bool>( Ent.BlockWire, 0, true ) ); // Block wire
		action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0, false, false, false, true, false ) );
		action.Add( Act.Of<bool, bool, bool>( Ent.SetDialMode, 0, false, true, false ) );
		action.Add( Symbols( true ) ); // deactivate all symbols
		action.Add( Skin( 1, 0, false ) );
		action.Add( Sound( Ent.Sounds["Activate"], 90, math.random( 95, 100 ) ) );
		action.Add( Ramp( false, 1.4 ) ); // change the sgu ramp skin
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

		action.Add( Act.Of<int>( Ent.ChevronSound, 0, dialchev ) );
		action.Add( ChevWire( dialchev, 0 ) );
		action.Add( W( "Chevron", dialchev ) ); // Wire
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		action.Add( W( "Dialing Symbol", "" ) ); // Wire
		action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
		action.Add( Bearing( true ) ); // change the bearing skin
		action.Add( Skin( dialchev + 1, 1, false, dialsymbol ) ); // change the sgu skin
		action.Add( Bearing( false ) ); // change the bearing skin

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

		action.Add( ChevWire( dialchev, 0 ) );
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
		if ( fail && !busy )
			action.Add( W( "Chevron", -dialchev ) ); // Wire
		else
		{
			action.Add( Act.Of<int>( Ent.ChevronSound, 0, dialchev ) );
			action.Add( W( "Chevron", dialchev ) ); // Wire
			action.Add( W( "Chevron Locked", 1 ) ); // Wire
			action.Add( Bearing( true ) ); // change the bearing skin
			action.Add( Ramp( true ) ); // change the sgu ramp skin
			action.Add( Skin( dialchev + 1, 2, false, dialsymbol ) ); // change the sgu skin
			if ( fail )
				action.Add( W( "Chevron", -dialchev ) ); // Wire
			else
			{
				action.Add( W( "Dialing Symbol", "" ) ); // Wire
				action.Add( ChevWire( dialchev + 1, 0 ) );
			}
		}
		return action;
	}
}
