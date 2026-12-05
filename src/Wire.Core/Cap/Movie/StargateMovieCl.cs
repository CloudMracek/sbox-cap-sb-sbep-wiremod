using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Movie;

/// <summary>lua/entities/stargate_movie/cl_init.lua. Registered as "stargate_movie#cl".</summary>
public sealed class StargateMovieCl : StargateBaseCl
{
	// include("shared.lua");
	public StargateMovieCl()
	{
		ChevronColor = Color( 200, 65, 0 );
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "stargate_category" );
		PrintName = SGLanguage.GetMessage( "stargate_movie" );
		// shared.lua of the gate (the derive system sets BaseClass)
		EventHorizonData = new EventHorizonData { OpeningDelay = 0.8, OpenTime = 2.5, NNFix = 0, Type = "sg1", Kawoosh = "movie", BaseClass = DefaultEventHorizonData() }; // ENT.EventHorizonData = ENT.EventHorizonDataBak
		DialSlowDelay = 2.0;
		// shared.lua: StargateRingRotate = true; StargateHasSGCType = true; StargateTwoPoO = true; (read by the properties filters)
		StargateRingRotate = true;
		StargateHasSGCType = true;
		StargateTwoPoO = true;
	}
}
