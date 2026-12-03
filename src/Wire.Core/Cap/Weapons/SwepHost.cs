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
	readonly Dictionary<Entity, IrisApi> apis = new();

	SwepHost( WireWorld w )
	{
		world = w;
		gw = WeaponClasses.Register( w );
		gw.OnSetWire += OnSetWire;
		gw.OnBlastDamage += OnBlastDamage;
		gw.StargateOf ??= StargateOf;
		gw.OnRemoved += e => apis.Remove( e );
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
		WireLib.TriggerInput( ic, name, value ); // the wire layer sets the port's Value, then ENT:TriggerInput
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
			if ( gw.MadeOn( ge ) is IrisComputer made ) { scripted[d] = made; owners[made] = d; continue; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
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
		// the translated gates answer for themselves (stargate_base and its classes are scripted entities)
		if ( e is StargateBase g ) return new GateApi( g );
		// the irises are the scripted stargate_iris / goauld_iris entities (Wire.Cap.Iris)
		if ( e is not ( Wire.Cap.Iris.StargateIris or Wire.Cap.Iris.GoauldIris ) ) return null;
		if ( !apis.TryGetValue( e, out var api ) ) apis[e] = api = new IrisApi( e );
		return api;
	}

	/// <summary>The members of the translated stargate_base the GDO and the iris computer read, as the shim's <see cref="IStargateApi"/>.</summary>
	sealed class GateApi : IStargateApi
	{
		readonly StargateBase g;
		public GateApi( StargateBase gate ) { g = gate; }

		public bool IsStargate => true;
		public bool IsOpen => g.IsOpen;
		public bool NewActive => g.NewActive;
		public bool Outbound => g.Outbound;
		public bool Active => g.Active;
		public double GetWire( string name, double def, bool output ) => g.GetWire( name, def, output );
		public bool NoxDialingType => g.NoxDialingType;
		public Entity? Target => g.Target;
		public Entity? GetIris() => g.GetIris();
		public bool IsBlocked( int a, int b ) => g.IsBlocked();
		public void TriggerInput( string name, object? value ) => g.TriggerInput( name, value );
		public bool IsActivated => false;
		public void Toggle() { }
		public bool IsBusy() => false;
		public void HitIris( Entity e, Vec3 pos, Vec3 dir ) { }
	}

	/// <summary>stargate_iris / goauld_iris (scripted entities, Wire.Cap.Iris) as the shim's <see cref="IStargateApi"/>: the members the GDO and the iris computer read.</summary>
	sealed class IrisApi : IStargateApi
	{
		readonly Entity i;
		public IrisApi( Entity iris ) { i = iris; }

		public bool IsStargate => false;
		public bool IsOpen => false;
		public bool NewActive => false;
		public bool Active => false;
		public bool Outbound => false;
		public double GetWire( string name, double def, bool output ) => i.GetWire( name, def, output );
		public bool NoxDialingType => false;
		public Entity? Target => null;
		public Entity? GetIris() => null;
		public bool IsBlocked( int a, int b ) => IsActivated;
		public void TriggerInput( string name, object? value ) => i.TriggerInput( name, value );
		// the field of the entity table (Entity.IsActivated asks this API when the field is not set)
		public bool IsActivated => i["IsActivated"] is true;
		public void Toggle() => i.Toggle();
		public bool IsBusy() => i is Wire.Cap.Iris.StargateIris s ? s.IsBusy() : i is Wire.Cap.Iris.GoauldIris g && g.IsBusy();
		public void HitIris( Entity e, Vec3 pos, Vec3 dir ) => i.HitIris( e, pos, dir );
	}
}
