using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

/// <summary>
/// lua/entities/shield_core_buble/init.lua (Shield Core Buble, Copyright (C) 2011 Madman07). The ENT table of the bubble the
/// shield core makes. shared.lua is ShieldCoreBubleShared.cs, the modules are ShieldCoreBubleBullets.cs / ShieldCoreBubleCollision.cs /
/// the mesh tables ShieldCoreBubleSphere.cs, ShieldCoreBubleBox.cs, ShieldCoreBubleAtlantis.cs.
/// </summary>
public partial class ShieldCoreBuble : Entity, IShieldCoreShape, IHitReturns
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end
	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua") include("shared.lua")  -- shared.lua is ShieldCoreBubleShared.cs

	public new const bool CAP_NotSave = true;
	public new const bool NoDissolve = true;
	public const bool DoNotDuplicate = true;

	// AddCSLuaFile("modules/bullets.lua") ... include("modules/bullets.lua"); include("modules/collision.lua");
	// include("modules/sphere.lua") include("modules/box.lua") include("modules/atlantis.lua")  -- the Cap/Shield files of the same names

	public ShieldCoreBuble()
	{
		AutomaticFrameAdvance = ShieldCoreBubleShared.AutomaticFrameAdvance;
	}

	/// <summary>
	/// scripted_ents.Register("shield_core_buble") plus what the file does at load time: StarGate.Trace:Add, the CalcDmgProtect hook
	/// (init.lua), the bullets hook (modules/bullets.lua) and the ShouldCollide hook (modules/collision.lua).
	/// </summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "shield_core_buble", () => new ShieldCoreBuble() );

		StarGate.Trace.Add( "shield_core_buble", TraceCondition );

		hook.Add( "EntityTakeDamage", "CAP.GlobalDamageProtect", a =>
		{
			CalcDmgProtect( (Entity)a[0]!, a[1] as Entity, a[2] as Entity, Convert.ToDouble( a[3] ), (Wire.Gmod.DamageInfo)a[4]! );
			return null;
		} );

		ShieldCoreBubleBullets.Register();
		ShieldCoreBubleCollision.Register();
	}

	// ENT:GetTraceSize() ... the field lists below are the ENT fields init.lua sets in ENT:Initialize
	public bool Enabled;
	public List<Entity> nocollide = new();
	public List<int> nocollideID = new();
	public bool Depleted;
	public double Radius = 0.01;
	public Vec3 Size = Vector( 1, 1, 1 );
	public List<Vec3> RayModel { get; set; } = new();
	public bool IsShieldCore;
	public Dictionary<Entity, bool> HitDelay = new();
	public int ShShap;
	/// <summary>self.Parent: the shield core that made the bubble (shield_core/init.lua sets it).</summary>
	public ShieldCore? Parent;
	public Entity? LastEnt;
	public bool Pushing;

	/// <summary>self.Entity (the same entity as self).</summary>
	public Entity SelfEntity => this;

	// IShieldCoreShape (what lua/stargate reads by duck typing)
	int IShieldCoreShape.ShShap => ShShap;
	Vec3 IShieldCoreShape.CoreSize => Size;
	bool IShieldCoreShape.CoreDepleted => Depleted;
	bool IShieldCoreShape.HasEnabled => Enabled;

	/// <summary>The condition of StarGate.Trace:Add("shield_core_buble", ...) (init.lua).</summary>
	public static bool TraceCondition( Entity ent, object?[] values, TraceRes trace, bool in_box )
	{
		var e = (ShieldCoreBuble)ent;
		if ( !e.Depleted && e.Enabled )
		{
			Entity? own = e;
			// values[3]: the ignore argument of the trace, an entity or a table of entities
			var v3 = values[2];
			if ( v3 is IList list && v3 is not Entity )
			{
				var first = list.Count > 0 ? list[0] as Entity : null;
				own = StarGate.GetMultipleOwner( first! );
				if ( GmodLib.IsValid( first ) )
				{
					first!.SetNetworkedEntity( "SC_Owner", own ); // for clientside prediction
				}
			}
			else
			{
				var v = v3 as Entity;
				own = StarGate.GetMultipleOwner( v! );
				if ( GmodLib.IsValid( v ) )
				{
					v!.SetNWEntity( "SC_Owner", own );
				}
			}
			if ( !GmodLib.IsValid( own ) ) return true;

			if ( e.nocollide.Contains( own! ) || (e.Parent!.Immunity && e.Parent.Owner == own) )
			{
				return false;
			}
			else
			{
				return true;
			}
		}
		else
		{
			return false;
		}
	}

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SelfEntity.PhysicsInit( GmodConst.SOLID_VPHYSICS );
		SelfEntity.SetMoveType( GmodConst.MOVETYPE_VPHYSICS );
		SelfEntity.SetSolid( GmodConst.SOLID_VPHYSICS );
		SelfEntity.SetColor( Color( 0, 0, 0, 0 ) );
		SelfEntity.SetRenderMode( GmodConstShieldCore.RENDERMODE_TRANSALPHA );
		SelfEntity.SetCustomCollisionCheck( true );

		Enabled = false;
		nocollide = new();
		nocollideID = new();
		Depleted = false;

		Radius = 0.01;
		Size = Vector( 1, 1, 1 );
		RayModel = new();

		IsShieldCore = true;
		HitDelay = new();
	}

	// -----------------------------------COLLISION SCALE----------------------------------

	public void SetCollisionScale( string model, Vec3 size )
	{
		Vec3 vec;
		MeshVertex vect;
		var convex = new List<MeshVertex>();
		Vec3[]? ShieldModel = null;
		var mod = 1;

		if ( model == "models/Madman07/shields/sphere.mdl" ) ShieldModel = ShieldCoreBubleSphere.SphereModel;
		else if ( model == "models/Madman07/shields/box.mdl" ) { ShieldModel = ShieldCoreBubleBox.BoxModel; mod = 2; }
		else if ( model == "models/Madman07/shields/atlantis.mdl" ) { ShieldModel = ShieldCoreBubleAtlantis.AtlantisModel; mod = 3; }

		// pairs(nil) is a Lua error
		if ( ShieldModel == null ) throw new InvalidOperationException( "bad argument #1 to 'pairs' (table expected, got nil)" );

		foreach ( var vertex in ShieldModel )
		{
			vec = Vector( vertex.X * size.X, vertex.Y * size.Y, vertex.Z * size.Z ); // hm, somewhy it should be y,x,z not x,y,z @ now fixed?
			vect = Vertex( vec, 1, 1, Vector( 0, 0, 1 ) );
			convex.Add( vect );
			RayModel.Add( vec );
		}

		if ( convex.Count == 0 ) return; //safefail

		if ( size.X > size.Y )
		{
			if ( size.X > size.Z ) Radius = size.X;
			else Radius = size.Z;
		}
		else
		{
			if ( size.Y > size.Z ) Radius = size.Y;
			else Radius = size.Z;
		}
		Size = size * 256;

		SelfEntity.PhysicsFromMesh( convex );
		var phys = SelfEntity.GetPhysicsObject()!;
		phys.EnableCollisions( true );
		phys.EnableMotion( false );
		SetCollisionBounds( -1 * Radius * Vector( 1, 1, 1 ) * 256, Radius * Vector( 1, 1, 1 ) * 256 );

		SetNWBool( "DoPhysicClientside", true );
		SetNWInt( "PhysicModel", mod );
		SetNWVector( "PhysicScale", size );

		SetNWInt( "SGESize", (int)Radius );

		SetNWVector( "TraceSize", Size );

		SetNotSolid( true );
		ShShap = mod;
	}

	public Vec3 GetTraceSize()
	{
		return Size;
	}

	public void IsEntityInShield()
	{
		foreach ( var v in EntsGetAll() )
		{
			if ( StarGate.IsInsideShieldCore( v, SelfEntity ) )
			{
				nocollide.Add( v );
				nocollideID.Add( v.EntIndex() ); //tracelines
			}
		}
	}

	// -----------------------------------STATUS----------------------------------

	public void Status( bool status )
	{
		Enabled = status;
		if ( status )
		{
			DrawBubbleEffect( Vector( 1, 1, 1 ), Vector( 1, 1, 1 ), 1, false, false );
			SetNotSolid( false );
			SetNWBool( "Enabled", true ); // tracelines
			IsEntityInShield();
			SetNWString( "NoCollideID", string.Join( " ", nocollideID ) ); // tracelines
		}
		else
		{
			nocollide = null!;
			nocollide = new();
			DrawBubbleEffect( Vector( 1, 1, 1 ), Vector( 1, 1, 1 ), 1, true, false );
			SetNWBool( "Enabled", false );
			SetNotSolid( true );
		}
	}

	// -----------------------------------COLLISION----------------------------------

	public override void PhysicsCollide( CollisionData data, PhysObj physobj )
	{
		var e = data.HitEntity;
		if ( e == this || e == Parent ) return;
		if ( e.GetClass() == "worldspawn" ) return;
		if ( HitDelay.TryGetValue( e, out var delayed ) && delayed ) return; // give it some time to fly away
		if ( tobool( e["CoreNotCollide"] ) && e["CoreEntity"] == (object)this ) return; // bullets?

		var velo = data.TheirOldVelocity;
		var normal = data.HitNormal;
		var pos = data.HitPos;
		LastEnt = e;

		var phys = e.GetPhysicsObject();
		double strength = 5;
		if ( phys != null && phys.IsValid() )
		{
			strength = math.ceil( phys.GetMass() * velo.Length / 10000 );
		}

		HitDelay[e] = true;
		Reflect( e, velo, normal, pos );

		timer.Create( "Delay" + e.EntIndex(), 0.1, 0, () => { if ( GmodLib.IsValid( this ) ) HitDelay[e] = false; } );

		Parent!.Hit( strength, normal, pos );
		DrawBubbleEffect( pos, normal, strength, false, true );
	}

	// -----------------------------------REFLECT----------------------------------

	public void Reflect( Entity e, Vec3 velo, Vec3 normal, Vec3 pos )
	{
		var IS_NPC = e.IsNPC();
		if ( !IS_NPC && velo == Vector( 0, 0, 0 ) ) return; // Not moving = no collision!
		var _class = e.GetClass();
		var phys = e.GetPhysicsObject();

		// Props
		// (GAP: GetPhysicsObject is nil for an entity without engine body here; GMod gives a valid one, so nil counts as "not valid")
		if ( phys != null && phys.IsValid() && !(IS_NPC || e.IsPlayer()) )
		{
			// Anyone holds this object (Makes theses MingeBags unavailable to move props with physgun into the shield with the intention to exploit it)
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
			// Removes all old velocity from it before
			phys.EnableMotion( false );
			phys.EnableMotion( true );
			phys.Wake();
			// Now apply force!
			phys.ApplyForceOffset( normal * phys.GetMass() * 1000, pos - 20 * normal );
		}
		else
		{
			var old_vel = e.GetVelocity().Length;
			e.SetLocalVelocity( -1 * normal * 600 );
			e.SetVelocity( -1 * normal * 600 );
		}
	}

	// -----------------------------------EFFECT----------------------------------

	public void DrawBubbleEffect( Vec3 pos, Vec3 normal, double strength, bool turn_off, bool hit )
	{
		if ( GmodLib.IsValid( Parent ) )
		{
			if ( Parent!.Draw ) // if Atlantis type
			{
				if ( !hit )
				{
					var fx = new EffectData();
					fx.SetEntity( Parent );
					if ( turn_off )
					{
						fx.SetMagnitude( 0 );
					}
					else
					{
						fx.SetMagnitude( 1 );
					}
					util.Effect( "shield_core_flash_atl", fx, true, true );
				}
				else
				{
					var fx = new EffectData();
					fx.SetOrigin( pos );
					fx.SetEntity( this );
					fx.SetNormal( normal );
					fx.SetScale( strength );
					util.Effect( "shield_core_hit_atl", fx, true, true );
				}

			}
			else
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

				var fx2 = new EffectData();
				fx2.SetEntity( Parent );
				if ( turn_off )
				{
					fx2.SetMagnitude( 1 );
				}
				else if ( hit )
				{
					fx2.SetMagnitude( 2 );
				}
				else
				{
					fx2.SetMagnitude( 0 );
				}
				util.Effect( "shield_core_flash", fx2, true, true );
			}
		}
	}

	// -----------------------------------HIT----------------------------------

	public override void Hit( Entity? e, Vec3 pos, double dmg, Vec3 normal, double fireFrequency )
	{
		if ( Parent!.Depleted != true )
		{
			if ( Parent.Strength > 2 )
			{
				// normal = normal or Vector(0,0,0);  -- a Vec3 is never nil here
				Parent.Hit( dmg, normal, pos );
				DrawBubbleEffect( pos, normal, dmg, false, true );
			}
			else
			{
				Status( false );
				Parent.EmitSound( ShieldCore.Sounds.Disengage, 90, math.random( 90, 110 ) );
				Parent.Depleted = true;
				Depleted = true;
				SelfEntity.SetNetworkedBool( "depleted", true ); // For the traceline class - Clientside
			}
		}
	}

	/// <summary>Hit has no return value in the Lua: the caller (CalcDmgProtect) reads nil.</summary>
	public object? HitReturning( Entity? e, Vec3 pos, double dmg, Vec3 normal )
	{
		Hit( e, pos, dmg, normal, 0 );
		return null;
	}

	// -----------------------------------BORDER DETECTION----------------------------------

	public void PlayerPush( Entity ply )
	{
		if ( Pushing ) return;
		var border = Vector( 10, 10, 10 );
		var len = ply.GetVelocity().Length;

		if ( IsEntOnBorder( ply, border ) ) ply.SetMoveType( GmodConst.MOVETYPE_WALK );

		if ( len > 750 )
		{
			if ( len > 1250 )
			{
				border = Vector( 15, 15, 15 );
			}
			if ( len > 1750 )
			{
				border = Vector( 25, 25, 25 );
			}

			if ( IsEntOnBorder( ply, border ) )
			{
				ply.SetMoveType( GmodConst.MOVETYPE_WALK );

				var pos = ply.GetPos();
				var normal = SourceMath.Normalized( -ply.GetPos() + SelfEntity.GetPos() );
				Reflect( ply, ply.GetVelocity(), normal, pos );
				DrawBubbleEffect( pos, normal, 10, false, true );
				Pushing = true;
				timer.Simple( 0.1, () => { Pushing = false; } );
			}
		}
	}

	public bool IsEntOnBorder( Entity? ent, Vec3 border )
	{
		if ( GmodLib.IsValid( ent ) )
		{

			var in_range = false;
			var in_range2 = false;

			if ( ShShap == 1 )
			{
				in_range = StarGate.IsInEllipsoid( ent!.GetPos(), SelfEntity, Size + border );
				in_range2 = StarGate.IsInEllipsoid( ent.GetPos(), SelfEntity, Size - border );
			}
			else if ( ShShap == 2 )
			{
				in_range = StarGate.IsInCuboid( ent!.GetPos(), SelfEntity, Size + border );
				in_range2 = StarGate.IsInCuboid( ent.GetPos(), SelfEntity, Size - border );
			}
			else if ( ShShap == 3 )
			{
				in_range = StarGate.IsInAltantisoid( ent!.GetPos(), SelfEntity, Size + border );
				in_range2 = StarGate.IsInAltantisoid( ent.GetPos(), SelfEntity, Size - border );
			}

			if ( in_range && !in_range2 ) return true;
			else return false;

		}
		else
		{
			return false;
		}
	}

	static void CalcDmgProtect( Entity ent, Entity? inflictor, Entity? attacker, double ammount, Wire.Gmod.DamageInfo dmginfo )
	{
		if ( GmodLib.IsValid( ent ) && ent.IsPlayer() )
		{
			if ( GmodLib.IsValid( inflictor ) ) // and inflictor.GetClass: every entity has it
			{
				var _class = inflictor!.GetClass();
				if ( _class == "tokra_shield" || _class == "shield_core_buble" )
				{
					dmginfo.SetDamage( 0 );
				}

				var start = inflictor.LocalToWorld( inflictor.OBBCenter() ) - SourceMath.Normalized( inflictor.GetVelocity() ) * 20; //move it a bit into attacker side (better protect for shield and staff)
				var endpos = ent.LocalToWorld( ent.OBBCenter() );

				debugoverlay.Line( start, endpos, 20, Color( 255, 255, 255 ) );
				var dir2 = endpos - start;

				var trace = StarGate.Trace.New( start, dir2, inflictor );

				if ( GmodLib.IsValid( trace.Entity ) )
				{
					var class2 = trace.Entity!.GetClass();
					if ( class2 == "shield_core_buble" || class2 == "tokra_shield" )
					{
						// if(trace.Entity:Hit(attacker, trace.HitPos, dmginfo:GetDamage()*10, -1*trace.Normal)) then return end;
						if ( tobool( ((IHitReturns)trace.Entity).HitReturning( attacker, trace.HitPos, dmginfo.GetDamage() * 10, -1 * trace.Normal ) ) ) return;
					}
					if ( trace.Entity != ent )
					{
						var dmg = 2 - math.Clamp( (start - endpos).Length / 100, 0, 2);
						dmginfo.SetDamage( dmg ); //small damage relative to distance
					}
				}
			}
		}
	}
	// hook.Add("EntityTakeDamage", "CAP.GlobalDamageProtect",CalcDmgProtect)  -- Register
}
