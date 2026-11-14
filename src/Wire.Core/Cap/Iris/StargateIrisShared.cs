using Wire.Gmod;

namespace Wire.Cap.Iris;

/// <summary>lua/entities/stargate_iris/shared.lua (the members of the class are in StargateIrisInit.cs).</summary>
public partial class StargateIris
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end -- When you need to add LifeSupport and Wire capabilities, you NEED TO CALL this before anything else or it wont work!
	// ENT.Type = "anim"
	// ENT.Base = "base_anim"
	public string PrintName = "Iris";
	public string Author = "aVoN, AlexALX";
	public string WireDebugName = "Iris";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;
}
