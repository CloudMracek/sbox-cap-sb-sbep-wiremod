using System.Collections.Generic;

namespace Wire.Tests;

/// <summary>A scripted Carter Addon Pack entity: plain fields behind <see cref="ICapDevice"/>, every call logged.</summary>
sealed class FakeCapDevice : ICapDevice
{
	readonly string name;
	public readonly List<string> Log;
	public FakeCapDevice( string name, List<string> log ) { this.name = name; Log = log; }
	T Set<T>( ref T field, T value, string what ) { field = value; Log.Add( name + ":" + what + "=" + value ); return value; }
	void Say( string text ) => Log.Add( name + ":" + text );
	public bool IsStargate { get; set; }
	public bool IsDHD { get; set; }
	public bool IsRings { get; set; }
	public bool IsAtlTP { get; set; }
	public string Class { get; set; } = "";
	public bool IsJammer { get; set; }
	public bool Modifiable = true;

	/// <summary>Seeds fields without logging.</summary>
	public void SetInitial( string? a = null, string? g = null, string? n = null, bool priv = false, bool blocked = false, string? ring = null,
		string? an = null, string? ag = null, bool ap = false )
	{
		GateAddress_ = a; GateGroup_ = g; GateName_ = n; Private_ = priv; Blocked_ = blocked; RingAddress_ = ring;
		AtlName_ = an; AtlGroup_ = ag; AtlPrivate_ = ap;
	}
	public bool CanModify( IGamePlayer? player ) => Modifiable;

	string? GateAddress_;
	public string? GateAddress { get => GateAddress_; set => Set( ref GateAddress_, value, "address" ); }
	string? GateGroup_;
	public string? GateGroup { get => GateGroup_; set => Set( ref GateGroup_, value, "group" ); }
	string? GateName_;
	public string? GateName { get => GateName_; set => Set( ref GateName_, value, "name" ); }
	bool Private_;
	public bool Private { get => Private_; set => Set( ref Private_, value, "private" ); }
	bool Locale_;
	public bool Locale { get => Locale_; set => Set( ref Locale_, value, "locale" ); }
	bool Blocked_;
	public bool Blocked { get => Blocked_; set => Set( ref Blocked_, value, "blocked" ); }
	bool Galaxy_;
	public bool Galaxy { get => Galaxy_; set => Set( ref Galaxy_, value, "galaxy" ); }
	public bool IsOpen { get; set; }
	public bool Outbound { get; set; }
	public bool Active { get; set; }
	public bool NewActive { get; set; }
	public bool Unstable { get; set; }
	public double? RingRoll { get; set; }
	public double? GateRoll { get; set; }

	public bool IsOverloading { get; set; }
	public bool HasOverloader { get; set; }
	public bool OverloaderFiring { get; set; }
	public double OverloaderEnergyPerSecond { get; set; }
	public double? ExcessPower { get; set; }
	public double? ExcessPowerLimit { get; set; }
	public bool IrisClosed { get; set; }
	public bool AsuranBeamFiring { get; set; }
	public bool IrisActive { get; set; }
	public void IrisToggle() => Say( "iris" );

	public void DialGate( string address, bool? mode ) => Say( "dial " + address + " " + (mode == null ? "nil" : mode.ToString()) );
	public void NoxDialGate( string address ) => Say( "nox " + address );
	public void AbortDialling() => Say( "abort" );
	public object? TransmitResult;
	public object? TriggerInput( string name, object? value ) { Say( "input " + name + " " + Lua.ToStr( value ) ); return TransmitResult; }
	public double Energy = 7, Distance = 3;
	public double WireGetEnergy( string address, bool distance = false ) { Say( "energy " + address + " " + distance ); return distance ? Distance : Energy; }
	public List<string[]> Addresses = new();
	public IReadOnlyList<string[]> WireGetAddresses() => Addresses;
	public void RandomizeGateName( double mode ) => Say( "random " + mode );
	public double TransferResource( string resource, double value ) { Say( "transfer " + resource + " " + value ); return value * 2; }

	string? RingAddress_;
	public string? RingAddress { get => RingAddress_; set => Set( ref RingAddress_, value, "ringaddress" ); }
	public bool RingBusy { get; set; }
	public void RingDial( string address ) => Say( "ringdial [" + address + "]" );

	bool TeleportEverything_;
	public bool TeleportEverything { get => TeleportEverything_; set => Set( ref TeleportEverything_, value, "all" ); }
	public void Teleport( Vec3 origin, Vec3 destination ) => Say( "teleport " + origin + " " + destination + " " + TeleportEverything );

	string? AtlName_;
	public string? AtlName { get => AtlName_; set => Set( ref AtlName_, value, "atlname" ); }
	string? AtlGroup_;
	public string? AtlGroup { get => AtlGroup_; set => Set( ref AtlGroup_, value, "atlgroup" ); }
	bool AtlPrivate_;
	public bool AtlPrivate { get => AtlPrivate_; set => Set( ref AtlPrivate_, value, "atlprivate" ); }
	bool AtlLocal_;
	public bool AtlLocal { get => AtlLocal_; set => Set( ref AtlLocal_, value, "atllocal" ); }
	string? AtlDestination_;
	public string? AtlDestination { get => AtlDestination_; set => Set( ref AtlDestination_, value, "atldest" ); }
	public void AtlTeleport() => Say( "atlteleport " + AtlDestination );

	public bool HasWire { get; set; }
	public Dictionary<string, object?> Wires = new();
	public object? GetWire( string name, object? fallback, bool output ) => Wires.TryGetValue( (output ? "o:" : "i:") + name, out var v ) ? v : fallback;
	public void SetWire( string name, object? value, bool output ) { Wires[(output ? "o:" : "i:") + name] = value; Say( "setwire " + name + " " + Lua.ToStr( value ) ); }

	public bool JamEnabled { get; set; }
	public double JamSize { get; set; }
	public bool JamImmunity { get; set; }
	public IGamePlayer? JamOwner { get; set; }
}
