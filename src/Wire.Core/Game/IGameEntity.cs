using System.Collections.Generic;
using Wire.Gates;

namespace Wire;

/// <summary>
/// What wire (gates now, Expression 2's entity library later) needs from a game entity: a mirror of
/// GMod's Entity metatable, named after it. Units are Source's: positions in inches, angles in
/// degrees with pitch positive downwards, x forward / y left / z up.
/// <para>
/// Contract for implementations:
/// one object per engine entity (wire compares entities by reference, like GMod's unique userdata);
/// <see cref="IWireEntity.IsValid"/> is Entity:IsValid() (false once removed, and false for the world
/// entity as in GMod); <see cref="IWireEntity.ClassName"/> is GetClass(); <see cref="IsPlayer"/> is true
/// exactly when the object also implements <see cref="IGamePlayer"/>; ToString() returns GMod's
/// tostring(ent), see <see cref="GameEntity.Tostring"/>; <see cref="ILuaTypeName.LuaTypeName"/> is type(ent).
/// Methods are only called on entities that exist (NULL is a null reference, never an IGameEntity).
/// </para>
/// </summary>
public interface IGameEntity : IWireEntity, ILuaTypeName
{
	string GetModel();
	/// <summary>The material override, "" for none.</summary>
	string GetMaterial();
	double GetSkin();
	WireColor GetColor();
	/// <summary>Entity:SetColor(Color(r, g, b, a)); components are already at most 255 (Color() clamps).</summary>
	void SetColor( WireColor color );
	/// <summary>Entity:GetRenderMode(): RENDERMODE_* (0 NORMAL ... 4 TRANSALPHA ... 10 NONE).</summary>
	int GetRenderMode();
	void SetRenderMode( int mode );
	/// <summary>Entity:GetRenderFX(): kRenderFx* (0 none ... 16 hologram, 24 pulse fast wider).</summary>
	int GetRenderFX();
	void SetRenderFX( int fx );

	Vec3 GetPos();
	Ang GetAngles();
	Vec3 GetForward();
	Vec3 GetRight();
	Vec3 GetUp();
	/// <summary>World velocity in inches per second.</summary>
	Vec3 GetVelocity();
	Vec3 LocalToWorld( Vec3 local );
	Vec3 WorldToLocal( Vec3 world );
	Ang LocalToWorldAngles( Ang local );
	Ang WorldToLocalAngles( Ang world );
	/// <summary>Eye position (players and NPCs); the origin for other entities, as in GMod.</summary>
	Vec3 EyePos();

	double BoundingRadius();
	double Health();
	/// <summary>0 not in water, 1 feet, 2 waist, 3 fully submerged.</summary>
	double WaterLevel();
	/// <summary>MOVETYPE_* (0 NONE ... 6 VPHYSICS ... 8 NOCLIP ... 11 CUSTOM).</summary>
	int GetMoveType();

	bool IsPlayer();
	bool IsNPC();
	bool IsVehicle();
	bool IsWeapon();
	bool IsWorld();
	bool IsOnGround();
	bool IsOnFire();
	bool IsPlayerHolding();

	/// <summary>Entity:GetPhysicsObject(); null stands for an invalid PhysObj.</summary>
	IGamePhysics? GetPhysicsObject();
	/// <summary>
	/// The owning player as WireLib.GetOwner / E2Lib.getOwner (or CPPIGetOwner) resolve it: the player who
	/// spawned the entity, null if none.
	/// </summary>
	IGamePlayer? GetPlayer();
	/// <summary>Vehicle:GetDriver(): null when empty, and for entities that are not vehicles.</summary>
	IGameEntity? GetDriver();
	/// <summary>Entities parented to this one.</summary>
	IReadOnlyList<IGameEntity> GetChildren();
	/// <summary>Entity:GetParent(): the entity this one is parented to, null (NULL) for none.</summary>
	IGameEntity? GetParent() => null;
	/// <summary>Entity:TakeDamage(amount, attacker, inflictor): hurts the entity (null attacker / inflictor are NULL).</summary>
	void TakeDamage( double amount, IGameEntity? attacker, IGameEntity? inflictor ) { }
	/// <summary>Entity:GetParentPhysNum(): the physics bone of the parent this entity is attached to.</summary>
	int GetParentPhysNum() => 0;
	/// <summary>ent.Constraints: the constraint entities attached to this one (invalid ones may be listed).</summary>
	IReadOnlyList<GameConstraint> GetConstraints() => System.Array.Empty<GameConstraint>();

	/// <summary>Vehicle:GetThirdPersonMode(): the driver's camera is third person.</summary>
	bool GetThirdPersonMode() => false;

	/// <summary>Entity:GetAttachments(): the model's attachments, or null (GMod returns nil without a model).</summary>
	IReadOnlyList<GameAttachment>? GetAttachments();
	/// <summary>Entity:LookupAttachment(name): the attachment id, 0 or -1 when there is none.</summary>
	int LookupAttachment( string name );
	/// <summary>Entity:GetAttachment(id): world position and angles, or null for an unknown id.</summary>
	AttachmentPose? GetAttachment( int id );

	// ---- entity.lua (E2) ----
	// Integer arguments arrive as GMod's C++ receives them: the Lua number truncated (lua_tointeger).

	/// <summary>Entity:MapCreationID(): the id of an entity the map created, -1 for anything spawned later.</summary>
	int MapCreationID();
	/// <summary>Entity:GetCreationID(): a number unique to the entity for the whole session (never reused, unlike indices).</summary>
	int GetCreationID();
	/// <summary>Entity:GetCreationTime(): CurTime() when the entity was created.</summary>
	double GetCreationTime();
	/// <summary>Entity:GetName(): the targetname, "" for none.</summary>
	string GetName();
	/// <summary>
	/// Entity:GetKeyValues(): the engine keyvalues in pairs order. Values are double, string, bool, <see cref="Vec3"/>,
	/// <see cref="Ang"/> or <see cref="IGameEntity"/>, as GMod converts them.
	/// </summary>
	IReadOnlyList<KeyValuePair<string, object>> GetKeyValues();
	/// <summary>ENT.Editable: whether the entity has editable (NetworkVar "Edit") properties.</summary>
	bool IsEditable();
	/// <summary>Entity:GetEditingData(): property name to its edit table's type (the DProperty row type, e.g. "Float").</summary>
	IReadOnlyList<KeyValuePair<string, string>> GetEditingData();
	/// <summary>Entity:SetNetworkKeyValue(key, value): true when the key exists and took the value.</summary>
	bool SetNetworkKeyValue( string key, string value );
	/// <summary>tostring(Entity:GetNetworkKeyValue(key)) (the key is lowercased), null when the key is unknown.</summary>
	string? GetNetworkKeyValue( string key );

	/// <summary>Entity:GetGroundSpeedVelocity(): the animation's ground speed velocity (zero for non-animated entities).</summary>
	Vec3 GetGroundSpeedVelocity();
	/// <summary>Entity:GetMaxHealth() (0 when unset).</summary>
	double GetMaxHealth();
	bool IsNextBot();
	bool IsRagdoll();
	/// <summary>Entity:GetMaterialType(): the MAT_* character code of the surface (MAT_DEFAULT 0... MAT_CONCRETE 67).</summary>
	int GetMaterialType();
	/// <summary>Entity:GetSubMaterial(index) with a 0-based index: the override, "" when none.</summary>
	string GetSubMaterial( int index );
	/// <summary>Entity:GetModelRadius(): null (nil) without a model.</summary>
	double? GetModelRadius();
	/// <summary>Entity:GetModelScale() (1 normally).</summary>
	double GetModelScale();
	/// <summary>Entity:GetMaterials(): the model's material paths.</summary>
	IReadOnlyList<string> GetMaterials();
	/// <summary>Entity:SetMaterial(path); "" clears the override.</summary>
	void SetMaterial( string material );
	/// <summary>Entity:SetSubMaterial(index, path) with a 0-based index; "" clears it.</summary>
	void SetSubMaterial( int index, string material );
	/// <summary>Entity:SetSkin(n).</summary>
	void SetSkin( int skin );
	/// <summary>Entity:SkinCount().</summary>
	int SkinCount();
	void SetBodygroup( int id, int value );
	/// <summary>Entity:GetBodygroup(id): the active submodel (0 for an unknown group).</summary>
	int GetBodygroup( int id );
	/// <summary>Entity:GetBodygroupName(id): "" for an unknown group.</summary>
	string GetBodygroupName( int id );
	/// <summary>Entity:GetBodygroupCount(id): the number of submodels in the group (0 for an unknown group).</summary>
	int GetBodygroupCount( int id );
	/// <summary>Entity:SetBloodColor(BLOOD_COLOR_*), -1 DONT_BLEED ... 6 ANTLION_WORKER.</summary>
	void SetBloodColor( int color );
	/// <summary>Entity:GetBloodColor(): null (nil) for entities without one.</summary>
	int? GetBloodColor();
	/// <summary>Entity:GetEffects(): the EF_* bit flags.</summary>
	int GetEffects();
	bool GetNoDraw();
	bool IsEffectActive( int effect );
	/// <summary>Entity:Fire(input, param, delay): an engine input such as a vehicle's "Lock" / "Unlock".</summary>
	void Fire( string input, string param, double delay );
	/// <summary>Entity:SetHealth(health). Hosts without health ignore it.</summary>
	void SetHealth( double health ) { }
	/// <summary>Entity:SetMaxHealth(max).</summary>
	void SetMaxHealth( double max ) { }
	/// <summary>Entity:SetNoDraw(hidden).</summary>
	void SetNoDraw( bool hidden ) { }
	/// <summary>Entity:FireBullets(bullet, suppressHostEvents): shoots the bullet table from the entity.</summary>
	void FireBullets( GameBullet bullet, bool suppressHostEvents ) { }
	/// <summary>Entity:Fire(input, param, delay, activator, caller): a Hammer input with the activator and caller (default drops them).</summary>
	void FireInput( string input, string param, double delay, IGameEntity? activator, IGameEntity? caller ) => Fire( input, param, delay );
	/// <summary>Entity:IsConstraint().</summary>
	bool IsConstraint() => false;
	/// <summary>Entity:CreatedByMap(): placed by the map rather than spawned at run time.</summary>
	bool CreatedByMap() => false;
	/// <summary>Entity:GetSpawnFlags().</summary>
	int GetSpawnFlags() => 0;
	/// <summary>WireLib.HasPorts(ent) or ent.IsWire or ent.Inputs or ent.Outputs: the entity already has wire ports.</summary>
	bool HasWirePorts() => false;
	/// <summary>Vehicle:GetPassenger(role): null when empty, and for entities that are not vehicles.</summary>
	IGameEntity? GetPassenger( int role );
	/// <summary>Vehicle.VehicleTable.Name: null when the vehicle has no VehicleTable or no Name in it.</summary>
	string? GetVehicleName();
	void SetVehicleName( string name );

	// ---- weapons and NPCs (weapon_zat, energy_pulse, weapon_staff). Default members: a host without them does nothing. ----

	/// <summary>NPC:GetNPCState(): NPC_STATE_* (0 none, 1 idle, 2 alert, 3 combat, 4 scripted, 5 playdead, 6 dead).</summary>
	int GetNPCState() => 0;
	/// <summary>NPC:SetNPCState(NPC_STATE_*).</summary>
	void SetNPCState( int state ) { }
	/// <summary>NPC:ExitScriptedSequence().</summary>
	void ExitScriptedSequence() { }
	/// <summary>NPC:StopMoving().</summary>
	void StopMoving() { }
	/// <summary>Entity:SetShouldServerRagdoll(bool): the entity leaves a server side ragdoll when it dies.</summary>
	void SetShouldServerRagdoll( bool b ) { }
	/// <summary>Entity:SetKeyValue(key, value): a Hammer keyvalue on the engine entity ("renderamt", "rendermode").</summary>
	void SetKeyValue( string key, string value ) { }

	/// <summary>Entity:OBBMins(): the local collision box minimum.</summary>
	Vec3 OBBMins();
	Vec3 OBBMaxs();
	Vec3 OBBCenter();
	/// <summary>Entity:WorldSpaceAABB(): the world axis-aligned box around the rotated collision box.</summary>
	(Vec3 Min, Vec3 Max) WorldSpaceAABB();
	/// <summary>Entity:NearestPoint(pos): the point of the collision box nearest to a world position.</summary>
	Vec3 NearestPoint( Vec3 position );
	/// <summary>Entity:Ignite(length, radius): sets the entity on fire for <paramref name="length"/> seconds.</summary>
	void Ignite( double length, double radius );
	void Extinguish();
	/// <summary>Entity:GetCollisionGroup(): COLLISION_GROUP_* (0 NONE ... 20 WORLD).</summary>
	int GetCollisionGroup();
	void SetCollisionGroup( int group );
	/// <summary>Entity:GetSolid(): SOLID_* (0 NONE ... 6 VPHYSICS).</summary>
	int GetSolid();
	bool IsSolid();
	/// <summary>Entity:GetGravity(): the gravity multiplier (0 means the default, 1).</summary>
	double GetGravity();
	/// <summary>Entity:GetGroundEntity(): what the entity stands on (the world entity for the map), null for nothing.</summary>
	IGameEntity? GetGroundEntity();
	/// <summary>
	/// duplicator.EntityModifiers.trail(ply, ent, data): a sprite trail as the sandbox trail tool makes it, or
	/// removes it when <paramref name="data"/> is null.
	/// </summary>
	void SetTrails( IGamePlayer? player, TrailData? data );

	/// <summary>Entity:GetFlexBounds(id): the flex controller's minimum and maximum (0, 0 for an unknown one).</summary>
	(double Min, double Max) GetFlexBounds( int flex );
	/// <summary>Entity:GetFlexNum(): the number of flex controllers.</summary>
	int GetFlexNum();
	/// <summary>Entity:GetFlexIDByName(name): null (nil) for an unknown name.</summary>
	int? GetFlexIDByName( string name );
	double GetFlexScale();
	/// <summary>Entity:GetFlexName(id): null (nil) for an unknown id.</summary>
	string? GetFlexName( int id );
	double GetFlexWeight( int flex );
	bool HasFlexManipulator();
	/// <summary>Entity:GetBoneCount(): the model's bones (0 without a model).</summary>
	int GetBoneCount();
	/// <summary>Entity:LookupBone(name): null (nil) for an unknown bone.</summary>
	int? LookupBone( string name );
	/// <summary>Entity:GetBoneName(index): "__INVALIDBONE__" for an index out of range, as GMod.</summary>
	string GetBoneName( int index );

	// ---- selfaware.lua (E2) ----

	/// <summary>Entity:Remove(): removes the entity (GMod deletes it at the end of the frame).</summary>
	void Remove();
	/// <summary>Entity:GetNW2String(key) without a fallback: null when the networked string was never set.</summary>
	string? GetNW2String( string key );
	/// <summary>Entity:SetNW2String(key, value).</summary>
	void SetNW2String( string key, string value );
	/// <summary>ENT.PrintName of a scripted entity ("Wire Gate"); null (nil) for engine entities such as props.</summary>
	string? GetPrintName();

	// ---- player.lua (E2) ----

	/// <summary>Entity:EyeAngles(): a player's or NPC's view angles in degrees; other entities' own angles.</summary>
	Ang EyeAngles();
	/// <summary>Player/NPC:GetShootPos(): where bullets start (a player's eye position), in world inches.</summary>
	Vec3 GetShootPos();
	/// <summary>Entity:GetPhysicsObjectNum(index): the index-th physics object (bone) of a ragdoll, 0 being the main one; null (nil) for none.</summary>
	IGamePhysics? GetPhysicsObjectNum( int index );
	/// <summary>Entity:GetPhysicsObjectCount(): the number of physics objects (bones of a ragdoll; 1 for a prop).</summary>
	int GetPhysicsObjectCount() => GetPhysicsObject() != null ? 1 : 0;
	/// <summary>Entity:TranslatePhysBoneToBone(physBone): the model bone of a physics bone, -1 for none.</summary>
	int TranslatePhysBoneToBone( int physBone ) => physBone == 0 ? 0 : -1;
	/// <summary>Entity:TranslateBoneToPhysBone(bone): the physics bone of a model bone, -1 for none.</summary>
	int TranslateBoneToPhysBone( int bone ) => bone == 0 ? 0 : -1;

	// ---- weapon.lua (E2) ----

	/// <summary>Player/NPC:GetActiveWeapon(): the weapon in hand, null (NULL) for none; null for other entities.</summary>
	IGameEntity? GetActiveWeapon();
	/// <summary>Player/NPC:GetWeapon(classname): the carried weapon of that class, null (NULL) for none.</summary>
	IGameEntity? GetWeapon( string classname );
	/// <summary>game.GetAmmoName(Weapon:GetPrimaryAmmoType()): the name of the weapon's primary ammo type, null (nil) for none.</summary>
	string? GetPrimaryAmmoType();
	/// <summary>game.GetAmmoName(Weapon:GetSecondaryAmmoType()): null (nil) for none.</summary>
	string? GetSecondaryAmmoType();
	/// <summary>Weapon:Clip1(): the rounds in the primary clip, -1 for a weapon without one.</summary>
	int Clip1();
	/// <summary>Weapon:Clip2(): the rounds in the secondary clip, -1 for a weapon without one.</summary>
	int Clip2();
	/// <summary>Weapon:GetMaxClip1(): the primary clip size in rounds, -1 for a weapon without one.</summary>
	int GetMaxClip1();
	/// <summary>Weapon:GetMaxClip2(): the secondary clip size in rounds, -1 for a weapon without one.</summary>
	int GetMaxClip2();
	/// <summary>Weapon:SetClip1(amount): sets the rounds in the primary clip (not capped at the clip size).</summary>
	void SetClip1( int amount );
	/// <summary>Weapon:SetClip2(amount).</summary>
	void SetClip2( int amount );
	/// <summary>SWEP.Mode of a gmod_tool: the selected tool's name, null (nil) when unset.</summary>
	string? GetToolMode();

	// ---- sound.lua (E2) ----

	/// <summary>Entity:EmitSound(path, level, pitch, volume); pitch and volume are null when not given (GMod defaults 100 and 1).</summary>
	void EmitSound( string path, double level, double? pitch, double? volume ) { }
	/// <summary>Entity:StopSound(name).</summary>
	void StopSound( string name ) { }

	// ---- npc.lua (E2). Default members: an engine layer without NPC control does nothing. ----

	/// <summary>NPC:SetLastPosition(pos).</summary>
	void SetLastPosition( Vec3 pos ) { }
	/// <summary>NPC:SetSchedule(sched), by the SCHED_* constant's name ("SCHED_FORCED_GO", "SCHED_NONE", ...).</summary>
	void SetSchedule( string schedule ) { }
	/// <summary>Entity:SetAngles(ang).</summary>
	void SetAngles( Ang ang ) { }
	/// <summary>Entity:SetVelocity(velocity): sets the velocity of a non-physics entity (a player's is added to).</summary>
	void SetVelocity( Vec3 velocity ) { }
	/// <summary>The teleporter's ClassSpecificActions: moves a hoverball's target height (SetZTarget / SetTargetZ / dt.TargetZ by class); other entities ignore it.</summary>
	void SetHoverTargetZ( double z ) { }
	/// <summary>NPC:Give(weaponClass): e.g. "ai_weapon_smg1".</summary>
	void NpcGive( string weaponClass ) { }
	/// <summary>NPC:GetEnemy(): null for none.</summary>
	IGameEntity? GetEnemy() => null;
	/// <summary>NPC:SetEnemy(ent).</summary>
	void SetEnemy( IGameEntity enemy ) { }
	/// <summary>NPC:AddEntityRelationship(target, disposition, priority): D_HT 1, D_FR 2, D_LI 3, D_NU 4.</summary>
	void AddEntityRelationship( IGameEntity target, int disposition, double priority ) { }
	/// <summary>NPC:AddRelationship("target D_XX priority") (target a class name or targetname).</summary>
	void AddRelationship( string input ) { }
	/// <summary>NPC:Disposition(target): 0 D_ER, 1 D_HT, 2 D_FR, 3 D_LI, 4 D_NU.</summary>
	int Disposition( IGameEntity target ) => 0;

	// ---- hologram.lua (E2). Default members: an engine layer without holograms does nothing. ----

	/// <summary>Entity:SetPos(pos).</summary>
	void SetPos( Vec3 pos ) { }
	/// <summary>Entity:SetLocalPos(pos): relative to the parent.</summary>
	void SetLocalPos( Vec3 pos ) { }
	/// <summary>Entity:SetLocalAngles(ang): relative to the parent.</summary>
	void SetLocalAngles( Ang ang ) { }
	/// <summary>Entity:Dissolve(type, magnitude).</summary>
	void Dissolve( int type, double magnitude ) { }
	/// <summary>Entity:SetSolid(solid): a SOLID_* value.</summary>
	void SetSolid( int solid ) { }
	/// <summary>
	/// Entity:SetNotSolid(bool): the FSOLID_NOT_SOLID flag. Default (GAP): SOLID_NONE for true, SOLID_VPHYSICS (6) for false; an engine layer
	/// that has the flag overrides this.
	/// </summary>
	void SetNotSolid( bool notSolid ) => SetSolid( notSolid ? 0 : 6 );
	/// <summary>Entity:GetFriction().</summary>
	double GetFriction() => 1;
	/// <summary>Entity:SetFriction(friction).</summary>
	void SetFriction( double friction ) { }
	/// <summary>Entity:GetElasticity().</summary>
	double GetElasticity() => 0;
	/// <summary>Entity:SetElasticity(elasticity).</summary>
	void SetElasticity( double elasticity ) { }
	/// <summary>Entity:GetUnFreezable().</summary>
	bool GetUnFreezable() => false;
	/// <summary>Entity:SetUnFreezable(unfreezable).</summary>
	void SetUnFreezable( bool unfreezable ) { }
	/// <summary>Entity:PhysWake(): wakes every physics object.</summary>
	void PhysWake() { }
	/// <summary>Entity:SetPersistent(persistent).</summary>
	void SetPersistent( bool persistent ) { }
	/// <summary>ent.PhysgunDisabled = disabled.</summary>
	void SetPhysgunDisabled( bool disabled ) { }
	/// <summary>Entity:SetModel(path).</summary>
	void SetModel( string model ) { }
	/// <summary>Entity:Use(activator, caller): runs the entity's use handler as if the player pressed it.</summary>
	void Use( IGamePlayer? activator, IGameEntity? caller ) { }
	/// <summary>Entity:SetParent(parent) (null unparents).</summary>
	void SetParent( IGameEntity? parent ) { }
	/// <summary>Entity:FollowBone(parent, bone); (null, 0) stops following.</summary>
	void FollowBone( IGameEntity? parent, int bone ) { }
	/// <summary>Entity:Fire("SetParentAttachmentMaintainOffset", attachment, delay).</summary>
	void SetParentAttachment( string attachment ) { }
	/// <summary>Entity:AddEffects(flags) (EF_BONEMERGE = 1, EF_BONEMERGE_FASTCULL = 128).</summary>
	void AddEffects( int flags ) { }
	/// <summary>Entity:RemoveEffects(flags).</summary>
	void RemoveEffects( int flags ) { }
	/// <summary>Entity:DrawShadow(enable).</summary>
	void DrawShadow( bool enable ) { }
	/// <summary>hologram:SetDisableShading(disable).</summary>
	void SetDisableShading( bool disable ) { }
	/// <summary>hologram:SetInvertModel(enable).</summary>
	void SetInvertModel( bool enable ) { }
	/// <summary>Entity:GetBoneMatrix(bone): the bone's world position and angles, null (nil) without one.</summary>
	(Vec3 Pos, Ang Ang)? GetBoneMatrix( int bone ) => null;
	/// <summary>Client effect wire_holograms_set_scale: the model scale per axis.</summary>
	void HoloSetScale( Vec3 scale ) { }
	/// <summary>Client effect wire_holograms_set_bone_scale: a bone's scale; bone -1 resets every bone.</summary>
	void HoloSetBoneScale( int bone, Vec3 scale ) { }
	/// <summary>Client effect wire_holograms_clip: enables (enabled set) or places (enabled null) clip number index.</summary>
	void HoloClip( int index, bool? enabled, Vec3 origin, Vec3 normal, int localEntity ) { }
	/// <summary>Client effect wire_holograms_set_visible: whether one player sees the hologram.</summary>
	void HoloSetVisible( IGamePlayer ply, bool visible ) { }
	/// <summary>Client effect wire_holograms_set_player_color: the GetPlayerColor() vector (0..1 per channel).</summary>
	void HoloSetPlayerColor( Vec3 color ) { }
	/// <summary>Entity:LookupSequence(name): -1 for none.</summary>
	int LookupSequence( string name ) => -1;
	/// <summary>Entity:ResetSequence(sequence): a name or a number.</summary>
	void ResetSequence( object sequence ) { }
	/// <summary>Entity:SetCycle / GetCycle.</summary>
	void SetCycle( double cycle ) { }
	double GetCycle() => 0;
	/// <summary>Entity:SetPlaybackRate(rate).</summary>
	void SetPlaybackRate( double rate ) { }
	/// <summary>Entity:GetSequenceList(): sequence names by index.</summary>
	IReadOnlyList<string> GetSequenceList() => System.Array.Empty<string>();
	/// <summary>Entity:SequenceDuration(): the current sequence's length in seconds.</summary>
	double SequenceDuration() => 0;
	/// <summary>Entity:GetSequenceGroundSpeed(sequence): a number or a name.</summary>
	double GetSequenceGroundSpeed( object sequence ) => 0;
	/// <summary>Entity:SetPoseParameter(name, value).</summary>
	void SetPoseParameter( string name, double value ) { }
	/// <summary>Entity:LookupPoseParameter(name): -1 for none.</summary>
	int LookupPoseParameter( string name ) => -1;
	double GetPoseParameter( int index ) => 0;
	int GetNumPoseParameters() => 0;
	string GetPoseParameterName( int index ) => "";
	/// <summary>Entity:GetPoseParameterRange(index): (min, max).</summary>
	(double Min, double Max) GetPoseParameterRange( int index ) => (0, 0);
	/// <summary>Entity:ClearPoseParameters().</summary>
	void ClearPoseParameters() { }

	// ---- custom/prop.lua (PropCore). Default members: a host without them does nothing. ----

	/// <summary>ent.DoNotDuplicate == true.</summary>
	bool GetDoNotDuplicate() => false;
	/// <summary>ent.markedNoDupeBy: the SteamID of the player who changed the dupe flag, null (nil) for none.</summary>
	string? GetMarkedNoDupeBy() => null;
	/// <summary>ent.markedNoDupeBy = steamId; ent.DoNotDuplicate = noDupe.</summary>
	void SetNoDupe( string steamId, bool noDupe ) { }
	/// <summary>Entity:SetEyeTarget(pos).</summary>
	void SetEyeTarget( Vec3 pos ) { }
	/// <summary>Entity:SetFlexWeight(flex, weight).</summary>
	void SetFlexWeight( int flex, double weight ) { }
	/// <summary>Entity:SetFlexScale(scale).</summary>
	void SetFlexScale( double scale ) { }
	/// <summary>Entity:AddCallback("PhysicsCollide", fn): the callback id (CallOnRemove names use it); the host calls <paramref name="callback"/> with the collision data.</summary>
	int AddCollisionCallback( System.Action<GameCollision> callback ) => 0;
	/// <summary>Entity:RemoveCallback("PhysicsCollide", id).</summary>
	void RemoveCollisionCallback( int id ) { }
}

/// <summary>The CollisionData table of an Entity PhysicsCollide callback (the keys E2's collision type reads).</summary>
public sealed class GameCollision
{
	public Vec3 HitPos, HitNormal, HitSpeed, OurOldVelocity, TheirOldVelocity, OurNewVelocity, TheirNewVelocity;
	public Vec3 OurOldAngularVelocity, TheirOldAngularVelocity;
	public double Speed, DeltaTime, OurSurfaceProps, TheirSurfaceProps;
	public IGameEntity? HitEntity;
	public IGamePhysics? PhysObject, HitObject;
}

/// <summary>A parameter of a sent registered through list "wire_spawnable_ents_registry": { typeId, default, description }.</summary>
public sealed record GameSentParam( string Name, string TypeId, object? Default = null, string? Description = null );

/// <summary>An entry of the "wire_spawnable_ents_registry" list; the factories are the host's (the E2 side only sees that they exist).</summary>
public sealed class GameSentClass
{
	public string Name { get; init; } = "";
	public List<GameSentParam> Params { get; init; } = new();
	public bool HasPreFactory { get; init; }
	public bool HasPostFactory { get; init; }
	/// <summary>The "Model" parameter's default, used when a data table gives an empty model.</summary>
	public string? DefaultModel => Params.Find( p => p.Name == "Model" )?.Default as string;
}

/// <summary>What PropCore.CreateSent's factory run produced: the entity, or the failure text of a factory / an internal error.</summary>
public sealed record GameSentResult( IGameEntity? Entity, string? FactoryError = null, string? InternalError = null );

/// <summary>
/// A live constraint entity handle (what constraint.Weld / constraint.NoCollide return): Remove() deletes it and
/// runs the callbacks added with <see cref="CallOnRemove"/> (ENT:CallOnRemove).
/// </summary>
public interface IGameConstraint
{
	bool IsValid { get; }
	void Remove();
	void CallOnRemove( System.Action callback );
	/// <summary>constraint.Type ("Weld", "Rope", "Elastic" ...); empty when the host does not name it.</summary>
	string ConstraintType => "";
	/// <summary>Entity:Fire(input, param, delay) on the constraint (the constraint core drives springs with it).</summary>
	void FireConstraint( string input, string param, double delay ) { }
	/// <summary>Entity:SetKeyValue(key, value) on the constraint.</summary>
	void SetConstraintKey( string key, double value ) { }
}

/// <summary>The trail tool's data table: { Color, Length, StartSize, EndSize, Material [, AttachmentID, Additive] }.</summary>
/// <summary>A constraint entity (ent.Constraints[i]): its Type ("Weld", "Rope", ...) and Ent1..Ent6 (null when unset).</summary>
public sealed class GameConstraint
{
	public string Type { get; set; } = "";
	public bool IsValid { get; set; } = true;
	public IGameEntity?[] Ents { get; set; } = new IGameEntity?[6];
	/// <summary>The live constraint behind this entry (what constraint.FindConstraints(...).Constraint is), when the host can name it.</summary>
	public IGameConstraint? Handle { get; set; }
	public GameConstraint() { }
	public GameConstraint( string type, IGameEntity? ent1, IGameEntity? ent2 ) { Type = type; Ents[0] = ent1; Ents[1] = ent2; }
}

/// <summary>The Entity:FireBullets table the turret fills in.</summary>
public sealed class GameBullet
{
	public int Num = 1;
	public Vec3 Spread;
	public double Tracer = 1;
	public string TracerName = "Tracer";
	public double Force, Damage;
	public IGameEntity? Inflictor, Attacker;
	public Vec3 Src, Dir;
	/// <summary>Callback(attacker, trace, dmginfo): called for each bullet that hits; null for none.</summary>
	public System.Action<TraceResult>? Callback;
}

/// <summary>A CTakeDamageInfo, as the entityDamage event hands it to E2 (null members are NULL / zero).</summary>
public sealed class GameDamage
{
	public long DamageType { get; set; }
	public double Damage { get; set; }
	public double MaxDamage { get; set; }
	public Vec3 Position { get; set; }
	public Vec3 Force { get; set; }
	public IGameEntity? Inflictor { get; set; }
	public IGameEntity? Attacker { get; set; }
	public IGameEntity? Weapon { get; set; }
	public int AmmoType { get; set; }
	/// <summary>CTakeDamageInfo:IsDamageType(type): any of the bits is set.</summary>
	public bool IsDamageType( long type ) => (DamageType & type) != 0;
	/// <summary>CTakeDamageInfo:IsBulletDamage (DMG_BULLET | DMG_BUCKSHOT).</summary>
	public bool IsBulletDamage() => IsDamageType( 2 | 0x40000000 );
	/// <summary>CTakeDamageInfo:IsExplosionDamage (DMG_BLAST | DMG_BLAST_SURFACE).</summary>
	public bool IsExplosionDamage() => IsDamageType( 64 | 0x8000000 );
	/// <summary>CTakeDamageInfo:IsFallDamage (DMG_FALL).</summary>
	public bool IsFallDamage() => IsDamageType( 32 );
}

public sealed record TrailData( WireColor Color, double Length, double StartSize, double EndSize, string Material, double? AttachmentID = null, bool? Additive = null );

/// <summary>One entry of PhysObj:GetFrictionSnapshot(), the keys E2 keeps.</summary>
public sealed record FrictionContact( double EnergyAbsorbed, double FrictionCoefficient, double NormalForce, Vec3 Normal, Vec3 ContactPoint );

/// <summary>One entry of Entity:GetAttachments(): { id = n, name = "..." }.</summary>
public sealed record GameAttachment( int Id, string Name );

/// <summary>Entity:GetAttachment(id): { Pos = Vector, Ang = Angle }.</summary>
public sealed record AttachmentPose( Vec3 Pos, Ang Ang );

/// <summary>GMod's Player metatable on top of <see cref="IGameEntity"/>.</summary>
public interface IGamePlayer : IGameEntity
{
	string Nick();
	string SteamID();
	bool Alive();
	double Armor();
	bool Crouching();
	double Frags();
	double Deaths();
	int Team();
	/// <summary>Seconds since the player connected.</summary>
	double TimeConnected();
	bool InVehicle();
	/// <summary>The eye pod's "UpdateEyePodState" usermessage to this player: the client then locks the view (angle, enabled, rotate90, freezePitch, freezeYaw).</summary>
	void UpdateEyePodState( Ang eyeAng, bool enabled, bool rotate90, bool freezePitch, bool freezeYaw ) { }
	/// <summary>The seat the player sits in, null if none.</summary>
	IGameEntity? GetVehicle();
	IReadOnlyList<IGameEntity> GetWeapons();
	/// <summary>Unit aim direction.</summary>
	Vec3 GetAimVector();
	/// <summary>Player:GetEyeTraceNoCursor(): a trace along the aim from the eyes (filtering the player).</summary>
	TraceResult GetEyeTraceNoCursor();
	/// <summary>Player:GetEyeTrace(): the same trace, aiming with the cursor when the player has one open.</summary>
	TraceResult GetEyeTrace() => GetEyeTraceNoCursor();
	/// <summary>Player:ChatPrint(text): a line in the player's chat.</summary>
	void ChatPrint( string text );
	/// <summary>Player:GetPlayerColor(): components in 0..1.</summary>
	Vec3 GetPlayerColor();
	void SetPlayerColor( Vec3 color );
	/// <summary>
	/// The las_receiver's link: gives the player the Wiremod "laserpointer" weapon when they have none (hook PlayerGiveSWEP permitting),
	/// sets its Receiver to <paramref name="receiver"/> and selects it; false when no such weapon exists (hosts without it keep this default).
	/// </summary>
	bool LinkLaserPointer( IGameEntity receiver ) => false;
	/// <summary>Player:GetWeaponColor(): components in 0..1.</summary>
	Vec3 GetWeaponColor();
	void SetWeaponColor( Vec3 color );

	/// <summary>Player:GetInfoNum(cvar, default): the client's convar as a number, the default when it is unset or not numeric.</summary>
	double GetInfoNum( string cvar, double def );
	/// <summary>Player:GetInfo(cvar): the client's convar as a string, null (nil) when unset.</summary>
	string? GetInfo( string cvar ) => null;
	/// <summary>Player:ConCommand(cmd): runs the console command on the player's client.</summary>
	void ConCommand( string command ) { }
	/// <summary>Player:PrintMessage(HUD_PRINT*, text): 1 notify, 2 console, 3 talk (chat), 4 centre of the screen.</summary>
	void PrintMessage( int type, string text );
	/// <summary>WireLib.AddNotify(ply, text, NOTIFY_*, duration): a hint popup (type 0 generic).</summary>
	void AddNotify( string text, int type, double duration );
	/// <summary>The "wire_expression2_print" net message: an E2 print() line in the chat.</summary>
	void E2Print( string text );
	/// <summary>
	/// The "wire_expression2_printColor" net message (chat.AddText / MsgC when <paramref name="console"/>): parts are
	/// numbers (double), strings, colours (<see cref="WireColor"/>, the bytes sent) and entities (IGameEntity, null for NULL).
	/// </summary>
	void E2PrintColor( IGamePlayer? author, bool console, IReadOnlyList<object?> parts );
	/// <summary>The "wire_expression2_set_clipboard_text" net message.</summary>
	void E2SetClipboardText( string text );
	/// <summary>The "wire_expression2_caption" net message: a closed caption for <paramref name="duration"/> seconds.</summary>
	void E2Caption( string text, double duration, bool fromPlayer );
	/// <summary>WireLib.ClientError: the "wire_clienterror" net message (shown to the player as an error).</summary>
	void WireClientError( string message );
	/// <summary>net.Start(message) ... net.Send(player): a wire client message with its arguments (bits as bool, numbers as double, strings, entities); the engine layer shows what it can.</summary>
	void WireNet( string message, params object?[] args ) { }
	/// <summary>Player:SetArmor(n).</summary>
	void SetArmor( double armor ) { }
	/// <summary>Player:CrosshairEnable() / CrosshairDisable().</summary>
	void SetCrosshair( bool enabled ) { }
	/// <summary>
	/// The pod controller's link: gives the player the Wiremod "remotecontroller" weapon when they have none (hook PlayerGiveSWEP permitting),
	/// sets its Linked pod controller and selects it; false when no such weapon exists (hosts without it keep this default).
	/// </summary>
	bool LinkRemoteController( IGameEntity podController ) => false;
	/// <summary>Player:SetMoveType(type): MOVETYPE_NONE 0, MOVETYPE_WALK 2 ...</summary>
	void SetMoveType( int moveType ) { }
	/// <summary>Player:DrawViewModel(draw).</summary>
	void DrawViewModel( bool draw ) { }
	/// <summary>Player:DrawWorldModel(draw).</summary>
	void DrawWorldModel( bool draw ) { }
	/// <summary>Player:Spectate(OBS_MODE_*).</summary>
	void Spectate( int mode ) { }
	/// <summary>Player:SetObserverMode(OBS_MODE_*): GAP, the engine layer's observer mode.</summary>
	void SetObserverMode( int mode ) { }
	/// <summary>Player:UnSpectate().</summary>
	void UnSpectate() { }
	/// <summary>Player:SpectateEntity(ent).</summary>
	void SpectateEntity( IGameEntity? ent ) { }
	/// <summary>Player:GodEnable().</summary>
	void GodEnable() { }
	/// <summary>Player:KillSilent(): GAP, a host without it falls back to Kill() (the death notice and the ragdoll are the host's).</summary>
	void KillSilent() => Kill();
	/// <summary>Player:Spawn(): the player respawns (stationary_railgun:Exit).</summary>
	void Respawn() { }
	/// <summary>Player:SetViewEntity(ent): the view is taken from the entity, null (NULL / the player) gives it back.</summary>
	void SetViewEntity( IGameEntity? view ) { }
	/// <summary>Player:KeyPressed(key): went down this tick.</summary>
	bool KeyPressed( int inKey ) => false;
	/// <summary>Player:EyeAngles().</summary>
	Ang EyeAngles() => LocalEyeAngles();
	/// <summary>Player:Kill().</summary>
	void Kill();
	/// <summary>Player:ExitVehicle().</summary>
	void ExitVehicle();
	/// <summary>Player:StripWeapons().</summary>
	void StripWeapons();

	// ---- player.lua (E2) ----

	/// <summary>Player:GetUserGroup(): "user", "admin", "superadmin" or a custom group.</summary>
	string GetUserGroup();
	/// <summary>Player:IsAdmin(): an admin or a superadmin.</summary>
	bool IsAdmin();
	bool IsSuperAdmin();
	/// <summary>Player:LocalEyeAngles(): the view angles relative to the vehicle the player sits in (EyeAngles outside one), degrees.</summary>
	Ang LocalEyeAngles();
	/// <summary>Player:GetFOV(): the current field of view in degrees.</summary>
	double GetFOV() => 75;
	/// <summary>Player:SetFOV(fov, time): changes the field of view over <paramref name="time"/> seconds.</summary>
	void SetFOV( double fov, double time ) { }
	/// <summary>Player:SetEyeAngles(ang): turns the view to the angle.</summary>
	void SetEyeAngles( Ang angles ) { }
	/// <summary>Player:SteamID64(): the 64-bit Steam id as a decimal string.</summary>
	string SteamID64();
	/// <summary>Player:AccountID(): the 32-bit Steam account id (-1 for bots).</summary>
	double AccountID();
	/// <summary>Player:UserID(): the server's id of the connection, unique for the session (Player(id) finds it).</summary>
	int UserID();
	bool FlashlightIsOn();
	/// <summary>Player:IsSpeaking(): talking over voice chat.</summary>
	bool IsSpeaking();
	bool IsBot();
	/// <summary>Player:IsTyping(): the chat box is open.</summary>
	bool IsTyping();
	/// <summary>Player:KeyDown(IN_*): the movement/action bit (IN_ATTACK 1, IN_JUMP 2, ... IN_GRENADE2 2^24) is held in the current command.</summary>
	bool KeyDown( int inKey );
	/// <summary>Player:KeyDownLast(IN_*): the bit was held in the previous command.</summary>
	bool KeyDownLast( int inKey );
	/// <summary>
	/// Player.keystate: the KEY_* / MOUSE_* button codes the player holds, as some addons record them; null (nil) when
	/// nothing records them (GMod and wire set no keystate of their own).
	/// </summary>
	IReadOnlyCollection<int>? GetKeyState();
	/// <summary>Player:Ping(): the latency in milliseconds.</summary>
	double Ping();
	bool HasGodMode();
	/// <summary>Player:CPPIGetFriends(): the prop protection friends; null when it does not return a table.</summary>
	IReadOnlyList<IGameEntity>? CPPIGetFriends();
	/// <summary>E2Lib.getSteamFriends(ply): the connected players who are this player's Steam friends; null when unknown.</summary>
	IReadOnlyList<IGameEntity>? GetSteamFriends() => null;

	// ---- weapon.lua (E2) ----

	/// <summary>Player:HasWeapon(classname).</summary>
	bool HasWeapon( string classname );
	/// <summary>Player:GetAmmoCount(name): the reserve rounds of that ammo type, 0 for an unknown type.</summary>
	double GetAmmoCount( string ammoType );
	/// <summary>
	/// Player:Give(classname, noAmmo): gives a new weapon (without its default ammo when <paramref name="noAmmo"/>);
	/// null (NULL) when the player already has one (GMod then gives its ammo only) or the class does not exist.
	/// </summary>
	IGameEntity? Give( string classname, bool noAmmo );
	/// <summary>Player:GiveAmmo(amount, type, hidePopup): the rounds actually added (capped at the type's maximum).</summary>
	int GiveAmmo( int amount, string ammoType, bool hidePopUp );
	/// <summary>Player:SelectWeapon(classname): switches to the carried weapon of that class, if any.</summary>
	void SelectWeapon( string classname );
	/// <summary>Player:SetAmmo(count, type): the reserve rounds of that type.</summary>
	void SetAmmo( int count, string ammoType );
	/// <summary>Player:RemoveAmmo(count, type): takes up to <paramref name="count"/> reserve rounds.</summary>
	void RemoveAmmo( int count, string ammoType );
	/// <summary>Player:RemoveAllAmmo(): empties every reserve.</summary>
	void RemoveAllAmmo();
	/// <summary>Player:StripWeapon(classname): removes the carried weapon of that class, if any.</summary>
	void StripWeapon( string classname );

	// ---- weapon_zat / energy_pulse / weapon_gdo ----

	/// <summary>Player:Freeze(bool): the player cannot move.</summary>
	void Freeze( bool freeze ) { }
	/// <summary>Player:SetWalkSpeed(speed) / SetRunSpeed(speed): what GAMEMODE:SetPlayerSpeed calls.</summary>
	void SetWalkSpeed( double speed ) { }
	void SetRunSpeed( double speed ) { }
	/// <summary>Player:SetJumpPower(power).</summary>
	void SetJumpPower( double power ) { }
	/// <summary>Player:GetViewEntity(): the entity the player looks through, null for the player itself.</summary>
	IGameEntity? GetViewEntity() => null;
}

/// <summary>GMod's CUserCmd (E2 type usercmd): the player's input for one command. Compares by reference, as the userdata.</summary>
public sealed class GameUserCmd
{
	/// <summary>CUserCmd:GetMouseX() / GetMouseY(): the mouse movement this command, in raw counts.</summary>
	public double MouseX { get; set; }
	public double MouseY { get; set; }
	/// <summary>CUserCmd:GetForwardMove() / GetSideMove() / GetUpMove(): the wished speeds in inches per second (side positive to the right).</summary>
	public double ForwardMove { get; init; }
	public double SideMove { get; init; }
	public double UpMove { get; init; }
}

/// <summary>GMod's CMoveData (E2 type movedata): the movement being simulated. Compares by reference, as the userdata.</summary>
public sealed class GameMoveData
{
	/// <summary>CMoveData:GetForwardSpeed() / GetSideSpeed() / GetUpSpeed(): the wished speeds in inches per second.</summary>
	public double ForwardSpeed { get; init; }
	public double SideSpeed { get; init; }
	public double UpSpeed { get; init; }
	/// <summary>CMoveData:GetMaxSpeed(): the speed cap in inches per second.</summary>
	public double MaxSpeed { get; init; }
	/// <summary>CMoveData:GetMoveAngles(): the angles the movement is relative to, degrees.</summary>
	public Ang MoveAngles { get; init; }
}

/// <summary>
/// GMod's PhysObj. Masses in kg, positions in inches, forces as GMod passes them (ApplyForceCenter is
/// an impulse in kg*in/s), angular velocity as a local-space vector in degrees per second
/// (x roll, y pitch, z yaw axis).
/// </summary>
public interface IGamePhysics
{
	bool IsValid { get; }
	Vec3 GetPos();
	Ang GetAngles();
	Vec3 GetVelocity();
	void SetVelocity( Vec3 velocity );
	/// <summary>PhysObj:SetPos(pos).</summary>
	void SetPos( Vec3 pos ) { }
	/// <summary>PhysObj:SetAngles(ang).</summary>
	void SetAngles( Ang ang ) { }
	/// <summary>PhysObj:Sleep().</summary>
	void Sleep() { }
	/// <summary>PhysObj:EnableDrag(enable).</summary>
	void EnableDrag( bool enable ) { }
	/// <summary>PhysObj:SetInertia(inertia).</summary>
	void SetInertia( Vec3 inertia ) { }
	/// <summary>PhysObj:SetAngleVelocityInstantaneous(v).</summary>
	void SetAngleVelocityInstantaneous( Vec3 angVel ) => SetAngleVelocity( angVel );
	/// <summary>PhysObj:GetMaterial().</summary>
	string GetMaterial() => "";
	/// <summary>PhysObj:SetMaterial(material).</summary>
	void SetMaterial( string material ) { }
	Vec3 GetAngleVelocity();
	void SetAngleVelocity( Vec3 angVel );
	void ApplyForceCenter( Vec3 force );
	void ApplyForceOffset( Vec3 force, Vec3 position );
	double GetMass();
	void SetMass( double mass );
	/// <summary>Local center of mass.</summary>
	Vec3 GetMassCenter();
	/// <summary>Principal moments of inertia (local).</summary>
	Vec3 GetInertia();
	/// <summary>False when frozen.</summary>
	/// <summary>PhysObj:IsMotionEnabled().</summary>
	bool IsMotionEnabled() => IsMoveable();
	/// <summary>PhysObj:LocalToWorldVector(v): rotates a direction into world space (derived from LocalToWorld, so exact for rigid transforms).</summary>
	Vec3 LocalToWorldVector( Vec3 v ) => LocalToWorld( v ) - LocalToWorld( Vec3.Zero );
	/// <summary>PhysObj:WorldToLocalVector(v).</summary>
	Vec3 WorldToLocalVector( Vec3 v ) => WorldToLocal( v ) - WorldToLocal( Vec3.Zero );
	/// <summary>
	/// PhysObj:CalculateVelocityOffset(force, position): the (linear, angular) velocity change the object would get from the force
	/// applied at the world position. Linear is force / mass; angular is the torque about the mass centre through the inverse inertia, in
	/// degrees per second (the engine's own routine is not exposed, so this is the textbook rigid-body equivalent).
	/// </summary>
	(Vec3 Linear, Vec3 Angular) CalculateVelocityOffset( Vec3 force, Vec3 position )
	{
		var mass = GetMass();
		var linear = mass > 0 ? force / mass : Vec3.Zero;
		var com = LocalToWorld( GetMassCenter() );
		var torque = WorldToLocalVector( (position - com).Cross( force ) );
		var inv = GetInvInertia();
		var local = new Vec3( torque.X * inv.X, torque.Y * inv.Y, torque.Z * inv.Z ) * (180 / System.Math.PI);
		return (linear, LocalToWorldVector( local ));
	}
	bool IsMoveable();
	Vec3 LocalToWorld( Vec3 local );
	Vec3 WorldToLocal( Vec3 world );
	/// <summary>PhysObj:GetVelocityAtPoint(worldPos): the velocity of the body at a world point.</summary>
	Vec3 GetVelocityAtPoint( Vec3 world );
	/// <summary>PhysObj:GetVolume(): null (nil) when the body has no volume.</summary>
	double? GetVolume();
	/// <summary>PhysObj:GetSurfaceArea(): null (nil) when unknown.</summary>
	double? GetSurfaceArea();
	/// <summary>PhysObj:GetStress(): the first result, the stress from other objects.</summary>
	double GetStress();
	/// <summary>PhysObj:GetFrictionSnapshot(): the current contacts.</summary>
	IReadOnlyList<FrictionContact> GetFrictionSnapshot();
	/// <summary>PhysObj:Wake(): wakes the body from sleep.</summary>
	void Wake() { }
	/// <summary>PhysObj:EnableMotion(enable): false freezes the body in place.</summary>
	void EnableMotion( bool enable ) { }
	/// <summary>PhysObj:SetVelocityInstantaneous(v): sets the velocity at once, bypassing the solver's damping.</summary>
	void SetVelocityInstantaneous( Vec3 velocity ) => SetVelocity( velocity );
	/// <summary>PhysObj:SetBuoyancyRatio(ratio).</summary>
	void SetBuoyancyRatio( double ratio ) { }
	bool IsAsleep();
	bool IsGravityEnabled();
	bool IsPenetrating();
	/// <summary>PhysObj:GetAABB(): the local box of the collision mesh, null (nil) when it has none.</summary>
	(Vec3 Min, Vec3 Max)? GetAABB();
	/// <summary>PhysObj:GetInvInertia(): 1 / the principal moments (0 for an infinite moment).</summary>
	Vec3 GetInvInertia();
	/// <summary>PhysObj:AddAngleVelocity(v): adds a local angular velocity in degrees per second.</summary>
	void AddAngleVelocity( Vec3 angVel );
	/// <summary>PhysObj:EnableCollisions(enable).</summary>
	void EnableCollisions( bool enable ) { }
	/// <summary>PhysObj:EnableGravity(enable).</summary>
	void EnableGravity( bool enable ) { }
	/// <summary>PhysObj:GetEntity(): the entity the body belongs to; null (NULL) when unknown.</summary>
	IGameEntity? GetEntity() => null;
	/// <summary>PhysObj:GetIndex(): the index in <see cref="IGameEntity.GetPhysicsObjectNum"/>.</summary>
	int GetIndex() => 0;
	/// <summary>PhysObj:AlignAngles(from, to): the angles that carry this body's orientation, measured against <paramref name="from"/>, onto <paramref name="to"/>.</summary>
	Ang AlignAngles( Ang from, Ang to )
	{
		var (_, local) = SourceMath.WorldToLocal( Vec3.Zero, GetAngles(), Vec3.Zero, from );
		return SourceMath.LocalToWorld( Vec3.Zero, local, Vec3.Zero, to ).Ang;
	}
}

/// <summary>Helpers implementations share.</summary>
public static class GameEntity
{
	/// <summary>type(ent) in GMod: "Player", "Weapon", "NPC", "Vehicle" or "Entity".</summary>
	public static string LuaTypeOf( IGameEntity e )
		=> e.IsPlayer() ? "Player" : e.IsWeapon() ? "Weapon" : e.IsNPC() ? "NPC" : e.IsVehicle() ? "Vehicle" : "Entity";

	/// <summary>tostring(ent): "Player [1][Nick]", "Entity [42][prop_physics]" ("Weapon", "NPC", "Vehicle" alike).</summary>
	public static string Tostring( IGameEntity e )
		=> $"{LuaTypeOf( e )} [{e.EntIndex}][{(e is IGamePlayer p ? p.Nick() : e.ClassName)}]";
}

/// <summary>
/// game.GetWorld() / Entity(0) where the engine hands out no world entity: IsValid() false, IsWorld() true,
/// tostring "Entity [0][worldspawn]", and GMod's "nothing" from every other getter. Distinct from NULL (a
/// null reference), as the world is in GMod. Setters do nothing.
/// </summary>
public sealed class GameWorldEntity : IGameEntity
{
	public static readonly GameWorldEntity Instance = new();
	GameWorldEntity() { }

	public bool IsValid => false;
	public int EntIndex => 0;
	public string ClassName => "worldspawn";
	public string LuaTypeName => "Entity";
	public override string ToString() => "Entity [0][worldspawn]";

	public string GetModel() => "";
	public string GetMaterial() => "";
	public double GetSkin() => 0;
	public WireColor GetColor() => new( 255, 255, 255 );
	public void SetColor( WireColor color ) { }
	public int GetRenderMode() => 0;
	public void SetRenderMode( int mode ) { }
	public int GetRenderFX() => 0;
	public void SetRenderFX( int fx ) { }
	public Vec3 GetPos() => Vec3.Zero;
	public Ang GetAngles() => Ang.Zero;
	public Vec3 GetForward() => new( 1, 0, 0 );
	public Vec3 GetRight() => new( 0, -1, 0 );
	public Vec3 GetUp() => new( 0, 0, 1 );
	public Vec3 GetVelocity() => Vec3.Zero;
	public Vec3 LocalToWorld( Vec3 local ) => local;
	public Vec3 WorldToLocal( Vec3 world ) => world;
	public Ang LocalToWorldAngles( Ang local ) => local;
	public Ang WorldToLocalAngles( Ang world ) => world;
	public Vec3 EyePos() => Vec3.Zero;
	public double BoundingRadius() => 0;
	public double Health() => 0;
	public double WaterLevel() => 0;
	public int GetMoveType() => 7; // MOVETYPE_PUSH, as worldspawn
	public bool IsPlayer() => false;
	public bool IsNPC() => false;
	public bool IsVehicle() => false;
	public bool IsWeapon() => false;
	public bool IsWorld() => true;
	public bool IsOnGround() => false;
	public bool IsOnFire() => false;
	public bool IsPlayerHolding() => false;
	public IGamePhysics? GetPhysicsObject() => null;
	public IGamePlayer? GetPlayer() => null;
	public IGameEntity? GetDriver() => null;
	public IReadOnlyList<IGameEntity> GetChildren() => System.Array.Empty<IGameEntity>();
	public IReadOnlyList<GameAttachment>? GetAttachments() => null;
	public int LookupAttachment( string name ) => -1;
	public AttachmentPose? GetAttachment( int id ) => null;
	public int MapCreationID() => -1;
	public int GetCreationID() => 0;
	public double GetCreationTime() => 0;
	public string GetName() => "";
	public IReadOnlyList<KeyValuePair<string, object>> GetKeyValues() => System.Array.Empty<KeyValuePair<string, object>>();
	public bool IsEditable() => false;
	public IReadOnlyList<KeyValuePair<string, string>> GetEditingData() => System.Array.Empty<KeyValuePair<string, string>>();
	public bool SetNetworkKeyValue( string key, string value ) => false;
	public string? GetNetworkKeyValue( string key ) => null;
	public Vec3 GetGroundSpeedVelocity() => Vec3.Zero;
	public double GetMaxHealth() => 0;
	public bool IsNextBot() => false;
	public bool IsRagdoll() => false;
	public int GetMaterialType() => 0;
	public string GetSubMaterial( int index ) => "";
	public double? GetModelRadius() => null;
	public double GetModelScale() => 1;
	public IReadOnlyList<string> GetMaterials() => System.Array.Empty<string>();
	public void SetMaterial( string material ) { }
	public void SetSubMaterial( int index, string material ) { }
	public void SetSkin( int skin ) { }
	public int SkinCount() => 0;
	public void SetBodygroup( int id, int value ) { }
	public int GetBodygroup( int id ) => 0;
	public string GetBodygroupName( int id ) => "";
	public int GetBodygroupCount( int id ) => 0;
	public void SetBloodColor( int color ) { }
	public int? GetBloodColor() => null;
	public int GetEffects() => 0;
	public bool GetNoDraw() => false;
	public bool IsEffectActive( int effect ) => false;
	public void Fire( string input, string param, double delay ) { }
	public IGameEntity? GetPassenger( int role ) => null;
	public string? GetVehicleName() => null;
	public void SetVehicleName( string name ) { }
	public Vec3 OBBMins() => Vec3.Zero;
	public Vec3 OBBMaxs() => Vec3.Zero;
	public Vec3 OBBCenter() => Vec3.Zero;
	public (Vec3 Min, Vec3 Max) WorldSpaceAABB() => (Vec3.Zero, Vec3.Zero);
	public Vec3 NearestPoint( Vec3 position ) => Vec3.Zero;
	public void Ignite( double length, double radius ) { }
	public void Extinguish() { }
	public int GetCollisionGroup() => 0;
	public void SetCollisionGroup( int group ) { }
	public int GetSolid() => 1; // SOLID_BSP
	public bool IsSolid() => true;
	public double GetGravity() => 0;
	public IGameEntity? GetGroundEntity() => null;
	public void SetTrails( IGamePlayer? player, TrailData? data ) { }
	public (double Min, double Max) GetFlexBounds( int flex ) => (0, 0);
	public int GetFlexNum() => 0;
	public int? GetFlexIDByName( string name ) => null;
	public double GetFlexScale() => 1;
	public string? GetFlexName( int id ) => null;
	public double GetFlexWeight( int flex ) => 0;
	public bool HasFlexManipulator() => false;
	public int GetBoneCount() => 0;
	public int? LookupBone( string name ) => null;
	public string GetBoneName( int index ) => "__INVALIDBONE__";
	/// <summary>Removing the world does nothing.</summary>
	public void Remove() { }
	/// <summary>No networked strings are kept on the shared sentinel.</summary>
	public string? GetNW2String( string key ) => null;
	public void SetNW2String( string key, string value ) { }
	public string? GetPrintName() => null;
	public Ang EyeAngles() => Ang.Zero;
	public Vec3 GetShootPos() => Vec3.Zero;
	public IGamePhysics? GetPhysicsObjectNum( int index ) => null;
	public IGameEntity? GetActiveWeapon() => null;
	public IGameEntity? GetWeapon( string classname ) => null;
	public string? GetPrimaryAmmoType() => null;
	public string? GetSecondaryAmmoType() => null;
	public int Clip1() => -1;
	public int Clip2() => -1;
	public int GetMaxClip1() => -1;
	public int GetMaxClip2() => -1;
	public void SetClip1( int amount ) { }
	public void SetClip2( int amount ) { }
	public string? GetToolMode() => null;
}

/// <summary>What a camera controller tells the clients of the players it shows the camera to.</summary>
public sealed class GameCameraState
{
	public bool ParentLocal, AutoMove, FreeMove, LocalMove, AllowZoom, AutoUnclip, AutoUnclipIgnoreWater, DrawPlayer, DrawParent, UnRoll;
	public Vec3 Position;
	public Ang Angle;
	public double Distance, MaxDistance;
	public IGameEntity? Parent;
}


/// <summary>GPULib.GPU.GetInfo's monitor description: the screen's local offset, rotation and resolution scale.</summary>
public sealed record GameMonitorInfo( Vec3 Offset, Ang Rot, double RS );
