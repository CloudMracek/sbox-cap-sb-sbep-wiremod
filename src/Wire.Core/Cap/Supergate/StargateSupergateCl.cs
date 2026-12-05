using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Supergate;

/// <summary>lua/entities/stargate_supergate/cl_init.lua. Registered as "stargate_supergate#cl".</summary>
public sealed class StargateSupergateCl : StargateBaseCl
{
	// include("shared.lua");
	public StargateSupergateCl()
	{
		ChevronColor = Color( 50, 50, 180 );

		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "stargate_category" );
		PrintName = SGLanguage.GetMessage( "stargate_supergate" );

		// shared.lua of the gate (the derive system sets BaseClass)
		IsGroupStargate = false; // ENT.IsSuper = true: no client member reads it
		IsSupergate = true; // ENT.IsSupergate = true (shared.lua), read by the properties filters
		StargateNoEHSelect = true; // ENT.StargateNoEHSelect = true (shared.lua), read by the properties filters
		EventHorizonData = new EventHorizonData { OpeningDelay = 0.8, OpenTime = 5.3, NNFix = 0, Model = "models/iziraider/supergate/eh.mdl", Kawoosh = "supergate", Type = "sg1", BaseClass = DefaultEventHorizonData() };
	}

	double NextLight;

	//################# Think function, to set the gates address @aVoN
	public override bool Think()
	{
		//######### Dynamic Lights, toggleable by the client!
		if ( !StarGate.VisualsMisc( "cl_supergate_dynlights" ) ) return false;
		if ( NextLight < CurTime() )
		{
			NextLight = CurTime() + 0.001;
			for ( var i = 1; i <= 72; i++ )
			{
				if ( GetNetworkedBool( "chevron" + i, false ) )
				{
					// Clientside lights, yeah! Can be toggled by clients this causes much less lag when deactivated. Method below is from Catdaemon's harvester
					var dlight = DynamicLight( int.Parse( EntIndex().ToString() + i ) ); // self:EntIndex()..i
					if ( dlight != null )
					{
						var radius = 2375;
						var pos = GetPos() + Vector( 0, 0, radius );
						var x = math.sin( math.rad( i * 5 ) ) * radius;
						var y = math.cos( math.rad( i * 5 ) ) * radius;

						dlight.Pos = pos + Vector( x, 10, y );
						dlight.r = ChevronColor!.Value.R;
						dlight.g = ChevronColor!.Value.G;
						dlight.b = ChevronColor!.Value.B;
						dlight.Brightness = 5;
						dlight.Decay = 1200;
						dlight.Size = 1200;
						dlight.DieTime = CurTime() + 1;
					}
				}
			}
		}
		return false;
	}
}
