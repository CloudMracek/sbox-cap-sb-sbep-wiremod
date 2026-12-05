using System;
using System.Collections.Generic;
using Wire.Cap.Horizon;

namespace Wire.Gmod;

// Shim additions of the event_horizon translation (lua/entities/event_horizon, kawoosh_hurt).

public static partial class GmodConst
{
	/// <summary>DMG_DISSOLVE, COLLISION_GROUP_WORLD.</summary>
	public const int DMG_DISSOLVE = 67108864, COLLISION_GROUP_WORLD = 20;
}

public static partial class Gmod
{
	/// <summary>Angle(pitch, yaw, roll).</summary>
	public static Ang Angle( double p, double y, double r ) => new( p, y, r );
}

public static class Vec3Lua
{
	/// <summary>Vector:GetNormalized().</summary>
	public static Vec3 GetNormalized( this Vec3 v ) => SourceMath.Normalized( v );
	/// <summary>Vector:Angle().</summary>
	public static Ang Angle( this Vec3 v ) => SourceMath.VectorAngles( v );
}

public partial class Entity
{
	/// <summary>Angle(pitch, yaw, roll) (the Entity.Angle(Vec3) of the player calls and this one share the name).</summary>
	public static Ang Angle( double p, double y, double r ) => new( p, y, r );

	/// <summary>ent.IsStargate / ent.IsDHD: the fields of the gate and DHD tables (ENT.IsStargate = true).</summary>
	public bool IsStargate, IsDHD;

	/// <summary>The flags of the gate tables both realms read (ENT.IsStargateOrlin, ENT.IsSupergate, ENT.StargateNoEHSelect, ENT.StargateHasSGCType,
	/// ENT.StargateTwoPoO, ENT.StargateHas9ChevSpecial, ENT.StargateRingRotate of the shared.lua files): the properties filters read them off
	/// any entity, the client one too; nil (false) on everything else.</summary>
	public bool IsStargateOrlin, IsSupergate, StargateNoEHSelect, StargateHasSGCType, StargateTwoPoO, StargateHas9ChevSpecial, StargateRingRotate;

	/// <summary>ent.DisMenu: set by the gate and DHD code and by the Stargate.DisableMenu property on whatever entity passes its filter.</summary>
	public bool DisMenu;

	/// <summary>ENT.Type of a scripted entity ("anim", "point" ...), nil for engine entities.</summary>
	public virtual string? Type => Backing == null ? "anim" : null;

	// the cache of collision.lua: ent.___last_enta / ___last_entb / ___last_res
	public int? ___last_enta, ___last_entb;
	public EventHorizonCollision.LastRes? ___last_res;

	int solid;
	/// <summary>Entity:GetSolid(): the value SetSolid stored.</summary>
	public int GetSolid() => solid;

	/// <summary>Entity:GetVehicle() of a player.</summary>
	public Entity? GetVehicle() => World.WrapOrNull( AsPlayer?.GetVehicle() );
	/// <summary>Player:InVehicle().</summary>
	public bool InVehicle() => AsPlayer?.InVehicle() ?? false;
	/// <summary>Entity:WaterLevel().</summary>
	public double WaterLevel() => Backing?.WaterLevel() ?? 0;
	/// <summary>Entity:StopSound(name).</summary>
	public void StopSound( string name ) => Backing?.StopSound( name );
	/// <summary>Player:Team().</summary>
	public int Team() => AsPlayer?.Team() ?? 0;
	/// <summary>Player:KillSilent() / GodEnable() / SpectateEntity(ent) / HasWeapon(class) / SelectWeapon(class).</summary>
	public void KillSilent() => AsPlayer?.KillSilent();
	public void GodEnable() => AsPlayer?.GodEnable();
	public void SpectateEntity( Entity ent ) => AsPlayer?.SpectateEntity( ent.Backing );
	public bool HasWeapon( string cls ) => AsPlayer?.HasWeapon( cls ) ?? false;
	public void SelectWeapon( string cls ) => AsPlayer?.SelectWeapon( cls );

	/// <summary>
	/// phys_ragdollconstraint:SetPhysConstraintObjects(phys1, phys2). GAP: the engine layer owns constraints, the shim keeps the pair.
	/// </summary>
	public (PhysObj?, PhysObj?) PhysConstraintObjects;
	public void SetPhysConstraintObjects( PhysObj? a, PhysObj? b ) => PhysConstraintObjects = (a, b);

	/// <summary>e:DoKill(pilot) / e:Bang(pilot) of the puddle jumper (called through the entity table; the class that has it overrides).</summary>
	public virtual void DoKill( Entity? pilot ) { }
	public virtual void Bang( Entity? pilot ) { }
}

public sealed partial class PhysObj
{
	/// <summary>PhysObj:IsGravityEnabled().</summary>
	public bool IsGravityEnabled() => GravityEnabled;
}

public static partial class render
{
	/// <summary>render.DrawScreenQuad(): GAP, recorded for the engine layer.</summary>
	public static void DrawScreenQuad() => ClientDraw.Log( "render.DrawScreenQuad()" );
}

public static partial class Gmod
{
	// GAP: the pp/* screen effects of GMod (DrawSharpen ...), recorded for the engine layer like the other draw calls.
	public static void DrawSharpen( double contrast, double distance ) => ClientDraw.Log( $"DrawSharpen({contrast},{distance})" );
	public static void DrawTexturize( double scale, MaterialRef mat ) => ClientDraw.Log( $"DrawTexturize({scale},{mat.Name})" );
	public static void DrawSobel( double threshold ) => ClientDraw.Log( $"DrawSobel({threshold})" );
	public static void DrawMaterialOverlay( string mat, double refract ) => ClientDraw.Log( $"DrawMaterialOverlay({mat},{refract})" );
}

public static class DamageInfoLua
{
	public static void SetDamageType( this DamageInfo d, int t ) => d.DamageType = t;
	public static void SetAttacker( this DamageInfo d, Entity e ) => d.Attacker = e;
	public static void SetInflictor( this DamageInfo d, Entity e ) => d.Inflictor = e;
	public static void SetDamageForce( this DamageInfo d, Vec3 v ) => d.Force = v;
}
