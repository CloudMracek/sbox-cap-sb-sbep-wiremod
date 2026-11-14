using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Horizon;

/*
	Eventhorizon SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/entities/event_horizon/modules/bullets.lua).
*/

/// <summary>lua/entities/event_horizon/modules/bullets.lua</summary>
public partial class EventHorizonEntity
{
	// (the commented out first version of GetTeleportedVector of the Lua is a --[[ ]] block and is not translated)

	// fix provided by Divran
	public (Vec3 Pos, Vec3 Dir) GetTeleportedVector( Vec3 Pos, Vec3 Dir )
	{
		var Target = this.Target;
		if ( Target == null ) return (Pos, Dir);

		Pos = WorldToLocal( Pos );
		Pos = new Vec3( Pos.X, Pos.Y * -1, Pos.Z );
		Pos = Target.LocalToWorld( Pos );

		Dir = WorldToLocal( GetPos() + Dir );
		Dir = new Vec3( Dir.X * -1, Dir.Y * -1, Dir.Z );
		Dir = Target.GetPos() - Target.LocalToWorld( Dir );

		return (Pos, Dir * -1);
	}

	//################# This not only retrieves the teleported vector, it will also add the gulping sound and will add animations @aVoN
	public (Vec3 Pos, Vec3 Dir) TeleportVectorWithEffect( Vec3 pos, Vec3 dir )
	{
		var g = new EventHorizonEntity?[] { this, Target };
		var (pos2, dir2) = GetTeleportedVector( pos, dir );
		g[0]!.EnterEffect( pos, math.random( 5, 10 ) );
		g[0]!.EmitSound( g[0]!.Teleport[math.random( 1, g[0]!.Teleport.Count ) - 1], 90, math.random( 90, 110 ) );
		if ( IsValid( g[1] ) )
		{
			g[1]!.EnterEffect( pos2, math.random( 5, 10 ) );
			g[1]!.EmitSound( g[1]!.Teleport[math.random( 1, g[0]!.Teleport.Count ) - 1], 90, math.random( 90, 110 ) );
		}
		return (pos2, dir2);
	}

	(Vec3 Pos, Vec3 Dir) IEventHorizon.TeleportVectorWithEffect( Vec3 pos, Vec3 dir ) => TeleportVectorWithEffect( pos, dir );
}

/// <summary>The file level of bullets.lua: the trace class registration and the "StarGate.Bullet" hook.</summary>
public static class EventHorizonBullets
{
	// We need a fake entity from which we will shoot the teleportet bullet from, otherwise bullet traces looks strange
	static Entity? FakeBulletEntity;

	static GameBullet Copy( GameBullet b ) => new()
	{
		Num = b.Num, Spread = b.Spread, Tracer = b.Tracer, TracerName = b.TracerName, Force = b.Force, Damage = b.Damage,
		Inflictor = b.Inflictor, Attacker = b.Attacker, Src = b.Src, Dir = b.Dir, Callback = b.Callback,
	}; // table.Copy(bullet)

	//################# This makes bullets being able to shoot through the EH @aVoN
	public static void Register()
	{
		// Register EH SENT to the trace class
		StarGate.Trace.Add( "event_horizon" );

		if ( FakeBulletEntity == null || !FakeBulletEntity.IsValid() ) FakeBulletEntity = ents.Create( "info_null" ); // if (SERVER)

		hook.Add( "StarGate.Bullet", "StarGate.EHBullet",
			a =>
			{
				var self = (Entity)a[0]!;
				var bullet = (GameBullet)a[1]!;
				var trace = (TraceRes)a[2]!;
				var e = trace.Entity as EventHorizonEntity; // Fast index
				if ( IsValid( e ) && e!.GetClass() == "event_horizon" )
				{
					// Call the callback (e.g. to draw effects like bullet tracers!)
					if ( bullet.Callback != null )
					{
						var dmg = new Wire.Gmod.DamageInfo();
						dmg.SetDamage( bullet.Damage ); // bullet.Damage or 0
						// GAP: Lua calls bullet.Callback(self,trace,dmg); the engine bullet has Action<TraceResult> (no attacker, no dmginfo).
						bullet.Callback( new TraceResult { Entity = e.Backing, Hit = trace.Hit, HitPos = trace.HitPos, HitNormal = trace.HitNormal, Normal = trace.Normal, Fraction = trace.Fraction, StartPos = trace.StartPos } );
					}
					//####### Just actually "teleport" the bullet serverside!
					if ( e.IsOpen() && !e.ShuttingDown && !e.Unstable_ )
					{
						var target = e.Target; // Quick-Index
						//Draw a bullet tracer into the Entering-EH by a custom effect
						if ( bullet.Tracer != 0 )
						{
							var fx = new EffectData();
							fx.SetStart( bullet.Src );
							fx.SetOrigin( trace.HitPos );
							fx.SetScale( 5000 );
							fx.SetNormal( trace.HitNormal );
							util.Effect( bullet.TracerName ?? "Tracer", fx, true, true );
						}
						if ( e.GetForward().Dot( bullet.Dir ) > 0 ) // Don't teleport this bullet (we shot from the backside!)
						{
							e.EnterEffect( trace.HitPos, math.random( 5, 10 ) );
							e.EmitSound( e.Teleport[math.random( 1, e.Teleport.Count ) - 1], 90, math.random( 90, 110 ) );
							return true;
						}
						var parent = e.GetParent();
						if ( IsValid( parent ) && ( parent as StargateBase )!.IsBlocked( true ) ) return true; // We are blocked by an iris - Don't teleport anything!
						// This timer stops annoying lags (e.g. with the shotgun)
						timer.Simple( 0.07,
							() =>
							{
								// Draw the enter and passing effect on the EH
								if ( !IsValid( e ) ) return;
								e.EnterEffect( trace.HitPos, math.random( 5, 10 ) );
								e.EmitSound( e.Teleport[math.random( 1, e.Teleport.Count ) - 1], 90, math.random( 90, 110 ) );
								if ( !IsValid( target ) ) return;
								var (pos, dir) = e.GetTeleportedVector( trace.HitPos, bullet.Dir ); // Teleported position and direction
								//####### Target-Gate blocked by an iris?
								var parent2 = target!.GetParent() as StargateBase; // The actual stargate device
								if ( IsValid( parent2 ) && parent2!.IsBlocked( true ) )
								{
									parent2.HitIris( null!, pos, dir );
									return;
								}
								//####### Now, fire a new, passed bullet from the other EH
								var bullet2 = Copy( bullet );
								bullet2.Attacker ??= null; // bullet.Attacker = bullet.Attacker or self; GAP: the engine bullet takes an IGameEntity attacker
								if ( bullet2.Attacker == null && self.Backing != null ) bullet2.Attacker = self.Backing;
								if ( bullet2.Tracer > 0 ) bullet2.Tracer = 1; // The bullet, which exits the second EH shall always have a Tracer!
								bullet2.Dir = dir;
								bullet2.Src = pos + 2 * dir;
								if ( FakeBulletEntity == null || !FakeBulletEntity.IsValid() ) FakeBulletEntity = ents.Create( "info_null" ); // fix
								FakeBulletEntity!.FireBullets( bullet2 ); // FIRE ZEH MISSLES!
								// Draw the enter and passing effect on the EH
								target.EnterEffect( pos, math.random( 5, 10 ) );
								target.EmitSound( target.Teleport[math.random( 1, target.Teleport.Count ) - 1], 90, math.random( 90, 110 ) );
							}
						);
					}
					return true; // Tell we override the original bullet!
				}
				return null;
			}
		);
	}
}
