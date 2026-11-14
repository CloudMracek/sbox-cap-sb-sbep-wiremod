using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Orlin;

/// <summary>
/// lua/entities/stargate_orlin/shared.lua. ENT.Type = "anim", ENT.Base = "stargate_base". The init.lua part is in StargateOrlinInit.cs,
/// the module in OrlinDialling.cs, the cl_init.lua part in StargateOrlinCl.cs.
/// </summary>
public partial class StargateOrlin : StargateBase
{
	public StargateOrlin()
	{
		PrintName = "Stargate (Orlin)";
		Author = "aVoN, Madman07, Llapp, Rafael De Jongh, Assassin21, AlexALX";
		Category = "Stargate Carter Addon Pack: Gates and Rings";

		// list.Set("CAP.Entity", ENT.PrintName, ENT);  (OrlinClasses.Register)
		WireDebugName = "Stargate Orlin";
		IsStargateOrlin = true;

		EventHorizonData = new EventHorizonData
		{
			OpeningDelay = 0.8,
			OpenTime = 2.2,
			NNFix = 0,
			Model = "models/sgorlin/stargate_horizon_orlin.mdl",
			Kawoosh = "orlin",
			Type = "sg1", // not in the Lua table: inherited from the stargate_base EventHorizonData (table.Inherit)
		};
	}
}
