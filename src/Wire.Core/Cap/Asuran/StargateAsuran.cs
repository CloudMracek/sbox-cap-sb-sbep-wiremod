using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Asuran;

/// <summary>dupeInfo of PreEntityCopy / PostEntityPaste (the "AsuranSatDupeInfo" entity modifier).</summary>
public sealed class AsuranSatDupeInfo
{
	public int? Gate;
}

/// <summary>self.Accel = {FWD=0, RIGHT=0, UP=0}.</summary>
public sealed class AsuranAccel
{
	public double FWD, RIGHT, UP;
}

/// <summary>
/// lua/entities/stargate_asuran.lua (Asuran Satellite, Copyright (C) 2010 by Llapp): the shared part and the SERVER block. The CLIENT block of the file
/// holds only the language strings and commented out code.
/// The Lua reads self.Parent.Strength / Depleted / Containment ... of the shield it carries, so the class derives from <see cref="ShieldParent"/>, the
/// shim's typed form of that duck typing (Strength and Shield are its fields).
/// GAPS: ENT:PhysicsUpdate(phys, deltatime) has no caller for an engine entity; the shim's motion controller (<see cref="PhysicsSimulate"/>) drives it
/// and hands in the tick as deltatime (GMod's PhysicsUpdate gets none, so the Lua's <c>deltatime = deltatime</c> is nil there and vphysics uses its own step);
/// Entity:SetGravity has no engine counterpart (see <see cref="Entity.SetGravity"/>); the gibs are scripted prop_physics (see <see cref="PropPhysics"/>);
/// the particle system of DoKill and the effects dirtyxplo / propspawn are Source effects the engine layer does not draw.
/// </summary>
public sealed class StargateAsuran : ShieldParent
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Asuran Satellite";
	public string Author = "Llapp ";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end  (GAP: see AsuranClasses.Register)
	// AddCSLuaFile()

	public static readonly SortedDictionary<int, string> AsuranGibs = new()
	{
		[1] = "models/Iziraider/asuransat/gibs/gib1.mdl",
		[2] = "models/Iziraider/asuransat/gibs/gib2.mdl",
		[3] = "models/Iziraider/asuransat/gibs/gib3.mdl",
		[4] = "models/Iziraider/asuransat/gibs/gib4.mdl",
		[5] = "models/Iziraider/asuransat/gibs/gib5.mdl",
		[6] = "models/Iziraider/asuransat/gibs/gib6.mdl",
		//[7] = "models/Zup/Stargate/sga_test_gate.mdl",
	};

	public static class Sounds
	{
		public static readonly string HyperspaceWindow = Sound( "stargate/asuran/hyperwindow.wav" );
	}

	const double HEALTH = 1000;
	const bool DESTROYABLE = true;

	/// <summary>The class table's Sat (self.Sat = e in SpawnFunction; self is the class there).</summary>
	public static StargateAsuran? Sat;
	// ShootAngle, pit and ya are globals in ENT:PhysicsUpdate
	static Ang ShootAngle;
	static double pit, ya;

	public PhysObj? Phys;
	public object? WireActive, WireShoot, WireShield, WireIris, WireHoverdrive;
	public Entity? WireEnt;
	public Vec3? WireVec;
	public double StrengthShield;
	public double Time_;
	public ShadowParams SatellitePhys = new();
	public Ang Angles;
	public Vec3 Position, TouchPosition;
	public bool Touched;
	public Entity? APC, APCply;
	public bool Pressed;
	public double GoUp, Forw;
	public AsuranAccel Accel = new();
	public double Pitch, Yaw, InRange;
	public StargateBase? Gate;
	public Entity? e;
	public bool Rider;

	static bool Is1( object? v ) => v is double d ? d == 1 : v is int i && i == 1;

	public override void Initialize()   //############ @  Llapp
	{
		SetNetworkedInt( "health", (int)HEALTH );
		if ( WireAddon )
		{
			CreateWireInputs( "Active", "AsuranShield", "HyperDrive", "Vector [VECTOR]", "X", "Y", "Z", "Entity [ENTITY]" ); // "Iris",
		}
		SetModel( "models/Iziraider/asuransat/asuran_sat.mdl" );
		//self.Entity:SetColor(Color(95, 155, 209, 255));
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		//self.Entity:SetSolid( SOLID_VPHYSICS ); -- bug with world collision in chair remote
		//self:GateIris();  --bug with gate overloader
		Phys = GetPhysicsObject();
		if ( Phys != null && Phys.IsValid() )
		{
			Phys.EnableMotion( false );
			Phys.EnableGravity( false );
			Phys.SetMass( 35000 );
			Phys.Wake();
		}
		SetGravity( 0 );
		StartMotionController();
		WireActive = null;
		WireShoot = null;
		WireEnt = null;
		WireVec = new Vec3( 0, 0, 0 );
		WireIris = null;
		WireHoverdrive = null;
		Shield = null;
		Strength = 100;
		StrengthShield = 100;
		ShieldColor = new Vec3( 0, 255, 0 );
		Time_ = CurTime(); // self.Time
		SatellitePhys = new();
		Angles = new Ang( 90, 0, 0 );
		Position = GetPos();
		TouchPosition = GetPos();
		Touched = false;
		Time_ = CurTime();
		APC = null;
		APCply = null;
		Pressed = false;
		GoUp = 0;
		Forw = 0;
		// self.Accel=0;  (replaced by the table on the next line)
		Accel = new AsuranAccel { FWD = 0, RIGHT = 0, UP = 0 };
		//self.Rider=false;
		//self.OutBeam = false;
		//self.viewmode = false
	}

	public Entity SpawnShield()   //############ @ Madman07
	{
		var e = ents.Create( "shield" );
		var es = (IShieldEntity)e;
		es.Size = 310;
		e["DrawBubble"] = true; // a field of the shield's table; the shield reads self.Parent.DrawBubble, not its own
		e.SetPos( GetPos() );
		e.SetAngles( GetAngles() );
		e.SetColor( new WireColor( 230, 230, 230, 255 ) );
		e.SetParent( this );
		e.Spawn();
		e.SetNetworkedBool( "containment", false );
		es.DrawBubbleEffect();
		e.SetTrigger( true );
		EmitSound( "tech/shield_goauld_engage.mp3", 90, math.random( 90, 110 ) );
		return e;
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )   //############ @  Llapp
	{
		if ( !t.HitWorld ) return null;
		var ang = SourceMath.VectorAngles( p.GetAimVector() );
		ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360
		return SpawnFunctionAt( t.HitPos + new Vec3( 0, 0, 1000 ), ang, p );
	}

	/// <summary>
	/// The body of SpawnFunction after pos and ang are known (the host runs it for the engine entity of a spawned device: <paramref name="backing"/>,
	/// which already stands at the placed pose).
	/// </summary>
	public static StargateAsuran SpawnFunctionAt( Vec3 pos, Ang ang, Entity? p, IGameEntity? backing = null )
	{
		var e = backing == null ? (StargateAsuran)ents.Create( "stargate_asuran" ) : GmodWorld.Current.Attach<StargateAsuran>( "stargate_asuran", backing );
		if ( backing == null ) { e.SetPos( pos ); e.SetAngles( ang ); }
		e.DrawShadow( false );
		Sat = e; // self.Sat = e;
		e.Spawn();
		e.Activate();
		e.AddGate( p );
		return e;
	}

	public StargateBase AddGate( Entity? p )   //############ @  Llapp
	{
		var pos = GetPos() + GetForward() * 51.5;
		var l = (StargateBase)ents.Create( "stargate_atlantis" );
		l.DrawShadow( false );
		l.SetParent( this );
		l.SetPos( pos );
		l.SetAngles( GetAngles() );
		l.Spawn();
		l.Activate();
		l.SetGateName( "ASURAN" );
		//l:SetGateAddress("ASUR4N");
		l.SetLocale( true );
		l.SetGateGroup( "P@" );
		hook.Call( "PlayerSpawnedSENT", p, l, 0, 0, 1 ); // hook.Call("PlayerSpawnedSENT",false,p,l,0,0,1): the shim's hook.Call has no gamemode argument
		Gate = l;
		var physic = Gate.GetPhysicsObject();
		if ( physic != null && physic.IsValid() )
		{
			// if(physic:GetMass()) is a number, always true
			physic.SetMass( 0.000000001 );
			physic.EnableMotion( true );
			physic.EnableGravity( false );
			physic.Wake();
		}
		constraint.Weld( Gate, this, 0, 0, 0, true );
		// if CPPI and IsValid(p) and l.CPPISetOwner then l:CPPISetOwner(p) end   (GAP: CPPI is nil in S&box, this branch never runs)
		return l;
	}

	/*function ENT:GateIris()  --############ @  Llapp
	    local ir = ents.Create("stargate_iris");
		ir:SetModel("models/zup/Stargate/sga_shield.mdl");
		local posiris = self.Gate:GetPos()+self.Gate:GetForward()*0.4;
		ir:SetParent(self.Gate);
		ir:SetPos(posiris);
		ir:Spawn();
		ir:Activate();
		self.Iris = ir;
		self.Iris:Toggle();
		timer.Simple(1,function()
		    if(self.Iris:IsValid())then self.Iris:Toggle(); end
		end);
		return ir;
	end*/

	public void HyperspaceOut( Vec3 jumpCoords )   //############ @  Llapp
	{
		var effect = new EffectData[2]; // effect[1], effect[2]
		if ( IsValid( this ) )
		{
			EmitSound( Sounds.HyperspaceWindow, 90, math.random( 97, 103 ) );
			effect[0] = new EffectData();
			effect[0].SetOrigin( GetPos() + GetForward() * 900 );
			effect[0].SetScale( 10000 );
			effect[0].SetEntity( this );
			util.Effect( "propspawn", effect[0] );
			effect[1] = new EffectData();
			effect[1].SetOrigin( jumpCoords );
			effect[1].SetScale( 10000 );
			effect[1].SetEntity( this );
			util.Effect( "propspawn", effect[1] );
			SetPos( jumpCoords );
		}
	}

	/*function ENT:Setup(start, dir)
	self.InitStartPos = start;
	self.Dir = dir;
	self.StartPos = start;

	self.EndPos = start
	end*/

	/*function ENT:Beam()  --############ @  Llapp
	        local effect = EffectData()
		    effect:SetOrigin(self.Gate:GetPos()+self.Gate:GetForward()*0.4)
		    effect:SetEntity(self.Gate)
		    util.Effect("AsuranBeam",effect)

			local startPos = self.Laser:GetPos()
			local beamVector = self.forward * newLength
			self.trace = StargateExtras:ShieldTrace(startPos,
	                                           beamVector,
	                                           ignorableEntities,
	                                           true)

			local owner = self.Entity:GetVar("Owner", self.Entity)
			local hitPos = self.trace.HitPos
			self.Damage.radius = 50;
			self.Damage.amount = 5;
			local time = CurTime()
	        self.Ftime = time-self.LastThink
			util.BlastDamage(self.Gate,
	                       owner,
	                       hitPos,
	                       self.Damage.radius,
	                       self.Damage.amount * self.Ftime)
	end*/

	public override void TriggerInput( string variable, object? value )   //############ @ Madman07 and Llapp
	{
		var d = value is double dv ? dv : 0.0;
		if ( variable == "Vector" ) WireVec = value is Vec3 v ? v : null;
		// self.WireVec.X = value: on a nil vector the Lua raises an error and the input does nothing
		else if ( variable == "X" ) { if ( WireVec is { } w ) WireVec = w with { X = d }; }
		else if ( variable == "Y" ) { if ( WireVec is { } w ) WireVec = w with { Y = d }; }
		else if ( variable == "Z" ) { if ( WireVec is { } w ) WireVec = w with { Z = d }; }
		else if ( variable == "Entity" ) WireEnt = value as Entity;
		else if ( variable == "AsuranShield" ) WireShield = value;
		//elseif (variable == "Iris") then self.WireIris = value;
		else if ( variable == "HyperDrive" ) WireHoverdrive = value;
		else if ( variable == "Active" ) WireActive = value;
	}

	public void RemoveShield()   //############ @ Madman07
	{
		if ( Shield!.IsValid() )
		{
			Shield.Remove();
			Shield = null;
			EmitSound( "tech/shield_goauld_disengage.mp3", 90, math.random( 90, 110 ) );
		}
	}

	public override void OnRemove()   //############ @ Madman07 and Llapp
	{
		if ( IsValid() ) Remove(); // self.Entity:IsValid() -> self.Entity:Remove()
		if ( Shield != null && Shield.IsValid() ) Shield.Remove();
		if ( Gate != null && Gate.IsValid() ) Gate.Remove();
		if ( e != null && e.IsValid() ) e.Remove();
	}

	public override void Hit( double strength, Vec3 normal, Vec3 pos, double? fireFrequency = null ) { }

	public override void DoKill( Entity? ply = null )   //######### @ RononDex,aVoN
	{
		var velocity = GetForward();
		var effectdata = new EffectData();
		effectdata.SetOrigin( GetPos() );
		effectdata.SetStart( GetUp() );
		util.Effect( "dirtyxplo", effectdata );
		OnRemove();
		var e = ents.Create( "info_particle_system" );
		e.SetPos( GetPos() );
		e.SetAngles( GetAngles() );
		e.SetKeyValue( "effect_name", "citadel_shockwave_06" ); // http://developer.valvesoftware.com/wiki/Half-Life_2:_Episode_Two_Particle_Effect_List
		e.SetKeyValue( "start_active", 1 );
		e.Spawn();
		e.Activate();
		e.Fire( "Stop", "", 0.9 );
		e.Fire( "kill", "", 1 );
		foreach ( var (_, v) in AsuranGibs )
		{
			var model = v;
			var k = ents.Create( "prop_physics" );
			k.SetPos( GetPos() );
			k.SetAngles( GetAngles() );
			k.SetModel( model );
			if ( model != "models/Zup/Stargate/sga_test_gate.mdl" )
			{
				k.SetMaterial( "Iziraider\asuransat\asuransat" ); // the Lua string holds BEL (\a) twice, as here
				//k:SetColor(Color(95, 155, 209, 255));
			}
			k.PhysicsInit( SOLID_VPHYSICS );
			k.SetMoveType( MOVETYPE_VPHYSICS );
			k.SetSolid( SOLID_VPHYSICS );
			k.SetCollisionGroup( COLLISION_GROUP_WORLD );
			k.Activate();
			k.Spawn();
			k.GetPhysicsObject()!.SetVelocity( velocity * 1000 + VectorRand() * 40000 );
			k.GetPhysicsObject()!.ApplyForceCenter( velocity * 1000 + VectorRand() * 40000 );
			k.Fire( "Kill", "", 10 );
		}
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		if ( DESTROYABLE )
		{
			var health = GetNetworkedInt( "health" );
			SetNetworkedInt( "health", (int)( health - dmg.GetDamage() ) );
			if ( health <= 1 )
			{
				DoKill();
			}
		}
	}

	public override void StartTouch( Entity ent )   //############ @ Madman07
	{
		if ( ent != null && ent.IsValid() && ent.IsVehicle() )
		{
			if ( APC != ent )
			{
				var ed = new EffectData();
				ed.SetEntity( ent );
				util.Effect( "propspawn", ed, true, true );
			}
			APC = ent;
		}
	}

	/// <summary>ENT:PhysicsUpdate(phys): the shim calls the motion controller instead (see <see cref="PhysicsSimulate"/>).</summary>
	public override void PhysicsUpdate( PhysObj phys ) { }

	/// <summary>The motion controller of the shim (Entity:StartMotionController) runs ENT:PhysicsUpdate of the Lua with the tick.</summary>
	public override void PhysicsSimulate( PhysObj phys, double deltatime ) => PhysicsUpdate( phys, deltatime );

	public void PhysicsUpdate( PhysObj phys, double deltatime )   //############ @ Madman07 and Llapp
	{
		Vec3? TargetPos = null;
		Vec3? jumpCoords = null;
		var FWD = GetForward();
		var UP = new Vec3( 0, 0, 1 );
		var RIGHT = FWD.Cross( UP ).GetNormalized();
		double strafe = 0;
		double move = 0;
		double up = 0;
		double acc = 10;
		double coords = 0;

		if ( Pressed == true ) timer.Simple( 1, () => { Pressed = false; } );
		if ( APC != null && APC.IsValid() )
		{
			APCply = APC.GetPassenger( 0 );
			if ( APCply != null && APCply.IsValid() )
			{
				TargetPos = APCply.GetEyeTrace().HitPos;
				if ( APCply.KeyDown( IN_FORWARD ) )
				{
					move = 400;
					acc = 20;
				}
				else if ( APCply.KeyDown( IN_BACK ) )
				{
					move = -400;
					acc = 20;
				}
				Accel.FWD = math.Approach( Accel.FWD, move, acc );
				if ( APCply.KeyDown( IN_SPEED ) )
				{
					up = -400;
					acc = 20;
				}
				else if ( APCply.KeyDown( IN_JUMP ) )
				{
					up = 400;
					acc = 20;
				}
				Accel.UP = math.Approach( Accel.UP, up, acc );
				if ( APCply.KeyDown( IN_MOVERIGHT ) )
				{
					strafe = 400;
					acc = 20;
				}
				else if ( APCply.KeyDown( IN_MOVELEFT ) )
				{
					strafe = -400;
					acc = 20;
				}
				Accel.RIGHT = math.Approach( Accel.RIGHT, strafe, acc );
				if ( APCply.KeyDown( IN_RELOAD ) && TargetPos != null && IsValid( this ) && Pressed == false )
				{
					if ( TargetPos != null && IsValid( this ) )
					{
						if ( ( TargetPos.Value - GetPos() ).Length > 0 )
						{
							coords = -800;
						}
						else
						{
							coords = 800;
						}
						jumpCoords = new Vec3( TargetPos.Value.X + coords, TargetPos.Value.Y, GetPos().Z );
					}
					timer.Simple( 2, () =>
					{
						if ( IsValid( this ) )
						{
							if ( ( jumpCoords!.Value - GetPos() ).Length > 2000 )
							{
								HyperspaceOut( jumpCoords.Value );
								Pressed = true;
							}
						}
					} );
				}
			}
		}
		else if ( Is1( WireActive ) )
		{
			if ( WireEnt != null && WireEnt.IsValid() )
			{
				TargetPos = WireEnt.LocalToWorld( WireEnt.OBBCenter() );
			}
			else if ( WireVec != null )
			{
				TargetPos = WireVec;
			}
			if ( TargetPos != null && IsValid( this ) )
			{
				if ( ( TargetPos.Value - GetPos() ).Length > 0 )
				{
					coords = -1000;
				}
				else
				{
					coords = 1000;
				}
				jumpCoords = new Vec3( TargetPos.Value.X + coords, TargetPos.Value.Y, GetPos().Z );
			}
			if ( Is1( WireHoverdrive ) && TargetPos != null && IsValid( this ) && Pressed == false )
			{
				timer.Simple( 5, () =>
				{
					if ( IsValid( this ) && ( jumpCoords!.Value - GetPos() ).Length > 3000 )
					{
						HyperspaceOut( jumpCoords.Value );
						Pressed = true;
					}
				} );
			}
		}
		var AimVec = new Ang( 0, 0, 0 );
		var ang = new Ang( 90, 00, 0 );
		var pos = GetPos();
		if ( TargetPos == null )
		{
			AimVec = Angles; // self.Angles or Angle(90,0,0)
		}
		else
		{
			AimVec = ( TargetPos.Value - pos ).Angle() + ang;
		}
		// if (self.Angles) then ... else self.Angles = Angle(90,0,0) end: Angles is always set
		Angles = new Ang( AimVec.P, AimVec.Y, Angles.R );
		ShootAngle = AimVec;
		pit = -1 * math.NormalizeAngle( ShootAngle.P );
		ya = math.NormalizeAngle( ShootAngle.Y );
		Pitch = -1 * math.NormalizeAngle( GetAngles().P + 90 );
		Yaw = math.NormalizeAngle( GetAngles().Y );
		if ( ( Math.Abs( Pitch - pit ) < 15 ) && ( Math.Abs( Yaw - ya ) < 15 ) )
		{
			InRange = 1;
		}
		else
		{
			InRange = 0;
		}
		var Satellite = GetPhysicsObject()!;
		if ( APCply != null && APCply.IsValid() )
		{
			Satellite.Wake();
			SatellitePhys = new ShadowParams
			{
				SecondsToArrive = 4,
				Pos = GetPos() + ( FWD * Accel.FWD ) + ( UP * Accel.UP ) + ( RIGHT * Accel.RIGHT ),
				MaxAngular = 8000,
				MaxAngularDamp = 900,
				MaxSpeed = 10000000,
				MaxSpeedDamp = 400000,
				DampFactor = 0.6,
				Angle = Angles - new Ang( 90, 0, 0 ),
				DeltaTime = deltatime,
			};
			Satellite.ComputeShadowControl( SatellitePhys );
		}
		else
		{
			Satellite.Wake();
			SatellitePhys = new ShadowParams
			{
				SecondsToArrive = 3,
				MaxAngular = 100,
				MaxAngularDamp = 1000,
				DampFactor = 0.5,
				Angle = Angles - new Ang( 90, 0, 0 ),
				DeltaTime = deltatime,
			};
			Satellite.ComputeShadowControl( SatellitePhys );
			Satellite.AddVelocity( -1 * GetVelocity() / 8 );
		}
	}

	public void LowPriorityThink()   //############ @ Madman07 and Llapp
	{
		Strength = 100;
		/*if(self.APC:GetPassenger(0) == nil and self.Rider==true)then
		    self:ExitViewMode(self.APC:GetPassenger(0));
			self.viewmode = false
			self.Rider=false;
		end*/

		if ( Pressed == true ) timer.Simple( 1, () => { Pressed = false; } );
		if ( APC != null && APC.IsValid() )
		{
			APCply = APC.GetPassenger( 0 );
			if ( APCply != null && APCply.IsValid() )
			{
				APCply.CrosshairEnable();
				Rider = true;
				if ( APCply.KeyDown( IN_ATTACK2 ) )
				{
					if ( Shield == null && StrengthShield == 100 && Pressed == false ) { Shield = SpawnShield(); Pressed = true; }
					else if ( Shield != null && Shield.IsValid() && Pressed == false ) { RemoveShield(); Pressed = true; }
				}
				if ( APCply.KeyDown( IN_ATTACK ) )
				{
					/*if (not self.Iris.IsActivated and self.Pressed == false ) then
					    self.Entity:SetNetworkedEntity("beamsound",false)
					    self.Iris:Toggle();
						self.Pressed = true;
					elseif (self.Iris.IsActivated  and self.Pressed == false) then
					    self.Entity:SetNetworkedEntity("beamsound",true)
	    				self.Iris:Toggle();
						self.Pressed = true;
					end */
				}
				/*if (self.APCply:KeyDown( IN_ZOOM )) then
				    if(self.viewmode==false and self.Pressed == false)then
						self:ViewMode(self.APCply);
						self.viewmode = true;
						self.Pressed = true;
					elseif(self.viewmode==true and self.Pressed == false)then
					    self:ExitViewMode(self.APCply);
						self.viewmode = false
						self.Pressed = true;
					end
				end*/
			}
		}
		else if ( Is1( WireActive ) )
		{
			if ( Is1( WireShield ) )
			{
				if ( Shield == null && StrengthShield == 100 ) { Shield = SpawnShield(); }
			}
			else
			{
				if ( Shield != null && Shield.IsValid() ) { RemoveShield(); }
			}
		}
		else
		{
			if ( Shield != null && Shield.IsValid() ) { RemoveShield(); }
		}
		/*	if(self.WireIris==1)then
		    if((not self.Iris.IsActivated and self.Gate.Active) and self.InRange==0)then
			    self.Entity:SetNetworkedEntity("beamsound",false)
			    self.Iris:Toggle();
		    end
			if((self.Iris.IsActivated and self.Gate.Active) and self.InRange==1)then
			    self.Entity:SetNetworkedEntity("beamsound",true)
				self.Iris:Toggle();
			end
		end
		if(self.Gate.IsOpen and self.OutBeam == false and not self.Gate.Outbound)then
		    self.Entity:SetNetworkedEntity("beamsound",true)
		    timer.Simple(3.2,function()
		        if(IsValid(self.Entity))then
		            self:Beam();
			    end
		    end);
		    self.OutBeam=true;
		end
		if(not self.Gate.IsOpen)then
		    self.Entity:SetNetworkedEntity("beamsound",false)
		    self.OutBeam=false;
		end*/
		//if(self.Gate.Active and not self.Iris.IsActivated)then self.Iris:Toggle(); end
	}

	public override bool Think()   //############ @  Llapp
	{
		if ( IsValid( Phys ) )
		{
			Phys!.EnableGravity( false );
		}
		if ( IsValid( Gate ) )
		{
			if ( IsValid( Gate!.GetPhysicsObject() ) )
			{
				Gate.GetPhysicsObject()!.EnableGravity( false );
			}
		}

		LowPriorityThink();
		NextThink( CurTime() + 0.1 );
		return true;
	}

	/*function ENT:ViewMode(ply)  --############ @  Llapp
		self.Entity:SetUseType(SIMPLE_USE);
		if (not self.Active) then
			self.Active = true;
			self.APCply = ply;
			self.APCply:SetPos(self.Entity:GetPos());
			--self.APCply:SetScriptedVehicle(self);
			self.APCply:SetNetworkedEntity( "ScriptedVehicle", self )
			self.APCply:SetViewEntity( self )
			-- Garry broke this function
			if(not(game.SinglePlayer())) then
				self.APCply:SetClientsideVehicle(self);
			end
			self.APCply:SetMoveType(MOVETYPE_OBSERVER);
			self.APCply:DrawViewModel(false);
			self.APCply:DrawWorldModel(false);
			self.APCply:CrosshairEnable();
			self.APCply:Spectate( OBS_MODE_CHASE );
			self.APCply:SetNetworkedEntity("Asuran",self);
		end
		self.Entity:NextThink( CurTime() + 0.5 );
	end

	function ENT:ExitViewMode(ply)  --############ @  Llapp
		self.Active = false;
		self.APCply = ply;
		self.APCply:UnSpectate();
		self.APCply:DrawViewModel(true);
		self.APCply:DrawWorldModel(true);
		self.APCply:SetMoveType(MOVETYPE_VPHYSICS);
		self.APCply:Spawn();
		self.APCply:SetPos(self.APCply:GetPos());
		--self.APCply:SetScriptedVehicle(NULL);
		self.APCply:SetNetworkedEntity( "ScriptedVehicle", NULL )
		self.APCply:SetViewEntity( NULL )
		-- Garry broke this function
		if(not(game.SinglePlayer())) then
			self.APCply:SetClientsideVehicle(NULL);
		end
		self.APCply:SetNetworkedEntity("Asuran",NULL);
		self.APCply = NULL;
	end*/

	public override void PreEntityCopy()
	{
		var dupeInfo = new AsuranSatDupeInfo();

		if ( IsValid( Gate ) )
		{
			dupeInfo.Gate = Gate!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "AsuranSatDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		if ( !Ent.EntityMods.ContainsKey( "AsuranSatDupeInfo" ) ) { Remove(); return; } // if not Ent.EntityMods

		var dupeInfo = (AsuranSatDupeInfo)Ent.EntityMods["AsuranSatDupeInfo"]!;

		if ( dupeInfo.Gate != null )
		{
			var created = (Dictionary<int, Entity>)CreatedEntities!;
			Gate = ( created.TryGetValue( dupeInfo.Gate.Value, out var g ) ? g : null ) as StargateBase;
			var physic = Gate!.GetPhysicsObject();
			if ( physic != null && physic.IsValid() )
			{
				// if(physic:GetMass()) is a number, always true
				physic.SetMass( 0.000000001 );
				physic.EnableMotion( true );
				physic.EnableGravity( false );
				physic.Wake();
			}
		}

		StarGate.WireRDPostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "stargate_asuran", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_weapon_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_asuran_satellite");
	// end
	// (the rest of the CLIENT block is commented out in the Lua: CalcView, Draw, the beam sound)
	// end
}
