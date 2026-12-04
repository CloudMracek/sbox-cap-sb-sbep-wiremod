using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/tampered_zpm_nuke.lua: the shock ring and refracting sprite of a tampered ZPM exploding (the rings are only computed, like in the original).</summary>
public sealed class TamperedZpmNuke : EffectBase
{
	public static MaterialRef matRefraction = Material( "refract_ring" );

	public static void Load( GmodWorld w )
	{
		matRefraction.SetInt( "$noclull", 1 );
		w.RegisterEffect( "tampered_zpm_nuke", () => new TamperedZpmNuke() );
	}

	Vec3 StartPos;
	double Scale, InitTime, Time, Relative;
	Ang[] Aim = Array.Empty<Ang>();
	PixVis? Vis;
	Wire.Gmod.ParticleEmitter? Emitter;

	public override void Init( EffectData data )
	{
		StartPos = data.GetOrigin();
		Scale = data.GetMagnitude() / 100;
		InitTime = CurTime(); // self.Init = CurTime()
		Aim = new[] { Angle( 90, 0, 0 ), data.GetAngles() };
		Time = InitTime;
		Relative = 0;
		Vis = util.GetPixelVisibleHandle();
		Emitter = ParticleEmitter( StartPos );

		Entity.SetModel( "models/zup/shields/1024_shield.mdl" ); // Model(...)
		Entity.SetPos( StartPos );
		Entity.SetRenderBounds( -1 * Vector( 1, 1, 1 ) * 100000, Vector( 1, 1, 1 ) * 100000 );
	}

	public override bool Think()
	{
		Time = CurTime();
		Relative = Time - InitTime;
		if ( Relative > 25 ) return false;
		if ( !StarGate.VisualsWeapons( "cl_gate_nuke_rings" ) ) return true;
		if ( Relative < 10 )
		{
			var num = Relative * 25;
			foreach ( var ang in Aim )
			{
				var fw = ang.Up();
				var ri = ang.Right();
				var spawn = new List<Vec3>();
				for ( var i = 1; i <= num; i++ )
				{
					var Ang = i * math.pi * 2 / num;
					spawn.Add( StartPos + Relative * 1000 * Scale * ( math.sin( Ang ) * ri + math.cos( Ang ) * fw ) );
				}
				var CannotSpawn = Array.Empty<bool>();
				var draw = StarGate.VisualsWeapons( "cl_gate_nuke_shieldrings" );
				if ( draw )
				{
					CannotSpawn = StarGate.ArePointsInsideAShield( spawn.ToArray() ); // (spawn, 200): the Lua function takes the points only
				}
			}
		}
		return true;
	}

	public override void Render()
	{
		var size = 30 - Relative;
		var a = math.Clamp( ( 25 - Relative ) * 12, 0, 255 );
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
