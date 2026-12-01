using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/puddle_jumper/server/sv_drones.lua. ENT.DronePropFired of the Lua is {D1..D6 = false}, the code indexes it with 1..6 (the D1.. keys are never read): the static DronePropFired of the main file is keyed by the number.</summary>
public partial class PuddleJumper
{
	// ENT.NextUse.DroneFire = CurTime();  (JumperNextUse.DroneFire)
	public void FireDrone()
	{
		if ( (NextUse.DroneFire < CurTime()) && Cloak == null )
		{
			NextUse.DroneFire = CurTime() + 0.5;
			if ( WepPods )
			{
				if ( (On == 1) && DronePropsMade )
				{
					if ( IsValid( DroneProp4 ) )
					{
						On = 2;
						LoadDrones( DroneProp4!.GetPos() );
						DroneProp4.Remove();
						DronePropFired[4] = true;
					}
				}
				else if ( On == 2 )
				{
					if ( IsValid( DroneProp3 ) )
					{
						LoadDrones( DroneProp3!.GetPos() );
						On = 3;
						DroneProp3.Remove();
						DronePropFired[3] = true;
					}
				}
				else if ( On == 3 )
				{
					if ( IsValid( DroneProp1 ) )
					{
						LoadDrones( DroneProp1!.GetPos() );
						On = 4;
						DroneProp1.Remove();
						DronePropFired[1] = true;
					}
				}
				else if ( On == 4 )
				{
					if ( IsValid( DroneProp2 ) )
					{
						LoadDrones( DroneProp2!.GetPos() );
						On = 5;
						DroneProp2.Remove();
						DronePropFired[2] = true;
					}
				}
				else if ( On == 5 )
				{
					if ( IsValid( DroneProp6 ) )
					{
						LoadDrones( DroneProp6!.GetPos() );
						On = 6;
						DroneProp6.Remove();
						DronePropFired[6] = true;
					}
				}
				else if ( On == 6 )
				{
					if ( IsValid( DroneProp5 ) )
					{
						LoadDrones( DroneProp5!.GetPos() );
						On = 1;
						FinalDrone = true;
						DroneProp5.Remove();
						DronePropFired[5] = true;
					}
					DronePropsMade = false;
				}
			}
		}
	}

	public void LoadDrones( Vec3 offset ) //######### @ LightDemon,RononDex
	{
		if ( !Truthy( Cloaked ) ) // Cant fire when cloaked
		{
			if ( epodo ) // Only when pods are open
			{
				if ( CanShoot ) // only if we're not damaged critically
				{
					if ( DroneCount < MaxDrones )
					{
						var pos = GetPos() + GetForward() * -50 + GetUp() * -55;
						var vel = GetVelocity();
						//calculate the drone's position offset. Otherwise it might collide with the launcher
						var e = ents.Create( "drone" );
						e["Parent"] = this;
						e.SetPos( offset );
						e.SetAngles( GetForward().Angle() + Angle( math.random( -2, 2 ), math.random( -2, 2 ), math.random( -2, 2 ) ) );
						e.SetOwner( this ); // Don't collide with this thing here please
						e.Owner = Owner;
						e.Spawn();
						e.SetVelocity( vel );
						EmitSound( Sounds.Drone, 100, math.random( 85, 120 ) );
						DroneCount = DroneCount + 1;
						Drones[e] = true;
						// This is necessary to make the drone not collide and explode with the Jumper when it's moving
						e["CurrentVelocity"] = math.Clamp( vel.Length, 0, DroneMaxSpeed - 500 ) + 500;
						e["CannonVeloctiy"] = vel;
						Drone = e;
					}
				}
			}
		}
	}

	public void RemoveDrones()
	{
		if ( DronePropsMade )
		{
			if ( IsValid( DroneProp1 ) )
			{
				DroneProp1!.Remove();
			}
			if ( IsValid( DroneProp2 ) )
			{
				DroneProp2!.Remove();
			}
			if ( IsValid( DroneProp3 ) )
			{
				DroneProp3!.Remove();
			}
			if ( IsValid( DroneProp4 ) )
			{
				DroneProp4!.Remove();
			}
			if ( IsValid( DroneProp5 ) )
			{
				DroneProp5!.Remove();
			}
			if ( IsValid( DroneProp6 ) )
			{
				DroneProp6!.Remove();
			}
		}
		DronePropsMade = false;
	}

	public Entity CreateDrone( Vec3 pos, int n )
	{
		var e = ents.Create( "prop_physics" );
		e.SetModel( "models/Zup/Drone/drone.mdl" );
		e.SetPos( pos );
		e.SetAngles( GetAngles() );
		e.SetParent( this );
		e.SetOwner( this );
		e.Spawn();
		e.Activate();
		constraint.Weld( e, this, 0, 0, 0, true );
		DronePropFired[n] = false;

		return e;
	}

	public void SpawnDroneProps()
	{
		var pos = GetPos() + GetUp() * -55;
		Vec3 dronePos;
		RemoveDrones();
		for ( var i = 1; i <= 6; i++ )
		{
			if ( !DronePropFired.GetValueOrDefault( i ) )
			{
				if ( i == 1 )
				{
					dronePos = pos + GetRight() * -97.5 + GetUp() * 21.25;
					DroneProp1 = CreateDrone( dronePos, i );
				}
				else if ( i == 2 )
				{
					dronePos = pos + GetRight() * 97.5 + GetUp() * 21.25;
					DroneProp2 = CreateDrone( dronePos, i );
				}
				else if ( i == 3 )
				{
					dronePos = pos + GetRight() * 105 + GetUp() * 35.25;
					DroneProp3 = CreateDrone( dronePos, i );
				}
				else if ( i == 4 )
				{
					dronePos = pos + GetRight() * -105 + GetUp() * 35.25;
					DroneProp4 = CreateDrone( dronePos, i );
				}
				else if ( i == 5 )
				{
					dronePos = pos + GetRight() * 95.5 + GetUp() * 9.25;
					DroneProp5 = CreateDrone( dronePos, i );
				}
				else if ( i == 6 )
				{
					dronePos = pos + GetRight() * -95.5 + GetUp() * 9.25;
					DroneProp6 = CreateDrone( dronePos, i );
				}
			}
		}
		DronePropsMade = true;
	}
}
