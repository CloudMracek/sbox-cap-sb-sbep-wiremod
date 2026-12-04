using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/energy_muzzle_asuran.lua (Energy Muzzle Effect for GarrysMod10, Copyright (C) 2007 aVoN): the glow at the muzzle of an asuran weapon.</summary>
public sealed class EnergyMuzzleAsuran : EffectBase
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
		w.RegisterEffect( "energy_muzzle_asuran", () => new EnergyMuzzleAsuran() );
	}

	public double Size = 64;
	public WireColor Color = GmodLib.Color( 255, 200, 120 );
	Entity? Parent;
	new bool Draw;

	//################### Init @aVoN
	public override void Init( EffectData data )
	{
		Parent = data.GetEntity();
		if ( !IsValid( Parent ) ) return;
		Entity.SetParent( Parent );
		var radius = data.GetRadius(); // tonumber(data:GetRadius()) or 1
		if ( radius > 1 )
		{
			Size = radius;
		}
		Entity.SetRenderBounds( Vector( 1, 1, 1 ) * Size * ( -2 ), Vector( 1, 1, 1 ) * Size * 2 );
		var color = data.GetAngles();
		if ( color != Angle( 0, 0, 0 ) )
		{
			Color = GmodLib.Color( 119, 176, 255, 215 );
		}
		// ######################## Dynamic light
		// Gets the visual-setting's name according to the weapon.
		var e = Parent!;
		string? cls = e.GetClass();
		if ( e.IsPlayer() ) e = e.GetActiveWeapon()!;
		if ( IsValid( e ) ) cls = e.GetClass().Replace( "weapon_", "" ); // class = e:GetClass():gsub("weapon_","")
		if ( cls == "staff_weapon_glider" ) cls = "staff"; // Damn workaround!
		if ( StarGate.VisualsWeapons( "cl_" + ( cls ?? "" ) + "_dynlights" ) )
		{
			var dynlight = DynamicLight( 0 );
			dynlight.Pos = data.GetOrigin();
			dynlight.Size = 300;
			dynlight.Decay = 300;
			dynlight.R = Color.R;
			dynlight.G = Color.G;
			dynlight.B = Color.B;
			dynlight.DieTime = CurTime() + 1;
		}
		Draw = true;
	}

	//################### Render the effect @aVoN
	public override void Render()
	{
		if ( !IsValid( Parent ) ) return;
		var start = Parent!.GetPos();
		if ( Parent.IsPlayer() || Parent.IsNPC() ) // if(self.Parent.GetShootPos) then
		{
			start = Parent.GetShootPos();
		}
		Entity? viewmodel = null;
		if ( Parent == LocalPlayer() )
		{
			viewmodel = Parent.GetViewModel();
		}
		else
		{
			if ( Parent.IsPlayer() || Parent.IsNPC() ) // if(self.Parent.GetActiveWeapon) then
			{
				viewmodel = Parent.GetActiveWeapon();
			}
		}
		if ( !IsValid( viewmodel ) ) return;
		var attach = viewmodel!.GetAttachment( 1 );
		if ( attach == null ) return;
		start = attach.Pos;
		render.SetMaterial( Glow );
		render.DrawSprite(
			start,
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
