using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// The engine glue of the MALP. The Lua (<see cref="Malp"/>) runs on the GMod shim (<see cref="GmodWorld"/>); this host stands each
/// spawned malp device (<see cref="CapEntityDevice"/>) on one scripted entity, sends the wire outputs the Lua sets back to the device. It holds no MALP logic.
/// </summary>
public sealed class MalpHost
{
	const string Key = "cap.malp.host";
	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, Malp> scripted = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();

	MalpHost( WireWorld w )
	{
		world = w;
		gw = WeaponClasses.Register( w );
		gw.OnSetWire += OnSetWire;
		gw.OnRemoved += OnRemoved;
		w.AddThinkHook( Key, Tick );
	}

	public static MalpHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (MalpHost)h;
		var host = new MalpHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.ClassName == "malp";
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

	/// <summary>The scripted malp standing on the device.</summary>
	public Malp? Of( CapEntityDevice d ) { Sync(); return scripted.TryGetValue( d, out var e ) ? e : null; }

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
			if ( gw.MadeOn( ge ) is Malp made ) { scripted[d] = made; owners[made] = d; continue; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
			var e = gw.Attach<Malp>( d.ClassName, ge );
			scripted[d] = e; owners[e] = d;
			var ply = d.Ply is { } p ? gw.Wrap( p ) : null;
			e.Spawn();
			// ENT:SpawnFunction after ents.Create / Spawn / Activate (the engine made the body)
			e.Owner = ply;
			e.SpawnWheels( ply ); // Spawn the wheels
			e.SpawnCamera( null, ply ); // Spawn the camera prop
			e.SpawnCamStand( null, ply ); // Spawn the camera stand
			e.SpawnRTCam( null, ply );
		}
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || !d.HasPort( name, true ) ) return;
		WireLib.TriggerOutput( d, name, value is bool b ? ( b ? 1.0 : 0.0 ) : value is string s ? s : Convert.ToDouble( value ?? 0.0 ) );
	}

	// Entity:Remove of the MALP (Destruct): the engine entity goes with it.
	void OnRemoved( Entity e )
	{
		if ( owners.TryGetValue( e, out var d ) && scripted.ContainsKey( d ) && d.IsValid ) d.Remove();
	}
}
