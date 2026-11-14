using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/entities/stargate_base (init.lua, shared.lua, modules/lib.lua, modules/events.lua, modules/wire_lib.lua), Copyright (C) 2007 aVoN,
// 2011 Madman07, Llapp, Edited by AlexALX. 4512 lines of Lua.
//
// GAP (owner decision needed): stargate_base is NOT translated. The gates of the project are simulated natively (Cap/Stargate/StargateSim.cs,
// StargateHost.cs), not by this Lua. This file holds what the translated Universe gate (StargateUniverse) needs of its base class, and nothing
// else:
//   * translated 1:1 from the Lua: ENT.Sequence / ENT:RegisterSequenceTable / ENT.Sequence:New (events.lua), ENT:RunActions / StopActions /
//     PauseActions / SetStatus / SetShutdown / IsShutdown / CalcDelaySlow / CalcDelayFast / DialSlowTime / GetGateAddress / SetGateAddress /
//     GetGateGroup / SetGateGroup / GetLocale / SetLocale / SetChevrons / BlockWire / SetDialMode / DHDSetChevron / DHDSetChevronWire /
//     DHDSetAllBusy / DHDDisable / FakeDelay / DialFailSound / AbortDialling / EncodeChevron / Chevron7Lock / CheckWireSymbol /
//     FirstActivation / TriggerInputDefault ("Disable Autoclose", "Disable Menu") / DeriveOnSetColor and the part of ENT:Initialize
//     that sets the fields (init.lua) -- each one marked GAP where a callee it needs is not translated;
//   * members that are declared and do nothing ("GAP:" in the doc of each), because the Lua behind them (finding the other gate, opening the
//     event horizon, energy, the DHD entities, the gate list, the duplicator, Spark / temperatures) is not translated:
//     FindDHD, FindGate, ActivateStargate, DeactivateStargate, EmergencyShutdown, RemoveGateFromList, CartersRamps, CheckAddress, CheckGroup,
//     RefreshGateList, SetEntityModifier, LowPriorityThink, ConvarsThink, EventHorizon, resources (HaveEnergy / CheckEnergy beyond HasRD).
// So a StargateUniverse that is spawned standing alone runs its own code (lights, symbols, ring motor, Sequence tables) and a Sequence the
// caller builds by hand; nothing calls ENT.Sequence:Dial / Close on it from a dial, because the dial logic is the part of the base not
// translated.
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
/// <c>self</c>; here it is <see cref="Ent"/>.
/// </summary>
public class StargateSequence
{
	public readonly StargateBase Ent;
	public StargateSequence( StargateBase ent ) { Ent = ent; }

	/// <summary>function ENT.Sequence:New(t_in)</summary>
	public ActionList New( IEnumerable<Act>? t_in = null ) => t_in != null ? new ActionList( t_in ) : new ActionList();

	/// <summary>
	/// function ENT.Sequence:DialFail(instant_stop,play_sound) of stargate_base/modules/events.lua. GAP: only the first lines of the original
	/// are translated here (up to the DHD shutdown); the Universe gate overrides it (modules/dialling.lua), the other gates are not ported.
	/// </summary>
	public virtual ActionList DialFail( bool instant_stop = false, bool play_sound = false, bool fail = false )
	{
		var action = New();
		double delay = 1.5;
		if ( instant_stop ) delay = 0;
		action.Add( Act.Of<bool, bool, bool, bool, bool>( Ent.SetStatus, 0, false, true, false, false, false ) ); // We need to keep in "dialling" mode to get around with conflicts
		if ( Ent.Active || play_sound )
			action.Add( Act.Of( Ent.DialFailSound, 0 ) ); // Fail sound
		action.Add( Act.Of<bool>( Ent.SetShutdown, 0, true ) );
		action.Add( Act.Of<double, bool>( Ent.DHDDisable, delay, 1.5, true ) ); // Shutdown EVERY DHD
		return action;
	}
}

/// <summary>The stargate_base entity: see the GAP statement at the top of this file.</summary>
public abstract partial class StargateBase : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ---- shared.lua ----
	// ENT.IsStargate = true
	public bool IsStargate = true;
	public bool IsNewSlowDial;
	public bool IsUniverseGate;
	/// <summary>ENT.EventHorizonData = {OpeningDelay, OpenTime, Type, NNFix, Kawoosh}</summary>
	public EventHorizonData EventHorizonData = new();
	public double DialSlowDelay = 0.5;
	public double DialFastTime = 6.5;
	public bool StargateRingRotate;
	public bool HasRD;

	// ---- init.lua ----
	// ENT.CDSIgnore = true
	protected StargateBase() { CDSIgnore = true; }

	public Dictionary<string, string> Sounds = new();
	/// <summary>ENT.UnstableSound = Sound("stargate/orlin/gateflicker.wav")</summary>
	public string UnstableSound = Sound( "stargate/orlin/gateflicker.wav" );

	public double DHDRange, WormHoleJumpNDMG, EnergyTransInterval, MaxEnergyTransfer, ResTransInterval, MaxResTransfer, WormHoleJumpDMG, InboundDelay;
	public bool DialBlocked, DialBlockedWorld, EnergyTransfer, ResTransfer;
	public Dictionary<string, bool> ResTransferClasses = new();
	public bool GatePrivat, GateLocal, GateGalaxy, GateBlocked, Virus, Jumped, Jumping, NoxDialingType, NoxIrisReactivated, Shutingdown, Chev9Special;
	public string GateName = "", GateAddress = "", GateGroup = "";
	/// <summary>self.DialledAddress: the symbols (strings) of the address, "DIAL" at the end.</summary>
	public List<string> DialledAddress = new();
	public List<string> WireDialledAddress = new();
	public bool IsOpen, Dialling, Active, NewActive, Outbound;
	public bool WireManualDial, WireBlock, WireSpin;
	public string WireEncodeSymbol = "", WireLockSymbol = "";
	/// <summary>self.DialType: {Inbound, Fast, Nox}</summary>
	public DialTypeTable DialType = new();
	public int[] WireChevrons = new int[10];
	public double EnergyConsume = 10, LastDistance, LastEnergy;
	public bool ConnectionSGU, ConnectionGalaxy;
	public double[] chev_health = Enumerable.Repeat( 5000.0, 9 ).ToArray();
	public bool[] chev_destroyed = new bool[9];
	public bool ChevDestroyed, DisAutoClose, DisMenu;
	public string EventHorizonType = "", DefEventHorizonType = "";
	public string? EventHorizonKawoosh;
	/// <summary>self.WireCharters: the characters of the address of the symbol set in use (set by ChangeSystemType).</summary>
	public string WireCharters = "";
	public string RingSymbol = "";
	/// <summary>self.Target: the gate at the other end (GAP: nothing sets it, FindGate is not translated).</summary>
	public new StargateBase? Target;
	/// <summary>self.EventHorizon (GAP: the event horizon entity is not translated).</summary>
	public new IGateEventHorizon? EventHorizon;
	/// <summary>self.Actions: the number of timers the RunActions made.</summary>
	public int Actions;
	/// <summary>ENT.ScrAddress / ENT.ScrSymCnt (lib.lua)</summary>
	public string ScrAddress = "H5C?W#3E*";
	public int[] ScrSymCnt = { 3, 8 };
	/// <summary>self.OrigColor (ENT:DeriveOnSetColor)</summary>
	public WireColor OrigColor = new( 255, 255, 255, 255 );

	/// <summary>self.Sequence: this gate's own copy of the Sequence table (ENT:RegisterSequenceTable).</summary>
	public StargateSequence Sequence;

	/// <summary>GetConVar("stargate_group_system"):GetBool()</summary>
	protected static bool GroupSystem => GetConVar( "stargate_group_system" ).GetBool();

	/// <summary>ENT:Initialize of stargate_base. GAP: Spark, StarGate.UpdateGateTemperatures, the resource distribution (AddResource) and the pewpew list are not translated.</summary>
	public override void Initialize()
	{
		//################# Config
		DHDRange = StarGateCfg.Get( "dhd", "range", 1000.0 ); // Maximum range a DHD can be in before the gate says "Hey, you do not belong to me, get the fuck out"
		DialBlocked = StarGateCfg.Get( "stargate", "dial_blocked", false );
		DialBlockedWorld = StarGateCfg.Get( "stargate", "world_blocked", false );
		WormHoleJumpNDMG = StarGateCfg.Get( "stargate", "wormholejump", 3000.0 );
		EnergyTransInterval = StarGateCfg.Get( "stargate", "en_trans_interval", 0.1 );
		MaxEnergyTransfer = StarGateCfg.Get( "stargate", "max_energy_transfer", 80000.0 );
		EnergyTransfer = StarGateCfg.Get( "stargate", "energy_transfer", true );
		ResTransInterval = StarGateCfg.Get( "stargate", "res_trans_interval", 0.1 );
		MaxResTransfer = StarGateCfg.Get( "stargate", "max_res_transfer", 5000.0 );
		ResTransfer = StarGateCfg.Get( "stargate", "resource_transfer", true );

		ResTransferClasses = new();
		var classes = StarGateCfg.Get( "stargate", "res_classes", "" );
		if ( classes != "" )
			foreach ( var v in StarGateCfg.TrimExplode( classes, "," ) )
				ResTransferClasses[v.ToLowerInvariant()] = true;

		WormHoleJumpDMG = 0;
		SetNetworkedInt( "DHDRange", (int)DHDRange );
		//################# General defines and inits
		RegisterSequenceTable(); // Register a "Copy" of the self.Sequence table, so out sequence won't be mixed between Atlantis/SG1 gates
		// self.GatePrivat = self.GatePrivat or false; (GateLocal, GateGalaxy, GateName, GateAddress, GateGroup, GateBlocked likewise: the fields keep their value)
		DialledAddress = new(); // Still used for compatibility reasons
		IsOpen = false; // Still used for compatibility reasons
		Dialling = false; // Still used for compatibility reasons
		Virus = false;
		WireDialledAddress = new();
		WireManualDial = false;
		WireBlock = false;
		WireEncodeSymbol = "";
		WireLockSymbol = "";
		InboundDelay = 29.5;
		DialType = new();
		Jumped = false; // FixJumping issues
		Jumping = false; // don't allow close while jumping
		NoxDialingType = false;
		NoxIrisReactivated = false;
		Shutingdown = false;
		SetUseType( SIMPLE_USE );
		//################# Wire!
		ChangeSystemType( GroupSystem );
		WireChevrons = new int[10];
		SetChevrons( 0, 0 );
		//################# Fix for Duplicator, or the ring and chevron will look strange when loading a saved gate
		var ang = GetAngles();
		if ( ang != new Ang( 0, 0, 0 ) )
		{
			SetAngles( new Ang( 0, 0, 0 ) );
			var e = this;
			timer.Simple( 0, () =>
			{
				if ( IsValid( e ) ) e.SetAngles( ang );
			} );
		}
		//################# Set physic and entity properties
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.SetMass( 32000 ); // A stargate weights 32 tons!
		}

		// Energy support
		// if (self.HasRD) then self:AddResource("energy",1); self:SetNetworkedBool("HAS_RD",true); end   (GAP: no resource distribution in S&box, HasRD is false)
		EnergyConsume = 10;
		ConnectionSGU = false;
		ConnectionGalaxy = false;
		LastDistance = 0;
		LastEnergy = 0;

		// for jumper, probably temporarily, fast-code: self.SetWire is wrapped so a "Dialing Address" of an outbound gate is networked too
		SetWireHook = ( k, v ) =>
		{
			if ( k == "Dialing Address" && Outbound ) SetNetworkedString( "DialledAddress", v?.ToString() ?? "" );
		};

		EventHorizonType = EventHorizonData.Type;
		DefEventHorizonType = EventHorizonType;
		EventHorizonKawoosh = EventHorizonData.Kawoosh;
		SetNWString( "EventHorizonType", EventHorizonType );

		// I dont like it, but llapp is using think for rotation stuff, so had to do Low Proity think
		timer.Create( "LowPriorityThink" + EntIndex(), 0.5, 0, () => { if ( IsValid( this ) ) LowPriorityThink(); } );

		chev_health = Enumerable.Repeat( 5000.0, 9 ).ToArray();
		chev_destroyed = new bool[9];
		ChevDestroyed = false;

		if ( GetClass() != "stargate_supergate" )
		{
			Spark();
			UpdateGateTemperatures();
		}

		SetNetworkedBool( "SG_GROUP_SYSTEM", GroupSystem );
		timer.Create( "ConvarsThink" + EntIndex(), 5.0, 0, () => { if ( IsValid( this ) ) ConvarsThink(); } );
		ConvarsThink();
		DisAutoClose = false;
		DisMenu = false;
	}

	/// <summary>Hook of the wrapped self.SetWire of ENT:Initialize.</summary>
	Action<string, object?>? SetWireHook;
	/// <summary>self:SetWire(k, v): the wrapper ENT:Initialize puts around it, then the SetWire of the entity.</summary>
	public new void SetWire( string k, object? v )
	{
		if ( v is int iv ) v = (double)iv; // a Lua number
		SetWireHook?.Invoke( k, v );
		base.SetWire( k, v );
	}

	/// <summary>GAP: ENT:LowPriorityThink (init.lua) needs HaveEnergy / Disconnect / the resource distribution; with HasRD false only the two resets run.</summary>
	public virtual void LowPriorityThink()
	{
		// have energy check for energy and eat it at same time, shorter code
		if ( Outbound )
		{
			// if(self.HasRD and self.IsOpen and IsValid(self.EventHorizon) and self.EventHorizon:IsOpen()) then if not self:HaveEnergy() then self:Disconnect() end end   (HasRD is false)
		}
		if ( !IsOpen && Jumped ) Jumped = false;
		if ( !IsOpen && WormHoleJumpDMG > 0 ) WormHoleJumpDMG = 0;
	}

	/// <summary>GAP: ENT:ConvarsThink (init.lua) sends the server convars of the gate system to the client; nothing reads them here.</summary>
	public virtual void ConvarsThink( bool send = false ) { }

	/// <summary>GAP: StarGate.UpdateGateTemperatures(self) (lua/stargate/server) is not translated.</summary>
	public virtual void UpdateGateTemperatures() { }

	/// <summary>GAP: ENT:Spark (the damage effect of the gate) is not translated.</summary>
	public virtual void Spark() { }

	/// <summary>function ENT:DeriveOnSetColor(color)</summary>
	public override void DeriveOnSetColor( WireColor color )
	{
		OrigColor = color;
	}

	/// <summary>
	/// function ENT:ChangeSystemType(groupsystem,reload) of the base. The Universe gate overrides it. GAP: the base's own version
	/// (GateWireInputs / GateWireOutputs, the address rules) is not translated; the gates that do not override it are not ported.
	/// </summary>
	public virtual void ChangeSystemType( bool groupsystem, bool reload = false ) { }

	/// <summary>GAP: ENT:GateWireInputs / GateWireOutputs of the gates are in the classes; the base has no own.</summary>
	public virtual void GateWireInputs( bool groupsystem ) { }
	public virtual void GateWireOutputs( bool groupsystem ) { }

	// ====================================================  modules/events.lua  ====================================================

	/// <summary>function ENT:RegisterSequenceTable(): this gate's own copy of the Sequence table.</summary>
	public virtual void RegisterSequenceTable()
	{
		Sequence = NewSequenceTable();
	}

	/// <summary>The class of the Sequence table of this gate (ENT.Sequence of the Lua class).</summary>
	protected virtual StargateSequence NewSequenceTable() => new StargateSequence( this );

	/// <summary>function ENT:SetDialMode(inbound,fast,nox)</summary>
	public void SetDialMode( bool inbound, bool fast, bool nox = false )
	{
		DialType.Inbound = inbound;
		DialType.Fast = fast;
		DialType.Nox = nox;
	}

	/// <summary>GAP: ENT:DeactivateStargate (events.lua) closes an open gate and its target; not translated.</summary>
	public virtual void DeactivateStargate( bool ignore = false ) { }
	/// <summary>GAP: ENT:EmergencyShutdown (events.lua) shuts a dialling gate down; not translated.</summary>
	public virtual void EmergencyShutdown( bool dont_clear_address = false, bool instant_stop = false ) { }
	/// <summary>GAP: ENT:ActivateStargate (events.lua) is the dial; not translated.</summary>
	public virtual void ActivateStargate( bool inbound = false, bool fast = false ) { }
	/// <summary>GAP: ENT:FindGate (lib.lua) looks the target up from DialledAddress; not translated.</summary>
	public virtual void FindGate() { }

	// ====================================================  modules/lib.lua  ====================================================

	// Some necessary dummies which are getting always called
	public virtual void ActivateRing( bool b = false ) { }
	public virtual void ActivateChevron( int chev = 0, bool b = false ) { }

	//##################################
	//#### Sequence Handling & Behaviour
	//##################################

	//#################  It's a helper function for the RunActions @aVoN
	static void StartSequence( Act data ) // Helper-Function
	{
		if ( data.f != null )
			data.f();
		else if ( data.Package != null ) // It's a package. Parse it at one piece - No timers :)
		{
			foreach ( var v in data.Package )
				if ( v.f != null ) // The d key is our delay! and if v.f does not exists, this might be a pause
					v.f();
		}
	}

	//#################  Parse the actions and allocate them to a timer @aVoN
	public void RunActions( IEnumerable<Act> action )
	{
		var s = "StarGate_" + EntIndex() + "_"; // The uniqueID of the timers
		double delay = 0; // Timer delay
		var temp = new List<Act>(); // Here we store out new timers too.
		//######### Prepare timers (make packages - Actions with no delay between each other)
		Act? package = null;
		foreach ( var v in action )
		{
			if ( v.f != null || v.pause ) // Just valid stuff please!
			{
				// v.d = tonumber(v.d) or 0; -- Prevents a bug (d is a number here)
				//#### No delay - Add it to a package
				if ( v.d == 0 && !v.pause )
				{
					package ??= new Act { Package = new List<Act>() };
					package.Package!.Add( v );
				}
				else if ( package != null )
				{
					//#### We have a delay and a package exists. At this point, some sequences failed, because they sometimes mixed up the timers.
					// Lets say, this package has a delay of 0 seconds so there is no delay between the package and the next timer. So you have two timers which are "ran at the same time"
					// Sadly the last added timer runs (in most cases) before the previous added so the sequence is mixed up and the script fails randomly. So we add the
					// Next sequence to our package, so the package has first 0-delay actions and then a delayed. Now the package is delayed and ran in only one timer which can't mixup!
					package.d = v.d; // Let the package derive the delay from our "next" sequence
					package.Package!.Add( v );
					temp.Add( package );
					package = null;
				}
				else
					temp.Add( v );
			}
		}
		if ( package != null ) temp.Add( package ); // A package which was all at a delay of 0 seconds ended in that action. Let's dont forget it!
		//######### Register timers
		foreach ( var v in temp )
		{
			if ( !v.pause )
			{
				Actions = Actions + 1; // Tell our gate, how much timers we have
				var vv = v;
				timer.Create( s + Actions, delay, 1, () => StartSequence( vv ) );
			}
			delay = delay + v.d; // Prevents a bug
		}
	}

	//################# Stops any running actions (by e.g. a system fault)
	public void StopActions()
	{
		var s = "StarGate_" + EntIndex() + "_"; // The uniqueID of the timers
		for ( var k = 1; k <= Actions; k++ )
			timer.Remove( s + k );
		Actions = 0; // Reset
	}

	//################# Pause any running actions (by e.g. slow dial) by AlexALX
	public void PauseActions( bool unpause = false, bool target = false )
	{
		var s = "StarGate_" + EntIndex() + "_"; // The uniqueID of the timers
		if ( unpause || !target )
		{
			for ( var k = 1; k <= Actions; k++ )
			{
				if ( unpause )
					timer.UnPause( s + k );
				else
					timer.Pause( s + k );
			}
		}
		else
		{
			timer.Simple( 0.5, () =>
			{
				if ( IsValid( this ) && IsValid( Target ) && IsValid( Target!.Target ) && Target.Target == this )
				{
					for ( var k = 1; k <= Actions; k++ )
						timer.Pause( s + k );
				}
			} );
		}
	}

	//#################  Sets the available or not available status for the stargate @aVoN
	public void SetStatus( bool b, bool u, bool do_not_set_wire_active = false, bool newactive = false, bool fast = false )
		=> SetStatus( b, u ? 1 : 0, do_not_set_wire_active, newactive, fast ? 1 : 0 );

	/// <summary>ENT:SetStatus(b,u,do_not_set_wire_active,newactive,fast): u may be the number 1 of the slow dial ("it's dailling slowly and can be dialled in"), fast the dialling mode written to the wire.</summary>
	public void SetStatus( bool b, double u, bool do_not_set_wire_active, bool newactive, double fast )
	{
		IsOpen = b;
		Dialling = u != 0;
		if ( IsValid( this ) )
		{
			var active = !do_not_set_wire_active && ( u != 0 || b ); // If "do_not_set_wire_active" is set, (e.g. on slow dial in), the gate won't become "Active" in wire as long as this changes!
			Active = active;
			if ( newactive && !do_not_set_wire_active )
			{
				NewActive = true;
				SetWire( "Active", 1.0 );
			}
			else
			{
				NewActive = active;
				SetWire( "Active", active );
			}
			SetWire( "Open", b );
			SetWire( "Inbound", active && !Outbound );
			if ( active || newactive )
			{
				if ( !Outbound || DialType.Fast || NoxDialingType )
				{
					if ( NoxDialingType )
						SetWire( "Dialing Mode", 2.0 );
					else
					{
						if ( WireManualDial )
							SetWire( "Dialing Mode", 0.0 );
						else
							SetWire( "Dialing Mode", 1.0 );
					}
				}
				else
					SetWire( "Dialing Mode", fast );
			}
			else
				SetWire( "Dialing Mode", -1.0 );
		}
	}

	/// <summary>
	/// ENT:CheckEnergy(dhd, no_consume). GAP: without the resource distribution (HasRD is false in S&amp;box) the gate always has energy, which is the
	/// first line of the original; the energy rules below it are not translated.
	/// </summary>
	public bool CheckEnergy( bool dhd = false, bool no_consume = false )
	{
		if ( !HasRD ) return true; // without RD always have energy
		return true;
	}

	//################# Light every DHD near us up @aVoN
	// Chevron,Delay,NoShutdon (Noshutdown is used, when every DHD near the gate will get "light up" again, when the stagate openes)
	public void DHDSetChevron( int ch, double? delay_ = null, bool ns = false )
	{
		var delay = delay_ ?? 0.4;
		if ( DialledAddress == null || DialledAddress.Count < 8 || DialledAddress.Count > 10 )
		{
			DialledAddress = new() { "", "", "", "", "", "", "", "DIAL" };
			if ( IsValid( Target ) )
			{
				if ( Target!.DialledAddress.Count == 9 )
					DialledAddress = new() { "", "", "", "", "", "", "", "", "DIAL" };
				else if ( Target.DialledAddress.Count == 10 )
					DialledAddress = new() { "", "", "", "", "", "", "", "", "", "DIAL" };
			}
		}
		var k = 0;
		foreach ( var v in FindDHD() )
		{
			k++;
			if ( v.IsValid() && v.Target != this )
			{
				if ( ch == 1 && !ns )
					v.Shutdown( 0 );
				var btn = ch >= 1 && ch <= DialledAddress.Count ? DialledAddress[ch - 1] : null;
				var dialledAddress = DialledAddress;
				var vv = v;
				timer.Create( "dhd_chevron" + k + ch + EntIndex(), delay, 1, () =>
				{
					if ( vv.IsValid() )
					{
						vv.AddChevron( btn, true, true );
						vv.SetBusy( 10 );
						if ( ch == dialledAddress.Count )
							vv.SetBusy( 0.8 ); // Unset busy
					}
				} );
			}
		}
	}

	//################# Disables near DHDs @aVoN
	public void DHDSetAllBusy()
	{
		// Set all DHD's busy during the opening sequence - necessary to avoid some evil bugs
		foreach ( var v in FindDHD() )
			v.SetBusy( 4 );
	}

	//################# Disables near DHDs @aVoN
	public void DHDDisable( double d, bool shutdown_all = false )
	{
		foreach ( var v in FindDHD() )
		{
			if ( v.IsValid() )
			{
				if ( shutdown_all || v.Target != this )
				{
					v.Shutdown( d );
					v.SetBusy( 0.8 ); // Unset busy
				}
			}
		}
	}

	/// <summary>GAP: ENT:FindDHD (lib.lua) finds the dhd_* entities in range; the DHDs of the project are devices of the simulation, none is a scripted DhdBase.</summary>
	public virtual List<IGateDhd> FindDHD() => new();

	public double CalcDelaySlow( StargateBase target, bool inbound = false )
	{
		var t_dly = target.DialSlowDelay;
		var teh_dly = target.EventHorizonData.OpeningDelay;
		var dly = DialSlowDelay;
		var eh_dly = EventHorizonData.OpeningDelay;
		if ( inbound )
		{
			if ( dly < t_dly ) dly = t_dly;
			if ( eh_dly < teh_dly ) dly = dly + ( teh_dly - eh_dly );
			dly = dly - 0.2;
		}
		else
		{
			if ( t_dly > dly ) dly = t_dly;
			if ( teh_dly > eh_dly ) dly = dly + ( teh_dly - eh_dly );
			//dly = dly - 0.1
		}
		return dly;
	}

	public double CalcDelayFast( StargateBase target, bool inbound = false )
	{
		var t_dly = target.DialFastTime;
		var teh_dly = target.EventHorizonData.OpeningDelay;
		var dly = DialFastTime;
		var eh_dly = EventHorizonData.OpeningDelay;
		if ( inbound )
		{
			if ( dly < t_dly ) dly = t_dly;
			if ( eh_dly < teh_dly ) dly = dly + ( teh_dly - eh_dly );
		}
		else
		{
			if ( t_dly > dly ) dly = t_dly;
			if ( teh_dly > eh_dly ) dly = dly + ( teh_dly - eh_dly );
		}
		if ( dly > DialFastTime ) dly = dly - DialFastTime;
		else dly = 0;
		return dly;
	}

	public virtual double DialSlowTime( int chevs, StargateBase? caller ) => 0;

	/// <summary>GAP: ENT:CheckAddress / CheckGroup (lib.lua) look the address up in the gate list; not translated, every address passes.</summary>
	public virtual bool CheckAddress( string address, string group ) => true;
	public virtual bool CheckGroup( string group, string address ) => true;
	/// <summary>GAP: ENT:RefreshGateList (lib.lua) updates the gate list of the dial menu; not translated.</summary>
	public virtual void RefreshGateList( string key, object? value, string? type = null ) { }
	/// <summary>GAP: ENT:SetEntityModifier (lib.lua) stores the value for the duplicator (duplicator.StoreEntityModifier); not translated.</summary>
	public virtual void SetEntityModifier( string k, object? v ) { }
	/// <summary>GAP: ENT:RemoveGateFromList (lib.lua); not translated.</summary>
	public virtual void RemoveGateFromList() { }

	//################# Retrieves the address of this Stargate @aVoN
	public string GetGateAddress() => GateAddress ?? "";

	//################# Sets the address @aVoN
	public void SetGateAddress( object? s_ )
	{
		if ( GetClass() == "stargate_orlin" ) return;
		var s = Regex.Replace( s_?.ToString() ?? "", "[^" + WireCharters.Replace( "#", "" ) + "]", "" );
		if ( s.Length == 6 || s == "" )
		{
			if ( !CheckAddress( s, GateGroup ) ) return;
			var address = s.ToUpperInvariant();
			address = hook.Call( "StarGate.SetGateAddress", this, GateAddress ?? "", address ) as string ?? address;
			if ( !( address != null && ( address.Length == 6 || address == "" ) ) ) return;
			GateAddress = address;
			SetEntityModifier( "Address", address ); // Entity Modifiers for Duplicator
			SetNetworkedString( "Address", address );
			RefreshGateList( "address", GateAddress );
		}
	}

	//################# Get the group of this gate by AlexALX
	public string GetGateGroup()
	{
		if ( !GroupSystem ) return "";
		return GateGroup ?? "";
	}

	//################# Sets the point of origin by AlexALX
	public void SetGateGroup( object? s_ )
	{
		if ( GetClass() == "stargate_supergate" ) return;
		string s;
		if ( GetClass() == "stargate_universe" )
		{
			s = Regex.Replace( s_?.ToString() ?? "", "[^" + WireCharters + "]", "" );
			if ( s != "" && s.Length == 3 && ( s[0] == '#' || s[1] == '#' ) ) return;
		}
		else
			s = Regex.Replace( s_?.ToString() ?? "", "[^" + WireCharters.Replace( "#", "" ) + "]", "" );
		if ( s.Length == 1 ) s = s + "@";
		if ( s.Length == 2 && GetClass() != "stargate_universe" || s.Length == 3 && GetClass() == "stargate_universe" )
		{
			var group = s.ToUpperInvariant();
			if ( !CheckGroup( s, GateAddress ) ) return;
			group = hook.Call( "StarGate.SetGateGroup", this, GateGroup ?? "", group ) as string ?? group;
			if ( !( group != null && ( group.Length == 2 || group.Length == 3 ) ) ) return;
			GateGroup = group;
			SetEntityModifier( "Group", group ); // Entity Modifiers for Duplicator
			SetNWString( "Group", group );
			RefreshGateList( "group", GateGroup );
		}
	}

	//################# Is this gate local? by AlexALX
	public bool GetLocale()
	{
		if ( !GroupSystem ) return false;
		return GateLocal;
	}

	//################# Set local by AlexALX
	public void SetLocale( bool b )
	{
		if ( GetClass() == "stargate_supergate" || GetClass() == "stargate_orlin" ) return;
		if ( !GroupSystem )
		{
			GateLocal = false;
			SetEntityModifier( "Locale", false ); // Entity Modifiers for Duplicator
			SetNWBool( "Locale", false );
			RefreshGateList( "locale", GateLocal, "bool" );
			return;
		}
		var over = hook.Call( "StarGate.SetLocal", this, GateLocal, b );
		if ( over is bool ob ) b = ob;
		GateLocal = b;
		SetEntityModifier( "Locale", b ); // Entity Modifiers for Duplicator
		SetNWBool( "Locale", b );
		RefreshGateList( "locale", GateLocal, "bool" );
	}

	/// <summary>GAP: ENT:CartersRamps(t) (init.lua) snaps the gate onto the ramp it was spawned on (StarGate.RampOffset); not translated.</summary>
	public virtual void CartersRamps( TraceRes t ) { }

	//################# Aborts Dialling a gate @aVoN
	public void AbortDialling()
	{
		if ( Shutingdown || Jumping ) return;
		// Do not allow closing, if the eventhorizon is currently establishing (Or you will have massive bugs)
		if ( EventHorizon != null && EventHorizon.IsValid() )
		{
			if ( !EventHorizon.IsOpen() ) return;
		}
		if ( IsValid( Target ) && Target!.EventHorizon != null && Target.EventHorizon.IsValid() )
		{
			if ( !Target.EventHorizon.IsOpen() ) return;
		}
		if ( IsOpen )
			DeactivateStargate( true );
		else if ( Dialling && Outbound )
		{
			if ( IsValid( Target ) )
				Target!.EmergencyShutdown();
			EmergencyShutdown();
		}
		else if ( NewActive && !Dialling )
		{
			if ( IsValid( Target ) && Target!.OnButtLock )
			{
				var action = Target.Sequence.New();
				action = action + Target.Sequence.DialFail( false, true );
				Target.RunActions( action );
				Target.OnButtLock = false;
			}
			var action2 = Sequence.New();
			action2 = action2 + Sequence.DialFail( false, true );
			RunActions( action2 );
		}
	}
	public bool OnButtLock;

	//################# Set shutdown status by AlexALX
	public void SetShutdown( bool b )
	{
		Shutingdown = b;
	}

	//################# Get shutdown status by AlexALX
	public bool IsShutdown() => Shutingdown;

	public void DialFailSound()
	{
		if ( !IsValid( this ) || Sounds == null ) return;
		if ( Sounds.TryGetValue( "Fail_NC", out var nc ) && GetWire( "Chevron", 0, true ) == 0 )
			EmitSound( nc, 90, math.random( 90, 92 ) );
		else
			EmitSound( Sounds["Fail"], 90, math.random( 95, 105 ) );
	}

	/// <summary>ENT:SetChevrons(chev,set,chevs) of lib.lua.</summary>
	public void SetChevrons( int chev, int set, bool chevs = false )
	{
		if ( WireChevrons == null ) return;
		if ( Chev9Special && !chevs )
			chev = Chev9Spec( chev );
		if ( chev > 0 )
		{
			if ( chevs )
			{
				for ( var i = 1; i <= chev; i++ )
					WireChevrons[i] = set;
			}
			else
				WireChevrons[chev] = set;
		}
		else
		{
			for ( var i = 1; i <= 9; i++ )
				WireChevrons[i] = set;
		}
		var ch = WireChevrons;
		SetWire( "Chevrons", $"{ch[1]}{ch[2]}{ch[3]}{ch[4]}{ch[5]}{ch[6]}{ch[7]}{ch[8]}{ch[9]}" );
	}

	public int Chev9Spec( int chev )
	{
		if ( !Outbound && DialledAddress.Count != 10 ) return chev;
		if ( chev == 4 ) chev = 8;
		else if ( chev == 5 ) chev = 9;
		else if ( chev == 6 ) chev = 4;
		else if ( chev == 8 ) chev = 5;
		else if ( chev == 9 ) chev = 6;
		return chev;
	}

	/// <summary>ENT:GetWire(name, default, out) of StarGate.LifeSupportAndWire: the value of an output (out) or input of this gate.</summary>
	public double GetWire( string name, double def, bool output )
	{
		var v = GetWire( name );
		if ( output && v != null ) return v is bool b ? ( b ? 1 : 0 ) : Convert.ToDouble( v );
		return def;
	}

	// ====================================================  modules/wire_lib.lua  ====================================================

	//################# Block wire inputs function by AlexALX
	public void BlockWire( bool block )
	{
		WireBlock = block;
	}

	//################# Check right symbols for groupsystem/galaxysystem by AlexALX
	public bool CheckWireSymbol( string symbol )
	{
		var groupsystem = GroupSystem;
		var secret = false;
		if ( ScrSymCnt != null && symbol == "*" && WireDialledAddress.Count == ScrSymCnt[1] && string.Concat( WireDialledAddress ) == ScrAddress[..ScrSymCnt[1]]
			|| ScrSymCnt != null && symbol == "?" && WireDialledAddress.Count == ScrSymCnt[0] && string.Concat( WireDialledAddress ) == ScrAddress[..ScrSymCnt[0]] && GetNetworkedInt( "Point_of_Origin" ) == 1 ) secret = true;
		if ( groupsystem )
		{
			if ( ( symbol == "*" || symbol == "?" ) && !secret || symbol == "!" ) return false;
		}
		else
		{
			if ( ( symbol == "*" || symbol == "?" ) && !secret || symbol == "0" ) return false;
		}
		return true;
	}

	//################# First activation function by AlexALX
	public void FirstActivation()
	{
		WireManualDial = true;
		Outbound = true;
		var action = Sequence.New();
		action = SeqFirstActivation();
		RunActions( action );
	}

	/// <summary>ENT.Sequence:SeqFirstActivation(): the Sequence table of the gate class (modules/wire_dial.lua of the Universe gate).</summary>
	protected virtual ActionList SeqFirstActivation() => Sequence.New();
	protected virtual ActionList SeqEncodeChevron( int dialchev, List<string> address ) => Sequence.New();
	protected virtual ActionList SeqChevron7Lock( int dialchev, List<string> address, bool fail = false, bool busy = false ) => Sequence.New();
	protected virtual ActionList OnButtonDialFail( int chev, bool only_chev_wire = false ) => Sequence.New();

	//################# Encode chevron function by AlexALX
	public void EncodeChevron()
	{
		var n = WireDialledAddress.Count;
		var allowed_symbols = 8;
		Outbound = true;
		if ( n >= allowed_symbols || RingSymbol == "" || RingSymbol != "" && ( WireDialledAddress.Contains( RingSymbol ) || !CheckWireSymbol( RingSymbol ) ) )
		{
			var action = Sequence.New();
			action = OnButtonDialFail( n, true );
			action = action + Sequence.DialFail( false, true, true );
			RunActions( action );
		}
		else
		{
			var action = Sequence.New();
			if ( n == 0 && !WireManualDial )
			{
				FirstActivation();
				WireManualDial = true;
			}
			else if ( n > 0 )
				WireManualDial = true;
			WireDialledAddress.Add( RingSymbol );
			action = action + SeqEncodeChevron( n + 1, WireDialledAddress );
			RunActions( action );
		}
	}

	//################# Chevron 7 lock function by AlexALX
	// GAP: the original goes on after the failing branch (the lock itself, and the open of the gate); only the failing branch is part of
	// the lines read for this port, the rest of ENT:Chevron7Lock continues in wire_lib.lua below line 75.
	public void Chevron7Lock()
	{
		var n = WireDialledAddress.Count;
		var candialg = GetConVar( "stargate_candial_groups_wire" ).GetInt();
		var allowed_symbols = 9;
		if ( candialg == 0 || GetLocale() == true )
			allowed_symbols = 7;
		Outbound = true;
		if ( n < 6 || n >= allowed_symbols || RingSymbol == "" || RingSymbol != "" && ( WireDialledAddress.Contains( RingSymbol ) || !CheckWireSymbol( RingSymbol ) ) )
		{
			var action = Sequence.New();
			if ( n >= allowed_symbols )
				action = SeqChevron7Lock( WireDialledAddress.Count + 1, WireDialledAddress, true ) + Sequence.DialFail( false, true, true );
			else
			{
				action = OnButtonDialFail( n, true );
				action = action + Sequence.DialFail( false, true );
			}
			RunActions( action );
		}
		else
			Chevron7LockRest( n );
	}

	/// <summary>GAP: the part of ENT:Chevron7Lock of wire_lib.lua after the failing branch (the lock sequence and the dial start) is not translated.</summary>
	protected virtual void Chevron7LockRest( int n ) { }

	//################# Light every DHD near us up @aVoN, AlexALX
	// Chevron,Delay,NoShutdon (Noshutdown is used, when every DHD near the gate will get "light up" again, when the stagate openes)
	public bool DHDSetChevronWire( int ch, double? delay_ = null, bool ns = false )
	{
		var delay = delay_ ?? 0.4;
		if ( WireDialledAddress == null ) return false;
		var k = 0;
		foreach ( var v in FindDHD() )
		{
			k++;
			if ( v.IsValid() && v.Target != this )
			{
				if ( ch == 1 && !ns )
					v.Shutdown( 0 );
				var btn = ch >= 1 && ch <= WireDialledAddress.Count ? WireDialledAddress[ch - 1] : null;
				var vv = v;
				timer.Create( "dhd_chevron" + k + ch + EntIndex(), delay, 1, () =>
				{
					if ( vv.IsValid() )
					{
						vv.AddChevron( btn, true, true );
						vv.SetBusy( 10 );
					}
				} );
			}
		}
		return true;
	}

	// ====================================================  init.lua (wire input)  ====================================================

	public virtual void TriggerInput( string k, object? v, bool mobile, Entity? mdhd, bool ignore = false )
	{
		TriggerInputDefault( k, v, mobile, mdhd );
	}

	public override void TriggerInput( string k, object? v ) => TriggerInput( k, v, false, null );

	//################# Wire input @aVoN
	/// <summary>ENT:TriggerInputDefault(k,v,mobile,mdhd). GAP: only "Disable Autoclose" and "Disable Menu" are translated; the other inputs of the base (Dial Address, Dial String, Close ...) are the dial logic of the base.</summary>
	public void TriggerInputDefault( string k, object? v, bool mobile, Entity? mdhd )
	{
		if ( k == "Disable Autoclose" )
		{
			DisAutoClose = util.tobool( v );
			SetNWBool( "DisAutoClose", util.tobool( v ) );
		}
		else if ( k == "Disable Menu" )
		{
			DisMenu = util.tobool( v );
			SetNWBool( "DisMenu", util.tobool( v ) );
		}
	}

	/// <summary>function ENT:FakeDelay() return true end;</summary>
	public bool FakeDelay() => true;
}

/// <summary>self.DialType of the gate.</summary>
public sealed class DialTypeTable
{
	public bool Inbound, Fast, Nox;
}

/// <summary>ENT.EventHorizonData of the gate classes.</summary>
public sealed class EventHorizonData
{
	public double OpeningDelay, OpenTime, NNFix;
	public string Type = "";
	public string? Kawoosh;
}

/// <summary>GAP: the event horizon of a gate (self.EventHorizon) is not a scripted entity yet; what the gate asks of it.</summary>
public interface IGateEventHorizon
{
	bool IsValid();
	void Shutdown( bool ignore );
	bool IsOpen();
}

/// <summary>GAP: a DHD near the gate (what ENT:FindDHD answers); not translated, see <see cref="StargateBase.FindDHD"/>.</summary>
public interface IGateDhd
{
	bool IsValid();
	StargateBase? Target { get; }
	void Shutdown( double d );
	void AddChevron( string? btn, bool a, bool b );
	void SetBusy( double d );
}
