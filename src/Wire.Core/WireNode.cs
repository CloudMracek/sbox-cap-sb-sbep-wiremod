using System;
using System.Collections.Generic;

namespace Wire;

public abstract class WirePort
{
	public required WireNode Entity { get; init; }
	public required string Name { get; init; }
	public string? Desc { get; set; }
	public required string Type { get; set; }
	public object Value { get; set; } = 0.0;
	/// <summary>Declaration order; ports are listed sorted by this (WireLib.PortComparator).</summary>
	public int Num { get; set; }
	internal bool Keep;
	internal double TriggerTime = double.NaN;
	internal int TriggerLimit = 8;
}

public sealed class WireInput : WirePort
{
	public WireNode? Src { get; internal set; }
	public string? SrcId { get; internal set; }
	public List<WirePathPoint>? Path { get; internal set; }
	public string Material { get; set; } = "tripmine_laser";
	public WireColor Color { get; set; } = new( 255, 255, 255, 255 );
	public double Width { get; set; } = 1;
	/// <summary>Link_Start: where the wire leaves the input (wire tool paths).</summary>
	public Vec3 StartPos { get; set; }
}

public sealed class WireOutput : WirePort
{
	public List<(WireNode Entity, string Name)> Connected { get; } = new();
}

/// <summary>A point of a drawn wire: entity-local position (Link_Node / Link_End).</summary>
public readonly record struct WirePathPoint( WireNode? Entity, Vec3 Pos );

/// <summary>
/// Anything with wire ports (an entity with ENT.Inputs/ENT.Outputs in GMod). The engine layer
/// subclasses or wraps this; Core subclasses it for gates and chips.
/// </summary>
public abstract class WireNode : IWireEntity
{
	static int nextIndex = 1;

	public WireWorld World { get; }
	public Dictionary<string, WireInput>? Inputs { get; internal set; }
	public Dictionary<string, WireOutput>? Outputs { get; internal set; }
	public bool IsValid { get; private set; } = true;
	public int EntIndex { get; }
	public virtual string ClassName => GetType().Name;
	/// <summary>Player-set name (WireName) and the default debug name.</summary>
	public string? WireName { get; set; }
	public virtual string WireDebugName => ClassName;
	/// <summary>Owner, for error reporting (WireLib.GetOwner).</summary>
	public object? Owner { get; set; }
	/// <summary>The engine entity carrying this node ("self" in Lua), or null without one.</summary>
	public IGameEntity? GameEntity => World.Game?.EntityOf( this );
	/// <summary>self:GetPlayer(): the player who spawned this node's entity, or null (NULL).</summary>
	public IGamePlayer? GetPlayer() => GameEntity?.GetPlayer();

	protected WireNode( WireWorld world )
	{
		World = world;
		EntIndex = nextIndex++;
		world.Add( this );
	}

	/// <summary>ENT:TriggerInput(name, value, iter). Default does nothing; the stored value is already set.</summary>
	public virtual void TriggerInput( string name, object value, OutputIterator? iter ) { }
	public virtual void OnInputWireLink( string iname, string itype, WireNode src, string oname, string otype ) { }
	public virtual void OnOutputWireLink( string oname, string otype, WireNode dst, string iname, string itype ) { }
	public virtual void OnInputWireUnlink( string iname, string itype, WireNode src, string oname, string otype ) { }
	/// <summary>
	/// ENT:Think. Return true to honour <see cref="NextThink"/> (GMod's "NextThink + return true");
	/// otherwise the server default rate applies (GMod servers think SENTs about 5 times a second).
	/// </summary>
	public virtual bool Think() => false;
	public virtual bool WantsThink => false;
	public double NextThinkTime { get; private set; }
	public void NextThink( double time ) => NextThinkTime = time;
	public const double DefaultThinkInterval = 0.2;
	/// <summary>Overlay text shown when looking at the entity.</summary>
	public string OverlayText { get; protected set; } = "";

	internal bool HasTriggerInput => true;

	/// <summary>Removes the node: unlinks everything (WireLib.Remove) and drops it from the world.</summary>
	public void Remove()
	{
		if ( !IsValid ) return;
		WireLib.Remove( this );
		OnRemove();
		IsValid = false;
		World.RemoveNode( this );
	}

	protected virtual void OnRemove() { }

	public override string ToString() => $"Entity [{EntIndex}][{ClassName}]";
}

/// <summary>
/// The set of wire nodes and the clock. CurTime drives the 8-triggers-per-tick limit, just as
/// CurTime() did in GMod, so a feedback loop fires at most 8 times per tick per port.
/// </summary>
public sealed class WireWorld
{
	readonly List<WireNode> nodes = new();
	public double CurTime { get; private set; }
	/// <summary>Seconds per tick; GMod servers default to 66.67 ticks/s.</summary>
	public double TickInterval { get; set; } = 1.0 / 66.6666;
	public Action<WireNode, string>? OnError { get; set; }
	public Action<string>? Log { get; set; }
	/// <summary>The server's local wall clock (os.date); replaceable for tests.</summary>
	public Func<DateTime> LocalTime { get; set; } = () => DateTime.Now;
	/// <summary>The game around the wire nodes (entities, players, traces, server info); null without an engine.</summary>
	public IGameWorld? Game { get; set; }
	/// <summary>
	/// The engine layer stands an engine entity and a device of the class at the pose (what the spawn stool does by class name); null without an engine.
	/// A scripted entity that ents.Create made (the gatespawner) is given its device through it.
	/// </summary>
	public Func<string, Vec3, Ang, Entities.WireDevice?>? SpawnDevice { get; set; }
	/// <summary>Like <see cref="SpawnDevice"/> with the model the script gave the entity (ramps, rings: e:SetModel(v.model) of the gatespawner); null without an engine.</summary>
	public Func<string, Vec3, Ang, string, Entities.WireDevice?>? SpawnDeviceModel { get; set; }
	/// <summary><see cref="Game"/>, or <see cref="EmptyGameWorld"/> when there is none.</summary>
	public IGameWorld GameOrEmpty => Game ?? EmptyGameWorld.Instance;
	/// <summary>util.IsInWorld(pos): asks <see cref="Game"/> by default; without one every point counts as inside.</summary>
	public Func<Vec3, bool> IsInWorld { get; set; }

	/// <summary>The server's wall clock with its UTC offset (os.time / os.date); replaceable for tests.</summary>
	public Func<DateTimeOffset> Clock { get; set; } = () => DateTimeOffset.Now;
	/// <summary>RealTime(): seconds since the world started, unaffected by the tick clock; replaceable for tests.</summary>
	public Func<double> RealTime { get; set; }
	/// <summary>SysTime(): a high resolution monotonic clock in seconds; replaceable for tests.</summary>
	public Func<double> SysTime { get; set; } = () => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;
	/// <summary>GMod's timer library, run on <see cref="CurTime"/> by <see cref="Tick"/>.</summary>
	public WireTimers Timers { get; }
	/// <summary>The numpad impulses wire devices register (numpad.OnDown / OnUp).</summary>
	public Entities.WireNumpad Numpad { get; } = new();
	public Entities.WireHooks Hooks { get; } = new();

	public WireWorld()
	{
		IsInWorld = pos => GameOrEmpty.IsInWorld( pos );
		long start = System.Diagnostics.Stopwatch.GetTimestamp();
		RealTime = () => (System.Diagnostics.Stopwatch.GetTimestamp() - start) / (double)System.Diagnostics.Stopwatch.Frequency;
		Timers = new WireTimers( () => CurTime );
	}

	/// <summary>Server-global (Lua file-local) state of E2 extensions, e.g. globalvars.lua's gvars; keyed by extension.</summary>
	public Dictionary<string, object> Globals { get; } = new();

	public IReadOnlyList<WireNode> Nodes => nodes;

	internal void Add( WireNode n ) => nodes.Add( n );
	internal void RemoveNode( WireNode n ) => nodes.Remove( n );

	readonly List<(string Name, Action Fn)> thinkHooks = new();

	/// <summary>hook.Add("Think", name, fn): a hook of the same name is replaced in place; run in insertion order.</summary>
	public void AddThinkHook( string name, Action fn )
	{
		int i = thinkHooks.FindIndex( h => h.Name == name );
		if ( i >= 0 ) thinkHooks[i] = (name, fn);
		else thinkHooks.Add( (name, fn) );
	}

	/// <summary>Advances the clock by one tick and runs Think on every node that wants it.</summary>
	public void Tick()
	{
		CurTime += TickInterval;
		// The timer library runs from the Think hook, before the entities think.
		Timers.Run( ( name, e ) => Log?.Invoke( $"Timer '{name}' Failed: {e.Message}" ) );
		foreach ( var (name, fn) in thinkHooks.ToArray() )
		{
			try { fn(); }
			catch ( Exception e ) { Log?.Invoke( $"Hook '{name}' Failed: {e.Message}" ); }
		}
		foreach ( var n in nodes.ToArray() )
		{
			if ( !n.IsValid || !n.WantsThink || CurTime < n.NextThinkTime ) continue;
			bool custom;
			try { custom = n.Think(); }
			catch ( Exception e )
			{
				// A Lua error in ENT:Think is reported and the entity thinks again later.
				OnError?.Invoke( n, $"Wire error ({n}): {e.Message}" );
				custom = false;
			}
			if ( !custom ) n.NextThink( CurTime + WireNode.DefaultThinkInterval );
		}
	}

	/// <summary>Sets the clock directly (tests, or an engine that owns time).</summary>
	public void SetTime( double t ) => CurTime = t;
}
