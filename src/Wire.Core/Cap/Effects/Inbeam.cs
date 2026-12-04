using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/inbeam.lua: the charge up, main beam and fade out of the gate overloader beam (the overloader is the Parent).</summary>
public sealed class Inbeam : EffectBase
{
	public static void Load( GmodWorld w )
	{
		matRefraction.SetInt( "$nocull", 1 ); // This is so it draws from both sides
		w.RegisterEffect( "inbeam", () => new Inbeam() );
	}

	static readonly MaterialRef matBulge = Material( "Effects/strider_bulge_dudv" );
	static readonly MaterialRef matDistortBeam = Material( "models/shadertest/predator" );
	static readonly MaterialRef matRefraction = Material( "refract_ring" );
	static readonly MaterialRef matBlueBeam = Material( "Effects/blueblacklargebeam" );
	static readonly MaterialRef glowMaterial = Material( "sprites/portalglow" );

	// GAP: the Lua passes the undefined global "Alpha" (nil) as the alpha of Color(50,50,255,Alpha), which GMod makes 255
	const double Alpha = 255;

	Wire.Cap.Weapons.GateOverloader? EntityO;
	Entity? EntityG;
	Vec3? StartPos;
	Vec3 EndPos;
	Vec3 Dir;
	Vec3? AimVector;
	double InitTime; // self.Init = CurTime() (renamed: it would hide the Init function)
	double Time;
	double Rad;
	double Rel;
	int State;
	Wire.Gmod.ParticleEmitter? Emit;
	double GlowSize;

	public override void Init( EffectData data )
	{
		EntityO = data.GetEntity() as Wire.Cap.Weapons.GateOverloader; // Give the overloader that is firing
		if ( !IsValid( EntityO ) ) return;
		EntityG = EntityO!.GetLocalGate();
		StartPos = StarGate.GetEntityCentre( EntityG );
		EndPos = Vector( 0, 0, 0 );
		Dir = Vector( 0, 0, 0 );
		AimVector = Vector( 0, 0, 0 );
		InitTime = CurTime();
		Time = InitTime;
		Rad = 0;
		Rel = 0;
		State = 1;
		Emit = ParticleEmitter( StartPos ?? Vector( 0, 0, 0 ) );
		GlowSize = 40;

		Entity.SetRenderBounds( -1 * Vector( 1, 1, 1 ) * 10000000, Vector( 1, 1, 1 ) * 10000000 );
	}

	public override bool Think()
	{
		if ( !IsValid( EntityO ) || StartPos == null ) return false; // return (nil)
		Time = CurTime();
		Rel = Time - InitTime;

		if ( Rel > 2 && State != 3 && !( EntityO != null && EntityG != null && EntityG.IsValid() && EntityO.IsValid() && EntityO.IsFiring() ) )
		{
			State = 3;
			InitTime = Time;
			Rel = 0;
		}

		if ( State != 3 )
		{
			if ( State == 1 && Rel > 5 )
			{
				State = 2;
				InitTime = Time;
				Rel = 0;
			}
		}
		else if ( Rel > 2 )
		{
			return false;
		}

		if ( State != 3 )
		{
			StartPos = EntityO!.GetEmitterPos();
			EndPos = StarGate.GetEntityCentre( EntityG )!.Value;
			Dir = EndPos - StartPos.Value;
			AimVector = Dir.GetNormal();
			Rad = ( Rel % 3 ) / 3;

			if ( StarGate.VisualsWeapons( "cl_overloader_dynlights" ) )
			{
				var dlight = DynamicLight( EntIndex() );
				dlight.Pos = StartPos.Value;
				dlight.R = 20;
				dlight.G = 53;
				dlight.B = 219;
				dlight.Brightness = 5.47;
				dlight.Decay = 250;
				dlight.Size = 750;
				dlight.DieTime = Time + 2;
			}
		}

		return true;
	}

	public override void Render()
	{
		if ( AimVector == null || StartPos == null ) return;
		var startPos = StartPos.Value;
		var aim = AimVector.Value;
		var ANGLE = aim.Angle();
		var fw = aim;
		var up = ANGLE.Up();
		var ri = ANGLE.Right();
		var emit = Emit!;
		var sPart = StarGate.VisualsWeapons( "cl_overloader_particle" );
		var sRefr = StarGate.VisualsWeapons( "cl_overloader_refract" );

		if ( EntityO != null && IsValid( EntityO ) )
		{
			//self:SetRenderBoundsWS(self.EntityO:GetPos(), self.EndPos)
		}

		// The starting Effect
		if ( State == 1 )
		{
			if ( sRefr )
			{
				matBulge.SetFloat( "$refractamount", .2 );
				render.UpdateRefractTexture();
				render.SetMaterial( matBulge );
				render.DrawSprite( startPos, 75, 75, Color( 255, 255, 255, 255 ) );
			}

			var Ran = ( 5 - Rel ) * 125;
			var a = Rel * 50;

			// Lots Of Little Beams
			for ( var i = 0; i <= 20; i++ )
			{
				var ang = math.random() * 2 * Math.PI;
				var Vec = ( Math.Sin( ang ) * up + Math.Cos( ang ) * ri ) * math.random( 0, Ran );

				render.SetMaterial( matDistortBeam );
				render.DrawBeam( startPos, EndPos + Vec, 10, 1, 1, Color( 50, 50, 255, Alpha ) );

				render.SetMaterial( matBlueBeam );
				render.DrawBeam( startPos, EndPos + Vec, 15, 1, 1, Color( 150, 150, 255, Alpha ) );
			}

			for ( var beam = 1; beam <= 6; beam++ )
			{
				var startbeam = EntityO!.GetSubBeamPos( beam );
				render.SetMaterial( matDistortBeam );
				render.DrawBeam( startPos, startbeam, 5, 1, 1, Color( 50, 50, 255, 255 ) );
				render.SetMaterial( matBlueBeam );
				render.DrawBeam( startPos, startbeam, 10, 1, 1, Color( 150, 150, 255, 255 ) );
				render.SetMaterial( glowMaterial );
				render.DrawSprite( startbeam, GlowSize, GlowSize, Color( 255, 255, 255, 255 ) );
			}

			if ( sPart )
			{
				for ( var i = 1; i <= 10; i++ )
				{
					var ang = math.random() * 2 * Math.PI;

					var spawn = math.random( 0, 300 ) * ( Math.Cos( ang ) * ri + Math.Sin( ang ) * up );
					var part = emit.Add( "particle/MultiPurpose02", startPos + spawn );

					if ( part != null )
					{
						part.SetVelocity( Vector( 0, 0, 0 ) );
						part.SetLifeTime( 0 );
						part.SetDieTime( 1 );
						part.SetStartSize( 15 );
						part.SetEndSize( 0 );
						part.SetStartAlpha( 255 );
						part.SetEndAlpha( 0 );
						part.SetAirResistance( 0 );
						part.SetGravity( spawn * -2 );
						part.SetCollide( true );
						part.SetBounce( 0.4 );
						part.SetColor( 150, 150, 255 ); // (150,150,255,255): CLuaParticle:SetColor ignores the 4th argument
					}
				}

				if ( Rel > 4.9 )
				{
					for ( var i = 1; i <= 40; i++ )
					{
						var ang = math.random() * 2 * Math.PI;
						var part = emit.Add( "particle/MultiPurpose02", startPos );

						if ( part != null )
						{
							part.SetVelocity( aim * 300 + math.random( 0, 150 ) * ( Math.Cos( ang ) * ri + Math.Sin( ang ) * up ) );
							part.SetLifeTime( 0 );
							part.SetDieTime( 4 );
							part.SetStartSize( 15 );
							part.SetEndSize( 0 );
							part.SetStartAlpha( 255 );
							part.SetEndAlpha( 0 );
							part.SetRoll( 0 );
							part.SetRollDelta( 0 );
							part.SetAirResistance( 0 );
							part.SetGravity( -400 * aim );
							part.SetCollide( true );
							part.SetBounce( 0.6 );
							part.SetColor( 255, 255, 255 );
						}
					}
				}
			}
		}
		// The main Effect
		else if ( State == 2 )
		{
			double ref_;

			if ( sRefr )
			{
				ref_ = 0.2;
			}
			else
			{
				ref_ = 0;
			}

			render.SetMaterial( matDistortBeam );
			render.DrawBeam( startPos, EndPos, 10, 1, 1, Color( 50, 50, 255, 255 ) );
			render.SetMaterial( matBlueBeam );
			render.DrawBeam( startPos, EndPos, 15, 1, 1, Color( 150, 150, 255, 255 ) );

			for ( var beam = 1; beam <= 6; beam++ )
			{
				var startbeam = EntityO!.GetSubBeamPos( beam );
				render.SetMaterial( matDistortBeam );
				render.DrawBeam( startPos, startbeam, 5, 1, 1, Color( 50, 50, 255, 255 ) );
				render.SetMaterial( matBlueBeam );
				render.DrawBeam( startPos, startbeam, 10, 1, 1, Color( 150, 150, 255, 255 ) );
				render.SetMaterial( glowMaterial );
				render.DrawSprite( startbeam, GlowSize, GlowSize, Color( 255, 255, 255, 255 ) );
			}

			var pos = startPos + Dir * Rad;
			var size = Rad * 300;

			matRefraction.SetFloat( "$refractamount", ref_ );
			render.SetMaterial( matRefraction );
			render.UpdateRefractTexture();
			render.DrawQuadEasy( pos, aim, size, size );

			size = size / 1.5;

			matBulge.SetFloat( "$refractamount", ref_ );
			render.SetMaterial( matBulge );
			render.UpdateRefractTexture();
			render.DrawSprite( pos, size, size, Color( 255, 255, 255, 255 ) ); // One that moves
			render.DrawSprite( startPos, 75, 75, Color( 255, 255, 255, 255 ) ); // One that stays Still

			if ( !sPart ) return;

			// The leaking particles
			var part1 = emit.Add( "particle/MultiPurpose02", startPos + math.Rand( 0, Rad ) * Dir );

			if ( part1 != null )
			{
				part1.SetVelocity( Vector( 0, 0, 0 ) );
				part1.SetLifeTime( 0 );
				part1.SetDieTime( 1.5 );
				part1.SetStartSize( 10 );
				part1.SetEndSize( 7 );
				part1.SetStartAlpha( 255 );
				part1.SetEndAlpha( 0 );
				part1.SetAirResistance( 0 );
				part1.SetGravity( Vector( 0, 0, -400 ) );
				part1.SetCollide( true );
				part1.SetBounce( 0.4 );
				part1.SetColor( 150, 150, 250 );
			}

			for ( var i = 0; i <= 7; i++ ) // The spiriling particles
			{
				var ang = Rel * 2 + i * Math.PI / 4;
				var spawn = pos + ( size / 1.8 ) * ( Math.Cos( ang ) * ri + Math.Sin( ang ) * up );
				var part = emit.Add( "particle/MultiPurpose02", spawn );

				if ( part != null )
				{
					part.SetVelocity( Vector( 0, 0, 0 ) );
					part.SetLifeTime( 0 );
					part.SetDieTime( 3 );
					part.SetStartSize( 25 );
					part.SetEndSize( 20 );
					part.SetStartAlpha( 255 );
					part.SetEndAlpha( 0 );
					part.SetAirResistance( 0 );
					part.SetGravity( Vector( 0, 0, 0 ) );
					part.SetCollide( true );
					part.SetBounce( 0.4 );
					part.SetColor( 150, 150, 255 );
				}
			}
		}
		// The Dying Effect
		else
		{
			if ( State == 3 )
			{
				if ( sPart )
				{
					var num = (int)Math.Floor( Dir.Length / 20 );
					if ( Rel < 0.5 )
					{
						for ( var i = 1; i <= num; i++ )
						{
							var Spawn = startPos + aim * 20 * i;

							for ( var j = 1; j <= 5; j++ )
							{
								var part = emit.Add( "particle/MultiPurpose02", Spawn );

								if ( part != null )
								{
									part.SetVelocity( VectorRand() * 150 );
									part.SetLifeTime( 0 );
									part.SetDieTime( 3 );
									part.SetStartSize( 15 );
									part.SetEndSize( 0 );
									part.SetStartAlpha( 255 );
									part.SetEndAlpha( 0 );
									part.SetAirResistance( 0 );
									part.SetGravity( Vector( 0, 0, -400 ) );
									part.SetCollide( true );
									part.SetBounce( 0.6 );
									part.SetColor( 150, 150, 255 );
								}
							}
						}

						for ( var i = 1; i <= 30; i++ )
						{
							var ang = math.random() * 2 * Math.PI;
							var part = emit.Add( "particle/MultiPurpose02", startPos );

							if ( part != null )
							{
								part.SetVelocity( ( Math.Cos( ang ) * ri + Math.Sin( ang ) * up ) * 300 + aim * 300 );
								part.SetLifeTime( 0 );
								part.SetDieTime( 5 );
								part.SetStartSize( 15 );
								part.SetEndSize( 15 );
								part.SetStartAlpha( 255 );
								part.SetEndAlpha( 0 );
								part.SetAirResistance( 50 );
								part.SetGravity( aim * -75 );
								part.SetCollide( true );
								part.SetBounce( 0.4 );
								part.SetColor( 150, 150, 255 );
							}
						}
					}
				}

				if ( sRefr )
				{
					render.SetMaterial( matRefraction ); // The three expanding rings
					//where is self.RingRad? anyway works wrong
					//render.DrawQuadEasy(self.StartPos,fw,self.RingRad,self.RingRad)
					//render.DrawQuadEasy(self.StartPos,up,self.RingRad,self.RingRad)
					//render.DrawQuadEasy(self.StartPos,ri,self.RingRad,self.RingRad)
				}
			}
		}
	}
}
