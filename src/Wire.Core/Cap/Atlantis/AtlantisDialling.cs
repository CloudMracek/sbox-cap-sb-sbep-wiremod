using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Atlantis;

/*
	Stargate SENT for GarrysMod10
	Copyright (C) 2007  aVoN
*/

/// <summary>
/// ENT.Sequence of lua/entities/stargate_atlantis (modules/dialling.lua). <see cref="Ent"/> is the gate (the Lua <c>self</c> reaches it through
/// the metatable of RegisterSequenceTable, whose __newindex is the gate too: <c>self.ChevronLocks = ...</c> sets the field of the gate).
/// </summary>
public partial class AtlantisSequence : StargateSequence
{
	public AtlantisSequence( StargateAtlantis ent ) : base( ent ) { }
	public new StargateAtlantis Ent => (StargateAtlantis)base.Ent;

	// FIXME: Todo - Rewrite this using "ANIM" like in "stargate_iris" sent.
	// ENT.Sequence = {};

	// ---- helpers of the translation: {f=..., v={...}, d=...} entries whose arguments are bound when Add is called ----

	/// <summary>{f=self.SetWire,v={self,name,value},d=d}</summary>
	Act W( string name, object? value, double d = 0 ) => Act.Of<string, object?>( Ent.SetWire, d, name, value is int i ? (double)i : value );
	/// <summary>{f=self.ActivateChevron,v={self,ch,b[,inbound[,body[,fasterdial]]]},d=d}</summary>
	Act ActChev( int ch, bool b, bool inbound = false, int? body = null, bool fasterdial = false, double d = 0 ) => Act.Of( () => Ent.ActivateChevron( ch, b, inbound, body, fasterdial ), d );
	/// <summary>{f=self.SetChevrons,v={self,ch,set[,chevs]},d=d}</summary>
	Act Chevs( int ch, int set, double d = 0, bool chevs = false ) => Act.Of( () => Ent.SetChevrons( ch, set, chevs ), d );
	/// <summary>{f=self.DHDSetChevron,v={self,ch[,delay]},d=d}</summary>
	Act Chev( int ch, double d = 0, double? delay = null ) => Act.Of( () => Ent.DHDSetChevron( ch, delay ), d );
	/// <summary>{f=self.RingLight,v={self,light[,inbound[,shutdown[,atlantis]]]},d=d}</summary>
	Act RingL( double light, bool inbound = false, bool shutdown = false, bool atlantis = false, double d = 0 ) => Act.Of( () => Ent.RingLight( light, inbound, shutdown, atlantis ), d );
	/// <summary>{f=self.RingSound,v={self,play},d=d}</summary>
	Act RingSnd( bool play, double d = 0 ) => Act.Of<bool>( Ent.RingSound, d, play );
	/// <summary>{f=self.Fire,v={self.Entity,input,param[,delay]},d=d}</summary>
	Act FireA( string input, object? param, double delay = 0, double d = 0 ) => Act.Of( () => Ent.Fire( input, param, delay ), d );
	/// <summary>{f=self.EmitSound,v={self.Entity,path,level,pitch},d=d}</summary>
	Act Emit( string path, double level, double pitch, double d = 0 ) => Act.Of<string, double, double>( Ent.EmitSound, d, path, level, pitch );
	/// <summary>{f=self.SetStatus,v={self,b,u,do_not_set_wire_active,newactive,fast},d=d}</summary>
	Act Status( double d, bool b, bool u, bool dns = false, bool newactive = false, bool fast = false ) => Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, d, b, u, dns, newactive, fast );

	/// <summary>address[i] != nil: the 1 based entry or null.</summary>
	static string? At( List<string> address, int i ) => i >= 1 && i <= address.Count ? address[i - 1] : null;

	//################# Pegasus gates - Dialling sequence @aVoN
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
		Ent.ChevronLocks = Ent.ChevronLocksb;
		if ( count == 9 )
		{
			chevs = 8;
			if ( !inbound )
				Ent.ChevronLocks = Ent.ChevronLocks8o;
		}
		else if ( count == 10 )
		{
			chevs = 9;
			if ( !inbound )
				Ent.ChevronLocks = Ent.ChevronLocks9o;
		}
		var t = Ent.Target;
		//################# INBOUND DIALLING
		if ( inbound )
		{
			if ( inbound && !fast && IsValid( t ) && t!.IsNewSlowDial )
			{
				action.Add( Status( 0.6, false, true, true ) ); // The first true tells, "we are in use", but the last tells wire NOT to indicate us as "Active". Otherwise, on a slow dial-in, a gate becomes "Wire-Active" even if it's not currently dialling
				action.Add( Status( 0.1, false, true ) );
				var dly = Ent.CalcDelaySlow( t, true );
				action = InstantOpen( action, dly, false, true );
			}
			else
			{
				var add = 0.0;
				if ( IsValid( t ) )
					add = Ent.CalcDelayFast( t!, inbound );
				add = add + 2.5; // The delay is necessary because the diallin below takes about 4.5 seconds with a delay of 0.1 second between each light
				var rnd = new double[chevs + 2];
				for ( var i = 1; i <= chevs; i++ )
				{
					//math.randomseed(os.clock()+i); -- Increases randomness
					if ( i == 4 && chevs == 7 )
					{
						// This delay must be a bit shorter!
						rnd[i] = math.random( 11, 13 ) / 100.0;
						add = add + ( 0.1 - rnd[i] ) * 12;
					}
					else if ( i == 5 && chevs == 8 )
					{
						// This delay must be a bit shorter!
						rnd[i] = math.random( 12, 15 ) / 100.0; // math.random(12.5,15): the arguments of math.random are cut to integers (LuaJIT)
						add = add + ( 0.1 - rnd[i] ) * 8;
					}
					else
					{
						rnd[i] = math.random( 14, 17 ) / 100.0;
						add = add + ( 0.1 - rnd[i] ) * 4;
					}
				}
				if ( IsValid( t ) && !fast )
					add = add + t!.DialSlowTime( chevs, Ent );
				action.Add( Status( add, false, true, true ) ); // The first true tells, "we are in use", but the last tells wire NOT to indicate us as "Active". Otherwise, on a slow dial-in, a gate becomes "Wire-Active" even if it's not currently dialling
				action.Add( Status( 0.2, false, true ) );
				for ( var i = 1; i <= 9; i++ )
					action.Add( ActChev( i, false, true ) );
				action.Add( Chevs( 0, 0 ) ); // Wire
				action.Add( RingL( 0, true ) );
				action.Add( RingL( 0, false ) );
				action.Add( FireA( "SetBodyGroup", 0, 0.05 ) );
				action.Add( Emit( Ent.Sounds["Ring"], 90, math.random( 98, 103 ), 0.1 ) ); // Ring Sound
				action.Add( FireA( "SetBodyGroup", 1, 0, 0.2 ) ); // Activate the mainlight
				// We are doing exactly 36 steps, so we are adding this delay now in every step.
				//action:Add({f=self.Fire,v={self.Entity,"SetBodyGroup",1},d=0.5}); -- Activate the gate's inbound lights
				for ( var i = 1; i <= 4; i++ )
					action.Add( RingL( Ent.ChevronLocks[1] - 4 + i, true, false, false, rnd[1] ) );
				// Chevron 1-7
				for ( var i = 1; i <= chevs; i++ )
				{
					if ( At( address, i ) != null )
					{
						DialAddress = DialAddress + At( address, i );
						if ( IsValid( Ent.Target ) && Ent.Target!.IsStargate && Ent.Target.GetGateAddress().Length != 0 )
							DialSymbol = At( address, i )!;
						else
							DialSymbol = "";
					}
					// Chevron activated
					var snd = Ent.Sounds["Inbound"];
					if ( i == chevs ) snd = Ent.Sounds["LockInbound"];
					var s = i;
					if ( ( chevs == 8 || chevs == 9 ) && i == 4 )
						s = 8;
					else if ( chevs == 9 && i == 5 )
						s = 9;
					else if ( chevs == 8 && i > 4 )
						s = i - 1;
					else if ( chevs == 9 && i > 5 )
						s = i - 2;
					if ( i == chevs )
						s = 7;
					action.Add( Chevs( s, 1 ) ); // Wire
					action.Add( W( "Chevron", i ) ); // Wire
					action.Add( W( "Dialing Address", DialAddress ) ); // Wire
					action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
					action.Add( Emit( snd, 90, math.random( 98, 103 ) ) );
					action.Add( Chev( i, 0, 0.05 ) );
					action.Add( ActChev( s, true, true ) );
					if ( i == chevs )
					{
						action.Add( W( "Chevron Locked", 1 ) ); // Wire
						action.Add( RingL( 0, false, false, false, 0.4 ) ); // Stop the spinning light - We don't need it anymore
					}
					else
					{
						// Spinning light
						var chevron = Ent.ChevronLocks[s]; // The startindex!
						var rounds = 4;
						if ( i == 3 && chevs == 7 )
							rounds = 12;
						else if ( i == 3 && ( chevs == 8 || chevs == 9 ) )
							rounds = 4;
						else if ( i == 4 && chevs == 8 )
							rounds = 8;
						else if ( i == 5 && chevs == 9 )
							rounds = 4;
						for ( var k = 1; k <= rounds; k++ )
							action.Add( RingL( chevron + k, true, false, false, rnd[1 + i] ) );
					}
				}
			}
		}
		else
		{
			var dir = -1; // Direction, into the moving chevrons goes
			var spin = 32;
			var spintime = 0.07;
			var chevacdelay = 0.5;
			if ( fast )
			{
				spintime = 0.05; // change for inbound delay
				dir = 1;
				spin = 14;
				chevacdelay = 0.4;
			}
			else if ( Ent.FasterDial )
			{
				chevacdelay = 0;
				spintime = 0.05;
			}
			//################# OUTBOUND DIALLING
			var runs = 6;
			var rand = 5;
			if ( count == 9 )
			{
				runs = 7;
				rand = 6;
			}
			else if ( count == 10 )
			{
				runs = 8;
				rand = 7;
			}

			// Random delay
			action.Add( Status( 0, false, true ) );
			for ( var i = 1; i <= 9; i++ )
				action.Add( ActChev( i, false, true ) );
			action.Add( Chevs( 0, 0 ) ); // Wire
			action.Add( RingL( 0, true ) );
			action.Add( RingL( 0, false ) );
			action.Add( FireA( "SetBodyGroup", 0, 0.05 ) );
			if ( fast )
			{
				//sound = self.Sounds.Ring; -- Ring Sound
				action.Add( Emit( Ent.Sounds["Ring"], 90, math.random( 98, 103 ) ) ); // Ring Sound
			}
			else
			{
				action.Add( RingSnd( true ) );
			}
			var rnd = new double[Math.Max( runs, 8 ) + 1]; // Random time-ammount by a call to make it more "unartificial"
			for ( var i = 1; i <= runs; i++ )
			{
				//math.randomseed(os.clock()+i); -- Increases randomness
				rnd[i] = math.Round( math.random( 50, 125 ) / 100.0 );
			}
			var rnds = rnd[1] + rnd[2] + rnd[3] + rnd[4] + rnd[5] + rnd[6];
			if ( chevs == 9 )
				rnds = rnds + rnd[7] + rnd[8];
			else if ( chevs == 8 )
				rnds = rnds + rnd[7] - 1;

			var add = 0.0;
			if ( IsValid( t ) && fast )
				add = Ent.CalcDelayFast( t!, inbound );

			// Time offsets
			var del = 5.5 + add;
			var delta = ( del - rnds ) / rand;
			for ( var i = 1; i <= runs; i++ )
				rnd[i] = math.Round( ( rnd[i] + delta ) * 10 ) / 10;
			if ( chevs == 9 || fast )
			{
				rnds = rnd[1] + rnd[2] + rnd[3] + rnd[4] + rnd[5] + rnd[6];
				if ( chevs == 9 )
					rnds = rnds + rnd[7] + rnd[8];
				else if ( chevs == 8 )
					rnds = rnds + rnd[7];
			}
			if ( At( Ent.DialledAddress, 1 ) != null )
				action.Add( W( "Dialing Symbol", At( Ent.DialledAddress, 1 ) ) ); // Wire
			// Start spinning
			double chev = Ent.ChevronLocks[1] - spin * dir;
			for ( var i = 1; i <= spin; i++ )
			{
				chev = chev + dir;
				action.Add( RingL( chev, false, false, false, spintime ) );
			}
			action.Add( RingL( 0 ) );
			// Chevron 1-7
			for ( var i = 1; i <= chevs; i++ )
			{
				// Output to wire dialled address
				if ( At( Ent.DialledAddress, i ) != null )
				{
					DialAddress = DialAddress + At( Ent.DialledAddress, i );
					DialSymbol = At( Ent.DialledAddress, i )!;
					if ( i <= chevs && At( Ent.DialledAddress, i + 1 ) != null && At( Ent.DialledAddress, i + 1 ) != "DIAL" )
						DialNextSymbol = At( Ent.DialledAddress, i + 1 )!;
					else
						DialNextSymbol = "";
				}
				if ( i < chevs || i == chevs && ( !fail || busy ) && !Ent.chev_destroyed[7] )
				{
					// Chevron activated
					var snd = Ent.Sounds["Chevron"];
					if ( !fast )
						snd = Ent.Sounds["Chevron2"];
					if ( i == chevs )
					{
						snd = Ent.Sounds["Lock"];
						action.Add( W( "Chevron Locked", 1 ) ); // Wire
					}
					action.Add( W( "Chevron", i ) ); // Wire
					action.Add( W( "Dialing Address", DialAddress ) ); // Wire
					action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
					if ( i == chevs ) action.Add( W( "Dialing Symbol", "" ) ); // Wire
					action.Add( Emit( snd, 90, math.random( 98, 103 ) ) );
					action.Add( Chev( i, 0, 0.05 ) );
					var s = i;
					var b = i + 1;
					if ( ( chevs == 8 || chevs == 9 ) && i == 7 )
					{
						s = 8;
						b = 9;
					}
					else if ( chevs == 9 && i == 8 )
					{
						s = 9;
						b = 10;
					}
					else if ( i == chevs )
					{
						s = 7;
						b = 8;
						if ( chevs == 8 )
							b = 11;
						else if ( chevs == 9 )
							b = 12;
					}
					action.Add( Chevs( s, 1 ) ); // Wire
					action.Add( ActChev( s, true, false, b, Ent.FasterDial, chevacdelay ) );
					action.Add( W( "Dialing Symbol", DialNextSymbol ) ); // Wire
					if ( i == chevs )
					{
						// Delay correction, or the gate openes to fast or slow because of the random dialling times
						var correction = del - rnds;
						if ( busy )
						{
							action.Add( RingL( 0, false, false, false, 1.4 + correction ) ); // Stop the spinning light - We don't need it anymore
							action.Add( W( "Chevron", -chevs ) ); // Tell Wire, we failed to lock!
						}
						else
						{
							action.Add( RingL( 0, false, false, false, 0.4 + correction ) ); // Stop the spinning light - We don't need it anymore
						}
					}
					else
					{
						// Spinning light
						dir = dir * ( -1 ); // Change the direction of the spinning
						double rounds;
						if ( fast )
						{
							rounds = ( rnd[i] * 10 - 4 ) * 2; // Calculate the necessary rounds for each spin
						}
						else
						{
							rounds = 40;
							if ( !Ent.FasterDial )
								action.Add( RingSnd( true ) );
							if ( i == 2 || i == 4 )
								rounds = 32;
							else if ( i == 3 )
								rounds = 48;
							else if ( i == 6 )
							{
								rounds = 32;
								if ( chevs == 8 || chevs == 9 )
									rounds = 52;
							}
							else if ( i == 7 )
							{
								if ( chevs == 9 )
									rounds = 40;
								else if ( chevs == 8 )
									rounds = 56;
							}
							else if ( i == 8 )
								rounds = 20;
						}
						double chev2 = Ent.ChevronLocks[i + 1] - rounds * dir;
						for ( var k = 1; k <= rounds; k++ )
						{
							chev2 = chev2 + dir;
							action.Add( RingL( chev2, false, false, false, spintime ) );
						}
						if ( !fast && i == 8 && chevs == 9 )
						{
							chev2 = Ent.ChevronLocks[i + 1] - 36 * dir;
							for ( var k = 1; k <= 36; k++ )
							{
								chev2 = chev2 + dir;
								action.Add( RingL( chev2, false, false, false, spintime ) );
							}
						}
						action.Add( RingL( 0 ) ); // Stop the light of the spinning wheel
					}
				}
				else
				{
					action.Add( W( "Chevron", -chevs ) ); // Tell Wire, we failed to lock!
					action.Add( RingSnd( false ) );
				}
			}
		}
		if ( !fail )
			action.Add( Chev( count ) ); // Activate near DHDs
		return action;
	}

	//################# DialFail sequence @aVoN
	public override ActionList DialFail( bool instant_stop = false, bool play_sound = false, bool fail = false )
	{
		var action = New();
		var delay = 1.5;
		if ( instant_stop ) delay = 0;
		action.Add( Status( 0, false, true, true ) ); // We need to keep in "dialling" mode to get around with conflicts
		if ( Ent.Active || play_sound )
		{
			action.Add( RingSnd( false ) );
			action.Add( Emit( Ent.Sounds["Fail"], 90, math.random( 95, 105 ) ) ); // Fail sound
		}
		action.Add( Act.Of<bool>( Ent.SetShutdown, 0, true ) );
		action.Add( Act.Of<double, bool>( Ent.DHDDisable, delay, 1.5, true ) ); // Shutdown EVERY DHD

		// Stop all chevrons (if active only!)
		if ( Ent.Active || play_sound )
		{
			//if (self.Entity:GetClass() == "stargate_supergate") then
			//	action:Add({f=self.DisActivateLights,v={self,true},d=0});
			//end

			action.Add( Act.Of<bool>( Ent.ActivateRing, 0, false ) );

			for ( var i = 1; i <= 9; i++ )
				action.Add( ActChev( i, false ) );
		}
		if ( Ent.HasShutdown )
		{
			var a = Ent.Active || play_sound;
			action.Add( Act.Of( () => Ent.ShutdownGate( true, a ), 0 ) );
		}
		if ( Ent.GetClass() == "stargate_supergate" )
			action.Add( Act.Of( () => Ent.DisActivateLights(), 0 ) );
		action.Add( W( "Dialing Address", "" ) ); // Wire
		action.Add( W( "Dialing Symbol", "" ) ); // Wire
		action.Add( W( "Dialed Symbol", "" ) ); // Wire
		action.Add( W( "Chevron Locked", 0 ) ); // Wire
		action.Add( Chevs( 0, 0 ) ); // Wire
		action.Add( Status( 0.8, false, false ) ); // Make the Wire-Value of "-7" = dial-fail stay longer so people's script work along with the sound
		action.Add( W( "Chevron", 0 ) ); // Wire
		action.Add( Act.Of<bool>( Ent.SetShutdown, 0, false ) );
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
		for ( var i = 1; i <= 9; i++ )
			action.Add( ActChev( i, false, true ) );
		action.Add( Chevs( 0, 0 ) ); // Wire
		action.Add( RingSnd( false ) );
		action.Add( RingL( 0, true, true ) );
		action.Add( RingL( 0, false, true ) );
		action.Add( FireA( "SetBodyGroup", 0, 0.05 ) );
		for ( var i = 1; i <= chevs; i++ )
		{
			var b = i + 1;
			if ( i == 8 )
				b = 11;
			else if ( i == 9 )
				b = 12;
			action.Add( ActChev( i, true, inbound, b ) );
			action.Add( Chev( i ) );
		}
		if ( inbound )
			action.Add( RingL( 36, true ) );
		var dialaddress = "";
		for ( var i = 1; i <= chevs; i++ )
		{
			if ( At( Ent.DialledAddress, i ) != null )
				dialaddress = dialaddress + At( Ent.DialledAddress, i );
		}
		action.Add( Chevs( chevs, 1, 0, true ) ); // Wire
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		action.Add( W( "Dialing Symbol", "" ) ); // Wire
		if ( !fail )
		{
			action.Add( W( "Chevron", chevs ) ); // Wire
			action.Add( W( "Chevron Locked", 1 ) ); // Wire
		}
		else
			action.Add( W( "Chevron", -chevs ) ); // Wire
		if ( inbound )
			action.Add( W( "Inbound", 1 ) );
		if ( nox || !inbound )
			action.Add( Act.Of( () => Ent.FakeDelay(), delay ) );
		else
			action.Add( Emit( Ent.Sounds["LockInbound"], 90, math.random( 98, 103 ), delay ) );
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
			action.Add( ActChev( 1, false, false, null, false, 0.1 ) );
			action.Add( Act.Of( () => Ent.ShutdownGate( false, false ), 0 ) );
			action.Add( Emit( Ent.Sounds["Fail"], 90, math.random( 98, 103 ) ) );
			action.Add( W( "Dialing Address", "" ) ); // Wire
			action.Add( W( "Dialed Symbol", "" ) ); // Wire
			action.Add( W( "Dialing Symbol", "" ) ); // Wire
		}
		action.Add( W( "Chevron", -chev ) ); // Wire
		return action;
	}

	public override ActionList OnButtonChevron( bool lightup, int dialchev, List<string> address, string symbol, bool fail = false, bool busy = false, bool slow = false )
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
		if ( dialchev >= 1 )
			action.Add( Status( 0, false, false, false, true, true ) );
		else
			action.Add( Status( 0, false, false, false, false ) );

		var actdialchev = dialchev;
		if ( !lightup ) actdialchev = actdialchev + 1;
		if ( symbol != "#" && actdialchev != 9 )
		{
			if ( actdialchev == 7 || actdialchev == 8 )
				actdialchev = actdialchev + 1;
		}
		else
		{
			actdialchev = 7;
		}

		var b = dialchev + 1;

		if ( dialchev == 7 && symbol != "#" )
			b = 9;
		else if ( dialchev == 8 && symbol != "#" )
			b = 10;
		else if ( dialchev == 8 && symbol == "#" )
			b = 11;
		else if ( dialchev == 9 )
			b = 12;

		if ( !lightup )
		{
			if ( dialchev == 7 && symbol == "#" )
				b = 9;
			else if ( dialchev == 8 )
				b = 10;
		}

		if ( lightup )
		{
			var dir = Math.Pow( -1, dialchev ); // Direction, into the moving chevrons goes
			double rounds = 16;
			var spintime = 0.05;
			if ( slow )
			{
				spintime = 0.06;
				rounds = 32;
			}
			var snd = Ent.Sounds["Chevron2"];
			double chev = Ent.ChevronLocksb[actdialchev] - rounds * dir; // where are we starting?
			action.Add( RingL( 0, true, true ) );
			action.Add( RingL( 0, false, true ) );
			action.Add( W( "Dialing Symbol", dialsymbol ) ); // Wire
			//action:Add({f=self.EmitSound,v={self.Entity,self.Sounds.Ring,90,math.random(98,103)},d=0}); -- Ring Sound
			if ( slow ) action.Add( RingSnd( true ) );
			for ( var i = 1; i <= rounds; i++ )
			{
				chev = chev + dir;
				action.Add( RingL( chev, false, false, false, spintime ) );
			}
			action.Add( RingSnd( false ) );
			if ( actdialchev != 7 || !fail )
				action.Add( Emit( snd, 90, math.random( 98, 103 ) ) );
			if ( !fail || busy )
			{
				action.Add( ActChev( actdialchev, true, false, b ) ); // Chevron lights up
				action.Add( Chevs( actdialchev, 1 ) ); // Wire
				action.Add( W( "Chevron", dialchev ) ); // Wire
			}
			else if ( fail )
			{
				action.Add( RingL( 0, true, true ) );
				action.Add( RingL( 0, false, true ) );
				action.Add( W( "Chevron", -dialchev ) ); // Wire
			}
			action.Add( W( "Dialing Address", dialaddress ) ); // Wire
			action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
			action.Add( W( "Dialing Symbol", "" ) ); // Wire

			if ( actdialchev == 7 )
			{
				if ( !fail )
					action.Add( W( "Chevron Locked", 1 ) ); // Wire
				else
				{
					var delay = 2.0;
					if ( busy ) delay = 1.5;
					action.Add( Emit( snd, 90, math.random( 98, 103 ), delay ) );
				}
			}
		}
		else
		{
			//local snd = self.Sounds.Chevron2;
			//action:Add({f=self.EmitSound,v={self.Entity,snd,90,math.random(98,103)},d=0});
			action.Add( Act.Of( Ent.StopActions, 0 ) );
			action.Add( RingL( 0, true, true ) );
			action.Add( RingL( 0, false, true ) );

			action.Add( ActChev( actdialchev, false, false, b ) ); // Chevron lights down
			action.Add( Chevs( actdialchev, 0 ) ); // Wire

			action.Add( W( "Chevron", dialchev ) ); // Wire
			action.Add( W( "Dialing Address", dialaddress ) ); // Wire
			action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
			action.Add( W( "Dialing Symbol", "" ) ); // Wire
			action.Add( W( "Chevron Locked", 0 ) ); // Wire
		}
		return action;
	}
}
