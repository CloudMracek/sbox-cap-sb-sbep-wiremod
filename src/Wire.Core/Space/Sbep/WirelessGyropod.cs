using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/entities/wireless_gyropod/shared.lua and init.lua: the Wireless Gyro Pod, steered by the keys of the driver of its pod.
/// cl_init.lua is the client side (WirelessGyropodClInit.cs).
/// </summary>
public partial class WirelessGyropod : Entity
{
	// shared.lua
	// ENT.Type 			= "anim"
	// ENT.Base 			= "base_gmodentity"
	// ENT.PrintName		= "Wireless Gyro Pod"
	// ENT.Author			= "Paradukes, Dataschmuck and LoRAWN"
	// ENT.Spawnable		= false
	// ENT.AdminSpawnable	= false
	public string PrintName = "Wireless Gyro Pod";
	public string Author = "Paradukes, Dataschmuck and LoRAWN";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// ENT.Owner			= nil
	// ENT.SPL				= nil
	// ENT.Firing			= false
	// ENT.Vec				= nil
	// ENT.Pitch			= 0
	// ENT.Yaw				= 0
	// ENT.Roll			= 0
	// ENT.MChange			= false
	// ENT.Speed			= 0
	// ENT.Active			= false
	// ENT.Launchy			= false
	// ENT.Launch			= 0
	// ENT.Land			= true
	// ENT.LandTime		= 0
	// ENT.TakeOff			= false
	// ENT.OldAngle		= Angle( 0, 0, 0 )
	// ENT.EPrs			= false
	// ENT.LTog			= false
	// ENT.MTog			= false
	// ENT.MCC				= false
	// ENT.GPod			= true
	public Entity? SPL;
	public bool Firing = false;
	public Vec3? Vec;
	public double Pitch = 0;
	public double Yaw = 0;
	public double Roll = 0;
	public bool MChange = false;
	public double Speed = 0;
	public bool Active = false;
	public bool Launchy = false;
	public double Launch = 0;
	public bool Land = true;
	public double LandTime = 0;
	public bool TakeOff = false;
	public Ang OldAngle = Angle( 0, 0, 0 );
	public bool EPrs = false;
	public bool LTog = false;
	public bool MTog = false;
	public bool MCC = false;
	public bool GPod = true;

	// init.lua
	//gyropod_advanced coders: Paradukes, DataSchmuck
	//wireless_gyropod coder: LoRAWN
	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	// include( "shared.lua" )

	// local entity_name = "wireless_gyropod"
	const string entity_name = "wireless_gyropod";

	//key mapping
	// local keys = { ... }
	static readonly Dictionary<int, string> keys = new()
	{
		[IN_RELOAD] = "Activate",
		[IN_WALK] = "Freeze",
		[IN_FORWARD] = "Forward",
		[IN_BACK] = "Backward",
		[IN_MOVELEFT] = "RollLeft",
		[IN_MOVERIGHT] = "RollRight",
		[IN_LEFT] = "Left", //change this to something that does not manipulate the vehicle view
		[IN_RIGHT] = "Right", //change this to something that does not manipulate the vehicle view
		[IN_JUMP] = "Up",
		[IN_DUCK] = "Down", //change this to something that does not manipulate the vehicle view
		[IN_SPEED] = "Level",
		[IN_ATTACK2] = "RollLock",
		// not used atm
		[IN_ATTACK] = "Mouse1",
		[IN_ZOOM] = "Zoom",
	};

	/// <summary>The file level of init.lua: the sound precaches and the KeyPress / KeyRelease hooks.</summary>
	public static void Load()
	{
		util.PrecacheSound( "ambient/atmosphere/outdoor2.wav" );
		util.PrecacheSound( "ambient/atmosphere/indoor1.wav" );
		util.PrecacheSound( "buttons/button1.wav" );
		util.PrecacheSound( "buttons/button18.wav" );
		util.PrecacheSound( "buttons/button6.wav" );
		util.PrecacheSound( "buttons/lever7.wav" );

		//hook into keypressed events
		hook.Add( "KeyPress", entity_name + "_keypressed", a =>
		{
			var ply = (Entity?)a[0];
			var key = (int)N( a[1] );
			if ( !keys.ContainsKey( key ) ) return null;
			foreach ( var v in ents.FindByClass( entity_name ) )
			{
				var pod = ((WirelessGyropod)v).GetPod();
				if ( pod != null && pod.GetDriver() == ply && pod.IsVehicle() )
				{
					v.TriggerInput( keys[key], 1.0 );
				}
			}
			return null;
		} );

		//hook into keyreleased events
		hook.Add( "KeyRelease", entity_name + "_keyreleased", a =>
		{
			var ply = (Entity?)a[0];
			var key = (int)N( a[1] );
			if ( !keys.ContainsKey( key ) ) return null;
			foreach ( var v in ents.FindByClass( entity_name ) )
			{
				var pod = ((WirelessGyropod)v).GetPod();
				if ( pod != null && pod.GetDriver() == ply && pod.IsVehicle() )
				{
					v.TriggerInput( keys[key], 0.0 );
				}
			}
			return null;
		} );
	}

	static double N( object? v ) => v is double d ? d : v is int i ? i : throw new InvalidOperationException( "attempt to perform arithmetic on a " + (v == null ? "nil" : v.GetType().Name) + " value" );

	/// <summary>A Lua Vector whose components are assigned one by one (self.velocity.x = ...).</summary>
	public sealed class MVec
	{
		public double x, y, z;
	}

	public Entity? Pod;
	public bool frozen, playing, weighted;
	public MVec velocity = new();
	public List<Entity> AllGyroConstraints = new();
	public List<object?> MoveTable = new();
	public double GyroMass;
	public double frontlength, rearlength, rightwidth, leftwidth, heaviest;
	public bool SystemOn, FreezeOn, LevelOn, RollLockOn;
	public MVec rotation = new();
	public MVec axialinput = new();
	public double PMult, YaMult, RMult, TMult;
	public double SpdL, Damper;
	public bool ViewDelay;
	public CSoundPatch? HighEngineSound, LowDroneSound;

	//initializes the gyropod
	public override void Initialize()
	{
		SetName( entity_name );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		var phys = GetPhysicsObject();
		if ( IsValid( phys ) ) { phys!.Wake(); }
		//CHANGED INTERNALLY
		frozen = false;
		playing = false;
		weighted = false;
		//axial speeds (forward, right, up)
		velocity = new MVec();
		//weight/force related fields
		AllGyroConstraints = new();
		MoveTable = new();
		GyroMass = 0;
		frontlength = 1;
		rearlength = 1;
		rightwidth = 1;
		leftwidth = 1;
		heaviest = 1;
		//CHANGEABLE BY USER INPUT
		SystemOn = false;
		FreezeOn = false;
		LevelOn = false;
		RollLockOn = false;
		//angular speeds (pitch, yaw, roll), changeable by user
		rotation = new MVec();
		//axial inputs (forward, right, up), changeable by user
		axialinput = new MVec();
		//speed multipliers, maybe make them dependent on the mass of the ship (TMult)? Or perhaps mouse sensitivity (PMult,YaMult,RMult)?
		PMult = 1;
		YaMult = 1;
		RMult = 2;
		TMult = 50;
		SpdL = 1000;
		Damper = 100;
	}

	//updates the gyropod at a fixed rate (0.01)
	public override bool Think()
	{
		Func<double, double> round = math.Round;
		Func<double, double, double, double> clamp = math.Clamp;
		Func<double, double> abs = Math.Abs;
		AllGyroConstraints = constraint.GetAllConstrainedEntities( this );
		//get input src, velocity src and sound src
		Entity soundsrc = this, velocitysrc = this;
		Entity? driver = null;
		if ( Pod != null && IsValid( Pod ) )
		{
			driver = Pod.GetDriver();
			soundsrc = Pod;
		}
		if ( IsValid( GetParent() ) ) velocitysrc = GetParent()!;
		var localvel = WorldToLocal( velocitysrc.GetVelocity() + GetPos() );
		var speed = round( localvel.Length );
		//update fields related to the users inputs
		updateGyroPitchYaw( driver );
		updateGyroVelocity( localvel );
		//enable/disable gravity
		if ( SystemOn && !weighted ) weighted = !EnableGyroWeight( true );
		if ( !SystemOn && weighted ) weighted = !EnableGyroWeight( false );
		//enable/disable freezing
		if ( FreezeOn && !frozen )
		{
			soundsrc.EmitSound( "buttons/lever7.wav" );
			frozen = !EnableMot( false );
		}
		if ( !FreezeOn && frozen )
		{
			soundsrc.EmitSound( "buttons/lever6.wav" );
			frozen = !EnableMot( true );
		}
		//enable/disable engine sounds
		if ( SystemOn )
		{
			if ( !playing )
			{
				soundsrc.EmitSound( "buttons/button1.wav" );
				playing = EnableEngineSounds( soundsrc, true );
			}
			//changing sounds based on speed
			var normSpeed = clamp( abs( speed ), 0, SpdL ) / SpdL;
			HighEngineSound!.ChangeVolume( normSpeed, 0 );
			HighEngineSound.ChangePitch( normSpeed * 255, 0 );
			LowDroneSound!.ChangePitch( normSpeed * 255, 0 );
		}
		if ( !SystemOn && playing )
		{
			soundsrc.EmitSound( "buttons/button18.wav" );
			playing = EnableEngineSounds( soundsrc, false );
		}
		//apply forces
		updateForces( GetPos(), speed );
		NextThink( CurTime() + 0.01 );
		return true;
	}

	// 1. update pitch yaw roll

	//updates the pitch and yaw of the gyropod
	public void updateGyroPitchYaw( Entity? GyroDriver )
	{
		if ( SystemOn )
		{
			if ( GyroDriver != null && IsValid( GyroDriver ) )
			{
				AimByMouse( GyroDriver );
			}
			else
			{
				ViewDelay = true;
			}
		}
	}

	//retrieves the view direction of the vehicle driver and translates it to pitch and yaw (acceleration?)
	public void AimByMouse( Entity GyroDriver )
	{
		Func<double, double, double, double> clamp = math.Clamp;
		//small delay before mouse look is enabled
		if ( ViewDelay )
		{
			timer.Simple( 1.5, () => { ViewDelay = false; } );
			return;
		}
		GyroDriver.CrosshairEnable();
		var pmf = PodModelFix( Pod );
		Vec3 PodPos = Pod!.GetPos(), PodUp = Pod.GetUp();
		var PodAim = GyroDriver.GetAimVector();
		var PRel = PodPos + PodAim * 100;
		//pitch
		var FDistP = PRel.Distance( PodPos + PodUp * 500 );
		var BDistP = PRel.Distance( PodPos - PodUp * 500 );
		var PitchA = clamp( (FDistP - BDistP) * 0.03, -7, 7 );
		rotation.x = 0;
		if ( (PitchA > 0.3) ) rotation.x = (PitchA - 0.3);
		if ( (PitchA < -0.3) ) rotation.x = (PitchA + 0.3);
		//yaw
		var FDistY = PRel.Distance( PodPos - pmf );
		var BDistY = PRel.Distance( PodPos + pmf );
		var YawA = clamp( (BDistY - FDistY) * 0.03, -7, 7 );
		rotation.y = 0;
		if ( (YawA > 0.3) ) rotation.y = (YawA - 0.3);
		if ( (YawA < -0.3) ) rotation.y = (YawA + 0.3);
	}

	//fixes the bug where some vehicles are rotated 90 degrees
	public Vec3 PodModelFix( Entity? pod )
	{
		if ( pod != null && IsValid( pod ) )
		{
			var model = pod.GetModel();
			if ( (model.Contains( "carseat" ) || model.Contains( "nova" ) || model.Contains( "prisoner_pod_inner" )) ) // string.find( model, "carseat" ): the three patterns have no magic characters
			{
				return pod.GetRight() * 500;
			}
			return pod.GetForward() * -500;
		}
		return GetRight() * 500;
	}

	// 2. update axial speeds

	//updates the velocity of the gyropod
	public void updateGyroVelocity( Vec3 velocity_ )
	{
		if ( SystemOn )
		{
			velocity.x = adjustSpeed( axialinput.x, velocity.x, TMult, Damper );
			velocity.y = adjustSpeed( axialinput.y, velocity.y, TMult, Damper );
			velocity.z = adjustSpeed( axialinput.z, velocity.z, TMult, Damper );
		}
		else
		{
			velocity.x = velocity_.X;
			velocity.y = -velocity_.Y;
			velocity.z = velocity_.Z;
		}
		//limit speed
		if ( (velocity.x > SpdL) ) velocity.x = SpdL;
		if ( (velocity.x < -SpdL) ) velocity.x = -SpdL;
		if ( (velocity.z > SpdL) ) velocity.z = SpdL;
		if ( (velocity.z < -SpdL) ) velocity.z = -SpdL;
		if ( (velocity.y > SpdL) ) velocity.y = SpdL;
		if ( (velocity.y < -SpdL) ) velocity.y = -SpdL;
	}

	//accelerates in the direction of signum, else dampens the speed
	public double adjustSpeed( double signum, double speed, double mult, double damper )
	{
		if ( (signum == 0) ) return (speed + (-speed / damper));
		return (speed + (signum * mult));
	}

	// 3. enable/disable gyro weighting, calculates the forces that are applied to the gyropod

	//updates the weight and movable objects linked to this gyropod
	public bool EnableGyroWeight( bool on )
	{
		Func<double, double> rnd = math.Round;
		//empty table and reset gyro mass
		table.Empty( MoveTable );
		GyroMass = 0;
		//gravity is turned on if gyropod is off
		if ( (!on) )
		{
			return EnableGrav( true );
		}
		//else calculate the new gyro mass and update the table of movable objects
		var pos = GetPos();
		var fw = pos + (GetForward() * 5000);
		var bk = pos + (GetForward() * -5000);
		var rt = pos + (GetRight() * 5000);
		var lt = pos + (GetRight() * -5000);
		//get gyro mass and determine which entities are at the edges of the contraption
		var PhysTable = recalculateWeightAndBounds( fw, bk, rt, lt );
		double fEnt = frontlength, bEnt = rearlength, rEnt = rightwidth, lEnt = leftwidth, hEnt = heaviest;
		//update moveable table
		double GyroParentIndex = 0;
		if ( IsValid( GetParent() ) ) GyroParentIndex = GetParent()!.EntIndex();
		foreach ( var i_ in PhysTable.ToArray() )
		{
			var i = (Entity)i_!;
			var iphys = i.GetPhysicsObject()!;
			var ipos = i.GetPos();
			var idx = i.EntIndex();
			if ( (rnd( ipos.Distance( fw ) ) == fEnt) || (rnd( ipos.Distance( bk ) ) == bEnt) || (rnd( ipos.Distance( rt ) ) == rEnt)
				|| (rnd( ipos.Distance( lt ) ) == lEnt) || (rnd( iphys.GetMass() ) == hEnt) || (idx == GyroParentIndex) )
			{
				table.insert( MoveTable, i );
			}
		}
		return EnableGrav( false );
	}

	//Turns on/off gravity for all constrained entities
	public bool EnableGrav( bool on )
	{
		var constrained = AllGyroConstraints;
		foreach ( var ents_ in constrained.ToArray() )
		{
			if ( (IsValid( ents_ )) )
			{
				var phys = ents_.GetPhysicsObject()!;
				phys.EnableDrag( false );
				phys.EnableGravity( on );
			}
		}
		return on;
	}

	//recalculates the gyropods mass and bounds
	public List<object?> recalculateWeightAndBounds( Vec3 gyrofor, Vec3 gyroback, Vec3 gyroright, Vec3 gyroleft )
	{
		Func<double, double> rnd = math.Round;
		List<object?> MassTable = new(), FrontDist = new(), BackDist = new(), RightDist = new(), LeftDist = new(), PhysTable = new();
		foreach ( var ents_ in AllGyroConstraints.ToArray() )
		{
			if ( (IsValid( ents_ )) )
			{
				var mass = ents_.GetPhysicsObject()!.GetMass();
				var pos = ents_.GetPos();
				GyroMass = (GyroMass + mass);
				if ( (mass > 10) )
				{
					table.insert( MassTable, mass );
					table.insert( FrontDist, pos.Distance( gyrofor ) );
					table.insert( BackDist, pos.Distance( gyroback ) );
					table.insert( RightDist, pos.Distance( gyroright ) );
					table.insert( LeftDist, pos.Distance( gyroleft ) );
					table.insert( PhysTable, ents_ );
				}
			}
		}
		//get the maxima of each table
		table.SortDesc( MassTable );
		table.sort( FrontDist );
		table.sort( BackDist );
		table.sort( RightDist );
		table.sort( LeftDist );
		frontlength = First( FrontDist );
		rearlength = First( BackDist );
		rightwidth = First( RightDist );
		leftwidth = First( LeftDist );
		heaviest = First( MassTable );
		return PhysTable;
	}

	/// <summary>rnd( t[1] ): math.Round of an empty table's first slot is an error.</summary>
	static double First( List<object?> t ) => t.Count > 0 ? math.Round( (double)t[0]! ) : throw new InvalidOperationException( "bad argument #1 to 'Round' (number expected, got nil)" );

	// 4. Freezes/ Unfreezes the contraption at its current location and rotation

	//Freeze/Thaw all constrained entities
	public bool EnableMot( bool status )
	{
		var constrained = AllGyroConstraints;
		foreach ( var ents_ in constrained.ToArray() )
		{
			if ( (IsValid( ents_ )) )
			{
				var phys = ents_.GetPhysicsObject()!;
				phys.EnableMotion( status );
				phys.Wake();
			}
		}
		return status;
	}

	// 5. Enables/Disables the sounds emitted by the gyropod

	//start or stop engine sounds
	public bool EnableEngineSounds( Entity soundsrc, bool status )
	{
		if ( (status) )
		{
			if ( HighEngineSound != null || LowDroneSound != null )
			{
				HighEngineSound!.Stop();
				LowDroneSound!.Stop();
			}
			HighEngineSound = CreateSound( soundsrc, Sound( "ambient/atmosphere/outdoor2.wav" ) );
			LowDroneSound = CreateSound( soundsrc, Sound( "ambient/atmosphere/indoor1.wav" ) );
			HighEngineSound!.Play();
			LowDroneSound!.Play();
			return true;
		}
		if ( HighEngineSound != null || LowDroneSound != null )
		{
			HighEngineSound!.FadeOut( 1 );
			LowDroneSound!.FadeOut( 1 );
		}
		return false;
	}

	// 6. Applies the user input to the gyropod

	//updates the movement, rotation and forces applied to the gyropod and its linked entities
	public void updateForces( Vec3 gyropos, double speed )
	{
		if ( !SystemOn )
		{
			return;
		}
		//increase pitch yaw during high speeds
		//TODO: clamp NTC to a reasonable amount, maybe first normalize speed...
		double NTC = 1;
		//if speed > 75 then
		//	NTC = speed / 75
		//end
		//apply forces and movement to all props in the move table (see GyroWeight)
		foreach ( var c in MoveTable.ToArray() )
		{
			applyForce( c as Entity, NTC, gyropos );
		}
	}

	//applies the angular and directional velocity to target, also applies torque
	public void applyForce( Entity? target, double NTC, Vec3 pos )
	{
		if ( (!IsValid( target )) ) return;
		//calculate rotational forces
		var mass = GyroMass * 0.5 * NTC;
		var pF = rotation.x * PMult * mass;
		var yF = rotation.y * YaMult * mass;
		var rF = rotation.z * RMult * mass;
		if ( RollLockOn )
		{
			rF = 0;
			//use roll input for strafing
			velocity.y = adjustSpeed( rotation.z, velocity.y, TMult, Damper );
		}
		if ( LevelOn )
		{
			var angles = GetAngles();
			pF = -math.NormalizeAngle( angles.P * 0.05 ) * PMult * mass;
			rF = -math.NormalizeAngle( angles.R * 0.05 ) * RMult * mass;
			//use roll input for strafing
			velocity.y = adjustSpeed( rotation.z, velocity.y, TMult, Damper );
		}
		//get force apply positions
		var forceApplyPosFront = pos + GetForward() * frontlength;
		var forceApplyPosBack = pos + GetForward() * -rearlength;
		var forceApplyPosRight = pos + GetRight() * rightwidth;
		var forceApplyPosLeft = pos + GetRight() * -leftwidth;
		//set velocities
		var phys = target!.GetPhysicsObject()!;
		phys.SetVelocity( (GetForward() * velocity.x) + (GetUp() * velocity.z) + (GetRight() * velocity.y) );
		phys.AddAngleVelocity( -phys.GetAngleVelocity() );
		//apply forces
		phys.ApplyForceOffset( GetUp() * -pF, forceApplyPosFront );
		phys.ApplyForceOffset( GetUp() * pF, forceApplyPosBack );
		phys.ApplyForceOffset( GetRight() * -yF, forceApplyPosFront );
		phys.ApplyForceOffset( GetRight() * yF, forceApplyPosBack );
		phys.ApplyForceOffset( GetUp() * -rF, forceApplyPosRight );
		phys.ApplyForceOffset( GetUp() * rF, forceApplyPosLeft );
	}

	// 7. Hooks these entities into the keypressed/keyreleased events, processes user inputs

	//get the pod this gyro is linked to
	public Entity? GetPod()
	{
		return Pod;
	}

	//triggers the behavior associated with the keys
	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "Activate") ) { SystemOn = ZeroCheck( value, !SystemOn, SystemOn ); return; }
		if ( (iname == "Freeze") ) { FreezeOn = ZeroCheck( value, !FreezeOn, FreezeOn ); return; }
		if ( (iname == "Level") ) { LevelOn = ZeroCheck( value, true, false ); return; }
		if ( (iname == "RollLock") ) { RollLockOn = ZeroCheck( value, true, false ); return; }
		if ( (iname == "Forward") ) { axialinput.x = axialinput.x + ZeroCheck( value, 1, -1 ); return; }
		if ( (iname == "Backward") ) { axialinput.x = axialinput.x + ZeroCheck( value, -1, 1 ); return; }
		if ( (iname == "Right") ) { axialinput.y = axialinput.y + ZeroCheck( value, 1, -1 ); return; }
		if ( (iname == "Left") ) { axialinput.y = axialinput.y + ZeroCheck( value, -1, 1 ); return; }
		if ( (iname == "Up") ) { axialinput.z = axialinput.z + ZeroCheck( value, 1, -1 ); return; }
		if ( (iname == "Down") ) { axialinput.z = axialinput.z + ZeroCheck( value, -1, 1 ); return; }
		if ( (iname == "RollRight") ) { rotation.z = rotation.z + ZeroCheck( value, 1, -1 ); return; }
		if ( (iname == "RollLeft") ) { rotation.z = rotation.z + ZeroCheck( value, -1, 1 ); return; }
	}

	//performs a simple zero check
	public T ZeroCheck<T>( object? value, T val1, T val2 )
	{
		if ( !(value is double or int && N( value ) == 0) ) return val1; else return val2;
	}

	// 8. Stuff used to initialize/clean up the gyropod

	//link the gyro to a pod
	public bool Link( Entity? pod )
	{
		if ( pod == null ) return false;
		Pod = pod;
		return true;
	}

	//clear all gyro constraints
	public override void OnRemove()
	{
		var constrained = AllGyroConstraints;
		foreach ( var ents_ in constrained.ToArray() )
		{
			if ( (IsValid( ents_ )) )
			{
				var phys = ents_.GetPhysicsObject();
				if ( IsValid( phys ) )
				{
					phys!.EnableDrag( true );
					phys.EnableGravity( true );
				}
			}
		}
	}
}
