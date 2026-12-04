using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>What a Carter Addon Pack entity is, derived from its ENT.Base chain and name.</summary>
public enum CapKind { Prop, Gate, Dhd, Rings, RingPanel, AtlTransporter, Iris, Shield, Energy, Turret, Vehicle, Projectile, Door, Ramp, Bomb, Jammer }

/// <summary>The static description of a CAP entity class: print name, model, base class, the wire ports its Initialize creates.</summary>
public sealed record CapSpec( string PrintName, CapKind Kind, string Base, string Model, string[] Inputs, string[] Outputs );

/// <summary>
/// A Carter Addon Pack entity as the wire world sees it. The state machines are the ones every CAP device shares:
/// active / open / inbound, dialling a stargate, the iris, rings, the Atlantis transporter, the use toggle with "Disable Use",
/// and the wire inputs and outputs by name. The per class data (print name, model, ports) lives in <see cref="CapSpec"/>.
/// </summary>
public abstract class CapEntityDevice : WireDevice, ICapDevice
{
	protected abstract CapSpec Spec { get; }
	public CapKind Kind => Spec.Kind;
	public string Model => Spec.Model;
	public override string PrintName => Spec.PrintName;
	public override string WireDebugName => Spec.PrintName;

	protected CapEntityDevice( WireWorld w ) : base( w )
	{
		var s = Spec;
		if ( s.Inputs.Length > 0 ) WireLib.CreateInputs( this, s.Inputs );
		if ( s.Outputs.Length > 0 ) WireLib.CreateOutputs( this, s.Outputs );
		if ( Wire.Cap.Stargate.GateHost.Handles( this ) ) Wire.Cap.Stargate.GateHost.For( w ).Track( this );
		if ( Wire.Cap.Weapons.SwepHost.Handles( this ) ) Wire.Cap.Weapons.SwepHost.For( w ).Track( this );
		if ( s.Kind is CapKind.Rings or CapKind.RingPanel ) Wire.Cap.Rings.RingsHost.For( w ).Track( this );
		if ( Wire.Cap.Transport.TransportHost.Handles( this ) ) Wire.Cap.Transport.TransportHost.For( w ).Track( this );
		if ( Wire.Cap.Shield.ShieldHost.Handles( this ) ) Wire.Cap.Shield.ShieldHost.For( w ).Track( this );
		if ( Wire.Cap.Weapons.WeaponHost.Handles( this ) ) Wire.Cap.Weapons.WeaponHost.For( w ).Track( this );
		if ( Wire.Cap.Weapons.DroneHost.Handles( this ) ) Wire.Cap.Weapons.DroneHost.For( w ).Track( this );
		if ( Wire.Cap.Weapons.RailgunHost.Handles( this ) ) Wire.Cap.Weapons.RailgunHost.For( w ).Track( this );
		if ( Wire.Cap.Weapons.OverloaderHost.Handles( this ) ) Wire.Cap.Weapons.OverloaderHost.For( w ).Track( this );
		if ( Wire.Cap.Weapons.MalpHost.Handles( this ) ) Wire.Cap.Weapons.MalpHost.For( w ).Track( this );
		if ( Wire.Cap.Ships.JumperHost.Handles( this ) ) Wire.Cap.Ships.JumperHost.For( w ).Track( this );
		if ( Wire.Cap.Ramps.RampHost.Handles( this ) ) Wire.Cap.Ramps.RampHost.For( w ).Track( this );
		if ( Wire.Cap.Asuran.AsuranHost.Handles( this ) ) Wire.Cap.Asuran.AsuranHost.For( w ).Track( this );
		if ( Wire.Cap.GateExtras.GateExtrasHost.Handles( this ) ) Wire.Cap.GateExtras.GateExtrasHost.For( w ).Track( this );
		if ( s.Kind == CapKind.Jammer ) Wire.Cap.Transport.TransportHost.For( w ).Track( this );
	}

	protected override void OnRemove()
	{
		Wire.Cap.Stargate.GateHost.For( World ).Untrack( this );
		Wire.Cap.Rings.RingsHost.For( World ).Untrack( this );
		Wire.Cap.Transport.TransportHost.For( World ).Untrack( this );
		Wire.Cap.Shield.ShieldHost.For( World ).Untrack( this );
		Wire.Cap.Weapons.WeaponHost.For( World ).Untrack( this );
		Wire.Cap.Weapons.SwepHost.For( World ).Untrack( this );
		Wire.Cap.Weapons.DroneHost.For( World ).Untrack( this );
		Wire.Cap.Weapons.RailgunHost.For( World ).Untrack( this );
		Wire.Cap.Weapons.OverloaderHost.For( World ).Untrack( this );
		Wire.Cap.Weapons.MalpHost.For( World ).Untrack( this );
		Wire.Cap.Ships.JumperHost.For( World ).Untrack( this );
		Wire.Cap.Ramps.RampHost.For( World ).Untrack( this );
		Wire.Cap.Asuran.AsuranHost.For( World ).Untrack( this );
		Wire.Cap.GateExtras.GateExtrasHost.For( World ).Untrack( this );
	}

	bool RingsLive => World.Game != null;
	bool TransportLive => World.Game != null;

	/// <summary>True when the translated gate / DHD entity (a game world is attached) runs this device.</summary>
	bool Scripted => World.Game != null && Wire.Cap.Stargate.GateHost.Handles( this );

	// ---- shared state ----
	public bool ActiveFlag;
	public bool OpenFlag;
	public bool InboundFlag;
	public bool UseDisabled;
	public bool SoundDisabled;
	public string DialString = "";
	/// <summary>DHD: the buttons that are lit, comma separated (the skin 1 props).</summary>
	public string DhdLit = "";
	/// <summary>DHD wire switches for the visual: 1 disabled, 2 buttons mode, 4 hide letters, 8 lock buttons, 16 lock main button, 32 slow ring, 64 no menu.</summary>
	public int DhdFlags;
	public double DialMode;
	public string Dialling = "";
	public string Received = "";
	public int Chevron;
	/// <summary>Stargate sim: lit chevrons (bit n-1 = chevron n), chevrons of the dial, ring roll (degrees) and ring speed (deg/s).</summary>
	public int ChevMask, ChevTotal = 7;
	public double RingAngle, RingSpeed;
	/// <summary>Stargate wire outputs of the ring (Ring Symbol, Ring Rotation, Dialing / Dialed Symbol, SGC Type, Earth Point of Origin).</summary>
	public int ActiveSegment;
	public string RingSymbol = "", DialingSymbol = "", DialedSymbol = "";
	public int RingRotation;
	public bool SgcTypeOn, EarthOrigin;
	public bool IrisOn;
	public bool Busy;
	public string RingAddr = "";
	public string AtlNameValue = "", AtlGroupValue = "", AtlDest = "";
	public bool AtlPriv, AtlLoc;
	public int Teleports;
	public string GateAddr = "", GateGrp = "", GateNm = "";
	public bool PrivateGate, LocaleGate, BlockedGate, GalaxyGate;
	public double Energy;

	public bool HasPort( string name, bool output ) => (output ? Outputs?.ContainsKey( name ) : Inputs?.ContainsKey( name )) == true;
	void Set( string name, object v ) { if ( Outputs != null && Outputs.ContainsKey( name ) ) Out( name, v ); }

	/// <summary>Pushes the shared state onto the outputs the entity has.</summary>
	public void Refresh()
	{
		Set( "Active", ActiveFlag ? 1.0 : 0.0 );
		Set( "Open", OpenFlag ? 1.0 : 0.0 );
		Set( "Inbound", OpenFlag && InboundFlag ? 1.0 : 0.0 );
		Set( "Chevron", (double)Chevron );
		Set( "Chevron Locked", Chevron >= 7 ? 1.0 : 0.0 );
		Set( "Dialing Address", Dialling );
		Set( "Ring Symbol", RingSymbol ); Set( "Ring Rotation", (double)RingRotation );
		Set( "Dialing Symbol", DialingSymbol ); Set( "Dialed Symbol", DialedSymbol );
		Set( "SGC Type", SgcTypeOn ? 1.0 : 0.0 ); Set( "Earth Point of Origin", EarthOrigin ? 1.0 : 0.0 );
		Set( "Received", Received ); Set( "Active Segment", (double)ActiveSegment );
		Set( "Iris Active", IrisOn ? 1.0 : 0.0 );
		Set( "Energy", Energy );
	}

	public void Activate() { if ( ActiveFlag ) return; ActiveFlag = true; Refresh(); }
	public void Deactivate() { if ( !ActiveFlag ) return; ActiveFlag = false; Refresh(); }
	public void SetActive( bool on ) { if ( on ) Activate(); else Deactivate(); }

	static readonly string[] OnOff = { "ON/OFF", "Activate", "Toggle", "Enable", "On", "Active", "Fire", "Shoot" };

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		double v = value is double d ? d : 0;
		if ( TransportLive && Wire.Cap.Transport.TransportHost.Handles( this ) && Wire.Cap.Transport.TransportHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.Shield.ShieldHost.Handles( this ) && Wire.Cap.Shield.ShieldHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.Weapons.WeaponHost.Handles( this ) && Wire.Cap.Weapons.WeaponHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.Weapons.DroneHost.Handles( this ) && Wire.Cap.Weapons.DroneHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.Weapons.RailgunHost.Handles( this ) && Wire.Cap.Weapons.RailgunHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.Weapons.OverloaderHost.Handles( this ) && Wire.Cap.Weapons.OverloaderHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.Ships.JumperHost.Handles( this ) && Wire.Cap.Ships.JumperHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.Weapons.SwepHost.Handles( this ) && Wire.Cap.Weapons.SwepHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.Ramps.RampHost.Handles( this ) && Wire.Cap.Ramps.RampHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.Asuran.AsuranHost.Handles( this ) && Wire.Cap.Asuran.AsuranHost.For( World ).Input( this, name, value ) ) return;
		if ( World.Game != null && Wire.Cap.GateExtras.GateExtrasHost.Handles( this ) && Wire.Cap.GateExtras.GateExtrasHost.For( World ).Input( this, name, value ) ) return;
		if ( Scripted && Wire.Cap.Stargate.GateHost.For( World ).Input( this, name, value ) ) return;
		switch ( name )
		{
			case "Dial String": DialString = value as string ?? ""; return;
			case "Dial Mode": DialMode = v; return;
			case "Press Button": return; // dhd_base TriggerInput (GateHost.Input) when the game runs
			case "Rotate Ring": case "Ring Speed Mode": case "Chevron Encode": case "Chevron 7 Lock": case "SGC Type":
			case "Encode Symbol": case "Lock Symbol":
				return; // stargate_sg1 TriggerInput (GateHost.Input) when the game runs
			case "Disable Use": UseDisabled = v > 0; return;
			case "Disable Sound": SoundDisabled = v > 0; return;
			case "Dial Closest":
			case "Set Range":
			case "UnUsable":
			case "Dial Address" when Kind == CapKind.Rings:
				if ( Kind == CapKind.Rings && RingsLive ) Wire.Cap.Rings.RingsHost.For( World ).WireInput( this, name, name == "Dial Address" ? value : v );
				else if ( name == "Dial Address" && value is string rs && rs != "" ) RingDial( rs );
				return;
			case "Start String Dial":
			case "Dial Address":
				if ( v >= 1 && !ActiveFlag && Kind is CapKind.Gate or CapKind.Dhd ) DialGate( DialString, DialMode == 1 ? true : null );
				else if ( v >= 1 && Kind is CapKind.Rings or CapKind.RingPanel ) RingDial( DialString );
				return;
			case "Close":
			case "Abort":
				if ( v >= 1 ) AbortDialling();
				return;
			case "Iris":
			case "Toggle Iris":
				if ( v >= 1 && Kind is CapKind.Iris or CapKind.Gate ) IrisToggle();
				return;
			case "Transmit": Received = value as string ?? ""; Refresh(); return;
		}
		if ( Array.IndexOf( OnOff, name ) >= 0 ) SetActive( v > 0 );
	}

	public override void Use( IGamePlayer? activator, IGameEntity? caller )
	{
		if ( UseDisabled ) return;
		if ( Kind == CapKind.RingPanel ) return; // the panel is used through RingsHost.PanelUse (3D aim) by the engine layer
		if ( Kind == CapKind.Dhd && Scripted ) { Wire.Cap.Stargate.GateHost.For( World ).Use( this, activator, null ); return; } // dhd_base ENT:Use with the player's eye trace
		if ( Kind == CapKind.Gate && Scripted ) { Wire.Cap.Stargate.GateHost.For( World ).UseGate( this, activator ); return; } // stargate_base ENT:Use
		if ( Kind is CapKind.Gate or CapKind.Dhd or CapKind.Rings ) return;
		if ( World.Game != null && Wire.Cap.GateExtras.GateExtrasHost.Handles( this ) && Wire.Cap.GateExtras.GateExtrasHost.For( World ).Use( this, activator ) ) return; // ENT:Use of the translated entity
		if ( World.Game != null && Wire.Cap.Weapons.DroneHost.Handles( this ) ) { Wire.Cap.Weapons.DroneHost.For( World ).Use( this ); return; }
		if ( World.Game != null && Wire.Cap.Weapons.RailgunHost.Handles( this ) ) { Wire.Cap.Weapons.RailgunHost.For( World ).Use( this, activator ); return; }
		if ( World.Game != null && Wire.Cap.Weapons.OverloaderHost.Handles( this ) ) { Wire.Cap.Weapons.OverloaderHost.For( World ).Use( this, activator ); return; }
		if ( World.Game != null && Wire.Cap.Ships.JumperHost.Handles( this ) ) { Wire.Cap.Ships.JumperHost.For( World ).Use( this, activator ); return; }
		if ( World.Game != null && ClassName == "shield_generator" ) { Wire.Cap.Shield.ShieldHost.For( World ).Toggle( this ); return; }
		SetActive( !ActiveFlag );
	}

	// ---- ICapDevice ----
	bool ICapDevice.IsStargate => Kind == CapKind.Gate;
	bool ICapDevice.IsDHD => Kind == CapKind.Dhd;
	bool ICapDevice.IsRings => Kind == CapKind.Rings;
	bool ICapDevice.IsAtlTP => Kind == CapKind.AtlTransporter;
	string ICapDevice.Class => ClassName;
	bool ICapDevice.IsJammer => Kind == CapKind.Jammer;
	bool ICapDevice.CanModify( IGamePlayer? player ) => player == null || Ply == null || ReferenceEquals( player, Ply ) || player.IsAdmin();

	string? ICapDevice.GateAddress { get => Kind == CapKind.Gate ? GateAddr : null; set => GateAddr = value ?? ""; }
	string? ICapDevice.GateGroup { get => Kind == CapKind.Gate ? GateGrp : null; set => GateGrp = value ?? ""; }
	string? ICapDevice.GateName { get => Kind == CapKind.Gate ? GateNm : null; set => GateNm = value ?? ""; }
	bool ICapDevice.Private { get => PrivateGate; set => PrivateGate = value; }
	bool ICapDevice.Locale { get => LocaleGate; set => LocaleGate = value; }
	bool ICapDevice.Blocked { get => BlockedGate; set => BlockedGate = value; }
	bool ICapDevice.Galaxy { get => GalaxyGate; set => GalaxyGate = value; }
	bool ICapDevice.IsOpen => OpenFlag;
	bool ICapDevice.Outbound => OpenFlag && !InboundFlag;
	bool ICapDevice.Active => ActiveFlag;
	bool ICapDevice.NewActive => ActiveFlag && !OpenFlag;

	/// <summary>StarGate.RandomGateName(nil, ent, nil, true, mode) (the E2 / Starfall stargateRandomAddress).</summary>
	void ICapDevice.RandomizeGateName( double mode ) { if ( Kind == CapKind.Gate && Scripted ) Wire.Cap.Stargate.GateHost.For( World ).RandomGateName( this, mode ); }

	public void DialGate( string address, bool? mode )
	{
		if ( ActiveFlag || address.Length == 0 ) return;
		if ( Scripted )
		{
			// ENT:DialGate(address, mode) of the gate (of the DHD's gate for a DHD)
			if ( Kind == CapKind.Gate ) Wire.Cap.Stargate.GateHost.For( World ).Dial( this, address, mode == true );
			else Wire.Cap.Stargate.GateHost.For( World ).DhdOf( this )?.FindGate()?.DialGate( address, mode == true );
			return;
		}
		Dialling = address;
		ActiveFlag = true;
		OpenFlag = true;
		InboundFlag = false;
		Chevron = Math.Min( 9, address.Length );
		Refresh();
	}
	public void NoxDialGate( string address ) => DialGate( address, null );
	public void AbortDialling()
	{
		if ( Scripted ) { Wire.Cap.Stargate.GateHost.For( World ).Abort( this ); return; }
		if ( !ActiveFlag && !OpenFlag ) return;
		ActiveFlag = false; OpenFlag = false; InboundFlag = false; Chevron = 0; Dialling = "";
		Refresh();
	}
	void ICapDevice.DialGate( string address, bool? mode ) => DialGate( address, mode );
	void ICapDevice.NoxDialGate( string address ) => NoxDialGate( address );
	void ICapDevice.AbortDialling() => AbortDialling();
	object? ICapDevice.TriggerInput( string name, object? value ) { TriggerInput( name, value ?? 0.0, null ); return value; }

	string? ICapDevice.RingAddress { get => Kind == CapKind.Rings ? RingAddr : null; set => RingAddr = value ?? ""; }
	bool ICapDevice.RingBusy => Busy;
	public void RingDial( string address )
	{
		if ( RingsLive && Kind == CapKind.Rings ) { Wire.Cap.Rings.RingsHost.For( World ).Dial( this, address ); return; }
		if ( Busy || address.Length == 0 ) return; Busy = true; Dialling = address; Refresh(); }
	void ICapDevice.RingDial( string address ) => RingDial( address );

	string? ICapDevice.AtlName { get => Kind == CapKind.AtlTransporter ? AtlNameValue : null; set => AtlNameValue = value ?? ""; }
	string? ICapDevice.AtlGroup { get => Kind == CapKind.AtlTransporter ? AtlGroupValue : null; set => AtlGroupValue = value ?? ""; }
	bool ICapDevice.AtlPrivate { get => AtlPriv; set => AtlPriv = value; }
	bool ICapDevice.AtlLocal { get => AtlLoc; set => AtlLoc = value; }
	string? ICapDevice.AtlDestination { get => Kind == CapKind.AtlTransporter ? AtlDest : null; set => AtlDest = value ?? ""; }
	void ICapDevice.AtlTeleport()
	{
		if ( TransportLive && Kind == CapKind.AtlTransporter ) { Wire.Cap.Transport.TransportHost.For( World ).AtlTeleport( this ); return; }
		if ( AtlDest.Length > 0 ) Teleports++;
	}
	void ICapDevice.Teleport( Vec3 origin, Vec3 destination )
	{
		if ( TransportLive && ClassName == "transporter" ) Wire.Cap.Transport.TransportHost.For( World ).AsgardTeleport( this, origin, destination );
	}
	bool ICapDevice.TeleportEverything
	{
		get => ClassName == "transporter" && TransportLive && Wire.Cap.Transport.TransportHost.For( World ).AsgardOf( this ) is { TeleportEverything: true };
		set { if ( ClassName == "transporter" && TransportLive && Wire.Cap.Transport.TransportHost.For( World ).AsgardOf( this ) is { } a ) a.TeleportEverything = value; }
	}

	bool ICapDevice.IrisActive => Kind == CapKind.Gate && Scripted ? Wire.Cap.Stargate.GateHost.For( World ).IrisActive( this ) : IrisOn;
	public void IrisToggle()
	{
		// stargate_base:IrisToggle (the E2 lib): the iris at the gate toggles
		if ( Kind == CapKind.Gate && Scripted ) { Wire.Cap.Stargate.GateHost.For( World ).IrisToggle( this ); return; }
		IrisOn = !IrisOn; Refresh();
	}
	void ICapDevice.IrisToggle() => IrisToggle();

	bool ICapDevice.HasWire => Inputs != null || Outputs != null;
	object? ICapDevice.GetWire( string name, object? fallback, bool output )
	{
		if ( output ) return Outputs != null && Outputs.TryGetValue( name, out var o ) ? o.Value : fallback;
		return Inputs != null && Inputs.TryGetValue( name, out var i ) ? i.Value : fallback;
	}
	void ICapDevice.SetWire( string name, object? value, bool output )
	{
		if ( value == null ) return;
		if ( output ) Set( name, value );
		else if ( Inputs != null && Inputs.TryGetValue( name, out var inp ) ) { inp.Value = value; TriggerInput( name, value, null ); }
	}

	bool ICapDevice.JamEnabled => Kind == CapKind.Jammer && ActiveFlag;
	double ICapDevice.JamSize => Kind == CapKind.Jammer ? JamRadius : 0;
	bool ICapDevice.JamImmunity => JamImmune;
	IGamePlayer? ICapDevice.JamOwner => Ply;
	public double JamRadius = 100;
	/// <summary>shield_generator radius / shield_core half extent; 0 takes the entity's default.</summary>
	public double ShieldSize;
	public bool ShieldContainment, ShieldImmuneOwner, ShieldBox;
	public double FrequencyValue;
	public bool JamImmune;

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		if ( s.TryGetValue( "size", out var sz ) && sz is double d ) { JamRadius = d; ShieldSize = d; }
		ShieldContainment = Flag( s, "containment", ShieldContainment );
		ShieldImmuneOwner = Flag( s, "immunity", ShieldImmuneOwner );
		ShieldBox = Flag( s, "box", ShieldBox );
		JamImmune = Flag( s, "immunity", JamImmune );
		UseDisabled = Flag( s, "disable_use", UseDisabled );
	}
}
