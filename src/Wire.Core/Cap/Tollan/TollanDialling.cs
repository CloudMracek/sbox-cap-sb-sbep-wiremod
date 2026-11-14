using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Tollan;

/*
	Stargate SENT for GarrysMod10
	Copyright (C) 2007  aVoN
*/

/// <summary>
/// ENT.Sequence of lua/entities/stargate_tollan (modules/dialling.lua; the gate has no wire_dial.lua, so SeqFirstActivation, SeqEncodeChevron and
/// SeqChevron7Lock stay the ones of the base). <see cref="Ent"/> is the gate (the Lua <c>self</c> reaches it through the metatable of RegisterSequenceTable).
/// </summary>
public partial class TollanSequence : StargateSequence
{
	public TollanSequence( StargateTollan ent ) : base( ent ) { }
	public new StargateTollan Ent => (StargateTollan)base.Ent;

	// FIXME: Todo - Rewrite this using "ANIM" like in "stargate_iris" sent.
	// ENT.Sequence = {};

	// ---- helpers of the translation: {f=..., v={...}, d=...} entries whose arguments are bound when Add is called ----

	/// <summary>{f=self.SetWire,v={self,name,value},d=d}</summary>
	Act W( string name, object? value, double d = 0 ) => Act.Of<string, object?>( Ent.SetWire, d, name, value is int i ? (double)i : value );
	/// <summary>{f=self.ActivateChevron,v={self,ch,b},d=d}</summary>
	Act ActChev( int ch, bool b, double d = 0 ) => Act.Of<int, bool>( Ent.ActivateChevron, d, ch, b );
	/// <summary>{f=self.SetChevrons,v={self,ch,set[,chevs]},d=d}</summary>
	Act Chevs( int ch, int set, double d = 0, bool chevs = false ) => Act.Of( () => Ent.SetChevrons( ch, set, chevs ), d );
	/// <summary>{f=self.DHDSetChevron,v={self,ch[,delay]},d=d}</summary>
	Act Chev( int ch, double d = 0, double? delay = null ) => Act.Of( () => Ent.DHDSetChevron( ch, delay ), d );
	/// <summary>{f=self.ActivateRing,v={self,b},d=d}</summary>
	Act Ring( bool b, double d = 0 ) => Act.Of( () => Ent.ActivateRing( b ), d );
	/// <summary>{f=self.ChevronSound,v={self,chev[,fast[,inbound]]},d=d}</summary>
	Act Sound( int chev, double d = 0, bool fast = false, bool inbound = false ) => Act.Of( () => Ent.ChevronSound( chev, fast, inbound ), d );
	/// <summary>{f=self.Chevron7Animation,v={self[,fast]},d=d}</summary>
	Act C7( double d = 0, bool fast = false ) => Act.Of( () => Ent.Chevron7Animation( fast ), d );
	/// <summary>{f=self.EmitSound,v={self.Entity,path,level,pitch},d=d}</summary>
	Act Emit( string path, double level, double pitch, double d = 0 ) => Act.Of<string, double, double>( Ent.EmitSound, d, path, level, pitch );
	/// <summary>{f=self.SetStatus,v={self,b,u,do_not_set_wire_active,newactive,fast},d=d}</summary>
	Act Status( double d, bool b, bool u, bool dns = false, bool newactive = false, bool fast = false ) => Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, d, b, u, dns, newactive, fast );

	/// <summary>address[i] != nil: the 1 based entry or null.</summary>
	static string? At( List<string> address, int i ) => i >= 1 && i <= address.Count ? address[i - 1] : null;

	//#################  Milkyway gates - dialling sequence @aVoN
	// ATTENTION: The dialling time takes exactly 7 seconds with my gates (dialled in fast mode). When you code your own gates, make them take 7 seconds too!
	// You can check a dialling sequence's length with adding "print_r(delay)" to end of the stargate_base's ENT:RunAction() function
	public override ActionList Dial( bool inbound, bool fast, bool fail, bool busy )
	{
		var action = New();
		var DialAddress = "";
		var DialSymbol = "";
		var DialNextSymbol = "";
		var count = Ent.DialledAddress.Count;
		var address = Ent.DialledAddress;
		if ( inbound && IsValid( Ent.Target ) && Ent.Target!.IsStargate )
			count = Ent.Target.DialledAddress.Count;
		else if ( inbound )
			address = new List<string>();
		var chevs = 7;
		if ( count >= 8 && count <= 10 )
			chevs = count - 1;
		//################# INBOUND AND DHD (fast) DIAL
		var t = Ent.Target;
		if ( inbound || fast )
		{
			if ( inbound && !fast && IsValid( t ) && t!.IsNewSlowDial )
			{
				action.Add( Status( 0.6, false, true, true ) ); // The first true tells, "we are in use", but the last tells wire NOT to indicate us as "Active". Otherwise, on a slow dial-in, a gate becomes "Wire-Active" even if it's not currently dialling
				action.Add( Status( 0.1, false, true ) ); // The 0.1 seconds prevents a bug where an incoming call overrides an outgoing (slow dial) and the first chevrons stays disabled (so we need definitely a shot delay!) - This additional 0.1 we take here has been removed on the chevron7-lock delay in the for loop below
				var dly = Ent.CalcDelaySlow( t, true );
				action = InstantOpen( action, dly, false, true );
			}
			else
			{
				var rnd = new double[chevs + 2]; // Increase randomness (makes it less artificial)
				for ( var i = 1; i <= chevs - 2; i++ )
				{
					//math.randomseed(os.clock()+i);
					rnd[i] = math.random( 30, 100 ) / 100.0;
				}
				rnd[chevs - 1] = 1;
				var rnds = rnd[1] + rnd[2] + rnd[3] + rnd[4] + rnd[5] + rnd[6];
				if ( chevs == 9 )
					rnds = rnds + rnd[7] + rnd[8];
				else if ( chevs == 8 )
					rnds = rnds + rnd[7];
				var add = 0.0;
				if ( IsValid( t ) )
					add = Ent.CalcDelayFast( t!, inbound );
				var del = 4.8 + add;
				var delta = ( del - rnds ) / ( chevs - 1 ); // Neede, so the eventhorizons get opened in the same time
				add = 0; // local add = 0 (second declaration in the Lua)
				if ( IsValid( t ) && inbound && !fast )
					add = t!.DialSlowTime( chevs, Ent );
				action.Add( Status( add, false, true, true ) ); // The first true tells, "we are in use", but the last tells wire NOT to indicate us as "Active". Otherwise, on a slow dial-in, a gate becomes "Wire-Active" even if it's not currently dialling
				action.Add( Status( 0.1, false, true ) ); // The 0.1 seconds prevents a bug where an incoming call overrides an outgoing (slow dial) and the first chevrons stays disabled (so we need definitely a shot delay!) - This additional 0.1 we take here has been removed on the chevron7-lock delay in the for loop below
				for ( var i = 1; i <= 9; i++ )
					action.Add( ActChev( i, false ) );
				action.Add( Chevs( 0, 0 ) ); // Wire
				action.Add( Act.Of( Ent.WireOrigin, 0 ) ); // Wire
				if ( inbound )
				{
					// This adds some more delay between eachchevron.
					// This corrects the 0.9 seconds which are missing from not spinning the ring (below) and the missing 1 second from Chevron7 till the event horizon openes (1.3 seconds vs 0.3)
					delta = delta + 1.9 / ( chevs - 1 );
				}
				else
				{
					if ( At( address, 1 ) != null )
						action.Add( W( "Dialing Symbol", At( address, 1 ) ) ); // Wire
					action.Add( Ring( true, 0.9 ) ); // Start spinning
				}
				//Chevron 1-7
				for ( var i = 1; i <= chevs; i++ )
				{
					if ( At( address, i ) != null )
					{
						DialAddress = DialAddress + At( address, i );
						if ( IsValid( Ent.Target ) && Ent.Target!.IsStargate && Ent.Target.GetGateAddress().Length != 0 )
							DialSymbol = At( address, i )!;
						else
							DialSymbol = "";
						if ( !inbound && i < chevs && At( address, i + 1 ) != null )
							DialNextSymbol = At( address, i + 1 )!;
						else
							DialNextSymbol = "";
					}
					action.Add( W( "Dialing Symbol", DialNextSymbol ) ); // Wire
					// Chevron lights
					if ( i == chevs && ( fail && !Ent.chev_destroyed[7] ) )
					{
						if ( busy )
						{
							action.Add( Chev( i, 0, 0.05 ) );
							action.Add( ActChev( 7, true ) );
							action.Add( Chevs( 7, 1 ) ); // Wire
							action.Add( W( "Chevron", i ) ); // Wire
							action.Add( W( "Chevron Locked", 1, 1.5 ) ); // Wire
						}
						else
						{
							action.Add( Act.Of( () => Ent.FakeDelay(), 1.0 ) ); // Wire
						}
						action.Add( W( "Chevron", -chevs ) ); // Wire
					}
					else
					{
						if ( i == 7 && ( chevs == 8 || chevs == 9 ) )
						{
							action.Add( ActChev( 8, true ) );
							action.Add( Chevs( 8, 1 ) ); // Wire
						}
						else if ( i == 8 && chevs == 9 )
						{
							action.Add( ActChev( 9, true ) );
							action.Add( Chevs( 9, 1 ) ); // Wire
						}
						else if ( i == 8 && chevs == 8 || i == 9 && chevs == 9 )
						{
							action.Add( ActChev( 7, true ) );
							action.Add( Chevs( 7, 1 ) ); // Wire
						}
						else
						{
							action.Add( ActChev( i, true ) );
							action.Add( Chevs( i, 1 ) ); // Wire
						}
						action.Add( Chev( i, 0, 0.05 ) );
						action.Add( W( "Chevron", i ) ); // Wire
						action.Add( W( "Dialing Address", DialAddress ) ); // Wire
						action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
						if ( i == chevs )
						{
							action.Add( W( "Chevron Locked", 1 ) ); // Wire
							if ( inbound )
							{
								action.Add( Sound( 7, 0.2, fast, inbound ) );
							}
							else
							{
								action.Add( Ring( false ) ); // Stop Ring
								action.Add( C7( 0, true ) ); // Animate chevron 7
								action.Add( Sound( 7, 1.2, fast, inbound ) ); // Chevron Locked
							}
						}
						else
						{
							if ( i == 7 && ( chevs == 8 || chevs == 9 ) )
								action.Add( Sound( 8, rnd[i] + delta, fast, inbound ) ); // Chevron Locked
							else if ( i == 8 && chevs == 9 )
								action.Add( Sound( 9, rnd[i] + delta, fast, inbound ) ); // Chevron Locked
							else if ( i == 8 && chevs == 8 || i == 9 && chevs == 9 )
								action.Add( Sound( 7, rnd[i] + delta, fast, inbound ) ); // Chevron Locked
							else
								action.Add( Sound( i, rnd[i] + delta, fast, inbound ) ); // Chevron Locked
						}
					}
				}
			}
		}
		else
		{
			//################# OUTBOUND DIALLING (slow)
			var delt = 16;
			if ( count == 9 )
				delt = 18;
			else if ( count == 10 )
				delt = 20;
			var rnd = new double[chevs + 2]; // Increases randomness
			for ( var i = 1; i <= chevs - 1; i++ )
			{
				//math.randomseed(os.clock()+i);
				rnd[i] = math.random( 150, 220 ) / 100.0;
			}
			var rnds = rnd[1] + rnd[2] + rnd[3] + rnd[4] + rnd[5] + rnd[6];
			if ( chevs == 9 )
				rnds = rnds + rnd[7] + rnd[8];
			else if ( chevs == 8 )
				rnds = rnds + rnd[7];
			var delta = ( delt - rnds ) / ( chevs - 1 ); // Add delta values according to the random dialling speed to fit 7 seconds
			action.Add( Act.Of<bool, double, bool, bool, double>( Ent.SetStatus, 0, false, 1, false, false, 0 ) ); // The 1 means, it's dailling slowly and "can be dialled in" (About Dialling out) - It's special for SG1 Gate and is handled in ENT:ActivateStargate()
			for ( var i = 1; i <= 9; i++ )
				action.Add( ActChev( i, false ) );
			action.Add( Chevs( 0, 0 ) ); // Wire
			action.Add( Act.Of( Ent.WireOrigin, 0 ) ); // Wire
			// Chevron 1-7
			for ( var i = 1; i <= chevs; i++ )
			{
				if ( At( Ent.DialledAddress, i ) != null )
				{
					DialAddress = DialAddress + At( Ent.DialledAddress, i );
					DialSymbol = At( Ent.DialledAddress, i )!;
				}
				if ( i <= chevs && At( Ent.DialledAddress, i ) != null )
					action.Add( W( "Dialing Symbol", At( Ent.DialledAddress, i ) ) ); // Wire
				else
					action.Add( W( "Dialing Symbol", "" ) ); // Wire
				// Spinning ring
				//action:Add({f=self.ActivateRing,v={self,true},d=rnd[i]+delta}); -- Roll the ring
				//action:Add({f=self.ActivateRing,v={self,false},d=0}); -- Stop the ring
				action.Add( Chev( i ) );
				// Chevron lights
				if ( i == chevs )
				{
					if ( fail && !Ent.chev_destroyed[7] )
					{
						if ( busy )
						{
							action.Add( ActChev( 7, true ) );
							action.Add( Chevs( 7, 1 ) ); // Wire
							action.Add( W( "Chevron", i ) ); // Wire
							action.Add( W( "Chevron Locked", 1 ) ); // Wire
							action.Add( Sound( 7, 1.5 ) ); // Chevron Locked
						}
						else
						{
							action.Add( Act.Of( () => Ent.FakeDelay(), 1.0 ) ); // Wire
						}
						action.Add( W( "Chevron", -chevs ) ); // Wire
					}
					else
					{
						action.Add( ActChev( 7, true ) ); // Chevron7 lights up
						action.Add( C7( 0, true ) ); // Animate chevron 7
						action.Add( W( "Chevron", i ) ); // Wire
						action.Add( Chevs( 7, 1 ) ); // Wire
						action.Add( W( "Chevron Locked", 1 ) ); // Wire
						action.Add( W( "Dialing Address", DialAddress ) ); // Wire
						action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
						action.Add( W( "Dialing Symbol", "" ) ); // Wire
						action.Add( Sound( 7, Ent.DialSlowDelay ) ); // Chevron Locked
					}
				}
				else
				{
					var s = i;
					if ( i == 7 && ( chevs == 8 || chevs == 9 ) || i == 8 && chevs == 9 )
						s = s + 1;
					action.Add( Sound( s ) ); // Chevron Locked
					action.Add( W( "Chevron", i ) ); // Wire
					action.Add( Chevs( s, 1 ) ); // Wire
					action.Add( W( "Dialing Address", DialAddress ) ); // Wire
					action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
					action.Add( ActChev( s, true, rnd[i] + delta ) ); // The new chevron is getting locked in
				}
			}
		}
		if ( !fail )
			action.Add( Chev( count ) ); // Activate near DHDs
		return action;
	}

	//################# Instantly open sequence for new slow dial and on button press by AlexALX
	public override ActionList InstantOpen( ActionList? action, double delay, bool instant = false, bool inbound = false, bool slow = false, bool nox = false, bool fail = false )
	{
		action ??= New();
		if ( instant )
			action.Add( Status( 0, false, true, false, true ) );
		var chevs = 7;
		var count = Ent.DialledAddress.Count;
		if ( inbound && IsValid( Ent.Target ) && Ent.Target!.IsStargate )
			count = Ent.Target.DialledAddress.Count;
		chevs = 7;
		if ( count >= 8 && count <= 10 )
			chevs = count - 1;
		action.Add( Chevs( 0, 0 ) ); // Wire
		action.Add( Act.Of( Ent.WireOrigin, 0 ) ); // Wire
		for ( var i = 1; i <= 9; i++ )
		{
			if ( i == 9 && !instant )
				action.Add( ActChev( i, false, 0.1 ) );
			else
				action.Add( ActChev( i, false ) );
		}
		for ( var i = 1; i <= chevs; i++ )
		{
			action.Add( ActChev( i, true ) );
			action.Add( Chev( i ) );
		}
		var dialaddress = "";
		for ( var i = 1; i <= chevs; i++ )
		{
			if ( At( Ent.DialledAddress, i ) != null )
				dialaddress = dialaddress + At( Ent.DialledAddress, i );
		}
		action.Add( Chevs( chevs, 1, 0, true ) ); // Wire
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
		if ( inbound )
			action.Add( W( "Inbound", 1 ) );
		if ( inbound && !nox )
		{
			if ( instant )
				action.Add( Act.Of( () => Ent.ChevronSound( 7, true, true ), delay ) );
			else
				action.Add( Act.Of( () => Ent.ChevronSound( 7, true, true ), delay - 0.1 ) );
		}
		else
		{
			/*if (not nox) then
				action:Add({f=self.EmitSound,v={self.Entity,self.Sounds.OnButtonLock,90,math.random(98,103)},d=delay});
			else*/
			action.Add( Act.Of( () => Ent.FakeDelay(), delay ) );
			//end
		}
		return action;
	}

	//################# On Button Chevron Press Feature @Madman07, Edited by AlexALX
	public override ActionList OnButtonDialFail( int chev, bool only_chev_wire = false, bool busy = false )
	{
		var action = New();
		if ( busy )
		{
			//action:Add({f=self.EmitSound,v={self.Entity,self.Sounds.OnButtonLock,90,math.random(98,103)},d=1.0});
			action.Add( Act.Of( () => Ent.FakeDelay(), 1.0 ) );
		}
		if ( !only_chev_wire )
		{
			for ( var i = 1; i <= 9; i++ )
				action.Add( ActChev( i, false ) );
			action.Add( Emit( Ent.Sounds["Fail"], 90, math.random( 98, 103 ) ) );
			action.Add( W( "Dialing Address", "" ) ); // Wire
			action.Add( W( "Dialed Symbol", "" ) ); // Wire
		}
		action.Add( W( "Chevron", -chev ) ); // Wire
		return action;
	}

	public override ActionList OnButtonChevron( bool lightup, int dialchev, List<string> address, string symbol, bool fail = false, bool busy = false, bool no_ring = false )
	{
		var action = New();
		var dialaddress = "";
		var dialsymbol = "";
		var chev = dialchev;
		for ( var i = 1; i <= dialchev; i++ )
		{
			if ( At( address, i ) != null )
			{
				dialaddress = dialaddress + At( address, i );
				if ( i == dialchev )
					dialsymbol = At( address, i )!;
			}
		}
		if ( dialchev >= 1 )
			action.Add( Status( 0, false, false, false, true, true ) );
		else
			action.Add( Status( 0, false, false, false, false ) );
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire

		if ( !lightup ) dialchev = dialchev + 1;
		if ( symbol != "#" && dialchev != 9 )
		{
			if ( dialchev == 7 || dialchev == 8 )
				dialchev = dialchev + 1;
		}
		else
		{
			dialchev = 7;
		}

		if ( lightup )
		{
			if ( !fail || busy )
				action.Add( W( "Chevron", chev ) ); // Wire
			else if ( fail )
				action.Add( W( "Chevron", -chev ) ); // Wire
			if ( !fail || busy )
			{
				action.Add( ActChev( dialchev, true ) ); // Chevron lights up
				action.Add( Chevs( dialchev, 1 ) ); // Wire
				if ( dialchev == 7 )
					action.Add( W( "Chevron Locked", 1 ) ); // Wire
			}
		}
		else
		{
			action.Add( ActChev( dialchev, false ) ); // Chevron lights down
			action.Add( Chevs( chev, 0 ) ); // Wire
			action.Add( W( "Chevron Locked", 0 ) ); // Wire
		}
		//action:Add({f=self.ChevronSound,v={self,dialchev, true},d=0}); -- Who said that there must be sound? NO!
		return action;
	}
}
