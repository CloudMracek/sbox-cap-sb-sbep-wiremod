using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Sg1;

/// <summary>
/// lua/entities/stargate_sg1/shared.lua. ENT.Type = "anim", ENT.Base = "stargate_base". The init.lua part is in StargateSg1Init.cs,
/// the modules in Sg1Dialling.cs and Sg1WireDial.cs, the cl_init.lua part in StargateSg1Cl.cs.
/// </summary>
public partial class StargateSg1 : StargateBase
{
	public StargateSg1()
	{
		// ENT.PrintName = "Stargate (SG1)"
		PrintName = "Stargate (SG1)";
		Author = "aVoN, Madman07, Llapp, Rafael De Jongh, AlexALX";
		Category = "Stargate Carter Addon Pack: Gates and Rings";

		WireDebugName = "Stargate SG1";
		// list.Set("CAP.Entity", ENT.PrintName, ENT);  (Sg1Classes.Register)

		IsNewSlowDial = true; // this gate use new slow dial (with chevron lock on symbol)

		EventHorizonData = new EventHorizonData
		{
			OpeningDelay = 1.5,
			OpenTime = 2.2,
			Type = "sg1", // not in the Lua table: inherited from the stargate_base EventHorizonData (table.Inherit)
			Kawoosh = "sg1",
			NNFix = 1,
		};

		DialSlowDelay = 2.0;

		StargateRingRotate = true;
		StargateHasSGCType = true;
		StargateTwoPoO = true;
		StargateHas9ChevSpecial = true;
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
