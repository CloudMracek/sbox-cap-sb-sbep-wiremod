using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Supergate;

/// <summary>
/// lua/entities/stargate_supergate/shared.lua. ENT.Type = "anim", ENT.Base = "stargate_base". The init.lua part is in StargateSupergateInit.cs,
/// the module in SupergateDialling.cs, the cl_init.lua part in StargateSupergateCl.cs.
/// </summary>
public partial class StargateSupergate : StargateBase
{
	/// <summary>ENT.IsSuper = true (read by the menus through the class name only)</summary>
	public bool IsSuper;

	public StargateSupergate()
	{
		PrintName = "Supergate";
		Author = "assassin21, Madman07, Iziraider, Rafael De Jongh, AlexALX";
		Category = "Stargate Carter Addon Pack: Gates and Rings";

		// list.Set("CAP.Entity", ENT.PrintName, ENT);  (SupergateClasses.Register)
		WireDebugName = "Supergate";

		IsGroupStargate = false;
		IsSuper = true;
		IsSupergate = true;

		EventHorizonData = new EventHorizonData
		{
			OpeningDelay = 0.8,
			OpenTime = 5.3,
			NNFix = 0,
			Model = "models/iziraider/supergate/eh.mdl",
			Kawoosh = "supergate",
			Type = "sg1", // not in the Lua table: inherited from the stargate_base EventHorizonData (table.Inherit)
		};

		StargateNoEHSelect = true;
	}
}
