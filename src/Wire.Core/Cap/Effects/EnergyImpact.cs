using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/energy_impact.lua (Energy Impact for GarrysMod10, Copyright (C) 2007 aVoN): the glowing particles, decals, smoke and dynamic light of an energy impact.</summary>
public sealed class EnergyImpact : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "energy_impact", () => new EnergyImpact() );

	// EFFECT.LastPos = {}; -- Saves last positions so we wont draw too much smoke (which looks ugly!)
	static readonly Dictionary<double, Vec3> LastPos = new();
	WireColor Color;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		var pos = data.GetOrigin();
		var e = data.GetEntity();
		var vel = Vector( 0, 0, 0 );
		if ( e != null && e.IsValid() )
		{
			vel = e.GetVelocity();
		}
		var size = data.GetMagnitude();
		var color = data.GetAngles();
		Color = GmodLib.Color( 255, 200, 120 );
		if ( color != Angle( 0, 0, 0 ) )
		{
			Color = GmodLib.Color( color.P, color.Y, color.R );
		}
		var norm = data.GetNormal();
		var em = ParticleEmitter( pos );
		if ( em == null ) return;
		// ######################## Sound
		sound.Play( "weapons/mortar/mortar_explode" + math.random( 1, 3 ) + ".wav", pos, 80, math.random( 80, 120 ) ); // Sound(...)
		// ######################## Glowing particles
		for ( var i = 1; i <= 128; i++ )
		{
			var pt = em.Add( "sprites/gmdm_pickups/light", pos + VectorRand() * math.random( 4, 6 ) );
			pt.SetVelocity( norm * math.random( 50, 100 ) + VectorRand() * math.random( 20, 80 ) + vel / 10 );
			pt.SetDieTime( math.random( 1, 8 ) / 10.0 );
			pt.SetStartAlpha( 255 );
			pt.SetEndAlpha( 0 );
			pt.SetStartSize( 4 );
			pt.SetEndSize( 1 );
			pt.SetColor( Color.R, Color.G, Color.B );
			//pt:VelocityDecay(false);
		}
		for ( var i = 1; i <= 12; i++ )
		{
			var pt = em.Add( "sprites/gmdm_pickups/light", pos + VectorRand() * math.random( 4, 6 ) );
			pt.SetVelocity( VectorRand() * 10 + vel / 10 );
			pt.SetDieTime( 1.5 );
			pt.SetStartAlpha( 255 );
			pt.SetEndAlpha( 0 );
			pt.SetStartSize( 20 + size * 5 );
			pt.SetEndSize( 20 + size * 5 );
			pt.SetColor( Color.R, Color.G, Color.B );
			//pt:VelocityDecay(false);
		}
		// ######################## Decal on the wall
		// display red glow only if its ronon gun @ AlexALX
		if ( StarGate.VisualsWeapons( "cl_staff_scorch" ) )
		{
			if ( Color.R == 255 && math.random( 0, 2 ) == 1 )
			{
				util.Decal( "RedGlowFade", pos + norm * 10, pos - norm * 10 );
			}
			util.Decal( "SmallScorch", pos + norm * 10, pos - norm * 10 );
		}
		// ######################## Smoke
		if ( data.GetScale() != -1 && StarGate.VisualsWeapons( "cl_staff_smoke" ) )
		{
			// ######################## Smoke "AI" - do not add too much of long lasting smoke!
			var time = CurTime();
			var draw_smoke = true;
			foreach ( var (k, v) in LastPos.ToArray() )
			{
				if ( k + 8 > time )
				{
					if ( ( v - pos ).Length < 40 )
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
			// Short lasting smoke
			var pt = em.Add( "particles/smokey", pos + norm * 32 );
			pt.SetVelocity( norm * 100 );
			pt.SetDieTime( 0.4 );
			pt.SetStartAlpha( 200 );
			pt.SetStartSize( 32 );
			pt.SetEndSize( math.random( 50, 140 ) );
			pt.SetRoll( 0 );
			pt.SetColor( 128, 128, 128 );
			if ( draw_smoke )
			{
				// Long lasting smoke
				var pt2 = em.Add( "particles/smokey", pos + norm * 16 );
				pt2.SetVelocity( norm * math.random( 1, 5 ) );
				pt2.SetDieTime( math.random( 15, 40 ) );
				pt2.SetStartAlpha( math.random( 50, 150 ) );
				pt2.SetStartSize( math.random( 16, 32 ) );
				pt2.SetEndSize( math.random( 128, 512 ) );
				pt2.SetRoll( 0 );
				pt2.SetColor( 128, 128, 128 );
				LastPos[time] = pos;
			}
		}
		//em:Finish();
		// ######################## Dynamic light
		if ( StarGate.VisualsWeapons( "cl_staff_dynlights" ) )
		{
			var dynlight = DynamicLight( 0 );
			if ( dynlight != null )
			{
				dynlight.Pos = pos;
				dynlight.Size = 300;
				dynlight.Decay = 300;
				dynlight.R = Color.R;
				dynlight.G = Color.G;
				dynlight.B = Color.B;
				dynlight.DieTime = CurTime() + 1;
			}
		}
	}

	public override bool Think() { return false; } // Make it die instantly
	public override void Render() { }
}
