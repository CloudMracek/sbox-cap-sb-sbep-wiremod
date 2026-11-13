using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

/*
	Shield SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	GNU General Public License v3 or later, see ShieldInit.cs.
*/

// lua/entities/shield_core_buble/modules/bullets.lua
public static class ShieldCoreBubleBullets
{
	// Conditions (if we hit or not is defined in ini/cl.init!)
	//################# This is the workaround for stopping bullets (FROM SWEPS AND SENTS ONLY!) getting into a shield @aVoN
	public static void Register()
	{
		hook.Add( "StarGate.Bullet", "StarGate.ShieldCore.Bullet",
			a =>
			{
				var self = (Entity)a[0]!;
				var bullet = (GameBullet)a[1]!;
				var trace = (TraceRes)a[2]!;
				var e = trace.Entity;
				if ( GmodLib.IsValid( e ) && e!.GetClass() == "shield_core_buble" )
				{
					// Call the callback (e.g. to draw effects like bullet tracers!)
					if ( bullet.Callback != null )
					{
						var dmg = new Wire.Gmod.DamageInfo();
						dmg.SetDamage( bullet.Damage ); // bullet.Damage or 0
						// GAP: Lua calls bullet.Callback(self,trace,dmg); the engine bullet has Action<TraceResult> (no attacker, no dmginfo).
						bullet.Callback( new TraceResult { Entity = e.Backing, Hit = trace.Hit, HitPos = trace.HitPos, HitNormal = trace.HitNormal, Normal = trace.Normal, Fraction = trace.Fraction, StartPos = trace.StartPos } );
					}
					// if(SERVER) then
					//Draw a bullet tracer into the Shield
					if ( bullet.Tracer != 0 ) // bullet.Tracer and bullet.Tracer ~= 0
					{
						var fx = new EffectData();
						fx.SetStart( bullet.Src );
						fx.SetOrigin( trace.HitPos );
						fx.SetScale( 5000 );
						fx.SetNormal( trace.HitNormal );
						util.Effect( bullet.TracerName ?? "Tracer", fx, true, true );
					}
					// bullet.Damage or 20: the engine bullet has no nil, 0 stands for "not set"
					e.Hit( self, trace.HitPos, (bullet.Damage == 0 ? 20 : bullet.Damage) / 20, -1 * trace.Normal, 0 ); // 4 arguments in Lua: the frequency is nil
					return true; // Tell we override the original bullet!
				}
				return null;
			}
		);
	}
}
