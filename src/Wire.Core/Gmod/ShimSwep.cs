using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// The GMod API of weapons (SWEP, Weapon, Player) and of projectiles the CAP weapon Lua files call: weapon_staff, ori_staff_weapon, weapon_zat,
// weapon_gdo, energy_pulse. Names are those of GMod. What S&box cannot do itself goes out through the events of <see cref="GmodWorld"/> and
// the members of <see cref="IGameEntity"/> that an engine layer implements.

public static partial class GmodConst
{
	// ACT_VM_*: the numbers of the GMod enum (wiki "Enums/ACT"); the engine layer maps the animation by it.
	public const int ACT_VM_DRAW = 171, ACT_VM_HOLSTER = 172, ACT_VM_IDLE = 173, ACT_VM_PRIMARYATTACK = 180, ACT_VM_SECONDARYATTACK = 181, ACT_VM_RELOAD = 182, ACT_VM_HITCENTER = 190, ACT_VM_PRIMARYATTACK_1 = 569, ACT_VM_PRIMARYATTACK_2 = 568, ACT_VM_RECOIL1 = 205; /* wiki.facepunch.com/gmod/Enums/ACT */ // the enum continues in the order of the Lua ACT list (the engine layer maps the id)
	/// <summary>KEY_N (wiki.facepunch.com/gmod/Enums/KEY: KEY_A = 11, so KEY_N = 24).</summary>
	public const int KEY_N = 24;
	// ACT_DRIVE_AIRBOAT, ACT_HL2MP_SIT: the engine layer maps the activity by name; the numbers only tell them apart.
	public const int ACT_DRIVE_AIRBOAT = 1950, ACT_HL2MP_SIT = 1951;
	public const int NPC_STATE_NONE = 0, NPC_STATE_IDLE = 1;
	public const int COLLISION_GROUP_DEBRIS = 1, COLLISION_GROUP_PLAYER = 5;
	public const int MAT_FLESH = 70, MAT_GLASS = 89, MAT_METAL = 77;
	public const int DMG_BLAST = 64;
	public const int RENDERGROUP_BOTH = 9, RENDERGROUP_OPAQUE = 7, RENDERGROUP_TRANSLUCENT = 8;
}

/// <summary>SWEP.Primary / SWEP.Secondary.</summary>
public sealed class SwepSide
{
	public int ClipSize, DefaultClip;
	public bool Automatic;
	public string Ammo = "";
	/// <summary>SWEP.Primary.Delay: a field of the script (weapon_gdo), not of the engine.</summary>
	public double Delay;
	/// <summary>SWEP.Primary / Secondary.Damage, NumberofShots, Cone, Force, Spread, Recoil, TakeAmmo, Sound: fields of the script, the engine reads none of them.</summary>
	public double Damage, NumberofShots, NumShots, Cone, Force, Spread, Recoil, TakeAmmo, FirstDeploy;
	public string Sound = "";
}

/// <summary>
/// The SWEP table (<c>weapon_base</c>): a scripted weapon derives from it and overrides <c>Initialize</c>, <c>Deploy</c>, <c>Holster</c>,
/// <c>PrimaryAttack</c>, <c>SecondaryAttack</c> ... under the Lua names. <c>self.Weapon</c> is the weapon itself, <c>self.Owner</c> the holder.
/// </summary>
public abstract partial class Swep : Entity
{
	public string PrintName = "", Category = "", Author = "", Contact = "", Purpose = "", Instructions = "", Base = "weapon_base";
	public string ViewModel = "", WorldModel = "", HoldType = "";
	public int Slot, SlotPos;
	public bool DrawAmmo, DrawCrosshair;
	public double ViewModelFOV = 62;
	public bool ViewModelFlip;
	/// <summary>SWEP.UseHands: the viewmodel uses the c_ arms of the player model.</summary>
	public bool UseHands;
	/// <summary>SWEP.AdminSpawnable, Spawnable, AutoSwitchTo, AutoSwitchFrom, FiresUnderwater, Weight, ReloadSound: fields of the script.</summary>
	public bool AdminSpawnable, Spawnable, AutoSwitchTo, AutoSwitchFrom, FiresUnderwater;
	public double Weight;
	public string ReloadSound = "";
	public readonly SwepSide Primary = new(), Secondary = new();

	/// <summary>self.Weapon: the weapon entity (the SWEP itself).</summary>
	public Swep Weapon => this;

	public virtual bool Deploy() => true;
	/// <summary>SWEP:DrawHUD() (client): the engine layer calls it while the weapon is held.</summary>
	public virtual void DrawHUD() { }
	public virtual bool Holster() => true;
	/// <summary>SWEP:OwnerChanged(): GAP, the engine layer calls it when the weapon changes hands.</summary>
	public virtual void OwnerChanged() { }
	/// <summary>SWEP:Holster(wep): the weapon the owner switches to (GMod passes it; a SWEP that does not read it overrides the form without).</summary>
	public virtual bool Holster( Entity? wep ) => Holster();
	public virtual bool? PrimaryAttack() => null;
	public virtual bool? SecondaryAttack() => null;
	public virtual void Reload() { }
	/// <summary>SWEP:OnDrop().</summary>
	public virtual void OnDrop() { }
	/// <summary>SWEP:Equip(newOwner).</summary>
	public virtual void Equip( Entity newOwner ) { }
	/// <summary>SWEP:ShootEffects() / ShootBullet() of weapon_base.</summary>
	public virtual bool ShootEffects() => true;
	public virtual bool ShootBullet() => true;

	double nextPrimaryFire, nextSecondaryFire;
	public void SetNextPrimaryFire( double t ) => nextPrimaryFire = t;
	public double GetNextPrimaryFire() => nextPrimaryFire;
	public void SetNextSecondaryFire( double t ) => nextSecondaryFire = t;
	public double GetNextSecondaryFire() => nextSecondaryFire;

	/// <summary>Weapon:SendWeaponAnim(ACT_VM_*): the viewmodel animation; the engine layer plays it (<see cref="GmodWorld.OnWeaponAnim"/>).</summary>
	/// <summary>Weapon:SetWeaponHoldType(type) (<see cref="GmodWorld.OnHoldType"/>).</summary>
	public string CurrentHoldType = "";
	public void SetWeaponHoldType( string t ) { CurrentHoldType = t; World.RaiseHoldType( this, t ); }
	/// <summary>Weapon:SetNPCFireRate / SetNPCMinBurst / SetNPCMaxBurst: the numbers an NPC holding the weapon uses.</summary>
	public double NPCFireRate, NPCMinBurst, NPCMaxBurst;
	public void SetNPCFireRate( double r ) => NPCFireRate = r;
	public void SetNPCMinBurst( double r ) => NPCMinBurst = r;
	public void SetNPCMaxBurst( double r ) => NPCMaxBurst = r;

	// ---- ammo ----
	int clip1 = -1;
	/// <summary>Weapon:Clip1(): m_iClip1, -1 until SetClip1 writes it (a weapon with Primary.ClipSize -1 can still be given a clip by SetClip1, as weapon_hand_device does).</summary>
	public int Clip1() => clip1;
	public void SetClip1( int n ) => clip1 = n;
	/// <summary>Weapon:Ammo1(): the reserve of the owner for the primary ammo.</summary>
	public int Ammo1() => (int)(Owner?.GetAmmoCount( Primary.Ammo ) ?? 0);
	/// <summary>Weapon:TakePrimaryAmmo(n): from the clip, a weapon without a clip takes from the reserve of its owner (weapon_base).</summary>
	public void TakePrimaryAmmo( int num )
	{
		if ( Clip1() <= 0 )
		{
			if ( Ammo1() <= 0 ) return;
			Owner?.RemoveAmmo( num, Primary.Ammo );
			return;
		}
		SetClip1( Clip1() - num );
	}
}

public sealed partial class GmodWorld
{
	/// <summary>Weapon:SendWeaponAnim(act).</summary>
	public event Action<Entity, int>? OnWeaponAnim;
	/// <summary>Weapon:SetWeaponHoldType(type).</summary>
	public event Action<Entity, string>? OnHoldType;
	/// <summary>Player:SetAnimation(act).</summary>
	public event Action<Entity, int>? OnPlayerAnimation;
	internal void RaisePlayerAnimation( Entity e, int act ) => OnPlayerAnimation?.Invoke( e, act );
	internal void RaiseWeaponAnim( Entity e, int act ) => OnWeaponAnim?.Invoke( e, act );
	internal void RaiseHoldType( Entity e, string t ) => OnHoldType?.Invoke( e, t );
	/// <summary>Player:GetActiveWeapon() for the scripted weapons: the engine layer answers for the player's weapon (it owns the inventory).</summary>
	public Func<Entity, Entity?>? ActiveWeapon;
	/// <summary>file.Exists(path, "GAME").</summary>
	public Func<string, bool>? FileExists;
}

public partial class Entity
{
	/// <summary>Weapon:SendWeaponAnim(ACT_VM_*) on any weapon entity.</summary>
	public void SendWeaponAnim( int act ) => World.RaiseWeaponAnim( this, act );
	/// <summary>Player:SetAnimation(act): the third person animation; the engine layer plays it (<see cref="GmodWorld.OnPlayerAnimation"/>).</summary>
	public void SetAnimation( int act ) => World.RaisePlayerAnimation( this, act );
	// ---- players and NPCs (forwarded to the engine entity) ----
	public bool Crouching() => AsPlayer?.Crouching() ?? false;
	/// <summary>Player:Alive().</summary>
	public bool Alive() => AsPlayer?.Alive() ?? IsValid();
	/// <summary>Player:GetEyeTraceNoCursor(): the trace along the aim from the eyes; StartPos is the shoot position.</summary>
	public TraceRes GetEyeTraceNoCursor() { var t = GetEyeTrace(); if ( t.StartPos.Length == 0 ) t.StartPos = GetShootPos(); return t; }
	public double Armor() => AsPlayer?.Armor() ?? 0;
	public void SetArmor( double a ) => AsPlayer?.SetArmor( a );
	public bool HasGodMode() => AsPlayer?.HasGodMode() ?? false;
	public double GetAmmoCount( string ammo ) => AsPlayer?.GetAmmoCount( ammo ) ?? 0;
	public void RemoveAmmo( int count, string ammo ) => AsPlayer?.RemoveAmmo( count, ammo );
	/// <summary>Player:GetActiveWeapon() / NPC:GetActiveWeapon().</summary>
	public Entity? GetActiveWeapon() => World.ActiveWeapon?.Invoke( this ) ?? World.WrapOrNull( Backing?.GetActiveWeapon() );
	/// <summary>Player:GetViewEntity(): the entity the player looks through, the player when it is the own eyes.</summary>
	public Entity GetViewEntity() => ViewEntity ?? World.WrapOrNull( AsPlayer?.GetViewEntity() ) ?? this;
	public string GetInfo( string cvar ) => AsPlayer?.GetInfo( cvar ) ?? (World.ClientConVarDefaults.TryGetValue( cvar, out var d ) ? d : "");
	public double GetInfoNum( string cvar, double def ) => AsPlayer?.GetInfoNum( cvar, def ) ?? def;
	public int GetNPCState() => Backing?.GetNPCState() ?? 0;
	public void SetNPCState( int s ) => Backing?.SetNPCState( s );
	public void ExitScriptedSequence() => Backing?.ExitScriptedSequence();
	public void StopMoving() => Backing?.StopMoving();
	public void SetShouldServerRagdoll( bool b ) => Backing?.SetShouldServerRagdoll( b );
	public void Freeze( bool b ) => AsPlayer?.Freeze( b );

	/// <summary>Entity:BoundingRadius().</summary>
	public double BoundingRadius() => Backing != null ? Backing.BoundingRadius() : (ObbMaxs - ObbMins).Length / 2;
	/// <summary>Entity:NearestPoint(pos): the point of the collision box nearest to pos.</summary>
	public Vec3 NearestPoint( Vec3 p ) => Backing != null ? Backing.NearestPoint( p ) : GetPos();
	/// <summary>Entity:PhysWake().</summary>
	public void PhysWake() => GetPhysicsObject()?.Wake();
	/// <summary>Entity:TakeDamageInfo(dmginfo).</summary>
	public void TakeDamageInfo( DamageInfo d ) => TakeDamage( d.Damage, d.Attacker, d.Inflictor );

	// ---- the body of a projectile: PhysObj:SetVelocity on a scripted entity (see SimulateBody) ----
	Vec3 scriptedVelocity;
	readonly HashSet<Entity> bodyPassed = new();
	internal Vec3 BodyVelocity { get => scriptedVelocity; set => scriptedVelocity = value; }
	/// <summary>ENT:PhysicsUpdate(phys) (called every tick for an entity with a vphysics body).</summary>
	public virtual void PhysicsUpdate( PhysObj phys ) { }
	/// <summary>The deltatime argument of ENT:PhysicsUpdate(phys, deltatime): the step of the call in progress.</summary>
	public double PhysDeltaTime;

	/// <summary>
	/// GAP: vphysics. A scripted entity has no engine body; one whose PhysObj got a velocity (PhysObj:SetVelocity) flies straight (gravity if
	/// PhysObj:EnableGravity(true)) and ENT:PhysicsCollide(data, phys) is raised for the first entity or the world its path hits, as the
	/// engine does for a vphysics projectile. The engine layer may replace this with the real body.
	/// </summary>
	internal void SimulateBody( double dt )
	{
		if ( Backing != null || phys == null || !phys.Driven || !IsValid() || GetMoveType() != GmodConst.MOVETYPE_VPHYSICS ) return;
		var vel = scriptedVelocity;
		if ( phys.GravityEnabled ) vel = new Vec3( vel.X, vel.Y, vel.Z - 600 * dt );
		scriptedVelocity = vel;
		var start = GetPos();
		var end = start + vel * dt;
		var filter = new List<Entity> { this };
		if ( Owner != null ) filter.Add( Owner );
		filter.AddRange( bodyPassed );
		var tr = util.TraceLine( new Trace { start = start, endpos = end, filter = filter } );
		PhysDeltaTime = dt;
		PhysicsUpdate( phys );
		if ( !IsValid() ) return;
		if ( !tr.Hit ) { SetPos( end ); return; }
		SetPos( tr.HitPos );
		var hit = tr.Entity ?? game.GetWorld();
		var data = new CollisionData { HitEntity = hit, HitPos = tr.HitPos, HitNormal = tr.HitNormal, OurOldVelocity = vel, TheirOldVelocity = hit.GetVelocity() };
		PhysicsCollide( data, phys );
		if ( IsValid() && GetMoveType() == GmodConst.MOVETYPE_VPHYSICS )
		{
			// the projectile was let through (the Lua returned without a blast): it flies on and does not touch that entity again
			if ( !hit.IsWorld() ) bodyPassed.Add( hit );
			SetPos( end );
		}
	}
}

public sealed partial class PhysObj
{
	internal bool Driven;
	internal bool GravityEnabled = true;
	/// <summary>PhysObj:EnableGravity(b).</summary>
	public void EnableGravity( bool b ) { GravityEnabled = b; backing?.EnableGravity( b ); }
}

public static partial class Gmod
{
	/// <summary>
	/// The realm globals SERVER / CLIENT: GMod runs the same file in both realms and each realm sees its own pair. Here the realm is the world the code
	/// runs in (a world with <see cref="GmodWorld.IsClient"/>, the client world of GateClient, is CLIENT; any other world, or none, is SERVER).
	/// </summary>
	public static bool CLIENT => GmodWorld.CurrentOrNull?.IsClient ?? false;
	public static bool SERVER => !CLIENT;
	/// <summary>VectorRand(): a random unit vector.</summary>
	public static Vec3 VectorRand()
	{
		var v = new Vec3( Random.Shared.NextDouble() * 2 - 1, Random.Shared.NextDouble() * 2 - 1, Random.Shared.NextDouble() * 2 - 1 );
		return SourceMath.Normalized( v );
	}
	/// <summary>The GAMEMODE table of the base gamemode (GAMEMODE:SetPlayerSpeed).</summary>
	public static readonly GamemodeTable GAMEMODE = new();
	/// <summary>file.Exists(path, "GAME").</summary>
	public static bool FileExists( string path ) => GmodWorld.Current.FileExists?.Invoke( path ) ?? false;
	/// <summary>NULL.</summary>
	public static readonly Entity? NULL = null;
}

/// <summary>list.Set / list.Add / list.Get of GMod (the spawn menu lists).</summary>
public static class list
{
	static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Dictionary<string, object?>> sets = new();
	static readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<object?>> adds = new();
	// the lists are process wide and the worlds of parallel tests run the file level of the addons (Load) at once: writers take a lock (a Dictionary
	// written by two threads corrupts); a rewrite of a key that exists never resizes it, so the readers of the other worlds are safe
	static readonly object writers = new();
	/// <summary>list.Set(name, key, value): `lists[name][key] = value`, so a nil value leaves no entry (the list itself is created).</summary>
	public static void Set( string name, string key, object? value ) { lock ( writers ) { if ( !sets.TryGetValue( name, out var d ) ) sets[name] = d = new(); if ( value == null ) d.Remove( key ); else d[key] = value; } }
	public static void Add( string name, object? value ) { lock ( writers ) { if ( !adds.TryGetValue( name, out var l ) ) adds[name] = l = new(); l.Add( value ); } }
	public static IReadOnlyDictionary<string, object?> Get( string name ) => sets.TryGetValue( name, out var d ) ? d : new Dictionary<string, object?>();
	/// <summary>list.GetForEdit(name): the list itself, not a copy (the shim's Get hands no copy either).</summary>
	public static IReadOnlyDictionary<string, object?> GetForEdit( string name ) => Get( name );
	/// <summary>`list.Get(name)[key] = nil`: the entry is removed.</summary>
	public static void Remove( string name, string key ) { lock ( writers ) { if ( sets.TryGetValue( name, out var d ) ) d.Remove( key ); } }
	/// <summary>list.HasEntry(name, key)</summary>
	public static bool HasEntry( string name, string key ) => sets.TryGetValue( name, out var d ) && d.ContainsKey( key );
	public static IReadOnlyList<object?> GetAdded( string name ) => adds.TryGetValue( name, out var l ) ? l : new List<object?>();
}

/// <summary>A row of list.Add("NPCUsableWeapons", {class = ..., title = ...}).</summary>
public sealed record NpcWeapon( string Class, string Title );

public static partial class StarGate
{
	/// <summary>StarGate.GetAttackerAndOwner(e) (lua/stargate/server/entity.lua).</summary>
	public static (Entity Attacker, Entity Owner) GetAttackerAndOwner( Entity? e )
	{
		// if(not (e and e:IsValid())) then return NULL,NULL end;
		if ( !Gmod.IsValid( e ) ) return (null!, null!);
		var owner = e!.GetOwner();
		var attacker = e;
		if ( owner != null && owner.IsValid() )
		{
			if ( owner.IsPlayer() ) attacker = owner.GetActiveWeapon();
			else if ( owner.Owner != null ) owner = owner.Owner;
		}
		if ( !Gmod.IsValid( attacker ) ) attacker = e;
		if ( !Gmod.IsValid( owner ) ) owner = e;
		return (attacker!, owner!);
	}

	/// <summary>StarGate.BlastDamage(attacker, owner, pos, rad, dmg) (lua/stargate/server/entity.lua).</summary>
	public static void BlastDamage( Entity? attacker, Entity? owner, Vec3 pos, double rad, double dmg )
	{
		// Freeze vehicles or they spazzout
		var vehicles = new Dictionary<Entity, (Vec3 Velocity, Dictionary<int, Vec3> Bones)>();
		foreach ( var v in ents.FindInSphere( pos, rad ) )
		{
			if ( v.IsVehicle() )
			{
				vehicles[v] = (v.GetVelocity(), new Dictionary<int, Vec3>()); // Save old velocity of the vehicle and the bones, so a hit car does not appruply stops driving!
				for ( var k = 0; k <= v.GetPhysicsObjectCount() - 1; k++ )
				{
					var phys = v.GetPhysicsObjectNum( k );
					if ( Entity.IsValid( phys ) )
					{
						vehicles[v].Bones[k] = phys!.GetVelocity();
						phys.EnableMotion( false );
					}
				}
			}
		}
		// GCombat compatibility: gcombat and cds_damagepos are nil in S&box, the branches do not run
		// The real blast damage
		util.BlastDamage( attacker, owner, pos, rad, dmg );
		// fix for stargates @ AlexALX
		if ( rad < 200 )
		{
			var dmginfo = new DamageInfo { Damage = dmg, Attacker = attacker, Inflictor = owner, Position = pos };
			foreach ( var v in ents.FindInSphere( pos, 1 ) )
				if ( v["IsStargate"] is true ) v.TakeDamageInfo( dmginfo );
		}
		// Unfreeze all previosly frozen vehicles. Needs to be in a null-timer
		timer.Simple( 0, () =>
		{
			foreach ( var (e, v) in vehicles )
			{
				e.SetVelocity( v.Velocity );
				for ( var k = 0; k <= e.GetPhysicsObjectCount() - 1; k++ )
				{
					var phys = e.GetPhysicsObjectNum( k );
					if ( Entity.IsValid( phys ) )
					{
						phys!.EnableMotion( true );
						phys.SetVelocity( v.Bones[k] );
					}
				}
			}
			if ( vehicles.Count > 0 )
			{
				// Add a slight BlastDamage to vehicles to make them fall upside down or somthing like that
				util.BlastDamage( attacker, owner, pos, rad, 10 );
			}
		} );
	}

	/// <summary>StarGate.Teleport (lua/stargate/server/teleport.lua): the "special behaviour class" table the event horizon runs on teleport.</summary>
	public static class Teleport
	{
		public delegate object? Behaviour( Entity e, Vec3 pos, Ang ang, Vec3 vel, Vec3 old_pos, Ang old_ang, Vec3 old_vel, Ang ang_delta );
		public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Behaviour> Class = new();
		public static void Add( string cls, Behaviour func ) => Class[cls] = func;
		/// <summary>StarGate.Teleport:__Run(class, e, ...).</summary>
		public static Entity Run( string cls, Entity e, Vec3 pos, Ang ang, Vec3 vel, Vec3 old_pos, Ang old_ang, Vec3 old_vel, Ang ang_delta )
		{
			object? ret = null;
			if ( Class.TryGetValue( cls, out var f ) ) ret = f( e, pos, ang, vel, old_pos, old_ang, old_vel, ang_delta );
			if ( ret is Entity r && r.IsValid() ) return r;
			return e;
		}
	}
}

public static partial class util
{
	/// <summary>util.ScreenShake(pos, amplitude, frequency, duration, radius): the engine layer shakes the screens of the players in range.</summary>
	public static void ScreenShake( Vec3 pos, double amplitude, double frequency, double duration, double radius ) => GmodWorld.Current.RaiseScreenShake( pos, amplitude, frequency, duration, radius );
}

public sealed partial class GmodWorld
{
	public event Action<Vec3, double, double, double, double>? OnScreenShake;
	internal void RaiseScreenShake( Vec3 pos, double a, double f, double d, double r ) => OnScreenShake?.Invoke( pos, a, f, d, r );
}

/// <summary>The classes of the engine the CAP weapons make with ents.Create.</summary>
public sealed class PropDynamicOverride : Entity
{
	/// <summary>Hammer input "Kill" (Entity:Fire("Kill", 0, 1.1)).</summary>
	protected override void AcceptInput( string input, string param ) { if ( input.ToLowerInvariant() == "kill" ) Remove(); }
}

/// <summary>
/// The event_horizon entity as the zat sees it (ENT.Target, ENT:TeleportVectorWithEffect, ENT:EnterEffect, ENT.Sounds.Teleport of
/// lua/entities/event_horizon). The scripted <c>EventHorizonEntity</c> (Cap/EventHorizon) implements it.
/// </summary>
public interface IEventHorizon
{
	/// <summary>self.Target: the horizon at the other end, null when none.</summary>
	Entity? Target { get; }
	/// <summary>ENT:TeleportVectorWithEffect(pos, dir) (event_horizon/modules/bullets.lua).</summary>
	(Vec3 Pos, Vec3 Dir) TeleportVectorWithEffect( Vec3 pos, Vec3 dir );
	/// <summary>ENT:EnterEffect(pos, size).</summary>
	void EnterEffect( Vec3 pos, double size );
	/// <summary>ENT.Sounds.Teleport.</summary>
	IReadOnlyList<string> TeleportSounds { get; }
}

public partial class Entity
{
	/// <summary>The event_horizon members of this entity (null when it is none or the engine layer does not answer).</summary>
	public IEventHorizon? EventHorizon => GetClass() == "event_horizon" ? this as IEventHorizon : null;
}

/// <summary>GAMEMODE of the base gamemode.</summary>
public sealed class GamemodeTable
{
	/// <summary>GAMEMODE:OnContextMenuClose() / GAMEMODE:OnSpawnMenuClose() of sandbox (GAP: the engine layer closes the menu when they return) and the __ copies lua/stargate/vgui/init.lua keeps of them.</summary>
	public Action<GamemodeTable>? OnContextMenuClose, OnSpawnMenuClose, __OnContextMenuClose, __OnSpawnMenuClose;
	/// <summary>GAMEMODE:SetPlayerSpeed(ply, walk, run).</summary>
	/// <summary>GAMEMODE:AddDeathNotice(attacker, team1, inflictor, victim, team2): GAP, the engine layer draws the kill feed.</summary>
	public void AddDeathNotice( string attacker, int team1, string inflictor, string victim, int team2 )
		=> ClientDraw.Log( $"GAMEMODE:AddDeathNotice({attacker},{team1},{inflictor},{victim},{team2})" );
	/// <summary>GAMEMODE:AddNotify(text, type, length) of sandbox: notification.AddLegacy.</summary>
	public void AddNotify( string text, int type, double length ) => notification.AddLegacy( text, type, length );
	public void SetPlayerSpeed( Entity ply, double walk, double run ) { ply.AsPlayer?.SetWalkSpeed( walk ); ply.AsPlayer?.SetRunSpeed( run ); }
}
