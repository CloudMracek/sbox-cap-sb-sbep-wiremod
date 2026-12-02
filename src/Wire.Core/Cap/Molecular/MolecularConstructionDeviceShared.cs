using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Molecular;

/// <summary>lua/entities/molecular_construction_device/shared.lua: the properties of the MCD; init.lua and cl_init.lua are the parts of this class.</summary>
public abstract partial class MolecularConstructionDevice : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"
	// ENT.Base = "base_anim" --gmodentity
	public string PrintName = "MCD";
	public string Author = "Llapp, Rafael De Jongh, Markjaw, AlexALX";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Molecular Construction Device";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);
	public static void ListSet( MolecularConstructionDevice ent ) => list.Set( "CAP.Entity", ent.PrintName, "molecular_construction_device" );
}
