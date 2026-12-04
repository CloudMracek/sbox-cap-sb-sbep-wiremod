using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/gate_enter_kawoosh.lua (Enter Gate Effect for GarrysMod10, Copyright (C) 2007 aVoN): the refracting ring when something enters the gate.</summary>
public sealed class GateEnterKawoosh : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "gate_enter_kawoosh", () => new GateEnterKawoosh() );

	public static MaterialRef Material1 = Material( "refract_ring" ); // EFFECT.Material

	double Size, StartSize, Refract;
	Entity? Parent;
	Vec3 Offset, Normal;
	bool Draw;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		if ( !StarGate.VisualsMisc( "cl_stargate_kenter" ) ) { Remove(); return; }
		Size = 10;
		StartSize = math.Clamp( data.GetScale() - Size, 0, 1337 );
		Refract = 0;
		var e = data.GetEntity();
		if ( !e!.IsValid() ) return;
		Parent = e;
		Offset = e.WorldToLocal( Entity.GetPos() );
		Draw = true;
		Normal = e.GetForward();
		// Render bounds
		var offset = Size * Vector( 1, 1, 1 ) * 50;
		Entity.SetRenderBounds( -1 * offset, offset );
	}

	//################# Think @aVoN
	public override bool Think()
	{
		// Actually the calculations how Catdaemon does it.
		Refract = Refract + FrameTime();
		Size = 20 * Math.Pow( Refract, 0.2 ) + StartSize;
		return Draw && Refract < 1;
	}

	//################# Render @aVoN
	public override void Render()
	{
		if ( Draw && Refract < 1 && IsValid( Parent ) )
		{
			var pos = Parent!.LocalToWorld( Offset );
			Material1.SetFloat( "$refractamount", math.sin( Refract * math.pi ) * 0.1 );
			render.SetMaterial( Material1 );
			render.UpdateRefractTexture();
			render.DrawQuadEasy( pos + Normal * 3, Normal, Size, Size ); // Draw from the front
			render.DrawQuadEasy( pos - Normal * 3, -1 * Normal, Size, Size ); // And from the back
		}
	}
}
