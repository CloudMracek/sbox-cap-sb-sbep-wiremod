using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/dakara_charging.lua: the rings of particles and the refracting sphere of the Dakara superweapon charging.</summary>
public sealed class DakaraCharging : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "dakara_charging", () => new DakaraCharging() );

	public static MaterialRef matBeam = Material( "Effects/blueblacklargebeam" );

	Entity? Ent;
	double End, Distance, Time, InitTime, Rel;
	double Num;
	double[] Rad = Array.Empty<double>();
	double[][][] Ang = Array.Empty<double[][]>(); // self.Ang[i][1] / [2] = {p, y}
	Vec3 Pos;
	Wire.Gmod.ParticleEmitter? Emit;

	public override void Init( EffectData data )
	{
		Ent = data.GetEntity();
		End = data.GetMagnitude(); // How long for the effect to last
		Num = data.GetScale(); // Number Of Rings
		Distance = 0;
		Time = CurTime();
		InitTime = Time; // self.Init = self.Time
		Pos = Ent!.GetPos() + Vector( 0, 0, 2400 ); //self.Ent:GetUp()*2300
		Emit = ParticleEmitter( Pos );

		Entity.SetModel( "models/zup/shields/1024_shield.mdl" ); // Model(...)
		Entity.SetPos( Pos );
		Entity.SetRenderBounds( Vector( 1, 1, 1 ) * -1000000, Vector( 1, 1, 1 ) * 1000000 );

		// GAP: Rad[Num+1] is nil in the Lua until the first Think (the Render would error); here it is 0. Arrays are 1 based like the Lua tables.
		Rad = new double[(int)Num + 2];
		Ang = new double[(int)Num + 2][][];
		//############ This is to set up the angles and radii of the rings
		for ( var i = 1; i <= Num; i++ )
		{
			Ang[i] = new double[3][];
			// Start Angles
			Ang[i][1] = new[] { math.Rand( -1, 1 ) * 180, math.Rand( -1, 1 ) * 180 }; // p, y
			// Target Angles
			Ang[i][2] = new[] { Ang[i][1][0] + math.Rand( -1, 1 ) * 90, Ang[i][1][1] + math.Rand( -1, 1 ) * 90 };
			Rad[i] = 0;
		}
	}

	public override bool Think()
	{
		if ( InitTime + End < Time ) return false;

		Time = CurTime();
		Rel = Time - InitTime;

		//############ This is the think for all the rings and radii
		for ( var i = 1; i <= Num; i++ )
		{
			if ( Ang[i][1][0] == Ang[i][2][0] ) // If the pitch reaches the target pitch the set a new one
			{
				Ang[i][2][0] = Ang[i][2][0] + math.Rand( -1, 1 ) * 180;
			}
			else
			{
				Ang[i][1][0] = math.Approach( Ang[i][1][0], Ang[i][2][0], 100 * FrameTime() );
			}

			if ( Ang[i][1][1] == Ang[i][2][1] ) // If the yaw reaches the target yaw the set a new one
			{
				Ang[i][2][1] = Ang[i][2][1] + math.Rand( -1, 1 ) * 180;
			}
			else
			{
				Ang[i][1][1] = math.Approach( Ang[i][1][1], Ang[i][2][1], 100 * FrameTime() );
			}

			Rad[i] = math.Clamp( ( 1 - 3 / Rel ), 0, 1 ) * 900 + math.sin( Rel + i ) * 150;
		}

		Rad[(int)Num + 1] = math.Clamp( ( 1 - 4 / Rel ), 0, 1 ) * 300 / 1024;

		return true;
	}

	public override void Render()
	{
		if ( StarGate.VisualsWeapons( "cl_dakara_refract" ) )
		{
			var mat = Matrix();
			mat.Scale( Vector( 1, 1, 1 ) * Rad[(int)Num + 1] * 6 );
			Entity.EnableMatrix( "RenderMultiply", mat );
			Entity.DrawModel();
		}

		if ( !StarGate.VisualsWeapons( "cl_dakara_rings" ) ) return;

		for ( var i = 1; i <= Num; i++ )
		{
			render.SetMaterial( matBeam );
			render.StartBeam( 20 );

			var up = Angle( Ang[i][1][0], Ang[i][1][1], 0 ).Up();
			var ri = Angle( Ang[i][1][0], Ang[i][1][1], 0 ).Right();
			var point = ri * Rad[i];
			EmitPart( point );

			render.AddBeam( Pos + point, 32, 1, GmodLib.Color( 255, 255, 255, 255 ) );

			for ( var k = 1; k <= 18; k++ )
			{
				var Angle = k * math.pi / 9;
				point = ( math.cos( Angle ) * ri + math.sin( Angle ) * up ) * Rad[i];
				EmitPart( point );

				render.AddBeam( Pos + point, 32, 1, GmodLib.Color( 255, 255, 255, 255 ) );
			}

			render.AddBeam( Pos + ri * Rad[i], 32, 1, GmodLib.Color( 255, 255, 255, 255 ) );
			render.EndBeam();
		}
	}

	public void EmitPart( Vec3 pos )
	{
		var part = Emit!.Add( "particle/MultiPurpose02", Pos + pos );

		if ( part != null )
		{
			part.SetVelocity( Vector( 0, 0, 0 ) );
			part.SetDieTime( 2 );
			part.SetStartSize( 15 );
			part.SetEndSize( 0 );
			part.SetStartAlpha( 255 );
			part.SetEndAlpha( 0 );
			part.SetGravity( -1 * pos );
			part.SetColor( 150, 150, 255 ); // (150,150,255,255): the 4th argument is ignored
		}
	}
}
