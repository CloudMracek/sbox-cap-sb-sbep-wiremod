using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Supergate;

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

/// <summary>ENT.Sequence of lua/entities/stargate_supergate (modules/dialling.lua). <see cref="Ent"/> is the gate (the Lua <c>self</c>).</summary>
public partial class SupergateSequence : StargateSequence
{
	public SupergateSequence( StargateSupergate ent ) : base( ent ) { }
	public new StargateSupergate Ent => (StargateSupergate)base.Ent;

	// FIXME: Todo - Rewrite this using "ANIM" like in "stargate_iris" sent.
	// ENT.Sequence = {};

	// ---- helpers of the translation: {f=..., v={...}, d=...} entries whose arguments are bound when Add is called ----

	/// <summary>{f=self.SetWire,v={self,name,value},d=d}</summary>
	Act W( string name, object? value, double d = 0 ) => Act.Of<string, object?>( Ent.SetWire, d, name, value is int i ? (double)i : value );
	/// <summary>{f=self.SetStatus,v={self,a,b,c},d=d}</summary>
	Act Status( double d, bool a, bool b, bool c = false ) => Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, d, a, b, c, false, false );

	/// <summary>address[i] != nil: the 1 based entry or null.</summary>
	static string? At( List<string> address, int i ) => i >= 1 && i <= address.Count ? address[i - 1] : null;

	// ATTENTION: The dialling time takes exactly 7 seconds with my gates (dialled in fast mode). When you code your own gates, make them take 7 seconds too!
	// You can check a dialling sequence's length with adding "print_r(delay)" to end of the stargate_base's ENT:RunAction() function
	public override ActionList Dial( bool inbound, bool fast, bool fail, bool busy )
	{
		var action = New();
		var address = Ent.DialledAddress;
		if ( inbound && IsValid( Ent.Target ) && Ent.Target!.IsStargate )
		{
			// count = #self.Target.DialledAddress   (a global of the Lua state, never read)
		}
		else if ( inbound )
		{
			address = new List<string>();
		}
		var dialaddress = "";
		for ( var i = 1; i <= 6; i++ )
		{
			if ( At( address, i ) != null )
			{
				dialaddress = dialaddress + At( address, i );
			}
		}
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		//################# INBOUND AND DHD (fast) DIAL
		if ( inbound || fast )
		{
			action.Add( Act.Of( Ent.GateSound, 0 ) ); // Sound
			if ( inbound && !fast )
			{
				action.Add( Status( 29, false, true, true ) );
				action.Add( Status( 0.1, false, true ) );
				action.Add( Act.Of<double>( Ent.LightUps, 7, 0.07 ) ); // Lights income
			}
			if ( inbound && fast )
			{
				action.Add( Status( 0.1, false, true ) );
				action.Add( Act.Of<double>( Ent.LightUps, 7, 0.07 ) ); // Lights income
			}
			if ( fast && !inbound )
			{
				action.Add( Status( 0.1, false, true ) );
				action.Add( Act.Of<double>( Ent.LightUp, 7, 0.07 ) ); // Lights Outbound
			}
		}
		if ( !fast && !inbound )
		{
			action.Add( Act.Of( Ent.GateSound, 0 ) ); // Sound
			action.Add( Status( 0.1, false, true ) );
			//action:Add({f=self.SetStatus,v={self,false,true,true},d=29});
			action.Add( Act.Of<double>( Ent.LightUp, 36, 0.48 ) );
		}
		return action;
	}
}
