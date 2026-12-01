using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Shim additions of the Puddle Jumper port (lua/entities/puddle_jumper). Each member keeps the GMod name; GAP notes say what the engine layer owns.

public static class Vec3Box
{
	/// <summary>Vector:WithinAABox(min, max).</summary>
	public static bool WithinAABox( this Vec3 v, Vec3 min, Vec3 max ) => v.X >= min.X && v.X <= max.X && v.Y >= min.Y && v.Y <= max.Y && v.Z >= min.Z && v.Z <= max.Z;
}

public partial class Entity
{
	/// <summary>Entity:GetCollisionBounds(): min, max of the model's collision box. GAP: Source answers from the physics collision box; the OBB (model hull, ModelBounds) stands in.</summary>
	public (Vec3, Vec3) GetCollisionBounds() => (OBBMins(), OBBMaxs());
	/// <summary>Entity:SequenceDuration(seq): the length of a sequence of the model. GAP: the model's sequence table is the engine layer's.</summary>
	public double SequenceDuration( int seq ) => Backing?.SequenceDuration() ?? 0; // GAP: no per-sequence table, the current sequence's length
	/// <summary>Player:SetNoTarget(b).</summary>
	public void SetNoTarget( bool b ) => NoTarget = b; // GAP: no NPC in the engine layer reads it
	public bool NoTarget;
	/// <summary>Player:EnterVehicle(vehicle).</summary>
	public void EnterVehicle( Entity vehicle ) => Vehicle_ = vehicle; // GAP: the engine layer's seat; the player's vehicle is recorded
	public Entity? Vehicle_;
	/// <summary>Player:Kill().</summary>
	public void Kill() => AsPlayer?.Kill();
	/// <summary>Vehicle:SetThirdPersonMode(b). GAP: the engine layer's seat.</summary>
	public void SetThirdPersonMode( bool b ) => thirdPersonMode = b;
	bool thirdPersonMode;
	public bool GetThirdPersonMode() => thirdPersonMode;
	/// <summary>Player:Flashlight(b).</summary>
	public void Flashlight( bool b ) => FlashlightOn = b; // GAP: ply:Flashlight(b) switches the flashlight impulse; recorded
	public bool FlashlightOn;
}

public static partial class ents
{
	/// <summary>ents.GetAll(): every entity, the scripted ones and the engine's.</summary>
	public static List<Entity> GetAll() => Gmod.EntsGetAll();
}

public static partial class StarGate
{
	static bool? isThree;
	/// <summary>StarGate.RDThree() (stargate/server/wire_rd.lua): CAF and CAF.GetAddon("Resource Distribution"). GAP: the CAF addon table is not on the shim, so it is false as in a game without CAF.</summary>
	public static bool RDThree() => isThree ??= false;
}
