using System;
using System.Collections.Generic;
using Wire.Cap.Horizon;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>ENT.Start of energy_beam: where the beam starts (the table the Lua keeps in self.Start; Setup and Think copy and replace it).</summary>
public sealed class EnergyBeamStart
{
	public Vec3? offset = new Vec3( 0, 0, 0 );
	public Ang? angle = new Ang( 0, 0, 0 );
	public Entity? Entity;
	/// <summary>Start.forwardOffset: OnHitEventHorizon writes it, nothing reads it.</summary>
	public Ang? forwardOffset;

	public Vec3 GetPos()
	{
		if ( IsValid2( Entity ) )
		{
			var pos = Entity!.GetPos();

			if ( offset != null )
				pos = pos + offset.Value;

			return pos;
		}
		else
		{
			error( "energy_beam.Start.GetPos: Start entity is not valid.\n" );
			return default;
		}
	}

	public Vec3 GetForward()
	{
		if ( IsValid2( Entity ) )
		{
			var forward = Entity!.GetForward();

			if ( angle != null )
				forward = ( forward.Angle() + angle.Value ).Forward();

			return forward;
		}
		else
		{
			error( "energy_beam.Start.GetForward: Start entity is not valid.\n" );
			return default;
		}
	}

	public bool IsValid()
	{
		if ( IsValid2( Entity ) )
		{
			if ( Entity!.GetClass() != "event_horizon" )
			{
				return true;
			}
			else
			{
				var startGate = Entity.GetParent();

				// Lua: return StarGate:IsIrisClosed(startGate) == false. The colon call hands the StarGate table to IsIrisClosed as "gate"; the table has no
				// irisclosed and no IsBlocked, so the function answers nil and nil == false is false: a beam that starts on an event horizon is never valid.
				return false;
			}
		}
		else
		{
			return false;
		}
	}

	/// <summary>table.Copy(self.Start).</summary>
	public EnergyBeamStart Copy() => new EnergyBeamStart { offset = offset, angle = angle, Entity = Entity, forwardOffset = forwardOffset };

	static bool IsValid2( Entity? X ) => EnergyBeam.IsValid2( X );
}

/// <summary>An entity with an ENT:IsFiring() function (what energy_beam asks of its source: gate_overloader, ...).</summary>
public interface IFiringSource
{
	bool IsFiring();
}

/// <summary>ENT.End of energy_beam: the info_target the laser aims at.</summary>
public sealed class EnergyBeamEnd
{
	public Entity? Entity;

	public Vec3? GetPos()
	{
		if ( EnergyBeam.IsValid2( Entity ) )
		{
			return Entity!.GetPos();
		}
		else
		{
			return null;
		}
	}
}

/// <summary>ENT.Damage of energy_beam.</summary>
public sealed class EnergyBeamDamage
{
	public double amount = 5;
	public double radius = 100;
}

/// <summary>
/// lua/entities/energy_beam.lua (PyroSpirit): a beam that grows from a start entity and follows what feeds it. ENT.Type = "anim",
/// ENT.Base = "base_entity", ENT.DoNotDuplicate = true. The client part (the networked start / end getters) is GetStartEntity / GetStartPos / GetEndPos.
/// GAP: env_laser is the engine entity of <see cref="EnvLaser"/> (its documented behaviour); the instance tables (Start, End, Source, Damage, Sounds) are
/// per entity, as GMod copies the ENT table when it makes the entity.
/// </summary>
public sealed class EnergyBeam : Entity
{
	public bool DoNotDuplicate = true;

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end
	// AddCSLuaFile()

	public bool CAP_NotSave = true;

	const double cycleInterval = 0.25;

	// Comment out the contents of this function to disable debugging messages
	void DebugMsg( params object?[] args )
	{
		//Msg("energy_beam ", self:EntIndex(), ": ", ..., "\n")
	}

	public static bool IsValid2( Entity? X )
	{
		if ( X != null && X.IsValid() )
		{
			return true;
		}
		else
		{
			return false;
		}
	}

	// Beam --

	public double speed = 1000;
	public double radius = 5;
	public Vec3 forward = new Vec3( 0, 0, 0 );
	public Vec3 vector = new Vec3( 0, 0, 0 );
	/// <summary>self.trace: read by the beam that has this one as its source (and by any source that is aimed at); kept in the table of the entity.</summary>
	public TraceRes? trace { get => this["trace"] as TraceRes; set => this["trace"] = value; }
	public Entity? Laser;
	public string colour = "255 255 255";
	public string? effect;

	// Beam Source --

	public sealed class SourceTable { public Entity? Entity; }
	public SourceTable Source = new();

	// Beam Start --

	public EnergyBeamStart Start = new();

	// Beam End --

	public EnergyBeamEnd End = new();

	// Damage --

	public EnergyBeamDamage Damage = new();

	// Sounds --

	public readonly Dictionary<string, string> SoundPaths = new() { ["active"] = Sound( "StarGate/OutBeamLoop.wav" ) };

	public readonly Dictionary<string, CSoundPatch?> Sounds = new();

	// Other --

	// Was the start entity valid last cycle?
	public bool wasStartValid = true;
	// Is this entity immune from teleportation by stargate teleporters? (gates, rings, etc.)
	public new bool NotTeleportable = true;

	public Entity? RemoteGateBeam;
	double LastThink, Ftime;

	public override void Initialize()
	{
		if ( Start.Entity == null )
		{
			error( GetClass() + " must have a start entity set." );
		}
		else if ( Source.Entity == null )
		{
			error( GetClass() + " must have a source entity set." );
		}

		SetSolid( SOLID_NONE );
		SetNotSolid( true );
		SetCollisionGroup( COLLISION_GROUP_NONE );
		SetGravity( 0 );
		DrawShadow( false );
		SetColor( Color( 0, 0, 0, 0 ) );
		LastThink = CurTime();
		Ftime = 0;
	}

	public override bool Think()
	{
		var time = CurTime();
		Ftime = time - LastThink;
		LastThink = time;
		NextThink( time + 0.2 );

		var isSourceValid = IsSourceValid();
		var isStartValid = Start.IsValid();

		if ( GetLength() > 0 ||
			( isSourceValid && isStartValid ) )
		{
			Extend();
		}

		// Stop beam continuity if source is no longer supplying the beam
		if ( isSourceValid == false )
		{
			Source.Entity = null;

			DebugMsg( "shrinking (source not valid)" );
			Shrink();

			// If beam has been shrunk down to length 0, destroy this entity
			if ( GetLength() <= 0 )
			{
				DebugMsg( "removing (length 0)" );
				Remove();
				return false;
			}
		}
		else
		{
			// If the beam's start entity is no longer valid, shrink the beam
			if ( isStartValid == false )
			{
				DebugMsg( "shrinking (start not valid)" );
				Shrink();

				wasStartValid = false;

				// If the beam is completely gone, but the start entity still exists, do no more until the start entity becomes valid again
				// If the start entity no longer exists, destroy the beam
				if ( GetLength() <= 0 )
				{
					if ( IsValid2( Start.Entity ) == false )
					{
						DebugMsg( "removing (length 0 and start entity no longer exists)" );
						Remove();
						return false;
					}
				}
			}
			else if ( wasStartValid == false )
			{
				Shrink();
				DebugMsg( "shrinking (start was previously not valid)" );

				var newBeam = (EnergyBeam)ents.Create( "energy_beam" );
				newBeam.Setup( Source.Entity,
							  Start.Copy(),
							  Damage,
							  speed,
							  colour,
							  effect );

				newBeam.Spawn();
				newBeam.Activate();

				// Set the start entity to nil so that this code never runs again (we don't want to create multiple replacement beams)
				Start.Entity = null;
			}
			else
			{
				UpdateStartPos();

				wasStartValid = true;
			}
		}

		return true;
	}

	// Sets up the energy beam.
	// source: The entity that created this beam (must have a trace variable or IsFiring function)
	public void Setup( Entity? source, EnergyBeamStart Start, EnergyBeamDamage? Damage, double? beamSpeed, string? beamColour, string? effectName, double? radius = null )
	{
		var errHeader = "Error in " + GetClass() + ":Setup, ";

		var startEnt = Start.Entity ?? source;

		this.Source.Entity = source ?? throw new LuaError( errHeader + "No source given.\n" );

		this.Start.Entity = startEnt;
		this.Start.offset = Start.offset ?? new Vec3( 0, 0, 0 );
		this.Start.angle = Start.angle ?? new Ang( 0, 0, 0 );
		SetNetworkedEntity( "startEnt", startEnt );

		forward = this.Start.GetForward();

		speed = beamSpeed ?? throw new LuaError( errHeader + "No speed given.\n" );

		this.Damage = Damage ?? throw new LuaError( errHeader + "No damage table passed.\n" );

		colour = beamColour ?? throw new LuaError( errHeader + "No beam colour given.\n" );

		effect = effectName;

		this.radius = radius ?? 5;

		SetOwner( startEnt );
		SetVar( "Owner", source.GetVar( "Owner", source ) );

		UpdateStartPos();
	}

	// Beam Functions --

	public void CreateLaser( Entity? owner = null )
	{
		if ( Start.IsValid() == false )
		{
			error( "Start entity of energy_beam is not valid - cannot create env_laser.\n" );
		}

		if ( IsValid2( Laser ) )
		{
			RemoveLaser();
		}

		var startPos = Start.GetPos();

		var beam = ents.Create( "env_laser" );
		Laser = beam;

		beam.SetOwner( owner );
		beam.SetVar( "Owner", owner );
		beam.SetKeyValue( "texture", "cable/crystal_beam1.vmt" );

		if ( effect != null )
		{
			beam.SetKeyValue( "renderamt", "0" );
		}

		beam.SetKeyValue( "rendercolor", colour );
		beam.SetKeyValue( "TextureScroll", "20" );
		beam.SetKeyValue( "width", radius * 2 );
		beam.SetKeyValue( "damage", Damage.amount );
		beam.SetKeyValue( "dissolvetype", "2" );

		UpdateStartPos();
		SetEndPos( startPos + Start.GetForward() );

		//beam:SetParent(nil)
		beam.Spawn();
		//beam:SetParent(self.Start.Entity)

		beam.Fire( "TurnOn", 1 );

		if ( effect != null )
		{
			var beamInfo = new EffectData();
			beamInfo.SetOrigin( startPos );
			beamInfo.SetMagnitude( speed );
			beamInfo.SetNormal( forward );
			beamInfo.SetEntity( this );

			util.Effect( effect, beamInfo );
		}

		Sounds["active"] = CreateSound( Laser, SoundPaths["active"] );

		if ( Sounds["active"] != null )
		{
			Sounds["active"]!.Play();
		}

		DebugMsg( "created env_laser" );
	}

	public void RemoveLaser()
	{
		if ( Sounds.TryGetValue( "active", out var active ) && active != null )
		{
			active.Stop();

			DebugMsg( "stopped sound" );
		}

		if ( IsValid2( Laser ) )
		{
			Laser!.Fire( "TurnOff", 1 );
			Laser.Remove();
			Laser = null;

			DebugMsg( "removed env_laser" );
		}

		if ( IsValid2( End.Entity ) )
		{
			End.Entity!.Remove();
			End.Entity = null;
		}
	}

	public void SendPosToClient()
	{
		if ( IsValid2( Laser ) == false || IsValid2( End.Entity ) == false )
		{
			return;
		}

		var startPos = Laser!.GetPos();
		var endPos = End.GetPos();

		//umsg.Start("energy_beam_pos")
		//umsg.Vector(startPos)
		//umsg.Vector(endPos)
		//umsg.End()
	}

	public bool UpdateStartPos()
	{
		if ( Start.IsValid() == false )
		{
			return false;
		}

		var startEnt = Start.Entity;
		Vec3? currentStartPos = null;

		if ( IsValid2( Laser ) )
		{
			currentStartPos = Laser!.GetPos();
		}

		var newStartPos = Start.GetPos();

		if ( currentStartPos != newStartPos )
		{
			if ( IsValid2( Laser ) )
			{
				// Add code here to offset newStartPos by self.radius in a direction
				// derived from the current time. This will cause the laser to form a
				// cylinder over a short period of time, which should adequately
				// emulate a laser of the required radius.
				Laser!.SetPos( newStartPos );
			}

			SetNetworkedVector( "start", newStartPos );
			SendPosToClient();
		}

		forward = Start.GetForward();

		if ( IsValid2( Laser ) )
		{
			Laser!.SetAngles( forward.Angle() );
			Laser.SetParent( startEnt );
		}

		DebugMsg( "updating start position to ", newStartPos );
		return true;
	}

	public void SetEndPos( Vec3 pos )
	{
		if ( IsValid2( End.Entity ) == false )
		{
			End.Entity = ents.Create( "info_target" );
			End.Entity.SetName( "EnergyBeamEndpoint" + EntIndex() );
			End.Entity.Spawn();
			End.Entity.Activate();
		}

		// Add code here to offset pos by self.radius in a direction
		// derived from the current time. This will cause the laser to form a
		// cylinder over a short period of time, which should adequately
		// emulate a laser of the required radius.

		if ( pos != End.Entity!.GetPos() )
		{
			End.Entity.SetPos( pos );

			SetNetworkedVector( "end", pos );
			SendPosToClient();
		}

		Vec3? startPos = null;

		if ( IsValid2( Laser ) )
		{
			startPos = Laser!.GetPos();
		}
		else if ( IsValid2( Start.Entity ) )
		{
			startPos = Start.GetPos();
		}
		else
		{
			error( "energy_beam: cannot determine start position.\n" );
		}

		vector = ( pos - startPos!.Value );
		forward = vector.GetNormalized();

		if ( IsValid2( Laser ) )
		{
			Laser!.SetKeyValue( "LaserTarget", End.Entity.GetName() );
		}

		DebugMsg( "updating end position to ", pos );
	}

	public double GetLength()
	{
		if ( IsValid2( End.Entity ) == false || IsValid2( Laser ) == false )
		{
			return 0;
		}
		else
		{
			return math.Round( SourceMath.Distance( End.GetPos()!.Value, Laser!.GetPos() ) );
		}
	}

	public bool IsSourceValid()
	{
		var sourceEnt = Source.Entity;

		if ( IsValid2( sourceEnt ) )
		{
			var canSourceFire = sourceEnt is IFiringSource || sourceEnt!["IsFiring"] != null;
			bool? isSourceFiring = null;

			// If the source entity isn't firing, then it isn't valid
			if ( canSourceFire )
			{
				isSourceFiring = sourceEnt is IFiringSource fs ? fs.IsFiring() : ( (Func<bool>)sourceEnt["IsFiring"]! )();

				if ( isSourceFiring == false )
				{
					DebugMsg( "source invalid - it is not firing" );
					return false;
				}
			}

			// If the source entity has not yet started targetting, it is still valid
			if ( sourceEnt["trace"] == null && isSourceFiring == true )
			{
				return true;
			}
			else if ( sourceEnt["trace"] is TraceRes srcTrace )
			{
				var traceEnt = srcTrace.Entity;

				// If the trace isn't aimed at an entity, return false, otherwise check whether the entity is this beam's source
				if ( IsValid2( traceEnt ) )
				{
					// If source is firing into the EH that is linked to the EH this beam is coming from, return true, ELSE
					// If source is firing at where this beam starts, return true, ELSE
					// Return false if source is not aimed at a valid starting entity for this beam

					if ( traceEnt!.GetClass() == "event_horizon" )
					{
						var remoteEH = ( traceEnt as EventHorizonEntity )?.Target;

						if ( remoteEH == Start.Entity )
						{
							return true;
						}
					}
					else if ( traceEnt == Start.Entity )
					{
						return true;
					}
					else
					{
						DebugMsg( "source invalid - it is not aimed at a valid start entity" );
						return false;
					}
				}
				else
				{
					DebugMsg( "source invalid - it is not aimed at anything" );
					return false;
				}
			}
			else
			{
				DebugMsg( "source invalid - cannot determine if source is firing" );
				return false;
			}
			// the Lua function ends here for an event_horizon trace that is not linked to this start: it returns nothing, which the callers read as not valid
			return false;
		}
		else
		{
			DebugMsg( "source invalid - it does not exist" );
			return false;
		}
	}

	public void Extend()
	{
		if ( IsValid2( Laser ) == false )
		{
			CreateLaser();
		}

		var newLength = GetLength() + ( speed * Ftime );
		var beamVector = forward * newLength;

		DebugMsg( "extending beam length from ", GetLength(), " to ", newLength );

		var ignorableEntities = new List<Entity?> { this };
		var startEnt = Start.Entity;

		if ( IsValid2( startEnt ) )
		{
			ignorableEntities = new List<Entity?> { this, startEnt, ( startEnt as StargateBase )?.EventHorizon as Entity };
		}

		var startPos = Laser!.GetPos();
		var owner = GetVar( "Owner", this ) as Entity;
		if ( !IsValid( owner ) ) return;

		// self.trace = StarGate:ShieldTrace(startPos,
		// beamVector,
		// ignorableEntities,
		// true)

		trace = StarGate.Trace.New( startPos, beamVector, ignorableEntities );

		var hitEnt = trace.Entity;
		var hitPos = trace.HitPos;

		SetEndPos( hitPos );

		// Lua: StarGate:EmitHeat(hitPos, (self.Damage.amount / 50) * self.Ftime, self.Damage.radius, owner). The colon call shifts the arguments by one and
		// neither CombatDamageSystem nor gcombat exist here, so EmitHeat answers false and does nothing.

		if ( IsValid2( hitEnt ) )
		{
			DebugMsg( "has hit entity ", hitEnt );

			if ( hitEnt!.GetClass() == "shield" || hitEnt.GetClass() == "ship_shield" )
			{
				hitEnt.Hit( this, hitPos, Damage.amount * Ftime, trace.Normal * -1, 0 );
			}
			else if ( hitEnt.GetClass() == "shield_core_buble" )
			{
				hitEnt.Hit( this, hitPos, Damage.amount * Ftime, trace.Normal * -1, 0 );
			}
			else if ( hitEnt.GetClass() == "event_horizon" )
			{
				var remoteEH = ( hitEnt as EventHorizonEntity )?.Target;

				if ( startEnt != remoteEH && remoteEH != null )
				{
					OnHitEventHorizon( hitEnt, hitPos );
				}
			}
			/*elseif(CombatDamageSystem) then
				cds_disintigratepos(hitPos, 1, owner)
			elseif(gcombat) then
				gcombat.nrghit(hitEnt, self.Damage.amount * self.Ftime, self.Damage.amount, hitPos, hitPos)*/
			else
			{
				hitEnt.TakeDamage( Damage.amount * Ftime, owner, this );
			}
		}
		else
		{
			if ( IsValid2( this ) )
			{
				util.BlastDamage( this,
					owner,
					hitPos,
					Damage.radius,
					Damage.amount * Ftime );
			}
		}
	}

	public void OnHitEventHorizon( Entity eventHorizon, Vec3 hitPos )
	{
		var remoteEH = ( eventHorizon as EventHorizonEntity )?.Target;

		if ( remoteEH == null )
		{
			error( "energy_beam hit an event horizon that has no endpoint - should be impossible!" );
		}

		// Lua: StarGate:GetTeleportedVector(eventHorizon, remoteEH, hitPos, self.forward). StarGate has no GetTeleportedVector (the CAP Lua only defines
		// GetTeleportedVector2 and ENT:GetTeleportedVector of the event horizon), so the call is an error and the rest of the function never runs.
		throw new LuaError( "attempt to call method 'GetTeleportedVector' (a nil value)" );

		/* var teleportedPos, teleportedForward = StarGate:GetTeleportedVector(eventHorizon, remoteEH, hitPos, self.forward)

		var Start = {}
		Start.Entity = remoteEH
		Start.offset = teleportedPos - remoteEH:GetPos()
		Start.forwardOffset = teleportedForward:Angle() - remoteEH:GetForward():Angle()

		if(IsValid2(self.RemoteGateBeam) == false ||
		 self.RemoteGateBeam.Start.Entity ~= remoteEH) then
		 self.RemoteGateBeam = ents.Create("energy_beam")

		self.RemoteGateBeam:Setup(self,
								  Start,
								  self.Damage,
								  self.speed,
								  self.colour)
		else
		self.RemoteGateBeam.Start = Start
		end

		self:DebugMsg("has entered event horizon") */
	}

	public bool Shrink()
	{
		if ( IsValid2( Laser ) == false )
		{
			return false;
		}

		var beamLength = GetLength();
		var speedPerCycle = speed * Ftime;

		if ( beamLength <= 0 )
		{
			RemoveLaser();
			return false;
		}
		else if ( speedPerCycle > beamLength )
		{
			speedPerCycle = beamLength;
		}

		var forward = vector.GetNormalized();
		var newStartPos = Laser!.GetPos() + ( forward * speedPerCycle );

		Laser.SetParent( null );
		Laser.SetPos( newStartPos );
		SetNetworkedVector( "start", newStartPos );

		var newLength = GetLength();

		DebugMsg( "shrinking beam length from ", beamLength, " to ", newLength );

		if ( newLength <= 0 )
		{
			RemoveLaser();
		}

		return true;
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo DmgInfo )
	{
		DmgInfo.SetDamage( 0 );
	}

	public override void OnRemove()
	{
		RemoveLaser();
	}

	// if CLIENT: language.Add("energy_beam", energy_beam_kill)

	public Entity? GetStartEntity() => GetNetworkedEntity( "startEnt" );

	public Vec3 GetStartPos() => GetNWVector( "start", GetPos() );

	public Vec3 GetEndPos() => GetNWVector( "end", GetStartPos() );

	public static void Load( GmodWorld w )
	{
		w.Enter();
		w.Register( "energy_beam", () => new EnergyBeam() );
	}
}
