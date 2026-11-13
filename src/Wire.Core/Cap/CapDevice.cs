using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Wire;

/// <summary>
/// The Carter Addon Pack stargate-family entity as the wire libraries see it (the properties and methods
/// lua/entities/gmod_wire_expression2/core/custom/stargate.lua and lua/wire/gates/stargate.lua read on an entity).
/// Every member has a default of "not that kind of device", so an engine layer only overrides what its entity is.
/// <see cref="IGameWorld.CapDeviceOf"/> hands one out for an engine entity.
/// </summary>
public interface ICapDevice
{
	// ---- what the entity is (ent.IsStargate, ent.IsDHD, ent.IsRings, ent.IsAtlTP, ent:GetClass()) ----
	bool IsStargate => false;
	bool IsDHD => false;
	bool IsRings => false;
	bool IsAtlTP => false;
	string Class => "";
	/// <summary>ent.CapJammingDevice.</summary>
	bool IsJammer => false;

	/// <summary>ent:CAP_CanModify(ply).</summary>
	bool CanModify( IGamePlayer? player ) => true;

	// ---- stargate ----
	string? GateAddress { get => null; set { } }
	string? GateGroup { get => null; set { } }
	string? GateName { get => null; set { } }
	bool Private { get => false; set { } }
	bool Locale { get => false; set { } }
	bool Blocked { get => false; set { } }
	bool Galaxy { get => false; set { } }
	bool IsOpen => false;
	bool Outbound => false;
	bool Active => false;
	bool NewActive => false;
	/// <summary>IsValid(ent.EventHorizon) and ent.EventHorizon.Unstable.</summary>
	bool Unstable => false;
	/// <summary>The local roll of ent.Ring (ent.Gate for stargate_universe), nil when that part is not valid.</summary>
	double? RingRoll => null;
	double? GateRoll => null;

	// ---- overload, asuran weapon, iris ----
	bool IsOverloading => false;
	bool HasOverloader => false;
	bool OverloaderFiring => false;
	double OverloaderEnergyPerSecond => 0;
	double? ExcessPower => null;
	double? ExcessPowerLimit => null;
	/// <summary>StarGate.IsIrisClosed(ent).</summary>
	bool IrisClosed => false;
	bool AsuranBeamFiring => false;
	/// <summary>ent:IsBlocked(1, 1): the iris is up.</summary>
	bool IrisActive => false;
	void IrisToggle() { }

	// ---- dialling and wire-side actions ----
	void DialGate( string address, bool? mode ) { }
	void NoxDialGate( string address ) { }
	void AbortDialling() { }
	/// <summary>ent:TriggerInput(name, value); its return value.</summary>
	object? TriggerInput( string name, object? value ) => null;
	/// <summary>ent:WireGetEnergy(address[, distance]).</summary>
	double WireGetEnergy( string address, bool distance = false ) => 0;
	/// <summary>ent:WireGetAddresses(): the rows of the dialling list.</summary>
	IReadOnlyList<string[]> WireGetAddresses() => Array.Empty<string[]>();
	/// <summary>StarGate.RandomGateName(nil, ent, nil, true, mode).</summary>
	void RandomizeGateName( double mode ) { }
	/// <summary>ent:TransferResource(name, value).</summary>
	double TransferResource( string resource, double value ) => 0;

	// ---- ring transporter ----
	string? RingAddress { get => null; set { } }
	bool RingBusy => false;
	void RingDial( string address ) { }

	// ---- asgard transporter ----
	bool TeleportEverything { get => false; set { } }
	void Teleport( Vec3 origin, Vec3 destination ) { }

	// ---- atlantis transporter ----
	string? AtlName { get => null; set { } }
	string? AtlGroup { get => null; set { } }
	bool AtlPrivate { get => false; set { } }
	bool AtlLocal { get => false; set { } }
	string? AtlDestination { get => null; set { } }
	void AtlTeleport() { }

	// ---- the generic wire accessors (ent.GetWire / ent.SetWire / ent.CreateWireInputs) ----
	bool HasWire => false;
	object? GetWire( string name, object? fallback, bool output ) => fallback;
	void SetWire( string name, object? value, bool output ) { }

	// ---- jamming device ----
	bool JamEnabled => false;
	double JamSize => 0;
	bool JamImmunity => false;
	IGamePlayer? JamOwner => null;
}

/// <summary>The arithmetic both stargate.lua files share.</summary>
public static class CapLogic
{
	static readonly string[] RingClasses = { "stargate_movie", "stargate_sg1", "stargate_infinity", "stargate_universe" };

	/// <summary>0 idle, 1 an overloader is firing, 2 overloading.</summary>
	public static double Overload( ICapDevice d )
		=> d.IsOverloading ? 2 : d.HasOverloader && d.OverloaderFiring ? 1 : 0;

	/// <summary>(excessPower / excessPowerLimit) * 100, capped at 100; 0 when either is missing.</summary>
	public static double OverloadPerc( ICapDevice d )
	{
		if ( d.ExcessPower is not double p || d.ExcessPowerLimit is not double l ) return 0;
		var perc = p / l * 100;
		return perc > 100 ? 100 : perc;
	}

	/// <summary>Seconds to overload (ceil; doubled behind a closed iris); 0 overloading, -1 not firing or unknown.</summary>
	public static double OverloadTime( ICapDevice d )
	{
		if ( d.ExcessPower is not double p || d.ExcessPowerLimit is not double l || !d.HasOverloader ) return -1;
		var timeLeft = (l - p) / d.OverloaderEnergyPerSecond;
		if ( d.IrisClosed ) timeLeft *= 2;
		if ( d.IsOverloading ) return 0;
		return d.OverloaderFiring ? Math.Ceiling( timeLeft ) : -1;
	}

	/// <summary>The ring (gate for stargate_universe) roll normalised to 0 .. 360; -1 for the other classes or no part.</summary>
	public static double RingAngle( ICapDevice d )
	{
		if ( Array.IndexOf( RingClasses, d.Class ) < 0 ) return -1;
		var roll = d.Class == "stargate_universe" ? d.GateRoll : d.RingRoll;
		if ( roll is not double r ) return -1;
		var angle = r + 180;
		angle = angle - Math.Floor( angle / 360 ) * 360 - 180;
		return angle < 0 ? angle + 360 : angle;
	}

	/// <summary>The per-entity scratch table the gates keep on the entity (Ent.LastGetEnergy ...).</summary>
	public static Dictionary<string, object?> Scratch( ICapDevice d ) => scratch.GetOrCreateValue( d ).Values;

	sealed class Box { public readonly Dictionary<string, object?> Values = new(); }
	static readonly ConditionalWeakTable<ICapDevice, Box> scratch = new();
}
