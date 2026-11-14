using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/entities/gyropod_advanced/shared.lua and init.lua: the Advanced Gyro Pod, which flies every entity constrained to it.
/// cl_init.lua is the client side (GyropodAdvancedClInit.cs).
/// </summary>
public partial class GyropodAdvanced : Entity
{
	// shared.lua
	// ENT.Type 			= "anim"
	// ENT.Base 			= "base_gmodentity"
	// ENT.PrintName			= "Advanced Gyro Pod"
	// ENT.Author			= "Paradukes and Data"
	// ENT.Spawnable			= false
	// ENT.AdminSpawnable		= false
	public string PrintName = "Advanced Gyro Pod";
	public string Author = "Paradukes and Data";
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
	// ENT.LandTime			= 0
	// ENT.TakeOff			= false
	// ENT.OldAngle			= Angle( 0, 0, 0 )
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
	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	//include('entities/base_wire_entity/init.lua')
	// include( 'shared.lua' )

	/// <summary>The file level of init.lua: the sound precaches and the dupe modifier.</summary>
	public static void Load()
	{
		util.PrecacheSound( "ambient/atmosphere/outdoor2.wav" );
		util.PrecacheSound( "ambient/atmosphere/indoor1.wav" );
		util.PrecacheSound( "buttons/button1.wav" );
		util.PrecacheSound( "buttons/button18.wav" );
		util.PrecacheSound( "buttons/button6.wav" );
		util.PrecacheSound( "buttons/combine_button3.wav" );
		util.PrecacheSound( "buttons/combine_button2.wav" );
		util.PrecacheSound( "buttons/lever7.wav" );

		duplicator.RegisterEntityModifier( "SBEPGyroAdv", ( a, b, c ) => { } );
	}

	// The fields of the entity table that init.lua sets.
	public Entity? Pod;
	public Entity? GyroDriver;
	public Entity? entorpod;
	public List<Entity> LogicCases = new();
	public List<Entity> AllGyroConstraints = new();
	public List<object?> PhysTable = new();
	public List<object?> FrontDist = new();
	public List<object?> BackDist = new();
	public List<object?> RightDist = new();
	public List<object?> LeftDist = new();
	public List<object?> MassTable = new();
	public List<object?> MoveTable = new();
	public bool SystemOn, FreezeOn, AimModeOn;
	public double PMult, RMult, YaMult, TMult, SpdL, Damper;
	public double Forw, Back, SLeft, SRight, HUp, HDown, RollLeft, RollRight;
	public double GyroPitchUp, GyroPitchDown, GyroYawLeft, GyroYawRight;
	public bool GyroLvl, RollLock;
	public Vec3 TarPos;
	public double ModeOut, GyroMass, GyroLevelerOut, GyroParentIndex;
	public bool OnPlanet, GravTrigger;
	public double Debug;
	public double GyroPitch, GyroYaw, PitchAbs, RollAbs, YawAbs, SpAbs, LatAbs, VertAbs;
	public bool freezetrigger, AimSound, plantrigger, gyroenginesound, weighttrigger, ViewDelay;
	public double GyroSpeed, VSpeed, HSpeed, FreezeOut, OnOut;
	public double ViewDelayOut;
	public double XMult, YMult, ZMult;
	public double HighEngineVolume, HighEnginePitch, LowDronePitch;
	public CSoundPatch? HighEngineSound, LowDroneSound;
	public double WLRM;
	public double frontlength, rearlength, rightwidth, leftwidth;
	public Vec3 T90;
	public double Tmod;

	// The globals of init.lua (no `local`): they are shared by every pod.
	static Ang lastshipangle;
	static double GyroPitchComp;
	static double NTC;
	static Entity? entorpar;

	static double N( object? v ) => v is double d ? d : v is int i ? i : throw new InvalidOperationException( "attempt to perform arithmetic on a " + (v == null ? "nil" : v.GetType().Name) + " value" );

	/// <summary>The arithmetic of Lua on a table slot that is nil is an error.</summary>
	static double Round1( List<object?> t ) => t.Count > 0 ? math.Round( (double)t[0]! ) : throw new InvalidOperationException( "bad argument #1 to 'Round' (number expected, got nil)" );

	public override void Initialize()
	{
		SetName( "advanced_gyropod" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetMaterial( "spacebuild/SBLight5" );
		Inputs = WireLib.CreateSpecialInputs( this, new[] { "Activate", "Forward", "Back", "SpeedAbs", "MoveLeft", "MoveRight", "Lateral", "MoveUp", "MoveDown", "Vertical", "RollLeft", "RollRight", "RollAbs",
								"PitchUp", "PitchDown", "PitchAbs", "YawLeft", "YawRight", "YawAbs", "PitchMult", "YawMult", "RollMult", "ThrustMult", "MPH Limit", "Damper", "Level", "Roll Lock", "Freeze", "AimMode",
								"AimX", "AimY", "AimZ", "AimVec" }, new[] { "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL",
								"NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "VECTOR" } );
		Outputs = WireLib.CreateSpecialOutputs( this, new[] { "On", "Frozen", "Targeting Mode", "MPH", "KmPH", "Leveler", "Total Mass", "Props Linked", "Angles" }, new[] { "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL", "ANGLE" } );
		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.Wake();
		}
		LogicCases = ents.FindByClass( "logic_case" );
		AllGyroConstraints = new();
		PhysTable = new();
		FrontDist = new();
		BackDist = new();
		RightDist = new();
		LeftDist = new();
		MassTable = new();
		MoveTable = new();
		SystemOn = false;
		FreezeOn = false;
		AimModeOn = false;
		PMult = 1;
		RMult = 1;
		YaMult = 1;
		TMult = 1;
		SpdL = 250;
		Damper = 5;
		Forw = 0;
		Back = 0;
		SLeft = 0;
		SRight = 0;
		HUp = 0;
		HDown = 0;
		RollLeft = 0;
		RollRight = 0;
		GyroPitchUp = 0;
		GyroPitchDown = 0;
		GyroYawLeft = 0;
		GyroYawRight = 0;
		GyroLvl = false;
		RollLock = false;
		TarPos = Vector( 0, 0, 0 );
		ModeOut = 0;
		GyroMass = 0;
		GyroLevelerOut = 0;
		GyroParentIndex = 0;
		lastshipangle = Angle( 0, 0, 0 );
		OnPlanet = true;
		GravTrigger = true;
		GyroPitchComp = 0;
		Debug = 0;
		GyroPitch = 0;
		GyroYaw = 0;
		PitchAbs = 0;
		RollAbs = 0;
		YawAbs = 0;
		SpAbs = 0;
		LatAbs = 0;
		VertAbs = 0;
	}

	public List<Dictionary<string, object?>>? Inputs, Outputs;

	/// <summary>`value ~= 0`</summary>
	static bool NZ( object? value ) => !(value is double or int && N( value ) == 0);

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "Activate") )
		{
			if ( NZ( value ) )
			{
				SystemOn = true;
			}
			else
			{
				SystemOn = false;
			}
		}
		else if ( (iname == "Freeze") )
		{
			if ( NZ( value ) )
			{
				FreezeOn = true;
			}
			else
			{
				FreezeOn = false;
			}
		}
		else if ( (iname == "AimMode") )
		{
			if ( NZ( value ) )
			{
				AimModeOn = true;
			}
			else
			{
				AimModeOn = false;
			}
		}
		else if ( (iname == "Forward") )
		{
			if ( NZ( value ) )
			{
				Forw = 1;
			}
			else
			{
				Forw = 0;
			}
		}
		else if ( (iname == "Back") )
		{
			if ( NZ( value ) )
			{
				Back = 1;
			}
			else
			{
				Back = 0;
			}
		}
		else if ( (iname == "SpeedAbs") )
		{
			SpAbs = N( value );
		}
		else if ( (iname == "MoveLeft") )
		{
			if ( NZ( value ) )
			{
				SLeft = 1;
			}
			else
			{
				SLeft = 0;
			}
		}
		else if ( (iname == "MoveRight") )
		{
			if ( NZ( value ) )
			{
				SRight = 1;
			}
			else
			{
				SRight = 0;
			}
		}
		else if ( (iname == "Lateral") )
		{
			LatAbs = N( value );
		}
		else if ( (iname == "MoveUp") )
		{
			if ( NZ( value ) )
			{
				HUp = 1;
			}
			else
			{
				HUp = 0;
			}
		}
		else if ( (iname == "MoveDown") )
		{
			if ( NZ( value ) )
			{
				HDown = 1;
			}
			else
			{
				HDown = 0;
			}
		}
		else if ( (iname == "Vertical") )
		{
			VertAbs = N( value );
		}
		else if ( (iname == "RollLeft") )
		{
			if ( NZ( value ) )
			{
				RollLeft = 1;
			}
			else
			{
				RollLeft = 0;
			}
		}
		else if ( (iname == "RollRight") )
		{
			if ( NZ( value ) )
			{
				RollRight = 1;
			}
			else
			{
				RollRight = 0;
			}
		}
		else if ( (iname == "RollAbs") )
		{
			RollAbs = N( value );
		}
		else if ( (iname == "PitchUp") )
		{
			if ( NZ( value ) )
			{
				GyroPitchUp = 1;
			}
			else
			{
				GyroPitchUp = 0;
			}
		}
		else if ( (iname == "PitchDown") )
		{
			if ( NZ( value ) )
			{
				GyroPitchDown = 1;
			}
			else
			{
				GyroPitchDown = 0;
			}
		}
		else if ( (iname == "PitchAbs") )
		{
			PitchAbs = N( value );
		}
		else if ( (iname == "YawLeft") )
		{
			if ( NZ( value ) )
			{
				GyroYawLeft = 1;
			}
			else
			{
				GyroYawLeft = 0;
			}
		}
		else if ( (iname == "YawRight") )
		{
			if ( NZ( value ) )
			{
				GyroYawRight = 1;
			}
			else
			{
				GyroYawRight = 0;
			}
		}
		else if ( (iname == "YawAbs") )
		{
			YawAbs = N( value );
		}
		else if ( (iname == "PitchMult") )
		{
			if ( NZ( value ) )
			{
				PMult = N( value );
			}
			else
			{
				PMult = 1;
			}
		}
		else if ( (iname == "YawMult") )
		{
			if ( NZ( value ) )
			{
				YaMult = N( value );
			}
			else
			{
				YaMult = 1;
			}
		}
		else if ( (iname == "RollMult") )
		{
			if ( NZ( value ) )
			{
				RMult = N( value );
			}
			else
			{
				RMult = 1;
			}
		}
		else if ( (iname == "ThrustMult") )
		{
			if ( NZ( value ) )
			{
				TMult = N( value );
			}
			else
			{
				TMult = 1;
			}
		}
		else if ( (iname == "AimX") )
		{
			TarPos = TarPos with { X = N( value ) };
		}
		else if ( (iname == "AimY") )
		{
			TarPos = TarPos with { Y = N( value ) };
		}
		else if ( (iname == "AimZ") )
		{
			TarPos = TarPos with { Z = N( value ) };
		}
		else if ( (iname == "AimVec") )
		{
			TarPos = (Vec3)value!;
		}
		else if ( (iname == "MPH Limit") )
		{
			if ( NZ( value ) )
			{
				SpdL = math.Clamp( Math.Abs( N( value ) ), 0, 999 );
			}
			else
			{
				SpdL = 250;
			}
		}
		else if ( (iname == "Damper") )
		{
			if ( NZ( value ) )
			{
				Damper = math.Clamp( Math.Abs( N( value ) ), 0.1, 30 );
			}
			else
			{
				Damper = 5;
			}
		}
		else if ( (iname == "Level") )
		{
			if ( NZ( value ) )
			{
				GyroLevelerOut = 1;
				GyroLvl = true;
			}
			else
			{
				GyroLevelerOut = 0;
				GyroLvl = false;
			}
		}
		else if ( (iname == "Roll Lock") )
		{
			if ( NZ( value ) )
			{
				//self.RollLockOut = 1
				RollLock = true;
			}
			else
			{
				//self.RollLockOut = 0
				RollLock = false;
			}
		}
	}

	public override bool Think()
	{
		//speed up math
		Func<double, double> abs = Math.Abs;
		Func<double, double> round = math.Round;
		Func<double, double, double, double> clamp = math.Clamp;
		var gyroshipangles = GetAngles();
		//Determines whether stuff comes from vehicle or entity
		if ( Pod != null && IsValid( Pod ) )
		{
			GyroDriver = Pod.GetDriver();
			entorpod = Pod;
		}
		else
		{
			entorpod = this;
		}
		//Determines whether to get local velocity from the Gyropod, or the entity it is parented to, if it exists
		if ( IsValid( GetParent() ) )
		{
			entorpar = GetParent();
		}
		else
		{
			entorpar = this;
		}
		var entpos = GetPos();
		var entorparvel = entorpar!.GetVelocity();
		//most of the features rely on these numbers
		var localentorparvel = WorldToLocal( entorparvel + entpos );
		var speedmph = round( localentorparvel.Length / 17.6 );

		//convert toggled to non-toggled for freezing
		if ( FreezeOn )
		{
			if ( !freezetrigger )
			{
				entorpod.EmitSound( "buttons/lever7.wav" );
				FreezeMotion();
			}
			GyroSpeed = 0;
			VSpeed = 0;
			HSpeed = 0;
			FreezeOut = 1;
		}
		else
		{
			if ( freezetrigger )
			{
				entorpod.EmitSound( "buttons/button6.wav" );
				FreezeMotion();
			}
			FreezeOut = 0;
		}

		if ( AimModeOn )
		{
			ModeOut = 1;
			if ( !AimSound )
			{
				entorpod.EmitSound( "buttons/combine_button3.wav" );
				AimSound = true;
			}
			if ( SystemOn )
			{
				AimByTarPos();
			}
		}
		else
		{
			//increase pitch yaw during high speeds
			if ( speedmph > 75 )
			{
				NTC = speedmph / 75;
			}
			else
			{
				NTC = 1;
			}
			ModeOut = 0;
			if ( AimSound )
			{
				entorpod.EmitSound( "buttons/combine_button2.wav" );
				AimSound = false;
			}
			if ( SystemOn )
			{
				if ( GyroDriver != null && IsValid( GyroDriver ) )
				{
					AimByMouse();
				}
				else
				{
					GyroPitch = ((GyroPitchDown - GyroPitchUp) + PitchAbs) * 2;
					GyroYaw = (GyroYawLeft - GyroYawRight) + YawAbs;
					ViewDelay = true;
				}
			}
		}

		if ( SystemOn )
		{
			OnOut = 1;
			OnPlanet = false;
			plantrigger = true;
			// if self.GravTrigger then
			// self:Gravity()
			// self.GravTrigger = false
			// end
			if ( !gyroenginesound )
			{
				AllGyroConstraints = constraint.GetAllConstrainedEntities( this );
				if ( HighEngineSound != null || LowDroneSound != null )
				{
					HighEngineSound!.Stop();
					LowDroneSound!.Stop();
				}
				HighEngineSound = CreateSound( entorpod, Sound( "ambient/atmosphere/outdoor2.wav" ) );
				LowDroneSound = CreateSound( entorpod, Sound( "ambient/atmosphere/indoor1.wav" ) );
				HighEngineSound!.Play();
				LowDroneSound!.Play();
				entorpod.EmitSound( "buttons/button1.wav" );
				gyroenginesound = true;
			}

			if ( !weighttrigger )
			{
				GyroWeight();
			}

			//changing sounds based on speed
			if ( speedmph > 80 )
			{
				HighEngineVolume = clamp( ((speedmph * 0.035) - 2.6), 0, 1 );
			}
			else
			{
				HighEngineVolume = speedmph * 0.0025;
			}
			HighEnginePitch = (speedmph * 1.2) + 60;
			LowDronePitch = 35 + (speedmph * 0.2);
			HighEngineSound!.ChangeVolume( HighEngineVolume, 0 );
			HighEngineSound.ChangePitch( math.Clamp( HighEnginePitch, 0, 255 ), 0 );
			LowDroneSound!.ChangePitch( math.Clamp( LowDronePitch, 0, 255 ), 0 );

			double speedx = abs( localentorparvel.X ) / 17.6, speedy = abs( localentorparvel.Y ) / 17.6, speedz = abs( localentorparvel.Z ) / 17.6;
			double SMult = (Forw - Back) + SpAbs, HMult = (SRight - SLeft) + LatAbs, VMult = (HUp - HDown) + VertAbs, GyroRoll = (RollRight - RollLeft) + RollAbs;
			//Speed Limit modifiers
			if ( abs( speedx ) >= SpdL )
			{
				XMult = 0;
			}
			else
			{
				XMult = 1;
			}
			if ( abs( speedy ) >= SpdL )
			{
				YMult = 0;
			}
			else
			{
				YMult = 1;
			}
			if ( abs( speedz ) >= SpdL )
			{
				ZMult = 0;
			}
			else
			{
				ZMult = 1;
			}

			//pressing forward and moving forwards
			if ( (SMult > 0) && (GyroSpeed >= 0) )
			{
				GyroSpeed = GyroSpeed + (TMult * XMult * (SpdL - abs( speedx )) * 0.05);
			}
			//pressing reverse moving backwards
			else if ( (SMult < 0) && (GyroSpeed <= 0) )
			{
				GyroSpeed = GyroSpeed - (TMult * XMult * (SpdL - abs( speedx )) * 0.05);
			}
			//pressing forward and moving backwards, increase speed faster until moving forwards again
			else if ( (SMult > 0) && (GyroSpeed < 0) )
			{
				GyroSpeed = GyroSpeed + ((abs( speedx )) + Damper);
			}
			//pressing reverse and moving forwards, reverse speed faster until moving backwards again
			else if ( (SMult < 0) && (GyroSpeed > 0) )
			{
				GyroSpeed = GyroSpeed - ((abs( speedx )) + Damper);
			}
			//not pressing for or back and moving forwards, slow movement faster until stopped
			else if ( (SMult == 0) && (GyroSpeed > 0) )
			{
				GyroSpeed = GyroSpeed - ((abs( speedx ) * 0.2) + Damper);
			}
			//not pressing forw or back and moving backwards slow movement faster until stopped
			else if ( (SMult == 0) && (GyroSpeed < 0) )
			{
				GyroSpeed = GyroSpeed + ((abs( speedx ) * 0.2) + Damper);
			}

			//Strafe movement
			if ( (HMult > 0) && (HSpeed >= 0) )
			{
				HSpeed = HSpeed + (TMult * YMult * (SpdL - abs( speedy )) * 0.05);
			}
			else if ( (HMult < 0) && (HSpeed <= 0) )
			{
				HSpeed = HSpeed - (TMult * YMult * (SpdL - abs( speedy )) * 0.05);
			}
			else if ( (HMult > 0) && (HSpeed < 0) )
			{
				HSpeed = HSpeed + ((abs( speedy )) + Damper);
			}
			else if ( (HMult < 0) && (HSpeed > 0) )
			{
				HSpeed = HSpeed - ((abs( speedy )) + Damper);
			}
			else if ( (HMult == 0) && (HSpeed > 0) )
			{
				HSpeed = HSpeed - ((abs( speedy ) * 0.2) + Damper);
			}
			else if ( (HMult == 0) && (HSpeed < 0) )
			{
				HSpeed = HSpeed + ((abs( speedy ) * 0.2) + Damper);
			}
			//Height Movement
			if ( (VMult > 0) && (VSpeed >= 0) )
			{
				VSpeed = VSpeed + (TMult * ZMult * (SpdL - abs( speedz )) * 0.05);
			}
			else if ( (VMult < 0) && (VSpeed <= 0) )
			{
				VSpeed = VSpeed - (TMult * ZMult * (SpdL - abs( speedz )) * 0.05);
			}
			else if ( (VMult > 0) && (VSpeed < 0) )
			{
				VSpeed = VSpeed + ((abs( speedz )) + Damper);
			}
			else if ( (VMult < 0) && (VSpeed > 0) )
			{
				VSpeed = VSpeed - ((abs( speedz )) + Damper);
			}
			else if ( (VMult == 0) && (VSpeed > 0) )
			{
				VSpeed = VSpeed - ((abs( speedz ) * 0.2) + Damper);
			}
			else if ( (VMult == 0) && (VSpeed < 0) )
			{
				VSpeed = VSpeed + ((abs( speedz ) * 0.2) + Damper);
			}

			//Force Application
			double mass = GyroMass * 0.2;
			Vec3 entfor = GetForward(), entright = GetRight(), entup = GetUp();
			foreach ( var x in MoveTable.ToArray() )
			{
				var c = x as Entity;
				if ( IsValid( c ) )
				{
					var physobj = c!.GetPhysicsObject()!;
					var physvel = physobj.GetVelocity();
					var physangvel = physobj.GetAngleVelocity();

					physobj.SetVelocity( (entfor * GyroSpeed) + (entup * VSpeed) + (entright * HSpeed) );
					physobj.AddAngleVelocity( physangvel * -1 );
					if ( GyroLvl )
					{
						physobj.ApplyForceOffset( entup * math.NormalizeAngle( gyroshipangles.P * 0.05 ) * PMult * mass, entpos + entfor * frontlength );
						physobj.ApplyForceOffset( entup * math.NormalizeAngle( -gyroshipangles.P * 0.05 ) * PMult * mass, entpos + entfor * -rearlength );
						physobj.ApplyForceOffset( entup * math.NormalizeAngle( gyroshipangles.R * 0.05 ) * RMult * mass, entpos + entright * rightwidth );
						physobj.ApplyForceOffset( entup * math.NormalizeAngle( -gyroshipangles.R * 0.05 ) * RMult * mass, entpos + entright * -leftwidth );
					}
					else if ( RollLock )
					{
						physobj.ApplyForceOffset( entup * -(GyroPitch + GyroPitchComp) * PMult * mass * NTC, entpos + entfor * frontlength );
						physobj.ApplyForceOffset( entup * (GyroPitch + GyroPitchComp) * PMult * mass * NTC, entpos + entfor * -rearlength );
						if ( abs( GyroRoll ) > 0 )
						{
							physobj.ApplyForceOffset( entup * -GyroRoll * RMult * mass, entpos + entright * rightwidth );
							physobj.ApplyForceOffset( entup * GyroRoll * RMult * mass, entpos + entright * -leftwidth );
						}
						else
						{
							var RMM = mass * 0.00005 * RMult;
							var gyrophys = GetPhysicsObject()!.GetAngleVelocity();

							if ( abs( gyroshipangles.P ) > 80 )
							{
								WLRM = gyrophys.Z * (-0.0132 * RMM);
							}
							else
							{
								if ( abs( gyroshipangles.R ) < 100 )
								{
									WLRM = gyroshipangles.R * (0.25 * RMM);
								}
								else
								{
									WLRM = math.NormalizeAngle( gyroshipangles.R + 180 ) * (0.25 * RMM);
								}
							}
							var GyroRollLvl = -abs( WLRM );
							physobj.ApplyForceOffset( entup * -GyroRollLvl * WLRM * mass, entpos + entright * rightwidth );
							physobj.ApplyForceOffset( entup * GyroRollLvl * WLRM * mass, entpos + entright * -leftwidth );
						}
					}
					else
					{
						physobj.ApplyForceOffset( entup * -(GyroPitch + GyroPitchComp) * PMult * mass * NTC, entpos + entfor * frontlength );
						physobj.ApplyForceOffset( entup * (GyroPitch + GyroPitchComp) * PMult * mass * NTC, entpos + entfor * -rearlength );
						physobj.ApplyForceOffset( entup * -GyroRoll * RMult * mass, entpos + entright * rightwidth );
						physobj.ApplyForceOffset( entup * GyroRoll * RMult * mass, entpos + entright * -leftwidth );
					}
					physobj.ApplyForceOffset( entright * -GyroYaw * YaMult * mass * NTC, entpos + entfor * frontlength );
					physobj.ApplyForceOffset( entright * GyroYaw * YaMult * mass * NTC, entpos + entfor * -rearlength );
				}
			}
		}
		else
		{

			if ( plantrigger || speedmph > 10 )
			{
				OnPlanet = false;
				foreach ( var logs in LogicCases )
				{
					if ( OnPlanet ) break;
					var logvalues = logs.GetKeyValues();
					foreach ( var kv in logvalues )
					{
						if ( OnPlanet ) break;
						var key = kv.Key;
						var logvalue1 = kv.Value;
						if ( key == "Case01" )
						{
							if ( Equals( logvalue1, "planet" ) || Equals( logvalue1, "planet2" ) )
							{
								double? pradius;
								foreach ( var kv2 in logvalues )
								{
									var key2 = kv2.Key;
									var logvalue2 = kv2.Value;
									if ( (key2 == "Case02") )
									{
										pradius = Lua.ToNumber( logvalue2?.ToString() ?? "" );
										var pdist = GetPos().Distance( logs.GetPos() );
										if ( pdist < (pradius ?? throw new InvalidOperationException( "attempt to compare number with nil" )) )
										{
											OnPlanet = true;
											break;
										}
										else
										{
											OnPlanet = false;
										}
									}
								}
							}
						}
					}
				}
				Gravity();
				plantrigger = false;
				GravTrigger = true;
			}
			if ( gyroenginesound )
			{
				entorpod.EmitSound( "buttons/button18.wav" );
				gyroenginesound = false;
			}

			if ( weighttrigger )
			{
				GyroWeight();
			}

			OnOut = 0;
			GyroSpeed = localentorparvel.X;
			VSpeed = localentorparvel.Z;
			HSpeed = -localentorparvel.Y;
			lastshipangle = GetAngles();

			//Wind down engine sound when turned off
			if ( HighEngineSound != null || LowDroneSound != null )
			{
				HighEnginePitch = clamp( HighEnginePitch - 0.7, 0, 300 );
				LowDronePitch = clamp( LowDronePitch - 0.3, 0, 300 );
				HighEngineVolume = clamp( HighEngineVolume - 0.005, 0, 2 );
				HighEngineSound!.ChangeVolume( HighEngineVolume, 0 );
				HighEngineSound.ChangePitch( HighEnginePitch, 0 );
				LowDroneSound!.ChangePitch( LowDronePitch, 0 );
				if ( LowDronePitch < 1 )
				{
					LowDroneSound.Stop();
					HighEngineSound.Stop();
				}
			}
		}
		Wire_TriggerOutput( this, "On", OnOut );
		Wire_TriggerOutput( this, "Frozen", FreezeOut );
		Wire_TriggerOutput( this, "Targeting Mode", ModeOut );
		Wire_TriggerOutput( this, "MPH", speedmph );
		Wire_TriggerOutput( this, "KmPH", round( localentorparvel.Length / 10.93613297222 ) );
		Wire_TriggerOutput( this, "Leveler", GyroLevelerOut );
		Wire_TriggerOutput( this, "Total Mass", GyroMass );
		Wire_TriggerOutput( this, "Props Linked", (double)table.Count( MoveTable ) );
		Wire_TriggerOutput( this, "Angles", gyroshipangles );

		NextThink( CurTime() + 0.01 );
		return true;
	}

	//Aiming mode Calculations
	public void AimByTarPos()
	{
		PodModelFix();
		Vec3 PodPos = entorpod!.GetPos(), PodUp = entorpod.GetUp();
		var TarPosVec = TarPos - PodPos;
		TarPosVec = SourceMath.Normalized( TarPosVec ); // TarPosVec:Normalize()
		var TarMod = PodPos + TarPosVec * 100;
		var FDistP = TarMod.Distance( PodPos + PodUp * 500 );
		var BDistP = TarMod.Distance( PodPos + PodUp * -500 );
		GyroPitch = (FDistP - BDistP) * 0.1;
		var FDistY = TarMod.Distance( PodPos + T90 * -Tmod );
		var BDistY = TarMod.Distance( PodPos + T90 * Tmod );
		GyroYaw = (BDistY - FDistY) * 0.1;
	}

	//Mouselook Calculations (whoever figured this out is my personal hero)
	public void AimByMouse()
	{
		Func<double, double, double, double> clamp = math.Clamp;
		//small delay beofre mouse look is enabled
		if ( ViewDelay )
		{
			ViewDelayOut = 0;
			timer.Simple( 1.5, () =>
			{
				ViewDelay = false;
			} );
		}
		else
		{
			GyroDriver!.CrosshairEnable();
			ViewDelayOut = 1;
		}
		PodModelFix();
		Vec3 PodPos = Pod!.GetPos(), PodUp = Pod.GetUp();
		var PodAim = GyroDriver!.GetAimVector();
		var PRel = PodPos + PodAim * 100;
		var FDistP = PRel.Distance( PodPos + PodUp * 500 );
		var BDistP = PRel.Distance( PodPos + PodUp * -500 );
		var PitchA = clamp( (FDistP - BDistP) * 0.03, -7, 7 );
		if ( (PitchA > 0.3) )
		{
			GyroPitch = (PitchA - 0.3) * ViewDelayOut;
		}
		else if ( (PitchA < -0.3) )
		{
			GyroPitch = (PitchA + 0.3) * ViewDelayOut;
		}
		else
		{
			GyroPitch = 0;
		}
		var FDistY = PRel.Distance( PodPos + T90 * -Tmod );
		var BDistY = PRel.Distance( PodPos + T90 * Tmod );
		var YawA = clamp( (BDistY - FDistY) * 0.03, -7, 7 );
		if ( (YawA > 0.3) )
		{
			GyroYaw = (YawA - 0.3) * ViewDelayOut;
		}
		else if ( (YawA < -0.3) )
		{
			GyroYaw = (YawA + 0.3) * ViewDelayOut;
		}
		else GyroYaw = 0;
	}

	//fixing the strange bug where some vehicles are rotated 90 degrees
	public void PodModelFix()
	{
		if ( Pod != null && IsValid( Pod ) )
		{
			var podmodel = Pod.GetModel();
			if ( (podmodel.Contains( "carseat" ) || podmodel.Contains( "nova" ) || podmodel.Contains( "prisoner_pod_inner" )) ) // string.find( podmodel, "carseat" ): the three patterns have no magic characters
			{
				var podright = Pod.GetRight();
				T90 = podright;
				Tmod = 500;
			}
			else
			{
				var podfor = Pod.GetForward();
				T90 = podfor;
				Tmod = -500;
			}
		}
		else
		{
			var entright = GetRight();
			T90 = entright;
			Tmod = 500;
		}
	}

	public void GyroWeight()
	{
		Func<double, double> rnd = math.Round;
		var GyroPos = GetPos();
		var gyrofor = GyroPos + (GetForward() * 5000);
		var gyroback = GyroPos + (GetForward() * -5000);
		var gyroright = GyroPos + (GetRight() * 5000);
		var gyroleft = GyroPos + (GetRight() * -5000);
		if ( SystemOn )
		{
			foreach ( var ents_ in AllGyroConstraints.ToArray() ) // `ents` shadows the library here
			{
				if ( (!IsValid( ents_ )) ) return;
				var linkphys = ents_.GetPhysicsObject()!;
				var mass = linkphys.GetMass();
				var entspos = ents_.GetPos();
				var frontdist = entspos.Distance( gyrofor );
				var backdist = entspos.Distance( gyroback );
				var rightdist = entspos.Distance( gyroright );
				var leftdist = entspos.Distance( gyroleft );
				GyroMass = (GyroMass + mass);
				if ( (linkphys.GetMass() > 10) )
				{
					table.insert( MassTable, mass );
					table.insert( FrontDist, frontdist );
					table.insert( BackDist, backdist );
					table.insert( RightDist, rightdist );
					table.insert( LeftDist, leftdist );
					table.SortDesc( MassTable );
					table.sort( FrontDist );
					table.sort( BackDist );
					table.sort( RightDist );
					table.sort( LeftDist );
					table.insert( PhysTable, ents_ );
				}
			}
			double frontent = Round1( FrontDist ), rearent = Round1( BackDist ), rightent = Round1( RightDist ), leftent = Round1( LeftDist ), heaviest = Round1( MassTable );
			frontlength = frontent;
			rearlength = rearent;
			rightwidth = rightent;
			leftwidth = leftent;
			if ( IsValid( GetParent() ) )
			{
				var par = GetParent()!;
				GyroParentIndex = par.EntIndex();
			}
			foreach ( var i_ in PhysTable.ToArray() )
			{
				var i = (Entity)i_!;
				var ilinkphys = i.GetPhysicsObject()!;
				var ipos = i.GetPos();
				var idx = i.EntIndex();
				if ( rnd( ipos.Distance( gyrofor ) ) == frontent || rnd( ipos.Distance( gyroback ) ) == rearent || rnd( ipos.Distance( gyroright ) ) == rightent || rnd( ipos.Distance( gyroleft ) ) == leftent || rnd( ilinkphys.GetMass() ) == heaviest || idx == GyroParentIndex )
				{
					table.insert( MoveTable, i );
				}
			}
			Gravity();
			weighttrigger = true;
		}
		else
		{
			table.Empty( MassTable );
			table.Empty( PhysTable );
			table.Empty( FrontDist );
			table.Empty( BackDist );
			table.Empty( RightDist );
			table.Empty( LeftDist );
			table.Empty( MoveTable );
			GyroMass = 0;
			weighttrigger = false;
		}
	}

	//Turns on/off gravity for all constrained entities
	public void Gravity()
	{
		var constrained = AllGyroConstraints;
		foreach ( var ents_ in constrained.ToArray() )
		{
			if ( (!IsValid( ents_ )) ) return;
			var linkphys = ents_.GetPhysicsObject()!;
			linkphys.EnableDrag( false );
			if ( SystemOn || !OnPlanet )
			{
				linkphys.EnableGravity( false );
			}
			else
			{
				linkphys.EnableGravity( true );
			}
		}

	}

	//Freezes all constrained entities
	public void FreezeMotion()
	{
		var constrainedents = constraint.GetAllConstrainedEntities( this );
		foreach ( var ents_ in constrainedents )
		{
			if ( (!IsValid( ents_ )) ) return;
			if ( FreezeOn )
			{
				var physobj = ents_.GetPhysicsObject()!;
				physobj.EnableMotion( false );
				physobj.Wake();
				freezetrigger = true;
			}
			else
			{
				var physobj = ents_.GetPhysicsObject()!;
				physobj.EnableMotion( true );
				physobj.Wake();
				freezetrigger = false;
			}
		}
	}

	public bool Link( Entity? pod )
	{
		if ( pod == null ) return false;
		Pod = pod;
		return true;
	}

	public override void OnRemove()
	{
		// if self.sound then ... end: self.sound is never set, the block never runs
		var constrained = AllGyroConstraints;
		foreach ( var ents_ in constrained.ToArray() )
		{
			if ( (!IsValid( ents_ )) ) return;
			var linkphys = ents_.GetPhysicsObject();
			if ( IsValid( linkphys ) )
			{
				linkphys!.EnableDrag( true );
				linkphys.EnableGravity( true );
			}
		}
	}

	public override void PreEntityCopy()
	{
		var DI = new Dictionary<string, object?>();

		if ( Pod != null && IsValid( Pod ) )
		{
			DI["Pod"] = (double)Pod.EntIndex();
		}

		if ( WireAddon )
		{
			// DI.WireData = WireLib.BuildDupeInfo( self )
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer; an entity of the shim has no wire ports, so there is none.
		}

		duplicator.StoreEntityModifier( this, "SBEPGyroAdv", DI );
	}

	public override void PostEntityPaste( Entity? pl, Entity Ent, object? CreatedEntities )
	{
		var DI = (Dictionary<string, object?>)(Ent.EntityMods.GetValueOrDefault( "SBEPGyroAdv" ) ?? throw new InvalidOperationException( "attempt to index local 'DI' (a nil value)" ));

		if ( DI.GetValueOrDefault( "Pod" ) != null )
		{
			Pod = ((Dictionary<int, Entity>)CreatedEntities!).GetValueOrDefault( (int)N( DI["Pod"] ) );
			/*if (!self.Pod) then
				self.Pod = ents.GetByIndex(DI.Pod)
			end*/
		}

		if ( Ent.EntityMods != null && DI.GetValueOrDefault( "WireData" ) != null )
		{
			// WireLib.ApplyDupeInfo( pl, Ent, Ent.EntityMods.SBEPGyroAdv.WireData, function(id) return CreatedEntities[id] end)
			// GAP: see PreEntityCopy.
		}

	}
}
