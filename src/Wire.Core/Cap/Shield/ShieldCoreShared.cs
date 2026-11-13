using Wire.Gmod;

namespace Wire.Cap.Shield;

/// <summary>
/// lua/entities/shield_core/shared.lua: the ENT fields both realms read. The class members of ShieldCore (init.lua) and
/// ShieldCoreCl (cl_init.lua) take them from here.
/// </summary>
public static class ShieldCoreShared
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// (LifeSupportAndWire: the wire / resource distribution members of the shim Entity; HasResourceDistribution is StarGate.HasResourceDistribution)
	public const string Type = "anim";
	public const string Base = "base_anim";
	public const string PrintName = "Shield Core";
	public const string WireDebugName = "Shield Core";
	public const string Author = "Madman07, Rafael De Jongh";
	public const string Instructions = "";
	public const string Contact = "madman097@gmail.com";
	public const string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);  -- the spawn menu list is the tool menu of the engine layer

	public const int RenderGroup = GmodConstShieldCore.RENDERGROUP_BOTH;
	public const bool AutomaticFrameAdvance = true;
}
