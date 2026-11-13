using Wire.Gmod;

namespace Wire.Cap.Shield;

/// <summary>
/// lua/entities/tokra_shield/shared.lua: the ENT fields both realms read. TokraShield (init.lua) and TokraShieldCl (cl_init.lua)
/// take them from here.
/// </summary>
public static class TokraShieldShared
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// (LifeSupportAndWire: the wire / resource distribution members of the shim Entity)
	public const string Type = "anim";
	public const string Base = "base_anim";
	public const string PrintName = "Tokra Shield";
	public const string WireDebugName = "Tokra Shield";
	public const string Author = "Madman07";
	public const string Instructions = "";
	public const string Contact = "madman097@gmail.com";
	public const string Category = "Stargate Carter Addon Pack";

	public const bool Spawnable = false;
	public const bool AdminSpawnable = false;

	public const int RenderGroup = GmodConstShieldCore.RENDERGROUP_BOTH;
	public const bool AutomaticFrameAdvance = true;
}
