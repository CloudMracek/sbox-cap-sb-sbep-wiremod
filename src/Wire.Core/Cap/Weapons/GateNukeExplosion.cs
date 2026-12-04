using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>lua/effects/gate_nuke_explosion.lua: the glow, the refraction rings, the smoke and the expanding rings of the gate nuke.</summary>
public sealed class GateNukeExplosion : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end

	static readonly MaterialRef matRefraction = Material( "refract_ring" );

	static readonly MaterialRef Glow1 = Material( "particle/light01" );
	static readonly MaterialRef Glow2 = StarGate.MaterialFromVMT(
		"GateNukeExpL",
		"""
		"UnLitGeneric"
		{
			"$basetexture"		"sprites/light_glow03"
			"$spriteorientation" "vp_parallel"
			"$spriteorigin" "[ 0.50 0.50 ]"
			"$additive" 1
			"$spriterendermode" 9
			"$ignorez" 1
			"$illumfactor" 10
		}
		""" );
	static readonly MaterialRef Glow3 = StarGate.MaterialFromVMT(
		"GateNukeExpB",
		"""
		"UnLitGeneric"
		{
			"$basetexture"		"sprites/blueglow1"
			"$spriteorientation" "vp_parallel"
			"$spriteorigin" "[ 0.50 0.50 ]"
			"$additive" 1
			"$spriterendermode" 9
			"$ignorez" 1
			"$illumfactor" 10
		}
		""" );
	static readonly MaterialRef Glow4 = Material( "sprites/light_ignorez" );

	public static void Load( GmodWorld w )
	{
		matRefraction.SetInt( "$noclull", 1 );
		foreach ( var k in new[] { Glow1, Glow2, Glow3, Glow4 } )
		{
			k.SetInt( "$additive", 1 );
			k.SetInt( "$spriterendermode", 9 );
			k.SetInt( "$ignorez", 1 );
			k.SetInt( "$illumfactor", 10 );
		}
		w.RegisterEffect( "gate_nuke_explosion", () => new GateNukeExplosion() );
	}

	Vec3 StartPos;
	double Scale, InitTime, Time, Relative; // InitTime is self.Init of the Lua (EFFECT:Init is the method of the same name)
	Ang[] Aim = Array.Empty<Ang>();
	PixVis? Vis;
	Wire.Gmod.ParticleEmitter? Emitter;

	public override void Init( EffectData data )
	{
		StartPos = data.GetOrigin();
		Scale = data.GetMagnitude() / 100;
		InitTime = CurTime();
		Aim = new[] { Angle( 90, 0, 0 ), data.GetAngles() };
		Time = InitTime;
		Relative = 0;
		Vis = util.GetPixelVisibleHandle();
		Emitter = Wire.Gmod.Gmod.ParticleEmitter( StartPos );

		if ( Emitter == null ) { Remove(); return; }

		Entity.SetModel( "models/zup/shields/1024_shield.mdl" ); // Model(path)
		Entity.SetPos( StartPos );
		Entity.SetRenderBounds( -1 * Vector( 1, 1, 1 ) * 100000, Vector( 1, 1, 1 ) * 100000 );

		if ( StarGate.VisualsWeapons( "cl_gate_nuke_plasma" ) )
		{
			var fx = new EffectData();
			fx.SetOrigin( StartPos );
			fx.SetMagnitude( Scale );
			util.Effect( "Gate_Nuke_Explosion_Bits", fx );
		}

		for ( int i = 1; i <= 40 * Scale; i++ )
		{
			var vec = Vector( math.Rand( -32, 32 ), math.Rand( -32, 32 ), math.Rand( -18, 18 ) ).GetNormalized();
			var part = Emitter.Add( "particle/Explode" + math.random( 1, 2 ), StartPos + vec * math.Rand( 250, 690 ) * Scale );

			part.SetVelocity( math.Rand( 30, 33 ) * vec * Scale );
			part.SetDieTime( 20 );
			part.SetStartAlpha( math.Rand( 230, 250 ) );
			part.SetStartSize( math.Rand( 130, 190 ) * Scale );
			part.SetEndSize( math.Rand( 310, 450 ) * Scale );
			part.SetRoll( math.Rand( 480, 540 ) );
			part.SetRollDelta( math.Rand( -1, 1 ) );
			part.SetColor( math.random( 100, 200 ), math.random( 50, 150 ), 255 );
			//part:VelocityDecay(true)
		}

		for ( int i = 1; i <= 10; i++ )
		{
			var vec = VectorRand();
			var spawnpos = StartPos + 256 * vec * Scale;

			for ( int k = 5; k <= 26; k++ )
			{
				var part = Emitter.Add( "particle/Explode" + math.random( 1, 2 ), spawnpos - vec * 50 * k * Scale );

				part.SetVelocity( Vector( 0, 0, 0 ) );
				part.SetDieTime( 20 );
				part.SetStartAlpha( math.Rand( 230, 250 ) );
				part.SetEndAlpha( 0 );
				part.SetStartSize( Math.Pow( ( 31 - k ) * math.Rand( 3, 4 ), 1.2 ) * Scale );
				part.SetEndSize( Math.Pow( ( 31 - k ) * math.Rand( 5, 6 ), 1.2 ) * Scale );
				part.SetRoll( math.Rand( 20, 80 ) );
				part.SetRollDelta( math.random( -1, 1 ) );
				part.SetColor( math.random( 100, 200 ), math.random( 50, 150 ), 255 );
				//part:VelocityDecay(true)
			}
		}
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

				for ( int i = 1; i <= num; i++ )
				{
					var Ang = i * Math.PI * 2 / num;
					spawn.Add( StartPos + Relative * 1000 * Scale * ( Math.Sin( Ang ) * ri + Math.Cos( Ang ) * fw ) );
				}

				var CannotSpawn = Array.Empty<bool>();
				var draw = StarGate.VisualsWeapons( "cl_gate_nuke_shieldrings" );

				if ( draw )
				{
					CannotSpawn = StarGate.ArePointsInsideAShield( spawn.ToArray() ); // (spawn, 200): the Lua function takes the points only
				}

				for ( int i = 1; i <= num; i++ )
				{
					if ( ( !draw ) || ( draw && ( !CannotSpawn[i - 1] ) ) )
					{
						var part = Emitter!.Add( "particle/Explode" + math.random( 1, 2 ), spawn[i - 1] );

						part.SetVelocity( Vector( 0, 0, 0 ) );
						part.SetDieTime( 0.5 );
						part.SetStartAlpha( 255 );
						part.SetEndAlpha( 0 );
						part.SetStartSize( math.random( 600, 680 ) * Scale );
						part.SetEndSize( math.random( 520, 600 ) * Scale );
						part.SetRoll( math.Rand( 20, 80 ) );
						part.SetRollDelta( math.random( -1, 1 ) );
						part.SetColor( math.random( 100, 200 ), math.random( 100, 200 ), 255 );
					}
				}
			}
		}
		return true;
	}

	public override void Render()
	{
		var size = 30 - Relative;
		var a = math.Clamp( ( 25 - Relative ) * 12, 0, 255 );

		if ( Relative < 5 )
		{
			size = Relative * 4000 * Scale / 1024;
			var mat = new Wire.Gmod.Matrix();
			mat.Scale( Vector( 1, 1, 1 ) * size );
			Entity.EnableMatrix( "RenderMultiply", mat );
			Entity.SetColor( Color( 255, 255, 255, 255 ) );
			Entity.DrawModel();
		}

		if ( util.PixelVisible( StartPos, 400 * size * Scale, Vis! ) > 0 )
		{
			render.SetMaterial( Glow1 ); // All three of these are various levels of glow
			render.DrawSprite( StartPos, size * 400 * Scale, size * 240 * Scale, Color( 255, 255, 255, a ) );

			render.SetMaterial( Glow2 );
			render.DrawSprite( StartPos, size * 150 * Scale, size * 100 * Scale, Color( 255, 255, 255, a ) );

			render.SetMaterial( Glow3 );
			render.DrawSprite( StartPos, 200 * size * Scale, 400 * size * Scale, Color( 150, 150, 255, a / 1.5 ) );
			render.DrawSprite( StartPos, 400 * size * Scale, 200 * size * Scale, Color( 150, 150, 255, a ) );
		}

		if ( Relative < 3 ) // Mostly TetaBonitas
		{
			var eye = EyePos();
			var Distance = eye.Distance( StartPos );
			var Pos = StartPos + ( eye - StartPos ).GetNormalized() * Math.Sin( Relative / 2 ) * 1.1 * Distance;
			matRefraction.SetFloat( "$refractamount", Math.Sin( Relative / 2 ) * 0.2 );
			render.SetMaterial( matRefraction );
			render.UpdateRefractTexture();
			render.DrawSprite( Pos, Relative * 1000 * Scale, Relative * 1000 * Scale );
		}

		if ( Relative < 5 )
		{
			matRefraction.SetFloat( "$refractamount", ( 5 - Relative ) * 0.4 );
			render.UpdateRefractTexture();
			render.SetMaterial( matRefraction );
			size = ( Relative * 6000 + 1000 ) * Scale;
			render.DrawQuadEasy( StartPos, Vector( 0, 0, 1 ), size, size );
			render.DrawQuadEasy( StartPos, Aim[1].Forward(), size, size );
		}

		if ( Relative < 2 )
		{
			render.SetMaterial( Glow4 );
			render.DrawSprite( StartPos, 1000000, 1000000, Color( 255, 255, 255, ( 2 - Relative ) * 125 * Scale ) );
		}
	}
}
