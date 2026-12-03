using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Weapons;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap.Ramps;

/// <summary>
/// The engine glue of the ramps and the Universe bearing. The Lua (src/Wire.Core/Cap/Ramps/*) runs on the GMod shim (<see cref="GmodWorld"/>); this
/// host stands each spawned device (<see cref="CapEntityDevice"/>) of the classes in <see cref="Handles"/> on one scripted entity
/// (<see cref="GmodWorld.Attach{T}"/>), turns the wire inputs into ENT:TriggerInput and relays what the Lua puts on its wire outputs. The gate
/// the ramps look for (the shim's stargate questions) is answered by <see cref="SwepHost"/>. It contains no ramp logic.
/// </summary>
public sealed class RampHost
{
	const string Key = "cap.ramps.host";
	static readonly HashSet<string> Classes = new() { "ramp", "ramp_2", "future_ramp", "goauld_ramp", "icarus_ramp", "sgc_ramp", "sgu_ramp", "bearing" };

	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, Entity> scripted = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();

	RampHost( WireWorld w )
	{
		world = w;
		gw = RampClasses.Register( w );
		SwepHost.For( w ); // answers GmodWorld.StargateOf (the gate members the ramps read)
		gw.OnSetWire += OnSetWire;
		gw.OnRemoved += OnRemoved;
		w.AddThinkHook( Key, Tick );
	}

	public static RampHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (RampHost)h;
		var host = new RampHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => Classes.Contains( d.ClassName );
	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d )
	{
		devices.Remove( d );
		if ( scripted.Remove( d, out var e ) )
		{
			owners.Remove( e );
			gw.Enter();
			if ( e.IsValid() ) e.Remove(); // ENT:OnRemove of the scripted entity
		}
	}

	/// <summary>The scripted entity standing on the device.</summary>
	public Entity? Of( CapEntityDevice d ) { Sync(); return scripted.TryGetValue( d, out var e ) ? e : null; }

	/// <summary>ENT:TriggerInput of the ramp; true when the device is one.</summary>
	public bool Input( CapEntityDevice d, string name, object? value )
	{
		if ( Of( d ) is not { } e ) return false;
		gw.Enter();
		WireLib.TriggerInput( e, name, value ); // the wire layer sets the port's Value, then ENT:TriggerInput
		return true;
	}

	void Tick()
	{
		if ( !Live ) return;
		gw.Enter();
		AdoptScripted();
		Sync();
	}

	/// <summary>A ramp or bearing the gatespawner made with ents.Create: the engine stands a device on it (<see cref="ScriptedAdoption"/>), the Lua entity stays.</summary>
	void AdoptScripted()
	{
		foreach ( var (e, d) in ScriptedAdoption.Stand( world, gw, Classes, owners.ContainsKey ) ) { scripted[d] = e; owners[e] = d; }
	}

	void Sync()
	{
		if ( !Live ) return;
		gw.Enter();
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in scripted.Keys.Where( d => !d.IsValid ).ToList() ) Untrack( d );
		foreach ( var d in devices.ToList() )
		{
			if ( scripted.ContainsKey( d ) || d.GameEntity is not { IsValid: true } ge ) continue;
			if ( gw.MadeOn( ge ) is { } made ) { scripted[d] = made; owners[made] = d; continue; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
			var e = gw.Attach<Entity>( d.ClassName, ge );
			scripted[d] = e; owners[e] = d;
			e.Spawn();
		}
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || !d.HasPort( name, true ) ) return;
		WireLib.TriggerOutput( d, name, value is bool b ? ( b ? 1.0 : 0.0 ) : value is string s ? s : Convert.ToDouble( value ?? 0.0 ) );
	}

	// Entity:Remove of the ramp (ENT:OnRemove of sgc_ramp / icarus_ramp / goauld_ramp calls it): the engine entity goes with it.
	void OnRemoved( Entity e )
	{
		if ( owners.TryGetValue( e, out var d ) && scripted.ContainsKey( d ) && d.IsValid ) d.Remove();
	}
}
