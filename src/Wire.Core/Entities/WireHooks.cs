using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>
/// The engine hooks wire devices listen to, fed by the host: PlayerSay and PlayerLeaveVehicle. Listeners run in
/// registration order (Lua iterates a table with pairs, whose order is unspecified).
/// </summary>
public sealed class WireHooks
{
	readonly List<(object Key, Action<IGamePlayer, string> Fn)> say = new();
	readonly List<(object Key, Action<IGamePlayer, IGameEntity> Fn)> leave = new();

	readonly List<(object Key, Action<IGamePlayer, bool> Fn)> presence = new();
	readonly List<(object Key, Action<IGamePlayer, IGameEntity> Fn)> enter = new();

	readonly List<(object Key, Action<IGamePlayer, GameUserCmd> Fn)> setupMove = new();
	readonly List<(object Key, Action<IGamePlayer, string, bool> Fn)> bind = new();
	readonly List<(object Key, Func<IGameEntity, IGamePlayer, bool?> Fn)> canExit = new();
	readonly List<(object Key, Action<IGameEntity> Fn)> removed = new();
	readonly List<(object Key, Action<IGameEntity, GameDamage> Fn)> damaged = new();
	readonly List<(object Key, Action<IGamePlayer, int, bool> Fn)> keys = new();

	/// <summary>hook.Add("KeyPress" / "KeyRelease", key, fn(ply, IN_* bit, down)).</summary>
	public void OnKey( object key, Action<IGamePlayer, int, bool> fn ) { RemoveKey( key ); keys.Add( (key, fn) ); }
	public void RemoveKey( object key ) => keys.RemoveAll( s => ReferenceEquals( s.Key, key ) || Equals( s.Key, key ) );
	public void Key( IGamePlayer ply, int inKey, bool down ) { foreach ( var s in keys.ToArray() ) s.Fn( ply, inKey, down ); }

	/// <summary>hook.Add("PlayerBindDown" / "PlayerBindUp", key, fn(ply, binding, down)).</summary>
	public void OnBind( object key, Action<IGamePlayer, string, bool> fn ) { RemoveBind( key ); bind.Add( (key, fn) ); }
	public void RemoveBind( object key ) => bind.RemoveAll( s => ReferenceEquals( s.Key, key ) );
	public void PlayerBind( IGamePlayer ply, string binding, bool down ) { foreach ( var s in bind.ToArray() ) s.Fn( ply, binding, down ); }

	/// <summary>hook.Add("CanExitVehicle", key, fn(vehicle, ply)): a listener returning false stops the exit.</summary>
	public void OnCanExitVehicle( object key, Func<IGameEntity, IGamePlayer, bool?> fn ) { RemoveCanExit( key ); canExit.Add( (key, fn) ); }
	public void RemoveCanExit( object key ) => canExit.RemoveAll( s => ReferenceEquals( s.Key, key ) );
	/// <summary>hook.Run("CanExitVehicle", vehicle, ply) ~= false.</summary>
	public bool CanExitVehicle( IGameEntity vehicle, IGamePlayer ply ) { foreach ( var s in canExit.ToArray() ) if ( s.Fn( vehicle, ply ) == false ) return false; return true; }

	/// <summary>hook.Add("SetupMove", key, fn(ply, movedata, cmd)) for the wire devices: only the command is passed.</summary>
	public void OnSetupMove( object key, Action<IGamePlayer, GameUserCmd> fn ) { setupMove.RemoveAll( s => ReferenceEquals( s.Key, key ) ); setupMove.Add( (key, fn) ); }
	public void SetupMove( IGamePlayer ply, GameUserCmd cmd ) { foreach ( var s in setupMove.ToArray() ) s.Fn( ply, cmd ); }

	public void OnEntityRemoved( object key, Action<IGameEntity> fn ) { RemoveEntityRemoved( key ); removed.Add( (key, fn) ); }
	public void RemoveEntityRemoved( object key ) => removed.RemoveAll( s => ReferenceEquals( s.Key, key ) );
	/// <summary>hook.Run("EntityRemoved", ent) for the wire devices.</summary>
	public void EntityRemoved( IGameEntity ent ) { foreach ( var s in removed.ToArray() ) s.Fn( ent ); }

	public void OnEntityDamaged( object key, Action<IGameEntity, GameDamage> fn ) { RemoveEntityDamaged( key ); damaged.Add( (key, fn) ); }
	public void RemoveEntityDamaged( object key ) => damaged.RemoveAll( s => ReferenceEquals( s.Key, key ) );
	/// <summary>hook.Run("PostEntityTakeDamage", ent, dmg) for the wire devices.</summary>
	public void PostEntityTakeDamage( IGameEntity ent, GameDamage dmg ) { foreach ( var s in damaged.ToArray() ) s.Fn( ent, dmg ); }

	public void OnEnterVehicle( object key, Action<IGamePlayer, IGameEntity> fn ) { RemoveEnter( key ); enter.Add( (key, fn) ); }
	public void RemoveEnter( object key ) => enter.RemoveAll( s => ReferenceEquals( s.Key, key ) );
	/// <summary>hook.Run("PlayerEnteredVehicle", ply, vehicle) for the wire devices.</summary>
	public void PlayerEnteredVehicle( IGamePlayer ply, IGameEntity vehicle ) { foreach ( var s in enter.ToArray() ) s.Fn( ply, vehicle ); }

	/// <summary>PlayerInitialSpawn (joined = true) and PlayerDisconnected (joined = false).</summary>
	public void OnPlayerPresence( object key, Action<IGamePlayer, bool> fn ) { RemovePresence( key ); presence.Add( (key, fn) ); }
	public void RemovePresence( object key ) => presence.RemoveAll( s => ReferenceEquals( s.Key, key ) );
	public void PlayerInitialSpawn( IGamePlayer ply ) { foreach ( var s in presence.ToArray() ) s.Fn( ply, true ); }
	public void PlayerDisconnected( IGamePlayer ply ) { foreach ( var s in presence.ToArray() ) s.Fn( ply, false ); }

	public void OnPlayerSay( object key, Action<IGamePlayer, string> fn ) { RemoveSay( key ); say.Add( (key, fn) ); }
	public void RemoveSay( object key ) => say.RemoveAll( s => ReferenceEquals( s.Key, key ) );
	public void OnLeaveVehicle( object key, Action<IGamePlayer, IGameEntity> fn ) { RemoveLeave( key ); leave.Add( (key, fn) ); }
	public void RemoveLeave( object key ) => leave.RemoveAll( s => ReferenceEquals( s.Key, key ) );

	/// <summary>hook.Run("PlayerSay", ply, text) for the wire devices.</summary>
	public void PlayerSay( IGamePlayer ply, string text ) { foreach ( var s in say.ToArray() ) s.Fn( ply, text ); }
	/// <summary>hook.Run("PlayerLeaveVehicle", ply, vehicle) for the wire devices.</summary>
	public void PlayerLeaveVehicle( IGamePlayer ply, IGameEntity vehicle ) { foreach ( var s in leave.ToArray() ) s.Fn( ply, vehicle ); }
}
