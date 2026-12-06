using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

/// <summary>Source / GMod enum constants the shield scripts use.</summary>
public static partial class GmodConst
{
	public const int MOVETYPE_NONE = 0, MOVETYPE_WALK = 2, MOVETYPE_VPHYSICS = 6, MOVETYPE_NOCLIP = 8;
	public const int SOLID_NONE = 0, SOLID_BBOX = 2, SOLID_VPHYSICS = 6;
	public const int RENDERMODE_NORMAL = 0, RENDERMODE_GLOW = 9, RENDERMODE_NONE = 10;
	public const int COLLISION_GROUP_NONE = 0, COLLISION_GROUP_WEAPON = 11;
	public const int SIMPLE_USE = 3, TRANSMIT_ALWAYS = 0, TRANSMIT_PVS = 1;
	public const int EF_NODRAW = 32;
	public const int RENDERMODE_TRANSALPHA = 4, COLLISION_GROUP_PROJECTILE = 13;
}

/// <summary>A constraint entity returned by constraint.Weld (IsValid / Remove).</summary>
public class Constraint
{
	public bool Valid = true;
	public Action? OnRemoved;
	public bool IsValid() => Valid;
	/// <summary>The constraint entity's parent (turnaxis:SetParent(stand)); kept, the engine layer has no constraint entity to parent.</summary>
	public Entity? Parent;
	public void SetParent( Entity? p ) { Parent = p; }
	/// <summary>Entity:CallOnRemove(name, fn) of the constraint entity (the sockets watch their weld): the same name replaces the callback.</summary>
	readonly List<(string Name, Action Fn)> onRemove = new();
	public void CallOnRemove( string name, Action fn ) { onRemove.RemoveAll( c => c.Name == name ); onRemove.Add( (name, fn) ); }
	public void Remove() { if ( !Valid ) return; Valid = false; OnRemoved?.Invoke(); foreach ( var (_, fn) in onRemove.ToArray() ) fn(); }
}

/// <summary>CTakeDamageInfo as ENT:OnTakeDamage gets it.</summary>
public sealed class DamageInfo
{
	public double Damage;
	public Entity? Attacker, Inflictor;
	/// <summary>CTakeDamageInfo:SetDamageForce(vec).</summary>
	public Vec3 Force;
	public int DamageType;
	public int GetDamageType() => DamageType;
	public Vec3 Position;
	public Vec3 GetDamagePosition() => Position;
	public double GetDamage() => Damage;
	public Entity? GetAttacker() => Attacker;
	public Entity? GetInflictor() => Inflictor;
}

public sealed partial class GmodWorld
{
	/// <summary>constraint.Weld: GAP, the engine layer owns constraints (IToolEnv.Weld); it answers here, null without one.</summary>
	public Func<Entity, Entity, double, bool, Constraint?>? OnWeld;
	/// <summary>constraint.NoCollide: GAP, the engine layer owns collision pairs.</summary>
	public Action<Entity, Entity>? OnNoCollide;
	/// <summary>Entity:FireBullets: the engine layer shoots (the shim has already run hook "EntityFireBullets").</summary>
	public Action<Entity, GameBullet>? OnFireBullets;
	/// <summary>sound.Play(path, pos, level, pitch).</summary>
	public event Action<string, Vec3, double, double>? OnSoundAt;
	internal void RaiseSoundAt( string p, Vec3 pos, double l, double pi ) => OnSoundAt?.Invoke( p, pos, l, pi );
}

public partial class Entity
{
	// ---- touch ----
	/// <summary>ENT:Touch(ent), every tick while touching (needs <see cref="WantsTouch"/> or SetTrigger).</summary>
	public virtual void Touch( Entity ent ) { }
	/// <summary>ENT:EndTouch(ent).</summary>
	public virtual void EndTouch( Entity ent ) { }
	/// <summary>The entity defines Touch / EndTouch (a SOLID_VPHYSICS touch of the engine); the shim probes it like a trigger.</summary>
	public bool WantsTouch;

	/// <summary>e.PhysicsSimulate = function() end (shield_core): the motion controller is switched off until restored.</summary>
	public bool PhysicsSimulateNoop;

	// ---- bounds / solidity (GAP: scripted entities have no collision shape; the values are kept for the scripts that read them back) ----
		public void SetCollisionBounds( Vec3 mins, Vec3 maxs ) { ObbMins = mins; ObbMaxs = maxs; }
	public bool NotSolid;
	public void SetNotSolid( bool b ) { NotSolid = b; Backing?.SetNotSolid( b ); }
	/// <summary>Entity:PhysicsInitSphere(radius): GAP, no engine sphere shape; a kinematic body is created and the radius kept.</summary>
	public double SphereRadius;
	public bool PhysicsInitSphere( double r ) { SphereRadius = r; phys ??= new PhysObj( this ); return true; }
	public bool ShadowDrawn = true;
	public int CollisionGroup;
	double healthValue;
	/// <summary>Entity:Health(): the engine entity's, else the value SetHealth stored.</summary>
	public double Health() => Backing != null ? Backing.Health() : healthValue;
	public void SetHealth( double h ) { healthValue = h; Backing?.SetHealth( h ); }
	public bool NoDraw;
	public void SetNoDraw( bool b ) { NoDraw = b; Backing?.SetNoDraw( b ); }
	public void SetVelocity( Vec3 v ) { if ( Backing != null ) Backing.SetVelocity( v ); else scriptedVelocity = v; }
	public void SetLocalVelocity( Vec3 v ) => SetVelocity( v );
	public bool IsPlayerHolding() => Backing?.IsPlayerHolding() ?? false;
	public Vec3 GetBoneCentre() => GetPos();

	/// <summary>Entity:FireBullets(table): the hook "EntityFireBullets" sees it first (lua/stargate/shared/cap.lua), then the engine layer shoots.</summary>
	public void FireBullets( GameBullet b )
	{
		var r = hook.Call( "EntityFireBullets", this, b );
		if ( r is bool ok && !ok ) return;
		World.OnFireBullets?.Invoke( this, b );
	}

	// ---- damage ----
	public virtual void OnTakeDamage( DamageInfo dmg ) { }

	// ---- duplicator ----
	public virtual void PreEntityCopy() { }
	public virtual void PostEntityPaste( Entity? ply, Entity ent, object? created ) { }

	// ---- wire_rd GetWire(key, default, out) where the caller compares a number ----
	/// <summary>The engine layer / Wire sets an input: WireLib.TriggerInput (the port's Value, then ENT:TriggerInput).</summary>
	public void TriggerInputFromWire( string name, object? value ) => WireLib.TriggerInput( this, name, value );
	/// <summary>wire_rd GetWire(key, default, out) as a number: the value <see cref="GetWire(string, object?, bool)"/> returns, read the way the Lua comparison reads it.</summary>
	public double GetWire( string name, double def, bool output = false )
	{
		object? d;
		if ( Backing != null && World.Game.CapDeviceOf( Backing ) is { HasWire: true } cd ) d = cd.GetWire( name, def, output ); // the engine device answers for a jamming device
		else d = GetWire( name, (object?)def, output );
		return d switch { double x => x, int i => i, bool b => b ? 1 : 0, _ => def };
	}
	/// <summary>wire_rd GetWire(key, default) of a STRING input.</summary>
	public string GetWireString( string name, string def ) => GetWire( name, (object?)def ) as string ?? def;
	public virtual void SetOverlayText( string? text ) => SetNetworkedString( "GModOverlayText", text );
	public void UpdateTransmitState() { }

	// ---- resource distribution (GAP: no RD in S&box, the non-RD branches of the Lua run) ----
	public void AddResource( string res, double amount ) { }
	public double GetResource( string res, double def = 0 ) => def;
	public double ConsumeResource( string res, double amount ) => amount;
	public double SupplyResource( string res, double amount ) => amount;
	public bool IsInitialized() => true;
}

public sealed partial class PhysObj
{
	double mass = 1;
	/// <summary>PhysObj:GetVolume(): nil (null) when the body has no volume (a scripted entity without an engine body); the caf stools test `phys.GetVolume` first.</summary>
	public double? GetVolume() => backing?.GetVolume();
	public double GetMass() => backing?.GetMass() ?? mass;
	public void SetMass( double m ) { mass = m; backing?.SetMass( m ); }
	public Vec3 GetVelocity() => backing?.GetVelocity() ?? ent.GetVelocity();
	public void SetVelocity( Vec3 v ) { if ( backing != null ) backing.SetVelocity( v ); else { ent.SetVelocity( v ); Driven = true; } }
	public void ApplyForceOffset( Vec3 f, Vec3 pos ) => backing?.ApplyForceOffset( f, pos );
}

public sealed partial class EffectData
{
	public void SetOrigin( Vec3 v ) => Origin = v;
	public void SetStart( Vec3 v ) => Start = v;
	public void SetNormal( Vec3 v ) => Normal = v;
	public void SetMagnitude( double v ) => Magnitude = v;
	public void SetScale( double v ) => Scale = v;
	public void SetRadius( double v ) => Radius = v;
	public void SetEntity( Entity? e ) => Entity = e;
	public void SetFlags( int f ) => Flags = f;
	public void SetAngles( Ang a ) => Angles = a;
	public Ang Angles;
	public Vec3 GetOrigin() => Origin;
	public Vec3 GetStart() => Start;
	public Vec3 GetNormal() => Normal;
	public double GetMagnitude() => Magnitude;
	public double GetScale() => Scale;
	public double GetRadius() => Radius;
	public Entity? GetEntity() => Entity;
	public int GetFlags() => Flags;
	public Ang GetAngles() => Angles;
}

public sealed partial class TraceRes
{
	/// <summary>trace.Normal: the unit direction of the trace.</summary>
	public Vec3 Normal;
	/// <summary>trace.RealStartPos: a field the camera controller sets on its own trace result.</summary>
	public Vec3 RealStartPos;
	public bool HitNoDraw, HitSky, HitShield;
	public int HitBox, HitGroup, MatType, PhysicsBone;
	/// <summary>table.Copy of the trace result (field by field: MemberwiseClone is not on the S&box whitelist).</summary>
	public TraceRes Copy() => new TraceRes
	{
		Hit = Hit, HitWorld = HitWorld, HitPos = HitPos, HitNormal = HitNormal, Entity = Entity, Fraction = Fraction,
		StartPos = StartPos, Normal = Normal, HitNonWorld = HitNonWorld, HitNoDraw = HitNoDraw, HitSky = HitSky, HitShield = HitShield,
		HitBox = HitBox, HitGroup = HitGroup, MatType = MatType, PhysicsBone = PhysicsBone,
	};
}

public static partial class StarGate
{
	/// <summary>StarGate.HasResourceDistribution / HasRD: false in S&box.</summary>
	public static bool HasResourceDistribution = false;
	public static bool HasRD = false;
	/// <summary>StarGate.HasWire (stargate/shared/init.lua: WireAddon): Wiremod is part of this port.</summary>
	public static bool HasWire = true;
	/// <summary>StarGate.CheckModule(name) (lua/stargate/shared/init.lua): whether the module ("base", "extra", "devices" ...) is installed; the port ships every module.</summary>
	public static bool CheckModule( string name ) => true;

	/// <summary>StarGate.WireRD (lua/stargate/server/wire_rd.lua): the entity-copy side of the wire / RD bridge.</summary>
	public static partial class WireRD
	{
		public static void PreEntityCopy( Entity self ) { }
		public static void PostEntityPaste( Entity self, Entity? ply, Entity ent, object? created ) { }
		public static void OnRemove( Entity self ) { }
		/// <summary>StarGate.WireRD.Connected(ent) (wire_rd.lua): every RD branch is behind StarGate.HasResourceDistribution; without it the function ends in <c>return false</c>.</summary>
		public static bool Connected( Entity? ent ) => false;
	}
}

/// <summary>sound.Play(path, pos, level, pitch).</summary>
public static class sound
{
	public static void Play( string path, Vec3 pos, double level = 75, double pitch = 100 ) => GmodWorld.Current.RaiseSoundAt( path, pos, level, pitch );
	/// <summary>sound.GetProperties(name): GAP, the soundscripts are the engine layer's (GmodWorld.SoundProperties); nil without them.</summary>
	public static Dictionary<string, object?>? GetProperties( string name ) => GmodWorld.Current.SoundProperties?.Invoke( name );
}
