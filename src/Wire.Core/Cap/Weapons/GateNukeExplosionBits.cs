using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>lua/effects/gate_nuke_explosion_bits.lua: the blue plasma bits that fly out of the gate nuke.</summary>
public sealed class GateNukeExplosionBits : EffectBase
{
	static readonly MaterialRef matBlue = Material( "particle/MultiPurpose04" );

	public static void Load( GmodWorld w )
	{
		matBlue.SetInt( "$ignorez", 1 );
		matBlue.SetInt( "$illumfactor", 8 );
		w.RegisterEffect( "gate_nuke_explosion_bits", () => new GateNukeExplosionBits() );
	}

	Vec3 StartPos;
	int Num;
	List<Vec3> PartPos = new();
	List<Wire.Gmod.Particle> Part = new();
	List<PixVis> PartVis = new();
	double PartAlpha;
	List<Vec3> PartAim = new();
	Wire.Gmod.ParticleEmitter Emit = null!;
	double Start, End, Time;

	public override void Init( EffectData data )
	{
		StartPos = data.GetOrigin();
		Num = (int)( data.GetMagnitude() * 30 );
		PartPos = new();
		Part = new();
		PartVis = new();
		PartAlpha = 255;
		PartAim = new();
		Emit = Wire.Gmod.Gmod.ParticleEmitter( StartPos );
		Start = CurTime();
		End = Start + 15;

		Entity.SetRenderBounds( -1 * Vector( 1, 1, 1 ) * 100000, Vector( 1, 1, 1 ) * 100000 );

		for ( int i = 1; i <= Num; i++ )
		{
			var part = Emit.Add( "particle/particle_smokegrenade", StartPos );
			var aim = Vector( math.Rand( -1, 1 ), math.Rand( -1, 1 ), math.Rand( 0.5, 1 ) );
			PartPos.Add( StartPos );
			Part.Add( part );
			PartAim.Add( aim );
			PartVis.Add( util.GetPixelVisibleHandle() );

			if ( part != null )
			{
				part.SetVelocity( aim * 1750 );
				part.SetLifeTime( 0 );
				part.SetDieTime( 15 );
				part.SetStartAlpha( 0 );
				part.SetEndAlpha( 0 );
				part.SetStartSize( 500 );
				part.SetEndSize( 500 );
				part.SetColor( 0, 0, 0 );
				part.SetAirResistance( 0 );
				part.SetGravity( Vector( 0, 0, -400 ) );
				part.SetCollide( true );
				part.SetBounce( 0 );
			}
		}
	}

	public override bool Think()
	{
		Time = CurTime();
		if ( Time > End ) return false;
		for ( int i = 0; i < Num; i++ )
		{
			var pos = Part[i].GetPos();
			PartAim[i] = ( pos - PartPos[i] ).GetNormalized();
			PartPos[i] = pos;

			if ( StarGate.VisualsWeapons( "cl_gate_nuke_dynlights" ) )
			{
				var dlight = DynamicLight( EntIndex() ); // DynamicLight( self:EntIndex()..tostring(i) ): the shim's index is a number, the string is the engine layer's
				dlight.Pos = PartPos[i];
				dlight.r = 20;
				dlight.g = 53;
				dlight.b = 219;
				dlight.Brightness = 5;
				dlight.Decay = 500;
				dlight.Size = 1000;
				dlight.DieTime = Time + 2;
			}
		}
		PartAlpha = ( End - Time ) * 20;

		return true;
	}

	public override void Render()
	{
		var a = math.Clamp( PartAlpha, 0, 255 );
		render.SetMaterial( matBlue );

		for ( int i = 0; i < Num; i++ )
		{
			var pos = PartPos[i];
			var aim = PartAim[i];

			if ( util.PixelVisible( pos, 1, PartVis[i] ) > 0 )
			{
				render.DrawSprite( pos, 1000, 1000, Color( 40, 120, 255, a ) );
				render.DrawSprite( pos, 400, 400, Color( 120, 180, 255, a ) );
				render.DrawSprite( pos - 120 * aim, 700, 700, Color( 20, 100, 255, a ) );
				render.DrawSprite( pos - 200 * aim, 500, 500, Color( 20, 80, 255, a ) );
				render.DrawSprite( pos - 240 * aim, 300, 300, Color( 20, 60, 255, a ) );
				render.DrawSprite( pos - 280 * aim, 200, 200, Color( 20, 40, 255, a ) );
				render.DrawSprite( pos - 320 * aim, 200, 200, Color( 20, 20, 255, a ) );
			}
		}
	}
}
