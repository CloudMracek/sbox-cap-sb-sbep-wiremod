using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

/// <summary>
/// lua/entities/tokra_shield/init.lua (Tokra Shield, Copyright (C) 2011 Madman07). The ENT table of the shield between two
/// Tokra shield generators. shared.lua is TokraShieldShared.cs, box.lua TokraShieldBox.cs, bullets.lua TokraShieldBullets.cs.
/// </summary>
public partial class TokraShield : Entity, ITokraShield, IShieldCoreShape, IHitReturns
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end
	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua") include("shared.lua")  -- shared.lua is TokraShieldShared.cs
	// AddCSLuaFile("box.lua"); include("box.lua")
	// AddCSLuaFile("bullets.lua"); include("bullets.lua");

	public TokraShield()
	{
		AutomaticFrameAdvance = TokraShieldShared.AutomaticFrameAdvance;
	}

	/// <summary>scripted_ents.Register("tokra_shield") plus what the file does at load time: StarGate.Trace:Add and the bullets hook.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "tokra_shield", () => new TokraShield() );

		StarGate.Trace.Add( "tokra_shield",
			( e, values, trace, in_box ) =>
			{
				return true;
			}
		);

		TokraShieldBullets.Register();
	}

	public new const bool CAP_NotSave = true;

	public Vec3 Initpos;
	public Ang Initang;
	public Dictionary<Entity, bool> HitDelay = new();
	public bool Enabled;
	public List<Vec3> RayModel { get; set; } = new();
	public Entity? Gen1, Gen2;

	/// <summary>self.Entity (the same entity as self).</summary>
	public Entity SelfEntity => this;

	// IShieldCoreShape. GAP of the Lua: tokra_shield sets none of ShShap, Size, Depleted and GetTraceSize (nil), and tracelines.lua only reads RayModel for it
	// (which init.lua / cl_init.lua never fill). The explicit members answer with the nil values.
	int IShieldCoreShape.ShShap => 0;
	Vec3 IShieldCoreShape.GetTraceSize() => Vec3.Zero;
	Vec3 IShieldCoreShape.CoreSize => Vec3.Zero;
	bool IShieldCoreShape.CoreDepleted => false;
	bool IShieldCoreShape.HasEnabled => Enabled;

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SelfEntity.SetModel( "models/Madman07/shields/box.mdl" );
		SelfEntity.PhysicsInit( GmodConst.SOLID_VPHYSICS );
		SelfEntity.SetMoveType( GmodConst.MOVETYPE_VPHYSICS );
		SelfEntity.SetSolid( GmodConst.SOLID_VPHYSICS );
		SelfEntity.SetColor( Color( 0, 0, 0, 0 ) );
		SelfEntity.SetRenderMode( GmodConstShieldCore.RENDERMODE_TRANSALPHA );
		SelfEntity.SetCustomCollisionCheck( true );

		Initpos = GetPos();
		Initang = GetAngles();
		HitDelay = new();

		Enabled = false;
		RayModel = new();
		SetNetworkedBool( "DoClientSide", false );
	}

	// -----------------------------------COLLISION SCALE----------------------------------

	public void CreateCollision( Entity Gen1, Entity Gen2 )
	{
		if ( !GmodLib.IsValid( Gen1 ) ) return;
		if ( !GmodLib.IsValid( Gen2 ) ) return;

		var convex = new List<MeshVertex>();
		var length = Gen1.GetPos().Distance( Gen2.GetPos() );
		SelfEntity.SetNWInt( "Len", (int)length );

		foreach ( var vertex in TokraShieldBox.TokraBoxModel )
		{
			var vec = Vector( vertex.X * length, vertex.Y, vertex.Z );
			convex.Add( Vertex( vec, 1, 1, Vector( 0, 0, 1 ) ) );
		}
		if ( convex.Count == 0 ) return; //safefail

		SelfEntity.PhysicsFromMesh( convex );
		var phys = SelfEntity.GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableCollisions( true );
			phys.EnableMotion( false );
		}

		SetNWBool( "DoClientSide", true );
	}

	public override bool Think()
	{
		if ( !GmodLib.IsValid( Gen1 ) || !GmodLib.IsValid( Gen2 ) ) { Remove(); return false; }
		SetPos( Initpos );
		SetAngles( Initang );

		SelfEntity.NextThink( CurTime() + 0.1 );
		return true;
	}

	// -----------------------------------COLLISION----------------------------------

	public void Immunity( Entity Gen1, Entity Gen2 )
	{
		this.Gen1 = Gen1;
		this.Gen2 = Gen2;
	}

	public override void PhysicsCollide( CollisionData data, PhysObj physobj )
	{
		var e = data.HitEntity;
		if ( HitDelay.TryGetValue( e, out var delayed ) && delayed ) return; // give it some time to fly away

		var _class = e.GetClass();
		if ( _class == "worldspawn" || Gen1 == e || Gen2 == e ) return;

		var velo = data.TheirOldVelocity;
		var normal = data.HitNormal;
		var pos = data.HitPos;

		var phys = e.GetPhysicsObject();
		double strength = 1;
		if ( phys != null && phys.IsValid() )
		{
			strength = math.ceil( phys.GetMass() * velo.Length / 10000 );
		}

		HitDelay[e] = true;
		Reflect( e, velo, normal, pos );

		timer.Create( "Delay" + e.EntIndex(), 0.1, 1, () => { if ( GmodLib.IsValid( this ) ) HitDelay[e] = false; } );

		DrawBubbleEffect( pos, normal, strength, false, true );
	}

	// -----------------------------------REFLECT----------------------------------

	public void Reflect( Entity e, Vec3 velo, Vec3 normal, Vec3 pos )
	{
		var IS_NPC = e.IsNPC();
		if ( !IS_NPC && velo == Vector( 0, 0, 0 ) ) return; // Not moving = no collision!
		var _class = e.GetClass();
		var phys = e.GetPhysicsObject();

		//Props
		// (GAP: GetPhysicsObject is nil for an entity without engine body here; GMod gives a valid one, so nil counts as "not valid")
		if ( phys != null && phys.IsValid() && !(IS_NPC || e.IsPlayer()) )
		{
			//Anyone holds this object (Makes theses MingeBags unavailable to move props with physgun into the shield with the intention to exploit it)
			if ( e.IsPlayerHolding() )
			{
				var id = e.EntIndex();
				phys.EnableMotion( false );
				timer.Create( "Ungrab" + id, 0.2, 0,
					() =>
					{
						if ( e != null && phys != null && e.IsValid() && phys.IsValid() )
						{
							if ( e.IsPlayerHolding() ) return;
							phys.EnableMotion( true );
							phys.Wake();
						}
						timer.Destroy( "Ungrab" + id );
					}
				);
				return;
			}
			//Removes all old velocity from it before
			phys.EnableMotion( false );
			phys.EnableMotion( true );
			phys.Wake();
			//Now apply force!
			phys.ApplyForceOffset( normal * phys.GetMass() * 1000, pos - 20 * normal );
		}
		else
		{
			var old_vel = e.GetVelocity().Length;
			e.SetLocalVelocity( -1 * normal * old_vel * 1.5 );
			e.SetVelocity( -1 * normal * old_vel * 1.5 );
		}
	}

	// -----------------------------------EFFECT----------------------------------

	public void DrawBubbleEffect( Vec3 pos, Vec3 normal, double strength, bool turn_off, bool hit )
	{
		if ( hit )
		{
			var fx = new EffectData();
			fx.SetOrigin( pos );
			fx.SetEntity( this );
			fx.SetNormal( normal );
			fx.SetScale( strength );
			util.Effect( "shield_core_hit", fx, true, true );
		}
	}

	public override void Hit( Entity? e, Vec3 pos, double dmg, Vec3 normal, double fireFrequency )
	{
		DrawBubbleEffect( pos, normal, dmg, false, true );
		// return true;  -- HitReturning
	}

	/// <summary>The "return true" of ENT:Hit, which CalcDmgProtect of shield_core_buble reads.</summary>
	public object? HitReturning( Entity? e, Vec3 pos, double dmg, Vec3 normal )
	{
		Hit( e, pos, dmg, normal, 0 );
		return true;
	}
}
