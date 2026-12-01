using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/entities/stargate_base/modules/events.lua, Copyright (C) 2007 aVoN; Stargate Base Code Copyright (C) 2011 Madman07, Llapp
// ======================================================================================================================================


/// <summary>One action of a Lua sequence table: <c>{f=function, v={args}, d=delay}</c> or <c>{pause=true, d=delay}</c> (the arguments are bound when it is made, like <c>v</c>).</summary>
public sealed class Act
{
	/// <summary>f and v: the function with its arguments already bound.</summary>
	public Action? f;
	/// <summary>d: the delay after this action.</summary>
	public double d;
	/// <summary>pause=true</summary>
	public bool pause;
	/// <summary>A package of actions of the RunActions (a table with the actions at its numeric keys and the delay in d).</summary>
	public List<Act>? Package;

	public static Act Pause( double d ) => new() { pause = true, d = d };
	public static Act Of( Action f, double d ) => new() { f = f, d = d };
	public static Act Of<T1>( Action<T1> f, double d, T1 a ) => new() { f = () => f( a ), d = d };
	public static Act Of<T1, T2>( Action<T1, T2> f, double d, T1 a, T2 b ) => new() { f = () => f( a, b ), d = d };
	public static Act Of<T1, T2, T3>( Action<T1, T2, T3> f, double d, T1 a, T2 b, T3 c ) => new() { f = () => f( a, b, c ), d = d };
	public static Act Of<T1, T2, T3, T4>( Action<T1, T2, T3, T4> f, double d, T1 a, T2 b, T3 c, T4 e ) => new() { f = () => f( a, b, c, e ), d = d };
	public static Act Of<T1, T2, T3, T4, T5>( Action<T1, T2, T3, T4, T5> f, double d, T1 a, T2 b, T3 c, T4 e, T5 g ) => new() { f = () => f( a, b, c, e, g ), d = d };
	public static Act Of<T1, T2, T3, T4, T5, T6>( Action<T1, T2, T3, T4, T5, T6> f, double d, T1 a, T2 b, T3 c, T4 e, T5 g, T6 h ) => new() { f = () => f( a, b, c, e, g, h ), d = d };
}

/// <summary>
/// The "additive" table of ENT.Sequence:New (events.lua: seq_base.Add and meta.__add): a list of actions that can be added with the + operator.
/// </summary>
public sealed class ActionList : List<Act>
{
	public ActionList() { }
	public ActionList( IEnumerable<Act> t_in ) : base( t_in ) { }
	/// <summary>local add = function(t1,t2): a new table with the actions of both.</summary>
	public static ActionList operator +( ActionList t1, ActionList t2 )
	{
		var t = new ActionList();
		foreach ( var v in t1 ) t.Add( v );
		foreach ( var v in t2 ) t.Add( v );
		return t;
	}
}


/// <summary>
/// ENT.Sequence of stargate_base (events.lua): the table of the sequences of one gate. In the Lua its metatable indexes the entity
/// (<c>setmetatable(new_Sequence,{__index=self,__newindex=self})</c>), so a function of the sequence reaches the members of the gate through
/// <c>self</c>; here it is <see cref="Ent"/>. The functions that only the gate classes define (Dial, InstantOpen, OnButtonDialFail and the
/// wire dial Seq* functions) are virtual and raise the Lua error of calling a nil value when a gate class does not define them.
/// </summary>
public class StargateSequence
{
	public readonly StargateBase Ent;
	public StargateSequence( StargateBase ent ) { Ent = ent; }

	static Exception Nil( string name ) => new InvalidOperationException( "attempt to call method '" + name + "' (a nil value)" );

	//################# Adds possibility to tables to be "additive" (needed for the effects later because they are various combinations of each other) @aVoN
	public ActionList New( IEnumerable<Act>? t_in = null ) => t_in != null ? new ActionList( t_in ) : new ActionList();

	// Sequences of the gate classes (dialling.lua of each gate); not defined by stargate_base
	public virtual ActionList Dial( bool inbound, bool fast, bool fail, bool busy ) => throw Nil( "Dial" );
	public virtual ActionList InstantOpen( ActionList? action, double delay, bool instant = false, bool inbound = false, bool slow = false, bool nox = false, bool fail = false ) => throw Nil( "InstantOpen" );
	public virtual ActionList OnButtonDialFail( int chev, bool only_chev_wire = false, bool busy = false ) => throw Nil( "OnButtonDialFail" );
	public virtual ActionList OnButtonChevron( bool lightup, int dialchev, List<string> address, string symbol, bool fail = false, bool busy = false, bool disRingRotate = false ) => throw Nil( "OnButtonChevron" );
	public virtual ActionList SeqFirstActivation() => throw Nil( "SeqFirstActivation" );
	public virtual ActionList SeqEncodeChevron( int dialchev, List<string> address ) => throw Nil( "SeqEncodeChevron" );
	public virtual ActionList SeqChevron7Lock( int dialchev, List<string> address, bool fail = false, bool busy = false ) => throw Nil( "SeqChevron7Lock" );

	//################# DialFail sequence @aVoN
	public virtual ActionList DialFail( bool instant_stop = false, bool play_sound = false, bool fail = false )
	{
		var action = New();
		double delay = 1.5;
		if ( instant_stop ) delay = 0;
		action.Add( Act.Of( () => Ent.SetStatus( false, true, false, false, false ), 0 ) ); // We need to keep in "dialling" mode to get around with conflicts
		if ( Ent.Active || play_sound )
		{
			action.Add( Act.Of( Ent.DialFailSound, 0 ) ); // Fail sound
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
			{
				action.Add( Act.Of<int, bool>( Ent.ActivateChevron, 0, i, false ) );
			}
		}
		if ( Ent.HasShutdown )
		{
			var a = Ent.Active || play_sound;
			action.Add( Act.Of( () => Ent.ShutdownGate( true, a ), 0 ) );
		}
		if ( Ent.GetClass() == "stargate_supergate" )
		{
			action.Add( Act.Of( () => Ent.DisActivateLights( false, true ), 0 ) );
		}
		action.Add( Act.Of<string, object?>( Ent.SetWire, 0, "Dialing Address", "" ) ); // Wire
		action.Add( Act.Of<string, object?>( Ent.SetWire, 0, "Dialing Symbol", "" ) ); // Wire
		action.Add( Act.Of<string, object?>( Ent.SetWire, 0, "Dialed Symbol", "" ) ); // Wire
		action.Add( Act.Of<string, object?>( Ent.SetWire, 0, "Received", "" ) ); // Wire
		action.Add( Act.Of( () => Ent.SetChevrons( 0, 0 ), 0 ) ); // Wire
		action.Add( Act.Of( () => Ent.SetStatus( false, false, false, false, false ), 0.8 ) ); // Make the Wire-Value of "-7" = dial-fail stay longer so people's script work along with the sound
		action.Add( Act.Of<string, object?>( Ent.SetWire, 0, "Chevron Locked", 0.0 ) ); // Wire
		action.Add( Act.Of<string, object?>( Ent.SetWire, 0, "Chevron", 0.0 ) ); // Wire
		action.Add( Act.Of<bool>( Ent.SetShutdown, 0, false ) );
		return action;
	}

	//#################  Open the stargate @aVoN
	public virtual ActionList OpenGate()
	{
		// The DHD On/Off is for the random gatejump (to fix it)
		var action = New( new[] { Act.Of( () => Ent.DHDDisable( 0 ), 0 ) } ); // First, disable all DHDs near it (not the DHD which dialled this gate!)
		for ( var i = 1; i <= Ent.DialledAddress.Count - 1; i++ )
		{
			var ii = i;
			action.Add( Act.Of( () => Ent.DHDSetChevron( ii, 0.05, true ), 0 ) ); // Reactivate every DHD's symbols (exept of the one, which dialled)
		}
		action.Add( Act.Of( Ent.CheckTarget, 0 ) );
		var n = Ent.DialledAddress.Count;
		action.Add( Act.Of( () => Ent.DHDSetChevron( n, 0.2, true ), 0 ) ); // DIAL Button
		action.Add( Act.Of( Ent.DHDSetAllBusy, 0 ) ); // Set them all busy to avoid problems
		action.Add( Act.Of<bool>( Ent.SetShutdown, 0, false ) );
		action.Add( Act.Of( Ent.Open, 0 ) ); // This actually openes the gate
		// Close the gate after certain ammount of time
		var autoclose = StarGateCfg.Get( "stargate", "autoclose_time", 38.0 );
		action.Add( Act.Of( () => Ent.SetStatus( true, false, false, false, false ), autoclose * 60 ) );
		if ( autoclose > 0 )
		{
			action.Add( Act.Of( () => Ent.Close(), 0 ) ); // Close the gate after the ammount of time mentioned above
		}
		return action;
	}
}

/// <summary>ENT.EventHorizonData of the gate classes.</summary>
public sealed class EventHorizonData
{
	public double OpeningDelay, OpenTime, NNFix;
	/// <summary>EventHorizonData.LightColor (only read by stargate_base cl_init.lua) and the BaseClass table the derive system (table.Inherit) sets.</summary>
	public EventHorizonLightColor? LightColor;
	public EventHorizonData? BaseClass;
	public string Type = "";
	public string? Kawoosh;
	/// <summary>EventHorizonData.Model (event_horizon init.lua EHType).</summary>
	public string? Model;
}

/// <summary>self.DialType of the gate.</summary>
public sealed class DialTypeTable
{
	public bool Inbound, Fast, Nox;
}

/// <summary>What the gate asks of its event horizon entity (event_horizon, translated in Cap/Stargate/EventHorizon*.cs).</summary>
public interface IGateEventHorizon
{
	bool Unstable { get; }
	void Flicker( bool reset = false );
	void EHType( bool reset );
	void SetEHColor( WireColor col );
	bool IsValid();
	void Shutdown( bool ignore );
	bool IsOpen();
	void Remove();
	Dictionary<string, string> Sounds { get; }
	IGateEventHorizon? Target { get; set; }
	StargateBase? TargetGate { get; set; }
	bool SecretDial { get; set; }
	void SetTarget( StargateBase? gate );
}

/// <summary>What the gate asks of a DHD (dhd_base, translated in Cap/Dhd/).</summary>
public interface IGateDhd
{
	string GetClass();
	bool IsValid();
	StargateBase? Target { get; }
	StargateBase? LockedGate { get; }
	bool IsGroupDHD { get; }
	bool Disabled { get; }
	bool Destroyed { get; }
	void Shutdown( double d );
	void AddChevron( string? btn, bool a, bool b );
	void SetBusy( double d );
}

public abstract partial class StargateBase
{
	const bool DEBUG = false; // the global DEBUG of the Lua is never set

	/// <summary>self.Shutdown exists (ENT:Shutdown of the gate class: "Add additional shutdown sequences").</summary>
	public virtual bool HasShutdown => false;
	/// <summary>self.Shutdown(self, a, b) of the gate class.</summary>
	public virtual void ShutdownGate( bool a, bool b ) { }
	/// <summary>ENT:DisActivateLights(a,b) (stargate_supergate).</summary>
	public virtual void DisActivateLights( bool a = false, bool b = false ) { }
	/// <summary>ENT:InstantLightUp() (stargate_supergate).</summary>
	public virtual void InstantLightUp() => throw new InvalidOperationException( "attempt to call method 'InstantLightUp' (a nil value)" );

	public Entity? Iris;
	public IGateDhd? LockedDHD;
	public Entity? LockedDestC;

	//################################## Register a new Sequence Table to this gate @aVoN
	public virtual void RegisterSequenceTable()
	{
		Sequence = NewSequenceTable();
	}

	/// <summary>The class of the Sequence table of this gate (ENT.Sequence of the Lua class).</summary>
	protected virtual StargateSequence NewSequenceTable() => new StargateSequence( this );

	public void CheckTarget()
	{
		if ( !IsValid( Target ) ) return;
		if ( !IsValid( Target!.Target ) )
		{
			Target.Target = this;
		}
	}

	//##################################
	//#### Open/Close Handling
	//##################################

	//################# Close wormhole (effect) @aVoN
	public void Close( bool ignore = false )
	{
		if ( DummyClose ) return; // gate.Close = DummyFunction (stargate_orlin JammingGates)
		if ( !IsValid( this ) ) return;
		StopActions();
		// Remove the EH
		if ( EventHorizon != null && EventHorizon.IsValid() )
		{
			EventHorizon.Shutdown( ignore );
		}
		// Stop all chevrons
		var action = Sequence.New( new[] {
			Act.Of( () => SetStatus( true, true, false, false, false ), 0 ),
			Act.Pause( 2.7 ),
		} );
		action.Add( Act.Of<bool>( SetShutdown, 0, true ) );
		for ( var i = 1; i <= 9; i++ )
		{
			action.Add( Act.Of<int, bool>( ActivateChevron, 0, i, false ) );
		}
		// Add additional shutdown sequences
		if ( HasShutdown )
		{
			action.Add( Act.Of( () => ShutdownGate( false, true ), 0 ) );
		}
		if ( GetClass() == "stargate_supergate" )
		{
			action.Add( Act.Of( () => DisActivateLights(), 0 ) );
		}
		action.Add( Act.Of<string, object?>( SetWire, 0, "Chevron", 0.0 ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Chevron Locked", 0.0 ) ); // Wire
		action.Add( Act.Of( () => SetChevrons( 0, 0 ), 0 ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Dialing Address", "" ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Dialing Symbol", "" ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Dialed Symbol", "" ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Received", "" ) ); // Wire
		action.Add( Act.Of( () => SetStatus( false, false, false, false, false ), 0 ) ); // Add the "close" flag
		action.Add( Act.Of( () => DHDDisable( 0, true ), 0 ) );
		action.Add( Act.Of<bool>( SetShutdown, 0, false ) );
		RunActions( action );

	}

	//################# Openes the gate (creates the event horizon) @aVoN
	public virtual void Open()
	{
		if ( DummyOpen ) return; // gate.Open = DummyFunction (stargate_orlin JammingGates)
		if ( !IsValid( this ) ) return;
		var e = (IGateEventHorizon)ents.Create( "event_horizon" )!;
		var ee = (Entity)e;
		if ( GetClass() == "stargate_supergate" )
		{
			ee.SetPos( GetPos() + GetUp() * 2375 );
		}
		else
		{
			ee.SetPos( GetPos() );
		}
		ee.SetAngles( GetAngles() );
		ee.SetParent( this );
		//e:SetColor(self.Entity:GetColor())
		// Set another sound to the gate (must be done before spawning it)
		if ( Sounds != null && Sounds.TryGetValue( "Open", out var open ) )
		{
			e.Sounds["Open"] = open;
		}
		ee.Spawn();
		ee.Activate();
		if ( Outbound ) e.SetTarget( Target ); // We tell the Eventhorizon the GATE (not the EH of the gate) where to find the EH of this gate
		if ( IsValid( EventHorizon as Entity ) ) ( (Entity)EventHorizon! ).Remove(); // WORKAROUND for the EH-Stay bug: New EH's will definitely override the old!
		EventHorizon = e;
		OnButtLock = false;
		var dialadr = DialledAddress;
		if ( dialadr.Count == 10 && string.Concat( dialadr ) == ScrAddress + "DIAL" )
		{
			EventHorizon.SecretDial = true;
		}
	}

	//################# Emergency shutdown of the gate @aVoN
	public void EmergencyShutdown( bool dont_clear_address = false, bool instant_stop = false )
	{
		if ( DummyEmergencyShutdown ) return; // gate.EmergencyShutdown = DummyFunction (stargate_orlin JammingGates)
		if ( !IsOpen )
		{
			StopActions(); // Stop all previous actions
			if ( Dialling )
			{
				if ( Active || NewActive )
				{
					RunActions( Sequence.DialFail( instant_stop, false ) ); // Add dialfail sequence
				}
				if ( IsValid( Target ) )
				{
					Target!.NoxDialingType = false;
					Target.NoxIrisReactivated = false;
				}
				OnButtLock = false;
				Target = null;
				Dialling = false;
				NoxDialingType = false;
				NoxIrisReactivated = false;
				if ( !dont_clear_address )
				{
					DialledAddress = new();
				}
			}
		}

	}

	public void ResetVars()
	{
		NoxDialingType = false;
		NoxIrisReactivated = false;
		Close( false ); // self:Close(ignore): ignore is an undefined global (nil)
		OnButtLock = false;
		DialledAddress = new();
		DialledAddress.Clear();
		Target = null;
	}

	//################# Deactivates the stargate, when it's opened @aVoN
	public void DeactivateStargate( bool ignore = false )
	{
		if ( DummyDeactivateStargate ) return; // gate.DeactivateStargate = DummyFunction (stargate_orlin JammingGates)
		if ( IsOpen && !Dialling && ( Outbound || ignore ) )
		{
			if ( IsValid( Target ) )
			{
				Target!.Close( ignore );
				Target.NoxDialingType = false;
				Target.NoxIrisReactivated = false;
				Target.OnButtLock = false;
				Target.DialledAddress = new();
				Target.DialledAddress.Clear();
				Target.Target = null;
			}
			NoxDialingType = false;
			NoxIrisReactivated = false;
			Close( ignore );
			OnButtLock = false;
			DialledAddress = new();
			Jumped = false; // nil
			Jumping = false; // nil
			DialledAddress.Clear();
			Target = null;
		}
	}

	//#################  Run the dial process, activate the gate ETC @aVoN
	public void ActivateStargate( bool inbound = false, bool fast = false )
	{
		if ( DummyActivateStargate ) return; // gate.ActivateStargate = DummyFunction (stargate_orlin JammingGates)
		if ( JamUnjamsOnActivate )
		{
			// localGate.ActivateStargate = function(inbound, fast) StarGate.UnJamGate(StarGate.GetRemoteStargate(localGate)); localGate:ActivateStargate(inbound, fast) end
			// The function is defined without self but called with the colon, so inbound is the gate itself and fast is the inbound the caller passed;
			// UnJamGate of the remote gate un-jams this gate too (it restores the function), so the second call reaches the real one.
			StarGate.UnJamGate( StarGate.GetRemoteStargate( this ) );
			if ( JamUnjamsOnActivate ) throw new LuaError( "stack overflow" ); // the remote gate was gone: in Lua the function calls itself without end
			ActivateStargate( true, inbound );
			return;
		}
		var e = Target; // Quick reference (keeps code shorter)
		var fail = false;
		var busy = false;
		// prepare power calculations, and check for energy
		CheckConnection();
		NoxDialingType = false;
		NoxIrisReactivated = false;
		if ( HasRD && !CheckEnergy( true ) && !Dialling && !inbound )
		{
			Outbound = true;
			var action = Sequence.New();
			action = Sequence.DialFail( false, true );
			RunActions( action );
		}
		else
		{
			// proper dialing
			if ( !Dialling )
			{
				var action = Sequence.New();
				if ( IsOpen )
				{
					DeactivateStargate();
				}
				else
				{
					if ( inbound || ( DialledAddress != null && ( DialledAddress.Count >= 8 && DialledAddress.Count <= 10 ) && !IsBlocked( false, false, true ) ) )
					{
						if ( IsValid( e ) && e!.IsStargate && !( e.IsOpen || e.Dialling == true ) && ( inbound || !inbound && CheckEnergy() ) && ( inbound || !e.IsBlocked( false, false, true ) ) )
						{
							action = Sequence.OpenGate();
							//################# And open the other gate
							if ( !inbound )
							{
								StopActions();
								// When the other gate just was going to dial out, stop it now!
								if ( IsValid( e.Target ) )
								{
									e.Target!.StopActions();
									if ( e.Target != this )
									{
										// FIXME: CHECK IF THIS IS A BUG!
										//e.Target:Close();
										e.Target.EmergencyShutdown( true, false );
									}
								}
								e.EmergencyShutdown( true, fast ); // Interrupt manual dialing, but keep the address (second true means, to make the gate's chevron disabled immediately)
								e.Target = this; // Tell the other gate, who is calling now
								e.NoxDialingType = false;
								if ( fast )
								{
									e.ActivateStargate( true, true ); // Dialed by a DHD
								}
								else
								{
									e.ActivateStargate( true ); // Dialed by a dialup computer :P
								}
							}
						}
						else
						{
							if ( IsValid( e ) && e!.IsStargate && ( e.IsOpen || e.Dialling == true || e.IsBlocked( false, false, true ) ) && !inbound || IsSelfDial() )
							{
								busy = true;
							}
							Target = null;
							action = Sequence.DialFail( false, true, true );
							fail = true;
						}
						SetShutdown( false );
						if ( !DEBUG ) // No debug, no instant open
						{
							action = Sequence.Dial( inbound, fast, fail, busy ) + action;
						}
					}
					else
					{
						action = Sequence.DialFail( false, true );
					}
					if ( inbound )
					{
						Outbound = false;
					}
					else
					{
						Outbound = true;
					}
				}
				action.Add( Act.Of( () => { DialledAddress = new(); }, 0 ) ); // Clear old address after dial
				RunActions( action );
			}
		}
	}

	//#################  Run the dial process, activate the gate ETC @aVoN
	public void NoxActivateStargate( bool inbound = false )
	{
		if ( Cooldown ) return;
		var e = Target; // Quick reference (keeps code shorter)
		var fail = false;
		// prepare power calculations, and check for energy
		CheckConnection();
		NoxDialingType = true;
		if ( HasRD && !CheckEnergy( true ) && !Dialling && !inbound || !IsValid( e ) && !IsSelfDial() )
		{
			Outbound = true;
			var action = Sequence.New();
			action = Sequence.DialFail( false, true );
			RunActions( action );
			return;
		}
		// proper dialing
		if ( !Dialling )
		{
			var action = Sequence.New();
			if ( IsOpen )
			{
				DeactivateStargate();
			}
			else
			{
				if ( inbound || ( DialledAddress != null && ( DialledAddress.Count >= 8 && DialledAddress.Count <= 10 ) && !IsBlocked( false, false, true ) ) )
				{
					if ( IsValid( e ) && e!.IsStargate && !( e.IsOpen || e.Dialling == true ) && ( inbound || !inbound && CheckEnergy() ) && ( inbound || !e.IsBlocked( false, false, true ) ) )
					{
						action = Sequence.OpenGate();
						//################# And open the other gate
						if ( !inbound )
						{
							StopActions();
							// When the other gate just was going to dial out, stop it now!
							if ( IsValid( e.Target ) )
							{
								e.Target!.StopActions();
								if ( e.Target != this )
								{
									// FIXME: CHECK IF THIS IS A BUG!
									//e.Target:Close();
									e.Target.EmergencyShutdown();
								}
							}
							e.EmergencyShutdown( true, true ); // Interrupt manual dialing, but keep the address (second true means, to make the gate's chevron disabled immediately)
							e.Target = this; // Tell the other gate, who is calling now
							e.NoxDialingType = true; // no kawoosh
							e.NoxActivateStargate( true ); // Dialed by a DHD
						}
					}
					else
					{
						Target = null;
						action = Sequence.DialFail( false, true );
						fail = true;
					}
					if ( !DEBUG ) // No debug, no instant open
					{
						action = Sequence.InstantOpen( null, 0.0, true, inbound, false, true, fail ) + action;
					}
				}
				else
				{
					action = Sequence.DialFail( false, true );
				}
				if ( inbound )
				{
					Outbound = false;
				}
				else
				{
					Outbound = true;
				}
			}
			action.Add( Act.Of( () => { DialledAddress = new(); }, 0 ) ); // Clear old address after dial
			RunActions( action );
		}
	}

	//################# On Button Chevron Press Feature @Madman07
	public void OnButtActivateStargate( bool inbound = false )
	{
		var e = Target; // Quick reference (keeps code shorter)
		var fail = false;
		// prepare power calculations, and check for energy
		CheckConnection(); // prepare power calculations
		NoxDialingType = false;
		if ( HasRD && !CheckEnergy() && !inbound || !inbound && IsValid( e ) && !e!.OnButtLock )
		{
			Outbound = true;
			var action = Sequence.New();
			var busy = false;
			if ( IsValid( e ) && CheckEnergy() && e!.IsStargate && ( e.IsOpen || e.Dialling == true || e.IsBlocked( false, false, true ) ) && !inbound || IsSelfDial() || IsBlocked( false, false, true ) )
			{
				busy = true;
			}
			action = Sequence.OnButtonDialFail( DialledAddress.Count - 1, true, busy );
			action = action + Sequence.DialFail( false, true );
			RunActions( action );
		}
		else
		{
			// proper dialing
			if ( !Dialling || OnButtLock )
			{
				var action = Sequence.New();
				if ( IsOpen )
				{
					DeactivateStargate();
				}
				else
				{
					if ( inbound || ( DialledAddress != null && ( DialledAddress.Count >= 8 && DialledAddress.Count <= 10 ) ) )
					{
						if ( IsValid( e ) && e!.IsStargate && ( !( e.IsOpen || e.Dialling == true ) || e.OnButtLock ) && ( inbound || !e.IsBlocked( false, false, true ) ) )
						{
							action = Sequence.OpenGate();
							//################# And open the other gate
							if ( !inbound )
							{
								StopActions();
								// When the other gate just was going to dial out, stop it now!
								if ( IsValid( e.Target ) )
								{
									e.Target!.StopActions();
									if ( e.Target != this )
									{
										// FIXME: CHECK IF THIS IS A BUG!
										//e.Target:Close();
										e.Target.EmergencyShutdown( true, false );
									}
								}
								//e:EmergencyShutdown(true,true); -- Interrupt manual dialing, but keep the address (second true means, to make the gate's chevron disabled immediately)

								e.Target = this; // Tell the other gate, who is calling now
								e.NoxDialingType = false;
								e.OnButtActivateStargate( true ); // Dialed by a DHD
								foreach ( var v in e.FindDHD() )
								{
									v.SetBusy( 2 );
								}
								foreach ( var v in FindDHD() ) // Lock DHD, so ppl wont shutdown gates so fast
								{
									v.SetBusy( 2 );
								}
							}
						}
						else
						{
							var busy = false;
							if ( IsValid( e ) && CheckEnergy() && e!.IsStargate && ( e.IsOpen || e.Dialling == true || e.IsBlocked( false, false, true ) ) && !inbound || IsSelfDial() )
							{
								busy = true;
							}
							action = Sequence.OnButtonDialFail( DialledAddress.Count - 1, true, busy );
							action = action + Sequence.DialFail( false, true );
							fail = true;
						}
						if ( !DEBUG && !fail ) // No debug, no instant open
						{
							var dly = 0.5 + GetDelayNN( Target! );
							if ( OnButtLock )
							{
								var act = action;
								action = Sequence.New();
								action.Add( Act.Of( () => FakeDelay(), dly ) );
								action = action + act;
							}
							else
							{
								action = Sequence.InstantOpen( null, dly, true, inbound ) + action;
							}
						}
					}
					else
					{
						action = Sequence.DialFail( false, true );
					}
					if ( inbound )
					{
						Outbound = false;
					}
					else
					{
						Outbound = true;
					}
				}
				action.Add( Act.Of( () => { DialledAddress = new(); }, 0 ) ); // Clear old address after dial
				RunActions( action );
			}
		}
	}

	public bool? OnButtLockStargate( StargateBase? oldtarget )
	{
		var e = Target!; // Quick reference (keeps code shorter)
		var action = e.Sequence.New();
		if ( IsValid( oldtarget ) && oldtarget != Target )
		{
			if ( IsValid( oldtarget!.Target ) && oldtarget.Target == this )
			{
				oldtarget.StopActions();
				// FIXME: CHECK IF THIS IS A BUG!
				//oldtarget:Close();
				oldtarget.EmergencyShutdown( true, false );
			}
		}
		if ( IsValid( e ) && e.IsStargate && !( e.IsOpen || e.Dialling == true || IsBlocked( false, false, true ) ) )
		{
			action = e.Sequence.InstantOpen( null, 0.2, true, true );
			//self:StopActions();
			// When the other gate just was going to dial out, stop it now!
			if ( IsValid( e.Target ) )
			{
				e.Target!.StopActions();
				if ( e.Target != this )
				{
					// FIXME: CHECK IF THIS IS A BUG!
					//e.Target:Close();
					e.Target.EmergencyShutdown( true, false );
				}
			}
			e.EmergencyShutdown( true, true ); // Interrupt manual dialing, but keep the address (second true means, to make the gate's chevron disabled immediately)
			e.OnButtLock = true;
			e.Target = this; // Tell the other gate, who is calling now
			e.NoxDialingType = false;
			//e:OnButtActivateStargate(true); -- Dialed by a DHD
			foreach ( var v in e.FindDHD() )
			{
				v.SetBusy( 2 );
			}
		}
		else
		{
			return false;
		}
		e.RunActions( action );
		return null;
	}

	//################# On Button Chevron Press Feature @Madman07
	public bool OnButtCheckStargate()
	{
		FindGate();
		var allow = hook.Call( "StarGate.Dial", this, Target, DialAddressString(), DialType );
		if ( allow is false ) return false;
		var e = Target; // Quick reference (keeps code shorter)
		// prepare power calculations, and check for energy
		CheckConnection(); // prepare power calculations
		if ( HasRD && !CheckEnergy( false, true ) && !Dialling )
		{
			return false;
		}
		else
		{
			// proper dialing
			if ( !Dialling )
			{
				if ( IsValid( e ) && e!.IsStargate )
				{
					return true;
				}
				else
				{
					return false;
				}
			}
		}
		return false;
	}

	/// <summary>table.concat(self.DialledAddress or {}):sub(1,9)</summary>
	string DialAddressString() => Sub( string.Concat( DialledAddress ?? new() ), 1, 9 );

	//##################################
	//#### We hit the iris! (Call gate:IsBlocked() before, or you will have no valid Iris!
	//##################################

	//################# Tells the iris, we hit it @aVoN
	public override void HitIris( Entity e, Vec3 pos, Vec3 dir )
	{
		if ( IsValid( Iris ) && Iris!.IsActivated )
		{
			Iris.HitIris( e, pos, dir );
		}
	}

	//##################################
	//#### Dialling
	//##################################

	//################# Sets the address of the gate which we want to dial @aVoN
	public void SetAddress( object? a_ )
	{
		if ( a_ is string a0 )
		{
			var a = KeepChars( a0, WireCharters ).ToUpper();
			if ( a.Length == 6 )
			{
				DialledAddress = new() { Sub( a, 1, 1 ), Sub( a, 2, 2 ), Sub( a, 3, 3 ), Sub( a, 4, 4 ), Sub( a, 5, 5 ), Sub( a, 6, 6 ), "#", "DIAL" };
			}
			else if ( a.Length == 7 && Sub( a, 7, 7 ) == "#" )
			{
				DialledAddress = new() { Sub( a, 1, 1 ), Sub( a, 2, 2 ), Sub( a, 3, 3 ), Sub( a, 4, 4 ), Sub( a, 5, 5 ), Sub( a, 6, 6 ), "#", "DIAL" };
			}
			else if ( a.Length == 7 && Sub( a, 7, 7 ) != "#" )
			{
				DialledAddress = new() { Sub( a, 1, 1 ), Sub( a, 2, 2 ), Sub( a, 3, 3 ), Sub( a, 4, 4 ), Sub( a, 5, 5 ), Sub( a, 6, 6 ), Sub( a, 7, 7 ), "#", "DIAL" };
			}
			else if ( a.Length == 8 && GetConVar( "stargate_group_system" ).GetBool() )
			{
				DialledAddress = new() { Sub( a, 1, 1 ), Sub( a, 2, 2 ), Sub( a, 3, 3 ), Sub( a, 4, 4 ), Sub( a, 5, 5 ), Sub( a, 6, 6 ), Sub( a, 7, 7 ), Sub( a, 8, 8 ), "DIAL" };
			}
			else if ( a.Length == 8 )
			{
				DialledAddress = new() { Sub( a, 1, 1 ), Sub( a, 2, 2 ), Sub( a, 3, 3 ), Sub( a, 4, 4 ), Sub( a, 5, 5 ), Sub( a, 6, 6 ), Sub( a, 7, 7 ), Sub( a, 8, 8 ), "#", "DIAL" };
			}
			else if ( a.Length == 9 )
			{
				DialledAddress = new() { Sub( a, 1, 1 ), Sub( a, 2, 2 ), Sub( a, 3, 3 ), Sub( a, 4, 4 ), Sub( a, 5, 5 ), Sub( a, 6, 6 ), Sub( a, 7, 7 ), Sub( a, 8, 8 ), Sub( a, 9, 9 ), "DIAL" };
			}
		}
		else if ( a_ is List<string> t && t.Count >= 8 && t.Count <= 10 )
		{
			DialledAddress = t;
		}
	}

	//################# Sets the dial type of the gate @aVoN
	public void SetDialMode( bool inbound, bool fast, bool nox = false )
	{
		DialType.Inbound = inbound;
		DialType.Fast = fast;
		DialType.Nox = nox;
	}

	//################# Finally starts dialling the gate @aVoN
	public void StartDialling()
	{
		FindGate();
		var allow = hook.Call( "StarGate.Dial", this, Target, DialAddressString(), DialType );
		if ( allow is false || GetConVar( "stargate_group_system" ).GetBool() && GetGateGroup() == "" && GetClass() != "stargate_supergate" ) return;
		ActivateStargate( DialType.Inbound, DialType.Fast );
	}

	public void NoxStartDialling()
	{
		FindGate();
		var allow = hook.Call( "StarGate.Dial", this, Target, DialAddressString(), DialType );
		if ( allow is false || GetConVar( "stargate_group_system" ).GetBool() && GetGateGroup() == "" ) return;
		NoxActivateStargate( DialType.Inbound );
	}

	public void OnButtStartDialling()
	{
		FindGate();
		var allow = hook.Call( "StarGate.Dial", this, Target, DialAddressString(), DialType );
		if ( allow is false || GetConVar( "stargate_group_system" ).GetBool() && GetGateGroup() == "" ) return;
		OnButtActivateStargate( DialType.Inbound );
	}
}
