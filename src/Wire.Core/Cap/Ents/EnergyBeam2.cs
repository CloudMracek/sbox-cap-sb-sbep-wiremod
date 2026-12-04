using System;
using System.Collections.Generic;
using Wire.Cap.Horizon;
using Wire.Cap.Iris;
using Wire.Cap.Shield;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/energy_beam2.lua (Energy Beam, Copyright (C) 2011 Madman07): the SERVER block (the client has only the language entry and an empty Draw).</summary>
public class EnergyBeam2 : Entity
{
	public override string? Type => "anim";
	public string Base = "base_entity";
	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled
	public bool DoNotDuplicate = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)

	// AddCSLuaFile()

	public bool CAP_NotSave = true;

	public Entity? EndEntity, StartEntity;
	public Vec3 StartPos, Dir, EndPos;
	public bool UpdateStart, UpdateEnd, BlastCreated;
	public double Length, FireFrequency;
	public double Speed, Time;
	public string? Effect;
	public TraceRes? StargateTrace, LastStargateTrace;
	public bool WillGoTroughtGates, AlreadyHitEH;

	public override void Initialize()
	{
		SetCollisionGroup( COLLISION_GROUP_PROJECTILE );
		DrawShadow( false );

		EndEntity = SpawnTarget();
		StartEntity = SpawnBeam();
		StartPos = new Vec3( 1, 1, 1 );
		Dir = new Vec3( 1, 1, 1 );
		EndPos = new Vec3( 1, 1, 1 );

		UpdateStart = false;
		UpdateEnd = false;
		BlastCreated = false;

		Length = 0;

		FireFrequency = 850;
	}

	public Entity SpawnTarget()
	{
		var ent = ents.Create( "info_target" );
		ent.SetName( "BeamEndPos" + EntIndex() );
		ent.Spawn();
		ent.Activate();
		ent.SetPos( new Vec3( 0, 0, 0 ) );
		return ent;
	}

	public Entity SpawnBeam()
	{
		var beam = ents.Create( "env_laser" );
		beam.SetPos( new Vec3( 0, 0, 0 ) );
		beam.SetAngles( GetAngles() );
		beam.SetOwner( GetOwner() );
		beam.SetVar( "Owner", GetVar( "Owner", null ) );
		beam.SetKeyValue( "width", "50" );
		beam.SetKeyValue( "damage", 10000 );
		beam.SetKeyValue( "dissolvetype", "0" );
		beam.Spawn();
		beam.SetTrigger( true );
		beam.SetParent( this );
		return beam;
	}

	public void Setup( Vec3 start, Vec3 dir, double speed, double time, string? effect )
	{
		SetNetworkedInt( "StartTime", (int)time );
		Dir = dir;
		StartPos = start;
		EndPos = start;
		Speed = speed;
		Effect = effect;
		Time = CurTime();
		UpdateEnd = true;

		var fx = new EffectData();
		fx.SetEntity( this );
		fx.SetNormal( Dir );
		fx.SetStart( StartPos );
		fx.SetRadius( Speed );
		if ( effect != null )
		{
			if ( effect == "Ori" || effect == "AG3" )
			{
				fx.SetMagnitude( 1 );
			}
			else if ( effect == "Asgard" )
			{
				fx.SetMagnitude( 2 );
			}
		}
		util.Effect( "energy_beam", fx, true, true );

		timer.Create( EntIndex() + "Start", time, 1, () => { UpdateStart = true; } );
		timer.Create( EntIndex() + "Remove", 20, 1, () =>
		{
			if ( IsValid( this ) ) { Remove(); }
		} );
	}

	public override void OnRemove()
	{
		if ( IsValid( EndEntity ) ) { EndEntity!.Remove(); }
		if ( IsValid( StartEntity ) ) { StartEntity!.Remove(); }
	}

	public override bool Think()
	{
		StargateTrace = LastStargateTrace ?? StarGate.Trace.New( EndPos, Dir * Speed, new List<Entity?> { this, Owner, EndEntity, StartEntity } );

		if ( UpdateStart == true ) { UpdateStartPos(); }
		if ( UpdateEnd == true ) { UpdateEndPos(); }
		UpdateLaser();

		NextThink( CurTime() + 0.1 );
		return true;
	}

	public void UpdateEndPos()
	{
		if ( !StargateTrace!.HitSky )
		{
			if ( StargateTrace.Hit )
			{
				var dist = StargateTrace.HitPos.Distance( EndPos );
				if ( dist < Speed )
				{
					var ent = StargateTrace.Entity;

					if ( IsValid( ent ) )
					{
						var @class = ent!.GetClass();
						if ( @class == "shield" || @class == "shield_core_buble" || @class == "ship_shield" && ( !IsValid( ( (ShipShield)ent ).Parent ) || !( ( (ShipShield)ent ).Parent!.Depleted ?? false ) ) )
						{
							ent.Hit( this, StargateTrace.HitPos, 3, StargateTrace.HitNormal, FireFrequency );
							DoUsualHit();
							SetNWVector( "EndPos", StargateTrace.HitPos );
							LastStargateTrace = StargateTrace;
						}
						else if ( @class == "event_horizon" )
						{
							var remoteEH = ( (EventHorizonEntity)ent ).Target;
							if ( IsValid( remoteEH ) )
							{
								OnHitEventHorizon( ent, StargateTrace.HitPos );
								WillGoTroughtGates = true;
								SetNWVector( "EndPos", StargateTrace.HitPos );
								LastStargateTrace = StargateTrace;
							}
						}
						// else if (CombatDamageSystem) then cds_disintigratepos(...) / elseif (gcombat) then gcombat.nrghit(...)   (neither exists here: nil globals)
						else
						{
							ent.TakeDamage( 10, GetOwner(), this );
							DoUsualHit();
						}
					}
					else
					{
						DoUsualHit();
					}

					EndPos = StargateTrace.HitPos;
					Length = Length + dist;

					if ( !WillGoTroughtGates )
					{
						util.BlastDamage( this, this, EndPos, 250, 50 );
					}
				}
				else
				{
					EndPos = EndPos + Dir * Speed;
					Length = Length + Speed;
				}
			}
			else
			{
				EndPos = EndPos + Dir * Speed;
				Length = Length + Speed;
			}
		}
	}

	public void DoUsualHit()
	{
		if ( WillGoTroughtGates ) return;
		var smoke = true;
		// if (self.StargateTrace.HitNormal == 0) then smoke = false; end;   (a vector is never equal to a number: never true)
		if ( StargateTrace!.MatType == MAT_FLESH || StargateTrace.MatType == MAT_METAL || StargateTrace.MatType == MAT_GLASS ) { smoke = false; }
		if ( StargateTrace.HitSky ) { smoke = false; }

		if ( Effect == "AG3" )
		{
			if ( !BlastCreated )
			{
				var ent = ents.Create( "sat_blast_wave" );
				ent.SetPos( StargateTrace.HitPos + new Vec3( 0, 0, 300 ) );
				ent.Spawn();
				ent.Activate();
				ent.SetOwner( this );
				BlastCreated = true;
			}
		}
		else if ( Effect == "Ori" )
		{
			var fx = new EffectData();
			fx.SetOrigin( StargateTrace.HitPos );
			fx.SetNormal( StargateTrace.HitNormal );
			fx.SetEntity( this );
			if ( !smoke )
			{
				fx.SetScale( -1 );
			}
			else
			{
				fx.SetScale( 1 );
			}
			fx.SetMagnitude( 30 );
			fx.SetAngles( new Ang( 240, 200, 120 ) );
			util.Effect( "energy_impact", fx, true, true );
		}
		else
		{
			var fx = new EffectData();
			fx.SetOrigin( StargateTrace.HitPos );
			fx.SetNormal( StargateTrace.HitNormal );
			fx.SetEntity( this );
			if ( !smoke )
			{
				fx.SetScale( -1 );
			}
			else
			{
				fx.SetScale( 1 );
			}
			fx.SetMagnitude( 5 );
			fx.SetAngles( new Ang( 120, 175, 255 ) );
			util.Effect( "energy_impact", fx, true, true );
		}
	}

	public void OnHitEventHorizon( Entity eventHorizon, Vec3 hitPos )
	{
		if ( AlreadyHitEH ) return;
		var remoteEH = ( (EventHorizonEntity)eventHorizon ).Target;

		if ( eventHorizon.GetForward().Dot( ( hitPos - eventHorizon.GetPos() ).GetNormalized() ) < 0 ) { AlreadyHitEH = true; return; }

		if ( IsValid( remoteEH ) && IsValid( remoteEH!.GetParent() ) && ( (StargateBase)remoteEH.GetParent()! ).IsBlocked() )
		{
			AlreadyHitEH = true;
			var gate = (StargateBase)remoteEH.GetParent()!;
			if ( IsValid( gate.Iris ) ) { gate.Iris!.EmitSound( ( (StargateIris)gate.Iris ).Sounds.Hit!, 90, math.random( 98, 103 ) ); }
			return;
		}

		var (teleportedPos, teleportedForward) = StarGate.GetTeleportedVector2( eventHorizon, remoteEH!, hitPos, Dir );

		var ent = (EnergyBeam2)ents.Create( "energy_beam2" );
		ent.Owner = Owner;
		ent.SetPos( teleportedPos );
		ent.Spawn();
		ent.Activate();
		ent.SetOwner( GetOwner() );
		ent.Setup( teleportedPos, teleportedForward, Speed, 1.5, Effect );
		AlreadyHitEH = true;
	}

	public void UpdateStartPos()
	{
		StartPos = StartPos + Dir * Speed;
		Length = Length - Speed;
		if ( Length <= 1 ) { Remove(); }
	}

	public void UpdateLaser()
	{
		EndEntity!.SetPos( EndPos );
		SetPos( StartPos );
		StartEntity!.SetKeyValue( "LaserTarget", EndEntity.GetName() );
		StartEntity.Fire( "TurnOn", 1 );
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "energy_beam2", () => new EnergyBeam2() );
		w.Register( "energy_beam2#cl", () => new EnergyBeam2Cl() );
	}
}

/// <summary>lua/entities/energy_beam2.lua, the <c>if CLIENT then</c> block.</summary>
public class EnergyBeam2Cl : Entity
{
	public override string? Type => "anim";
	public string Base = "base_entity";
	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled
	public bool DoNotDuplicate = true;

	public EnergyBeam2Cl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			language.Add( "energy_beam2", SGLanguage.GetMessage( "energy_beam_kill" ) );
		}
	}

	public override void Draw()
	{
	}
}
