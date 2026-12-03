using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/entities/gate_overloader.lua (Gate Overloader, PyroSpirit, Madman07): shared part and the SERVER block. ENT.Type = "anim", ENT.Base = "base_anim".
/// The CLIENT block only sets Category / PrintName from SGLanguage. GAPS: ENT:Use is the SIMPLE_USE of the engine layer; TakePhysicsDamage is done
/// by the host before OnTakeDamage (see Entities/Weapons.cs); Resource Distribution does not exist (HasRD is false), so the energy of the beam
/// is the energyPerCycle added to the remote gate and nothing is drawn from a network.
/// </summary>
public class GateOverloader : Entity, IFiringSource
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// Use the Stargate addon to add LS, RD and Wire support to this entity
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public bool HasRD = StarGate.HasResourceDistribution;
	public bool HasWire = true;

	public string PrintName = "Gate Overloader";
	public string WireDebugName = "Gate Overloader";
	public string Author = "PyroSpirit, Madman07";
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
			return emitter.Pos;
		}
		else
		{
			return GetPos() + GetForward() * 100;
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
			LookupAttachment( "emitter5" ),
			LookupAttachment( "emitter6" ),
		};

		var emitter = GetAttachment( attachmentIDs[beam - 1] );
		if ( emitter != null && emitter.Pos != null )
		{
			return emitter.Pos;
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

	public string GetBeamColour()
	{
		return "200 200 255";
	}

	public Entity? GetLocalGate()
	{
		return GetNetworkedEntity( "localGate" );
	}

	public Entity? GetRemoteGate()
	{
		return GetNetworkedEntity( "remoteGate" );
	}

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end  (GAP: see Register)

	// AddCSLuaFile()

	// Sound when firing begins
	static readonly string fireSoundPath = Sound( "weapons/overloader_charge.wav" );
	// Ambient sound while firing
	static readonly string beamSoundPath = Sound( "weapons/overloader_loop.wav" );
	// Sound when a valid target gate is detected and the overloader prepares to fire
	static readonly string startupSoundPath = Sound( "NPC_FloorTurret.Deploy" );
	// Sound when the overloader shuts down (no longer able to fire)
	static readonly string shutdownSoundPath = Sound( "NPC_FloorTurret.Retire" );

	//local defaultModel = "models/pyro_overloader/overloader.mdl"

	// Animation names
	const string startupAnimName = "open";
	const string shutdownAnimName = "idle";
	const string firingAnimName = "firing";

	// A multiplier for the amount of energy needed to destroy a stargate.
	// i.e. energyNeeded = gate.capacity * energyMultiplier
	const double energyMultiplier = 5;

	const double MAX_GATE_DISTANCE = 2000;
	const double MIN_ENERGY_USAGE = 400;
	const double MAX_ENERGY_USAGE = 4000;

	// The numbe of seconds between each Think() call
	public double cycleInterval = 0.2;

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
	// Whether the weapon is exploding
	public bool isDestructing = false;
	// Whether the beam should come out of the other end of the wormhole (as with the Asuran satellite weapon)
	//ENT.isBeamCoherent = false

	// The stargate overloader is immune to EMP, as seen in the series
	public bool CDSEmp_Ignore = true;

	/// <summary>self.trace (IsAimedAtGate): public like the table field, so energy_beam finds it on its source.</summary>
	public TraceRes? trace;
	public Entity? emitterMarker;
	public CSoundPatch? beamSound;
	public bool isCombatSystemEnabled;
	double lastUseTime;

	// Spawns a gate overloader for the given player
	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_overloader_max" ).GetInt();
			if ( ply.GetCount( "CAP_overloader" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_overloader\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				return null;
			}
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() );
		ang = new Ang( 0, Lua.Mod( ang.Y, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360

		var ent = ents.Create( "gate_overloader" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();

		if ( IsValid( tr.Entity ) )
		{
			var model = tr.Entity!.GetModel();
			if ( model == "models/madman07/overped/overped.mdl" )
			{
				ent.SetPos( tr.Entity.GetPos() + new Vec3( 0, 0, 30 ) );
				ent.SetAngles( tr.Entity.GetAngles() );
				constraint.Weld( ent, tr.Entity, 0, 0, 0, true );
				var phys = tr.Entity.GetPhysicsObject();
				if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );
			}
		}
		else
		{
			var phys = ent.GetPhysicsObject();
			if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );
		}

		if ( IsValid( ply ) )
		{
			ply.AddCount( "CAP_overloader", ent );
		}
		return ent;
	}

	public override void StartTouch( Entity ent )
	{
		if ( IsValid( ent ) )
		{
			var model = ent.GetModel();
			if ( model == "models/madman07/overped/overped.mdl" )
			{
				SetPos( ent.GetPos() + new Vec3( 0, 0, 30 ) );
				SetAngles( ent.GetAngles() );
				constraint.Weld( ent, this, 0, 0, 0, true );
				var fx = new EffectData();
				fx.SetEntity( this );
				util.Effect( "propspawn", fx );
			}
		}
	}

	public override void PostEntityPaste( Entity? player, Entity Ent, object? CreatedEntities )
	{
		// StarGate.NotSpawnable(Ent:GetClass(), ply): ply is a global that is nil here (the parameter is named player)
		if ( StarGate.NotSpawnable( Ent.GetClass(), null ) ) { Remove(); return; }
		var PropLimit = GetConVar( "CAP_overloader_max" ).GetInt();
		if ( IsValid( player ) && player!.IsPlayer() && player.GetCount( "CAP_overloader" ) + 1 > PropLimit )
		{
			player.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_overloader\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			Remove();
			return;
		}
		if ( IsValid( player ) )
		{
			player!.AddCount( "CAP_overloader", this );
		}
		StarGate.WireRDPostEntityPaste( this, player, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "gate_overloader", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's

	// Sets the gate overloader's model, physics, health, resources, wire inputs/outputs, etc.
	public override void Initialize()
	{
		SetModel( "models/pyro_overloader/overloader.mdl" );
		SetSolid( SOLID_VPHYSICS );
		PhysicsInit( SOLID_VPHYSICS );

		// Round up energy requirement
		SetEnergyUsage( math.ceil( energyPerSecond ) );

		// Set health
		SetMaxHealth( 300 );
		SetHealth( 300 );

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
			CreateWireOutputs( "Active", "Percent", "Energy", "Time" );
		}

		// The time when the USE key was last pressed on this entity
		lastUseTime = 0;

		//self.isBeamCoherent = false
		//self.Entity:SetNetworkedBool("isBeamCoherent", self.isBeamCoherent)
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

		if ( HasRD )
		{
			var energyAvailable = GetResource( "energy" );

			// If there isn't enough energy left to power the beam for another second, stop firing
			if ( energyAvailable < energyPerSecond )
			{
				StopFiring();
			}
		}

		NextThink( CurTime() + cycleInterval );
		return true;
	}

	// Updates all wire output values
	public void UpdateWireOutputs()
	{
		if ( !HasWire )
		{
			return;
		}

		if ( isFiring && remoteGate!["excessPowerLimit"] is double excessPowerLimit && remoteGate["excessPower"] is double excessPower )
		{
			var energyRequired = excessPowerLimit -
								excessPower;
			var timeLeft = ( energyRequired / energyPerSecond );
			if ( StarGate.IsIrisClosed( remoteGate ) )
			{
				timeLeft = timeLeft * 2;
			}
			var perc = ( excessPower / excessPowerLimit ) * 100;
			SetWire( "Energy", energyRequired );
			SetWire( "Percent", perc );
			SetWire( "Time", timeLeft );
			SetWire( "Active", 1.0 );
		}
		else
		{
			SetWire( "Energy", 0.0 );
			SetWire( "Percent", 0.0 );
			SetWire( "Active", 0.0 );
			SetWire( "Time", -1.0 );
		}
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

		if ( HasRD )
		{
			// Allow the overloader to store the energy it needs for one second of fire
			//self:AddResource("energy", self.energyPerSecond)
		}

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

		if ( HasRD )
		{
			// Remove energy storage while the device is not active
			//self:AddResource("energy", 1)
		}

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

		if ( beam == null )
		{
			beam = CreateBeam();
		}

		HeatGate( remoteGate );
		UpdateWireOutputs();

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

		if ( StarGate.GetStargateEnergyCapacity( remoteGate! ) == null )
		{
			StarGate.SetStargateEnergyCapacity( remoteGate!, StarGate.STARGATE_DEFAULT_ENERGY_CAPACITY );
		}

		if ( remoteGate!["excessPowerLimit"] == null )
		{
			remoteGate["excessPowerLimit"] = StarGate.GetStargateEnergyCapacity( remoteGate )!.Value * energyMultiplier;
		}
		// fix for rd2
		if ( (double)remoteGate["excessPowerLimit"]! < StarGate.STARGATE_DEFAULT_ENERGY_CAPACITY )
		{
			remoteGate["excessPowerLimit"] = StarGate.STARGATE_DEFAULT_ENERGY_CAPACITY;
		}

		remoteGate["overloader"] = this;
		SetNetworkedEntity( "remoteGate", remoteGate );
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
		var inBeamInfo = new EffectData();
		inBeamInfo.SetEntity( this );
		util.Effect( "InBeam", inBeamInfo, true, true );

		var gateMarker = StarGate.GetGateMarker( localGate );

		var beam = ents.Create( "env_laser" );
		beam.SetPos( GetEmitterPos() );
		beam.SetAngles( GetAngles() );
		beam.SetOwner( GetOwner() );
		beam.SetVar( "Owner", GetVar( "Owner", null ) );
		beam.SetKeyValue( "texture", "cable/crystal_beam1.vmt" );
		beam.SetKeyValue( "LaserTarget", gateMarker!.GetName() );
		beam.SetKeyValue( "renderamt", "0" );
		beam.SetKeyValue( "rendermode", "1" );
		beam.SetKeyValue( "rendercolor", GetBeamColour() );
		beam.SetKeyValue( "TextureScroll", "20" );
		beam.SetKeyValue( "width", "30" );
		beam.SetKeyValue( "damage", energyPerCycle );
		beam.SetKeyValue( "dissolvetype", "2" );

		beam.Spawn();
		beam.SetParent( this );
		beam.Fire( "TurnOn", 1 );

		beam["subBeams"] = CreateSubBeams();

		var sound = CreateSound( beam, beamSoundPath );
		beam["sound"] = sound;

		if ( sound != null )
		{
			sound.Play();
		}

		return beam;
	}

	public void DestroyBeam( Entity beam )
	{
		DestroySubBeams( beam["subBeams"] as List<Entity> );

		if ( beam["sound"] is CSoundPatch sound )
		{
			sound.Stop();
			beam["sound"] = null;
		}

		beam.Remove();
	}

	public List<Entity> CreateSubBeams()
	{
		if ( emitterMarker == null || emitterMarker.IsValid() == false )
		{
			emitterMarker = ents.Create( "info_target" );
			emitterMarker.SetPos( GetEmitterPos() );
			emitterMarker.SetName( "EmitterMarker" + EntIndex() );
			emitterMarker.Spawn();
			emitterMarker.SetParent( this );
		}

		var beams = new List<Entity>();

		for ( var attachmentNum = 1; attachmentNum <= 6; attachmentNum++ )
		{
			var beam = ents.Create( "env_laser" );
			beam.SetPos( GetSubBeamPos( attachmentNum ) );
			beam.SetOwner( GetOwner() );
			beam.SetVar( "Owner", GetVar( "Owner", null ) );
			beam.SetKeyValue( "texture", "cable/crystal_beam1.vmt" );
			beam.SetKeyValue( "rendercolor", GetBeamColour() );
			beam.SetKeyValue( "renderamt", "0" );
			beam.SetKeyValue( "rendermode", "1" );
			beam.SetKeyValue( "TextureScroll", "20" );
			beam.SetKeyValue( "width", "5" );
			beam.SetKeyValue( "damage", energyPerCycle / 6 );
			beam.SetKeyValue( "dissolvetype", "2" );
			beam.SetKeyValue( "LaserTarget", emitterMarker.GetName() );

			beam.Spawn();
			beam.SetParent( this );
			beam.Fire( "TurnOn", 1 );

			beams.Add( beam );
		}

		return beams;
	}

	public void DestroySubBeams( List<Entity>? subBeams )
	{
		foreach ( var beam in subBeams! )
		{
			beam.Remove();
		}

		if ( emitterMarker != null && emitterMarker.IsValid() )
		{
			emitterMarker.Remove();
			emitterMarker = null;
		}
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
			remoteGate["overloader"] = null;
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
		//self.Entity:SetOverlayText("")

		return true;
	}

	public bool HeatGate( Entity? gate )
	{
		if ( gate == null )
		{
			error( "The gate passed to HeatGate(gate) cannot be nil.\n" );
			return false;
		}
		else if ( gate.IsValid() == false )
		{
			error( "The gate passed to HeatGate(gate) was not a valid entity.\n" );
			return false;
		}
		else if ( energyPerCycle <= 0 )
		{
			return true;
		}
		else if ( gate["isOverloading"] is true )
		{
			return true;
		}

		double addedEnergy;

		if ( HasRD )
		{
			ConsumeResource( "energy", energyPerCycle * 100 );
			addedEnergy = energyPerCycle;
		}
		else
		{
			addedEnergy = energyPerCycle;
		}

		// If the remote gate has its iris closed, it will absorb only half as much energy
		if ( StarGate.IsIrisClosed( gate ) )
		{
			addedEnergy = addedEnergy / 2;
		}

		// If the beam is coming out of the remote gate, only a quarter of its energy should build up in the gate
		// if(self:IsBeamCoherent()) then
		// addedEnergy = addedEnergy / 4
		// end

		if ( gate["excessPower"] == null )
		{
			gate["excessPower"] = 0.0;
		}

		addedEnergy = math.ceil( addedEnergy );
		gate["excessPower"] = (double)gate["excessPower"]! + addedEnergy;
		/*
		if(self.HasRD) then
			-- Increase the energy capacity of the gate so that it can hold the additional energy build-up
			self:AddResource("energy", StarGate.GetStargateEnergyCapacity(gate) + addedEnergy)
			-- Supply the energy from the beam to the gate
			--self:SupplyResource("energy", addedEnergy)
		end  */

		// If the gate can no longer hold any more energy, make it explode
		if ( gate["excessPower"] is double excessPower && gate["excessPowerLimit"] is double excessPowerLimit && excessPower >= excessPowerLimit /* && not self:FindAsuran(gate)*/ )
		{
			gate["isOverloading"] = true;

			var overloadEffect = new EffectData();
			overloadEffect.SetEntity( this );
			util.Effect( "Unstable", overloadEffect );

			timer.Simple( 30, () => { if ( IsValid( gate ) ) StarGate.DestroyStargate( gate ); } );
		}

		return true;
	}
	/*
	function ENT:FindAsuran(gat)
		if (not IsValid(gat)) then return end
		local pos = gat:GetPos();
		for _,e in pairs(ents.FindByClass("asuran_gate_weapon")) do
			if(IsValid(e)) then
				local e_pos = e:GetPos();
				local dist = (e_pos - pos):Length();
				if (dist <= gat.DHDRange) then
					local add = true;
					for _,gate in pairs(gat:GetAllGates()) do
						if(gate ~= self.Entity and (gate:GetPos() - e_pos):Length() < dist) then
							add = false;
							break;
						end
					end
					if(add) then
						return true;
					end
				end
			end
		end
		return false;
	end     */

	// Causes the gate overloader to take the given damage
	public override void OnTakeDamage( Wire.Gmod.DamageInfo damageInfo )
	{
		if ( damageInfo.GetInflictor()!.GetClass() == "env_laser" && IsValid( beam ) )
		{
			foreach ( var beam in (List<Entity>)this.beam!["subBeams"]! )
			{
				if ( damageInfo.GetInflictor() == beam )
				{
					damageInfo.SetDamage( 0 );
					return;
				}
			}
		}

		if ( isDestructing == false && isCombatSystemEnabled != true )
		{
			// self.Entity:TakePhysicsDamage(damageInfo)  (GAP: done by the host before OnTakeDamage)

			SetHealth( Health() - damageInfo.GetDamage() );

			if ( Health() <= 0 )
			{
				Destruct();
			}
		}
	}

	// Destroys the gate overloader
	public void Destruct()
	{
		if ( isDestructing )
		{
			return;
		}

		isDestructing = true;

		var blastRadius = 200;
		var blastDamage = energyPerSecond / 50;

		var destructEffect = new EffectData();
		destructEffect.SetOrigin( GetPos() );
		destructEffect.SetRadius( blastRadius / 2 );
		destructEffect.SetMagnitude( energyPerSecond / 10 );
		util.Effect( "Explosion", destructEffect, true, true );

		var owner = GetVar( "Owner", this ) as Entity;
		util.BlastDamage( this, owner, GetPos(), blastRadius, blastDamage );

		Remove();
	}

	// Does cleanup if the gate overloader is being removed
	public override void OnRemove()
	{
		Disarm();
		StopFiring();
		if ( beamSound != null )
		{
			beamSound.Stop();
		}

		//StarGate.UnregisterEntity(self)
		StarGate.WireRD.OnRemove( this );
	}

	// end

	// if CLIENT then: ENT.Category = SGLanguage.GetMessage("entity_weapon_cat"); ENT.PrintName = SGLanguage.GetMessage("entity_overloader")

	/// <summary>The file body at load: list.Set("CAP.Entity", ...) and the registration of the class.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "gate_overloader", () => new GateOverloader(), GateOverloader.SpawnFunction );
		list.Set( "CAP.Entity", new GateOverloader().PrintName, "gate_overloader" );
	}
}
