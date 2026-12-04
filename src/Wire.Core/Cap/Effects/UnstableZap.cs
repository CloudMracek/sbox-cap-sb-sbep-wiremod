using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/unstable_zap.lua: the black lightning bolt of an unstable zap, with random side beams.</summary>
public sealed class UnstableZap : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "unstable_zap", () => new UnstableZap() );

	static readonly MaterialRef matBeam = Material( "particle/redblacklargebeam" );
	static readonly MaterialRef matBeam2 = Material( "models/shadertest/predator" );

	Vec3 StartPos;
	Vec3 EndPos;
	double Length;
	Vec3 AimVector;
	double InitTime; // self.Init = CurTime() (renamed: it would hide the Init function)
	double Time;
	double Rel;

	public override void Init( EffectData data )
	{
		StartPos = data.GetOrigin();
		EndPos = data.GetStart();
		Length = StartPos.Distance( EndPos );
		AimVector = ( EndPos - StartPos ).GetNormal();

		InitTime = CurTime();
		Time = InitTime;
		Rel = Time - InitTime;

		var fx = new EffectData();
		fx.SetOrigin( EndPos );
		util.Effect( "Unstable_Zap_Explosion", fx );

		Entity.SetRenderBounds( Vector( 1, 1, 1 ) * -1000000, Vector( 1, 1, 1 ) * 1000000 );

		//timer.Simple(0.5, function() self:Remove() end)
	}

	public override bool Think()
	{
		if ( Rel > 0.5 )
		{
			return false;
		}

		Time = CurTime();
		Rel = Time - InitTime;
		return true;
	}

	public override void Render()
	{
		var pos = new Vec3[13];

		render.SetMaterial( matBeam2 );
		render.StartBeam( 14 );
		render.AddBeam( StartPos, 32, 1, Color( 255, 255, 255, 255 ) );

		var increment = Length / 12;

		for ( var i = 1; i <= 12; i++ )
		{
			pos[i] = StartPos + AimVector * i * increment + VectorRand().GetNormal() * ( ( 1 - Math.Pow( i / 6.0 - 1, 2 ) ) * 200 );

			render.AddBeam( pos[i], ( 13 - i ) * 4, 1, Color( 255, 255, 255, 255 ) );
		}

		render.AddBeam( EndPos, 2, 1, Color( 255, 255, 255, 255 ) );
		render.EndBeam();

		render.SetMaterial( matBeam ); // Draw the Colored beam
		render.StartBeam( 14 );

		render.AddBeam( StartPos, 32, 1, Color( 255, 255, 255, 255 ) );

		for ( var i = 1; i <= 12; i++ )
		{
			render.AddBeam( pos[i], ( 13 - i ) * 4, 1, Color( 255, 255, 255, 255 ) );
		}

		render.AddBeam( EndPos, 2, 1, Color( 255, 255, 255, 255 ) );
		render.EndBeam();

		for ( var i = 1; i <= 12; i += math.random( 2, 5 ) )
		{
			DrawExtraBeams( pos[i], i );
		}
	}

	// GAP: the Lua passes the undefined global "color" (nil) to AddBeam here; the shim has no nil colour, white stands in.
	static readonly WireColor color = new( 255, 255, 255, 255 );

	public void DrawExtraBeams( Vec3 pos, int num )
	{
		var points = new Vec3[num / 2 + 2];

		render.SetMaterial( matBeam2 );
		render.StartBeam( num / 2 + 1 );
		render.AddBeam( pos, ( 13 - num ) * 4, Rel, color );

		var ang = math.random() * 2 * Math.PI;
		var up = AimVector.Angle().Up();
		var ri = AimVector.Angle().Right();

		var vec = Math.Cos( ang ) * ri + Math.Sin( ang ) * up;

		for ( var i = 1; i <= num / 2; i++ )
		{
			points[i] = pos + 100 * AimVector * i + vec * 75 * i + VectorRand() * ( ( 1 - Math.Pow( i / ( 4.0 * num ) - 1, 2 ) ) * 50 );
			render.AddBeam( points[i], ( 13 - num - i ) * 4, Rel, color );
		}

		render.EndBeam();

		render.SetMaterial( matBeam );
		render.StartBeam( num / 2 + 1 );
		render.AddBeam( pos, ( 13 - num ) * 4, Rel, color );

		for ( var i = 1; i <= num / 2; i++ )
		{
			render.AddBeam( points[i], ( 13 - num - i ) * 4, Rel, color );
		}

		render.EndBeam();
	}
}
