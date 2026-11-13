using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Rings;

/// <summary>
/// lua/entities/energy_laser.lua (Energy Laser, Copyright (C) 2011 Madman07). ENT.Type = "anim", ENT.Base = "base_anim",
/// ENT.RenderGroup = RENDERGROUP_BOTH, ENT.DoNotDuplicate = true. Server part; the client part is language.Add + an empty Draw (the beam is the
/// effect "ONeillBeam" / "GateWeapon_Out", raised through util.Effect).
/// </summary>
public sealed class EnergyLaser : Entity
{
	public bool DoNotDuplicate = true;

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end

	public bool CAP_NotSave = true;

	/// <summary>ENT.Sounds: one table of the class, shared by every laser (so the loop sound of the newest laser replaces the one of the older).</summary>
	sealed class SoundsTable
	{
		public readonly string Loop = Sound( "weapons/asuran_beam.wav" );
		public CSoundPatch? LoopSound;
	}

	SoundsTable Sounds
	{
		get
		{
			var g = World.Wire.Globals;
			if ( !g.TryGetValue( "energy_laser.Sounds", out var s ) ) g["energy_laser.Sounds"] = s = new SoundsTable();
			return (SoundsTable)s;
		}
	}

	// ---- self.* members ----
	/// <summary>self.Owner: a field of the table (set before Spawn by the ring base), not the SetOwner of the entity.</summary>
	public Entity? OwnerField;
	public Entity? EndEntity;
	public Entity? StartEntity;
	public Vec3 EndPos;
	public double FireFrequency;
	public Entity? Parent;
	public bool GoUp;
	public TraceRes? StargateTrace;

	public override void Initialize()
	{
		SetCollisionGroup( COLLISION_GROUP_PROJECTILE );
		DrawShadow( false );

		EndEntity = SpawnTarget();
		StartEntity = SpawnBeam();
		EndPos = new Vec3( 1, 1, 1 );

		FireFrequency = 575;
	}

	public Entity SpawnTarget()
	{
		var ent = ents.Create( "info_target" );
		ent.SetName( "LaserEndPos" + EntIndex() );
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
		beam.SetKeyValue( "width", "5000" );
		beam.SetKeyValue( "damage", 10000 );
		beam.SetKeyValue( "dissolvetype", "0" );
		beam.Spawn();
		beam.SetParent( this );
		beam.SetTrigger( true );
		return beam;
	}

	public void Setup( Entity startent, string effect, bool? up = null )
	{
		Parent = startent;
		SetPos( startent.GetPos() + startent.GetForward() * 10 );
		SetAngles( startent.GetAngles() );
		SetParent( startent );
		GoUp = up ?? false;

		Sounds.LoopSound = CreateSound( this, Sounds.Loop );
		if ( Sounds.LoopSound != null ) Sounds.LoopSound.Play();

		if ( effect == "GateWep" )
		{
			var fx = new EffectData();
			fx.Origin = startent.GetPos();
			fx.Entity = this;
			util.Effect( "GateWeapon_Out", fx, true, true );
		}
		else if ( effect == "ONeill" )
		{
			var fx = new EffectData();
			fx.Origin = startent.GetPos();
			fx.Entity = this;
			util.Effect( "ONeillBeam", fx, true, true );
		}
	}

	public override void OnRemove()
	{
		if ( Sounds.LoopSound != null )
		{
			Sounds.LoopSound.Stop();
			Sounds.LoopSound = null;
		}
		if ( IsValid( EndEntity ) ) EndEntity!.Remove();
		if ( IsValid( StartEntity ) ) StartEntity!.Remove();
	}

	// function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS end: the engine layer shows the beam to everybody

	public override bool Think()
	{
		// Lua errors on the nil Parent after the Remove and the Think ends there
		if ( !IsValid( Parent ) ) { Remove(); return false; }

		var endpos = new Vec3( 0, 0, 0 );
		var startpos = Parent!.GetPos();
		if ( GoUp )
		{
			startpos = Parent.GetPos() + Parent.GetUp() * 20;
			endpos = Parent.GetPos() + Parent.GetUp() * Math.Pow( 10, 14 );
		}
		else
		{
			startpos = Parent.GetPos() + Parent.GetForward() * 10;
			endpos = Parent.GetPos() + Parent.GetForward() * Math.Pow( 10, 14 );
		}
		// the original hands the end point where the Trace library expects a direction (Trace:New(start, dir, ignore)); kept as it is
		StargateTrace = StarGate.Trace.New( startpos, endpos, new Entity?[] { this, OwnerField, Parent } );

		var gate = Parent.GetParent();
		if ( IsValid( gate ) )
		{
			if ( StarGate.IsIrisClosed( gate! ) )
			{
				StargateTrace.Entity = null; // NULL
				StargateTrace.HitPos = gate!.GetPos();
			}
		}

		UpdateEndPos();
		UpdateLaser();

		NextThink( CurTime() + 0.1 );
		return true;
	}

	public void UpdateEndPos()
	{
		if ( StargateTrace!.Hit )
		{
			var ent = StargateTrace.Entity;

			if ( IsValid( ent ) && ( ent!.GetClass() == "shield" || ent.GetClass() == "shield_core_buble" ) )
			{
				ent.Hit( this, StargateTrace.HitPos, 3, StargateTrace.HitNormal, FireFrequency );
			}

			EndPos = StargateTrace.HitPos;
			util.BlastDamage( this, this, EndPos, 250, 50 );
		}
	}

	public void UpdateLaser()
	{
		EndEntity!.SetPos( EndPos );
		StartEntity!.SetKeyValue( "LaserTarget", EndEntity.GetName() );
		StartEntity.Fire( "TurnOn", 1 );
	}

	// if CLIENT: language.Add("energy_laser", energy_laser_kill); function ENT:Draw() end
}
