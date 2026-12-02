using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_f302/shared.lua: the properties of the F-302; init.lua and cl_init.lua are the parts of this class.
/// GAP: ENT.Type = "vehicle" and ENT.Base = "sg_vehicle_base" (the RononDex vehicle base) has no C# class yet, so this derives from Entity.
/// </summary>
public abstract partial class SgVehicleF302 : Entity
{
	// ENT.Type = "vehicle"
	// ENT.Base = "sg_vehicle_base"

	public string PrintName = "F-302";
	public string Author = "RononDex, Madman, Rafael De Jongh";
	public string Contact = "";
	public string Purpose = "";
	public string Instructions = "";
	// list.Set("CAP.Entity", ENT.PrintName, ENT);
	public static void ListSet( SgVehicleF302 ent ) => list.Set( "CAP.Entity", ent.PrintName, "sg_vehicle_f302" );

	public bool IsSGVehicleCustomView = true;
}
