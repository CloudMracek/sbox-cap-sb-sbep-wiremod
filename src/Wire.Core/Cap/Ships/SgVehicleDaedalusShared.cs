using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/sg_vehicle_daedalus/shared.lua: the properties of the BC-304 Daedalus; init.lua and cl_init.lua are the parts of this class.</summary>
public abstract partial class SgVehicleDaedalus : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"
	// ENT.Base = "base_anim"
	public string PrintName = "BC-304 Daedalus";
	public string Author = "Madman07";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Ships";
	public string WireDebugName = "BC-304 Daedalus"; // ENT.WireDebugName = ENT.PrintName

	public bool IsSGVehicleCustomView = true;
	// list.Set("CAP.Entity", ENT.PrintName, ENT);
	public static void ListSet( SgVehicleDaedalus ent ) => list.Set( "CAP.Entity", ent.PrintName, "sg_vehicle_daedalus" );
}
