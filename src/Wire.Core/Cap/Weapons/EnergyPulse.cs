using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/entities/energy_pulse.lua (Staff Weapon for GarrysMod10, Copyright (C) 2007 aVoN, rewritten by Madman07, 2011): the staff bolt, server part.
/// ENT.Type = "anim", ENT.Base = "base_anim". The client part (Draw, Think, the flyby sounds) is <see cref="EnergyPulseCl"/>.
/// GAP: the physics sphere of the bolt is the kinematic body of <see cref="Entity.SimulateBody"/> (see ShimSwep.cs).
/// </summary>
public sealed class EnergyPulse : Entity
{
	// ENT.DoNotDuplicate = true
	public bool DoNotDuplicate = true;

	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end
	// AddCSLuaFile();

	// ENT.CAP_NotSave = true; ENT.Untouchable = true; ENT.IgnoreTouch = true; ENT.NoAutoClose = true (Will not cause an autoclose event on the stargates!)
	// ENT.CDSIgnore = true (CDS Immunity); function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true (GCombat invulnarability!)
	public EnergyPulse()
	{
		this["CAP_NotSave"] = true;
		this["Untouchable"] = true;
		this["IgnoreTouch"] = true;
		this["NoAutoClose"] = true;
		this["CDSIgnore"] = true;
		this["hasdamagecase"] = true;
	}

	// ---- self.* members ----
	public double Radius, Damage, MaxPasses, Passes, Created, FireFrequency, Size, Speed, Random;
	public Dictionary<Entity, bool> Passed = new(); // Necessary, so you can shoot out of Catdaemons shield
	public Vec3 Direction;
	public List<Entity> Ignore = new();
	public PhysObj? Phys;
	public bool CoreNotCollide;
	public Entity? CoreEntity;
	/// <summary>self.Explosion / self.Stunner / self.ExplosiveDamage: set by the weapon that shoots the bolt (staff_stationary, the stunner).</summary>
	public bool Explosion, Stunner;
	public double? ExplosiveDamage;
	bool destroyed;

	//################# SENT CODE ###############

	//################### Init @aVoN, Madman07
	public override void Initialize()
	{
		// this cause crash when shoot in water, when i set just same values for all shoots no crashes and everything work fine
		//self.Entity:PhysicsInitSphere(self.Size/10,"metal");
		//self.Entity:SetCollisionBounds(-1*Vector(1,1,1)*self.Size/10,Vector(1,1,1)*self.Size/10);
		PhysicsInitSphere( 10 /*,"metal"*/ );
		SetCollisionBounds( new Vec3( 1, 1, 1 ) * -5, new Vec3( 1, 1, 1 ) * 5 );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		DrawShadow( false );
		// Config
		Radius = 20 + 30 * Size; //StarGate.CFG:Get("staff","radius",50);
		Damage = 30 + 40 * Size; //StarGate.CFG:Get("staff","damage",150);
		MaxPasses = 5; //StarGate.CFG:Get("staff","maxpasses",5);
		Passes = 1;
		Passed = new(); // Necessary, so you can shoot out of Catdaemons shield
		var color = GetColor();
		var r = color.R; var g = color.G; var b = color.B;
		if ( r == 255 && g == 255 && b == 255 )
			SetColor( GmodLib.Color( math.random( 230, 255 ), 200, 120, 255 ) );
		SetRenderMode( RENDERMODE_TRANSALPHA );

		//PhysObject
		PhysWake();
		Phys = GetPhysicsObject();
		var vel = Direction * Speed + VectorRand() * Random;
		if ( Phys != null && Phys.IsValid() )
		{
			Phys.SetMass( Size * 10 );
			Phys.EnableGravity( false );
			Phys.SetVelocity( vel ); // end
		}
		SetLocalVelocity( vel );
		Created = CurTime();

		CoreNotCollide = tobool( Owner!["CoreNotCollide"] );
		CoreEntity = Owner["CoreEntity"] as Entity;

		FireFrequency = 325;
	}

	//################# Prevent PVS bug/drop of all networkes vars (Let's hope, it works) @aVoN
	public int UpdateTransmitState() => TRANSMIT_ALWAYS;

	//################# Think for physic @Mad
	public override void PhysicsUpdate( PhysObj phys )
	{
		if ( destroyed ) return;
		var vel = phys.GetVelocity();
		if ( Math.Abs( vel.X ) < 500 && Math.Abs( vel.Y ) < 500 && Math.Abs( vel.Z ) < 500 ) // faster than length?
			Destroy();
	}

	public override void CAPOnShieldTouch( Entity shield )
	{
		Blast( "energy_impact", GetPos(), shield, new Vec3( 1, 1, 1 ), false, Damage, Radius );
		if ( Explosion ) Blast( "energy_explosion", GetPos(), this, new Vec3( 1, 1, 1 ), false, Damage, Radius );
		Destroy();
	}

	public override bool Think()
	{
		if ( destroyed ) return false;
		var phys = GetPhysicsObject();
		if ( Entity.IsValid( phys ) ) phys!.Wake();
		return false;
	}

	public void Explode()
	{
		Blast( "energy_explosion", GetPos(), this, new Vec3( 1, 1, 1 ), false, Damage, Radius );
		Destroy();
	}

	//################### Make the shot blast @aVoN, Madman07
	public override void PhysicsCollide( CollisionData data, PhysObj physobj )
	{
		if ( destroyed ) return;
		var e = data.HitEntity;

		if ( e != null )
		{
			if ( tobool( e["IgnoreTouch"] ) ) return; // Gloabal for anyone, who want's to make his scripts "staff-passable"
			if ( Passed.TryGetValue( e, out var pe ) && pe ) return; // We already passed this entity. Don't touch it again
			if ( CoreNotCollide && CoreEntity == e ) return; // avoid owner shields

			var pos = data.HitPos;
			var world = e.IsWorld();
			var owner = GetOwner();
			if ( owner == null ) owner = this;
			var hitnormal = data.HitNormal;
			var cls = e.GetClass();

			if ( world ) hitnormal = -1 * hitnormal;

			if ( owner == e ) return;
			foreach ( var v in Ignore )
			{
				if ( v == e ) return;
			}

			// Shield Thing
			if ( !world && !Passed.ContainsKey( e ) )
			{
				if ( !Entity.IsValid( e.GetPhysicsObject() ) ) { Passed[e] = true; return; } // Invalid physics object?
				if ( cls == "ivisgen_collision" ) { Passed[e] = true; return; } // Catdaemon's cloaking device
				var nocollide = e is IShieldEntity se ? se.nocollide : null;
				if ( nocollide != null ) // Catdaemon's and avon shield?
				{
					if ( nocollide.TryGetValue( owner, out var nc ) && nc )
					{
						nocollide[e] = true;
						Passed[e] = true;
						return;
					}
					Passed[e] = false;
				}
			}

			// ######################## The blast
			var dir = Direction * 10;
			var hitsmoke = true;
			if ( hitnormal.Length == 0 ) hitsmoke = false;

			var trace = util.TraceLine( new Trace { start = pos - dir, endpos = pos + dir, filter = new List<Entity> { this, owner } } );
			if ( trace != null )
			{
				if ( trace.HitSky ) { Destroy(); return; }
				if ( trace.MatType == MAT_FLESH || trace.MatType == MAT_METAL || trace.MatType == MAT_GLASS ) hitsmoke = false;
			}

			hitsmoke = false;

			if ( Stunner )
			{
				Phys = GetPhysicsObject();
				if ( Phys != null && Phys.IsValid() )
					Phys.SetMass( 1 );
				PhysicsInitSphere( 1 /*,"metal"*/ );
				SetCollisionBounds( -1 * new Vec3( 1, 1, 1 ), new Vec3( 1, 1, 1 ) );
				if ( e.IsPlayer() )
				{
					e.Freeze( true );
					var phys = e.GetPhysicsObject();
					if ( phys != null && phys.IsValid() )
						phys.EnableMotion( false ); // Freezes the object in place.
				}
				if ( e.IsNPC() )
				{
					e.StopMoving();
					var phys = e.GetPhysicsObject();
					if ( phys != null && phys.IsValid() )
						phys.EnableMotion( false ); // Freezes the object in place.
				}
				Blast( "energy_impact", pos, e, hitnormal, hitsmoke, 0, 0, data.OurOldVelocity );
			}
			else
			{
				Blast( "energy_impact", pos, e, hitnormal, hitsmoke, Damage, Radius, data.OurOldVelocity );
			}
			if ( Explosion ) Blast( "energy_explosion", pos, this, new Vec3( 1, 1, 1 ), false, Damage, Radius );

			Destroy();

		}
	}

	// ########################  TELEPORT
	public static object? FixAngles( Entity self_, Vec3 pos, Ang ang, Vec3 vel, Vec3 old_pos, Ang old_ang, Vec3 old_vel, Ang ang_delta )
	{
		var self = (EnergyPulse)self_;
		self.PhysWake();
		self.Direction = SourceMath.Normalized( vel );
		var vel2 = self.Direction * self.Speed + VectorRand() * self.Random;
		if ( self.Phys != null && self.Phys.IsValid() )
			self.Phys.SetVelocity( vel2 );
		self.SetLocalVelocity( vel2 );
		return null;
	}

	// ######################## Damage system
	public void Blast( string effect, Vec3 pos, Entity ent, Vec3 norm, bool smoke, double dmg, double rad, Vec3? old_vel = null )
	{
		var fx = new EffectData();
		fx.SetOrigin( pos );
		fx.SetNormal( norm );
		fx.SetEntity( ent );
		if ( !smoke )
			fx.SetScale( -1 );
		else
			fx.SetScale( 1 );
		fx.SetMagnitude( Size );
		var c = GetColor();
		fx.SetAngles( new Ang( c.R, c.G, c.B ) );
		util.Effect( effect, fx, true, true );
		var i = 1 / Math.Sqrt( Passes ); // Intensity
		if ( ExplosiveDamage != null )
			dmg = math.Clamp( ExplosiveDamage.Value * i, 0, dmg ); // Necessary, or the powerfull shot won't go throug breakable stuff such good anymore

		var (attacker, owner) = StarGate.GetAttackerAndOwner( this );
		StarGate.BlastDamage( attacker, owner, pos, rad, dmg * i );
		util.ScreenShake( pos, 2, 2.5, 1, 700 );

		if ( ent.GetClass() == "shield" ) // aVoN shield!
			( (Wire.Cap.Shield.Shield)ent ).HitShield( ent, pos, GetPhysicsObject(), GetClass(), norm, FireFrequency );

		//local dmg;
		//dmg:SetInflictor(attacker)
		//dmg:SetAttacker(owner)
		//dmg:SetDamageType(DMG_BLAST)
		//rad = rad
		//pos = pos - old_vel

		// for _,v in pairs(ents.FindInSphere(pos,rad)) do ... (commented out in the Lua)
	}

	//################### Setup @Mad
	public void PrepareBullet( Vec3 dir, double rand, double spd, double size, List<Entity>? ignore = null )
	{
		Direction = dir;
		Random = rand;
		Speed = spd;
		Size = size;
		SetNetworkedInt( "Size", (int)size );
		Ignore = ignore ?? new List<Entity>();
	}

	//################### Destroys this entity without fearing to crash! @aVoN
	public void Destroy()
	{
		// May fix crash @ AlexALX
		SetCollisionGroup( COLLISION_GROUP_NONE );
		SetMoveType( MOVETYPE_NONE );
		SetSolid( SOLID_NONE );
		//
		destroyed = true; // self.PhysicsCollide = function() end; (Dummy) and Touch, StartTouch, EndTouch, Think, PhysicsUpdate the same
		SetTrigger( false );
		var e = this;
		timer.Simple( 0,
			() =>
			{
				if ( IsValid( e ) ) e.Remove();
			}
		);
	}

	public override void StartTouch( Entity ent ) { if ( destroyed ) return; base.StartTouch( ent ); }

	//################### Earthquake! @aVoN
	public static void Load( GmodWorld w )
	{
		w.Enter();
		StarGate.Teleport.Add( "energy_pulse", FixAngles );
		concommand.Add( "_StarGate.StaffBlast.ScreenShake",
			( p, _, arg ) =>
			{
				if ( IsValid( p ) )
					util.ScreenShake( new Vec3( tonumber( arg[0] ) ?? 0, tonumber( arg[1] ) ?? 0, tonumber( arg[2] ) ?? 0 ), 2, 2.5, 1, 700 );
			}
		);
		w.Register( "energy_pulse", () => new EnergyPulse() );
	}
}
