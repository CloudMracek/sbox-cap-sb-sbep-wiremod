using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Effects;

/// <summary>lua/effects/warpcore_breach/init.lua (Spacebuild): a blue fireball with a shockwave ring that expands for 7.6 seconds.</summary>
public sealed class WarpcoreBreach : EffectBase
{
	public static void Load( GmodWorld w )
	{
		matRefraction = Material( "refract_ring" ); // local matRefraction = Material( "refract_ring" )

		// local tMats = {}
		tMats = new Dictionary<string, MaterialRef>();

		tMats["Glow1"] = Material( "sprites/light_glow02" );
		//tMats.Glow1 = Material("models/roller/rollermine_glow")
		tMats["Glow2"] = Material( "sprites/yellowflare" );
		tMats["Glow3"] = Material( "sprites/redglow2" );

		foreach ( var mat in tMats.Values )
		{
			mat.SetInt( "$spriterendermode", 9 );
			mat.SetInt( "$ignorez", 1 );
			mat.SetInt( "$illumfactor", 8 );
		}

		w.RegisterEffect( "warpcore_breach", () => new WarpcoreBreach() );
	}

	static MaterialRef matRefraction = null!;
	static Dictionary<string, MaterialRef> tMats = null!;

	// the fields of the EFFECT table
	Vec3 Position;
	double TimeLeft;
	double GAlpha;
	double GSize;
	double CloudHeight;
	double Refract;
	double Size;
	double SplodeDist;
	double BlastSpeed;
	double lastThink;
	double MinSplodeTime;
	double MaxSplodeTime;
	Vec3 GroundPos;
	List<object?> smokeparticles = new();
	Wire.Gmod.ParticleEmitter Emitter = null!;
	Vec3 vecang;

	/*---------------------------------------------------------
	   Init( data table )
	---------------------------------------------------------*/
	public override void Init( EffectData data )
	{

		Position = data.GetOrigin();
		Position = new Vec3( Position.X, Position.Y, Position.Z + 4 ); // self.Position.z = self.Position.z + 4
		TimeLeft = CurTime() + 7.6;
		GAlpha = 254;
		GSize = 100;
		CloudHeight = data.GetScale();

		Refract = 0;
		Size = 24;
		if ( render.GetDXLevel() <= 81 )
		{
			matRefraction = Material( "effects/strider_pinch_dudv" );
		}

		SplodeDist = 700;
		BlastSpeed = 3500;
		lastThink = 0;
		MinSplodeTime = CurTime() + CloudHeight / BlastSpeed;
		MaxSplodeTime = CurTime() + 6;
		GroundPos = Position - new Vec3( 0, 0, CloudHeight );

		var Pos = Position;


		smokeparticles = new();
		Emitter = ParticleEmitter( Pos );

		//moving fire plumes
		for ( var i = 1; i <= math.ceil( 26 ); i++ )
		{

			var vecang = VectorRand() * 8;
			var spawnpos = Pos + 64 * vecang;

			for ( var k = 5; k <= 26; k++ )
			{
				var particle = Emitter.Add( "particles/flamelet" + math.random( 1, 5 ), spawnpos - vecang * 9 * k );
				particle.SetVelocity( vecang * math.Rand( -80, -100 ) );
				particle.SetDieTime( math.Rand( 8, 16 ) );
				particle.SetStartAlpha( math.Rand( 230, 250 ) );
				particle.SetStartSize( k * math.Rand( 13, 15 ) );
				particle.SetEndSize( k * math.Rand( 17, 19 ) );
				particle.SetRoll( math.Rand( 20, 80 ) );
				particle.SetRollDelta( math.random( -1, 1 ) );
				particle.SetColor( 20, math.random( 20, 60 ), math.random( 100, 255 ) );
			}

		}

		//central fire plumes
		for ( var i = 1; i <= math.ceil( 26 ); i++ )
		{

			var vecang = VectorRand() * 8;
			var spawnpos = Pos + 256 * vecang;

			for ( var k = 5; k <= 26; k++ )
			{
				var particle = Emitter.Add( "particles/flamelet" + math.random( 1, 5 ), spawnpos - vecang * 9 * k );
				particle.SetVelocity( vecang * math.Rand( 2, 3 ) );
				particle.SetDieTime( math.Rand( 4, 12 ) );
				particle.SetStartAlpha( math.Rand( 230, 250 ) );
				particle.SetStartSize( k * math.Rand( 13, 15 ) );
				particle.SetEndSize( k * math.Rand( 17, 19 ) );
				particle.SetRoll( math.Rand( 20, 80 ) );
				particle.SetRollDelta( math.random( -1, 1 ) );
				particle.SetColor( 100, math.random( 100, 128 ), math.random( 230, 255 ) );
			}

		}
		this.vecang = VectorRand();



	}

	/*---------------------------------------------------------
	   THINK
	---------------------------------------------------------*/
	public override bool Think()
	{




		var Pos = Position;
		var timeleft = TimeLeft - CurTime();
		if ( timeleft > 0 )
		{
			var ftime = FrameTime();

			GAlpha = GAlpha - 10.5 * ftime;
			GSize = GSize - 0.12 * timeleft * ftime;

			Size = Size + 1200 * ftime;
			Refract = Refract + 1.3 * ftime;

			//shock ring
			if ( Size < 8000 )
			{
				var spawndist = Size;
				var NumPuffs = spawndist / 80;


				var ang = vecang.Angle();
				for ( var i = 1; i <= NumPuffs; i++ )
				{


					ang = ang.RotateAroundAxis( ang.Up(), (360 / NumPuffs) );
					var newang = ang.Forward();
					var spawnpos = (Pos + (newang * spawndist));
					var particle = Emitter.Add( "particles/flamelet" + math.random( 1, 5 ), spawnpos );
					//			particle:SetVelocity(vecang*math.Rand(2,3))
					particle.SetVelocity( new Vec3( 0, 0, 0 ) );
					particle.SetDieTime( 2 );
					particle.SetStartAlpha( math.Rand( 230, 250 ) );
					particle.SetStartSize( 20 * math.Rand( 13, 15 ) );
					particle.SetEndSize( math.Rand( 17, 19 ) );
					particle.SetRoll( math.Rand( 20, 80 ) );
					particle.SetRollDelta( math.random( -1, 1 ) );
					particle.SetColor( 20, math.random( 20, 60 ), math.random( 100, 255 ) );
				}
			}


			return true;
		}
		else
		{
			Emitter.Finish();
			return false;
		}

	}

	/*---------------------------------------------------------
	   Draw the effect
	---------------------------------------------------------*/
	public override void Render()
	{

		var startpos = Position;

		//Base glow
		render.SetMaterial( tMats["Glow3"] );
		render.DrawSprite( startpos, 400 * GSize, 90 * GSize, Color( 80, math.random( 80, 90 ), math.random( 230, 255 ), GAlpha ) );
		render.DrawSprite( startpos, 70 * GSize, 280 * GSize, Color( 80, math.random( 80, 90 ), math.random( 240, 255 ), 0.7 * GAlpha ) );
		//shockwave
		if ( Size < 32768 )
		{

			var Distance = Gmod.Gmod.EyePos().Distance( GetPos() );
			var Pos = GetPos() + (Gmod.Gmod.EyePos() - GetPos()).GetNormalized() * Distance * Math.Pow( Refract, 0.3 ) * 0.8;

			matRefraction.SetFloat( "$refractamount", math.sin( Refract * math.pi ) * 0.1 );
			render.SetMaterial( matRefraction );
			render.UpdateRefractTexture();
			render.DrawSprite( Pos, Size, Size, Color( 255, 255, 255, 255 ) ); // the Lua passes no colour: the default is white

		}


	}
}
