using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/energy_beam.lua (Energy Beam, Copyright (C) 2011 Madman07): the travelling beam of the energy_beam entity (named ...Effect, EnergyBeam is the entity).</summary>
public sealed class EnergyBeamEffect : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "energy_beam", () => new EnergyBeamEffect() );

	static readonly MaterialRef LineB = Material( "effects/beam_blue_asgard" );
	static readonly MaterialRef LineO = Material( "effects/beam_orange" );
	static readonly MaterialRef SpriteB = Material( "effects/sprite_blue" );
	static readonly MaterialRef SpriteO = Material( "effects/sprite_orange" );

	Entity? Parent;
	int Eff;
	Vec3 StartPos;
	Vec3 EndPos;
	Vec3 Dir;
	double Speed;
	double Length;
	double Time;
	bool UpdateEnd;
	double Size;
	MaterialRef Sprite = null!;
	MaterialRef Line = null!;
	double StartTime;
	TraceRes? StargateTrace;
	TraceRes? LastStargateTrace;

	public override void Init( EffectData data )
	{
		Parent = data.GetEntity();
		Eff = (int)Math.Ceiling( data.GetMagnitude() );
		StartPos = data.GetStart();
		EndPos = StartPos;
		Dir = data.GetNormal();
		Speed = data.GetRadius() / 2.9;

		Length = 2;
		Time = CurTime();
		UpdateEnd = true;

		if ( Eff == 1 )
		{
			Size = 100;
			Sprite = SpriteO;
			Line = LineO;
		}
		else
		{
			Size = 40;
			Sprite = SpriteB;
			Line = LineB;
		}

		StartTime = Parent!.GetNetworkedInt( "StartTime", 1 ) + CurTime();

		Entity.SetRenderBounds( -10000000 * Vector( 1, 1, 1 ), 10000000 * Vector( 1, 1, 1 ) );
	}

	public override bool Think()
	{
		if ( !IsValid( Parent ) ) return false;
		if ( Length <= 1 ) { Remove(); }

		if ( ( CurTime() - Time ) > 0.03 )
		{
			Time = CurTime();
			StargateTrace = LastStargateTrace ?? StarGate.Trace.New( EndPos, Dir * Speed, new List<Entity?> { Entity, Parent } );

			if ( StartTime < CurTime() ) { UpdateStartPos(); }
			if ( UpdateEnd ) { UpdateEndPos(); }
		}
		return true;
	}

	public override void Render()
	{
		render.SetMaterial( Line );
		render.DrawBeam( StartPos, EndPos, Size, 0, 1, Color( 255, 255, 255, 255 ) );

		render.SetMaterial( Sprite );
		render.DrawSprite( StartPos, Size, Size, Color( 255, 255, 255, 255 ) );
		render.DrawSprite( EndPos, Size, Size, Color( 255, 255, 255, 255 ) );
		render.DrawSprite( StartPos, Size + 20, Size + 20, Color( 255, 255, 255, 255 ) );
		render.DrawSprite( EndPos, Size + 20, Size + 20, Color( 255, 255, 255, 255 ) );
	}

	public void UpdateEndPos()
	{
		if ( !StargateTrace!.HitSky )
		{
			if ( StargateTrace.Hit )
			{
				var dist = StargateTrace.HitPos.Distance( EndPos );
				if ( dist < Speed )
				{
					var ent = StargateTrace.Entity;

					if ( IsValid( ent ) )
					{
						var clazz = ent!.GetClass();
						if ( clazz == "shield" || clazz == "shield_core_buble" || clazz == "ship_shield" || clazz == "event_horizon" )
						{
							LastStargateTrace = StargateTrace;
						}
					}

					EndPos = StargateTrace.HitPos;
					Length = Length + dist;
				}
				else
				{
					EndPos = EndPos + Dir * Speed;
					Length = Length + Speed;
				}
			}
			else
			{
				EndPos = EndPos + Dir * Speed;
				Length = Length + Speed;
			}
		}
	}

	public void UpdateStartPos()
	{
		StartPos = StartPos + Dir * Speed;
		Length = Length - Speed;
	}
}
