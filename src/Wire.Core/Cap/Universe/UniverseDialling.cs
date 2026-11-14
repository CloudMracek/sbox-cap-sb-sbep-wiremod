using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Universe;

/*
	Stargate Base Code
	Copyright (C) 2011 Madman07, Llapp
	Edited by AlexALX
*/

/// <summary>
/// ENT.Sequence of lua/entities/stargate_universe (modules/dialling.lua, modules/wire_dial.lua and ENT.Sequence:DialFail of init.lua).
/// In the Lua the table is <c>ENT.Sequence = {}</c> and every gate gets <c>setmetatable(new,{__index=self})</c> of it (RegisterSequenceTable),
/// so <c>self</c> of its functions reaches the members of the gate; here <see cref="Ent"/> is the gate.
/// </summary>
public partial class UniverseSequence : StargateSequence
{
	public UniverseSequence( StargateUniverse ent ) : base( ent ) { }
	public new StargateUniverse Ent => (StargateUniverse)base.Ent;

	// ---- helpers of the translation: {f=..., v={...}, d=...} entries whose arguments are bound when Add is called ----

	/// <summary>{f=self.SetWire,v={self,name,value},d=d}: a number is a Lua number (double).</summary>
	Act W( string name, object? value, double d = 0 ) => Act.Of<string, object?>( Ent.SetWire, d, name, value is int i ? (double)i : value );
	/// <summary>{f=self.DHDSetChevron,v={self,ch[,delay]},d=d}</summary>
	Act Chev( int ch, double d, double? delay = null ) => Act.Of( () => Ent.DHDSetChevron( ch, delay ), d );
	/// <summary>{f=self.DHDSetChevronWire,v={self,ch},d=d}</summary>
	Act ChevWire( int ch, double d ) => Act.Of( () => Ent.DHDSetChevronWire( ch ), d );
	Act Skin( int skin, double d, bool inbound = false, string? symbol = null ) => Act.Of<int, bool, string?>( Ent.ChangeSkin, d, skin, inbound, symbol );
	Act Symbols( bool deactivate, double d = 0 ) => Act.Of<bool, string?>( Ent.ActivateSymbols, d, deactivate, null );
	Act Speed( bool speed, bool speed2, double d ) => Act.Of<bool, bool>( Ent.SetSpeed, d, speed, speed2 );
	Act Bearing( bool b, double d = 0 ) => Act.Of<bool>( Ent.BearingSetSkin, d, b );
	Act Ramp( bool b, double d = 0, bool off = false ) => Act.Of<bool, bool>( Ent.SguRampSetSkin, d, b, off );
	Act Floor( bool b, double d = 0 ) => Act.Of<bool>( Ent.FloorChevron, d, b );
	Act Sound( string path, double level, double pitch, double d = 0 ) => Act.Of<string, double, double>( Ent.EmitSound, d, path, level, pitch );

	/// <summary>address[i] != nil: the 1 based entry or null.</summary>
	static string? At( List<string> address, int i ) => i >= 1 && i <= address.Count ? address[i - 1] : null;

	//###################################################
	//############# Recoded by Llapp ######################
	//###################################################
	public ActionList Dial( bool inbound, bool fast, bool fail, bool busy )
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
		double add = 0;
		var runs = 7;
		var rins = 6;
		if ( count >= 9 && count <= 10 )
		{
			runs = count - 1;
			rins = count - 2;
		}
		if ( Ent.WireSpin && ( inbound && fast || fast ) )
		{
			var delspin = 0.2;
			if ( inbound && Ent.InboundSymbols != 1 )
				delspin = 3;
			action.Add( Act.Of<bool, bool>( Ent.SetSpeed, delspin, false, false ) ); // Roll Forward
		}
		//################# INBOUND
		if ( inbound || fast )
		{
			var t = Ent.Target;
			if ( inbound && !fast && IsValid( t ) && t!.IsNewSlowDial )
			{
				action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0.6, false, true, true, false, false ) ); // The first true tells, "we are in use", but the last tells wire NOT to indicate us as "Active". Otherwise, on a slow dial-in, a gate becomes "Wire-Active" even if it's not currently dialling
				// action:Add({f=self.PlaySpVal,v={self,true},d=0});  (PlaySpVal is nil on the Universe gate: RunActions drops an entry without f)
				action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0.1, false, true, false, false, false ) ); // The 0.1 seconds prevents a bug where an incoming call overrides an outgoing (slow dial) and the first chevrons stays disabled (so we need definitely a shot delay!) - This additional 0.1 we take here has been removed on the chevron7-lock delay in the for loop below
				var dly = Ent.CalcDelaySlow( t, true );
				action = InstantOpen( action, dly, false, true );
			}
			else
			{
				add = 0;
				if ( IsValid( t ) && inbound && !fast )
					add = t!.DialSlowTime( runs, Ent );
				action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, add, false, true, true, false, false ) ); // The first true tells, "we are in use", but the last tells wire NOT to indicate us as "Active". Otherwise, on a slow dial-in, a gate becomes "Wire-Active" even if it's not currently dialling
				// action:Add({f=self.PlaySpVal,v={self,true},d=0});  (nil, dropped)
				action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0.1, false, true, false, false, false ) ); // The 0.1 seconds prevents a bug where an incoming call overrides an outgoing (slow dial) and the first chevrons stays disabled (so we need definitely a shot delay!) - This additional 0.1 we take here has been removed on the chevron7-lock delay in the for loop below
				//SGU havn't in inbound dial chevron symbols!!
				action.Add( Symbols( true ) ); // deactivate all symbols
				action.Add( Skin( 1, 0, inbound ) ); // change the sgu skin
				action.Add( Act.Of<bool>( Ent.ActivateLights, 0, true ) ); // lights on
				action.Add( Bearing( true ) ); // change the bearing skin
				action.Add( Ramp( false ) ); // change the sgu ramp skin
				action.Add( Act.Of<bool>( Ent.SpinFailChecker, 0, true ) );
				if ( inbound && Ent.InboundSymbols >= 2 )
					action.Add( Symbols( false ) ); // activate all symbols
				if ( !inbound )
				{
					if ( At( address, 1 ) != null )
						action.Add( W( "Dialing Symbol", At( address, 1 ) ) ); // Wire
				}
				add = 0.0;
				if ( IsValid( t ) )
					add = Ent.CalcDelayFast( t!, inbound );
				action.Add( Act.Of( Ent.ActivateGateSound, 0.8 + add ) );
				var delspin = 0.2;
				if ( inbound && Ent.InboundSymbols != 1 )
					delspin = 3;
				if ( !Ent.WireSpin )
					action.Add( Speed( true, false, delspin ) ); // Roll Forward
				var tims = 3.6 / rins;
				if ( fast && ( !inbound || Ent.InboundSymbols == 1 ) )
				{
					action.Add( Bearing( true ) ); // change the bearing skin   (the Lua passes an extra true, unused)
					for ( var i = 1; i <= runs; i++ )
					{
						if ( At( address, i ) != null )
						{
							DialAddress = DialAddress + At( address, i );
							DialSymbol = At( address, i )!;
							if ( !inbound && i < runs && At( address, i + 1 ) != null )
								DialNextSymbol = At( address, i + 1 )!;
							else
								DialNextSymbol = "";
						}
						action.Add( W( "Dialing Symbol", DialNextSymbol ) ); // Wire
						if ( i == runs )
							tims = 0.4;
						if ( i == runs && ( !fail || busy ) || i < runs )
						{
							action.Add( Skin( i + 1, 0, inbound, DialSymbol ) ); // change the sgu skin
							action.Add( Act.Of<int>( Ent.ChevronSound, 0, i ) );
							action.Add( W( "Chevron", i ) ); // Wire
							if ( i == runs )
								action.Add( W( "Chevron Locked", 1 ) ); // Wire
							action.Add( W( "Dialing Address", DialAddress ) ); // Wire
							action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
							action.Add( Chev( i, tims ) );
						}
					}
				}
				var deltim = 1.3;
				if ( inbound && Ent.InboundSymbols != 1 )
				{
					for ( var i = 1; i <= runs; i++ )
						action.Add( Chev( i, 0, 0.05 ) );
					deltim = 2.5;
				}
				if ( !Ent.WireSpin )
					action.Add( Act.Of( Ent.StopAtStartPos, deltim + 1 ) ); // Stop at Started Position
				else
					action.Add( Act.Of( () => Ent.FakeDelay(), deltim + 1 ) ); // Stop at Started Position
				if ( fail )
					action.Add( W( "Chevron", -runs ) ); // Wire
			}
		}
		else
		{
			//################# OUTBOUND DIALLING (slow)
			// action:Add({f=self.PlaySpVal,v={true},d=0});  (nil, dropped)
			action.Add( Act.Of( () => Ent.SetStatus( false, 1.0, false, false, 0.0 ), 0 ) ); // The 1 means, it's dailling slowly and "can be dialled in" (About Dialling out) - It's special for SG1 Gate and is handled in ENT:ActivateStargate()
			var t = Ent.Target;
			if ( !fast && IsValid( t ) )
				action.Add( Act.Of<bool, bool>( t!.PauseActions, 0, false, true ) );

			if ( Ent.WireSpin && !Ent.WireSpinDir )
			{
				action.Add( Speed( false, false, 0.3 ) ); // Roll Forward
				action.Add( Act.Of( Ent.StopAtStartPos, 3.5 ) );
			}
			Ent.WireSpin = false;

			action.Add( Symbols( true ) ); // deactivate all symbols
			action.Add( Skin( 1, 0, inbound ) ); // change the sgu skin
			action.Add( Act.Of<bool>( Ent.ActivateLights, 0, true ) ); // lights on
			action.Add( Ramp( false ) ); // change the sgu ramp skin
			action.Add( Act.Of( Ent.ActivateGateSound, 1.4 ) );
			action.Add( Act.Of<bool>( Ent.SpinFailChecker, 0, true ) );

			if ( Ent.SpinSpeed == 1 )
				action.Add( Act.Of( Ent.StopAtStartPos, 3.5 ) ); // Stop at Started Position

			double delay = 0;
			// Chevron 1-9
			//local rnd = {};
			for ( var i = 1; i <= runs; i++ )
			{
				if ( At( Ent.DialledAddress, i ) != null )
				{
					DialAddress = DialAddress + At( Ent.DialledAddress, i );
					DialSymbol = At( Ent.DialledAddress, i )!;
					action.Add( Act.Of<string?>( Ent.SetDiallingSymbol, 0, DialSymbol ) );
				}
				if ( i <= runs && At( Ent.DialledAddress, i ) != null )
					action.Add( W( "Dialing Symbol", At( Ent.DialledAddress, i ) ) ); // Wire
				else
					action.Add( W( "Dialing Symbol", "" ) ); // Wire
				action.Add( Act.Of<double>( Ent.FixSpin, 0, i ) ); //Fix Spin on Fail
				// Spining delay
				/*math.randomseed(os.clock()+i); -- Increases randomness
				rnd[i] = self.LockSymbol[i]*0.11998;*/
				action.Add( Bearing( false ) ); // change the bearing skin
				//action:Add({f=self.SguRampSetSkin,v={self,false},d=0}); -- change the sgu ramp skin
				var dirspin = false;
				if ( i == 1 || i == 3 || i == 5 || i == 7 || i == 9 )
					dirspin = true;
				action.Add( Speed( true, dirspin, 0 ) ); // rnd[i] -- Roll Forward
				if ( i <= runs )
					action.Add( Act.Of<bool>( Ent.FixSpinOnChevron, 0, true ) ); //Fix Spin on Fail
				//action:Add({f=self.StopRollSound,v={self},d=0});
				action.Add( Act.Of<bool, bool>( Ent.PauseActions, 1, false, false ) );
				if ( i == runs )
				{
					var t2 = Ent.Target; // (the Lua redeclares t here)
					if ( !inbound && !fast && IsValid( t2 ) )
						action.Add( Act.Of<bool, bool>( t2!.PauseActions, 0, true, true ) );
					action.Add( W( "Dialing Symbol", "" ) ); // Wire
				}
				//action:Add({f=self.SetSpeed,v={self,false},d=1}); -- Pause the ring
				if ( i == runs && ( !fail || busy ) || i < runs )
				{
					action.Add( Skin( i + 1, 0, inbound, DialSymbol ) ); // change the sgu skin
					action.Add( Bearing( true ) ); // change the bearing skin
					if ( i == runs )
						action.Add( Ramp( true ) ); // change the sgu ramp skin
					action.Add( Act.Of<int>( Ent.ChevronSound, 0, i ) );
					action.Add( W( "Chevron", i ) ); // Wire
					if ( i == runs )
						action.Add( W( "Chevron Locked", 1 ) ); // Wire
					action.Add( W( "Dialing Address", DialAddress ) ); // Wire
					action.Add( W( "Dialed Symbol", DialSymbol ) ); // Wire
				}
				if ( i <= rins )
					action.Add( Chev( i, 0.7 ) );
				else if ( i == runs )
				{
					if ( !fail )
					{
						var t3 = Ent.Target; // (the Lua redeclares t here)
						var dly = Ent.DialSlowDelay;
						if ( IsValid( t3 ) )
							dly = Ent.CalcDelaySlow( t3! );
						action.Add( Chev( i, dly ) );
					}
					else
					{
						if ( busy )
						{
							action.Add( W( "Chevron", runs ) ); // Wire
							action.Add( Chev( i, 1.5 ) );
							action.Add( W( "Chevron", -runs ) ); // Wire
						}
						else
							action.Add( W( "Chevron", -runs, 1 ) ); // Wire
					}
				}
				if ( i <= runs )
					action.Add( Act.Of<bool>( Ent.FixSpinOnChevron, 0, false ) ); //Fix Spin on Fail
			}
		}
		if ( inbound && Ent.InboundSymbols != 1 && !fail )
		{
			var dialaddress = "";
			for ( var i = 1; i <= count - 1; i++ )
			{
				if ( At( address, i ) != null )
					dialaddress = dialaddress + At( address, i );
			}
			action.Add( W( "Dialing Address", dialaddress ) ); // Wire
			action.Add( W( "Chevron", count - 1 ) ); // Wire
		}
		if ( !fail )
		{
			action.Add( Floor( true ) ); // change the floor chevron skin
			action.Add( Ramp( true ) ); // change the sgu ramp skin
			action.Add( Chev( count, 0 ) ); // Activate near DHDs
		}
		return action;
	}

	//################# Instantly open sequence for new slow dial and on button press by AlexALX
	public ActionList InstantOpen( ActionList? action, double delay, bool instant = false, bool inbound = false, bool slow = false, bool nox = false, bool fail = false )
	{
		if ( action == null )
			action = New();
		if ( instant )
			action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0, false, true, false, true, false ) );
		var chevs = 7;
		var count = Ent.DialledAddress.Count;
		if ( inbound && IsValid( Ent.Target ) && Ent.Target!.IsStargate )
			count = Ent.Target.DialledAddress.Count;
		chevs = 7;
		if ( count >= 8 && count <= 10 )
			chevs = count - 1;
		action.Add( Speed( false, false, 0 ) );
		action.Add( Symbols( true ) ); // deactivate all symbols
		action.Add( Skin( 1, 0, inbound ) ); // change the sgu skin
		action.Add( Bearing( true ) ); // change the bearing skin
		action.Add( Ramp( true ) ); // change the sgu ramp skin
		action.Add( Floor( true ) ); // change the floor chevron skin
		if ( inbound || nox )
		{
			if ( !nox )
				action.Add( Sound( Ent.Sounds["Activate"], 90, math.random( 95, 100 ) ) );
			if ( Ent.InboundSymbols >= 2 && inbound )
				action.Add( Symbols( false ) ); // activate all symbols
		}
		var dialaddress = "";
		for ( var i = 1; i <= chevs; i++ )
		{
			if ( At( Ent.DialledAddress, i ) != null )
				dialaddress = dialaddress + At( Ent.DialledAddress, i );
		}
		var dialsymbol = "";
		for ( var i = 1; i <= chevs; i++ )
		{
			if ( At( Ent.DialledAddress, i ) != null )
				dialsymbol = At( Ent.DialledAddress, i )!;
			action.Add( Chev( i, 0 ) );
			action.Add( Skin( i + 1, 0, inbound, dialsymbol ) ); // change the sgu skin
		}
		action.Add( W( "Dialing Address", dialaddress ) ); // Wire
		if ( inbound )
			action.Add( W( "Inbound", 1 ) );
		if ( !fail )
		{
			action.Add( W( "Chevron Locked", 1 ) ); // Wire
			action.Add( W( "Chevron", chevs, delay ) ); // Wire
		}
		else
			action.Add( W( "Chevron", -chevs, delay ) ); // Wire
		return action;
	}

	//################# On Button Chevron Press Feature @Madman07, Edited by AlexALX

	public ActionList OnButtonDialFail( int chev, bool only_chev_wire = false )
	{
		var action = New();
		if ( !only_chev_wire )
		{
			action.Add( Symbols( true ) ); // deactivate all symbols
			action.Add( Skin( 1, 0 ) ); // change the sgu skin
			action.Add( Skin( 0, 0 ) ); // change the sgu skin
			action.Add( Bearing( false ) ); // change the bearing skin
			action.Add( Floor( false ) ); // change the floor chevron skin
			action.Add( Ramp( false, 0, true ) ); // change the sgu ramp skin
			action.Add( Sound( Ent.Sounds["Fail"], 90, math.random( 98, 103 ) ) );
			action.Add( W( "Dialing Address", "" ) ); // Wire
			action.Add( W( "Dialed Symbol", "" ) ); // Wire
		}
		action.Add( W( "Chevron", -chev ) ); // Wire
		return action;
	}

	public ActionList OnButtonChevron( bool lightup, int dialchev, List<string> address, string symbol, bool fail = false, bool busy = false )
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
		{
			action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0, false, false, false, true, true ) );
			action.Add( Act.Of<bool, bool, bool>( Ent.SetDialMode, 0, false, true, false ) );
			if ( Ent.WireSpin )
				action.Add( Act.Of( Ent.StopAtStartPos, 0 ) ); // Stop at Started Position
		}
		else
		{
			action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0, false, false, false, false, false ) );
			action.Add( Act.Of<bool, bool, bool>( Ent.SetDialMode, 0, false, false, false ) );
		}
		if ( lightup )
		{
			if ( dialchev == 1 )
			{
				action.Add( Symbols( true ) ); // deactivate all symbols
				action.Add( Skin( 1, 0, false ) );
				action.Add( Sound( Ent.Sounds["Activate"], 90, math.random( 95, 100 ), 0.5 ) );
			}
			if ( !fail || busy )
			{
				action.Add( Skin( dialchev + 1, 0, false, dialsymbol ) ); // change the sgu skin
				action.Add( Bearing( true ) ); // change the bearing skin
				action.Add( Ramp( false ) ); // change the sgu ramp skin
				action.Add( W( "Chevron", dialchev ) ); // Wire
				if ( symbol == "#" || dialchev == 9 )
					action.Add( W( "Chevron Locked", 1 ) ); // Wire
			}
			else if ( fail )
				action.Add( W( "Chevron", -dialchev ) ); // Wire
			action.Add( W( "Dialing Address", dialaddress ) ); // Wire
			action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
		}
		else
		{
			action.Add( W( "Chevron", dialchev ) ); // Wire
			action.Add( W( "Dialing Address", dialaddress ) ); // Wire
			action.Add( W( "Dialed Symbol", dialsymbol ) ); // Wire
			//action:Add({f=self.ChevronSound,v={self,dialchev+1, true},d=0}); -- Chevron Locked
			action.Add( Act.Of<bool>( Ent.ActivateRing, 0, false ) ); // Stop the ring
			action.Add( W( "Chevron Locked", 0 ) ); // Wire
			if ( dialchev > 0 )
			{
				var i = Ent.SymLock( symbol )[1];
				Ent.Symbols[i]!.SetColor( Color( 40, 40, 40, 255 ) );
			}
			else
			{
				Ent.ChangeSkin( 0, false );
				Ent.SguRampSetSkin( false, true ); // change the sgu ramp skin
				Ent.BearingSetSkin( false ); // change the bearing skin
				Ent.ActivateSymbols( true ); // deactivate all symbols
			}
		}
		return action;
	}
}

/// <summary>The entry points of the base gate (stargate_base) that look into ENT.Sequence of this class.</summary>
public partial class StargateUniverse
{
	protected override ActionList SeqFirstActivation() => Seq.SeqFirstActivation();
	protected override ActionList SeqEncodeChevron( int dialchev, List<string> address ) => Seq.SeqEncodeChevron( dialchev, address );
	protected override ActionList SeqChevron7Lock( int dialchev, List<string> address, bool fail = false, bool busy = false ) => Seq.SeqChevron7Lock( dialchev, address, fail, busy );
	protected override ActionList OnButtonDialFail( int chev, bool only_chev_wire = false ) => Seq.OnButtonDialFail( chev, only_chev_wire );
}
