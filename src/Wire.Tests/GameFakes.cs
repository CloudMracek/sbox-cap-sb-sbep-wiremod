using System;
using System.Collections.Generic;
using Wire;

namespace Wire.Tests;

/// <summary>A scriptable physics object that records what the gates do to it.</summary>
class FakePhysics : IGamePhysics
{
	public bool IsValid { get; set; } = true;
	public Vec3 Pos, Velocity, AngleVelocity, MassCenter, Inertia;
	public Ang Angles;
	public double Mass = 10;
	public bool Moveable = true;
	public int Wakes;
	public void Wake() => Wakes++;
	public readonly List<Vec3> CenterForces = new();
	public readonly List<(Vec3 Force, Vec3 Position)> OffsetForces = new();
	public int SetVelocityCalls, SetAngleVelocityCalls;
	public bool? Collisions;
	public void EnableCollisions( bool enable ) => Collisions = enable;
	public bool? MotionEnabled;
	public void EnableMotion( bool enable ) => MotionEnabled = enable;

	public Vec3 GetPos() => Pos;
	public Ang GetAngles() => Angles;
	public Vec3 GetVelocity() => Velocity;
	public void SetVelocity( Vec3 v ) { Velocity = v; SetVelocityCalls++; }
	public void SetPos( Vec3 p ) => Pos = p;
	public Vec3 GetAngleVelocity() => AngleVelocity;
	public void SetAngleVelocity( Vec3 v ) { AngleVelocity = v; SetAngleVelocityCalls++; }
	public void ApplyForceCenter( Vec3 f ) => CenterForces.Add( f );
	public void ApplyForceOffset( Vec3 f, Vec3 p ) => OffsetForces.Add( (f, p) );
	public double GetMass() => Mass;
	public void SetMass( double m ) => Mass = m;
	public Vec3 GetMassCenter() => MassCenter;
	public Vec3 GetInertia() => Inertia;
	public bool IsMoveable() => Moveable;
	/// <summary>Unrotated: a translation by Pos.</summary>
	public Vec3 LocalToWorld( Vec3 l ) => l + Pos;
	public Vec3 WorldToLocal( Vec3 w ) => w - Pos;

	public double? Volume = 1000, SurfaceArea = 600;
	public double Stress;
	public List<FrictionContact> Friction = new();
	public bool Asleep, GravityEnabled = true, Penetrating;
	public (Vec3 Min, Vec3 Max)? Aabb = (new Vec3( -1, -2, -3 ), new Vec3( 1, 2, 3 ));
	public Vec3 InvInertia = new( 1, 1, 1 );
	public readonly List<Vec3> AddedAngleVelocity = new();
	/// <summary>Velocity + AngleVelocity x (point - Pos) is too much; the linear velocity plus the point.</summary>
	public Vec3 GetVelocityAtPoint( Vec3 p ) => Velocity + p;
	public double? GetVolume() => Volume;
	public double? GetSurfaceArea() => SurfaceArea;
	public double GetStress() => Stress;
	public IReadOnlyList<FrictionContact> GetFrictionSnapshot() => Friction;
	public bool IsAsleep() => Asleep;
	public bool IsGravityEnabled() => GravityEnabled;
	public bool IsPenetrating() => Penetrating;
	public (Vec3 Min, Vec3 Max)? GetAABB() => Aabb;
	public Vec3 GetInvInertia() => InvInertia;
	public void AddAngleVelocity( Vec3 v ) => AddedAngleVelocity.Add( v );
	public readonly List<bool> GravitySet = new();
	public void EnableGravity( bool enable ) { GravitySet.Add( enable ); GravityEnabled = enable; }
	/// <summary>The entity this body belongs to and its index (set by FakeEntity.Bones).</summary>
	public IGameEntity? Entity;
	public int Index;
	public IGameEntity? GetEntity() => Entity;
	public int GetIndex() => Index;
	public readonly List<string> Log = new();
	public double FrictionValue = 1;
	public string MaterialName = "";
	public void SetAngles( Ang ang ) { Angles = ang; Log.Add( "angles " + ang.P + "," + ang.Y + "," + ang.R ); }
	public void Sleep() { Asleep = true; Log.Add( "sleep" ); }
	public void EnableDrag( bool enable ) => Log.Add( "drag " + enable );
	public void SetInertia( Vec3 inertia ) { Inertia = inertia; Log.Add( "inertia" ); }
	public void SetVelocityInstantaneous( Vec3 v ) { Velocity = v; Log.Add( "velinst" ); }
	public void SetAngleVelocityInstantaneous( Vec3 v ) { AngleVelocity = v; Log.Add( "angvelinst" ); }
	public double Buoyancy = -1;
	public void SetBuoyancyRatio( double ratio ) => Buoyancy = ratio;
	public string GetMaterial() => MaterialName;
	public void SetMaterial( string material ) => MaterialName = material;
}

/// <summary>
/// An entity with a position and a yaw-only rotation (enough to hand-check the local/world maths):
/// forward = (cos y, sin y, 0), right = (sin y, -cos y, 0), up = (0, 0, 1).
/// </summary>
class FakeEntity : IGameEntity
{
	public FakeEntity( int index, string cls ) { EntIndex = index; ClassName = cls; }

	public bool IsValid { get; set; } = true;
	public int EntIndex { get; }
	public string ClassName { get; }
	public string LuaTypeName => GameEntity.LuaTypeOf( this );
	public override string ToString() => GameEntity.Tostring( this );

	public string Model = "", Material = "";
	public double Skin, HealthValue, Radius, Water;
	public WireColor Color = new( 255, 255, 255 );
	public Vec3 Pos, Velocity, Eye;
	public double Yaw;
	public int MoveType = 6;
	public bool Npc, Vehicle, Weapon, World, OnGround, OnFire, Held;
	public FakePhysics? Phys;
	public IGamePlayer? Owner;
	public IGameEntity? Driver;
	public List<IGameEntity> Children = new();
	public IGameEntity? Parent;
	public int ParentPhysNum;
	public List<GameConstraint> Constraints = new();
	public IGameEntity? GetParent() => Parent;
	public int GetParentPhysNum() => ParentPhysNum;
	public IReadOnlyList<GameConstraint> GetConstraints() => Constraints;
	public List<GameAttachment>? Attachments;
	public Dictionary<int, AttachmentPose> Poses = new();

	public string GetModel() => Model;
	public string GetMaterial() => Material;
	public double GetSkin() => Skin;
	public WireColor GetColor() => Color;
	public void SetColor( WireColor c ) => Color = c;
	public int RenderMode, RenderFX;
	public int GetRenderMode() => RenderMode;
	public void SetRenderMode( int mode ) => RenderMode = mode;
	public int GetRenderFX() => RenderFX;
	public void SetRenderFX( int fx ) => RenderFX = fx;

	double Cos => Math.Cos( Yaw * Math.PI / 180 );
	double Sin => Math.Sin( Yaw * Math.PI / 180 );
	public Vec3 GetPos() => Pos;
	public Ang GetAngles() => new( 0, Yaw, 0 );
	public Vec3 GetForward() => new( Cos, Sin, 0 );
	public Vec3 GetRight() => new( Sin, -Cos, 0 );
	public Vec3 GetUp() => new( 0, 0, 1 );
	public Vec3 GetVelocity() => Velocity;
	public Vec3 LocalToWorld( Vec3 l ) => Pos + new Vec3( l.X * Cos - l.Y * Sin, l.X * Sin + l.Y * Cos, l.Z );
	public Vec3 WorldToLocal( Vec3 w )
	{
		var d = w - Pos;
		return new Vec3( d.X * Cos + d.Y * Sin, -d.X * Sin + d.Y * Cos, d.Z );
	}
	public Ang LocalToWorldAngles( Ang l ) => new( l.P, l.Y + Yaw, l.R );
	public Ang WorldToLocalAngles( Ang w ) => new( w.P, w.Y - Yaw, w.R );
	public Vec3 EyePos() => Eye;

	public double BoundingRadius() => Radius;
	public double Health() => HealthValue;
	public double WaterLevel() => Water;
	public bool ThirdPerson;
	public bool GetThirdPersonMode() => ThirdPerson;
	public int GetMoveType() => MoveType;

	public virtual bool IsPlayer() => false;
	public bool IsNPC() => Npc;
	public bool IsVehicle() => Vehicle;
	public bool IsWeapon() => Weapon;
	public bool IsWorld() => World;
	public bool IsOnGround() => OnGround;
	public bool IsOnFire() => OnFire;
	public bool IsPlayerHolding() => Held;

	public IGamePhysics? GetPhysicsObject() => Phys;
	public IGamePlayer? GetPlayer() => Owner;
	public IGameEntity? GetDriver() => Driver;
	public IReadOnlyList<IGameEntity> GetChildren() => Children;
	public IReadOnlyList<GameAttachment>? GetAttachments() => Attachments;
	public int LookupAttachment( string name )
	{
		foreach ( var a in Attachments ?? new() ) if ( a.Name == name ) return a.Id;
		return -1;
	}
	public AttachmentPose? GetAttachment( int id ) => Poses.TryGetValue( id, out var p ) ? p : null;

	public int MapId = -1, CreationId, MaterialType = 67, Effects, Solid = 6, CollisionGroup;
	public double CreationTime, MaxHealthValue, ModelScale = 1, Gravity, FlexScale = 1;
	public double? ModelRadius = 12;
	public int? BloodColor = 0;
	public string Name = "";
	public List<KeyValuePair<string, object>> KeyValues = new();
	public bool Editable, NextBot, Ragdoll, NoDraw;
	public List<KeyValuePair<string, string>> EditingData = new();
	public Dictionary<string, string> NetworkKeyValues = new();
	public Vec3 GroundSpeed, ObbMin = new( -1, -2, -3 ), ObbMax = new( 3, 4, 5 );
	public Dictionary<int, string> SubMaterials = new();
	public List<string> Materials = new();
	public int SkinCountValue = 1;
	public Dictionary<int, int> Bodygroups = new();
	public List<(string Name, int Count)> BodygroupInfo = new();
	public readonly List<(string Input, string Param, double Delay)> Fired = new();
	public IGameEntity? Passenger, GroundEntity;
	public string? VehicleName;
	public (double Length, double Radius)? Ignited;
	public int Extinguished;
	public readonly List<(IGamePlayer? Player, TrailData? Data)> Trails = new();
	public List<string> Flexes = new();
	public Dictionary<int, double> FlexWeights = new();
	public bool FlexManipulator;
	public List<string> Bones = new();

	public int MapCreationID() => MapId;
	public int GetCreationID() => CreationId;
	public double GetCreationTime() => CreationTime;
	public string GetName() => Name;
	public IReadOnlyList<KeyValuePair<string, object>> GetKeyValues() => KeyValues;
	public bool IsEditable() => Editable;
	public IReadOnlyList<KeyValuePair<string, string>> GetEditingData() => EditingData;
	public bool SetNetworkKeyValue( string key, string value ) { NetworkKeyValues[key] = value; return true; }
	public string? GetNetworkKeyValue( string key ) => NetworkKeyValues.TryGetValue( key, out var v ) ? v : null;
	public Vec3 GetGroundSpeedVelocity() => GroundSpeed;
	public double GetMaxHealth() => MaxHealthValue;
	public void SetHealth( double h ) => HealthValue = h;
	public void SetMaxHealth( double h ) => MaxHealthValue = h;
	public void SetNoDraw( bool b ) => NoDraw = b;
	public readonly List<GameBullet> Bullets = new();
	public void FireBullets( GameBullet b, bool suppress ) => Bullets.Add( b );
	public bool IsNextBot() => NextBot;
	public bool IsRagdoll() => Ragdoll;
	public int GetMaterialType() => MaterialType;
	public string GetSubMaterial( int index ) => SubMaterials.TryGetValue( index, out var m ) ? m : "";
	public double? GetModelRadius() => ModelRadius;
	public double GetModelScale() => ModelScale;
	public IReadOnlyList<string> GetMaterials() => Materials;
	public void SetMaterial( string m ) => Material = m;
	public void SetSubMaterial( int index, string m ) => SubMaterials[index] = m;
	public void SetSkin( int skin ) => Skin = skin;
	public int SkinCount() => SkinCountValue;
	public void SetBodygroup( int id, int sub ) => Bodygroups[id] = sub;
	public int GetBodygroup( int id ) => Bodygroups.TryGetValue( id, out var v ) ? v : 0;
	public string GetBodygroupName( int id ) => id >= 0 && id < BodygroupInfo.Count ? BodygroupInfo[id].Name : "";
	public int GetBodygroupCount( int id ) => id >= 0 && id < BodygroupInfo.Count ? BodygroupInfo[id].Count : 0;
	public void SetBloodColor( int c ) => BloodColor = c;
	public int? GetBloodColor() => BloodColor;
	public int GetEffects() => Effects;
	public bool GetNoDraw() => NoDraw;
	public bool IsEffectActive( int effect ) => (Effects & effect) != 0;
	public void Fire( string input, string param, double delay ) => Fired.Add( (input, param, delay) );
	public IGameEntity? GetPassenger( int index ) => Passenger;
	public string? GetVehicleName() => VehicleName;
	public void SetVehicleName( string name ) => VehicleName = name;
	public Vec3 OBBMins() => ObbMin;
	public Vec3 OBBMaxs() => ObbMax;
	public Vec3 OBBCenter() => (ObbMin + ObbMax) * 0.5;
	/// <summary>Unrotated: the local box translated by Pos.</summary>
	public (Vec3 Min, Vec3 Max) WorldSpaceAABB() => (Pos + ObbMin, Pos + ObbMax);
	public Vec3 NearestPoint( Vec3 p ) => new( Math.Clamp( p.X, Pos.X + ObbMin.X, Pos.X + ObbMax.X ), Math.Clamp( p.Y, Pos.Y + ObbMin.Y, Pos.Y + ObbMax.Y ), Math.Clamp( p.Z, Pos.Z + ObbMin.Z, Pos.Z + ObbMax.Z ) );
	public void Ignite( double length, double radius ) { Ignited = (length, radius); OnFire = true; }
	public void Extinguish() { Extinguished++; OnFire = false; }
	public int GetCollisionGroup() => CollisionGroup;
	public void SetCollisionGroup( int g ) => CollisionGroup = g;
	public int GetSolid() => Solid;
	public bool IsSolid() => Solid != 0;
	public double GetGravity() => Gravity;
	public IGameEntity? GetGroundEntity() => GroundEntity;
	public void SetTrails( IGamePlayer? player, TrailData? data ) => Trails.Add( (player, data) );
	public (double Min, double Max) GetFlexBounds( int flex ) => (-flex, flex * 10);
	public int GetFlexNum() => Flexes.Count;
	public int? GetFlexIDByName( string name ) { int i = Flexes.IndexOf( name ); return i < 0 ? null : i; }
	public double GetFlexScale() => FlexScale;
	public string? GetFlexName( int id ) => id >= 0 && id < Flexes.Count ? Flexes[id] : null;
	public double GetFlexWeight( int id ) => FlexWeights.TryGetValue( id, out var w ) ? w : 0;
	public bool HasFlexManipulator() => FlexManipulator;
	public int GetBoneCount() => Bones.Count;
	public int? LookupBone( string name ) { int i = Bones.IndexOf( name ); return i < 0 ? null : i; }
	public string GetBoneName( int id ) => id >= 0 && id < Bones.Count ? Bones[id] : "__INVALIDBONE__";

	public int Removed;
	public void Remove() { Removed++; IsValid = false; }
	public readonly Dictionary<string, string> NW2 = new();
	public string? GetNW2String( string key ) => NW2.TryGetValue( key, out var v ) ? v : null;
	public void SetNW2String( string key, string value ) => NW2[key] = value;
	public string? PrintName;
	public string? GetPrintName() => PrintName;
	public Ang EyeAng;
	public Vec3 ShootPos;
	public Ang EyeAngles() => EyeAng;
	public Vec3 GetShootPos() => ShootPos;
	public List<FakePhysics?> PhysObjects = new();
	public int PhysLookups;
	public int GetPhysicsObjectCount() => PhysObjects.Count > 0 ? PhysObjects.Count : Phys != null ? 1 : 0;
	/// <summary>Model bone of each physics bone (index = physics bone); -1 beyond the list.</summary>
	public List<int> PhysToBone = new();
	public int TranslatePhysBoneToBone( int i ) => i >= 0 && i < PhysToBone.Count ? PhysToBone[i] : -1;
	public int TranslateBoneToPhysBone( int b ) => PhysToBone.IndexOf( b );
	public IGamePhysics? GetPhysicsObjectNum( int index ) { PhysLookups++; return index >= 0 && index < PhysObjects.Count ? PhysObjects[index] : null; }

	public IGameEntity? ActiveWeapon;
	public List<IGameEntity> Weapons = new();
	public string? PrimaryAmmo, SecondaryAmmo, ToolMode;
	public int Clip1Value = -1, Clip2Value = -1, MaxClip1 = -1, MaxClip2 = -1;
	public IGameEntity? GetActiveWeapon() => ActiveWeapon;
	public IGameEntity? GetWeapon( string classname ) => Weapons.Find( w => w.ClassName == classname );
	public string? GetPrimaryAmmoType() => PrimaryAmmo;
	public string? GetSecondaryAmmoType() => SecondaryAmmo;
	public int Clip1() => Clip1Value;
	public int Clip2() => Clip2Value;
	public int GetMaxClip1() => MaxClip1;
	public int GetMaxClip2() => MaxClip2;
	public void SetClip1( int amount ) => Clip1Value = amount;
	public void SetClip2( int amount ) => Clip2Value = amount;
	public string? GetToolMode() => ToolMode;
	public void EmitSound( string path, double level, double? pitch, double? volume ) => Log.Add( $"emit {path} {level} {pitch?.ToString() ?? "-"} {volume?.ToString() ?? "-"}" );
	public void StopSound( string name ) => Log.Add( "stopsound " + name );

	// ---- hologram.lua ----
	static string F( Vec3 v ) => $"{v.X},{v.Y},{v.Z}";
	public void SetPos( Vec3 pos ) { Pos = pos; Log.Add( "pos " + F( pos ) ); }
	public void SetVelocity( Vec3 v ) { Velocity = v; Log.Add( "entvel " + F( v ) ); }
	public void SetHoverTargetZ( double z ) => Log.Add( "hoverz " + z );
	public void SetLocalPos( Vec3 pos ) { Pos = pos; Log.Add( "localpos " + F( pos ) ); }
	public void SetLocalAngles( Ang ang ) { Yaw = ang.Y; Log.Add( "localang " + ang.P + "," + ang.Y + "," + ang.R ); }
	public void SetModel( string model ) { Model = model; Log.Add( "model " + model ); }
	public double FrictionValue = 1, ElasticityValue;
	public bool Unfreezable;
	
	public int PhysWakes;
	public void Dissolve( int type, double magnitude ) => Log.Add( $"dissolve {type} {magnitude}" );
	public void SetSolid( int solid ) { Solid = solid; Log.Add( "solid " + solid ); }
	public double GetFriction() => FrictionValue;
	public void SetFriction( double f ) => FrictionValue = f;
	public double GetElasticity() => ElasticityValue;
	public void SetElasticity( double e ) => ElasticityValue = e;
	public bool GetUnFreezable() => Unfreezable;
	public void SetUnFreezable( bool u ) => Unfreezable = u;
	public void PhysWake() => PhysWakes++;
	public bool? PersistentSet;
	public void SetPersistent( bool p ) { PersistentSet = p; Log.Add( "persistent " + p ); }
	public void Use( IGamePlayer? activator, IGameEntity? caller ) => Log.Add( $"use {activator?.EntIndex} {caller?.EntIndex}" );
	public void SetParent( IGameEntity? parent ) { Parent = parent; Log.Add( "parent " + (parent?.EntIndex.ToString() ?? "nil") ); }
	public void FollowBone( IGameEntity? parent, int bone ) { if ( parent == null ) Parent = null; else Parent = parent; Log.Add( "follow " + (parent?.EntIndex.ToString() ?? "nil") + " " + bone ); }
	public void SetParentAttachment( string attachment ) => Log.Add( "attach " + attachment );
	public void AddEffects( int flags ) { Effects |= flags; Log.Add( "addfx " + flags ); }
	public void RemoveEffects( int flags ) { Effects &= ~flags; Log.Add( "rmfx " + flags ); }
	public void DrawShadow( bool enable ) => Log.Add( "shadow " + enable );
	public void SetDisableShading( bool disable ) => Log.Add( "noshade " + disable );
	public void SetInvertModel( bool enable ) => Log.Add( "invert " + enable );
	public Dictionary<int, (Vec3 Pos, Ang Ang)> BoneMatrices = new();
	public (Vec3 Pos, Ang Ang)? GetBoneMatrix( int bone ) => BoneMatrices.TryGetValue( bone, out var m ) ? m : null;
	public void HoloSetScale( Vec3 scale ) => Log.Add( "holoscale " + F( scale ) );
	public void HoloSetBoneScale( int bone, Vec3 scale ) => Log.Add( $"holobone {bone} {F( scale )}" );
	public void HoloClip( int index, bool? enabled, Vec3 origin, Vec3 normal, int localEntity )
		=> Log.Add( enabled != null ? $"holoclip {index} {enabled}" : $"holoclip {index} {F( origin )} {F( normal )} {localEntity}" );
	public void HoloSetVisible( IGamePlayer ply, bool visible ) => Log.Add( $"holovis {ply.EntIndex} {visible}" );
	public void HoloSetPlayerColor( Vec3 color ) => Log.Add( "holopcolor " + F( color ) );
	public List<string> Sequences = new();
	public object? Sequence;
	public double Cycle, PlaybackRate;
	public List<(string Name, double Min, double Max)> PoseParams = new();
	public Dictionary<string, double> PoseValues = new();
	public int LookupSequence( string name ) => Sequences.IndexOf( name );
	public void ResetSequence( object sequence ) { Sequence = sequence; Log.Add( "seq " + sequence ); }
	public void SetCycle( double cycle ) { Cycle = cycle; Log.Add( "cycle " + cycle ); }
	public double GetCycle() => Cycle;
	public void SetPlaybackRate( double rate ) { PlaybackRate = rate; Log.Add( "rate " + rate ); }
	public IReadOnlyList<string> GetSequenceList() => Sequences;
	public double SequenceDuration() => 1.5;
	public double GetSequenceGroundSpeed( object sequence ) => sequence is string n ? Sequences.IndexOf( n ) * 10 : (double)sequence * 10;
	public void SetPoseParameter( string name, double value ) { PoseValues[name] = value; Log.Add( $"pose {name} {value}" ); }
	public int LookupPoseParameter( string name ) => PoseParams.FindIndex( p => p.Name == name );
	public double GetPoseParameter( int index ) => PoseValues.GetValueOrDefault( PoseParams[index].Name );
	public int GetNumPoseParameters() => PoseParams.Count;
	public string GetPoseParameterName( int index ) => PoseParams[index].Name;
	public (double Min, double Max) GetPoseParameterRange( int index ) => (PoseParams[index].Min, PoseParams[index].Max);
	public void ClearPoseParameters() { PoseValues.Clear(); Log.Add( "clearposes" ); }

	/// <summary>Engine calls the library tests assert on, in order.</summary>
	public readonly List<string> Log = new();
	public void TakeDamage( double amount, IGameEntity? attacker, IGameEntity? inflictor )
		=> Log.Add( $"damage {amount} {attacker?.EntIndex} {inflictor?.EntIndex}" );
	public void SetLastPosition( Vec3 pos ) => Log.Add( "lastpos " + pos );
	public void SetSchedule( string schedule ) => Log.Add( "sched " + schedule );
	public Ang AnglesSet;
	public void SetAngles( Ang ang ) { AnglesSet = ang; Yaw = ang.Y; Log.Add( "angles " + ang ); }
	public void NpcGive( string weaponClass ) { Log.Add( "give " + weaponClass ); }
	public IGameEntity? Enemy;
	public IGameEntity? GetEnemy() => Enemy;
	public void SetEnemy( IGameEntity enemy ) { Enemy = enemy; Log.Add( "enemy " + enemy.EntIndex ); }
	public void AddEntityRelationship( IGameEntity target, int disposition, double priority ) => Log.Add( "rel " + target.EntIndex + " " + disposition + " " + priority );
	public void AddRelationship( string input ) => Log.Add( "rel " + input );
	public Dictionary<IGameEntity, int> Dispositions = new();
	public int Disposition( IGameEntity target ) => Dispositions.TryGetValue( target, out var d ) ? d : 0;
	public bool NoDupe; public string? NoDupeBy;
	public bool GetDoNotDuplicate() => NoDupe;
	public string? GetMarkedNoDupeBy() => NoDupeBy;
	public void SetNoDupe( string steamId, bool noDupe ) { NoDupeBy = steamId; NoDupe = noDupe; Log.Add( "nodupe " + noDupe ); }
	public void SetEyeTarget( Vec3 pos ) => Log.Add( "eye " + pos.X + "," + pos.Y + "," + pos.Z );
	public void SetFlexWeight( int flex, double weight ) => Log.Add( "flex " + flex + "=" + weight );
	public void SetFlexScale( double scale ) => Log.Add( "flexscale " + scale );
	public readonly Dictionary<int, Action<GameCollision>> CollisionCallbacks = new();
	public int NextCollisionId = 1;
	public int AddCollisionCallback( Action<GameCollision> callback ) { int id = NextCollisionId++; CollisionCallbacks[id] = callback; return id; }
	public void RemoveCollisionCallback( int id ) => CollisionCallbacks.Remove( id );
	public Dictionary<string, object?>? SentData;
}

class FakePlayer : FakeEntity, IGamePlayer
{
	public FakePlayer( int index, string nick ) : base( index, "player" ) => NickName = nick;

	public string NickName, Steam = "STEAM_0:1:2345";
	public bool IsAlive = true, IsCrouching, InVeh;
	public double ArmorValue, Kills, DeathCount, Connected;
	public int TeamIndex = 1001;
	public IGameEntity? Vehicle_;
	public Vec3 Aim;
	public TraceResult EyeTrace = new();

	public override bool IsPlayer() => true;
	public string Nick() => NickName;
	public string SteamID() => Steam;
	public bool Alive() => IsAlive;
	public double Armor() => ArmorValue;
	public bool Crouching() => IsCrouching;
	public double Frags() => Kills;
	public double Deaths() => DeathCount;
	public int Team() => TeamIndex;
	public double TimeConnected() => Connected;
	public readonly List<(Ang Eye, bool Enabled, bool Rot, bool FP, bool FY)> EyePodStates = new();
	public void UpdateEyePodState( Ang eyeAng, bool enabled, bool rotate90, bool freezePitch, bool freezeYaw ) => EyePodStates.Add( (eyeAng, enabled, rotate90, freezePitch, freezeYaw) );
	public bool InVehicle() => InVeh;
	public IGameEntity? GetVehicle() => Vehicle_;
	public IReadOnlyList<IGameEntity> GetWeapons() => Weapons;
	public Vec3 GetAimVector() => Aim;
	public TraceResult GetEyeTraceNoCursor() => EyeTrace;
	public readonly List<string> Chat = new();
	public void ChatPrint( string text ) => Chat.Add( text );
	public Vec3 PlayerColor = new( 0.24, 0.34, 0.41 ), WeaponColor = new( 0.3, 1.8, 2.1 );
	public Vec3 GetPlayerColor() => PlayerColor;
	public void SetPlayerColor( Vec3 c ) => PlayerColor = c;
	public Vec3 GetWeaponColor() => WeaponColor;
	public void SetWeaponColor( Vec3 c ) => WeaponColor = c;
	public readonly Dictionary<string, double> InfoNums = new();
	public double GetInfoNum( string cvar, double def ) => InfoNums.TryGetValue( cvar, out var v ) ? v : def;
	public readonly Dictionary<string, string> Infos = new();
	public readonly List<string> ConCommands = new();
	public string? GetInfo( string cvar ) => Infos.TryGetValue( cvar, out var v ) ? v : null;
	public void ConCommand( string command ) => ConCommands.Add( command );
	public readonly List<(int Type, string Text)> Messages = new();
	public void PrintMessage( int type, string text ) => Messages.Add( (type, text) );
	public readonly List<(string Text, int Type, double Duration)> Notifies = new();
	public void AddNotify( string text, int type, double duration ) => Notifies.Add( (text, type, duration) );
	public readonly List<string> Prints = new();
	public void E2Print( string text ) => Prints.Add( text );
	public readonly List<(IGamePlayer? Author, bool Console, IReadOnlyList<object?> Parts)> ColorPrints = new();
	public void E2PrintColor( IGamePlayer? author, bool console, IReadOnlyList<object?> parts ) => ColorPrints.Add( (author, console, parts) );
	public readonly List<string> Clipboard = new();
	public void E2SetClipboardText( string text ) => Clipboard.Add( text );
	public readonly List<(string Text, double Duration, bool FromPlayer)> Captions = new();
	public void E2Caption( string text, double duration, bool fromPlayer ) => Captions.Add( (text, duration, fromPlayer) );
	public readonly List<string> ClientErrors = new();
	public void WireClientError( string message ) => ClientErrors.Add( message );
	public int Kills_;
	public void Kill() { IsAlive = false; Kills_++; }
	public int Exits;
	public readonly List<(string Msg, object?[] Args)> Nets = new();
	public void WireNet( string message, params object?[] args ) => Nets.Add( (message, args) );
	public void SetArmor( double armor ) => ArmorValue = armor;
	public bool? Crosshair;
	public void SetCrosshair( bool enabled ) => Crosshair = enabled;
	public IGameEntity? RemoteLinked;
	public bool RemoteAvailable = true;
	public bool LinkRemoteController( IGameEntity podController ) { if (RemoteAvailable) RemoteLinked = podController; return RemoteAvailable; }
	public void ExitVehicle() { Exits++; InVeh = false; }
	public int Strips;
	public void StripWeapons() { Weapons.Clear(); Strips++; }

	public string UserGroup = "user", Steam64 = "76561197960265728";
	public bool Admin, SuperAdmin, Flashlight, Speaking, Bot, Typing, God;
	public Ang LocalEye;
	public Ang? EyeSet;
	public void SetEyeAngles( Ang a ) => EyeSet = a;
	public double Account = 4690, PingValue;
	public int User = 1;
	public readonly HashSet<int> Keys = new(), KeysLast = new();
	public HashSet<int>? KeyState;
	public List<IGameEntity>? CppiFriends;
	public string GetUserGroup() => UserGroup;
	public bool IsAdmin() => Admin;
	public bool IsSuperAdmin() => SuperAdmin;
	public Ang LocalEyeAngles() => LocalEye;
	public string SteamID64() => Steam64;
	public double AccountID() => Account;
	public int UserID() => User;
	public bool FlashlightIsOn() => Flashlight;
	public bool IsSpeaking() => Speaking;
	public bool IsBot() => Bot;
	public bool IsTyping() => Typing;
	public bool KeyDown( int inKey ) => Keys.Contains( inKey );
	public bool KeyDownLast( int inKey ) => KeysLast.Contains( inKey );
	public bool KeyPressed( int inKey ) => Keys.Contains( inKey ) && !KeysLast.Contains( inKey );
	public void SetMoveType( int moveType ) => MoveType = moveType;
	public readonly List<bool> ViewModelDraws = new();
	public void DrawViewModel( bool draw ) => ViewModelDraws.Add( draw );
	public IReadOnlyCollection<int>? GetKeyState() => KeyState;
	public double Ping() => PingValue;
	public bool HasGodMode() => God;
	public IReadOnlyList<IGameEntity>? CPPIGetFriends() => CppiFriends;
	public List<IGameEntity>? SteamFriends;
	public IReadOnlyList<IGameEntity>? GetSteamFriends() => SteamFriends;

	/// <summary>Reserve ammo by type name; GiveAmmo caps each type at <see cref="MaxAmmo"/>.</summary>
	public readonly Dictionary<string, int> Ammo = new();
	public int MaxAmmo = 100;
	public readonly List<(string Class, bool NoAmmo)> Given = new();
	public readonly List<(int Amount, string Type, bool Hide)> AmmoGiven = new();
	public readonly List<string> Selected = new();
	public bool HasWeapon( string classname ) => Weapons.Exists( w => w.ClassName == classname );
	public double GetAmmoCount( string ammoType ) => Ammo.TryGetValue( ammoType, out var v ) ? v : 0;
	/// <summary>A new FakeEntity weapon (index 500 + count) of the class; null when one is already carried.</summary>
	public IGameEntity? Give( string classname, bool noAmmo )
	{
		Given.Add( (classname, noAmmo) );
		if ( HasWeapon( classname ) ) return null;
		var w = new FakeEntity( 500 + Weapons.Count, classname ) { Weapon = true };
		Weapons.Add( w );
		return w;
	}
	public int GiveAmmo( int amount, string ammoType, bool hidePopUp )
	{
		AmmoGiven.Add( (amount, ammoType, hidePopUp) );
		int have = Ammo.TryGetValue( ammoType, out var v ) ? v : 0;
		int added = Math.Min( amount, MaxAmmo - have );
		if ( added <= 0 ) return 0;
		Ammo[ammoType] = have + added;
		return added;
	}
	public bool LaserLinks;
	public readonly List<IGameEntity> LaserLinked = new();
	public bool LinkLaserPointer( IGameEntity receiver )
	{
		if ( !LaserLinks ) return false;
		LaserLinked.Add( receiver );
		Weapons.Add( new FakeEntity( 800, "laserpointer" ) );
		return true;
	}
	public void SelectWeapon( string classname ) { Selected.Add( classname ); if ( GetWeapon( classname ) is { } w ) ActiveWeapon = w; }
	public void SetAmmo( int count, string ammoType ) => Ammo[ammoType] = count;
	public void RemoveAmmo( int count, string ammoType ) => Ammo[ammoType] = Math.Max( 0, (int)GetAmmoCount( ammoType ) - count );
	public void RemoveAllAmmo() => Ammo.Clear();
	public void StripWeapon( string classname ) => Weapons.RemoveAll( w => w.ClassName == classname );
}

/// <summary>A game world whose every wire node is one entity, owned by <see cref="GateOwner"/>.</summary>
class FakeConstraint : IGameConstraint
{
	public string Kind = "";
	public double ForceLimit;
	public string Info = "";
	public readonly List<string> Fires = new();
	public string ConstraintType => Kind;
	public void FireConstraint( string input, string param, double delay ) => Fires.Add( input + " " + param );
	public void SetConstraintKey( string key, double value ) => Fires.Add( "key " + key + " " + value );
	public bool IsValid { get; private set; } = true;
	readonly List<Action> onRemove = new();
	public void CallOnRemove( Action callback ) => onRemove.Add( callback );
	public void Remove()
	{
		if ( !IsValid ) return;
		IsValid = false;
		foreach ( var c in onRemove.ToArray() ) c();
	}
}

class FakeWorld : IGameWorld
{
	public readonly List<FakeConstraint> Made = new();
	public readonly List<FakeEntity> Spawned = new();
	public bool RefuseSpawn;
	public IGameEntity? SpawnProp( IGamePlayer? owner, Vec3 pos, Ang ang, string model, bool effect )
	{
		if ( RefuseSpawn ) return null;
		var e = new FakeEntity( 500 + Spawned.Count, "prop_physics" ) { Pos = pos, Yaw = ang.Y, Model = model, Owner = owner, Phys = new FakePhysics() };
		e.Log.Add( "spawn effect " + effect );
		Spawned.Add( e );
		Entities[e.EntIndex] = e;
		return e;
	}
	public List<GameSentClass> Sents = new();
	public HashSet<string> EntityTab = new();
	public bool SentHookOk = true, SentOk = true;
	public Dictionary<string, object?>? LastSentData;
	public IReadOnlyList<GameSentClass> SentRegistry() => Sents;
	public bool IsSpawnableEntity( string c ) => EntityTab.Contains( c );
	public bool IsValidProp( string model ) => !BadModels.Contains( model );
	public bool CanSpawnSentHook( string c, object? chip ) => SentHookOk;
	public bool CanSpawnSent( IGamePlayer? ply, string c ) => SentOk;
	public GameSentResult SpawnRegisteredSent( IGamePlayer? ply, GameSentClass sent, Vec3 pos, Ang ang, IReadOnlyDictionary<string, object?> data )
	{
		if ( sent.Name == "factoryfail" ) return new( null, "boom", null );
		LastSentData = new Dictionary<string, object?>( data );
		var e = new FakeEntity( 800 + Spawned.Count, sent.Name ) { Pos = pos, Yaw = ang.Y, Owner = ply, Phys = new FakePhysics(), SentData = LastSentData };
		Spawned.Add( e ); Entities[e.EntIndex] = e;
		return new( e, null, null );
	}
	public IGameEntity? SpawnEntityTabSent( IGamePlayer? ply, string c, Vec3 pos, Ang ang )
	{
		var e = new FakeEntity( 800 + Spawned.Count, c ) { Pos = pos, Yaw = ang.Y, Owner = ply, Phys = new FakePhysics() };
		Spawned.Add( e ); Entities[e.EntIndex] = e;
		return e;
	}
	public bool IsSeatVehicleType( string t ) => t == "Seat_Airboat";
	public IGameEntity? SpawnVehicle( IGamePlayer? owner, Vec3 pos, Ang ang, string model, string vehicleType, bool effect )
	{
		var e = new FakeEntity( 900 + Spawned.Count, "prop_vehicle_prisoner_pod" ) { Pos = pos, Yaw = ang.Y, Model = model, Owner = owner, Phys = new FakePhysics() };
		e.Log.Add( "vehicle " + vehicleType );
		Spawned.Add( e ); Entities[e.EntIndex] = e;
		return e;
	}
	public bool LimitHit;
	public readonly List<string> Limits = new(), Registered = new(), Removals = new();
	public bool CheckLimit( IGamePlayer? ply, string limit ) { Limits.Add( limit ); return !LimitHit; }
	FakeConstraint Made1( string kind, string info ) { var c = new FakeConstraint { Kind = kind, Info = info }; Made.Add( c ); return c; }
	public bool RefuseKind( string kind ) => RefuseKinds.Contains( kind );
	public HashSet<string> RefuseKinds = new();
	static string D( IGameEntity e ) => "e" + e.EntIndex;
	public IGameConstraint? CreateAxisEx( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double fl, double tl, double friction, double nc, Vec3? la )
		=> RefuseKind( "Axis" ) ? null : Made1( "Axis", $"{D( e1 )} {D( e2 )} {b1} {b2} {lp1} {lp2} fr={friction} la={la}" );
	public IGameConstraint? CreateAdvBallsocket( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double fl, double tl, Vec3 mins, Vec3 maxs, Vec3 fr, double rot, double nc )
		=> RefuseKind( "AdvBallsocket" ) ? null : Made1( "AdvBallsocket", $"{D( e1 )} {D( e2 )} {lp1} {mins} {maxs} {fr} rot={rot}" );
	public (IGameConstraint Constraint, IGameEntity? Rope)? CreateElastic( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double constant, double damping, double rd, string mat, double width, bool stretch, WireColor? color )
		=> RefuseKind( "Elastic" ) ? null : (Made1( "Elastic", $"{D( e1 )} {D( e2 )} {b1} {b2} k={constant} d={damping} rd={rd} {mat} w={width} stretch={stretch} c={color?.R}" ), null);
	public (IGameConstraint Constraint, IGameEntity? Rope)? CreateRopeEx( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double length, double add, double fl, double width, string mat, bool rigid, WireColor? color )
		=> RefuseKind( "Rope" ) ? null : (Made1( "Rope", $"{D( e1 )} {D( e2 )} {b1} {b2} len={length} add={add} {mat} w={width} rigid={rigid} c={color?.R}" ), null);
	public (IGameConstraint Constraint, IGameEntity? Rope)? CreateSlider( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double width, string mat, WireColor? color )
		=> RefuseKind( "Slider" ) ? null : (Made1( "Slider", $"{D( e1 )} {D( e2 )} {b1} {b2} w={width} {mat} c={color?.R}" ), null);
	public IGameConstraint? CreateWeldEx( IGameEntity e1, IGameEntity e2, int b1, int b2, double fl, bool nc )
		=> RefuseKind( "Weld" ) ? null : Made1( "Weld", $"{D( e1 )} {D( e2 )} {b1} {b2} fl={fl} nc={nc}" );
	public void RegisterConstraint( IGamePlayer ply, string type, IGameConstraint c, IGameEntity? rope, bool isRope, bool undo ) => Registered.Add( $"{type} rope={isRope} undo={undo}" );
	public void RemoveAllConstraints( IGameEntity ent ) => Removals.Add( "all " + ent.EntIndex );
	public void RemoveConstraintsOfType( IGameEntity ent, string type ) => Removals.Add( type + " " + ent.EntIndex );
	public readonly List<(string Name, GameEffect Data)> PlayedEffects = new();
	public HashSet<string> BlockedEffects = new();
	public bool CanEffect( string name, bool isPlay ) => !BlockedEffects.Contains( name );
	public void PlayEffect( string name, GameEffect data ) => PlayedEffects.Add( (name, data) );
	public readonly List<string> Uploads = new();
	public void RemoteUploadRequest( IGamePlayer? player, IGameEntity chip, string filepath ) => Uploads.Add( chip.EntIndex + ":" + filepath );
	public bool RefuseConstraints;
	public IGameConstraint? CreateWeld( IGameEntity e1, IGameEntity e2, int b1, int b2, double forceLimit )
	{
		if ( RefuseConstraints ) return null;
		var c = new FakeConstraint { Kind = "Weld", ForceLimit = forceLimit };
		Made.Add( c );
		return c;
	}
	public IGameConstraint? CreateAxis( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 l1, Vec3 l2, double forceLimit )
	{
		var c = new FakeConstraint { Kind = "Axis", ForceLimit = forceLimit };
		Made.Add( c );
		return c;
	}
	public IGameConstraint? CreateBallsocket( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 l, double forceLimit )
	{
		if ( RefuseKind( "Ballsocket" ) ) return null;
		var c = new FakeConstraint { Kind = "Ballsocket", ForceLimit = forceLimit };
		Made.Add( c );
		return c;
	}
	public IGameConstraint? CreateClutchSocket( IGameEntity e1, IGameEntity e2, double friction )
	{
		var c = new FakeConstraint { Kind = "Clutch", ForceLimit = friction };
		Made.Add( c );
		return c;
	}
	public (IGameConstraint Constraint, IGameEntity? Rope)? CreateRope( IGameEntity e1, IGameEntity e2, int bone2, Vec3 l1, Vec3 l2, double length, double addLength, double forceLimit, double width, string material )
	{
		var c = new FakeConstraint { Kind = "Rope", ForceLimit = addLength };
		Made.Add( c );
		return (c, null);
	}
	public IGameEntity? CreateBalloon( string model, IGamePlayer? owner, Vec3 pos, WireColor color, double force, bool indestructible )
	{
		var e = new FakeEntity( 700 + Spawned.Count, "gmod_balloon" ) { Pos = pos, Model = model, Phys = new FakePhysics() };
		Spawned.Add( e );
		Entities[e.EntIndex] = e;
		return e;
	}
	public readonly List<string> Decals = new();
	public void Decal( string name, Vec3 start, Vec3 end, IGameEntity ignore ) => Decals.Add( name );
	public IGameConstraint? CreateNoCollide( IGameEntity e1, IGameEntity e2, int b1, int b2 )
	{
		if ( RefuseKind( "NoCollide" ) ) return null;
		var c = new FakeConstraint { Kind = "NoCollide" };
		Made.Add( c );
		return c;
	}

	public readonly Dictionary<int, IGameEntity> Entities = new();
	public readonly List<IGamePlayer> Players = new();
	public IGamePlayer? GateOwner;
	public List<IGameEntity> Found = new();
	public (Vec3 A, Vec3 B, double R)? LastFind;
	public TraceData? LastTrace;
	public string? LastTraceKind;
	public TraceResult? NextTrace;
	public bool AllowTool = true, AllowPhysgun = true;
	public readonly List<string> ToolChecks = new();
	public double MaxVelocity = 4000;
	readonly Dictionary<WireNode, FakeEntity> nodes = new();

	public IGameEntity? GetEntity( int index ) => Entities.TryGetValue( index, out var e ) ? e : All.FirstOrDefault( x => x.IsValid && x.EntIndex == index );
	readonly HashSet<WireNode> attached = new();
	public void AttachWireNode( WireNode node, IGameEntity entity ) { nodes[node] = (FakeEntity)entity; attached.Add( node ); }
	/// <summary>When set, makes the entity standing behind a node (a body or box the node needs at its spawn).</summary>
	public Func<WireNode, FakeEntity?>? MakeNodeEntity;
	public IGameEntity? EntityOf( WireNode node )
	{
		if ( !nodes.TryGetValue( node, out var e ) )
			nodes[node] = e = MakeNodeEntity?.Invoke( node ) ?? new FakeEntity( 100 + nodes.Count, node is Wire.Entities.WireDevice dev ? dev.ClassName : "gmod_wire_gate" );
		if ( !attached.Contains( node ) ) e.Owner = GateOwner; // an entity the test attached keeps the owner the test gave it
		return e;
	}
	public IReadOnlyList<IGamePlayer> GetAllPlayers() => Players;
	public IReadOnlyList<IGameEntity> FindInSphere( Vec3 c, double r ) { LastFind = (c, c, r); return Found.Count > 0 ? Found : All.Where( e => e.IsValid && (e.GetPos() - c).Length <= r ).Cast<IGameEntity>().ToList(); }
	public IReadOnlyList<IGameEntity> FindInBox( Vec3 mins, Vec3 maxs ) { LastFind = (mins, maxs, 0); return Found; }
	public readonly List<(string Kind, TraceData Data)> Traces = new();
	/// <summary>When set, answers a trace first (null falls back to NextTrace / a miss).</summary>
	public Func<string, TraceData, TraceResult?>? TraceFn;
	TraceResult DoTrace( string kind, TraceData d )
	{
		LastTrace = d; LastTraceKind = kind; Traces.Add( (kind, d) );
		return TraceFn?.Invoke( kind, d ) ?? NextTrace ?? TraceResult.Miss( d );
	}
	public TraceResult TraceLine( TraceData d ) => DoTrace( "line", d );
	public TraceResult TraceHull( TraceData d ) => DoTrace( "hull", d );
	public TraceResult TraceEntity( TraceData d, IGameEntity ent ) => DoTrace( "entity " + ent.EntIndex, d );
	public Func<Vec3, bool> InWorld = _ => true;
	public bool IsInWorld( Vec3 pos ) => InWorld( pos );
	public readonly List<(string Name, int Ent, Vec3 Origin)> EntityEffects = new();
	public void Effect( string name, IGameEntity entity, Vec3 origin ) => EntityEffects.Add( (name, entity.EntIndex, origin) );
	public readonly List<int> PropSpawned = new();
	public void PropSpawnedEffect( IGameEntity entity ) => PropSpawned.Add( entity.EntIndex );
	public Func<Vec3, int> PointContentsAt { get; set; } = _ => 0;
	public int PointContents( Vec3 pos ) => PointContentsAt( pos );
	public bool CanTool( IGamePlayer p, IGameEntity e, string tool ) { ToolChecks.Add( tool ); return AllowTool; }
	public bool CanPhysgun( IGamePlayer p, IGameEntity e ) => AllowPhysgun;
	public string GetHostName() => "Wire Test Server";
	public string GetIPAddress() => "10.0.0.5:27015";
	public string GetMap() => "gm_construct";
	public int MaxPlayers() => MaxPlayersValue;
	public bool IsDedicated() => true;
	public string ActiveGamemode() => "sandbox";
	public string TeamGetName( int index ) => index == 1001 ? "Unassigned" : "Team " + index;
	public double GetAirDensity() => 2;
	public Vec3 GetGravity() => new( 0, 0, -600 );
	public double GetMaxVelocity() => MaxVelocity;
	/// <summary>Constraint groups: an entity's group is every entity in a list that contains it, else itself.</summary>
	public readonly List<List<IGameEntity>> Constraints = new();
	public IReadOnlyList<IGameEntity>? GetAllConstrainedEntities( IGameEntity ent )
	{
		if ( !ent.IsValid ) return null;
		foreach ( var g in Constraints ) if ( g.Contains( ent ) ) return g;
		return new[] { ent };
	}

	public int MaxPlayersValue = 24;
	public WireNode? NodeOf( IGameEntity entity )
	{
		foreach ( var kv in nodes ) if ( ReferenceEquals( kv.Value, entity ) ) return kv.Key;
		return null;
	}
	public List<IGameEntity> All = new();
	public IReadOnlyList<IGameEntity> GetAll() => All;
	public bool AllowProperty = true, AllowEditVariable = true, AllowName = true;
	public readonly List<string> PropertyChecks = new();
	public bool CanProperty( IGamePlayer? player, IGameEntity ent, string property ) { PropertyChecks.Add( property ); return AllowProperty; }
	public bool CanEditVariable( IGameEntity ent, IGamePlayer? player, string key, string value, string editType ) => AllowEditVariable;
	public bool WireCanName( string name, IGameEntity ent, IGamePlayer? player ) => AllowName;

	public IGamePlayer? GetPlayerByUserID( int id )
	{
		foreach ( var p in Players ) if ( p.UserID() == id ) return p;
		return null;
	}
	public readonly Dictionary<int, double> TeamScores = new();
	public double TeamGetScore( int index ) => TeamScores.TryGetValue( index, out var v ) ? v : 0;
	public WireColor TeamGetColor( int index ) => index == 1001 ? new WireColor( 255, 255, 100 ) : new WireColor( index, 2, 3 );
	public List<int> Teams = new() { 1002, 0, 1001, 1 };
	public IReadOnlyList<int> TeamGetAllTeams() => Teams;
	public bool AllowPickup = true, AllowPunt = true, AllowUse = true, AllowDamage = true, AllowDrive = true;
	public bool CanPickup( IGamePlayer p, IGameEntity e ) => AllowPickup;
	public bool CanPunt( IGamePlayer p, IGameEntity e ) => AllowPunt;
	public bool CanUse( IGamePlayer p, IGameEntity e ) => AllowUse;
	public readonly List<(string Name, Vec3 Origin)> Effects = new();
	public void Effect( string name, Vec3 origin ) => Effects.Add( (name, origin) );
	public bool AllowWireUse = true;
	public bool WireUseAllowed( IGamePlayer p, IGameEntity e, IGameEntity user ) => AllowWireUse;
	public readonly List<FakeTrigger> Triggers = new();
	public IGameTrigger? CreateTrigger( IGameEntity parent, Vec3 localOffset, Vec3 mins, Vec3 maxs )
	{
		var t = new FakeTrigger { Parent = parent, Offset = localOffset, Mins = mins, Maxs = maxs };
		Triggers.Add( t );
		return t;
	}
	public bool CanDamage( IGamePlayer p, IGameEntity e ) => AllowDamage;
	public readonly HashSet<string> BlockedCommands = new(), BlockedByHook = new(), BlockedConVars = new();
	public readonly Dictionary<string, double> Cvars = new();
	public FakeEntity? CustomProp;
	public IGameEntity? CreateCustomProp( IGamePlayer ply, IReadOnlyList<IReadOnlyList<Vec3>> convexes, byte[] meshStream, Vec3 pos, Ang ang ) => CustomProp;
	public readonly List<(string Msg, object?[] Args)> Broadcasts = new();
	public void BroadcastNet( string message, params object?[] args ) => Broadcasts.Add( (message, args) );
	public bool IsConCommandBlocked( string c ) => BlockedCommands.Contains( c );
	public bool CanConCmd( IGamePlayer p, string c ) => !BlockedByHook.Contains( c );
	public bool CanConVar( IGamePlayer p, string c ) => !BlockedConVars.Contains( c );
	public double GetCvarNumber( string n, double def ) => Cvars.TryGetValue( n, out var v ) ? v : def;
	public bool GetCvarBool( string n ) => Cvars.TryGetValue( n, out var v ) && v != 0;
	public readonly List<string> Blasts = new();
	public void BlastDamage( IGameEntity? inflictor, IGamePlayer? attacker, Vec3 origin, double radius, double damage )
		=> Blasts.Add( $"blast {inflictor?.EntIndex} {attacker?.EntIndex} {origin} {radius} {damage}" );
	public bool CanDrive( IGamePlayer p, IGameEntity e ) => AllowDrive;

	public HashSet<string> WeaponList = new() { "weapon_crowbar", "weapon_pistol", "gmod_tool" };
	public bool AllowGiveSWEP = true;
	public bool ListHasEntry( string list, string key ) => list == "Weapon" && WeaponList.Contains( key );
	public bool PlayerGiveSWEP( IGamePlayer player, string classname ) => AllowGiveSWEP;
	public List<string> AmmoTypes = new() { "Pistol", "SMG1", "Buckshot" };
	public IReadOnlyList<string> GetAmmoTypes() => AmmoTypes;

	public string GetGamemodeName() => "Sandbox";
	public string GetServerUUID() => "uuid-1234";
	public bool IsLan() => true;
	public readonly Dictionary<IGameEntity, ICapDevice> CapDevices = new();
	public bool GroupSystem;
	public ICapDevice? CapDeviceOf( IGameEntity entity ) => CapDevices.TryGetValue( entity, out var d ) ? d : null;
	public bool CapGroupSystem() => GroupSystem;
	public double GetSvGravity() => 500;
	public double GetTickInterval() => 0.015;
	public double GetAbsoluteFrameTime() => 0.02;
	public double GetMaxFrictionMass() => 2600;
	public double GetMinFrictionMass() => 6;
	public double GetMaxAngularVelocity() => 3700;
	public readonly List<(string Url, Action<string, double> Ok, Action<string> Fail)> Http = new();
	public void HttpFetch( string url, Action<string, double> onSuccess, Action<string> onError ) => Http.Add( (url, onSuccess, onError) );
	public readonly List<(IGamePlayer Ply, string Name, Action<string?> Reply)> FileRequests = new();
	public readonly List<(IGamePlayer Ply, string Name, string Data, bool Append, Action Done)> FileSends = new();
	public readonly List<(IGamePlayer Ply, string Dir, Action<IReadOnlyList<string>> Reply)> ListRequests = new();
	/// <summary>When set, SendFile finishes at once.</summary>
	public bool AutoFinishSends;
	public void RequestFile( IGamePlayer ply, string filename, Action<string?> onData ) => FileRequests.Add( (ply, filename, onData) );
	public void SendFile( IGamePlayer ply, string name, string data, bool append, Action onFinished ) { FileSends.Add( (ply, name, data, append, onFinished) ); if ( AutoFinishSends ) onFinished(); }
	public void RequestList( IGamePlayer ply, string dir, Action<IReadOnlyList<string>> onList ) => ListRequests.Add( (ply, dir, onList) );
	public bool SingleP;
	public readonly Dictionary<string, string> Files = new();
	public bool SinglePlayer() => SingleP;
	public bool FileExists( string path ) => Files.ContainsKey( path );
	public string? FileRead( string path ) => Files.TryGetValue( path, out var v ) ? v : null;
	public void FileWrite( string path, string data ) => Files[path] = data;
	public readonly List<FakeSound> Sounds = new();
	public readonly List<string> SoundPaths = new();
	public readonly List<FakeEntity> Holograms = new();
	public readonly List<(string Model, double Skin)> ModelChecks = new();
	public HashSet<string> BadModels = new();
	public IGameEntity? CreateHologram( IGamePlayer owner, Vec3 pos, Ang ang, string model )
	{
		var e = new FakeEntity( 200 + Holograms.Count, "gmod_wire_hologram" ) { Pos = pos, Yaw = ang.Y, Model = model, Owner = owner, ObbMin = new Vec3( -5, -5, -5 ), ObbMax = new Vec3( 5, 5, 5 ) };
		e.Bones.AddRange( new[] { "root", "arm" } );
		e.BoneMatrices[1] = (new Vec3( 7, 8, 9 ), new Ang( 0, 45, 0 ));
		e.Sequences.AddRange( new[] { "ref", "idle", "walk" } );
		e.PoseParams.AddRange( new[] { ("move_x", -1.0, 1.0), ("aim", 0.0, 90.0) } );
		e.BodygroupInfo.Add( ("body", 3) );
		Holograms.Add( e ); Entities[e.EntIndex] = e;
		return e;
	}
	public bool CanModel( IGamePlayer? ply, string model, double skin ) { ModelChecks.Add( (model, skin) ); return !BadModels.Contains( model ) && !(skin > 3); }
	public IGameSound? CreateSound( IGameEntity entity, string path ) { var snd = new FakeSound( entity, path ); Sounds.Add( snd ); return snd; }
	/// <summary>Paths starting with "bad" are refused; "~" is replaced by "!" (the engine rewrites paths).</summary>
	public string? SoundExists( string path, IGamePlayer? ply ) { SoundPaths.Add( path + (ply == null ? "|noply" : "") ); return path.StartsWith( "bad" ) ? null : path.Replace( '~', '!' ); }
	public double ClampSoundLevel( double level ) => level <= 0 ? 100 : System.Math.Min( level, 100 );
	public double? SoundDuration( string path ) => path == "known" ? 2.5 : null;
}

class FakeSound : IGameSound
{
	public readonly IGameEntity Entity;
	public readonly string Path;
	public readonly List<string> Log = new();
	public bool Playing;
	public double Volume = 1, Pitch = 100, Dsp, Level = 75;
	public FakeSound( IGameEntity e, string path ) { Entity = e; Path = path; }
	public void Play() { Playing = true; Log.Add( "play" ); }
	public void Stop() { Playing = false; Log.Add( "stop" ); }
	public void FadeOut( double seconds ) { Log.Add( "fade " + seconds ); }
	public void ChangeVolume( double volume, double fade ) { Volume = volume; Log.Add( $"vol {volume} {fade}" ); }
	public void ChangePitch( double pitch, double fade ) { Pitch = pitch; Log.Add( $"pitch {pitch} {fade}" ); }
	public void SetDSP( double dsp ) { Dsp = dsp; Log.Add( "dsp " + dsp ); }
	public double GetDSP() => Dsp;
	public void SetSoundLevel( double level ) { Level = level; Log.Add( "level " + level ); }
	public double GetSoundLevel() => Level;
	public double GetPitch() => Pitch;
	public double GetVolume() => Volume;
	public bool IsPlaying() => Playing;
}


class FakeTrigger : IGameTrigger
{
	public IGameEntity? Parent;
	public Vec3 Offset, Mins, Maxs;
	public bool IsValid { get; set; } = true;
	public Action<IGameEntity>? StartTouch { get; set; }
	public Action<IGameEntity>? EndTouch { get; set; }
	public void SetBounds( Vec3 mins, Vec3 maxs, Vec3 localOffset ) { Mins = mins; Maxs = maxs; Offset = localOffset; }
	public void Remove() => IsValid = false;
}
