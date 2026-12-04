using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/com_device_light.lua (Comunication Device Light, Copyright (C) 2011 Madman07): the white flash of the screen of the player who used the device.</summary>
public sealed class ComDeviceLight : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "com_device_light", () => new ComDeviceLight() );

	Entity? Parent;
	double Alpha;

	public override void Init( EffectData data )
	{
		Parent = data.GetEntity();
		Alpha = 1;
	}

	public override bool Think()
	{
		if ( Alpha < 0.1 ) return false;
		else return true;
	}

	public override void Render()
	{
		if ( !IsValid( Parent ) ) return;
		Alpha = Alpha - Alpha / 15;

		if ( LocalPlayer() == Parent )
		{
			DrawColorModify( new Dictionary<string, double>
			{
				["$pp_colour_addr"] = Alpha,
				["$pp_colour_addg"] = Alpha,
				["$pp_colour_addb"] = Alpha,
				["$pp_colour_brightness"] = 0,
				["$pp_colour_contrast"] = 1,
				["$pp_colour_colour"] = 1,
				["$pp_colour_mulr"] = 0,
				["$pp_colour_mulg"] = 0,
				["$pp_colour_mulb"] = 0,
			} );
		}
	}
}
