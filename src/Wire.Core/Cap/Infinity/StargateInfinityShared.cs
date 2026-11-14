using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Infinity;

/// <summary>
/// lua/entities/stargate_infinity/shared.lua. ENT.Type = "anim", ENT.Base = "stargate_base". The init.lua part is in StargateInfinityInit.cs,
/// the modules in InfinityDialling.cs and Sg1WireDial.cs, the cl_init.lua part in StargateInfinityCl.cs.
/// </summary>
public partial class StargateInfinity : StargateBase
{
	public StargateInfinity()
	{
		// ENT.PrintName = "Stargate (SG1)"
		PrintName = "Stargate (Infinity)";
		Author = "aVoN, Madman07, Llapp, Rafael De Jongh, AlexALX";
		Category = "Stargate Carter Addon Pack: Gates and Rings";

		WireDebugName = "Stargate Infinity";
		// list.Set("CAP.Entity", ENT.PrintName, ENT);  (InfinityClasses.Register)

		IsNewSlowDial = true; // this gate use new slow dial (with chevron lock on symbol)

		EventHorizonData = new EventHorizonData
		{
			OpeningDelay = 1.5,
			OpenTime = 2.2,
			NNFix = 1,
			Type = "infinity",
			Kawoosh = "sg1", // not in the Lua table: inherited from the stargate_base EventHorizonData (table.Inherit)
		};

		DialSlowDelay = 2.0;

		StargateRingRotate = true;
		StargateHasSGCType = true;
		StargateTwoPoO = true;
		StargateHas9ChevSpecial = true;
	}

	/// <summary>The file level StarGate.RegisterEventHorizon("infinity", ...) call of shared.lua, made once by <see cref="InfinityClasses.Register"/>.</summary>
	public static new void RegisterEventHorizon()
	{
		StarGate.RegisterEventHorizon( "infinity", new EventHorizonType
		{
			ID = 2,
			Name = SGLanguage.GetMessage( "stargate_c_tool_21_infinity" ),
			Material = "CoS/stargate/effect_02.vmt",
			UnstableMaterial = "",
			LightColor = new EventHorizonLightColor
			{
				r = Vector( 20, 40 ),
				g = Vector( 60, 80 ),
				b = Vector( 150, 230 ),
				sync = false, // sync random (for white), will be used only first value from this table (r)
			},
			Color = Color( 255, 255, 255 ),
		} );
	}

	/// <summary>self.EntRing</summary>
	public Entity? EntRing;

	public double? GetRingAng()
	{
		if ( !IsValid( EntRing ) ) { EntRing = GetNWEntity( "EntRing" ); if ( !IsValid( EntRing ) ) return null; } // Use this trick beacause NWVars hooks not works yet...
		var angle = math.NormalizeAngle( EntRing!.GetLocalAngles().R ); // tonumber(...)
		return ( angle < 0 ) ? angle + 360 : angle;
	}
}
