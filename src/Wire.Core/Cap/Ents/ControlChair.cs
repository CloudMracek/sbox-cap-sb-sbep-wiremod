using System.Collections.Generic;
using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/control_chair.lua (Control Chair, RononDex, Markjaw): SERVER and CLIENT blocks. The drones it fires are <see cref="Drone"/> (drone.lua).
/// </summary>
public class ControlChairEntity : Entity, IDroneParent
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	public string Base = "base_anim";
	public override string? Type => "anim";
	public string PrintName = "Control Chair";
	public string Author = "RononDex, Markjaw";
	public string Category = "Stargate Carter Addon Pack: Ships";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);
	public bool AutomaticFrameAdvance = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Models = new()
	{
		["Base"] = "models/MarkJaw/drone_chair/chair_base.mdl",
		["Chair"] = "models/MarkJaw/drone_chair/chair.mdl",
	};

	public Dictionary<string, string> Sounds = new()
	{
		["Activate"] = "tech/chair2.wav",
	};

	public double ActiveTime;
	public Vec3 Target { get; set; }
	public double DroneMaxSpeed;
	public bool AllowAutoTrack;
	public bool AllowEyeTrack;
	public double TrackTime { get; set; }
	public Dictionary<Entity, bool> Drones { get; set; } = new();
	public int DroneCount { get; set; }
	public bool ShouldConsume;
	public bool CanActivate;
	public double NextUse;
	public Vec3 FirePos;
	public Vec3 StartPos;
	public double LastSwitch;
	public Entity? Chair;
	public Entity? Pilot;
	public bool Controlling;
	public bool Enabled; // nil until the first anim; umsg.Bool(nil) is sent as false
	public bool Nextthink;
	public bool ChairActive;
	public bool Touching;
	public bool Track { get; set; }
	public bool EyeTrack;
	public bool PositionSet;
	public int Anim;
	public Entity? Drone;

	public static Entity? SpawnFunction( Entity pl, TraceRes tr )
	{
		if ( !tr.HitWorld ) return null;
		var e = (ControlChairEntity)ents.Create( "control_chair" );
		e.SetPos( tr.HitPos + new Vec3( 0, 0, 10 ) );
		var ang = SourceMath.VectorAngles( pl.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y, 360 ) - 90, 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360 - 90;
		e.SetAngles( ang );
		e.Spawn();
		e.Activate();
		e.AddChair( pl );
		// self.Owner=pl   (self is the ENT table of the class here, not e: the chair gets no Owner)
		return e;
	}

	public override void Initialize()
	{
		WantsTouch = true; // GAP: the shim raises StartTouch only for entities that ask

		SetModel( Models["Base"] );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		ActiveTime = 0;
		//self:AddChair()
		CreateWireInputs( "X", "Y", "Z", "Start X", "Start Y", "Start Z", "Entity [ENTITY]", "Vector [VECTOR]" );
		CreateWireOutputs( "X", "Y", "Z", "Vector [VECTOR]" );

		//############ Drone vars
		Target = new Vec3( 0, 0, 0 );
		DroneMaxSpeed = 8000;
		AllowAutoTrack = true;
		AllowEyeTrack = false;
		TrackTime = 1000000;
		Drones = new();
		DroneCount = 0;

		//###### Energy Vars
		AddResource( "energy", 1 );
		if ( StarGate.HasRD ) // self.HasRD
		{
			ShouldConsume = true;
		}
		else
		{
			ShouldConsume = false;
		}
		CanActivate = true;
		NextUse = CurTime();

		FirePos = new Vec3( 0, 0, 0 );
		StartPos = GetPos() + GetForward() * -150;

		LastSwitch = CurTime();

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.SetMass( 10000 );
			phys.Wake();
		}
	}

	public override void OnRemove()
	{
		if ( Controlling )
		{
			DeactivateChair();
		}

		StarGate.WireRD.OnRemove( this );

		Remove();
	}

	public void AddChair( Entity? p )
	{
		var e = ents.Create( "prop_physics" );
		e.SetModel( Models["Chair"] );
		e.SetPos( GetPos() + GetUp() * 15 );
		e.SetAngles( GetAngles() );
		e.Spawn();
		e.Activate();
		e.SetParent( this );
		//chair=e
		Chair = e;
		SetNetworkedEntity( "Chair", Chair );
		if ( /* CPPI and */ IsValid( p ) /* and e.CPPISetOwner */ ) e.CPPISetOwner( p ); // GAP: CPPI only records the owner
	}

	public override void Use( Entity? p )
	{
		if ( IsValid( this ) && !Controlling )
		{
			ActivateChair( p! );
		}
	}

	public void ActivateChair( Entity p )
	{
		if ( ShouldConsume )
		{
			if ( GetResource( "energy" ) > 500 )
			{
				CanActivate = true;
			}
			else
			{
				CanActivate = false;
			}
		}

		if ( CanActivate )
		{
			if ( NextUse < CurTime() )
			{
				p.Spectate( OBS_MODE_CHASE );
				p.DrawWorldModel( false );
				p.DrawViewModel( false );
				p.StripWeapons();
				// Garry broke this function
				/*if(not(game.SinglePlayer())) then
					p:SetClientsideVehicle(self)
				end*/
				Pilot = p;
				//			self:SpawnRagdoll()
				//p:SetScriptedVehicle(self)
				p.SetNetworkedEntity( "ScriptedVehicle", this );
				p.SetViewEntity( this );
				p.SetEyeAngles( Chair!.GetAngles() );
				p.SetNWBool( "Control", true );
				p.SetNWEntity( "chair", Chair );
				EmitSound( Sounds["Activate"], 100, 100 );
				Chair.SetSkin( 1 );
				ConsumeResource( "energy", 500 );
				Controlling = true;
				SetSkin( 1 );
				ActiveTime = 0;
				NextUse = CurTime() + 1;
				Nextthink = true;
			}
		}
	}

	public void DeactivateChair( Entity? p = null )
	{
		Pilot!.UnSpectate();
		Pilot.DrawWorldModel( true );
		Pilot.DrawViewModel( true );
		// Garry broke this function
		/*if(not(game.SinglePlayer())) then
			self.Pilot:SetClientsideVehicle(NULL)
		end*/
		//self.Pilot:SetScriptedVehicle(NULL)
		Pilot.SetNetworkedEntity( "ScriptedVehicle", null );
		Pilot.SetViewEntity( null );
		Pilot.Spawn();
		Pilot.SetParent();
		Pilot.SetPos( GetPos() + GetRight() * 30 + GetUp() * 10 );
		if ( IsValid( Chair ) )
		{
			Chair!.SetSkin( 0 );
		}
		Pilot.SetParent();
		Pilot.SetNWBool( "Control", false );
		Pilot.SetNWEntity( "chair", null );
		SupplyResource( "energy", 500 );
		//	self.Ragdoll:Remove()
		Controlling = false;
		NextUse = CurTime() + 1;
		Nextthink = false;
		Enabled = false;
	}

	public override void StartTouch( Entity hitEnt )
	{
		if ( IsValid( hitEnt ) && hitEnt.IsPlayer() )
		{
			if ( ShouldConsume )
			{
				if ( GetResource( "energy" ) < 200 )
				{
					return;
				}
			}

			SetSkin( 1 );
			ChairActive = true;
			Touching = true;
		}
	}

	public override void EndTouch( Entity? ent ) { Touching = false; }

	public override bool Think()
	{
		if ( IsValid( Pilot ) )
		{
			umsg.Start( "ControlChair", Pilot );
			umsg.Bool( Controlling );
			umsg.Bool( Enabled );
			umsg.Short( DroneCount );
			umsg.Entity( Chair! );
			umsg.End();
		}

		if ( Controlling )
		{
			if ( Enabled )
			{
				Chair!.SetAngles( new Ang( GetAngles().P, SourceMath.VectorAngles( Pilot!.GetAimVector() ).Y, GetAngles().R ) );
			}
		}

		if ( Controlling && IsValid( Pilot ) )
		{
			if ( Pilot!.KeyDown( IN_FORWARD ) )
			{
				if ( Enabled )
				{
					Anims( "open" );
				}
			}
			else if ( Pilot.KeyDown( IN_BACK ) )
			{
				if ( !Enabled )
				{
					Anims( "close" );
				}
			}
		}

		if ( ShouldConsume )
		{
			if ( GetResource( "energy" ) < 500 )
			{
				if ( Controlling )
				{
					Anims( "open" );
					DeactivateChair( Pilot );
					SetSkin( 0 );
				}
			}
		}

		if ( ChairActive )
		{
			if ( !Controlling )
			{
				ActiveTime = math.Approach( ActiveTime, 250, 10 );
			}
		}

		if ( Controlling )
		{
			ConsumeResource( "energy", 25 );
			if ( GetSkin() < 1 )
			{
				SetSkin( 1 );
			}
		}

		if ( Controlling && IsValid( Pilot ) )
		{
			if ( Pilot!.KeyDown( IN_USE ) )
			{
				if ( NextUse < CurTime() )
				{
					if ( Enabled )
					{
						Anims( "open" );
					}
					DeactivateChair( Pilot );
				}
			}
		}

		if ( ActiveTime >= 250 )
		{
			if ( !Touching && !Controlling )
			{
				if ( !Controlling )
				{
					SetSkin( 0 );
					ChairActive = false;
					ActiveTime = 0;
				}
			}
		}

		if ( IsValid( Pilot ) )
		{
			if ( Controlling )
			{
				if ( Pilot!.KeyDown( IN_ATTACK ) )
				{
					FireDrones();
					ConsumeResource( "energy", 20 );
				}

				if ( Pilot.KeyDown( IN_ATTACK2 ) )
				{
					Track = true;
				}
				else
				{
					Track = false;
				}
			}
		}
		FirePos = new Vec3( StartPos.X, StartPos.Y, StartPos.Z );
		if ( Nextthink )
		{
			NextThink( CurTime() );
			return true;
		}
		SetWire( "X", Target.X );
		SetWire( "Y", Target.Y );
		SetWire( "Z", Target.Z );
		SetWire( "Vector", Target );
		return false;
	}

	public void FireDrones() //######### Fire aVoN's type of drones @RononDex
	{
		if ( DroneCount < 10 )
		{
			var vel = GetVelocity();
			//calculate the drone's position offset. Otherwise it might collide with the launcher
			var e = ents.Create( "drone" );
			e["Parent"] = this;
			e.SetPos( FirePos );
			e.SetAngles( new Ang( -90, 0, 0 ) );
			e.SetOwner( this ); // Don't collide with this thing here please
			e.Owner = Owner;
			e.Spawn();
			e.SetVelocity( vel );
			DroneCount = DroneCount + 1;
			Drones[e] = true;
			Drone = e;
		}
	}

	public void ShowOutput() //###### Dummy function for drones
	{
	}

	public override void TriggerInput( string k, object? v ) //#########Add the wire inputs @ RononDex
	{
		if ( !EyeTrack && k == "X" )
		{
			PositionSet = true;
			Target = Target with { X = System.Convert.ToDouble( v ) };
		}
		else if ( !EyeTrack && k == "Y" )
		{
			PositionSet = true;
			Target = Target with { Y = System.Convert.ToDouble( v ) };
		}
		else if ( !EyeTrack && k == "Z" )
		{
			PositionSet = true;
			Target = Target with { Z = System.Convert.ToDouble( v ) };
		}

		if ( k == "Vector [VECTOR]" )
		{
			Target = (Vec3)v!;
		}

		if ( k == "Start X" )
		{
			StartPos = StartPos with { X = System.Convert.ToDouble( v ) };
		}
		else if ( k == "Start Y" )
		{
			StartPos = StartPos with { Y = System.Convert.ToDouble( v ) };
		}
		else if ( k == "Start Z" )
		{
			StartPos = StartPos with { Z = System.Convert.ToDouble( v ) };
		}
	}

	public void Anims( string anim )
	{
		if ( IsValid( this ) && IsValid( Chair ) )
		{
			Anim = Chair!.LookupSequence( anim );
			SetPlaybackRate( 0.005 );
			Chair.ResetSequence( Anim );
			if ( anim == "close" )
			{
				Enabled = true;
			}
			else if ( anim == "open" )
			{
				Enabled = false;
			}
		}
	}

	// (SpawnRagdoll, RagdollPose and LookupBones are inside a --[[ ]] comment block in the Lua)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		AddChair( ply );
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "control_chair", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	/// <summary>The file body at load: scripted_ents.Register of "control_chair" and its client half (the usermessage and the CalcView hook).</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "control_chair", () => new ControlChairEntity(), ControlChairEntity.SpawnFunction );
		w.Register( "control_chair#cl", () => new ControlChairCl() );

		usermessage.Hook( "ControlChair", ControlChairCl.Data );
		hook.Add( "CalcView", "ControlCHCalcView", a => ControlChairCl.ControlCHCalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, System.Convert.ToDouble( a[3] ) ) );
	}
}

/// <summary>lua/entities/control_chair.lua, the <c>if CLIENT then</c> block.</summary>
public class ControlChairCl : Entity
{
	public string Category = "Stargate Carter Addon Pack: Ships";
	public string PrintName = "Control Chair";

	public double Dist;
	public double UDist;
	public double NextUse;

	public ControlChairCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_ships_cat" );
			PrintName = SGLanguage.GetMessage( "entity_control_chair" );
		}
	}

	public override void Initialize()
	{
		Dist = -200;
		UDist = 100;
		NextUse = CurTime();

		//--self:SetShouldDrawInViewMode(true)
	}

	public override void Draw()
	{
		var p = LocalPlayer();
		var Controlling = p.GetNetworkedBool( "Control" );

		DrawModel();

		if ( Controlling )
		{
			DynLight();
		}
		else if ( !Controlling )
		{
			DynLight();
		}
	}

	public static void Data( UserMessage um )
	{
		var p = LocalPlayer();
		p["Controlling"] = um.ReadBool();
		p["Enabled"] = um.ReadBool();
		p["DroneCount"] = um.ReadShort();
		p["Chair"] = um.ReadEntity();
	}

	public static CalcViewTable? ControlCHCalcView( Entity Player, Vec3 Origin, Ang Angles, double FieldOfView )
	{
		var view = new CalcViewTable();
		var p = Player;
		var self = p.GetNetworkedEntity( "ScriptedVehicle" );
		var chair = p.GetNWEntity( "chair" );
		if ( !IsValid( chair ) || self == null || self.GetClass() != "control_chair" ) return null;

		if ( IsValid( self ) )
		{
			// the entity of the client table is the scripted chair here (one process): Dist and UDist are the client table's values
			var dist = self is ControlChairCl cl ? cl.Dist : -200;
			var udist = self is ControlChairCl cl2 ? cl2.UDist : 100;
			var pos = chair!.GetPos() + chair.GetUp() * udist + chair.GetRight() * dist;
			var face = chair.GetAngles() + new Ang( 0, -90, 0 );
			view.origin = pos;
			view.angles = face;
			return view;
		}
		return null;
	}

	public void DynLight()
	{
		var p = LocalPlayer();
		var pos = GetPos() + GetUp() * 80;
		var Controlling = p.GetNWBool( "Control" );

		if ( IsValid( this ) )
		{
			if ( Controlling )
			{
				if ( StarGate.VisualsMisc( "cl_chair_dynlights" ) )
				{
					var dynlight = DynamicLight( EntIndex() + 4096 );
					dynlight.Pos = pos;
					dynlight.Brightness = 5;
					dynlight.Size = 184;
					dynlight.Decay = 1024;
					dynlight.R = 25;
					dynlight.G = 255;
					dynlight.B = 255;
					dynlight.DieTime = CurTime() + 1;
				}
			}
		}
	}
}
