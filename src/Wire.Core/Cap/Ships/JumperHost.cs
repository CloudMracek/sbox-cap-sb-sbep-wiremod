using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Wire.Cap.Weapons;

namespace Wire.Cap.Ships;

/// <summary>
/// The engine glue of the puddle jumper. The Lua (<see cref="PuddleJumper"/>) runs on the GMod shim (<see cref="GmodWorld"/>); this host stands each
/// spawned puddle_jumper device (<see cref="CapEntityDevice"/>) on one scripted entity, converts the wire input and the use key into the calls of ENT:TriggerInput
/// and ENT:Use, and sends the wire outputs the Lua sets back to the device. It holds no overloader logic.
/// </summary>
public sealed class JumperHost
{
	const string Key = "cap.jumper.host";
	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, PuddleJumper> scripted = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();

	JumperHost( WireWorld w )
	{
		world = w;
		gw = WeaponClasses.Register( w );
		gw.OnSetWire += OnSetWire;
		gw.OnRemoved += OnRemoved;
		w.AddThinkHook( Key, Tick );
	}

	public static JumperHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (JumperHost)h;
		var host = new JumperHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.ClassName == "puddle_jumper";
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

	/// <summary>The scripted gate_overloader standing on the device.</summary>
	public PuddleJumper? Of( CapEntityDevice d ) { Sync(); return scripted.TryGetValue( d, out var e ) ? e : null; }

	/// <summary>ENT:TriggerInput of the jumper; true when the device is one.</summary>
	public bool Input( CapEntityDevice d, string name, object? value )
	{
		if ( Of( d ) is not { } o ) return false;
		gw.Enter();
		WireLib.TriggerInput( o, name, value ); // the wire layer sets the port's Value, then ENT:TriggerInput
		return true;
	}

	/// <summary>ENT:Use of the jumper.</summary>
	public void Use( CapEntityDevice d, IGamePlayer? ply )
	{
		if ( Of( d ) is not { } o || ply == null ) return;
		gw.Enter();
		o.Use( gw.Wrap( ply ) );
	}

	void Tick()
	{
		if ( !Live ) return;
		gw.Enter();
		Sync();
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
			if ( gw.MadeOn( ge ) is PuddleJumper made ) { scripted[d] = made; owners[made] = d; continue; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
			var e = gw.Attach<PuddleJumper>( d.ClassName, ge );
			scripted[d] = e; owners[e] = d;
			e.Owner = d.Ply is { } p ? gw.Wrap( p ) : null;
			e.Spawn();
			// ENT:SpawnFunction after ents.Create / Spawn / Activate (the engine made the body): the doors, the button and the shield generator
			if ( e.Owner != null ) e.HangarSpawn( e.Owner );
		}
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || !d.HasPort( name, true ) ) return;
		WireLib.TriggerOutput( d, name, value is bool b ? ( b ? 1.0 : 0.0 ) : value is string s ? s : Convert.ToDouble( value ?? 0.0 ) );
	}

	// Entity:Remove of the jumper (Destruct): the engine entity goes with it.
	void OnRemoved( Entity e )
	{
		if ( owners.TryGetValue( e, out var d ) && scripted.ContainsKey( d ) && d.IsValid ) d.Remove();
	}
}
