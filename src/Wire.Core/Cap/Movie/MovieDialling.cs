using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Movie;

/*
	Stargate SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	Movie Stargate for Garry's Mod
	File modified By AlexALX
	(c) 2010 by http://alex-php.net/
*/

/// <summary>
/// ENT.Sequence of lua/entities/stargate_movie (modules/dialling.lua and modules/wire_dial.lua). <see cref="Ent"/> is the gate (the Lua
/// <c>self</c> reaches it through the metatable of RegisterSequenceTable).
/// </summary>
public partial class MovieSequence : StargateSequence
{
	// FIXME: Todo - Rewrite this using "ANIM" like in "stargate_iris" sent.
	public MovieSequence( StargateMovie ent ) : base( ent ) { }
	public new StargateMovie Ent => (StargateMovie)base.Ent;

	// ---- helpers of the translation: {f=..., v={...}, d=...} entries whose arguments are bound when Add is called ----

	/// <summary>{f=self.SetWire,v={self,name,value},d=d}</summary>
	Act W( string name, object? value, double d = 0 ) => Act.Of<string, object?>( Ent.SetWire, d, name, value is int i ? (double)i : value );
	/// <summary>{f=self.ActivateChevron,v={self,ch,b[,inbound[,nosound]]},d=d}</summary>
	Act ActChev( int ch, bool b, double d = 0, bool inbound = false, bool nosound = false ) => Act.Of( () => Ent.ActivateChevron( ch, b, inbound, nosound ), d );
	/// <summary>{f=self.ActivateChevronLight,v={self,ch,b},d=d}</summary>
	Act ChevLight( int ch, bool b, double d = 0 ) => Act.Of( () => Ent.ActivateChevronLight( ch, b ), d );
	/// <summary>{f=self.ChevronAnimation,v={self,ch,classic},d=d}</summary>
	Act ChevAnim( int ch, bool classic, double d = 0 ) => Act.Of( () => Ent.ChevronAnimation( ch, classic ), d );
	/// <summary>{f=self.SetChevrons,v={self,ch,set[,chevs]},d=d}</summary>
	Act Chevs( int ch, int set, double d = 0, bool chevs = false ) => Act.Of( () => Ent.SetChevrons( ch, set, chevs ), d );
	/// <summary>{f=self.DHDSetChevron,v={self,ch[,delay]},d=d}</summary>
	Act Chev( int ch, double d = 0, double? delay = null ) => Act.Of( () => Ent.DHDSetChevron( ch, delay ), d );
	/// <summary>{f=self.DHDSetChevronWire,v={self,ch},d=d}</summary>
	Act ChevWire( int ch, double d = 0 ) => Act.Of( () => Ent.DHDSetChevronWire( ch ), d );
	/// <summary>{f=self.ActivateRing,v={self,b[,classic[,loop[,fast[,dir]]]]},d=d}</summary>
	Act Ring( bool b, double d = 0, bool classic = false, bool? loop = null, bool fast = false, int? dir = null ) => Act.Of( () => Ent.ActivateRing( b, classic, loop, fast, dir ), d );
	/// <summary>{f=self.ChevronSound,v={self,chev[,fast[,inbound[,b[,classic[,wire]]]]]},d=d}</summary>
	Act Sound( int chev, double d = 0, bool fast = false, bool inbound = false, bool b = false, bool classic = false, bool wire = false ) => Act.Of( () => Ent.ChevronSound( chev, fast, inbound, b, classic, wire ), d );
	/// <summary>{f=self.SetDiallingSymbol,v={self,symbol,chev},d=d}</summary>
	Act DialSym( string symbol, int chev, double d = 0 ) => Act.Of( () => Ent.SetDiallingSymbol( symbol, chev ), d );
	/// <summary>{f=self.EmitSound,v={self.Entity,path,level,pitch},d=d}</summary>
	Act Emit( string path, double level, double pitch, double d = 0 ) => Act.Of<string, double, double>( Ent.EmitSound, d, path, level, pitch );
	/// <summary>{f=self.SetStatus,v={self,a,b,c,d,e},d=d} with the 5 boolean form (missing values are nil: false)</summary>
	Act Status( double d, bool a, bool b, bool c = false, bool dd = false, bool e = false ) => Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, d, a, b, c, dd, e );
	/// <summary>{f=self.FakeDelay,v={self},d=d}</summary>
	Act Fake( double d ) => Act.Of( () => Ent.FakeDelay(), d );

	/// <summary>address[i] != nil: the 1 based entry or null.</summary>
	static string? At( List<string> address, int i ) => i >= 1 && i <= address.Count ? address[i - 1] : null;

	//#################  Milkyway movie gates - dialling sequence @aVoN / AlexALX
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
		var classicmode = false;
		var sgctype = false;
		if ( Ent.Classic )
		{
			classicmode = true;
			if ( Ent.RingInbound )
				sgctype = true;
		}
		var chevlight = false;
		if ( Ent.ChevLight )
			chevlight = true;
		//################# INBOUND AND DHD (fast) DIAL
		if ( inbound || fast )
		{
			var t = Ent.Target;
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
				if ( chevs == 9 && !inbound )
					del = del - 0.6;
				var delta = ( del - rnds ) / ( chevs - 1 ); // Neede, so the eventhorizons get opened in the same time
				if ( fast && !inbound || Ent.RingInbound )
					delta = ( ( del - 0.8 ) - rnds ) / ( chevs - 1 ); // Neede, so the eventhorizons get opened in the same time
				add = 0; // local add = 0
				if ( IsValid( t ) && inbound && !fast )
					add = t!.DialSlowTime( chevs, Ent );
				action.Add( Status( add, false, true, true ) ); // The first true tells, "we are in use", but the last tells wire NOT to indicate us as "Active". Otherwise, on a slow dial-in, a gate becomes "Wire-Active" even if it's not currently dialling
				action.Add( Status( 0.1, false, true ) ); // The 0.1 seconds prevents a bug where an incoming call overrides an outgoing (slow dial) and the first chevrons stays disabled (so we need definitely a shot delay!) - This additional 0.1 we take here has been removed on the chevron7-lock delay in the for loop below
				for ( var i = 1; i <= 9; i++ )
					action.Add( ActChev( i, false ) );
				action.Add( Chevs( 0, 0 ) ); // Wire
				action.Add( Act.Of( Ent.WireOrigin, 0 ) ); // Wire
				action.Add( Ring( false ) );

				if ( chevs == 9 && !inbound )
					action.Add( Emit( Ent.Sounds["Chev9Dial"], 95, 108, 0.6 ) );

				if ( inbound )
				{
					var dly = 1.9;
					// This adds some more delay between eachchevron.
					// This corrects the 0.9 seconds which are missing from not spinning the ring (below) and the missing 1 second from Chevron7 till the event horizon openes (1.3 seconds vs 0.3)
					if ( Ent.RingInbound )
					{
						action.Add( Ring( true, 0, false, null, true ) ); // {self,true,false,_,true}: loop is the nil global _
						dly = 0.9;
					}
					delta = delta + dly / ( chevs - 1 );
				}
				else
				{
					if ( At( address, 1 ) != null )
						action.Add( W( "Dialing Symbol", At( address, 1 ) ) ); // Wire
					action.Add( Ring( true, 0.9, classicmode, null, true ) ); // Start spinning ({self,true,classicmode,_,true})
				}
				//Chevron 1-9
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
					if ( i == chevs && ( Ent.RingInbound || fast && !inbound ) )
					{
						action.Add( Ring( false, 0.8, false, true ) ); // Stop Ring
						action.Add( Act.Of( Ent.StopRingSound, 0 ) ); // Stop the ring sound
					}
					if ( i == chevs && ( fail && !Ent.chev_destroyed[7] ) )
					{
						if ( classicmode )
							action.Add( ChevAnim( 7, true ) ); // Animate chevron 7
						else
							action.Add( ActChev( 7, true ) );
						if ( busy )
						{
							action.Add( Chev( i, 0, 0.05 ) );
							if ( classicmode || chevlight )
								action.Add( ChevLight( 7, true ) );
							action.Add( Chevs( 7, 1 ) ); // Wire
							action.Add( W( "Chevron", i ) ); // Wire
							action.Add( W( "Chevron Locked", 1 ) ); // Wire
						}
						if ( classicmode )
							action.Add( Sound( 7, 2.0, fast, inbound, false, true ) ); // Chevron Locked
						else
							action.Add( Fake( 1.5 ) );
						action.Add( W( "Chevron", -chevs ) ); // Wire
					}
					else
					{
						var s = i;
						if ( i == 7 && ( chevs == 8 || chevs == 9 ) )
							s = 8;
						else if ( i == 8 && chevs == 9 )
							s = 9;
						else if ( i == 8 && chevs == 8 || i == 9 && chevs == 9 )
							s = 7;
						action.Add( Chev( i, 0, 0.05 ) );
						action.Add( Chevs( s, 1 ) ); // Wire
						action.Add( W( "Chevron", i ) ); // Wire
						action.Add( W( "Dialing Address", DialAddress ) ); // Wire
						action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
						if ( classicmode || chevlight )
							action.Add( ChevLight( s, true ) );
						if ( i == chevs )
						{
							action.Add( W( "Chevron Locked", 1 ) ); // Wire
							if ( inbound )
							{
								if ( Ent.RingInbound )
								{
									if ( classicmode )
									{
										action.Add( ChevAnim( 7, true ) ); // Animate chevron 7
										action.Add( Sound( 7, 1.2, fast, true, false, true ) );
									}
									else
										action.Add( ActChev( 7, true, 1.2, inbound ) );
								}
								else
								{
									if ( classicmode )
										action.Add( Sound( 7, 0.2, fast, inbound, false, true ) );
									else
										action.Add( ActChev( 7, true, 0.2, inbound ) );
								}
							}
							else
							{
								if ( classicmode )
								{
									action.Add( ChevAnim( 7, true ) ); // Animate chevron 7
									action.Add( Sound( 7, 1.2, fast, inbound, false, true ) ); // Chevron Locked
								}
								else
									action.Add( ActChev( s, true, 1.2 ) );
							}
						}
						else
						{
							if ( classicmode )
								action.Add( Sound( s, rnd[i] + delta, fast, inbound, false, true ) ); // Chevron Locked
							else
								action.Add( ActChev( s, true, rnd[i] + delta, inbound ) );
						}
					}
				}
			}
		}
		else
		{
			//################# OUTBOUND DIALLING (slow)
			var delt = 20;
			if ( count == 9 )
				delt = 24;
			else if ( count == 10 )
				delt = 28;
			var rnd = new double[chevs + 2]; // Increases randomness
			for ( var i = 1; i <= chevs; i++ )
			{
				//math.randomseed(os.clock()+i);
				rnd[i] = math.random( 300, 400 ) / 100.0;
			}
			var rnds = rnd[1] + rnd[2] + rnd[3] + rnd[4] + rnd[5] + rnd[6] + rnd[7];
			if ( chevs == 9 )
				rnds = rnds + rnd[8] + rnd[9];
			else if ( chevs == 8 )
				rnds = rnds + rnd[8];
			var delta = ( delt - rnds ) / chevs; // Add delta values according to the random dialling speed to fit 7 seconds
			action.Add( Act.Of<bool, double, bool, bool, double>( Ent.SetStatus, 0, false, 1, false, true, 0 ) ); // The 1 means, it's dailling slowly and "can be dialled in" (About Dialling out) - It's special for SG1 Gate and is handled in ENT:ActivateStargate()
			for ( var i = 1; i <= 9; i++ )
				action.Add( ActChev( i, false ) );
			action.Add( Chevs( 0, 0 ) ); // Wire
			action.Add( Ring( false ) );
			var t = Ent.Target;
			if ( !fast && IsValid( t ) )
				action.Add( Act.Of<bool, bool>( t!.PauseActions, 0, false, true ) );
			if ( chevs == 9 && !inbound )
				action.Add( Emit( Ent.Sounds["Chev9Dial"], 95, 108, 0.7 ) );
			// Chevron 1-9
			for ( var i = 1; i <= chevs; i++ )
			{
				if ( At( Ent.DialledAddress, i ) != null )
				{
					DialAddress = DialAddress + At( Ent.DialledAddress, i );
					DialSymbol = At( Ent.DialledAddress, i )!;
					var s0 = i;
					if ( i == 7 && ( chevs == 8 || chevs == 9 ) )
						s0 = 8;
					else if ( i == 8 && chevs == 9 )
						s0 = 9;
					else if ( i == 8 && chevs == 8 || i == 9 && chevs == 9 )
						s0 = 7;
					action.Add( DialSym( DialSymbol, s0 ) );
				}
				if ( i <= chevs && At( Ent.DialledAddress, i ) != null )
					action.Add( W( "Dialing Symbol", At( Ent.DialledAddress, i ) ) ); // Wire
				else
					action.Add( W( "Dialing Symbol", "" ) ); // Wire
				// Spinning ring
				action.Add( Ring( true, 1.0, false, false ) ); //,d=rnd[i]+delta}); -- Roll the ring
				action.Add( Act.Of( Ent.SetRingMoving, 0 ) );
				action.Add( Act.Of<bool, bool>( Ent.PauseActions, 0.97, false, false ) );
				action.Add( Act.Of( Ent.StopRingSound, 0 ) ); // Stop the ring sound
				action.Add( Chev( i ) );
				// Chevron lights
				if ( i == chevs )
				{
					if ( fail && !Ent.chev_destroyed[7] )
					{
						if ( classicmode )
							action.Add( ChevAnim( 7, true ) ); // Animate chevron 7
						else
						{
							for ( var c = 1; c <= chevs; c++ )
								action.Add( ActChev( c, true ) );
						}
						if ( busy )
						{
							if ( classicmode || chevlight )
								action.Add( ChevLight( 7, true ) );
							action.Add( Chevs( 7, 1 ) ); // Wire
							action.Add( W( "Chevron", i ) ); // Wire
							action.Add( W( "Chevron Locked", 1 ) ); // Wire
						}
						if ( classicmode )
							action.Add( Sound( 7, 2.0, fast, inbound, false, true ) ); // Chevron Locked
						else
							action.Add( Fake( 1.5 ) );
						action.Add( W( "Chevron", -chevs ) ); // Wire
					}
					else
					{
						var t2 = Ent.Target;
						if ( !inbound && !fast && IsValid( t2 ) )
							action.Add( Act.Of<bool, bool>( t2!.PauseActions, 0, true, true ) );
						action.Add( W( "Dialing Address", DialAddress ) ); // Wire
						action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
						action.Add( W( "Dialing Symbol", "" ) ); // Wire
						action.Add( Chevs( 7, 1 ) ); // Wire
						action.Add( W( "Chevron Locked", 1 ) ); // Wire
						var dly = Ent.DialSlowDelay;
						if ( IsValid( t2 ) )
							dly = Ent.CalcDelaySlow( t2!, false );
						if ( classicmode )
						{
							if ( sgctype )
							{
								action.Add( ChevLight( 7, true ) ); // Chevron lights up
								action.Add( ChevAnim( 7, true ) ); // Animate chevron
								action.Add( W( "Chevron", i ) ); // Wire
								action.Add( Sound( 7, dly, false, false, false, true ) ); // Chevron Locked
							}
							else
							{
								action.Add( ChevAnim( 7, true ) ); // Animate chevron
								action.Add( W( "Chevron", i ) ); // Wire
								action.Add( Sound( 7, dly - 0.6, false, false, false, true ) ); // Chevron Locked
								action.Add( ChevLight( 7, true, dly - 1.4 ) ); // Chevron lights up
							}
						}
						else
						{
							for ( var c = 1; c <= chevs; c++ )
								action.Add( ActChev( c, true ) );
							if ( chevlight )
								action.Add( ChevLight( 7, true ) );
							action.Add( W( "Chevron", i, dly ) ); // Wire
						}
					}
				}
				else
				{
					var s = i;
					if ( i == 7 && ( chevs == 8 || chevs == 9 ) || i == 8 && chevs == 9 )
						s = s + 1;
					if ( sgctype )
					{
						action.Add( Sound( s, 0.4, false, false, false, true ) ); // Chevron Locked
						action.Add( ChevAnim( s, classicmode ) ); // Animate chevron
						action.Add( W( "Chevron", i ) ); // Wire
						action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
						action.Add( Chevs( s, 1 ) ); // Wire
						action.Add( ChevLight( s, true, 1.8 ) ); // Chevron lights up
					}
					else
					{
						action.Add( ChevAnim( s, classicmode ) ); // Animate chevron
						action.Add( W( "Chevron", i ) ); // Wire
						action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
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
					action.Add( W( "Dialing Address", DialAddress ) ); // Wire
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
			action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0, false, true, false, true, false ) );
		if ( inbound )
			Ent.SetWire( "Inbound", 1.0 );
		var chevs = 7;
		var count = Ent.DialledAddress.Count;
		if ( inbound && IsValid( Ent.Target ) && Ent.Target!.IsStargate ) count = Ent.Target.DialledAddress.Count;
		chevs = 7;
		if ( count >= 8 && count <= 10 ) chevs = count - 1;
		var classicmode = false;
		if ( Ent.Classic ) classicmode = true;
		if ( classicmode ) Ent.Sounds = Ent.SoundsClassic; else Ent.Sounds = Ent.SoundsBak;
		var chevlight = false;
		if ( Ent.ChevLight ) chevlight = true;
		for ( var i = 1; i <= 9; i++ )
			action.Add( ActChev( i, false, 0, false, true ) );
		action.Add( Chevs( 0, 0 ) ); // Wire
		action.Add( Act.Of( Ent.WireOrigin, 0 ) ); // Wire
		if ( instant )
			action.Add( Ring( false ) );
		else
			action.Add( Ring( false, 0.1 ) );
		for ( var i = 1; i <= chevs; i++ )
		{
			if ( classicmode || chevlight )
				action.Add( ChevLight( i, true ) );
			if ( !classicmode )
				action.Add( ActChev( i, true, 0, false, !inbound && !nox ) );
			action.Add( Chev( i ) );
		}
		var dialaddress = "";
		for ( var i = 1; i <= chevs; i++ )
		{
			if ( At( Ent.DialledAddress, i ) != null )
				dialaddress = dialaddress + At( Ent.DialledAddress, i );
		}
		action.Add( Chevs( chevs, 1, 0, true ) ); // Wire
		if ( inbound && classicmode && !nox )
			action.Add( Sound( 1, 0, false, true, false, true, true ) );
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		if ( !fail )
		{
			action.Add( W( "Chevron", chevs ) ); // Wire
			action.Add( W( "Chevron Locked", 1 ) ); // Wire
		}
		else
			action.Add( W( "Chevron", -chevs ) ); // Wire
		if ( inbound )
			action.Add( W( "Inbound", 1 ) );
		/*if (not inbound and not slow and not nox) then
			action:Add({f=self.EmitSound,v={self.Entity,self.Sounds.OnButtonLock,90,math.random(98,103)},d=0});
		end*/
		if ( instant )
			action.Add( Fake( delay ) ); // Wire
		else
			action.Add( Fake( delay - 0.1 ) ); // Wire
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
			action.Add( Ring( false ) ); // Stop the ring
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
		if ( !GetConVar( "stargate_dhd_ring" ).GetBool() ) no_ring = true;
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
		{
			action.Add( Status( 0, false, false, false, true, true ) );
			if ( !Ent.Ring!.WireMoving && !no_ring )
				action.Add( Ring( true ) ); // Stop the ring
		}
		else
		{
			action.Add( Status( 0, false, false, false, false ) );
			action.Add( Ring( false ) ); // Stop the ring
		}
		var classicmode = false;
		var chevlight = false;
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
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire

		if ( !lightup ) dialchev = dialchev + 1;
		if ( symbol != "#" && dialchev != 9 )
		{
			if ( dialchev == 7 || dialchev == 8 )
				dialchev = dialchev + 1;
		}
		else
			dialchev = 7;

		if ( lightup )
		{
			if ( dialchev == 7 && ( !no_ring || Ent.Ring!.WireMoving ) )
			{
				action.Add( Ring( false, 0.9, false, true ) ); // Stop the ring
				action.Add( Act.Of( Ent.StopRingSound, 0 ) ); // Stop the ring
			}
			if ( fail && !busy )
				action.Add( W( "Chevron", -chev ) ); // Wire
			else
				action.Add( W( "Chevron", chev ) ); // Wire
			if ( !fail )
			{
				if ( classicmode || chevlight )
					action.Add( ChevLight( dialchev, true ) );
				if ( !classicmode )
					action.Add( ActChev( dialchev, true, 0, false ) );
				action.Add( Chevs( dialchev, 1 ) ); // Wire
				if ( classicmode && Ent.chev_destroyed != null && !Ent.chev_destroyed[dialchev] && dialchev != 7 )
					action.Add( Emit( Ent.ButtChevSounds[math.random( 1, Ent.ButtChevSounds.Length ) - 1], 90, math.random( 97, 103 ) ) ); // Chevron lights up
			}
			else if ( !classicmode )
				action.Add( ActChev( dialchev, true, 0, false ) );
			if ( dialchev == 7 )
			{
				if ( !fail )
				{
					if ( classicmode )
					{
						action.Add( Sound( 7, 0, false, false, false, true ) ); // `fast` is an undefined global in the Lua: nil
						action.Add( ChevAnim( 7, true ) ); // Animate chevron 7
					}
					action.Add( W( "Chevron Locked", 1 ) ); // Wire
				}
				else
				{
					var delay = 2.0;
					if ( busy ) delay = 1.5;
					if ( classicmode )
					{
						action.Add( ChevAnim( 7, true ) ); // Animate chevron 7
						action.Add( Sound( 7, delay, false, false, false, true ) ); // `fast` is an undefined global in the Lua: nil
					}
					else
						action.Add( Fake( delay ) );
				}
			}
		}
		else
		{
			action.Add( W( "Chevron", chev ) ); // Wire
			action.Add( ActChev( dialchev, false ) ); // Chevron lights down
			action.Add( Chevs( dialchev, 0 ) ); // Wire
			action.Add( W( "Chevron Locked", 0 ) ); // Wire
		}
		return action;
	}
}
