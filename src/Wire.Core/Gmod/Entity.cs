using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

/// <summary>
/// The Entity of GMod (and the ENT table of a scripted entity, <c>base_anim</c> level): translated entities derive from it and
/// override <c>Initialize</c>, <c>Think</c>, <c>Use</c>, <c>OnRemove</c>, <c>TriggerInput</c> ... under the Lua names. An entity of the
/// engine (a prop, a player) is the same class with a <see cref="Backing"/>; its position, class and flags are read through it.
/// </summary>
public partial class Entity
{
	public const double DefaultThinkInterval = 0.015;
	public GmodWorld World = null!;
	public string ClassName = "";
	public int Index;
	public IGameEntity? Backing;
	bool removed, removing;
	Vec3 pos;
	Ang ang;
	Entity? parent;
	readonly List<Entity> deleteOnRemove = new();
	string model = "", material = "";
	int skin;
	WireColor color = new( 255, 255, 255, 255 );
	readonly Dictionary<string, object?> nw = new();
	/// <summary>The networked variables (what a client of this entity can read).</summary>
	public IReadOnlyDictionary<string, object?> NWVars => nw;
	/// <summary>The networked variables a client mirror is given; no event is raised.</summary>
	public void SetNWRaw( string k, object? v ) => nw[k] = v;
	PhysObj? phys;
	bool motionController;
	bool trigger;
	readonly HashSet<Entity> touching = new();

	// ---- fields scripts read off other entities (ent.IsRings, ent.NotTeleportable ...) ----
	public bool IsRings, NotTeleportable, GateSpawnerProtected, GateSpawnerSpawned;
	/// <summary>ent.Busy and friends of scripted entities that other entities read; the rest of an ENT table lives in the class.</summary>
	public bool Untouchable;
	public virtual bool Busy { get; set; }
	/// <summary>ENT.AutomaticFrameAdvance.</summary>
	public bool AutomaticFrameAdvance;
	/// <summary>Owner of the entity (SetOwner / CPPI), null when none.</summary>
	public Entity? Owner;

	// ---- identity and validity ----
	public bool IsWorldEntity;
	/// <summary>IsValid(ent) as scripted entities call it (the global function of GMod; the instance IsValid() hides it inside Entity classes).</summary>
	public static bool IsValid( Entity? e ) => e != null && e.IsValid();
	public static bool IsValid( PhysObj? p ) => p != null && p.IsValid();
	public bool IsValid() => !IsWorldEntity && !removed && (Backing == null || Backing.IsValid);
	public string GetClass() => Backing != null ? Backing.ClassName : ClassName;
	public int EntIndex() => Backing != null ? Backing.EntIndex : Index;
	public bool IsPlayer() => Backing?.IsPlayer() ?? false;
	public bool IsVehicle() => Backing?.IsVehicle() ?? false;
	public bool IsWorld() => IsWorldEntity || (Backing?.IsWorld() ?? false);
	public bool IsNPC() => Backing?.IsNPC() ?? false;
	/// <summary>The engine entity this stands for as a player, null when it is not one.</summary>
	public IGamePlayer? AsPlayer => Backing as IGamePlayer;
	public override string ToString() => $"Entity [{EntIndex()}][{GetClass()}]";

	// ---- lifecycle ----
	public virtual void Initialize() { }
	/// <summary>ENT:SetupDataTables(): the entity declares its network vars (the engine calls it before Initialize).</summary>
	public virtual void SetupDataTables() { }
	/// <summary>The network vars declared by self:NetworkVar( type, slot, name ): name to (type, slot).</summary>
	public readonly Dictionary<string, (string Type, int Slot)> NetworkVars = new();
	/// <summary>Entity:NetworkVar(type, slot, name): the engine makes Set(name) and Get(name) (GAP: the values are kept by the shim only).</summary>
	public void NetworkVar( string type, int slot, string name ) { NetworkVars[name] = (type, slot); }
	public virtual void OnRemove() { }
	public virtual bool Think() => false;
	/// <summary>ENT:Use(activator, caller).</summary>
	public virtual void Use( Entity? ply ) { }
	/// <summary>ENT:StartTouch(ent).</summary>
	public virtual void StartTouch( Entity ent ) { }
	/// <summary>ENT:TriggerInput(name, value).</summary>
	public virtual void TriggerInput( string name, object? value ) { }
	/// <summary>ENT:PhysicsSimulate(phys, deltatime).</summary>
	public virtual void PhysicsSimulate( PhysObj phys, double deltatime ) { }

	/// <summary>ENT:Spawn has run (the engine layer stands a device on a scripted entity only once it has).</summary>
	public bool Spawned { get; private set; }
	public void Spawn() { World.Enter(); if ( Backing is IGamePlayer pl ) { pl.Respawn(); return; } /* Player:Spawn() */ Spawned = true; SetupDataTables(); Initialize(); World.Announce( this ); }
	public void Activate() { }
	public virtual void Remove() => NativeRemove();
	/// <summary>The engine's own Entity:Remove, which a scripted class that defines ENT:Remove (goauld_iris) overrides; the engine calls this when the entity goes away.</summary>
	public void NativeRemove()
	{
		if ( removed || removing ) return;
		World.Enter();
		removing = true; // GMod flags the entity at once: ENT:OnRemove calling self:Remove() again does not come back here
		try { OnRemove(); } finally { removed = true; }
		foreach ( var (_, fn) in onRemove.ToArray() ) fn( this ); // Entity:CallOnRemove callbacks, in the order they were added
		hook.Call( "EntityRemoved", this ); // gamemode hook EntityRemoved(ent), after ENT:OnRemove
		foreach ( var e in deleteOnRemove.ToArray() ) if ( e.IsValid() ) e.Remove();
		World.Forget( this );
	}
	readonly List<(string Name, Action<Entity> Fn)> onRemove = new();
	/// <summary>Entity:CallOnRemove(name, fn, ...): fn(ent) runs when the entity is removed; the same name replaces the callback (the extra arguments of Lua are closed over by the lambda).</summary>
	public void CallOnRemove( string name, Action<Entity> fn ) { onRemove.RemoveAll( c => c.Name == name ); onRemove.Add( (name, fn) ); }
	/// <summary>Entity:RemoveCallOnRemove(name).</summary>
	public void RemoveCallOnRemove( string name ) => onRemove.RemoveAll( c => c.Name == name );
	/// <summary>Entity:DeleteOnRemove(ent).</summary>
	public void DeleteOnRemove( Entity e ) => deleteOnRemove.Add( e );

	// ---- think scheduling ----
	/// <summary>The engine's own per tick work of a native entity class the shim stands in for (func_rotating).</summary>
	public virtual void EngineTick( double dt ) { }
	internal double NextThinkTime;
	internal bool WantsThink = true;
	public void NextThink( double t ) => NextThinkTime = t;

	// ---- position ----
	/// <summary>
	/// A scripted entity that is parented follows its parent as in Source: the transform relative to the parent is what is stored (set from the world
	/// pose at <see cref="SetParent"/>, SetPos and SetAngles stay world calls), the world pose is derived from the parent's every time.
	/// </summary>
	bool attached;
	Vec3 localPos;
	Ang localAng;
	/// <summary>The angles the root of an engine entity reports while its scripted class spawns: the Lua entities spawn at the angles of ents.Create (zero) and
	/// the SpawnFunction calls SetAngles after Spawn()/Activate(); an entity standing on a placed engine entity runs Spawn() with the same state.</summary>
	public Ang? SpawnAngles;
	/// <summary>The angle relative to the parent (the func_rotating adds its roll).</summary>
	protected virtual Ang LocalAng() => localAng;
	public Vec3 GetPos() => Backing != null ? Backing.GetPos() : attached && parent != null ? SourceMath.LocalToWorld( localPos, LocalAng(), parent.GetPos(), parent.GetAngles() ).Pos : pos;
	public Ang GetAngles() => Backing != null ? SpawnAngles ?? Backing.GetAngles() : attached && parent != null ? SourceMath.LocalToWorld( localPos, LocalAng(), parent.GetPos(), parent.GetAngles() ).Ang : ang;
	/// <summary>Entity:SetPos(pos); an engine entity moves its physics object with it (the engine otherwise snaps it back).</summary>
	public void SetPos( Vec3 p )
	{
		if ( Backing != null ) { Backing.SetPos( p ); Backing.GetPhysicsObject()?.SetPos( p ); }
		else if ( attached && parent != null ) localPos = SourceMath.WorldToLocal( p, GetAngles(), parent.GetPos(), parent.GetAngles() ).Pos;
		else pos = p;
	}
	public void SetAngles( Ang a )
	{
		if ( Backing != null ) Backing.SetAngles( a );
		else if ( attached && parent != null ) localAng = SourceMath.WorldToLocal( GetPos(), a, parent.GetPos(), parent.GetAngles() ).Ang;
		else ang = a;
	}
	/// <summary>The pose relative to the parent of a parented scripted entity (what a client mirror of it is given).</summary>
	public bool IsAttached => Backing == null && attached && parent != null;
	public (Vec3 Pos, Ang Ang) LocalPose() => (localPos, localAng);
	/// <summary>The turn a motor entity (func_rotating) adds about its x axis, degrees; sent apart from the pose because it changes every tick.</summary>
	public virtual double MotorRoll { get => 0; set { } }
	/// <summary>
	/// The client mirror of a parented entity (GateClient): the transform relative to the parent the server entity has. GAP: a clientside copy of a
	/// networked entity gets its parent from the engine's network tables, the shim has no such table, so the engine layer hands the pose in.
	/// </summary>
	public void SetLocalPose( Entity p, Vec3 lp, Ang la ) { parent = p; localPos = lp; localAng = la; attached = true; }
	public Vec3 GetForward() => SourceMath.AngleVectors( GetAngles() ).Forward;
	public Vec3 GetRight() => SourceMath.AngleVectors( GetAngles() ).Right;
	public Vec3 GetUp() => SourceMath.AngleVectors( GetAngles() ).Up;
	public Vec3 LocalToWorld( Vec3 v ) => SourceMath.LocalToWorld( v, Ang.Zero, GetPos(), GetAngles() ).Pos;
	/// <summary>Entity:LocalToWorldAngles(ang): the angle of the entity's frame turned by the local angle.</summary>
	public Ang LocalToWorldAngles( Ang a ) => SourceMath.LocalToWorld( Vec3.Zero, a, GetPos(), GetAngles() ).Ang;
	public Vec3 WorldToLocal( Vec3 v ) => SourceMath.WorldToLocal( v, Ang.Zero, GetPos(), GetAngles() ).Pos;
	public Vec3 GetVelocity() => Backing != null ? Backing.GetVelocity() : scriptedVelocity;
	public Vec3 GetShootPos() => Backing?.GetShootPos() ?? GetPos();

	// ---- parent ----
	public void SetParent( Entity? p = null )
	{
		if ( Backing == null )
		{
			// the world pose stays, the pose relative to the new parent is derived from it (SetParent(nil) leaves the entity where it is)
			var wp = GetPos();
			var wa = GetAngles();
			parent = p;
			if ( p != null ) { var l = SourceMath.WorldToLocal( wp, wa, p.GetPos(), p.GetAngles() ); localPos = l.Pos; localAng = l.Ang; attached = true; }
			else { pos = wp; ang = wa; attached = false; }
			return;
		}
		parent = p;
		if ( Backing != null && (p == null || p.Backing != null) ) Backing.SetParent( p?.Backing ); // ent:SetParent() unparents
	}
	public Entity? GetParent() => Backing != null ? World.WrapOrNull( Backing.GetParent() ) : parent;

	// ---- appearance ----
	public void SetModel( string m )
	{
		model = m;
		Backing?.SetModel( m );
		// GAP: Source takes the bounds from the model collision data; the mdl hull (ModelBounds, tools/cap/mdl-bounds.py) stands in for scripted entities.
		if ( Backing == null && ModelBounds.Table.TryGetValue( m, out var b ) ) { ObbMins = b.Mins; ObbMaxs = b.Maxs; }
	}
	public string GetModel() => Backing != null ? Backing.GetModel() : model;
	/// <summary>Entity:__SetColor: the engine's SetColor (lua/stargate/server/entity.lua keeps it under this name).</summary>
	public void __SetColor( WireColor c ) { color = c; Backing?.SetColor( c ); }
	public WireColor GetColor() => Backing != null ? Backing.GetColor() : color;
	/// <summary>Entity:__SetMaterial: the engine's SetMaterial.</summary>
	public void __SetMaterial( string m ) { material = m; World.RaiseAppearance( this, "material", m ); }
	public string GetMaterial() => Backing != null ? Backing.GetMaterial() : material;
	public void SetSkin( int s ) { skin = s; Backing?.SetSkin( s ); }
	public int GetSkin() => skin;
	/// <summary>Entity:__SetRenderMode: the engine's SetRenderMode.</summary>
	public void __SetRenderMode( int mode ) { renderMode = mode; Backing?.SetRenderMode( mode ); }
	int renderMode;
	/// <summary>
	/// Entity:SetRenderFX(fx) / Entity:GetRenderFX(): the kRenderFx* value is stored and read back. GAP: S&amp;box has no render effects
	/// (kRenderFxPulseSlow, kRenderFxHologram ...); nothing draws it.
	/// </summary>
	public void SetRenderFX( int fx ) { renderFX = fx; }
	public int GetRenderFX() => renderFX;
	int renderFX;
	public void SetUseType( int t ) { }
	public void SetTrigger( bool b ) { trigger = b; }
	public void SetSolid( int s ) { solid = s; }
	/// <summary>Entity:SetMoveType(MOVETYPE_*): only a player of the engine has one the shim can change.</summary>
	public void SetMoveType( int m ) { if ( Backing is IGamePlayer p ) p.SetMoveType( m ); else moveType = m; }
	int moveType;
	public int GetMoveType() => Backing?.GetMoveType() ?? moveType;
	public void SetOwner( Entity? o ) { Owner = o; }

	/// <summary>Entity:Fire(input, param, delay): "skin" switches the model skin, anything else is a Hammer input on the engine entity.</summary>
	public void Fire( string input, object? param = null, double delay = 0 )
	{
		var p = param is double d ? Lua.Num( d ) : param?.ToString() ?? "";
		if ( input.ToLowerInvariant() == "skin" && int.TryParse( p, out var s ) ) SetSkin( s ); // the skin input of the engine entity: the model skin
		void Run()
		{
			// Fire("SetAnimation", name): the prop plays the sequence (the engine layer plays it; AnimSeq counts the starts)
			if ( input.ToLowerInvariant() == "setanimation" ) { AnimName = p; AnimSeq++; }
			AcceptInput( input, p );
		}
		if ( delay > 0 ) timer.Simple( delay, () => { if ( IsValid() ) Run(); } ); else Run();
		World.RaiseFire( this, input, p, delay );
	}

	/// <summary>The sequence the last Fire("SetAnimation", name) started on a prop, and how many were started.</summary>
	public string AnimName = "";
	public int AnimSeq;

	/// <summary>Entity:EmitSound(path, level, pitch).</summary>
	public void EmitSound( string path, double level = 75, double pitch = 100 ) => World.RaiseSound( this, path, level, pitch );

	// ---- animation ----
	/// <summary>The sequences of the models: 0 is the sequence a model starts with (the idle one), the names it was asked for follow.</summary>
	static readonly List<string> sequences = new() { "" };
	int sequence;
	/// <summary>Entity:LookupSequence(name): the id of the sequence (the shim numbers the names it has seen).</summary>
	public int LookupSequence( string name ) { var i = sequences.IndexOf( name ); if ( i < 0 ) { sequences.Add( name ); i = sequences.Count - 1; } return i; }
	/// <summary>Entity:ResetSequence(seq).</summary>
	public void ResetSequence( int seq ) { sequence = seq; World.RaiseSequence( this, sequences[seq] ); }
	/// <summary>Entity:GetSequence(): the sequence the last ResetSequence started (0 before one).</summary>
	public int GetSequence() => sequence;
	/// <summary>Entity:SkinCount(): the number of skins of the model (an entity without an engine entity has none).</summary>
	public int SkinCount() => Backing?.SkinCount() ?? 0;

	// ---- networked vars ----
	public void SetNWInt( string k, int v ) => SetNW( k, v );
	public void SetNWFloat( string k, double v ) => SetNW( k, v );
	public void SetNWBool( string k, bool v ) => SetNW( k, v );
	/// <summary>Entity:SetNWBool(k, nil): clears the variable.</summary>
	public void SetNWBool( string k, bool? v ) => SetNW( k, v );
	public void SetNWString( string k, string v ) => SetNW( k, v );
	public void SetNWEntity( string k, Entity? v ) => SetNW( k, v );
	public void SetNWVector( string k, Vec3 v ) => SetNW( k, v );
	public void SetNetworkedString( string k, string v ) => SetNW( k, v );
	public void SetNetworkedInt( string k, int v ) => SetNW( k, v );
	public void SetNetworkedBool( string k, bool v ) => SetNW( k, v );
	public void SetNetworkedEntity( string k, Entity? v ) => SetNW( k, v );
	public void SetNetworkedVector( string k, Vec3 v ) => SetNW( k, v );
	public void SetNetworkedFloat( string k, double v ) => SetNW( k, v );
	void SetNW( string k, object? v ) { nw[k] = v; World.RaiseNetworked( this, k, v ); }
	T GetNW<T>( string k, T def ) => nw.TryGetValue( k, out var v ) && v is T t ? t : def;
	/// <summary>Whether the networked var is set: GetNWBool(k, NULL) of the Lua answers NULL (not the default) for an unset var, and the Lua compares it with NULL.</summary>
	public bool HasNW( string k ) => nw.ContainsKey( k );
	public int GetNWInt( string k, int def = 0 ) => GetNW( k, def );
	public double GetNWFloat( string k, double def = 0 ) => GetNW( k, def );
	public bool GetNWBool( string k, bool def = false ) => GetNW( k, def );
	public string GetNWString( string k, string def = "" ) => GetNW( k, def );
	public Entity? GetNWEntity( string k ) => GetNW<Entity?>( k, null );
	public Entity? GetNWEntity( string k, Entity? def ) => GetNW<Entity?>( k, def );
	/// <summary>Entity:CreatedByMap(). GAP: the engine layer sets MapCreated for the entities the map placed (the interface of the engine entity has no such flag).</summary>
	public bool MapCreated;
	public bool CreatedByMap() => MapCreated;
	public Vec3 GetNWVector( string k, Vec3 def = default ) => GetNW( k, def );
	public string GetNetworkedString( string k, string def = "" ) => GetNW( k, def );
	public int GetNetworkedInt( string k, int def = 0 ) => GetNW( k, def );
	public bool GetNetworkedBool( string k, bool def = false ) => GetNW( k, def );
	public Entity? GetNetworkedEntity( string k ) => GetNW<Entity?>( k, null );

	// ---- wire: the wire handlers StarGate.LifeSupportAndWire puts on a CAP entity (stargate/server/wire_rd.lua), on every shim entity ----
	/// <summary>Engine layer: the port names of the entity ("Name [TYPE]" in Num order) as WireLib._SetInputs / _SetOutputs last mirrored them to the engine device (GmodWorld.OnWirePorts).</summary>
	public List<string> WireInputNames = new(), WireOutputNames = new();

	/// <summary>self.Inputs: the entity table's Inputs (WireLib's name to port table).</summary>
	public Dictionary<string, object?>? Inputs { get => this["Inputs"] as Dictionary<string, object?>; set => this["Inputs"] = value; }
	/// <summary>self.Outputs</summary>
	public Dictionary<string, object?>? Outputs { get => this["Outputs"] as Dictionary<string, object?>; set => this["Outputs"] = value; }

	//################# Creates Wire Outputs @aVoN
	// Allows special datatypes now. Valid are NORMAL,VECTOR,ANGLE,COLOR,ENTITY,STRING,TABLE,ANY,BIDIRTABLE,HOVERDATAPORT
	public void CreateWireOutputs( params object?[] args )
	{
		if ( Gmod.WireAddon )
		{
			var data = new List<string>();
			var types = new List<string?>();
			for ( var k = 1; k <= args.Length; k++ )
			{
				var v = args[k - 1];
				if ( v is Dictionary<string, object?> t )
				{
					types.Add( (string?)t.GetValueOrDefault( "Type" ) );
					data.Add( (string)t["Name"]! );
				}
				else
				{
					types.Add( null );
					data.Add( (string)v! );
				}
			}
			//self.Outputs = Wire_CreateOutputs(self.Entity,{...}); -- Old way, kept if I need to revert
			Outputs = WireLib.CreateSpecialOutputs( this, data, types );
		}
	}

	//################# Creates Wire Inputs @aVoN
	// Allows special datatypes now. Valid are NORMAL,VECTOR,ANGLE,COLOR,ENTITY,STRING,TABLE,ANY,BIDIRTABLE,HOVERDATAPORT
	public void CreateWireInputs( params object?[] args )
	{
		if ( Gmod.WireAddon )
		{
			var data = new List<string>();
			var types = new List<string?>();
			for ( var k = 1; k <= args.Length; k++ )
			{
				var v = args[k - 1];
				if ( v is Dictionary<string, object?> t )
				{
					types.Add( (string?)t.GetValueOrDefault( "Type" ) );
					data.Add( (string)t["Name"]! );
				}
				else
				{
					types.Add( null );
					data.Add( (string)v! );
				}
			}
			//self.Inputs = Wire_CreateInputs(self.Entity,{...}); -- Old way, kept if I need to revert
			Inputs = WireLib.CreateSpecialInputs( this, data, types );
		}
	}

	/// <summary>Special interaction to modify datatypes (the same block for the input and the output side of SetWire).</summary>
	static object? WireRdValue( Dictionary<string, object?>? ports, string key, object? value )
	{
		if ( ports != null && ports.GetValueOrDefault( key ) is Dictionary<string, object?> port )
		{
			var datatype = (string?)port["Type"];
			if ( datatype == "NORMAL" )
			{
				// Supports bools and converts them to numbers
				if ( value is true )
				{
					value = 1.0;
				}
				else if ( value is false )
				{
					value = 0.0;
				}
				// If still not a number, make it a num now!
				value = value switch { double d => d, int n => (double)n, long n => (double)n, float n => (double)n, string str => Lua.ToNumber( str ), _ => null };
			}
			else if ( datatype == "STRING" )
			{
				value = Lua.ToStr( value );
			}
		}
		return value;
	}

	//################# Sets a Wire value @aVoN
	public void SetWire( string key, object? value, bool inp = false )
	{
		if ( Gmod.WireAddon )
		{
			if ( inp )
			{
				value = WireRdValue( Inputs, key, value );
				if ( value != null )
				{
					WireLib.TriggerInput( this, key, value );
				}
			}
			else
			{
				value = WireRdValue( Outputs, key, value );
				if ( value != null )
				{
					WireLib.TriggerOutput( this, key, value );
					if ( Has( "WireOutput" ) )
					{
						Call( "WireOutput", key, value );
					}
				}
			}
		}
	}

	//################# Gets a Wire value @aVoN
	public object? GetWire( string key, object? @default = null, bool @out = false )
	{
		if ( Gmod.WireAddon )
		{
			if ( @out )
			{
				if ( Outputs != null && Outputs.GetValueOrDefault( key ) is Dictionary<string, object?> o && Lua.Truthy( o.GetValueOrDefault( "Value" ) ) )
				{
					return o["Value"] ?? @default ?? WireLib.DT[(string)o["Type"]!].Zero;
				}
			}
			else
			{
				if ( Inputs != null && Inputs.GetValueOrDefault( key ) is Dictionary<string, object?> i && Lua.Truthy( i.GetValueOrDefault( "Value" ) ) )
				{
					return i["Value"] ?? @default ?? WireLib.DT[(string)i["Type"]!].Zero;
				}
			}
		}
		return @default ?? 0.0; // Error. Either wire is not installed or the input is not SET. Return the default value instead
	}

	// ---- physics ----
	public void PhysicsInit( int solid ) { phys ??= Backing?.GetPhysicsObject() is { } bp ? new PhysObj( this, bp ) : new PhysObj( this ); }
	public PhysObj? GetPhysicsObject()
	{
		if ( phys != null ) return phys;
		// a player has a valid PhysObj in GMod; the engine layer hands none out for it
		if ( Backing?.IsPlayer() == true ) return phys = new PhysObj( this );
		if ( Backing?.GetPhysicsObject() is { } p ) return phys = new PhysObj( this, p );
		return null;
	}
	/// <summary>Entity:GetPhysicsObjectCount() / GetPhysicsObjectNum(i): the bones of a ragdoll or vehicle of the engine.</summary>
	public int GetPhysicsObjectCount() => Backing?.GetPhysicsObjectCount() ?? (phys != null ? 1 : 0);
	public PhysObj? GetPhysicsObjectNum( int i ) => Backing?.GetPhysicsObjectNum( i ) is { } p ? new PhysObj( this, p ) : i == 0 ? phys : null;
	/// <summary>Entity:StartMotionController(): PhysicsSimulate is called every tick.</summary>
	public void StartMotionController() { motionController = true; }
	public void TakeDamage( double amount, Entity? attacker = null, Entity? inflictor = null )
	{
		if ( Backing == null ) { OnTakeDamage( new DamageInfo { Damage = amount, Attacker = attacker, Inflictor = inflictor } ); return; } // a scripted entity takes the hit itself (the engine calls ENT:OnTakeDamage)
		Backing.TakeDamage( amount, attacker?.Backing, inflictor?.Backing );
	}
	/// <summary>Entity:SetMoveType(MOVETYPE_NOCLIP) stand-in for the players of the engine: only the engine knows it.</summary>
	public bool IsOnGround() => Backing?.IsOnGround() ?? true;

	/// <summary>
	/// The callbacks (Touch, StartTouch, EndTouch, PhysicsCollide, PhysicsSimulate) the event horizon replaced by a dummy function for a moment
	/// (<c>e[v] = function() end</c> of ENT:TeleportEntity). GAP: a C# virtual cannot be replaced per instance; the shim dispatch and the engine
	/// layer skip the callbacks named here.
	/// </summary>
	public HashSet<string>? DummyCallbacks;

	internal void SimulateMotion( double dt )
	{
		if ( DummyCallbacks?.Contains( "PhysicsSimulate" ) == true ) return;
		if ( !motionController || phys == null || PhysicsSimulateNoop ) return;
		PhysicsSimulate( phys, dt );
	}

	/// <summary>The entities this one touches now (the engine's touchlink list, GetDataObject( TOUCHLINK )).</summary>
	internal IReadOnlyCollection<Entity> Touching => touching;
	/// <summary>PhysicsTouchTriggers after a trigger lost FSOLID_TRIGGER: the engine unlinks its touches and calls EndTouch for each.</summary>
	internal void EndAllTouches()
	{
		foreach ( var e in touching.ToArray() ) { touching.Remove( e ); if ( DummyCallbacks?.Contains( "EndTouch" ) != true ) EndTouch( e ); }
	}

	internal void ProbeTouch()
	{
		if ( !(trigger || WantsTouch) || World.TouchProbe == null ) return;
		var now = new HashSet<Entity>( World.TouchProbe( this ) );
		var dummy = DummyCallbacks;
		foreach ( var e in now ) if ( touching.Add( e ) && dummy?.Contains( "StartTouch" ) != true ) StartTouch( e );
		foreach ( var e in touching.Where( x => !now.Contains( x ) ).ToArray() ) if ( dummy?.Contains( "EndTouch" ) != true ) EndTouch( e );
		touching.IntersectWith( now );
		if ( dummy?.Contains( "Touch" ) != true ) foreach ( var e in now ) Touch( e );
	}

	/// <summary>Player:GetEyeTrace(): the engine's, unless the engine layer injected the aim (<see cref="GmodWorld.EyeTrace"/>).</summary>
	public TraceRes GetEyeTrace()
	{
		if ( World.EyeTrace?.Invoke( this ) is { } injected ) return injected;
		var r = AsPlayer?.GetEyeTrace();
		return r == null ? new TraceRes() : new TraceRes { Hit = r.Hit, HitWorld = r.HitWorld, HitPos = r.HitPos, HitNormal = r.HitNormal, Entity = World.WrapOrNull( r.Entity ), Fraction = r.Fraction };
	}
	public Vec3 GetAimVector() => AsPlayer?.GetAimVector() ?? GetForward();
	/// <summary>Player:SendLua / ChatPrint of a message to the client (notifications); the engine layer shows it.</summary>
	public void SendLua( string code ) => World.RaiseUmsg( "SendLua", this, new object[] { code } );
	public bool IsUserGroup( string group ) => World.IsUserGroup?.Invoke( this, group ) ?? (group == "user" || group == "admin" && IsAdmin());
	public bool IsAdmin() => World.IsAdmin?.Invoke( this ) ?? (Backing is IGamePlayer p && p.IsAdmin());
	/// <summary>Duck typed ENT:Hit(inflictor, pos, damage, normal, frequency) of the shield entities (the Lua calls it on whatever a trace hit).</summary>
	public virtual void Hit( Entity? inflictor, Vec3 pos, double damage, Vec3 normal, double frequency ) => World.RaiseHit( this, inflictor, pos, damage, normal, frequency );
	/// <summary>The Duplicator entity modifiers stored on this entity (duplicator.StoreEntityModifier).</summary>
	public readonly Dictionary<string, object?> EntityMods = new();

	// ---- per-entity tables of a Lua ENT that other code pokes ----
	public readonly Dictionary<string, object?> Tbl = new();
	public object? this[string key] { get => Tbl.TryGetValue( key, out var v ) ? v : TblFallback( key ); set => Tbl[key] = value; }
}

/// <summary>PhysObj: what the scripts call on Entity:GetPhysicsObject(). Scripted entities get a kinematic body, engine entities their own.</summary>
public sealed partial class PhysObj
{
	readonly Entity ent;
	readonly IGamePhysics? backing;
	bool motion = true, collisions = true;
	public PhysObj( Entity e, IGamePhysics? b = null ) { ent = e; backing = b; }
	public bool IsValid() => backing == null || backing.IsValid;
	public void Wake() => backing?.Wake();
	public void EnableCollisions( bool b ) { collisions = b; backing?.EnableCollisions( b ); }
	public void EnableMotion( bool b ) { motion = b; backing?.EnableMotion( b ); }
	public bool IsMotionEnabled() => backing?.IsMotionEnabled() ?? motion;
	public void SetPos( Vec3 p ) { backing?.SetPos( p ); ent.SetPos( p ); } // the entity follows its body (a scripted entity on an engine body has both)
	public Vec3 GetPos() => backing?.GetPos() ?? ent.GetPos();
	public void ApplyForceCenter( Vec3 f ) => backing?.ApplyForceCenter( f );
}

/// <summary>The table PhysObj:ComputeShadowControl takes (pr.secondstoarrive, pr.pos, pr.maxangular ...).</summary>
public sealed class ShadowParams
{
	public double SecondsToArrive = 1, MaxAngular, MaxAngularDamp, MaxSpeed, MaxSpeedDamp, DampFactor, TeleportDistance, DeltaTime;
	public Vec3 Pos;
	public Ang Angle;
}

/// <summary>EffectData() for util.Effect.</summary>
public sealed partial class EffectData
{
	public Vec3 Origin, Start, Normal;
	public double Magnitude, Scale, Radius;
	public Entity? Entity;
	public int Flags;
	/// <summary>The effect table is copied when it is handed to util.Effect (the engine reads it later; the Lua reuses one EffectData for two calls).</summary>
	public EffectData Clone() => new EffectData { Origin = Origin, Start = Start, Normal = Normal, Magnitude = Magnitude, Scale = Scale, Radius = Radius, Entity = Entity, Flags = Flags, Angles = Angles };
}
