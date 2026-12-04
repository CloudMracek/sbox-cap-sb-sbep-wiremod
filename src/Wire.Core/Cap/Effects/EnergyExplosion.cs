using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/energy_explosion.lua (Energy Explosion for GarrysMod10, Copyright (C) 2007 aVoN): smoke, flames, scorch decal and dynamic light of an energy explosion.</summary>
public sealed class EnergyExplosion : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "energy_explosion", () => new EnergyExplosion() );

	// EFFECT.LastPos = {}; -- Saves last positions so we wont draw too much smoke (which looks ugly!)
	static readonly Dictionary<double, Vec3> LastPos = new();
	WireColor Color, FlameColor;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		var pos = data.GetOrigin();
		var n = data.GetNormal();
		if ( data.GetScale() == -1 ) n = Vector( 0, 0, 0 ); // Exploding in the air has no surface normal!
		var size = data.GetMagnitude();
		var color = data.GetAngles();
		Color = GmodLib.Color( 255, 200, 120 );
		FlameColor = GmodLib.Color( 255, 200, 120 );
		if ( color != Angle( 0, 0, 0 ) )
		{
			Color = GmodLib.Color( color.P, color.Y, color.R );
			FlameColor = Color; // Someone wants to colorize the explosion too...
		}
		// HitSound
		sound.Play( "ambient/explosions/explode_" + math.random( 1, 5 ) + ".wav", pos, 90, math.random( 80, 120 ) );
		var em = ParticleEmitter( pos );
		// ######################## Draw smoke
		if ( StarGate.VisualsWeapons( "cl_staff_smoke" ) )
		{
			// ######################## Smoke "AI" - do not add too much of long lasting smoke!
			var time = CurTime();
			var draw_smoke = true;
			foreach ( var (k, v) in LastPos.ToArray() )
			{
				if ( k + 8 > time )
				{
					if ( ( v - pos ).Length < 100 )
					{
						draw_smoke = false;
						break;
					}
				}
				else
				{
					LastPos.Remove( k );
				}
			}
			// Get surface color (colorize the smoke)
			var c = render.GetSurfaceColor( pos + n, pos - n * 10 ) * 255;
			var cr = math.Clamp( c.X + 40, 0, 255 );
			var cg = math.Clamp( c.Y + 40, 0, 255 );
			var cb = math.Clamp( c.Z + 40, 0, 255 );
			for ( var i = 0; i <= 5; i++ )
			{
				// The long lasting smoke will only be "spawnable" every 8 seconds if the last shots are neared than 100 units
				if ( draw_smoke )
				{
					var pt = em.Add( "particles/smokey", pos + n * 16 );
					pt.SetVelocity( n * math.random( 1, 5 ) );
					pt.SetDieTime( math.random( 5, 15 ) );
					pt.SetStartAlpha( math.random( 50, 150 ) );
					pt.SetStartSize( math.random( 40, 80 ) );
					pt.SetEndSize( math.random( 128, 256 ) );
					pt.SetRoll( 0 );
					pt.SetColor( cr, cg, cb );
					LastPos[time] = pos;
				}
				// Short lasting smoke
				var pt2 = em.Add( "particles/smokey", pos + n * 32 );
				pt2.SetVelocity( n * 100 );
				pt2.SetDieTime( 0.4 );
				pt2.SetStartAlpha( 200 );
				pt2.SetStartSize( 60 );
				pt2.SetEndSize( math.random( 128, 256 ) );
				pt2.SetRoll( 0 );
				pt2.SetColor( cr, cg, cb );
			}
		}
		// ######################## Flame/Explosion
		for ( var i = 0; i <= 50; i++ )
		{
			var pt = em.Add( "particles/flamelet" + math.random( 1, 5 ), pos + n * math.random( 20, 40 ) );
			pt.SetVelocity( VectorRand() * math.random( 30, 50 ) + n * math.random( 40, 80 ) );
			pt.SetLifeTime( 0 );
			pt.SetDieTime( math.random( 1, 3 ) );
			pt.SetStartAlpha( math.random( 200, 255 ) );
			pt.SetEndAlpha( 0 );
			pt.SetStartSize( 20 + size * 5 );
			pt.SetEndSize( 0 );
			pt.SetRoll( math.random( -360, 360 ) );
			pt.SetRollDelta( math.random( -2, 2 ) );
			pt.SetColor( FlameColor.R, FlameColor.G, FlameColor.B );
		}
		//em:Finish();
		if ( StarGate.VisualsWeapons( "cl_staff_scorch" ) )
		{
			util.Decal( "Scorch", pos + n * 10, pos - n * 10 );
		}
		// ######################## Dynamic light
		if ( StarGate.VisualsWeapons( "cl_staff_dynlights" ) )
		{
			var dynlight = DynamicLight( 0 );
			dynlight.Pos = pos;
			dynlight.Size = 668 + size * 500;
			dynlight.Decay = 1024;
			dynlight.R = Color.R;
			dynlight.G = Color.G;
			dynlight.B = Color.B;
			dynlight.DieTime = CurTime() + 3;
		}
	}

	public override bool Think() { return false; }
	public override void Render() { }
}
