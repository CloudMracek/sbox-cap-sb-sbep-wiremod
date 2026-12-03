using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// The engine glue of the stationary railgun. The Lua (<see cref="StationaryRailgun"/>) runs on the GMod shim (<see cref="GmodWorld"/>); this
/// host stands each spawned stationary_railgun device (<see cref="CapEntityDevice"/>) on one scripted entity (<see cref="GmodWorld.Attach{T}"/>),
/// does the tail of ENT:SpawnFunction for it (Stand, Turn, Cann, Owner), converts the wire inputs, the use key and the bullets the Lua fires
/// (<see cref="GmodWorld.OnFireBullets"/>) into engine calls and relays the Bullet_tracer effect to the engine's beam. It holds no railgun logic.
/// </summary>
public sealed class RailgunHost
{
	const string Key = "cap.railgun.host";
	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, StationaryRailgun> scripted = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();
	readonly Random rng = new( 17 );
	/// <summary>The bullets the railguns of the world fired (a statistic of the glue).</summary>
	public int Shots;

	RailgunHost( WireWorld w )
	{
		world = w;
		gw = WeaponClasses.Register( w );
		gw.OnSetWire += OnSetWire;
		gw.OnEffect += OnEffect;
		gw.OnRemoved += OnRemoved;
		var prev = gw.OnFireBullets;
		gw.OnFireBullets = ( e, b ) => { if ( !OnFireBullets( e, b ) ) prev?.Invoke( e, b ); };
		w.AddThinkHook( Key, Tick );
	}

	public static RailgunHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (RailgunHost)h;
		var host = new RailgunHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.ClassName == "stationary_railgun";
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

	/// <summary>The scripted stationary_railgun standing on the device.</summary>
	public StationaryRailgun? Of( CapEntityDevice d ) { Sync(); return scripted.TryGetValue( d, out var e ) ? e : null; }

	/// <summary>ENT:TriggerInput of the railgun; true when the device is one.</summary>
	public bool Input( CapEntityDevice d, string name, object? value )
	{
		if ( Of( d ) is not { } rg ) return false;
		gw.Enter();
		if ( name == "Entity" ) value = value is WireEntityRef { Target: IGameEntity ge } ? gw.Wrap( ge ) : value is IGameEntity g2 ? gw.Wrap( g2 ) : null;
		WireLib.TriggerInput( rg, name, value ); // the wire layer sets the port's Value, then ENT:TriggerInput
		return true;
	}

	/// <summary>ENT:Use(ply, caller) of the railgun.</summary>
	public void Use( CapEntityDevice d, IGamePlayer? ply )
	{
		if ( Of( d ) is not { } rg || ply == null ) return;
		gw.Enter();
		rg.Use( gw.Wrap( ply ) );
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
			if ( gw.MadeOn( ge ) is StationaryRailgun made ) { scripted[d] = made; owners[made] = d; continue; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
			var e = gw.Attach<StationaryRailgun>( d.ClassName, ge );
			scripted[d] = e; owners[e] = d;
			e.Spawn();
			// ENT:SpawnFunction after ents.Create / Spawn / Activate (the engine made the stand)
			e.Stand = e;
			var phys = e.Stand.GetPhysicsObject();
			if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );
			var ply = d.Ply is { } p ? gw.Wrap( p ) : null;
			( e.Turn, e.Cann ) = e.SpawnRest( ply );
			e.Owner = ply;
		}
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || !d.HasPort( name, true ) ) return;
		WireLib.TriggerOutput( d, name, value is bool b ? ( b ? 1.0 : 0.0 ) : value is string s ? s : Convert.ToDouble( value ?? 0.0 ) );
	}

	// Entity:Remove of the stand (Think of the railgun without Turn / Cann, ENT:OnRemove): the engine entity goes with it.
	void OnRemoved( Entity e )
	{
		if ( owners.TryGetValue( e, out var d ) && scripted.ContainsKey( d ) && d.IsValid ) d.Remove();
	}

	// util.Effect("Bullet_tracer"): the engine draws the beam (CapFx "tracer") from the shot position to the hit.
	void OnEffect( string name, EffectData fx )
	{
		if ( name != "Bullet_tracer" ) return;
		var d = scripted.FirstOrDefault( kv => kv.Value.ShootPos == fx.Start ).Key;
		if ( d != null ) CapFxBus.For( world ).Raise( d, "tracer", fx.Start, fx.Origin );
	}

	// Entity:FireBullets of the Cann: one hitscan bullet with the spread of the table, its damage on what it hits.
	bool OnFireBullets( Entity e, GameBullet b )
	{
		var d = scripted.FirstOrDefault( kv => kv.Value.Cann == e ).Key;
		if ( d == null ) return false;
		for ( var i = 0; i < b.Num; i++ )
		{
			var spread = new Vec3( ( rng.NextDouble() * 2 - 1 ) * b.Spread.X, ( rng.NextDouble() * 2 - 1 ) * b.Spread.Y, 0 );
			var tr = world.GameOrEmpty.TraceLine( new TraceData { Start = b.Src, EndPos = b.Src + ( b.Dir + spread ) * 56756, Filter = d.GameEntity != null ? new[] { d.GameEntity } : Array.Empty<IGameEntity>() } );
			if ( tr.Hit && tr.Entity is { IsValid: true } hit && !hit.IsWorld() ) hit.TakeDamage( b.Damage, d.Ply as IGameEntity, d.GameEntity );
			Shots++;
		}
		return true;
	}
}
