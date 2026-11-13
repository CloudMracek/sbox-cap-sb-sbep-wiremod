using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>
/// The members of a shield_core_buble / tokra_shield that lua/stargate (shared/cap.lua, server/cap.lua, tracelines.lua) reads by duck typing:
/// ent.ShShap, ent:GetTraceSize(), ent.RayModel, core.Size (a Vector for the core), core.Depleted and core.Enabled.
/// </summary>
public interface IShieldCoreShape
{
	/// <summary>ent.ShShap (1 ellipsoid, 2 cuboid, 3 atlantisoid).</summary>
	int ShShap { get; }
	/// <summary>ent:GetTraceSize().</summary>
	Vec3 GetTraceSize();
	/// <summary>ent.RayModel: the triangles (three Vec3 each, flat) in the local space of the entity.</summary>
	List<Vec3> RayModel { get; }
	/// <summary>core.Size (the shield core keeps its dimension vector in it).</summary>
	Vec3 CoreSize { get; }
	/// <summary>core.Depleted.</summary>
	bool CoreDepleted { get; }
	/// <summary>core.Enabled (a function in the Lua: truthy when defined; the core's Enabled() result is not what the Lua reads).</summary>
	bool HasEnabled { get; }
}
