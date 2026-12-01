using System;
using System.Collections.Generic;
using Wire.Cap.Horizon;
using Wire.Cap.Shield;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/puddle_jumper/server/sv_physics.lua. The commented StarGate.Teleport:Add("puddle_jumper", ENT.FixAngles) of the Lua stays a comment.</summary>
public partial class PuddleJumper
{
	static readonly Vec3 ZAxis = Vector( 0, 0, 1 );
	// local FlightPhys: one table for every jumper, its pos / angle stay what the last call set
	static readonly ShadowParams FlightPhys = new()
	{
		SecondsToArrive = 1,
		MaxAngular = 9000,
		MaxAngularDamp = 1000,
		MaxSpeed = 1000000,
		MaxSpeedDamp = 500000, //500000
		DampFactor = 1,
		TeleportDistance = 5000,
	};

	public string[] IgnoreCollisionEnts = {
		"worldspawn",
		"stargate_*",
		"dhd_*",
		"prop_physics",
		"puddle_jumper",
		"sg_vehicle_*",
	};

	// table.HasValue(self.IgnoreCollisionEnts, e:GetClass()): the plain comparison of the Lua, the "*" of the names is not a pattern there
	public bool ShouldIgnoreCollision( Entity e )
	{
		return Array.IndexOf( IgnoreCollisionEnts, e.GetClass() ) >= 0;
	}

	//############## Collison Damage and Vehicle Decelleration on Collision @ WeltEntSturm, RononDex
	public override void PhysicsCollide( CollisionData cdat, PhysObj phys )
	{
		if ( !LiftOff )
		{
			if ( ShouldIgnoreCollision( cdat.HitEntity ) )
			{
				var ephys = cdat.HitEntity.GetPhysicsObject();
				Accel.FWD = math.Approach( Accel.FWD, 10, 100 * ((ephys.GetVelocity().Length + 1) / ephys.GetMass()) );
				CollisionDmg = true;
				timer.Simple( 0.75, () =>
				{
					CollisionDmg = false;
				} );
			}

			if ( cdat.DeltaTime > 0.5 ) //0.5 seconds delay between taking physics damage
			{
				var mass = (cdat.HitEntity.GetClass() == "worldspawn") ? 1000 : cdat.HitObject.GetMass(); //if it's worldspawn use 1000 (worldspawns physobj only has mass 1), else normal mass
				TakeDamage( (cdat.Speed * cdat.Speed * math.Clamp( mass, 0, 1000 )) / 6000000 );
			}
		}
	}

	//######  TO DO: Fix Jumper Angles after teleporting

	public override void PhysicsSimulate( PhysObj phys, double deltatime ) //############## Flight code@ RononDex
	{
		var FWD = GetForward();
		var UP = ZAxis;
		var RIGHT = FWD.Cross( UP ).GetNormalized();

		//########## This automatically closes the door if you fly off from your original position by 200 or 100 units
		if ( Inflight )
		{
			if ( Entered )
			{
				if ( door )
				{
					var NearStart = GetPos().WithinAABox( StartPos!.Value - Vector( 100, 100, 200 ), StartPos.Value + Vector( 100, 100, 200 ) );
					if ( !NearStart )
					{
						Entered = false;
						ToggleDoor();
					}
				}
			}
		}

		if ( IsValid( Pilot ) )
		{
			if ( Inflight )
			{
				// Accelerate
				if ( Pilot!.KeyDown( Vehicle, "FWD" ) )
				{
					if ( Engine )
					{
						if ( epodo )
						{
							if ( WaterLevel() < 1 )
							{
								num = 1750;
							}
							else if ( WaterLevel() > 0 )
							{
								if ( !((ShipShieldGenerator)Shields!).Enabled() )
								{
									num = 1125;
								}
								else
								{
									num = 1750;
								}
							}
						}
						else
						{
							num = 750;
						}
					}
					else
					{
						num = 750;
					}
				}
				else if ( Pilot.KeyDown( Vehicle, "BACK" ) )
				{
					num = -600;
				}
				else
				{
					num = 0;
				}
				Accel.FWD = math.Approach( Accel.FWD, num, 6.75 );

				// Strafe
				if ( Pilot.KeyDown( Vehicle, "RIGHT" ) )
				{
					num2 = 700;
				}
				else if ( Pilot.KeyDown( Vehicle, "LEFT" ) )
				{
					num2 = -700;
				}
				else
				{
					num2 = 0;
				}
				Accel.RIGHT = math.Approach( Accel.RIGHT, num2, 8 );

				// Up and Down
				if ( Pilot.KeyDown( Vehicle, "UP" ) )
				{
					num3 = 700;
				}
				else if ( Pilot.KeyDown( Vehicle, "DOWN" ) )
				{
					num3 = -700;
				}
				else
				{
					num3 = 0;
				}
				Accel.UP = math.Approach( Accel.UP, num3, 8 );

				//Roll
				if ( Pilot.KeyDown( Vehicle, "RL" ) )
				{
					Roll = Roll - 5;
				}
				else if ( Pilot.KeyDown( Vehicle, "RR" ) )
				{
					Roll = Roll + 5;
				}
				else if ( Pilot.KeyDown( Vehicle, "RROLL" ) )
				{
					Roll = 0;
				}

				phys.Wake();
				if ( !Hover )
				{
					if ( Accel.FWD > -200 && Accel.FWD < 200 ) return; //with out this you float
					if ( Accel.UP > -200 && Accel.UP < 200 ) return;
					if ( Accel.RIGHT > -200 && Accel.RIGHT < 200 ) return;
				}

				var ang = Pilot.GetAimVector().Angle();
				var pos = GetPos();

				//########## The tilt when you turn @aVoN
				var velocity = GetVelocity();
				var aim = Pilot.GetAimVector();
				//local ang = aim:Angle();
				var ExtraRoll = math.Clamp( Math.Asin( WorldToLocal( pos + aim ).Y ) * 180 / Math.PI, -45, 45 ); // Extra-roll - When you move into curves, make the shuttle do little curves too according to aerodynamic effects
				var mul = math.Clamp( velocity.Length / 1000, 0, 1 ); // More roll, if faster.
				var oldRoll = ang.R;
				var newRoll = ang.R + Roll - ExtraRoll * mul;
				newRoll = newRoll - Math.Floor( newRoll / 360 ) * 360; // Lua's % with a positive divisor
				ang = ang with { R = newRoll };
				if ( double.IsNaN( ang.R ) ) { ang = ang with { R = oldRoll }; } // fix for nan values what cause despawing/crash.

				if ( !Autopilot )
				{
					FlightPhys.Pos = pos + (FWD * Accel.FWD) + (UP * Accel.UP) + (RIGHT * Accel.RIGHT);
					FlightPhys.Angle = ang; //+ Vector(90 0, 0)
				}
				else
				{
					FlightPhys.Angle = AutoAlignAng!.Value;

					var Aligned = pos.WithinAABox( AutoAlignPos!.Value + Vector( -100, -50, -100 ), AutoAlignPos.Value + Vector( 100, 50, 100 ) );
					double modifierY;
					if ( AutoGate!.GetAngles().Y > 0 )
					{
						modifierY = 180;
					}
					else
					{
						modifierY = -180;
					}

					var currentAng = GetAngles();
					var alignAng = AutoAlignAng;
					bool anglesAligned;
					var newAng = Angle( (currentAng.P + 180 * -1) * -1, currentAng.Y + modifierY, currentAng.R + 180 * -1 );

					if ( (newAng.P > AutoAlignAng!.Value.P - 1 && newAng.P < AutoAlignAng.Value.P + 1) && (newAng.Y > AutoAlignAng.Value.Y - 1 && newAng.Y < AutoAlignAng.Value.Y + 1) )
					{
						anglesAligned = true;
					}
					else
					{
						anglesAligned = false;
					}

					if ( !FinalAlignment )
					{
						if ( !Aligned || !anglesAligned )
						{
							FlightPhys.Pos = AutoAlignPos.Value;
						}
						if ( Aligned && anglesAligned )
						{
							FinalAlignment = true;
						}
					}

					if ( FinalAlignment )
					{
						if ( AutoGate is StargateBase sgb && IsValid( sgb.EventHorizon as Entity ) )
						{
							if ( ((EventHorizonEntity)sgb.EventHorizon!).ValidOpen )
							{
								AutoAccel = math.Approach( AutoAccel, 500, 6.75 );
								FlightPhys.Pos = pos + (FWD * AutoAccel);
							}
						}
					}
				}

				FlightPhys.DeltaTime = deltatime;
				//self.Pilot:SetPos(self:GetPos());
				phys.ComputeShadowControl( FlightPhys );
			}
		}
		if ( !Inflight && HoverAlways )
		{
			phys.Wake();
			FlightPhys.Angle = Angle( 0, GetAngles().Y, 0 );
			FlightPhys.DeltaTime = deltatime;
			FlightPhys.Pos = HoverPos!.Value;
			phys.ComputeShadowControl( FlightPhys );
		}
	}
}
