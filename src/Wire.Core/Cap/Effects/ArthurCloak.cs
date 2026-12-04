using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/arthur_cloak.lua (Sodan Cloak Refract Effect for GarrysMod10, Copyright (C) 2007 jdm): the refracting sprite when the cloak is switched on.</summary>
public sealed class ArthurCloak : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "arthur_cloak", () => new ArthurCloak() );

	public static MaterialRef Material1 = Material( "effects/strider_bulge_dudv" ); // EFFECT.Material

	Entity? Parent;
	double Created, LifeTime;

	//################### Init  @jdm
	public override void Init( EffectData data )
	{
		var e = data.GetEntity();
		//if(IsValid(e)) then self.Entity:SetParent(e) end; -- Instead of "parenting" we make it move with the player (hopefully fixes multiplayer bug where the cloaking player cant see the effect on himself)
		Parent = e;
		Created = CurTime();
		LifeTime = 1.7;
		// Makes it always rendered @aVoN
		var offset = 500 * Vector( 1, 1, 1 );
		Entity.SetRenderBounds( -1 * offset, offset );
	}

	//################### Think @jdm
	public override bool Think()
	{
		return CurTime() - Created < LifeTime;
	}

	//################### Draw @jdm
	public override void Render()
	{
		if ( !IsValid( Parent ) ) return;
		var multiply = ( CurTime() - Created ) / LifeTime;
		if ( multiply > 0 )
		{
			if ( Parent!.IsNPC() )
			{
				Entity.SetPos( Parent.GetPos() );
			}
			else
			{
				Entity.SetPos( Parent.GetShootPos() + Parent.GetAimVector() * 10 );
			}
			var size = 280 + 200 * ( 1 - multiply );
			Material1.SetFloat( "$refractamount", math.sin( multiply * math.pi ) * 0.16 );
			render.SetMaterial( Material1 );
			render.UpdateRefractTexture();
			render.DrawSprite( Entity.GetPos(), size * 0.5, size );
		}
	}
}
