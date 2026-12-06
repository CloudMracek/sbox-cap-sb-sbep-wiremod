using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>What a beacon sensor can lock on to: ENT:GetBeaconPos(sensor) and ENT:GetBeaconVelocity(sensor). Only the typed devices that are not translated yet implement it (TypedDeviceEntity answers the sensor for them).</summary>
public interface IBeacon
{
	bool IsValid { get; }
	Vec3 GetBeaconPos( Gmod.Entity? sensor );
	Vec3 GetBeaconVelocity( Gmod.Entity? sensor );
}
