using System;
using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>
/// The thin GMod shim (docs/PORTING.md): one server of scripted entities. Translated Lua (ENT tables) runs against the names GMod
/// has: <c>timer.Simple</c>, <c>CurTime()</c>, <c>ents.FindInSphere</c>, <c>Entity:SetNWInt</c>, <c>util.TraceLine</c> ...
/// The clock and the timer library are the ones of <see cref="WireWorld"/> (timers run before the entities think, as in GMod).
/// Everything the shim cannot do itself (sound, effects, usermessages, wire outputs, engine entities) goes out through the
/// <c>On*</c> events, which the engine layer (RingsHost, ShieldHost ...) turns into the real thing.
/// </summary>
public sealed partial class GmodWorld
{
	[ThreadStatic] static GmodWorld? current;
	/// <summary>The world the translated code runs in (set by <see cref="Enter"/>, by construction and by every tick).</summary>
	public static GmodWorld Current => current ?? throw new InvalidOperationException( "no GmodWorld entered" );
	public static GmodWorld? CurrentOrNull => current;

	public readonly WireWorld Wire;
	public IGameWorld Game => Wire.GameOrEmpty;
	readonly List<Entity> all = new();
	readonly Dictionary<IGameEntity, Entity> wrapped = new();
	readonly Dictionary<string, Func<Entity>> classes = new();
	int nextIndex = 1000;
	internal Entity? WorldEntity;
	public static string HookKey = "gmod.world";

	public GmodWorld( WireWorld wire )
	{
		Wire = wire;
		current = this;
		wire.AddThinkHook( HookKey + "." + wire.GetHashCode(), Think );
		RegisterBuiltins();
		InstallToolgun();
	}

	public GmodWorld Enter() { current = this; return this; }
	/// <summary>Leaves the world a <see cref="Enter"/> made current when none was (the load of a definition that needs the globals of CAF, before any world exists).</summary>
	public static void Leave() => current = null;
	/// <summary>
	/// Enters the world for a call that comes from the code of another world on this machine and returns the world that was current, for <see cref="Restore"/>.
	/// On the host a net message, usermessage or console command of the other realm runs synchronously (an Rpc to the host runs in place) inside the
	/// caller's ENT:Initialize or vgui callback; in GMod the realms are separate Lua states, so the caller goes on in its own world afterwards.
	/// </summary>
	public GmodWorld? EnterFrom() { var previous = current; current = this; return previous; }
	/// <summary>Makes the world <see cref="EnterFrom"/> returned current again (none: the entered world stays, as after <see cref="Enter"/>).</summary>
	public static void Restore( GmodWorld? previous ) { if ( previous != null ) current = previous; }

	public double CurTime => Wire.CurTime;

	// ---- the engine layer's side: what the translated code asks for and cannot do itself ----

	/// <summary>Entity:EmitSound(path, level, pitch).</summary>
	public event Action<Entity, string, double, double>? OnEmitSound;
	/// <summary>util.Effect(name, effectdata).</summary>
	public event Action<string, EffectData>? OnEffect;
	/// <summary>umsg.Start(name, ply) ... umsg.End().</summary>
	public event Action<string, Entity?, IReadOnlyList<object>>? OnUmsg;
	/// <summary>Entity:SetWire(name, value) (the wire output of the entity).</summary>
	public event Action<Entity, string, object?>? OnSetWire;
	/// <summary>Wire_CreateInputs / Wire_CreateOutputs / Wire_AdjustInputs / Wire_AdjustOutputs on an entity: (entity, outputs, adjust).</summary>
	public event Action<Entity, bool, bool>? OnWirePorts;
	internal void RaiseWirePorts( Entity e, bool outputs, bool adjust ) => OnWirePorts?.Invoke( e, outputs, adjust );
	/// <summary>Entity:Fire(input, param): the skin input and friends on an entity the engine owns.</summary>
	public event Action<Entity, string, string, double>? OnFire;
	/// <summary>Entity:ResetSequence(seq): the name of the sequence (Entity:LookupSequence).</summary>
	public event Action<Entity, string>? OnSequence;
	/// <summary>Entity:SetNW*/SetNetworkedString: (entity, key, value).</summary>
	public event Action<Entity, string, object?>? OnNetworked;
	/// <summary>A scripted entity was spawned / removed (ents.Create + Spawn, Entity:Remove).</summary>
	public event Action<Entity>? OnSpawned, OnRemoved;
	/// <summary>
	/// The collision callback gap: entities that touch a trigger (Entity:SetTrigger(true) + ENT:StartTouch). GMod's physics raises it;
	/// the engine layer answers with the entities currently touching, or leaves it null (no StartTouch).
	/// </summary>
	public Func<Entity, IEnumerable<Entity>>? TouchProbe;
	/// <summary>util.TraceLine override (tests, or the engine layer when entities without a backing take part).</summary>
	public Func<Trace, TraceRes>? Tracer;
	/// <summary>Player:GetEyeTrace() override: the engine layer answers for the aim of a player (the panel button the client picked).</summary>
	public Func<Entity, TraceRes?>? EyeTrace;
	/// <summary>Player:IsAdmin().</summary>
	public Func<Entity, bool>? IsAdmin;
	/// <summary>Player:IsUserGroup(name): the engine layer knows the group of a player; unset: only "user" (and "admin" for an admin).</summary>
	public Func<Entity, string, bool>? IsUserGroup;
	/// <summary>Entity:SetMaterial / ...: (entity, "material", value).</summary>
	public event Action<Entity, string, object?>? OnAppearance;
	/// <summary>ENT:Hit on an entity that has no own Hit (an engine entity): (target, inflictor, pos, damage, normal, frequency).</summary>
	public event Action<Entity, Entity?, Vec3, double, Vec3, double>? OnHit;
	/// <summary>util.BlastDamage(inflictor, attacker, pos, radius, damage).</summary>
	public event Action<Entity?, Entity?, Vec3, double, double>? OnBlastDamage;
	/// <summary>StarGate.CFG:Get(section, key, default) values; unset ones answer the default of the call.</summary>
	public readonly Dictionary<string, object> Cfg = new();
	/// <summary>The ConVars created by CreateConVar.</summary>
	public readonly Dictionary<string, ConVar> ConVars = new();
	/// <summary>GAMEMODE hooks (hook.Add / hook.Call).</summary>
	internal readonly Dictionary<string, List<(string Id, Func<object?[], object?> Fn)>> Hooks = new();

	internal void RaiseAppearance( Entity e, string k, object? v ) => OnAppearance?.Invoke( e, k, v );
	internal void RaiseHit( Entity t, Entity? i, Vec3 p, double d, Vec3 n, double f ) => OnHit?.Invoke( t, i, p, d, n, f );
	internal void RaiseBlast( Entity? i, Entity? a, Vec3 p, double r, double d ) => OnBlastDamage?.Invoke( i, a, p, r, d );
	internal void RaiseSound( Entity e, string path, double level, double pitch ) => OnEmitSound?.Invoke( e, path, level, pitch );
	internal void RaiseEffect( string name, EffectData d ) { OnEffect?.Invoke( name, d ); StartClientEffect( name, d ); }
	internal void RaiseUmsg( string name, Entity? ply, IReadOnlyList<object> args ) => OnUmsg?.Invoke( name, ply, args );
	internal void RaiseWire( Entity e, string name, object? value ) => OnSetWire?.Invoke( e, name, value );
	internal void RaiseFire( Entity e, string input, string param, double delay ) => OnFire?.Invoke( e, input, param, delay );
	internal void RaiseSequence( Entity e, string name ) => OnSequence?.Invoke( e, name );
	internal void RaiseNetworked( Entity e, string key, object? value ) => OnNetworked?.Invoke( e, key, value );

	// ---- entity registry (scripted_ents.Register / ents.Create) ----

	/// <summary>scripted_ents.Register: the class an <c>ents.Create(class)</c> makes.</summary>
	public void Register( string className, Func<Entity> factory ) => classes[className] = factory;

	/// <summary>scripted_ents.Register of an ENT that defines ENT:SpawnFunction: scripted_ents.GetStored(class).t:SpawnFunction is that function.</summary>
	public void Register( string className, Func<Entity> factory, Func<Entity, TraceRes, Entity?> spawnFunction )
	{
		classes[className] = factory;
		if ( !StoredEnts.TryGetValue( className, out var t ) ) StoredEnts[className] = t = new ScriptedEntClass();
		t.SpawnFunction = spawnFunction;
	}

	(string Class, Func<string, IGameEntity?> Stand)? standOnCreate;
	readonly HashSet<IGameEntity> madeBacked = new();

	/// <summary>
	/// ents.Create in GMod makes the engine entity at once. A scripted entity of the shim has none, so a caller that needs it (the spawn menu running
	/// ENT:SpawnFunction) names the class here: the next ents.Create of that class gets the engine entity <paramref name="stand"/> makes, before the
	/// SpawnFunction sets its pose and spawns it. Null clears it.
	/// </summary>
	public void StandOnCreate( string? className, Func<string, IGameEntity?>? stand ) => standOnCreate = className != null && stand != null ? (className, stand) : null;

	/// <summary>The scripted entity ents.Create made on this engine entity through <see cref="StandOnCreate"/>; the host books it instead of attaching a second one.</summary>
	public Entity? MadeOn( IGameEntity ge ) => madeBacked.Contains( ge ) && wrapped.TryGetValue( ge, out var e ) && e.Backing == ge ? e : null;

	/// <summary>Whether scripted_ents.Register knows the class (the client classes are registered as "&lt;class&gt;#cl").</summary>
	public bool HasClass( string className ) => classes.ContainsKey( className );
	/// <summary>The factory scripted_ents.Register gave the class; null for an unknown one.</summary>
	public Func<Entity>? Factory( string className ) => classes.TryGetValue( className, out var f ) ? f : null;

	/// <summary>Whether a class of this name is registered: ents.Create of a class that is not answers NULL in GMod (the shim makes a bare Entity).</summary>
	public bool IsRegistered( string className ) => classes.ContainsKey( className );

	public Entity Create( string className )
	{
		if ( !classes.TryGetValue( className, out var make ) ) { make = () => new Entity(); }
		return Create( className, make );
	}

	/// <summary>An entity of the given factory (the engine's CEntityFactory of a LINK_ENTITY_TO_CLASS, Wire.Source.Util), in this world's list.</summary>
	public Entity Create( string className, Func<Entity> make )
	{
		var e = make();
		e.World = this;
		e.ClassName = className;
		e.Index = nextIndex++;
		all.Add( e );
		if ( standOnCreate is { } s && s.Class == className )
		{
			standOnCreate = null;
			if ( s.Stand( className ) is { } ge )
			{
				e.Backing = ge;
				wrapped[ge] = e;
				madeBacked.Add( ge );
			}
		}
		return e;
	}

	/// <summary>An engine entity as the translated code sees it (one object per engine entity, so references compare).</summary>
	public Entity Wrap( IGameEntity g )
	{
		if ( wrapped.TryGetValue( g, out var e ) ) return e;
		e = new Entity { World = this, Backing = g, ClassName = g.ClassName, Index = g.EntIndex };
		wrapped[g] = e;
		return e;
	}

	public Entity? WrapOrNull( IGameEntity? g ) => g == null ? null : Wrap( g );

	/// <summary>A scripted entity that stands on top of an engine entity (the engine layer's ring_base for a spawned device).</summary>
	public T Attach<T>( string className, IGameEntity backing ) where T : Entity
	{
		var e = (T)Create( className );
		e.Backing = backing;
		wrapped[backing] = e;
		return e;
	}

	/// <summary>Attach by class name: the scripted entity of the registered class stands on the engine entity.</summary>
	public Entity Attach( string className, IGameEntity backing )
	{
		var e = Create( className );
		e.Backing = backing;
		wrapped[backing] = e;
		return e;
	}

	/// <summary>
	/// A scripted entity made by ents.Create (no engine body) gets its engine entity afterwards: the entity keeps its table, children and timers,
	/// and the engine entity answers for its pose from then on (the engine layer made it at the pose the entity has).
	/// </summary>
	public void Adopt( Entity e, IGameEntity backing )
	{
		e.Backing = backing;
		wrapped[backing] = e;
	}

	/// <summary>The engine entity went away (EntityRemoved): the Lua entity wrapping it is removed too, so its Entity:CallOnRemove callbacks run. A scripted entity standing on it answers for itself.</summary>
	public void EngineEntityRemoved( IGameEntity g )
	{
		if ( wrapped.TryGetValue( g, out var e ) && e.GetType() == typeof( Entity ) ) e.NativeRemove();
	}

	internal IReadOnlyList<Entity> All => all;

	internal void Forget( Entity e )
	{
		all.Remove( e );
		if ( e.Backing != null && wrapped.TryGetValue( e.Backing, out var w ) && w == e ) wrapped.Remove( e.Backing );
		OnRemoved?.Invoke( e );
	}
	internal void Announce( Entity e ) { OnSpawned?.Invoke( e ); hook.Call( "OnEntityCreated", e ); }

	/// <summary>One tick: the entities think (the timers already ran), motion controllers simulate.</summary>
	public void Think()
	{
		current = this;
		var dt = Wire.TickInterval;
		hook.Call( "Think" ); // GAMEMODE:Think (hook.Add("Think", ...) of the addons), every server tick
		TickCountValue++; // engine.TickCount()
		hook.Call( "Tick" ); // GAMEMODE:Tick, every server tick
		foreach ( var e in all.ToArray() )
		{
			if ( !e.IsValid() ) continue;
			e.SimulateMotion( dt );
			e.SimulateBody( dt );
			e.EngineTick( dt );
			e.ProbeTouch();
			if ( !e.WantsThink || CurTime < e.NextThinkTime ) continue;
			bool custom;
			try { custom = e.Think(); }
			catch ( Exception ex ) { Wire.Log?.Invoke( $"ENT:Think of {e.ClassName} failed: {ex.Message}" ); custom = false; }
			if ( !custom ) e.NextThink( CurTime + Entity.DefaultThinkInterval );
		}
	}
}
