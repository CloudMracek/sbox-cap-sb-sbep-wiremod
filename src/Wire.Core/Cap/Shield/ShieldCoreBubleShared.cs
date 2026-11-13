using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

/// <summary>
/// lua/entities/shield_core_buble/shared.lua: the ENT fields both realms read. ShieldCoreBuble (init.lua) and ShieldCoreBubleCl
/// (cl_init.lua) take them from here.
/// </summary>
public static class ShieldCoreBubleShared
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// (LifeSupportAndWire: the wire / resource distribution members of the shim Entity)
	public const string Type = "anim";
	public const string Base = "base_anim";
	public const string PrintName = "Shield Core Buble";
	public const string WireDebugName = "Shield Core Buble";
	public const string Author = "Madman07";
	public const string Instructions = "";
	public const string Contact = "madman097@gmail.com";
	public const string Category = "Stargate Carter Addon Pack";

	public const bool Spawnable = false;
	public const bool AdminSpawnable = false;

	public const int RenderGroup = GmodConstShieldCore.RENDERGROUP_BOTH;
	public const bool AutomaticFrameAdvance = true;

	/// <summary>function ENT:GetTraceSize() (shared.lua): the client reads the networked vector; init.lua replaces it with self.Size.</summary>
	public static Vec3 GetTraceSize( Entity self )
	{
		return self.GetNetworkedVector( "TraceSize", Vector( 1, 1, 1 ) );
	}
}
