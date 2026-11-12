using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.E2.Lib;

namespace Wire.Sbox;

/// <summary>
/// Owns the scene's <see cref="WireWorld"/> and drives its clock from the fixed update, host only.
/// Gates and devices live in the world; their GameObjects only carry a <see cref="WireEntity"/>.
///
/// It also feeds the GMod hooks E2's entity.lua listens to (<see cref="EntityLib"/>'s entry points):
/// - OnEntityCreated: the gamemode's ISpawnEvents.OnPostSpawn (objects spawned by players).
/// - EntityRemoved: polled; destroyed objects wire has seen (see <see cref="SboxGameWorld.Reap"/>).
/// - PlayerEnteredVehicle / PlayerLeaveVehicle: IControlEvents (seats, and props driven with the drive tool).
/// - PhysgunPickup / PhysgunDrop: polled from each Physgun's grab state.
/// - OnPlayerPhysicsPickup / OnPlayerPhysicsDrop: polled from PlayerCarry.Held. S&amp;box gives no
///   "thrown" flag, so drops always report not thrown.
/// - GravGunOnPickedUp / GravGunOnDropped: there is no gravity gun in the Sandbox gamemode, so never called.
/// </summary>
public sealed class WireSystem : GameObjectSystem<WireSystem>, Global.ISpawnEvents, Global.IControlEvents
{
	public WireWorld World { get; } = new();
	readonly SboxGameWorld game;

	public WireSystem( Scene scene ) : base( scene )
	{
		World.Log = m => Log.Info( $"[wire] {m}" );
		World.OnError = ( n, m ) => Log.Warning( $"[wire] {n}: {m}" );
		// Entity, ranger, find and server gates see the scene through this (host only, like the gates).
		game = new SboxGameWorld( scene ) { Clock = () => World.CurTime };
		World.Game = game;
		Listen( Stage.StartFixedUpdate, 20, Tick, "WireTick" );
	}

	void Tick()
	{
		if ( !Networking.IsHost ) return;
		PollHolds();
		foreach ( var dead in game.Reap() ) EntityLib.EntityRemoved( World, dead );
		World.TickInterval = Time.Delta;
		World.Tick();
	}

	// ---- polled holds ----

	readonly Dictionary<Component, (IGamePlayer Player, IGameEntity Ent)> physgunHolds = new();
	readonly Dictionary<Component, (IGamePlayer Player, IGameEntity Ent)> carryHolds = new();

	void PollHolds()
	{
		var guns = Scene.GetAll<Physgun>().Select( g => (Component)g ).ToList();
		Poll( physgunHolds, guns, c =>
		{
			var g = (Physgun)c;
			return (g.Owner?.GameObject, g._state.Active ? g._state.GameObject : null);
		}, EntityLib.PhysgunPickup, EntityLib.PhysgunDrop );

		var carries = Scene.GetAll<PlayerCarry>().Select( c => (Component)c ).ToList();
		Poll( carryHolds, carries, c =>
		{
			var pc = (PlayerCarry)c;
			return (pc.Player?.GameObject, pc.Held);
		}, EntityLib.OnPlayerPhysicsPickup, ( w, p, e ) => EntityLib.OnPlayerPhysicsDrop( w, p, e, false ) );
	}

	void Poll( Dictionary<Component, (IGamePlayer Player, IGameEntity Ent)> holds, List<Component> holders,
		System.Func<Component, (GameObject Player, GameObject Held)> read,
		System.Action<WireWorld, IGamePlayer, IGameEntity> pickup, System.Action<WireWorld, IGamePlayer, IGameEntity> drop )
	{
		var now = new Dictionary<Component, (IGamePlayer Player, IGameEntity Ent)>();
		foreach ( var h in holders )
		{
			if ( !h.IsValid() ) continue;
			var (pgo, held) = read( h );
			if ( game.Wrap( pgo ) is IGamePlayer ply && game.Wrap( held ) is { } ent ) now[h] = (ply, ent);
		}
		foreach ( var (h, old) in holds )
			if ( !now.TryGetValue( h, out var cur ) || cur.Ent != old.Ent ) drop( World, old.Player, old.Ent );
		foreach ( var (h, cur) in now )
			if ( !holds.TryGetValue( h, out var old ) || old.Ent != cur.Ent ) pickup( World, cur.Player, cur.Ent );
		holds.Clear();
		foreach ( var kv in now ) holds[kv.Key] = kv.Value;
	}

	// ---- gamemode events ----

	void Global.ISpawnEvents.OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		if ( !Networking.IsHost || e.Objects == null ) return;
		var seen = new HashSet<IGameEntity>();
		foreach ( var go in e.Objects )
			if ( game.Wrap( go ) is { } ent && seen.Add( ent ) ) EntityLib.EntityCreated( World, ent );
	}

	void Global.IControlEvents.OnControlStarted( ControlEvent e )
	{
		if ( Networking.IsHost && game.Wrap( e.Player?.GameObject ) is IGamePlayer ply && game.Wrap( e.Target ) is { } veh )
			EntityLib.PlayerEnteredVehicle( World, ply, veh );
	}

	void Global.IControlEvents.OnControlStopped( ControlEvent e )
	{
		if ( Networking.IsHost && game.Wrap( e.Player?.GameObject ) is IGamePlayer ply && game.Wrap( e.Target ) is { } veh )
			EntityLib.PlayerLeaveVehicle( World, ply, veh );
	}
}
