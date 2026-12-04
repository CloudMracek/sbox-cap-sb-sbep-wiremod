using System;
using System.Collections.Generic;
using System.Linq;

using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap.GateExtras;

/// <summary>
/// The engine glue of the gatespawner extras (floorchevron, brazier, kino_dispenser, mobile_dhd, gravitycontroller, destiny_console). Same pattern as
/// RampHost: stands each device (<see cref="CapEntityDevice"/>) on one scripted entity, relays ENT:TriggerInput and the wire outputs. No device logic.
/// </summary>
public sealed class GateExtrasHost
{
	const string Key = "cap.gateextras.host";
	static readonly HashSet<string> Classes = new() { "floorchevron", "brazier", "kino_dispenser", "mobile_dhd", "gravitycontroller", "destiny_console",
		// lua/entities of Cap/Ents
		"sg_adrenaline_thrown", "call_forwarding_device", "comstones_stone", "comstones_tablet", "virus", "minidrone_platform", "naquadah_bottle", "zpm_mk3", "naquadah_generator", "naq_gen_mk2", "tampered_zpm", "zpmhub", "asuran_zpm_hub", "sgc_zpm_hub", "anti_prior", "asgard_beam", "ashen_defence", "black_hole_power", "ori_beam_cannon", "directional_nuke", "lantean_holo", "sg_turret_base", "sg_turret_part", "sg_turret_destsmall", "sg_turret_destmed", "sg_turret_destmain", "sg_turret_shiprail", "sg_turret_tollan", "drone_launcher", "launcher_drones", "ancient_obelisk", "lucian_door_opener", "ag_3", "apple_core", "control_chair", "dakara_building", "kino_ball", "telchak", "wraith_bomb", "staff_stationary", "staff_stationary_part", "sodan_obelisk", "ship_hangar", "arthur_mantle", "horizon", "ori_satellite", "molecular_construction_device", "asuran_gate_weapon", "destiny_timer" };

	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, Entity> scripted = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();

	GateExtrasHost( WireWorld w )
	{
		world = w;
		gw = GateExtrasClasses.Register( w );
		gw.OnSetWire += OnSetWire;
		gw.OnRemoved += OnRemoved;
		w.AddThinkHook( Key, Tick );
	}

	public static GateExtrasHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (GateExtrasHost)h;
		var host = new GateExtrasHost( w );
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

	/// <summary>ENT:TriggerInput of the device; true when the device is one.</summary>
	public bool Input( CapEntityDevice d, string name, object? value )
	{
		if ( Of( d ) is not { } e ) return false;
		gw.Enter();
		e.TriggerInput( name, value );
		return true;
	}

	/// <summary>ENT:Use(activator) of the scripted entity (the +use key on the engine entity), through its own ent.Use = function() override when a script set one.</summary>
	public bool Use( CapEntityDevice d, IGamePlayer? ply )
	{
		if ( Of( d ) is not { } e || ply == null ) return false;
		gw.Enter();
		e.CallUse( gw.Wrap( ply ) );
		return true;
	}

	void Tick()
	{
		if ( !Live ) return;
		gw.Enter();
		AdoptScripted();
		Sync();
	}

	/// <summary>A device the gatespawner made with ents.Create: the engine stands a device on it (<see cref="ScriptedAdoption"/>), the Lua entity stays.</summary>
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
			if ( gw.MadeOn( ge ) is { } made ) { scripted[d] = made; owners[made] = d; Wire.Cap.Stargate.GateHost.For( world ).Adopt( d, made ); continue; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
			var e = gw.Attach<Entity>( d.ClassName, ge );
			scripted[d] = e; owners[e] = d;
			e.Spawn();
			// its children (the env_fire and gmod_light of a brazier ...) reach the clients as the parts of a gate do (GateHost.Snapshot)
			Wire.Cap.Stargate.GateHost.For( world ).Adopt( d, e );
		}
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || !d.HasPort( name, true ) ) return;
		WireLib.TriggerOutput( d, name, value is bool b ? ( b ? 1.0 : 0.0 ) : value is string s ? s : Convert.ToDouble( value ?? 0.0 ) );
	}

	// Entity:Remove of the device (ENT:OnRemove of sgc_ramp / icarus_ramp / goauld_ramp calls it): the engine entity goes with it.
	void OnRemoved( Entity e )
	{
		if ( owners.TryGetValue( e, out var d ) && scripted.ContainsKey( d ) && d.IsValid ) d.Remove();
	}
}
