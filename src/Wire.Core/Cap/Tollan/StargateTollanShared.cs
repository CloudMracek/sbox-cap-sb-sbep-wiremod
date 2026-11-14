using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Tollan;

/// <summary>
/// lua/entities/stargate_tollan/shared.lua. ENT.Type = "anim", ENT.Base = "stargate_base". The init.lua part is in StargateTollanInit.cs,
/// the module in TollanDialling.cs, the cl_init.lua part in StargateTollanCl.cs.
/// </summary>
public partial class StargateTollan : StargateBase
{
	public StargateTollan()
	{
		PrintName = "Stargate (Tollan)";
		Author = "aVoN, Madman07, Llapp, Rafael De Jongh, assassin21, AlexALX";
		Category = "Stargate Carter Addon Pack: Gates and Rings";

		// list.Set("CAP.Entity", ENT.PrintName, ENT);  (TollanClasses.Register)
		WireDebugName = "Stargate Tollan";

		EventHorizonData = new EventHorizonData
		{
			OpeningDelay = 1.5,
			OpenTime = 2.2,
			NNFix = 1,
			Type = "sg1", // not in the Lua table: inherited from the stargate_base EventHorizonData (table.Inherit)
			Kawoosh = "sg1", // idem
		};

		StargateTwoPoO = true;
	}
}
