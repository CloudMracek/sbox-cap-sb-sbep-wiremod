using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/avon_energy_muzzle.lua (Energy Weapon Muzzle for GarrysMod10, Copyright (C) 2007 aVoN): the glow sprite and light at the barrel.</summary>
public sealed class AvonEnergyMuzzle : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public static MaterialRef Glow = Material( " " );

	public static void Load( GmodWorld w )
	{
		Glow = StarGate.MaterialFromVMT(
			"MuzzleSprite",
			"""
			"UnLitGeneric"
			{
				"$basetexture"		"sprites/light_glow01"
				"$nocull" 1
				"$additive" 1
				"$vertexalpha" 1
				"$vertexcolor" 1
			}
			""" );
		w.RegisterEffect( "avon_energy_muzzle", () => new AvonEnergyMuzzle() );
	}

	double Size = 64;
	WireColor Color = GmodLib.Color( 255, 200, 120 );
	Vec3 Start;
	bool Draw;

	//################### Init @aVoN
	public override void Init( EffectData data )
	{
		Start = data.GetStart();
		Size = data.GetRadius(); // tonumber(data:GetRadius()) or 2 (a number is never nil)
		Entity.SetRenderBounds( Vector( 1, 1, 1 ) * Size * ( -2 ), Vector( 1, 1, 1 ) * Size * 2 );
		var color = data.GetAngles();
		if ( color != Angle( 0, 0, 0 ) )
		{
			Color = GmodLib.Color( color.P, color.Y, color.R );
		}
		var dynlight = DynamicLight( 0 );
		dynlight.Pos = Start;
		dynlight.Size = 300;
		dynlight.Decay = 300;
		dynlight.R = Color.R;
		dynlight.G = Color.G;
		dynlight.B = Color.B;
		dynlight.DieTime = CurTime() + 1;
		Draw = true;
	}

	//################### Render the effect @aVoN
	public override void Render()
	{
		render.SetMaterial( Glow );
		render.DrawSprite(
			Start,
			Size,
			Size,
			Color
		);
	}

	//################### Think @aVoN
	public override bool Think()
	{
		Size = math.Clamp( Size - 150 * FrameTime(), 0, 1337 );
		return Size > 0 && Draw;
	}
}
