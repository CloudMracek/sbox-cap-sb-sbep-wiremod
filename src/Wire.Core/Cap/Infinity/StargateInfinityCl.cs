using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Infinity;

/// <summary>lua/entities/stargate_infinity/cl_init.lua. Registered as "stargate_infinity#cl".</summary>
public sealed class StargateInfinityCl : StargateBaseCl
{
	// include("shared.lua");
	public StargateInfinityCl()
	{
		ChevronColor = Color( 200, 65, 0 );
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "stargate_category" );
		PrintName = SGLanguage.GetMessage( "stargate_infinity" );
		// shared.lua of the gate (the derive system sets BaseClass)
		EventHorizonData = new EventHorizonData { OpeningDelay = 1.5, OpenTime = 2.2, Type = "infinity", Kawoosh = "sg1", NNFix = 1, BaseClass = DefaultEventHorizonData() };
		DialSlowDelay = 2.0;
		// shared.lua: StargateRingRotate = true; StargateHasSGCType = true; StargateTwoPoO = true; StargateHas9ChevSpecial = true; (read by the properties filters)
		StargateRingRotate = true;
		StargateHasSGCType = true;
		StargateTwoPoO = true;
		StargateHas9ChevSpecial = true;
	}
}
