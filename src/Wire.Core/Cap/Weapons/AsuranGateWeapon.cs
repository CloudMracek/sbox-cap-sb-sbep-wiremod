using System;
using System.Collections.Generic;
using Wire.Cap.Rings;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/entities/asuran_gate_weapon.lua (Gate Weapon, PyroSpirit, Madman07, Rafael De Jongh): shared part and the SERVER block. ENT.Type = "anim", ENT.Base = "base_anim".
/// The CLIENT block only sets Category / PrintName from SGLanguage. GAPS: Resource Distribution does not exist (HasRD is false); ENT:Use is the SIMPLE_USE of the engine layer;
/// the Lua `self.beamSound` is never assigned (always nil) and stays a null field; CreateBeam's SetNetworkedEntity("outBeam", energyBeam) reads the global energyBeam
/// (the local of the timer closure is out of scope), which is nil, so "outBeam" is always set to nil.
/// </summary>
public class AsuranGateWeapon : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// Use the Stargate addon to add LS, RD and Wire support to this entity
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public bool HasRD = StarGate.HasResourceDistribution;
	public bool HasWire = true;

	public string PrintName = "Gate Weapon";
	public string WireDebugName = "Gate Weapon";
	public string Author = "PyroSpirit, Madman07, Rafael De Jongh";
	public string Contact = "forums.facepunchstudios.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (Register)

	public bool AutomaticFrameAdvance = true;

	public double energyPerSecond = 2500;
	public double energyPerCycle = 500;
	public double coolingPerCycle = 300;

	// Get the position of the beam emitter on the overloader
	public Vec3 GetEmitterPos()
	{
		var emitter = GetAttachment( LookupAttachment( "emitter0" ) );
		if ( emitter != null && emitter.Pos != null )
		{
			return emitter.Pos + GetForward() * 10;
		}
		else
		{
			return GetPos() + GetForward() * 110;
		}
	}

	public Vec3 GetSubBeamPos( int beam )
	{
		var attachmentIDs = new[]
		{
			LookupAttachment( "emitter1" ),
			LookupAttachment( "emitter2" ),
			LookupAttachment( "emitter3" ),
			LookupAttachment( "emitter4" ),
		};

		var emitter = GetAttachment( attachmentIDs[beam - 1] );
		if ( emitter != null && emitter.Pos != null )
		{
			return emitter.Pos - GetForward() * 90;
		}
		else
		{
			return GetPos() + GetForward() * 10;
		}
	}

	public bool IsActive()
	{
		return GetNetworkedBool( "isActive", isActive == true );
	}

	public bool IsFiring()
	{
		return GetNetworkedBool( "isFiring", isFiring == true );
	}

	public Entity? GetLocalGate()
	{
		return GetNetworkedEntity( "localGate" );
	}

	public Entity? GetRemoteGate()
	{
		return GetNetworkedEntity( "remoteGate" );
	}

	public Entity? GetOutboundBeam()
	{
		return GetNetworkedEntity( "outBeam" );
	}

	public Entity? GetInboundBeam()
	{
		return GetNetworkedEntity( "SmallBeam" );
	}

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end  (GAP: the modules are always on)

	// AddCSLuaFile()

	// Sound when firing begins
	static readonly string fireSoundPath = Sound( "weapons/overloader_charge.wav" );
	// Ambient sound while firing
	static readonly string beamSoundPath = Sound( "weapons/asuran_beam.wav" );
	// Sound when a valid target gate is detected and the overloader prepares to fire
	static readonly string startupSoundPath = Sound( "NPC_FloorTurret.Deploy" );
	// Sound when the overloader shuts down (no longer able to fire)
	static readonly string shutdownSoundPath = Sound( "NPC_FloorTurret.Retire" );

	// Animation names
	const string startupAnimName = "open";
	const string shutdownAnimName = "close";
	const string firingAnimName = "firing";

	// A multiplier for the amount of energy needed to destroy a stargate.
	// i.e. energyNeeded = gate.capacity * energyMultiplier
	const double energyMultiplier = 0;

	const double MAX_GATE_DISTANCE = 2000;
	const double MIN_ENERGY_USAGE = 200;
	const double MAX_ENERGY_USAGE = 2000;

	// The numbe of seconds between each Think() call
	public double cycleInterval = 0.25;

	// The beam that is being fired
	public Entity? beam = null;
	// The gate on the overloader's end of the wormhole
	public Entity? localGate = null;
	// The gate on the other end of the wormhole
	public Entity? remoteGate = null;

	// Whether the weapon should prepare to fire
	public bool isArmed = false;
	// Whether the weapon has a gate targetted and is ready to fire
	public bool isActive = false;
	// Whether the weapon is firing into a gate
	public bool isFiring = false;

	// The stargate overloader is immune to EMP, as seen in the series
	public bool CDSEmp_Ignore = true;

	/// <summary>self.trace (IsAimedAtGate).</summary>
	public TraceRes? trace;
	/// <summary>self.beamSound: never assigned in the Lua.</summary>
	public CSoundPatch? beamSound;
	/// <summary>self.Outgoingbeam (CreateBeam's timer).</summary>
	public Entity? Outgoingbeam;
	double lastUseTime;

	// Spawns a gate overloader for the given player
	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_asuran_beam_max" ).GetInt();
		if ( ply.GetCount( "CAP_asuran_beam" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_asuran_weap\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() );
		ang = new Ang( 0, Lua.Mod( ang.Y, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360

		var ent = ents.Create( "asuran_gate_weapon" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );

		ply.AddCount( "CAP_asuran_beam", ent );
		return ent;
	}

	public override void PostEntityPaste( Entity? player, Entity Ent, object? CreatedEntities )
	{
		// StarGate.NotSpawnable(Ent:GetClass(), ply): ply is a global that is nil here (the parameter is named player)
		if ( StarGate.NotSpawnable( Ent.GetClass(), null ) ) { Remove(); return; }
		var PropLimit = GetConVar( "CAP_asuran_beam_max" ).GetInt();
		if ( IsValid( player ) )
		{
			if ( player!.GetCount( "CAP_asuran_beam" ) + 1 > PropLimit )
			{
				player.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_asuran_weap\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			player.AddCount( "CAP_asuran_beam", this );
		}
		StarGate.WireRDPostEntityPaste( this, player, Ent, CreatedEntities );
	}

	// Sets the gate overloader's model, physics, health, resources, wire inputs/outputs, etc.
	public override void Initialize()
	{
		SetModel( "models/Iziraider/gateweapon/gateweapon.mdl" );
		SetSolid( SOLID_VPHYSICS );
		PhysicsInit( SOLID_VPHYSICS );

		// Round up energy requirement
		SetEnergyUsage( 1000 );

		// Reset states (this sets them as networked variables)
		SetIsActive( false );
		SetIsFiring( false );

		// Set resources
		if ( HasRD )
		{
			AddResource( "energy", 1 );
		}

		// Set up wire inputs and outputs
		if ( HasWire )
		{
			CreateWireInputs( "Fire" );
			CreateWireOutputs( "Active" );
		}

		// The time when the USE key was last pressed on this entity
		lastUseTime = 0;
	}

	// Respond to a given wire input
	public override void TriggerInput( string inputName, object? inputValue )
	{
		if ( inputName == "Fire" )
		{
			if ( !( inputValue is double d && d == 0 ) && !( inputValue is int i && i == 0 ) )
			{
				Arm();
			}
			else
			{
				Disarm();
			}
		}
	}

	// Toggle armed state when the USE key is pressed on the overloader
	public override void Use( Entity? ply )
	{
		if ( lastUseTime + 3 >= CurTime() )
		{
			return;
		}

		if ( isArmed == false )
		{
			Arm();
		}
		else
		{
			Disarm();
		}

		lastUseTime = CurTime();
	}

	// Sets the amount of energy the overloader should use per second
	public void SetEnergyUsage( double energyUsage )
	{
		if ( energyUsage < MIN_ENERGY_USAGE )
		{
			energyUsage = MIN_ENERGY_USAGE;
		}
		else if ( energyUsage > MAX_ENERGY_USAGE )
		{
			energyUsage = MAX_ENERGY_USAGE;
		}

		energyPerSecond = energyUsage;
		energyPerCycle = energyUsage * cycleInterval;
	}

	// Returns a valid target stargate (nearby and in front of the overloader)
	public Entity? FindTarget()
	{
		foreach ( var gate in ents.FindByClass( "stargate_*" ) )
		{
			if ( gate.GetClass() == "stargate_orlin" ) return null;
			var gateDistance = GetPos().Distance( gate.GetPos() );

			if ( gateDistance < MAX_GATE_DISTANCE && IsAimedAtGate( gate ) )
			{
				return gate;
			}
		}

		return null;
	}

	// Returns whether there is Line-Of-Sight between the overloader's emitter and the given entity
	public bool IsAimedAtGate( Entity? gate )
	{
		if ( gate == null || gate.IsValid() == false )
		{
			return false;
		}

		var gateCentre = StarGate.GetEntityCentre( gate )!.Value;
		var emitterPos = GetEmitterPos();

		var gateDirection = gateCentre - emitterPos;
		var emitterDirection = emitterPos - gateCentre;

		var angleToGate = gateDirection.GetNormalized().Dot( GetAngles().Forward() );
		var angleFromGate = emitterDirection.GetNormalized().Dot( gate.GetAngles().Forward() );

		// If the cannon is not facing almost directly at the gate, return false
		if ( angleToGate < 0.98 || angleFromGate < 0.98 )
		{
			return false;
		}

		var vector = ( gateCentre - emitterPos ) * 1.1;
		var ignorableEntities = new List<Entity?> { this };
		trace = StarGate.Trace.New( emitterPos,
									vector,
									ignorableEntities );

		var traceEnt = trace.Entity;

		// If we had LOS on a gate, but now are hitting a player/NPC, return true so the overloader doesn't shut off
		// (the player/NPC will be disintegrated shortly and LOS should be restored)
		if ( IsValid( localGate ) &&
			IsValid( traceEnt ) && ( traceEnt!.IsPlayer() || traceEnt.IsNPC() ) )
		{
			return true;
		}

		var hasTraceHitGate = IsValid( traceEnt ) &&
								( traceEnt == gate ||
								traceEnt == ( gate as StargateBase )?.EventHorizon as Entity );

		return hasTraceHitGate;
	}

	// Returns whether the overloader is upright
	public bool IsUpright()
	{
		return GetAngles().Up().Dot( new Vec3( 0, 0, 1 ) ) > 0.8;
	}

	// Returns whether the given gate is a valid target
	public bool IsGateValidTarget( Entity? gate )
	{
		if ( gate != null && gate.IsValid() && IsAimedAtGate( gate ) )
		{
			return true;
		}
		else
		{
			return false;
		}
	}

	public void SetLocalGate( Entity? gate )
	{
		localGate = gate;
		SetNetworkedEntity( "localGate", gate );
	}

	// Clears the current target and shuts down the overloader
	public void ClearTarget()
	{
		Shutdown();

		SetLocalGate( null );
	}

	public int UpdateTransmitState()
	{
		if ( isFiring )
		{
			return TRANSMIT_ALWAYS;
		}
		else
		{
			return TRANSMIT_PVS;
		}
	}

	// Handles state transitions and cools down all stargates
	public override bool Think()
	{
		if ( localGate != null && IsGateValidTarget( localGate ) == false )
		{
			ClearTarget();
		}

		if ( isArmed )
		{
			if ( IsUpright() )
			{
				if ( isActive )
				{
					FireBeam();
				}
				else
				{
					localGate = FindTarget();

					if ( localGate != null )
					{
						Startup();
					}
				}
			}
			else
			{
				Shutdown();
			}
		}

		if ( HasRD && isActive )
		{
			var energyAvailable = GetResource( "energy" );
			ConsumeResource( "energy", energyPerCycle * 100 );
			// If there isn't enough energy left to power the beam for another second, stop firing
			if ( energyAvailable < energyPerSecond )
			{
				StopFiring();
				return false;
			}
		}

		NextThink( CurTime() + cycleInterval );
		return true;
	}

	// Prepares the overloader to fire
	// Returns: Whether startup was successful
	public bool Startup()
	{
		if ( isArmed == false )
		{
			return false;
		}
		else if ( isActive == true )
		{
			return true;
		}

		var readyAnimation = LookupSequence( startupAnimName );

		if ( readyAnimation != -1 )
		{
			ResetSequence( readyAnimation );
		}

		EmitSound( startupSoundPath, 80, 100 );

		SetLocalGate( localGate ); // Sets the local gate as a networked entity
		/*
		if(self.HasRD) then
			-- Allow the overloader to store the energy it needs for one second of fire
			self:AddResource("energy", self.energyPerSecond)
		end */

		SetIsActive( true );

		return true;
	}

	// Returns: whether the overloader could be shutdown
	public bool Shutdown()
	{
		if ( isActive == false )
		{
			return true;
		}

		StopFiring();
		/*
		if(self.HasRD) then
			-- Remove energy storage while the device is not active
			self:AddResource("energy", 1)
		end         */

		EmitSound( shutdownSoundPath, 100, 100 );

		var idleAnimation = LookupSequence( shutdownAnimName );

		if ( idleAnimation != -1 )
		{
			SetSequence( idleAnimation );
		}

		SetIsActive( false );
		UpdateWireOutputs();

		return true;
	}

	// Allows the overloader to acquire a target gate and fire when ready
	// Returns: whether the overloader could be armed
	public bool Arm()
	{
		isArmed = true;

		return true;
	}

	// Shuts down the overloader and prevents it from firing or acquiring a new target
	// Returns: whether the overloader could be disarmed
	public bool Disarm()
	{
		if ( isArmed == false )
		{
			return true;
		}

		Shutdown();
		isArmed = false;
		UpdateWireOutputs();

		return true;
	}

	// Fires the beam
	// Returns: whether firing succeeded
	public bool FireBeam()
	{
		if ( isArmed == false || isActive == false ||
			IsGateValidTarget( localGate ) == false ||
			StarGate.IsStargateOpen( localGate! ) == false ||
			StarGate.GetRemoteStargate( localGate! ) == null )
		{
			StopFiring();
			return false;
		}
		else if ( StarGate.IsIrisClosed( localGate! ) )
		{
			StopFiring();
			return false;
		}
		else if ( StarGate.IsStargateOutbound( localGate! ) == false )
		{
			StopFiring();
			return false;
		}

		if ( HasRD )
		{
			var energyAvailable = GetResource( "energy" );

			// If there isn't enough energy left to power the beam for another second, stop firing
			if ( energyAvailable < energyPerSecond )
			{
				StopFiring();
				return false;
			}
		}

		remoteGate = StarGate.GetRemoteStargate( localGate! );

		if ( remoteGate == null || remoteGate.IsValid() == false )
		{
			StopFiring();
			return false;
		}

		// If this is the starting shot
		if ( isFiring == false )
		{
			StartFiring();
		}

		if ( beamSound != null )
		{
			beamSound.Play();
		}

		// Make sure any DHDs near the gate are jammed
		// Do this constantly while firing to prevent players spawning a DHD in order to shut down the gate
		foreach ( var dhd in ( (StargateBase)remoteGate ).FindDHD() )
		{
			StarGate.JamDHD( (Entity)dhd, cycleInterval * 2 );
		}

		SetIsFiring( true );
		UpdateWireOutputs();

		if ( beam == null )
		{
			beam = CreateBeam();
		}

		return true;
	}

	public void StartFiring()
	{
		lastUseTime = CurTime();

		EmitSound( fireSoundPath, 100, 100 );

		var firingAnimation = LookupSequence( firingAnimName );

		if ( firingAnimation != -1 )
		{
			SetSequence( firingAnimation );
		}

		StarGate.JamRemoteGate( remoteGate );
		/*
		if(StarGate.GetStargateEnergyCapacity(self.remoteGate) == nil) then
			StarGate.SetStargateEnergyCapacity(self.remoteGate, StarGate.STARGATE_DEFAULT_ENERGY_CAPACITY)
		end

		if(self.remoteGate.excessPowerLimit == nil) then
			self.remoteGate.excessPowerLimit = StarGate.GetStargateEnergyCapacity(self.remoteGate) *
														  energyMultiplier
		end

		self.Entity:SetNetworkedEntity("remoteGate", self.remoteGate)  */
		remoteGate!["asuranweapon"] = this;
	}

	public void SetIsActive( bool isActive )
	{
		this.isActive = util.tobool( isActive );
		SetNetworkedBool( "isActive", this.isActive );
	}

	public void SetIsFiring( bool isFiring )
	{
		this.isFiring = util.tobool( isFiring );
		SetNetworkedBool( "isFiring", this.isFiring );
	}

	public Entity CreateBeam()
	{
		var gateMarker = StarGate.GetGateMarker( localGate );

		var beam = ents.Create( "env_laser" );
		beam.SetPos( GetEmitterPos() + GetForward() * 10 );
		beam.SetAngles( GetAngles() );
		beam.SetOwner( GetOwner() );
		beam.SetVar( "Owner", GetVar( "Owner", null ) );
		beam.SetKeyValue( "texture", "cable/crystal_beam1.vmt" );
		beam.SetKeyValue( "LaserTarget", gateMarker!.GetName() );
		beam.SetKeyValue( "renderamt", "0" );
		beam.SetKeyValue( "rendermode", "1" );
		beam.SetKeyValue( "rendercolor", "255 50 50" );
		beam.SetKeyValue( "TextureScroll", "20" );
		beam.SetKeyValue( "width", "30" );
		beam.SetKeyValue( "damage", energyPerCycle );
		beam.SetKeyValue( "dissolvetype", "0" );

		beam.Spawn();
		beam.SetParent( this );
		beam.Fire( "TurnOn", 1 );
		SetNetworkedEntity( "SmallBeam", beam );

		timer.Simple( 1.5, () => // Spawn the beam after the effect finishes
		{
			if ( remoteGate == null )
			{
				return;
			}

			var inBeamInfo = new EffectData();
			inBeamInfo.SetEntity( this );
			util.Effect( "GateWeapon_beams", inBeamInfo, true, true );

			var eh = (Entity)( (StargateBase)remoteGate ).EventHorizon!;
			var energyBeam = (EnergyLaser)ents.Create( "energy_laser" );
			energyBeam.Owner = this;
			energyBeam.SetPos( eh.GetPos() );
			energyBeam.Spawn();
			energyBeam.Activate();
			energyBeam.SetOwner( this );
			energyBeam.Setup( eh, "GateWep" );

			Outgoingbeam = energyBeam;

			// energyBeam.SoundPaths["active"] = Sound("weapons/asuran_beam.wav")
		} );

		SetNetworkedEntity( "outBeam", null ); // the Lua passes the global energyBeam (nil): the local of the timer function is out of scope here

		var sound = CreateSound( this, beamSoundPath );
		beam["sound"] = sound;

		if ( sound != null )
		{
			sound.Play();
		}

		return beam;
	}

	public void DestroyBeam( Entity beam )
	{
		if ( beam["sound"] is CSoundPatch sound )
		{
			sound.Stop();
			beam["sound"] = null;
		}

		beam.Remove();
		if ( IsValid( Outgoingbeam ) ) Outgoingbeam!.Remove();
	}

	// Stops the overloader firing
	// Returns: whether it was possible to stop firing
	public bool StopFiring()
	{
		if ( isFiring == false )
		{
			return false;
		}

		if ( beam != null && beam.IsValid() )
		{
			DestroyBeam( beam );
			beam = null;
		}

		// Attempt to un-jam gates individually incase one of them has been destroyed

		if ( remoteGate != null && remoteGate.IsValid() )
		{
			StarGate.UnJamGate( remoteGate );
			( (StargateBase)remoteGate ).DeactivateStargate( true );
			remoteGate["asuranweapon"] = null;
		}

		remoteGate = null;

		if ( localGate != null && localGate.IsValid() )
		{
			StarGate.UnJamGate( localGate );
			( (StargateBase)localGate ).DeactivateStargate( true );
		}
		else
		{
			localGate = null;
		}

		SetIsFiring( false );

		return true;
	}

	// Updates all wire output values
	public void UpdateWireOutputs()
	{
		if ( !HasWire )
		{
			return;
		}

		if ( isFiring )
		{
			SetWire( "Active", 1 );
		}
		else
		{
			SetWire( "Active", 0 );
		}
	}

	public override void OnRemove()
	{
		Disarm();
		StopFiring();
		if ( beamSound != null )
		{
			beamSound.Stop();
		}

		StarGate.WireRD.OnRemove( this );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "asuran_gate_weapon", StarGate.CAP_GmodDuplicator, "Data" ) end
	// end

	// if CLIENT then: ENT.Category = SGLanguage.GetMessage("entity_weapon_cat"); ENT.PrintName = SGLanguage.GetMessage("entity_asuran_weapon")

	/// <summary>The file body at load: list.Set("CAP.Entity", ...) and the registration of the class.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		Gmod.Gmod.CreateConVar( "CAP_asuran_beam_max", "1" ); // convars.lua
		w.Register( "asuran_gate_weapon", () => new AsuranGateWeapon(), AsuranGateWeapon.SpawnFunction );
		list.Set( "CAP.Entity", new AsuranGateWeapon().PrintName, "asuran_gate_weapon" );
	}
}
