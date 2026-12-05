using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Tollan;

/// <summary>lua/entities/stargate_tollan/cl_init.lua. Registered as "stargate_tollan#cl".</summary>
public sealed class StargateTollanCl : StargateBaseCl
{
	// include("shared.lua");
	public StargateTollanCl()
	{
		ChevronColor = Color( 30, 135, 180 );
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "stargate_category" );
		PrintName = SGLanguage.GetMessage( "stargate_tollan" );

		// shared.lua of the gate (the derive system sets BaseClass)
		EventHorizonData = new EventHorizonData { OpeningDelay = 1.5, OpenTime = 2.2, NNFix = 1, Type = "sg1", Kawoosh = "sg1", BaseClass = DefaultEventHorizonData() };
		StargateTwoPoO = true; // ENT.StargateTwoPoO = true (shared.lua), read by the properties filters

		LightPositions = new Vec3[]
		{
			Vector( 4.0449, 72.9496, 86.4997 ),
			Vector( 4.0425, 111.3255, 19.6062 ),
			Vector( 4.0450, 96.8318, -55.8982 ),
			Vector( 4.0448, -97.6934, -56.3638 ),
			Vector( 4.0449, -111.6171, 19.7085 ),
			Vector( 4.0439, -72.7159, 86.5669 ),
			Vector( 4.0449, -0.1033, 113.0031 ),
			Vector( 4.0450, 38.3674, -105.9060 ),
			Vector( 4.0450, -38.3754, -105.8053 ),
		};
		SpritePositions = new Vec3[]
		{
			Vector( 4.0449, 72.9496, 86.4997 ),
			Vector( 4.0425, 111.3255, 19.6062 ),
			Vector( 4.0450, 96.8318, -55.8982 ),
			Vector( 4.0448, -97.6934, -56.3638 ),
			Vector( 4.0449, -111.6171, 19.7085 ),
			Vector( 4.0439, -72.7159, 86.5669 ),
			Vector( 4.0449, -0.1033, 113.0031 ),
			Vector( 4.0450, 38.3674, -105.9060 ),
			Vector( 4.0450, -38.3754, -105.8053 ),
		};
	}

	public override void Draw()
	{
		DrawModel();
		if ( ChevronColor == null ) return;
		render.SetMaterial( ChevronSprite );
		var col = Color( ChevronColor.Value.R, ChevronColor.Value.G, ChevronColor.Value.B, 100 ); // Decent please -> Less alpha
		for ( var i = 1; i <= 9; i++ )
		{
			if ( GetNetworkedBool( "chevron" + i, false ) )
			{
				var endpos = LocalToWorld( SpritePositions[i - 1] );
				if ( StarGate.LOSVector( Gmod.Gmod.EyePos(), endpos, LocalPlayer(), 5 ) )
				{
					render.DrawSprite( endpos, 24, 24, col );
				}
			}
		}
	}
}
