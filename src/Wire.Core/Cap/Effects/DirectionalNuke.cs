using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/directional_nuke.lua: the refracting shock sprite of the directional nuke (most of the original is commented out).</summary>
public sealed class DirectionalNuke : EffectBase
{
	public static MaterialRef matRefraction = Material( "refract_ring" );

	public static void Load( GmodWorld w )
	{
		matRefraction.SetInt( "$noclull", 1 );
		w.RegisterEffect( "directional_nuke", () => new DirectionalNuke() );
	}

	Entity? Ent;
	double Scale, InitTime, Time, Relative;
	Vec3 StartPos;

	public override void Init( EffectData data )
	{
		// self.StartPos 	= data:GetOrigin()
		Ent = data.GetEntity();
		Scale = 10;

		var b = Ent!.GetAttachment( Ent.LookupAttachment( "Front" ) );
		if ( b == null ) return; // if(not (b and b.Pos)) then return end

		StartPos = b.Pos;
		InitTime = CurTime(); // self.Init = CurTime()
		// self.Aim	= {Angle(90, 0, 0), data:GetAngles()}
		Time = InitTime;
		Relative = 0;
		// self.Vis	= util.GetPixelVisibleHandle()
		// self.Emitter = ParticleEmitter(self.StartPos)

		// self.Entity:SetModel(Model("models/zup/shields/1024_shield.mdl"))
		// self.Entity:SetPos(self.StartPos)
		// self.Entity:SetRenderBounds(-1*Vector(1,1,1)*100000,Vector(1,1,1)*100000)
	}

	public override bool Think()
	{
		Time = CurTime();
		Relative = Time - InitTime;
		// the rest of the Lua Think is commented out; it returns nothing (nil), so the effect ends at once ("damn you madman with true it never remove it" is in destiny_launch)
		return false;
	}

	public override void Render()
	{
		// local size = 30-self.Relative
		// local a = math.Clamp((25-self.Relative)*12, 0, 255)
		if ( Relative < 24 ) // Mostly TetaBonitas
		{
			var eye = EyePos();
			var Distance = eye.Distance( StartPos );
			var Pos = StartPos + ( eye - StartPos ).GetNormalized() * math.sin( Relative / 2 ) * 1.1 * Distance;
			matRefraction.SetFloat( "$refractamount", math.sin( Relative / 2 ) * 0.2 );

			render.SetMaterial( matRefraction );
			render.UpdateRefractTexture();
			render.DrawSprite( Pos, Relative * 1000 * Scale, Relative * 1000 * Scale );
		}
	}
}
