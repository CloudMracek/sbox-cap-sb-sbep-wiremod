using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/shield_core_hit.lua (Stargate Shield for GarrysMod10, Copyright (C) 2007 aVoN): the refracting ring and the glow where the shield core was hit.</summary>
public sealed class ShieldCoreHit : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialCopy==nil) then return end
	public static MaterialRef Material1 = Material( " " );
	public static MaterialRef Material2 = Material( " " );

	public static void Load( GmodWorld w )
	{
		Material1 = StarGate.MaterialCopy( "ShieldRefract", "refract_ring" );
		Material2 = StarGate.MaterialCopy( "ShieldGlow", "models/roller/rollermine_glow" );
		w.RegisterEffect( "shield_core_hit", () => new ShieldCoreHit() );
	}

	double StartSize, Size, AdditionalSize, Alpha, Refract;
	Vec3 Normal;
	WireColor Col;
	Vec3 Offset;
	bool DrawRadius, DrawEffect;
	bool Draw;
	Entity? Parent;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		StartSize = math.random( 20, 40 );
		Size = StartSize;
		AdditionalSize = math.Clamp( data.GetScale() * 6, 0, 100 );
		Alpha = math.Clamp( AdditionalSize / 40, 0.7, 1 );
		Refract = 0;
		Normal = data.GetNormal();
		var e = data.GetEntity();
		if ( !IsValid( e ) ) return;
		var col = e!.GetNetworkedVector( "Col", Vector( 170, 185, 255 ) );
		Col = GmodLib.Color( col.X, col.Y, col.Z );
		var pos = data.GetOrigin();
		Offset = pos - e.GetPos();
		DrawRadius = StarGate.VisualsMisc( "cl_shield_hitradius" );
		DrawEffect = StarGate.VisualsMisc( "cl_shield_hiteffect" );
		if ( StarGate.VisualsMisc( "cl_shield_dynlights" ) )
		{
			var dynlight = DynamicLight( 0 );
			dynlight.Pos = pos;
			dynlight.Size = 300;
			dynlight.Decay = 300;
			dynlight.R = Col.R;
			dynlight.G = Col.G;
			dynlight.B = Col.B;
			dynlight.DieTime = CurTime() + 1;
		}
		if ( !( DrawRadius || DrawEffect ) ) return;
		Draw = true;
		Parent = e;
		var offset = Size * Vector( 1, 1, 1 ) * 10;
		Entity.SetRenderBounds( -1 * offset, offset );
	}

	//################# Think @aVoN
	public override bool Think()
	{
		// Actually the calculations how Catdaemon does it.
		Refract = Refract + 2 * FrameTime();
		if ( Refract > 1 )
		{
			Alpha = Alpha - FrameTime();
		}
		Size = 2 * StartSize * Math.Pow( Refract, 0.2 ) + AdditionalSize;
		return Draw && Alpha > 0;
	}

	//################# Render @aVoN
	public override void Render()
	{
		// Catdaemon, when you read this: You are free to use this method on your shields too. This really looks better
		// The "refract" effect like on catdaemons cool shield
		if ( !( Parent != null && Parent.IsValid() ) ) Draw = false;
		if ( !Draw ) return;
		Entity.SetPos( Offset + Parent!.GetPos() ); // Instead of parenting (look in Init why I'm doing it)
		if ( Refract < 1 )
		{
			if ( DrawRadius )
			{
				Material1.SetFloat( "$alpha", Alpha );
				Material1.SetFloat( "$refractamount", math.sin( Refract * math.pi ) * 0.1 );
				render.SetMaterial( Material1 );
				render.UpdateRefractTexture();
				render.DrawQuadEasy( Entity.GetPos(), Normal, Size, Size ); // Draw from the front
				render.DrawQuadEasy( Entity.GetPos(), -1 * Normal, Size, Size ); // And from the back
			}
		}
		//The glow effect
		if ( DrawEffect )
		{
			Material2.SetVector( "$color", Vector( Col.R / 255.0, Col.G / 255.0, Col.B / 255.0 ) );
			Material2.SetFloat( "$alpha", math.Clamp( Alpha, 0, 1 ) );
			render.SetMaterial( Material2 );
			var hitsize = Size * 2;
			render.DrawQuadEasy( Entity.GetPos(), Normal, hitsize, hitsize ); // Draw from the front
			render.DrawQuadEasy( Entity.GetPos(), -1 * Normal, hitsize, hitsize ); // And from the back
		}
	}
}
