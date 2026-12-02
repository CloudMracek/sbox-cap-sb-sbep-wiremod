using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Shim additions of the shield_core / shield_core_buble / tokra_shield port (Cap/Shield/ShieldCore*.cs, TokraShield*.cs).
// Every member carries the GMod call it stands for; what S&box cannot do is a GAP and says so.

/// <summary>Constants of GMod the shield_core scripts use that GmodConst does not list.</summary>
public static class GmodConstShieldCore
{
	public const int RENDERMODE_TRANSALPHA = 4;
	public const int RENDERGROUP_BOTH = 8;
	public const int NOTIFY_ERROR = 1;
}

/// <summary>The MeshVertex table that Vertex(pos, u, v, normal) makes (the argument of Entity:PhysicsFromMesh).</summary>
public readonly record struct MeshVertex( Vec3 Pos, double U, double V, Vec3 Normal );

/// <summary>The CollisionData of ENT:PhysicsCollide(data, physobj): HitEntity, TheirOldVelocity, HitNormal, HitPos.</summary>
public sealed class CollisionData
{
	public Entity HitEntity = null!;
	public Vec3 TheirOldVelocity, OurOldVelocity, HitNormal, HitPos;
	public double DeltaTime, Speed;
	public PhysObj HitObject = null!;
}

/// <summary>Entities whose Hit(e, pos, dmg, normal) has a return value the Lua reads (tokra_shield returns true).</summary>
public interface IHitReturns
{
	object? HitReturning( Entity? e, Vec3 pos, double dmg, Vec3 normal );
}

public static partial class Gmod
{
	/// <summary>Color(r, g, b, a).</summary>
	public static WireColor Color( double r, double g, double b, double a = 255 ) => new( r, g, b, a );
	/// <summary>Vertex(pos, u, v, normal) of the stargate mesh helpers (the Lua table with pos, u, v, normal).</summary>
	public static MeshVertex Vertex( Vec3 pos, double u, double v, Vec3 normal ) => new( pos, u, v, normal );
	/// <summary>
	/// CPPI: the global of a prop protection addon. Neither S&amp;box nor Facepunch Sandbox has one, so it is nil by default and the "if CPPI and ..."
	/// branches do not run (the same as a GMod server without prop protection); the engine layer that has a provider sets it and answers
	/// <see cref="IGamePlayer.CPPIGetFriends"/>. The branches are translated and unit-tested with a provider faked.
	/// </summary>
	public static bool CPPI = false;
	/// <summary>
	/// GetConVar(name). The CAP_*_max limits are made by lua/stargate/server/convars.lua (CreateConVar("CAP_"..val[2].."_max", val[3]));
	/// "shieldcore" has the limit 1 and "iris_comp" the limit 2 there, so an unmade one is made with it.
	/// </summary>
	public static ConVar GetConVar( string name )
	{
		var w = GmodWorld.Current;
		if ( !w.ConVars.TryGetValue( name, out var c ) ) w.ConVars[name] = c = new ConVar( name == "CAP_shieldcore_max" ? "1" : name == "CAP_iris_comp_max" ? "2" : name == "gmod_language" ? "en" : "0" );
		return c;
	}
	/// <summary>tonumber(s).</summary>
	public static double? tonumber( string? s ) => double.TryParse( s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d ) ? d : null;
	/// <summary>ents.GetAll(): the scripted entities and the engine's.</summary>
	public static List<Entity> EntsGetAll()
	{
		var w = GmodWorld.Current;
		var ret = new List<Entity>();
		foreach ( var e in w.All ) if ( e.IsValid() ) ret.Add( e );
		foreach ( var g in w.Game.FindInSphere( Vec3.Zero, 1e12 ) ) { var e = w.Wrap( g ); if ( e.IsValid() && !ret.Contains( e ) ) ret.Add( e ); }
		return ret;
	}
}

public static class DamageInfoExt
{
	/// <summary>CTakeDamageInfo:SetDamage(n).</summary>
	public static void SetDamage( this DamageInfo d, double n ) => d.Damage = n;
}

public partial class Entity
{
	// ---- networked angle ----
	public void SetNetworkedAngle( string k, Ang v ) => SetNW( k, v );
	public void SetNWAngle( string k, Ang v ) => SetNW( k, v );
	public Ang GetNWAngle( string k, Ang def = default ) => GetNW( k, def );
	public Vec3 GetNetworkedVector( string k, Vec3 def = default ) => GetNW( k, def );

	// ---- collision ----
	/// <summary>Entity:SetCustomCollisionCheck(b): the hook "ShouldCollide" is asked for the pairs of this entity.</summary>
	public bool CustomCollisionCheck;
	public void SetCustomCollisionCheck( bool b ) => CustomCollisionCheck = b;
	/// <summary>The mesh of Entity:PhysicsFromMesh(convex) (a triangle list in local space).</summary>
	public List<MeshVertex>? PhysMesh;
	/// <summary>
	/// Entity:PhysicsFromMesh(convex). GAP: no engine physics shape from a mesh; a kinematic body is made and the mesh kept here for the
	/// engine layer (and for the ray tests that read RayModel).
	/// </summary>
	public bool PhysicsFromMesh( List<MeshVertex> mesh ) { PhysMesh = mesh; PhysicsInit( GmodConst.SOLID_VPHYSICS ); return true; }
	/// <summary>ENT:PhysicsCollide(data, physobj); the engine layer raises it (GAP of the shim, like StartTouch).</summary>
	public virtual void PhysicsCollide( CollisionData data, PhysObj phys ) { }
	/// <summary>ent:CPPISetOwner(ply): reached through "if CPPI and ..." (<see cref="Gmod.CPPI"/>); it records the owner.</summary>
	public void CPPISetOwner( Entity? ply ) { Owner = ply; }
	/// <summary>
	/// Player:CPPIGetFriends(): the prop protection friends of the player; null (not a table) for anything that is no player or when the engine
	/// layer has no prop protection (<see cref="IGamePlayer.CPPIGetFriends"/>). The Lua guards it with `owner.CPPIGetFriends` and `type(tbl)=="table"`.
	/// </summary>
	public List<Entity>? CPPIGetFriends()
		=> Backing is IGamePlayer p && p.CPPIGetFriends() is { } l ? l.Select( g => World.Wrap( g ) ).ToList() : null;

	// ---- client render clip plane (Entity:SetRenderClipPlaneEnabled / SetRenderClipPlane) ----
	/// <summary>GAP: client render state; the engine layer reads it when it draws the model.</summary>
	public bool RenderClipPlaneEnabled;
	public Vec3 RenderClipNormal;
	public double RenderClipDistance;
	public void SetRenderClipPlaneEnabled( bool b ) => RenderClipPlaneEnabled = b;
	public void SetRenderClipPlane( Vec3 normal, double distance ) { RenderClipNormal = normal; RenderClipDistance = distance; }

	// ---- player calls of the core's camera and panel ----
	/// <summary>Player:SetViewEntity(ent): GAP, the view belongs to the engine layer, which reads this.</summary>
	public Entity? ViewEntity;
	public void SetViewEntity( Entity? e ) { ViewEntity = e; AsPlayer?.SetViewEntity( e?.Backing ); }
	/// <summary>
	/// Player:ConCommand(line): the line is split as the console does (whitespace, a "quoted" argument is one, the quotes go). On a client world a
	/// command the client registered runs there; any other goes to the server (<see cref="GmodWorld.ForwardConCommand"/>, the engine layer's channel).
	/// </summary>
	public void ConCommand( string line )
	{
		var parts = GmodWorld.SplitCommand( line );
		if ( parts.Count == 0 ) return;
		if ( World.IsClient && !World.ClientConCommands.Contains( parts[0] ) && World.ForwardConCommand is { } fwd ) { fwd( parts[0], parts.Skip( 1 ).ToArray() ); return; }
		World.RunConCommand( this, parts[0], parts.Skip( 1 ).ToArray() );
	}
	readonly Dictionary<string, int> counts = new();
	/// <summary>Player:GetCount(limit): the entities added with AddCount (the sbox limit of the entity).</summary>
	public int GetCount( string limit ) { counts.TryGetValue( limit, out var n ); return n; }
	/// <summary>Player:AddCount(limit, ent).</summary>
	public void AddCount( string limit, Entity ent ) { counts[limit] = GetCount( limit ) + 1; }
}
