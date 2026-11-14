using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// The engine glue of the staff, zat and GDO weapons and the iris computer. The Lua (src/Wire.Core/Cap/Weapons/*) runs on the GMod shim
/// (<see cref="GmodWorld"/>); this host stands each spawned iris_computer device (<see cref="CapEntityDevice"/>) on one scripted
/// <see cref="IrisComputer"/> (<see cref="GmodWorld.Attach{T}"/>), answers the shim's stargate questions (<see cref="GmodWorld.StargateOf"/>,
/// the GAP of ShimStargate.cs) from the stargate simulation, and turns what the translated code raises into wire outputs and engine damage.
/// It contains no weapon and no iris computer logic.
/// </summary>
public sealed class SwepHost
{
	const string Key = "cap.swep.host";
	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, IrisComputer> scripted = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();
	readonly Dictionary<CapEntityDevice, GateApi> apis = new();

	SwepHost( WireWorld w )
	{
		world = w;
		gw = WeaponClasses.Register( w );
		gw.OnSetWire += OnSetWire;
		gw.OnBlastDamage += OnBlastDamage;
		gw.StargateOf ??= StargateOf;
		w.AddThinkHook( Key, Tick );
	}

	public static SwepHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (SwepHost)h;
		var host = new SwepHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.ClassName == "iris_computer";

	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d )
	{
		devices.Remove( d );
		apis.Remove( d );
		if ( scripted.Remove( d, out var e ) )
		{
			owners.Remove( e );
			gw.Enter();
			if ( e.IsValid() ) e.Remove(); // ENT:OnRemove of the scripted entity
		}
	}

	/// <summary>The scripted iris_computer standing on the device.</summary>
	public IrisComputer? ComputerOf( CapEntityDevice d ) { Sync(); return scripted.TryGetValue( d, out var e ) ? e : null; }
	public IEnumerable<IrisComputer> Computers { get { Sync(); return scripted.Values; } }

	/// <summary>ENT:TriggerInput of the computer; true when the device is one.</summary>
	public bool Input( CapEntityDevice d, string name, object? value )
	{
		if ( ComputerOf( d ) is not { } ic ) return false;
		gw.Enter();
		ic.TriggerInput( name, value );
		return true;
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
			var e = gw.Attach<IrisComputer>( d.ClassName, ge );
			scripted[d] = e; owners[e] = d;
			e.Spawn();
		}
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || !d.HasPort( name, true ) ) return;
		WireLib.TriggerOutput( d, name, value is bool b ? ( b ? 1.0 : 0.0 ) : value is string s ? s : Convert.ToDouble( value ?? 0.0 ) );
	}

	void OnBlastDamage( Entity? inflictor, Entity? attacker, Vec3 pos, double radius, double damage )
		=> world.GameOrEmpty.BlastDamage( inflictor?.Backing, attacker?.Backing as IGamePlayer, pos, radius, damage );

	// ---- the stargate members the scripts read (ShimStargate.cs) ----

	IStargateApi? StargateOf( Entity e )
	{
		if ( e.Backing == null || world.Game?.NodeOf( e.Backing ) is not CapEntityDevice d ) return null;
		if ( d.Kind is not (CapKind.Gate or CapKind.Iris) ) return null;
		if ( !apis.TryGetValue( d, out var api ) ) apis[d] = api = new GateApi( this, d );
		return api;
	}

	Entity? Wrapped( CapEntityDevice? d ) => d?.GameEntity is { } g ? gw.Wrap( g ) : null;

	/// <summary>stargate_base / stargate_iris of the stargate simulation as the shim's <see cref="IStargateApi"/>.</summary>
	sealed class GateApi : IStargateApi
	{
		readonly SwepHost h;
		readonly CapEntityDevice d;
		public GateApi( SwepHost host, CapEntityDevice dev ) { h = host; d = dev; }
		StargateHost Sg => StargateHost.For( h.world );

		public bool IsStargate => d.Kind == CapKind.Gate;
		public bool IsOpen => d.OpenFlag;
		public bool NewActive => d.ActiveFlag;
		public bool Active => d.ActiveFlag;
		public double GetWire( string name, double def, bool output )
		{
			if ( !output ) return def; // the inputs of a gate are not read back by the scripts
			return d.Outputs != null && d.Outputs.TryGetValue( name, out var o ) && o.Value is double v ? v : def;
		}
		public bool Outbound => d.ActiveFlag && !d.InboundFlag;
		// GAP: the simulation has no Nox dialling type (stargate_base.NoxDialingType).
		public bool NoxDialingType => false;
		public Entity? Target => h.Wrapped( Sg.GateOf( d )?.Partner is { } p ? Sg.DeviceOf( p ) : null );
		public Entity? GetIris() { Sg.Sync(); return h.Wrapped( Sg.IrisEntityOf( d ) ); }
		public bool IsBlocked( int a, int b ) { Sg.Sync(); return Sg.IrisEntityOf( d ) is { } i && i.ActiveFlag || d.IrisOn; }
		public void TriggerInput( string name, object? value ) => d.TriggerInput( name, value ?? 0.0, null );
		public bool IsActivated => d.ActiveFlag;
		public void Toggle() => d.IrisEntityToggle();
		public bool IsBusy() => d.IrisBusy;
		// GAP: the native iris has no hit effect call (stargate_iris ENT:HitIris plays the hit sound and effect).
		public void HitIris( Entity e, Vec3 pos, Vec3 dir ) { }
	}
}
