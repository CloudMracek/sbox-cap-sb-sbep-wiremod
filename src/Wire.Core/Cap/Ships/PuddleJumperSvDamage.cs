using System;
using System.Collections.Generic;
using Wire.Cap.Shield;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/puddle_jumper/server/sv_damage.lua.</summary>
public partial class PuddleJumper
{
	public override void DoKill( Entity? ply = null ) //######### @ RononDex
	{
		Done = true;
		var velocity = GetForward();

		var effectdata = new EffectData();
		effectdata.SetOrigin( GetPos() );
		effectdata.SetStart( GetUp() );
		util.Effect( "dirtyxplo", effectdata );

		foreach ( var v in ents.FindInSphere( GetPos(), 500 ) )
		{
			if ( v.IsPlayer() && !v.HasGodMode() )
			{
				var allow = hook.Call( "StarGate.Jumper.KillPlayer", v, this ); // hook.Call(name,nil,v,self): the shim's hook.Call has no gamemode argument
				if ( allow == null || Truthy( allow ) )
				{
					v.Kill();
				}
			}
		}

		EmitSound( Sounds.Explosion, 100, 100 );

		foreach ( var v in Gibs.Values )
		{
			var model = v;
			var k = ents.Create( "prop_physics" );
			k.SetPos( GetPos() );
			k.SetAngles( GetAngles() );
			k.SetModel( model );
			k.PhysicsInit( SOLID_VPHYSICS );
			k.SetMoveType( MOVETYPE_VPHYSICS );
			k.SetSolid( SOLID_VPHYSICS );
			k.SetCollisionGroup( COLLISION_GROUP_WORLD );
			k.Activate();
			k.Spawn();
			k.Ignite( 8.5, 0 );
			k.GetPhysicsObject().SetVelocity( velocity * 1000 + VectorRand() * 40000 );
			k.GetPhysicsObject().ApplyForceCenter( velocity * 1000 + VectorRand() * 40000 );
			k.SetColor( Color( 255, 255, 255, math.Approach( 255, 0, 15 ) ) );
			k.Fire( "Kill", "", 10 );
		}

		if ( IsValid( this ) )
		{
			if ( Inflight )
			{
				ExitJumper( Pilot );
				if ( Done )
				{
					if ( IsValid( Pilot ) )
					{
						Pilot!.Kill();
					}
				}
			}
		}

		Remove();
	}

	//######## Make sure we take damage from energy shots @RononDex
	public override void Touch( Entity e )
	{
		if ( IsValid( e ) )
		{
			if ( e.GetClass() == "staff_pulse" ) TakeDamage( 150 );
			if ( e.GetClass() == "energy_pulse" ) TakeDamage( 150 );
		}
	}

	//############ What happens when we take damage, what shall happen when we've taken a lot of damage @RononDex
	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		var sg = Shields as ShipShieldGenerator;
		if ( !IsValid( Shields ) || !sg!.Enabled() || sg.Depleted == true )
		{
			if ( !WaterDamage )
			{
				//###### The wobble's back
				if ( Inflight )
				{
					if ( !LiftOff )
					{
						if ( !CollisionDmg )
						{
							if ( dmg.GetDamage() > 50 )
							{
								SetAngles( GetAngles() + Angle( -35, 15, 10 ) );
							}
						}
					}
				}
			}
			//#### Disable systems when damaged
			if ( !Done )
			{
				EntHealth = EntHealth - (dmg.GetDamage() / 10);

				if ( EntHealth <= 300 )
				{
					if ( Truthy( Cloaked ) )
					{
						ToggleCloak();
					}
					CantCloak = true;
					CanCloak = false;
				}

				if ( EntHealth <= 250 )
				{
					CanShield = false;
					if ( IsValid( Shields ) )
					{
						sg!.CantBeEnabled = true;
					}
					if ( Shielded )
					{
						ToggleShield();
					}
				}

				if ( EntHealth <= 200 )
				{
					CanShoot = false;
				}

				if ( EntHealth <= 100 )
				{
					Engine = false;
				}

				if ( EntHealth <= 50 )
				{
					CanHaveLS = false;
					Hover = false;
				}
			}
		}
	}
}
