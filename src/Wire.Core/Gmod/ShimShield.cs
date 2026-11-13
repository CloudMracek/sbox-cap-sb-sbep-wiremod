using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

/// <summary>Source / GMod enum constants the shield scripts use.</summary>
public static class GmodConst
{
	public const int MOVETYPE_NONE = 0, MOVETYPE_WALK = 2, MOVETYPE_VPHYSICS = 6, MOVETYPE_NOCLIP = 8;
	public const int SOLID_NONE = 0, SOLID_BBOX = 2, SOLID_VPHYSICS = 6;
	public const int RENDERMODE_NORMAL = 0, RENDERMODE_NONE = 10;
	public const int COLLISION_GROUP_NONE = 0, COLLISION_GROUP_WEAPON = 11;
	public const int SIMPLE_USE = 3, TRANSMIT_ALWAYS = 0;
	public const int EF_NODRAW = 32;
}

/// <summary>A constraint entity returned by constraint.Weld (IsValid / Remove).</summary>
public class Constraint
{
	public bool Valid = true;
	public Action? OnRemoved;
	public bool IsValid() => Valid;
	public void Remove() { if ( !Valid ) return; Valid = false; OnRemoved?.Invoke(); }
}

/// <summary>CTakeDamageInfo as ENT:OnTakeDamage gets it.</summary>
public sealed class DamageInfo
{
	public double Damage;
	public Entity? Attacker, Inflictor;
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
	public Vec3 OBBMinsV, OBBMaxsV;
	public Vec3 OBBMins() => Backing?.OBBMins() ?? OBBMinsV;
	public Vec3 OBBMaxs() => Backing?.OBBMaxs() ?? OBBMaxsV;
	public Vec3 OBBCenter() => (OBBMins() + OBBMaxs()) * 0.5;
	public void SetCollisionBounds( Vec3 mins, Vec3 maxs ) { OBBMinsV = mins; OBBMaxsV = maxs; }
	public bool NotSolid;
	public void SetNotSolid( bool b ) => NotSolid = b;
	/// <summary>Entity:PhysicsInitSphere(radius): GAP, no engine sphere shape; a kinematic body is created and the radius kept.</summary>
	public double SphereRadius;
	public bool PhysicsInitSphere( double r ) { SphereRadius = r; phys ??= new PhysObj( this ); return true; }
	public bool ShadowDrawn = true;
	public void DrawShadow( bool b ) { ShadowDrawn = b; Backing?.DrawShadow( b ); }
	public string Name = "";
	public void SetName( string n ) => Name = n;
	public string GetName() => Name;
	public int CollisionGroup;
	public void SetCollisionGroup( int g ) { CollisionGroup = g; Backing?.SetCollisionGroup( g ); }
	public double Health;
	public void SetHealth( double h ) { Health = h; Backing?.SetHealth( h ); }
	public bool NoDraw;
	public void SetNoDraw( bool b ) { NoDraw = b; Backing?.SetNoDraw( b ); }
	public void SetVelocity( Vec3 v ) => Backing?.SetVelocity( v );
	public void SetLocalVelocity( Vec3 v ) => Backing?.SetVelocity( v );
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

	// ---- wire inputs (wire_rd GetWire(key, default, out)) ----
	readonly Dictionary<string, object?> wireIn = new();
	/// <summary>The engine layer / Wire sets an input: it is remembered for GetWire, then ENT:TriggerInput runs.</summary>
	public void TriggerInputFromWire( string name, object? value ) { wireIn[name] = value; TriggerInput( name, value ); }
	/// <summary>wire_rd GetWire(key, default, out): the input value, else default, else 0 (the output value when out is true).</summary>
	public double GetWire( string name, double def, bool output = false )
	{
		var d = output ? wireOutValue( name ) : wireIn.TryGetValue( name, out var v ) ? v : null;
		return d switch { double x => x, int i => i, bool b => b ? 1 : 0, _ => def };
	}
	object? wireOutValue( string n ) => GetWire( n );
	public void SetOverlayText( string text ) => SetNetworkedString( "GModOverlayText", text );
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
	public double GetMass() => backing?.GetMass() ?? mass;
	public void SetMass( double m ) { mass = m; backing?.SetMass( m ); }
	public Vec3 GetVelocity() => backing?.GetVelocity() ?? ent.GetVelocity();
	public void SetVelocity( Vec3 v ) => backing?.SetVelocity( v );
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
}

public sealed partial class TraceRes
{
	public Vec3 StartPos;
	/// <summary>trace.Normal: the unit direction of the trace.</summary>
	public Vec3 Normal;
	public bool HitNonWorld, HitNoDraw, HitSky, HitShield;
	public int HitBox, HitGroup, MatType, PhysicsBone;
	/// <summary>table.Copy of the trace result (field by field: MemberwiseClone is not on the S&box whitelist).</summary>
	public TraceRes Copy() => new TraceRes
	{
		Hit = Hit, HitWorld = HitWorld, HitPos = HitPos, HitNormal = HitNormal, Entity = Entity, Fraction = Fraction,
		StartPos = StartPos, Normal = Normal, HitNonWorld = HitNonWorld, HitNoDraw = HitNoDraw, HitSky = HitSky, HitShield = HitShield,
		HitBox = HitBox, HitGroup = HitGroup, MatType = MatType, PhysicsBone = PhysicsBone,
	};
}

public static partial class util
{
	/// <summary>util.Effect(name, data, allowOverride, ignorePredictionOrRecipientFilter): the extra arguments only matter to GMod's client dispatch.</summary>
	public static void Effect( string name, EffectData d, bool allowOverride, bool ignorePrediction ) => Effect( name, d );
	/// <summary>util.QuickTrace(origin, dir, filter).</summary>
	public static TraceRes QuickTrace( Vec3 origin, Vec3 dir, Entity? filter ) => TraceLine( new Trace { start = origin, endpos = origin + dir, filter = filter == null ? new() : new() { filter } } );
	public static TraceRes QuickTrace( Vec3 origin, Vec3 dir, List<Entity> filter ) => TraceLine( new Trace { start = origin, endpos = origin + dir, filter = filter } );
	public static bool tobool( object? v ) => Gmod.tobool( v );
}

public static partial class StarGate
{
	/// <summary>StarGate.HasResourceDistribution / HasRD: false in S&box.</summary>
	public static bool HasResourceDistribution = false;
	public static bool HasRD = false;
	public static bool HasInternet = false;

	/// <summary>StarGate.WireRD (lua/stargate/server/wire_rd.lua): the entity-copy side of the wire / RD bridge.</summary>
	public static class WireRD
	{
		public static void PreEntityCopy( Entity self ) { }
		public static void PostEntityPaste( Entity self, Entity? ply, Entity ent, object? created ) { }
		public static void OnRemove( Entity self ) { }
	}
}

/// <summary>sound.Play(path, pos, level, pitch).</summary>
public static class sound
{
	public static void Play( string path, Vec3 pos, double level = 75, double pitch = 100 ) => GmodWorld.Current.RaiseSoundAt( path, pos, level, pitch );
}
