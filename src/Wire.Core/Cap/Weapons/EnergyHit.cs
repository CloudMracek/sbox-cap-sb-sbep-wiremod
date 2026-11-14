using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>lua/effects/energy_hit.lua (Energy Hit for GarrysMod10, Copyright (C) 2007 aVoN): the glowing particles, scorch decal, smoke and dynamic light of an energy impact.</summary>
public sealed class EnergyHit : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "energy_hit", () => new EnergyHit() );

	// EFFECT.LastPos = {}; -- Saves last positions so we wont draw too much smoke (which looks ugly!)
	static readonly Dictionary<double, Vec3> LastPos = new();
	WireColor Color;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		var pos = data.GetOrigin();
		var e = data.GetEntity();
		var vel = new Vec3( 0, 0, 0 );
		var scale = data.GetScale();
		// if not scale then scale = 1 end (a number is never nil)
		if ( e != null && e.IsValid() )
			vel = e.GetVelocity();
		var color = data.GetAngles();
		Color = GmodLib.Color( color.P, color.Y, color.R );
		var norm = data.GetNormal();
		var em = ParticleEmitter( pos );
		// ######################## Sound
		sound.Play( "weapons/mortar/mortar_explode" + math.random( 1, 3 ) + ".wav", pos, 80, math.random( 80, 120 ) );
		// ######################## Glowing particles
		for ( var i = 1; i <= 128; i++ )
		{
			var pt = em.Add( "sprites/gmdm_pickups/light", pos + VectorRand() * math.random( 4, 6 ) * scale );
			pt.SetVelocity( norm * math.random( 50, 100 ) + VectorRand() * math.random( 20, 80 ) * scale + vel / 10 );
			pt.SetDieTime( math.random( 1, 8 ) / 10.0 );
			pt.SetStartAlpha( 255 );
			pt.SetEndAlpha( 0 );
			pt.SetStartSize( 4 * scale );
			pt.SetEndSize( 1 * scale );
			pt.SetColor( Color.R, Color.G, Color.B );
			//pt:VelocityDecay(false);
		}
		for ( var i = 1; i <= 12; i++ )
		{
			var pt = em.Add( "sprites/gmdm_pickups/light", pos + VectorRand() * math.random( 4, 6 ) * scale );
			pt.SetVelocity( VectorRand() * 10 * scale + vel / 10 );
			pt.SetDieTime( 1.5 );
			pt.SetStartAlpha( 255 );
			pt.SetEndAlpha( 0 );
			pt.SetStartSize( 24 * scale );
			pt.SetEndSize( 24 * scale );
			pt.SetColor( Color.R, Color.G, Color.B );
			//pt:VelocityDecay(false);
		}
		// ######################## Decal on the wall
		if ( StarGate.VisualsWeapons( "cl_staff_scorch" ) )
		{
			util.Decal( "RedGlowFade", pos + norm * 10, pos - norm * 10 );
			util.Decal( "SmallScorch", pos + norm * 10, pos - norm * 10 );
		}
		// ######################## Smoke
		if ( data.GetMagnitude() != -1 && StarGate.VisualsWeapons( "cl_staff_smoke" ) )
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
					LastPos.Remove( k );
			}
			// Get the surface color (colorize smoke)
			var c = render.GetSurfaceColor( pos + norm, pos - norm * 10 ) * 255;
			var cr = math.Clamp( c.X + 40, 0, 255 );
			var cg = math.Clamp( c.Y + 40, 0, 255 );
			var cb = math.Clamp( c.Z + 40, 0, 255 );
			// Short lasting smoke
			var pt = em.Add( "particles/smokey", pos + norm * 32 * scale );
			pt.SetVelocity( norm * 100 * scale );
			pt.SetDieTime( 0.4 );
			pt.SetStartAlpha( 200 );
			pt.SetStartSize( 32 * scale );
			pt.SetEndSize( math.random( 50, 140 ) * scale );
			pt.SetRoll( 0 );
			pt.SetColor( cr, cg, cb );
			if ( draw_smoke )
			{
				// Long lasting smoke
				var pt2 = em.Add( "particles/smokey", pos + norm * 16 * scale );
				pt2.SetVelocity( norm * math.random( 1, 5 ) * scale );
				pt2.SetDieTime( math.random( 15, 40 ) );
				pt2.SetStartAlpha( math.random( 50, 150 ) );
				pt2.SetStartSize( math.random( 16, 32 ) * scale );
				pt2.SetEndSize( math.random( 128, 512 ) * scale );
				pt2.SetRoll( 0 );
				pt2.SetColor( cr, cg, cb );
				LastPos[time] = pos;
			}
		}
		//em:Finish();
		// ######################## Dynamic light
		if ( StarGate.VisualsWeapons( "cl_staff_dynlights" ) )
		{
			var dynlight = DynamicLight( 0 );
			dynlight.Pos = pos;
			dynlight.Size = 300 * scale;
			dynlight.Decay = 300 * scale;
			dynlight.R = Color.R;
			dynlight.G = Color.G;
			dynlight.B = Color.B;
			dynlight.DieTime = CurTime() + 1;
		}
	}

	public override bool Think() { return false; } // Make it die instantly
	public override void Render() { }
}
