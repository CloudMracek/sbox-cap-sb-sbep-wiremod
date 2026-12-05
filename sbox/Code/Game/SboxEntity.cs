using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.Movement;
using Sandbox.Npcs;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// A GMod entity over a GameObject: one instance per object, made by <see cref="SboxGameWorld"/>.
/// S&amp;box has no entity classes, indices or MOVETYPE_*; where a GMod getter has no S&amp;box source it is
/// approximated as noted on the member, and where there is nothing at all it reads GMod's "nothing"
/// value (0, false, "" or NULL).
/// </summary>
partial class SboxEntity : IGameEntity
{
	public readonly GameObject Go;
	protected readonly SboxGameWorld World;
	SboxPhysics phys;

	public SboxEntity( SboxGameWorld world, GameObject go, int index )
	{
		World = world;
		Go = go;
		EntIndex = index;
		creationTime = world.Clock();
	}

	public bool IsValid => Go.IsValid();

	/// <summary>Approximate: a per-world counter in order of first use (S&amp;box has no entity indices).</summary>
	public int EntIndex { get; }

	/// <summary>
	/// Approximate GetClass(): the class of a map entity (MapLoader), "player" for players, "gmod_wire_gate" for gates, "prop_physics" for props,
	/// the weapon class for weapons (see SboxGameWorld), otherwise the GameObject's name.
	/// </summary>
	public string ClassName
	{
		get
		{
			if ( !IsValid ) return "";
			if ( Get<MapEntity>() is { } map ) return map.ClassName;
			if ( Get<Player>() != null ) return "player";
			if ( Get<GateEntity>() != null ) return "gmod_wire_gate";
			if ( Get<DeviceEntity>() is { } dev ) return dev.ClassKey;
			if ( Get<Prop>() != null ) return "prop_physics";
			if ( Get<BaseCombatWeapon>() != null ) return SboxGameWorld.WeaponClass( Go );
			return Go.Name;
		}
	}

	public string LuaTypeName => GameEntity.LuaTypeOf( this );
	public override string ToString() => GameEntity.Tostring( this );

	protected T Get<T>() where T : class => Go.IsValid() ? Go.GetComponent<T>() : null;
	ModelRenderer Renderer => Get<ModelRenderer>();

	// ---- model and appearance ----

	/// <summary>
	/// The path SetModel was given; otherwise the renderer's model, with a converted model named by its original GMod path
	/// (gmod/models/x.vmdl -> models/x.mdl), so Lua that compares GetModel() against .mdl names sees what it would in GMod.
	/// </summary>
	public string GetModel()
	{
		var rp = Renderer?.Model?.ResourcePath;
		if ( rp == null ) return "";
		if ( gmodModel != null && string.Equals( Wire.Menu.AssetManifest.Resolve( gmodModel ) ?? gmodModel, rp, StringComparison.OrdinalIgnoreCase ) ) return gmodModel;
		return Wire.Menu.AssetManifest.Original( rp ) ?? rp;
	}
	/// <summary>The material override's path ("" when none, as GMod's GetMaterial without SetMaterial).</summary>
	public string GetMaterial() => Renderer?.MaterialOverride?.ResourcePath ?? "";
	/// <summary>The index of the renderer's material group, S&amp;box's equivalent of a skin.</summary>
	public double GetSkin()
	{
		var r = Renderer;
		if ( r?.Model == null || string.IsNullOrEmpty( r.MaterialGroup ) ) return 0;
		return Math.Max( 0, r.Model.GetMaterialGroupIndex( r.MaterialGroup ) );
	}
	/// <summary>The renderer tint in 0..255.</summary>
	public WireColor GetColor()
	{
		var c = Renderer?.Tint ?? Color.White;
		return new WireColor( Math.Round( c.r * 255.0 ), Math.Round( c.g * 255.0 ), Math.Round( c.b * 255.0 ), Math.Round( c.a * 255.0 ) );
	}
	/// <summary>Sets the renderer tint; components are clamped to 0..255 (Source stores bytes).</summary>
	public void SetColor( WireColor c )
	{
		if ( Renderer is not { } r ) return;
		static float B( double v ) => (float)(Math.Clamp( double.IsNaN( v ) ? 0 : v, 0, 255 ) / 255);
		r.Tint = new Color( B( c.R ), B( c.G ), B( c.B ), B( c.A ) );
	}
	/// <summary>S&amp;box has no render modes or render FX: the last value set is remembered and reported.</summary>
	int renderMode, renderFX;
	public int GetRenderMode() => renderMode;
	public void SetRenderMode( int mode ) => renderMode = mode;
	public int GetRenderFX() => renderFX;
	public void SetRenderFX( int fx ) => renderFX = fx;

	// ---- transform ----

	public Vec3 GetPos() => IsValid ? ToW( Pose( Go ).Position ) : Vec3.Zero;
	public Ang GetAngles() => IsValid ? ToW( Pose( Go ).Rotation ) : Ang.Zero;
	public Vec3 GetForward() => IsValid ? ToW( Pose( Go ).Rotation.Forward ) : Vec3.Zero;
	public Vec3 GetRight() => IsValid ? ToW( Pose( Go ).Rotation.Right ) : Vec3.Zero;
	public Vec3 GetUp() => IsValid ? ToW( Pose( Go ).Rotation.Up ) : Vec3.Zero;

	public virtual Vec3 GetVelocity()
	{
		var rb = Get<Rigidbody>();
		return rb != null ? ToW( rb.Velocity ) : Vec3.Zero;
	}

	public Vec3 LocalToWorld( Vec3 l ) => IsValid ? ToW( Pose( Go ).PointToWorld( ToS( l ) ) ) : Vec3.Zero;
	public Vec3 WorldToLocal( Vec3 w ) => IsValid ? ToW( Pose( Go ).PointToLocal( ToS( w ) ) ) : Vec3.Zero;
	public Ang LocalToWorldAngles( Ang l ) => IsValid ? ToW( Pose( Go ).Rotation * Rot( l ) ) : Ang.Zero;
	public Ang WorldToLocalAngles( Ang w ) => IsValid ? ToW( Pose( Go ).Rotation.Inverse * Rot( w ) ) : Ang.Zero;
	/// <summary>Non-players: the origin (GMod's EyePos is the origin for most entities).</summary>
	public virtual Vec3 EyePos() => GetPos();

	// ---- state ----

	/// <summary>Half the diagonal of the model bounds, scaled: the radius of the box's enclosing sphere.</summary>
	public virtual double BoundingRadius()
	{
		var r = Renderer;
		if ( r?.Model == null ) return 0;
		var size = r.Model.Bounds.Size * Go.WorldScale;
		return size.Length * 0.5;
	}

	/// <summary>Player, NPC or Prop health; 0 for anything else (GMod's default max health is 0 too).</summary>
	public virtual double Health()
	{
		if ( Get<BaseNpc>() is { } npc ) return npc.Health;
		if ( Get<Prop>() is { } prop ) return prop.Health;
		return 0;
	}

	/// <summary>Approximate: S&amp;box has no water level for props, so they read 0 (dry).</summary>
	public virtual double WaterLevel() => 0;

	/// <summary>Approximate MOVETYPE_*: VPHYSICS (6) for moving rigidbodies, NONE (0) otherwise.</summary>
	public virtual int GetMoveType() => Get<Rigidbody>() is { MotionEnabled: true } ? 6 : 0;

	public virtual bool IsPlayer() => false;
	public bool IsNPC() => Get<BaseNpc>() != null;
	/// <summary>Anything that can be sat in (a chair or a vehicle seat).</summary>
	public bool IsVehicle() => Get<ISitTarget>() != null;
	public bool IsWeapon() => Get<BaseSandboxWeapon>() != null;
	/// <summary>The map is not handed out as an entity, so nothing is the world (it would be invalid anyway).</summary>
	public bool IsWorld() => false;
	public virtual bool IsOnGround() => false;
	/// <summary>The sandbox gamemode's own test: a FireDamage component in the object's hierarchy.</summary>
	public bool IsOnFire() => IsValid && Go.GetComponentInChildren<FireDamage>( true ).IsValid();
	/// <summary>Physgun holds, as reported by the gamemode's IPhysgunEvent and tracked by the world.</summary>
	public bool IsPlayerHolding() => World.IsHeld( Go );

	// ---- related entities ----

	public IGamePhysics GetPhysicsObject()
	{
		var rb = Get<Rigidbody>();
		if ( rb == null ) return null;
		return phys ??= new SboxPhysics( rb, this );
	}

	/// <summary>The sandbox gamemode's Ownable owner, as a player.</summary>
	public IGamePlayer GetPlayer()
	{
		if ( !IsValid ) return null;
		var conn = Go.Root.GetComponent<Ownable>()?.Owner;
		return conn == null ? null : World.Wrap( Player.FindForConnection( conn )?.GameObject ) as IGamePlayer;
	}

	/// <summary>The player sitting in this seat.</summary>
	public IGameEntity GetDriver()
	{
		if ( Get<ISitTarget>() is not BaseChair chair ) return null;
		return World.Wrap( chair.GetOccupant()?.GameObject );
	}

	public IReadOnlyList<IGameEntity> GetChildren()
		=> IsValid ? Go.Children.Select( World.Wrap ).Where( e => e != null ).ToList() : new List<IGameEntity>();

	/// <summary>The parent entity: the nearest ancestor object that is an entity of its own (null for the scene root).</summary>
	public IGameEntity GetParent()
		=> IsValid && Go.Parent.IsValid() && Go.Parent is not Scene ? World.Wrap( Go.Parent ) : null;

	/// <summary>
	/// Approximate Entity:TakeDamage: hands a DamageInfo to every IDamageable of the object; the attacker is the
	/// object of <paramref name="attacker"/> and the weapon slot carries the inflictor (S&amp;box has no inflictor).
	/// </summary>
	public void TakeDamage( double amount, IGameEntity attacker, IGameEntity inflictor )
	{
		if ( !IsValid ) return;
		var info = new DamageInfo
		{
			Damage = (float)amount,
			Attacker = (attacker as SboxEntity)?.Go,
			Weapon = (inflictor as SboxEntity)?.Go,
		};
		foreach ( var d in Go.GetComponentsInChildren<Component.IDamageable>() ) d.OnDamage( info );
	}

	/// <summary>S&amp;box has no physics-bone parenting: always the main body.</summary>
	public int GetParentPhysNum() => 0;

	/// <summary>Joint components touching this entity, as constraints (see SboxGameWorld.ConstraintsOf).</summary>
	public IReadOnlyList<GameConstraint> GetConstraints()
		=> IsValid ? World.ConstraintsOf( Go ) : new List<GameConstraint>();

	// ---- attachments ----

	/// <summary>The model's attachments, numbered from 1 in model order as GMod does.</summary>
	public IReadOnlyList<GameAttachment> GetAttachments()
	{
		var all = Renderer?.Model?.Attachments?.All;
		if ( all == null ) return null;
		return all.Select( ( a, i ) => new GameAttachment( i + 1, a.Name ) ).ToList();
	}

	public int LookupAttachment( string name )
	{
		var list = GetAttachments();
		if ( list == null ) return -1;
		foreach ( var a in list ) if ( a.Name == name ) return a.Id;
		return -1;
	}

	public AttachmentPose GetAttachment( int id )
	{
		var list = GetAttachments();
		if ( list == null || id < 1 || id > list.Count ) return null;
		var name = list[id - 1].Name;
		Transform? world;
		if ( Get<SkinnedModelRenderer>() is { } skinned ) world = skinned.GetAttachment( name, true );
		else if ( Renderer.Model.Attachments.GetTransform( name ) is { } local ) world = Go.WorldTransform.ToWorld( local );
		else world = null;
		if ( world is not { } t ) return null;
		return new AttachmentPose( ToW( t.Position ), ToW( t.Rotation ) );
	}

	// ---- entity.lua (E2) ----

	/// <summary>Nothing is created by the map as GMod knows it: every object reads "spawned later" (-1).</summary>
	public int MapCreationID() => -1;
	/// <summary>The wire index: also never reused within a session, which is what GetCreationID promises.</summary>
	public int GetCreationID() => EntIndex;
	/// <summary>Approximate: the wire clock when wire first saw this object, not when it was created.</summary>
	public double GetCreationTime() => creationTime;
	readonly double creationTime;
	public string GetName() => !IsValid ? "" : Get<MapEntity>() is { } map ? map.Data.TargetName : Go.Name;

	/// <summary>No Source keyvalues or NetworkVar editing in S&amp;box: nothing to list, nothing editable.</summary>
	/// <summary>A map entity's datadesc keyfields (<see cref="Wire.Gmod.MapEntities.GetKeyValues"/>); none for anything else.</summary>
	public IReadOnlyList<KeyValuePair<string, object>> GetKeyValues()
		=> Get<MapEntity>() is { } map ? Wire.Gmod.MapEntities.GetKeyValues( map.Data ) : Array.Empty<KeyValuePair<string, object>>();
	public bool IsEditable() => false;
	public IReadOnlyList<KeyValuePair<string, string>> GetEditingData() => Array.Empty<KeyValuePair<string, string>>();
	public bool SetNetworkKeyValue( string key, string value ) => false;
	public string GetNetworkKeyValue( string key ) => null;

	/// <summary>NPC sequence ground speed: S&amp;box has no sequences with movement, so zero.</summary>
	public Vec3 GetGroundSpeedVelocity() => Vec3.Zero;
	public virtual double GetMaxHealth() => 0;
	public bool IsNextBot() => false;
	/// <summary>A ragdoll is an object simulated bone by bone (ModelPhysics).</summary>
	public bool IsRagdoll() => Get<ModelPhysics>() != null;
	/// <summary>S&amp;box surfaces have no MAT_* code: 0.</summary>
	public int GetMaterialType() => 0;

	static string NoExt( string path )
	{
		if ( string.IsNullOrEmpty( path ) ) return "";
		int dot = path.LastIndexOf( '.' );
		return dot > path.LastIndexOf( '/' ) ? path.Substring( 0, dot ) : path;
	}

	/// <summary>GMod material paths have no extension; S&amp;box wants the .vmat file. null when it does not load.</summary>
	static Material LoadMaterial( string path )
	{
		if ( string.IsNullOrEmpty( path ) ) return null;
		return Material.Load( path.EndsWith( ".vmat", StringComparison.OrdinalIgnoreCase ) ? path : path + ".vmat" );
	}

	/// <summary>The per-slot material override, by 0-based slot as GMod numbers sub-materials.</summary>
	public string GetSubMaterial( int index )
	{
		var r = Renderer;
		if ( r == null || index < 0 || index >= r.Materials.Count ) return "";
		return NoExt( r.Materials.GetOverride( index )?.ResourcePath );
	}
	public void SetSubMaterial( int index, string material )
	{
		var r = Renderer;
		if ( r == null || index < 0 || index >= r.Materials.Count ) return;
		r.Materials.SetOverride( index, LoadMaterial( material ) );
	}
	/// <summary>The whole-model override; "" (or a path that does not load) clears it.</summary>
	public void SetMaterial( string material )
	{
		if ( Renderer is { } r ) r.MaterialOverride = LoadMaterial( material );
	}
	/// <summary>Half the diagonal of the unscaled model bounds.</summary>
	public double? GetModelRadius() => Renderer?.Model is { } m ? m.Bounds.Size.Length * 0.5 : null;
	/// <summary>S&amp;box scale is per axis; GMod's model scale is uniform, so the x scale.</summary>
	public double GetModelScale() => IsValid ? Go.LocalScale.x : 1;
	public IReadOnlyList<string> GetMaterials()
	{
		var r = Renderer;
		if ( r == null ) return Array.Empty<string>();
		var list = new List<string>();
		for ( int i = 0; i < r.Materials.Count; i++ ) list.Add( NoExt( r.Materials.GetOriginal( i )?.ResourcePath ) );
		return list;
	}

	/// <summary>Skins are material groups.</summary>
	public void SetSkin( int skin )
	{
		if ( Renderer is not { Model: { } m } r || skin < 0 || skin >= m.MaterialGroupCount ) return;
		r.MaterialGroup = m.GetMaterialGroupName( skin );
	}
	public int SkinCount() => Renderer?.Model?.MaterialGroupCount ?? 0;

	/// <summary>Bodygroups are the model's body parts, numbered from 0 as in GMod.</summary>
	Model.BodyPart Part( int id )
	{
		var parts = Renderer?.Model?.Parts;
		if ( parts == null || id < 0 || id >= parts.Count ) return null;
		return parts.All[id];
	}
	public void SetBodygroup( int id, int value )
	{
		if ( Part( id ) is { } p && value >= 0 && value < p.Choices.Count ) Renderer.SetBodyGroup( id, value );
	}
	public int GetBodygroup( int id ) => Part( id ) != null ? Renderer.GetBodyGroup( id ) : 0;
	public string GetBodygroupName( int id ) => Part( id )?.Name ?? "";
	public int GetBodygroupCount( int id ) => Part( id )?.Choices.Count ?? 0;

	/// <summary>No blood in S&amp;box: remembered; players and NPCs start as BLOOD_COLOR_RED (0), others have none.</summary>
	int? bloodColor;
	public void SetBloodColor( int color ) => bloodColor = color;
	public int? GetBloodColor() => bloodColor ?? (IsPlayer() || IsNPC() ? 0 : null);

	/// <summary>The only EF_* with an S&amp;box source is EF_NODRAW (32): a disabled renderer.</summary>
	public int GetEffects() => GetNoDraw() ? 32 : 0;
	public bool GetNoDraw() => Renderer is { Enabled: false };
	public bool IsEffectActive( int effect ) => (GetEffects() & effect) != 0;

	/// <summary>No Source inputs in S&amp;box (e.g. a seat's Lock/Unlock): ignored.</summary>
	public void Fire( string input, string param, double delay ) { }
	/// <summary>Seats hold one player, the driver (role 0).</summary>
	public IGameEntity GetPassenger( int role ) => role == 0 ? GetDriver() : null;
	/// <summary>No VehicleTable: seats start with their GameObject name, which setVehicleName then replaces.</summary>
	string vehicleName;
	public string GetVehicleName() => IsVehicle() ? vehicleName ?? Go.Name : null;
	public void SetVehicleName( string name ) => vehicleName = name;

	BBox LocalBounds => Renderer?.Model is { } m ? m.Bounds : default;
	/// <summary>The model bounds scaled by the object's scale (Source's OBB follows the model scale).</summary>
	public virtual Vec3 OBBMins() => IsValid ? ToW( LocalBounds.Mins * Go.WorldScale ) : Vec3.Zero;
	public virtual Vec3 OBBMaxs() => IsValid ? ToW( LocalBounds.Maxs * Go.WorldScale ) : Vec3.Zero;
	public virtual Vec3 OBBCenter() => IsValid ? ToW( LocalBounds.Center * Go.WorldScale ) : Vec3.Zero;
	/// <summary>The physics world bounds, else the renderer's.</summary>
	public (Vec3 Min, Vec3 Max) WorldSpaceAABB()
	{
		if ( !IsValid ) return (Vec3.Zero, Vec3.Zero);
		BBox b;
		if ( Get<Rigidbody>() is { } rb ) b = rb.GetWorldBounds();
		else if ( Renderer is { } r ) b = r.Bounds;
		else { var p = GetPos(); return (p, p); }
		return (ToW( b.Mins ), ToW( b.Maxs ));
	}
	/// <summary>The closest point on any of the object's colliders; the origin without colliders.</summary>
	public Vec3 NearestPoint( Vec3 position )
	{
		if ( !IsValid ) return Vec3.Zero;
		var target = ToS( position );
		Vector3? best = null;
		foreach ( var c in Go.GetComponentsInChildren<Collider>() )
		{
			var p = c.FindClosestPoint( target );
			if ( best == null || p.Distance( target ) < best.Value.Distance( target ) ) best = p;
		}
		return best is { } b ? ToW( b ) : GetPos();
	}

	/// <summary>
	/// As the sandbox gamemode's Inspector "Ignite": Prop.Ignite, else the engine fire prefab parented to the
	/// object. Approximate: the fire burns until put out (no length) and has no radius.
	/// </summary>
	public void Ignite( double length, double radius )
	{
		if ( !IsValid || IsOnFire() ) return;
		if ( Get<Prop>() is { IsOnFire: false } prop ) { prop.Ignite(); return; }
		var prefab = ResourceLibrary.Get<PrefabFile>( "/prefabs/engine/ignite.prefab" );
		if ( prefab == null ) return;
		var fire = GameObject.Clone( prefab, new CloneConfig { Parent = Go, Transform = global::Transform.Zero, StartEnabled = true } );
		if ( !fire.IsValid() ) return;
		fire.RunEvent<ParticleModelEmitter>( x => x.Target = Go );
		if ( fire.Network.Active ) fire.Network.Refresh( fire );
	}
	/// <summary>As the Inspector "Extinguish": every FireDamage object under it is destroyed.</summary>
	public void Extinguish()
	{
		if ( !IsValid ) return;
		foreach ( var fire in Go.GetComponentsInChildren<FireDamage>( true ).ToArray() )
		{
			if ( !fire.IsValid() ) continue;
			var fo = fire.GameObject;
			fo.Destroy();
			if ( Go.Network.Active ) Go.Network.Refresh( fo );
		}
	}

	/// <summary>No COLLISION_GROUP_* in S&amp;box (collision rules are tag based): remembered, 0 (NONE) by default.</summary>
	int collisionGroup;
	public int GetCollisionGroup() => collisionGroup;
	public void SetCollisionGroup( int group ) => collisionGroup = group;
	/// <summary>SOLID_VPHYSICS (6) with a collider, SOLID_NONE (0) without.</summary>
	public int GetSolid() => IsValid && Go.GetComponentInChildren<Collider>() != null ? 6 : 0;
	/// <summary>Solid when some collider is not a trigger.</summary>
	public bool IsSolid() => IsValid && Go.GetComponentsInChildren<Collider>().Any( c => !c.IsTrigger );
	/// <summary>The rigidbody's gravity scale; GMod's 0 ("default") when it is the default 1 or there is no body.</summary>
	public double GetGravity() => Get<Rigidbody>() is { } rb && rb.GravityScale != 1 ? rb.GravityScale : 0;
	public virtual IGameEntity GetGroundEntity() => null;
	/// <summary>No trail renderer is set up from E2: ignored.</summary>
	public void SetTrails( IGamePlayer player, TrailData data ) { }

	/// <summary>Flexes are the model's morphs, weighted 0..1.</summary>
	public (double Min, double Max) GetFlexBounds( int flex ) => (0, 1);
	public int GetFlexNum() => Renderer?.Model?.MorphCount ?? 0;
	public int? GetFlexIDByName( string name )
	{
		int n = GetFlexNum();
		for ( int i = 0; i < n; i++ ) if ( Renderer.Model.GetMorphName( i ) == name ) return i;
		return null;
	}
	public double GetFlexScale() => 1;
	public string GetFlexName( int id ) => id >= 0 && id < GetFlexNum() ? Renderer.Model.GetMorphName( id ) : null;
	public double GetFlexWeight( int flex )
		=> flex >= 0 && flex < GetFlexNum() && Get<SkinnedModelRenderer>() is { } sk ? sk.Morphs.Get( Renderer.Model.GetMorphName( flex ) ) : 0;
	/// <summary>Nothing in wire sets flex weights, so there is never a manipulator.</summary>
	public bool HasFlexManipulator() => false;
	public int GetBoneCount() => Renderer?.Model?.Bones?.AllBones?.Count ?? 0;
	public int? LookupBone( string name )
	{
		var bones = Renderer?.Model?.Bones;
		return bones != null && bones.HasBone( name ) ? bones.GetBone( name ).Index : null;
	}
	public string GetBoneName( int index )
	{
		var all = Renderer?.Model?.Bones?.AllBones;
		return all != null && index >= 0 && index < all.Count ? all[index].Name : "__INVALIDBONE__";
	}

	// ---- selfaware.lua ----

	/// <summary>Entity:Remove(): destroys the GameObject (its WireEntity removes the wire node).</summary>
	public void Remove()
	{
		if ( Go.IsValid() ) Go.Destroy();
	}

	/// <summary>Approximate Entity:Dissolve: S&amp;box has no dissolver, so the object is destroyed (the stargate iris / kawoosh use it).</summary>
	public void Dissolve( int type, double magnitude ) { if ( Go.IsValid() && !IsPlayer() ) Go.Destroy(); }

	readonly Dictionary<string, string> nw2 = new();

	/// <summary>
	/// Approximate GetNW2String / SetNW2String: kept on this wrapper on the host, not networked to clients
	/// (nothing client-side reads them in this addon).
	/// </summary>
	public string GetNW2String( string key ) => nw2.TryGetValue( key, out var v ) ? v : null;
	public void SetNW2String( string key, string value ) => nw2[key] = value;

	/// <summary>ENT.PrintName: "Wire Gate" for gates; props and other plain objects have none, like engine entities.</summary>
	public string GetPrintName() => Get<GateEntity>() != null ? "Wire Gate" : Get<DeviceEntity>()?.Device?.PrintName;

	/// <summary>Non-players: the object's angles (GMod's EyeAngles for most entities).</summary>
	public virtual Ang EyeAngles() => GetAngles();
	/// <summary>Non-players: the eye position, i.e. the origin; S&amp;box NPCs expose no muzzle / eye point.</summary>
	public virtual Vec3 GetShootPos() => EyePos();

	/// <summary>
	/// Approximate GetPhysicsObjectNum: one physics object per entity (its Rigidbody, index 0). Multi-body
	/// ModelPhysics ragdolls are not split into bones.
	/// </summary>
	public IGamePhysics GetPhysicsObjectNum( int index ) => index == 0 ? GetPhysicsObject() : null;

	// ---- weapon.lua ----

	/// <summary>NPCs: a CombatNpc's weapon (the only NPC kind that carries one); null for other entities.</summary>
	public virtual IGameEntity GetActiveWeapon() => World.Wrap( Get<Sandbox.Npcs.BaseCombatNpc>()?.Weapon?.GameObject );
	/// <summary>NPCs carry at most their one weapon.</summary>
	public virtual IGameEntity GetWeapon( string classname )
		=> GetActiveWeapon() is { } w && w.ClassName == classname ? w : null;

	BaseCombatWeapon Weapon => Get<BaseCombatWeapon>();
	public string GetPrimaryAmmoType() => Weapon?.PrimaryAmmoType?.ResourceName;
	public string GetSecondaryAmmoType() => Weapon?.SecondaryAmmoType?.ResourceName;
	public int Clip1() => Weapon?.Clip1 ?? -1;
	public int Clip2() => Weapon?.Clip2 ?? -1;
	public int GetMaxClip1() => Weapon?.PrimaryClipSize ?? -1;
	public int GetMaxClip2() => Weapon?.SecondaryClipSize ?? -1;
	public void SetClip1( int amount ) { if ( Weapon is { } w ) w.Clip1 = amount; }
	public void SetClip2( int amount ) { if ( Weapon is { } w ) w.Clip2 = amount; }
	/// <summary>The tool gun's enabled ToolMode, by type name (the name Toolgun.SetToolMode takes).</summary>
	public string GetToolMode() => Get<Toolgun>()?.GetCurrentMode()?.GetType().Name;

	// ---- npc.lua ----
	// S&box NPCs are components with schedules the NPC itself picks, not Source AI with forceable SCHED_* enums, so
	// the NPC functions are approximated as noted per member.

	BaseNpc NpcC => Get<BaseNpc>();
	Vector3 lastPosition;

	public void SetLastPosition( Vec3 pos ) => lastPosition = ToS( pos );

	/// <summary>
	/// SCHED_FORCED_GO / _GO_RUN: the navigation layer walks / runs to the last position; SCHED_NONE: stops it.
	/// Approximate: the attack schedules (SCHED_MELEE_ATTACK1, SCHED_RANGE_ATTACK1) have no S&amp;box counterpart (NPCs
	/// choose to attack from their own schedules) and do nothing.
	/// </summary>
	public void SetSchedule( string schedule )
	{
		var nav = NpcC?.Movement;
		if ( nav == null ) return;
		switch ( schedule )
		{
			case "SCHED_FORCED_GO": nav.MoveTo( lastPosition, 10f, nav.WalkSpeed ); break;
			case "SCHED_FORCED_GO_RUN": nav.MoveTo( lastPosition, 10f, nav.RunSpeed ); break;
			case "SCHED_NONE": nav.Stop(); break;
		}
	}

	public void SetAngles( Ang ang ) { if ( IsValid ) Go.WorldRotation = Rot( ang ); }
	/// <summary>Entity:SetVelocity: sets the body's velocity (GMod adds it to a player's; players are moved by their controller here, so only bodies are handled).</summary>
	public void SetVelocity( Vec3 velocity ) { if ( IsValid && Get<Rigidbody>() is { } rb ) rb.Velocity = ToS( velocity ); }

	/// <summary>
	/// NPC:Give: S&amp;box CombatNpcs carry one weapon from their WeaponChoices prefabs; the weapon is not swapped
	/// at runtime here, so this does nothing (the E2 side has already removed the old one).
	/// </summary>
	public void NpcGive( string weaponClass ) { }

	/// <summary>Approximate GetEnemy: the nearest hostile the NPC's senses currently see (SensesLayer.Nearest).</summary>
	public IGameEntity GetEnemy()
	{
		var npc = NpcC;
		var near = npc?.Senses?.FindNearestVisible( Sandbox.Npcs.Disposition.Hostile );
		if ( !near.IsValid() || npc.GetDisposition( near ) != Sandbox.Npcs.Disposition.Hostile ) return null;
		return World.Wrap( near );
	}

	/// <summary>Approximate SetEnemy: marks the entity hostile to the NPC (its schedules then pick it).</summary>
	public void SetEnemy( IGameEntity enemy )
	{
		if ( NpcC is { } npc && enemy is SboxEntity e ) npc.SetRelationship( e.Go, Sandbox.Npcs.Disposition.Hostile );
	}

	static Sandbox.Npcs.Disposition FromD( int d ) => d switch
	{
		1 => Sandbox.Npcs.Disposition.Hostile,
		2 => Sandbox.Npcs.Disposition.Fearful,
		3 => Sandbox.Npcs.Disposition.Friendly,
		_ => Sandbox.Npcs.Disposition.Neutral,
	};

	/// <summary>D_HT / D_FR / D_LI / D_NU map onto Hostile / Fearful / Friendly / Neutral; GMod's priority is kept as is.</summary>
	public void AddEntityRelationship( IGameEntity target, int disposition, double priority )
	{
		if ( NpcC is { } npc && target is SboxEntity e ) npc.SetRelationship( e.Go, FromD( disposition ), (int)priority );
	}

	/// <summary>
	/// NPC:AddRelationship("class D_XX priority") sets a relation toward a whole class; S&amp;box relationships are per
	/// entity or per faction, so it is applied to every current entity of that class instead (later spawns are not covered).
	/// </summary>
	public void AddRelationship( string input )
	{
		var parts = input.Split( ' ' );
		if ( parts.Length != 3 || NpcC is not { } npc ) return;
		int d = parts[1] switch { "D_HT" => 1, "D_FR" => 2, "D_LI" => 3, "D_NU" => 4, _ => 0 };
		int.TryParse( parts[2], out var prior );
		foreach ( var e in ((IGameWorld)World).FindByClass( parts[0] ) )
			if ( e is SboxEntity se ) npc.SetRelationship( se.Go, FromD( d ), prior );
	}

	public int Disposition( IGameEntity target )
	{
		if ( NpcC is not { } npc || target is not SboxEntity e ) return 0;
		return npc.GetDisposition( e.Go ) switch
		{
			Sandbox.Npcs.Disposition.Hostile => 1,
			Sandbox.Npcs.Disposition.Fearful => 2,
			Sandbox.Npcs.Disposition.Friendly => 3,
			_ => 4,
		};
	}
}

/// <summary>
/// A GMod player over the sandbox gamemode's <see cref="Player"/>. Approximations:
/// - Alive: players are destroyed on death, so a valid player is alive while its health is above 0.
/// - Team: S&amp;box has no teams; everyone is TEAM_UNASSIGNED (1001), as in GMod's sandbox.
/// - Frags / Deaths: the gamemode's PlayerData Kills / Deaths. Armor: Player.Armour.
/// - TimeConnected: from the connection's ConnectionTime (Connection.Time is always 0).
/// - WaterLevel: 3 (submerged) while swimming, otherwise 0; S&amp;box has no partial levels for players.
/// - GetMoveType: NOCLIP (8) while noclipping, WALK (2) otherwise.
/// - Usergroup: the host is "superadmin", connections with the gamemode's "admin" permission "admin", else "user".
/// - Keys: the connection's input actions (KeyDown); IN_LEFT / IN_RIGHT / IN_ZOOM have no action and read up.
///   Raw button state (GetKeyState) is not sent by S&amp;box clients, so keyPressed(string) is always 0.
/// - IsSpeaking: the Voice component is playing something. IsTyping: no chatbox state, always false.
/// - UserID: a per-world counter handed out per connection.
/// - God mode: the gamemode's PlayerData.IsGodMode.
/// </summary>
sealed class SboxPlayer : SboxEntity, IGamePlayer
{
	public SboxPlayer( SboxGameWorld world, GameObject go, int index ) : base( world, go, index ) { }

	Player P => Get<Player>();
	PlayerController C => P?.Controller;
	Connection Conn => Go.IsValid() ? Go.Network.Owner : null;

	public override bool IsPlayer() => true;
	public override double Health() => P?.Health ?? 0;
	public override Vec3 GetVelocity() => C != null ? ToW( C.Velocity ) : Vec3.Zero;
	public override Vec3 EyePos() => P != null ? ToW( P.EyeTransform.Position ) : GetPos();
	public override double WaterLevel() => C is { IsSwimming: true } ? 3 : 0;
	public override int GetMoveType() => P is { IsNoclipping: true } ? 8 : 2;
	public override bool IsOnGround() => C?.IsOnGround ?? false;
	/// <summary>
	/// A Source player's OBB is its movement hull (CBasePlayer collision bounds: VEC_HULL_MIN/MAX, VEC_DUCK_HULL_* while ducked), not a model's
	/// bounds; the player's renderer sits on a child object, so the model bounds of the root read zero and every box test (the event horizon's
	/// trigger, ents.FindInBox users) saw a point at the feet. Here: the controller's body box, which S&amp;box moves and traces the player with.
	/// </summary>
	BBox Hull => C is { } c ? c.BodyBox() : default;
	public override Vec3 OBBMins() => IsValid ? ToW( Hull.Mins * Go.WorldScale ) : Vec3.Zero;
	public override Vec3 OBBMaxs() => IsValid ? ToW( Hull.Maxs * Go.WorldScale ) : Vec3.Zero;
	public override Vec3 OBBCenter() => IsValid ? ToW( Hull.Center * Go.WorldScale ) : Vec3.Zero;
	public override double BoundingRadius() => IsValid ? (Hull.Size * Go.WorldScale).Length * 0.5 : 0;

	public string Nick() => Conn?.DisplayName ?? "";

	/// <summary>The legacy "STEAM_0:Y:Z" form GMod returns, from the 64-bit id.</summary>
	public string SteamID()
	{
		if ( Conn == null ) return "";
		ulong id = Conn.SteamId.ValueUnsigned;
		if ( id < 76561197960265728UL ) return "STEAM_ID_PENDING";
		ulong account = id - 76561197960265728UL;
		return $"STEAM_0:{account & 1}:{account >> 1}";
	}

	public bool Alive() => P is { Health: > 0 };
	public double Armor() => P?.Armour ?? 0;
	public bool Crouching() => C?.IsDucking ?? false;
	public double Frags() => P?.PlayerData?.Kills ?? 0;
	public double Deaths() => P?.PlayerData?.Deaths ?? 0;
	public int Team() => SboxGameWorld.TeamUnassigned;
	public double TimeConnected() => Conn == null ? 0 : Math.Max( 0, (DateTimeOffset.UtcNow - Conn.ConnectionTime).TotalSeconds );

	ISitTarget Seat => Go.IsValid() ? Go.GetComponentInParent<ISitTarget>( false ) : null;
	public bool InVehicle() => Seat != null;
	public IGameEntity GetVehicle() => World.Wrap( (Seat as Component)?.GameObject );

	PlayerInventory Inventory => Go.IsValid() ? Go.GetComponentInChildren<PlayerInventory>( true ) : null;
	public override IGameEntity GetActiveWeapon() => World.Wrap( Inventory?.ActiveWeapon?.GameObject );
	public IReadOnlyList<IGameEntity> GetWeapons()
		=> Inventory?.Weapons.Select( x => World.Wrap( x.GameObject ) ).Where( e => e != null ).ToList() ?? new List<IGameEntity>();

	public Vec3 GetAimVector() => P != null ? ToW( P.EyeTransform.Rotation.Forward ) : GetForward();

	/// <summary>A 32768-unit line from the eyes along the aim, ignoring the player (util.GetPlayerTrace).</summary>
	public TraceResult GetEyeTraceNoCursor()
	{
		var start = EyePos();
		var end = start + GetAimVector() * 32768;
		return World.TraceLine( new TraceData { Start = start, EndPos = end, Filter = new IGameEntity[] { this } } );
	}

	/// <summary>No chat channel to a single player yet: logged.</summary>
	public void ChatPrint( string text ) => Log.Info( $"[{Nick()}] {text}" );

	/// <summary>No player/weapon colour in S&amp;box: remembered per wrapper, GMod's default (0.24, 0.34, 0.41) otherwise.</summary>
	Vec3 playerColor = new( 0.24, 0.34, 0.41 ), weaponColor = new( 0.3, 1.8, 2.1 );
	public Vec3 GetPlayerColor() => playerColor;
	public void SetPlayerColor( Vec3 c ) => playerColor = c;
	public Vec3 GetWeaponColor() => weaponColor;
	public void SetWeaponColor( Vec3 c ) => weaponColor = c;

	/// <summary>No client convars: every Player:GetInfoNum gives its default.</summary>
	public double GetInfoNum( string cvar, double def ) => def;
	/// <summary>No client convars: GetInfo is nil, so convar() reads "" and the whitelists are empty.</summary>
	public string GetInfo( string cvar ) => null;
	/// <summary>
	/// Player:ConCommand cannot run a command on the client from the server addon: dropped. (wire_expression2_concmd
	/// is a client convar that reads 0 here anyway, so concmd() never reaches this.)
	/// </summary>
	public void ConCommand( string command ) { }

	/// <summary>No HUD channels to a single player yet: logged with the HUD_PRINT* type.</summary>
	public void PrintMessage( int type, string text ) => Log.Info( $"[{Nick()}:{type}] {text}" );
	public void AddNotify( string text, int type, double duration ) => Log.Info( $"[{Nick()} hint {duration:0.##}s] {text}" );
	public void E2Print( string text ) => ChatPrint( text );
	public void E2PrintColor( IGamePlayer author, bool console, IReadOnlyList<object> parts )
		=> Log.Info( $"[{Nick()}{(console ? " console" : "")}] " + string.Concat( parts.Select( p => p switch
		{
			double d => Lua.Num( d ),
			string str => str,
			IGameEntity e => e is IGamePlayer pl ? pl.Nick() : e.ToString(),
			_ => "",
		} ) ) );
	public void E2SetClipboardText( string text ) => Log.Info( $"[{Nick()} clipboard] {text}" );
	public void E2Caption( string text, double duration, bool fromPlayer ) => Log.Info( $"[{Nick()} caption {duration:0.##}s] {text}" );
	public void WireClientError( string message ) => Log.Warning( $"[{Nick()} wire error] {message}" );

	public override double GetMaxHealth() => P?.MaxHealth ?? 0;
	/// <summary>The object the controller stands on; the map is the world entity.</summary>
	public override IGameEntity GetGroundEntity()
	{
		if ( C is not { IsOnGround: true } c ) return null;
		return World.Wrap( c.GroundObject ) ?? GameWorldEntity.Instance;
	}

	/// <summary>Approximate: lethal damage through Player.OnDamage (KillSelf is internal), so god mode and spawn protection still apply.</summary>
	public void Kill()
	{
		if ( P is { } p ) p.OnDamage( new DamageInfo { Damage = float.MaxValue, Attacker = p.GameObject } );
	}
	/// <summary>Seats are BaseChairs: ejected to the chair's exit point. Other seat kinds are left alone.</summary>
	public void ExitVehicle()
	{
		if ( Seat is BaseChair chair && C != null ) chair.Eject( C );
	}
	public void StripWeapons()
	{
		if ( Inventory is not { } inv ) return;
		foreach ( var w in inv.Weapons.ToList() ) inv.Remove( w );
	}

	// ---- player.lua ----

	public override Ang EyeAngles() => P != null ? ToW( P.EyeTransform.Rotation ) : GetAngles();
	public override Vec3 GetShootPos() => EyePos();
	/// <summary>Sets the controller's eye angles (roll is dropped, as the controller keeps pitch and yaw).</summary>
	public void SetEyeAngles( Ang angles ) { if ( C != null ) C.EyeAngles = ToS( angles ); }

	public string GetUserGroup() => IsSuperAdmin() ? "superadmin" : Permissions.Has( Conn, Permissions.Admin ) ? "admin" : "user";
	public bool IsAdmin() => Permissions.Has( Conn, Permissions.Admin );
	public bool IsSuperAdmin() => Conn is { IsHost: true };

	/// <summary>The eye angles relative to the seat while seated, the world eye angles otherwise.</summary>
	public Ang LocalEyeAngles() => (Seat as Component)?.GameObject is { } seat && World.Wrap( seat ) is { } veh ? veh.WorldToLocalAngles( EyeAngles() ) : EyeAngles();

	public string SteamID64() => Conn == null ? "" : Conn.SteamId.ValueUnsigned.ToString();
	public double AccountID() => Conn == null ? -1 : (double)(Conn.SteamId.ValueUnsigned & 0xFFFFFFFFUL);
	public int UserID() => World.UserIdOf( Conn );
	public bool FlashlightIsOn() => Go.IsValid() && Go.GetComponentInChildren<PlayerFlashlight>( true ) is { IsOn: true };
	public bool IsSpeaking() => Go.IsValid() && Go.GetComponentInChildren<Voice>( true ) is { } v && v.Amplitude > 0;
	public bool IsBot() => Conn == null;
	public bool IsTyping() => false;

	/// <summary>IN_* bits to the Sandbox gamemode's input actions.</summary>
	static string ActionOf( int inKey ) => inKey switch
	{
		1 => "attack1", 2 => "Jump", 4 => "Duck", 8 => "Forward", 16 => "Backward", 32 => "Use", 512 => "Left",
		1024 => "Right", 2048 => "attack2", 8192 => "Reload", 65536 => "Score", 131072 => "Run", 262144 => "Walk",
		_ => null,
	};

	public bool KeyDown( int inKey ) => Conn != null && ActionOf( inKey ) is { } a && Conn.Down( a );
	/// <summary>Held in the previous command: down now and not pressed this tick, or released this tick.</summary>
	public bool KeyDownLast( int inKey ) => Conn != null && ActionOf( inKey ) is { } a && ((Conn.Down( a ) && !Conn.Pressed( a )) || Conn.Released( a ));
	public IReadOnlyCollection<int> GetKeyState() => null;
	public double Ping() => Conn?.Ping ?? 0;
	public bool HasGodMode() => P?.PlayerData is { IsGodMode: true };
	/// <summary>No CPPI prop protection in S&amp;box.</summary>
	public IReadOnlyList<IGameEntity> CPPIGetFriends() => null;

	// ---- weapon.lua ----

	BaseCombatWeapon FindWeapon( string classname )
		=> Inventory?.Weapons.FirstOrDefault( w => w.IsValid() && SboxGameWorld.WeaponClass( w.GameObject ) == classname );

	public override IGameEntity GetWeapon( string classname ) => World.Wrap( FindWeapon( classname )?.GameObject );
	public bool HasWeapon( string classname ) => FindWeapon( classname ) != null;

	public double GetAmmoCount( string ammoType )
		=> Inventory is { } inv && SboxGameWorld.AmmoType( ammoType ) is { } t ? inv.GetAmmo( t ) : 0;

	/// <summary>
	/// PlayerInventory.Pickup of the class's prefab. Approximate noAmmo: S&amp;box weapons carry no separate
	/// default reserve, so the new weapon's clips are emptied instead. A class already carried is still picked
	/// up (S&amp;box donates its ammo, as GMod does) and gives NULL.
	/// </summary>
	public IGameEntity Give( string classname, bool noAmmo )
	{
		if ( Inventory is not { } inv || !SboxGameWorld.WeaponPrefabs().TryGetValue( classname, out var path ) ) return null;
		bool had = FindWeapon( classname ) != null;
		if ( !inv.Pickup( path, true ) || had ) return null;
		var weapon = FindWeapon( classname );
		if ( weapon == null ) return null;
		if ( noAmmo )
		{
			if ( weapon.Clip1 > 0 ) weapon.Clip1 = 0;
			if ( weapon.Clip2 > 0 ) weapon.Clip2 = 0;
		}
		return World.Wrap( weapon.GameObject );
	}

	/// <summary>hidePopUp: the engine inventory's GiveAmmo, without the gamemode's ammo pickup notice.</summary>
	public int GiveAmmo( int amount, string ammoType, bool hidePopUp )
	{
		if ( Inventory is not { } inv || SboxGameWorld.AmmoType( ammoType ) is not { } t ) return 0;
		return hidePopUp ? ((BaseInventoryComponent)inv).GiveAmmo( t, amount ) : inv.GiveAmmo( t, amount );
	}

	public void SelectWeapon( string classname )
	{
		if ( Inventory is { } inv && FindWeapon( classname ) is { } w ) inv.SwitchWeapon( w );
	}

	public void SetAmmo( int count, string ammoType )
	{
		if ( Inventory is { } inv && SboxGameWorld.AmmoType( ammoType ) is { } t ) inv.SetAmmo( t, count );
	}

	public void RemoveAmmo( int count, string ammoType )
	{
		if ( Inventory is { } inv && SboxGameWorld.AmmoType( ammoType ) is { } t ) inv.TakeAmmo( t, count );
	}

	public void RemoveAllAmmo()
	{
		if ( Inventory is not { } inv ) return;
		foreach ( var t in ResourceLibrary.GetAll<BaseAmmoResource>() )
			if ( t != null ) inv.SetAmmo( t, 0 );
	}

	public void StripWeapon( string classname )
	{
		if ( Inventory is { } inv && FindWeapon( classname ) is { } w ) inv.Remove( w );
	}

	// ---- sound.lua ----

	/// <summary>Approximate: pitch is a percentage (100 normal), the level maps to the handle's Decibels.</summary>
	public void EmitSound( string path, double level, double? pitch, double? volume )
	{
		if ( !Go.IsValid() ) return;
		var h = CapSound.Start( path, Go.WorldPosition );
		if ( !h.IsValid() ) return;
		h.Parent = Go;
		h.FollowParent = true;
		h.Decibels = (float)level;
		if ( pitch != null ) h.Pitch = (float)(pitch.Value / 100);
		if ( volume != null ) h.Volume = (float)volume.Value;
	}

	/// <summary>Approximate: S&amp;box cannot stop a sound by name; nothing happens.</summary>
	public void StopSound( string name ) { }
}
