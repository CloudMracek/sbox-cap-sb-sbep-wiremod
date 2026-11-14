using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Orlin;

/*
	Stargate SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	This program is free software: you can redistribute it and/or modify
	it under the terms of the GNU General Public License as published by
	the Free Software Foundation, either version 3 of the License, or
	(at your option) any later version.

	This program is distributed in the hope that it will be useful,
	but WITHOUT ANY WARRANTY; without even the implied warranty of
	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
	GNU General Public License for more details.

	You should have received a copy of the GNU General Public License
	along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

/// <summary>
/// ENT.Sequence of lua/entities/stargate_orlin (modules/dialling.lua) and its DialFail of init.lua. <see cref="Ent"/> is the gate (the Lua
/// <c>self</c> reaches it through the metatable of RegisterSequenceTable).
/// </summary>
public partial class OrlinSequence : StargateSequence
{
	public OrlinSequence( StargateOrlin ent ) : base( ent ) { }
	public new StargateOrlin Ent => (StargateOrlin)base.Ent;

	// FIXME: Todo - Rewrite this using "ANIM" like in "stargate_iris" sent.
	// ENT.Sequence = {};

	// ---- helpers of the translation: {f=..., v={...}, d=...} entries whose arguments are bound when Add is called ----

	/// <summary>{f=self.SetWire,v={self,name,value},d=d}</summary>
	Act W( string name, object? value, double d = 0 ) => Act.Of<string, object?>( Ent.SetWire, d, name, value is int i ? (double)i : value );
	/// <summary>{f=self.ActivateChevron,v={self,ch,b},d=d}</summary>
	Act ActChev( int ch, bool b, double d = 0 ) => Act.Of<int, bool>( Ent.ActivateChevron, d, ch, b );
	/// <summary>{f=self.EmitSound,v={self.Entity,path,level,pitch},d=d}</summary>
	Act Emit( string path, double level, double pitch, double d = 0 ) => Act.Of<string, double, double>( Ent.EmitSound, d, path, level, pitch );
	/// <summary>{f=self.SetStatus,v={self,a,b,c,d,e},d=d} with the 5 boolean form (missing values are nil: false)</summary>
	Act Status( double d, bool a, bool b, bool c = false, bool dd = false, bool e = false ) => Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, d, a, b, c, dd, e );
	/// <summary>{f=self.FakeDelay,v={self},d=d}</summary>
	Act Fake( double d ) => Act.Of( () => Ent.FakeDelay(), d );

	/// <summary>address[i] != nil: the 1 based entry or null.</summary>
	static string? At( List<string> address, int i ) => i >= 1 && i <= address.Count ? address[i - 1] : null;

	//#################  Milkyway gates - dialling sequence @aVoN
	// ATTENTION: The dialling time takes exactly 7 seconds with my gates (dialled in fast mode). When you code your own gates, make them take 7 seconds too!
	// You can check a dialling sequence's length with adding "print_r(delay)" to end of the stargate_base's ENT:RunAction() function
	public override ActionList Dial( bool inbound, bool fast, bool fail, bool busy )
	{
		var action = New();
		var count = Ent.DialledAddress.Count;
		var address = Ent.DialledAddress;
		if ( inbound && IsValid( Ent.Target ) && Ent.Target!.IsStargate )
		{
			count = Ent.Target.DialledAddress.Count;
		}
		else if ( inbound )
		{
			address = new List<string>();
		}
		//################# INBOUND AND DHD (fast) DIAL
		if ( fast || !fast )
		{
			var t = Ent.Target;
			action.Add( Status( 0, false, true, true ) ); // The first true tells, "we are in use", but the last tells wire NOT to indicate us as "Active". Otherwise, on a slow dial-in, a gate becomes "Wire-Active" even if it's not currently dialling
			action.Add( Status( 0.1, false, true ) ); // The 0.1 seconds prevents a bug where an incoming call overrides an outgoing (slow dial) and the first chevrons stays disabled (so we need definitely a shot delay!) - This additional 0.1 we take here has been removed on the chevron7-lock delay in the for loop below
			var add = 0.0;
			if ( IsValid( t ) )
			{
				add = Ent.CalcDelayFast( t!, inbound );
			}
			action.Add( Act.Of( Ent.GateSound, 6.9 + add ) );
			//Chevron 1-7
			for ( var i = 1; i <= 7; i++ )
			{
				// Chevron lights
				if ( i == 7 && fail )
				{
					action.Add( W( "Chevron", -count + 1 ) ); // Wire
				}
				else
				{
					var ii = i;
					action.Add( ActChev( i, true ) );
					action.Add( Act.Of( () => Ent.DHDSetChevron( ii, 0.05 ), 0 ) );
					//action:Add({f=self.SetWire,v={self,"Chevron",i},d=0}); -- Wire
				}
			}
		}
		if ( !fail )
		{
			var dialaddress = "";
			for ( var i = 1; i <= count - 1; i++ )
			{
				if ( true ) // tostring(address[i]) != nil: tostring is never nil, a missing entry is the string "nil"
				{
					dialaddress = dialaddress + ( At( address, i ) ?? "nil" );
				}
			}
			action.Add( Act.Of( Ent.WireOrigin, 0 ) ); // Wire
			action.Add( W( "Dialing Address", dialaddress ) ); // Wire
			action.Add( W( "Chevron", count - 1 ) ); // Wire
			action.Add( W( "Chevron Locked", 1 ) ); // Wire
			action.Add( Act.Of( () => Ent.DHDSetChevron( count ), 0 ) ); // Activate near DHDs
		}
		return action;
	}

	//################# Instantly open sequence for new slow dial and on button press by AlexALX
	public override ActionList InstantOpen( ActionList? action, double delay, bool instant = false, bool inbound = false, bool slow = false, bool nox = false, bool fail = false )
	{
		if ( action == null )
		{
			action = New();
		}
		if ( instant )
		{
			action.Add( Status( 0, false, true, false, true ) );
		}
		var chevs = 7;
		var count = Ent.DialledAddress.Count;
		if ( inbound && IsValid( Ent.Target ) && Ent.Target!.IsStargate )
		{
			count = Ent.Target.DialledAddress.Count;
		}
		chevs = 7;
		if ( count >= 8 && count <= 10 )
		{
			chevs = count - 1;
		}
		action.Add( Act.Of( Ent.WireOrigin, 0 ) ); // Wire
		for ( var i = 1; i <= 7; i++ )
		{
			action.Add( ActChev( i, true ) );
		}
		var dialaddress = "";
		for ( var i = 1; i <= chevs; i++ )
		{
			if ( At( Ent.DialledAddress, i ) != null )
			{
				dialaddress = dialaddress + At( Ent.DialledAddress, i );
			}
		}
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		if ( !fail )
		{
			action.Add( W( "Chevron", chevs ) ); // Wire
			action.Add( W( "Chevron Locked", 1 ) ); // Wire
		}
		else
		{
			action.Add( W( "Chevron", -chevs ) ); // Wire
		}
		//if (inbound or nox) then
		action.Add( Fake( delay ) );
		/*else
			action:Add({f=self.EmitSound,v={self.Entity,self.Sounds.OnButtonLock,90,math.random(98,103)},d=delay});
		end*/
		return action;
	}

	//################# DialFail sequence @aVoN
	public override ActionList DialFail( bool instant_stop = false, bool play_sound = false, bool fail = false )
	{
		var action = New();
		var delay = 1.5;
		if ( instant_stop ) delay = 0;
		action.Add( Status( 0, false, true, true ) ); // We need to keep in "dialling" mode to get around with conflicts
		action.Add( Act.Of<bool>( Ent.SetShutdown, 0, true ) );
		if ( Ent.Active || play_sound )
		{
			action.Add( Emit( Ent.Sounds["Fail"], 90, math.random( 130, 150 ) ) ); // Fail sound
		}
		action.Add( Act.Of<double, bool>( Ent.DHDDisable, delay, 1.5, true ) ); // Shutdown EVERY DHD
		action.Add( Act.Of<bool>( Ent.ActivateRing, 0, false ) ); // Deactivate ring (if existant);
		// Stop all chevrons (if active only!)
		if ( Ent.Active || play_sound )
		{
			for ( var i = 1; i <= 9; i++ )
			{
				action.Add( ActChev( i, false ) );
			}
		}
		// if(self.Shutdown) then
		action.Add( Act.Of( Ent.Shutdown, 0 ) );
		action.Add( W( "Dialing Address", "" ) ); // Wire
		action.Add( W( "Received", "" ) ); // Wire
		action.Add( Status( 0.8, false, false ) ); // Make the Wire-Value of "-7" = dial-fail stay longer so people's script work along with the sound
		action.Add( W( "Chevron", 0 ) ); // Wire
		action.Add( W( "Chevron Locked", 0 ) ); // Wire
		action.Add( Act.Of<bool>( Ent.SetShutdown, 0, false ) );
		return action;
	}

	//################# On Button Chevron Press Feature @Madman07, Edited by AlexALX

	public override ActionList OnButtonDialFail( int chev, bool only_chev_wire = false, bool busy = false )
	{
		var action = New();
		if ( busy )
		{
			//action:Add({f=self.EmitSound,v={self.Entity,self.Sounds.OnButtonLock,90,math.random(98,103)},d=1.0});
			action.Add( Fake( 1.0 ) );
		}
		if ( !only_chev_wire )
		{
			for ( var i = 1; i <= 7; i++ )
			{
				action.Add( ActChev( i, false ) );
			}
			action.Add( Emit( Ent.Sounds["Fail"], 90, math.random( 130, 150 ) ) ); // Fail soun
			action.Add( W( "Dialing Address", "" ) ); // Wire
			action.Add( W( "Dialed Symbol", "" ) ); // Wire
		}
		action.Add( W( "Chevron", -chev ) ); // Wire
		return action;
	}

	public override ActionList OnButtonChevron( bool lightup, int dialchev, List<string> address, string symbol, bool fail = false, bool busy = false, bool disRingRotate = false )
	{
		var action = New();
		if ( dialchev >= 1 )
		{
			action.Add( Status( 0, false, false, false, true, true ) );
		}
		else
		{
			action.Add( Status( 0, false, false, false, false ) );
		}
		if ( dialchev > 7 ) return action;
		if ( lightup )
		{
			action.Add( ActChev( dialchev, true ) ); // Chevron7 lights up
			//action:Add({f=self.ChevronSound,v={self,dialchev, true},d=0}); -- Chevron Locked
		}
		else
		{
			action.Add( ActChev( dialchev + 1, false ) ); // Chevron7 lights up
			//action:Add({f=self.ChevronSound,v={self,dialchev, true},d=0}); -- Chevron Locked
		}
		return action;
	}
}
