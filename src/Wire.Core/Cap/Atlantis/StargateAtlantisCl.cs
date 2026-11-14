using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Atlantis;

/// <summary>lua/entities/stargate_atlantis/cl_init.lua. Registered as "stargate_atlantis#cl".</summary>
public sealed class StargateAtlantisCl : StargateBaseCl
{
	// include("shared.lua");
	public StargateAtlantisCl()
	{
		ChevronColor = Color( 30, 135, 180 );
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "stargate_category" );
		PrintName = SGLanguage.GetMessage( "stargate_atlantis" );
		// shared.lua of the gate (the derive system sets BaseClass)
		EventHorizonData = new EventHorizonData { OpeningDelay = 0.9, OpenTime = 2.2, NNFix = 0, Type = "sg1", Kawoosh = "sg1", BaseClass = DefaultEventHorizonData() };
	}
}
