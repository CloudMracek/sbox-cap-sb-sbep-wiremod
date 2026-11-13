using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>
/// The server side of GMod's numpad library as wire devices use it: impulses registered per player and key
/// (numpad.OnDown / OnUp), fired when the engine reports a key (Press / Release) or a device activates a key
/// itself (numpad.Activate / Deactivate, used by the Numpad Output).
/// </summary>
public sealed class WireNumpad
{
	sealed record Impulse( int Id, object? Player, int Key, bool Down, Func<bool> Fn );
	readonly List<Impulse> impulses = new();
	int nextId = 1;
	/// <summary>numpad.GetModifiedKey, when the host maps keys per player; identity by default.</summary>
	public Func<object?, int, int> ModifiedKey { get; set; } = ( _, k ) => k;

	/// <summary>numpad.OnDown / OnUp: returns the impulse id for <see cref="Remove"/>.</summary>
	public int On( object? player, int key, bool down, Func<bool> fn )
	{
		int id = nextId++;
		impulses.Add( new Impulse( id, player, key, down, fn ) );
		return id;
	}
	public int OnDown( object? player, int key, Func<bool> fn ) => On( player, key, true, fn );
	public int OnUp( object? player, int key, Func<bool> fn ) => On( player, key, false, fn );
	public void Remove( int id ) => impulses.RemoveAll( i => i.Id == id );

	/// <summary>numpad.Activate(ply, key): runs the down impulses of that player's key.</summary>
	public void Press( object? player, int key ) => Fire( player, key, true );
	/// <summary>numpad.Deactivate(ply, key): runs the up impulses of that player's key.</summary>
	public void Release( object? player, int key ) => Fire( player, key, false );

	void Fire( object? player, int key, bool down )
	{
		foreach ( var i in impulses.ToArray() )
			if ( i.Down == down && i.Key == key && ReferenceEquals( i.Player, player ) )
				i.Fn();
	}
}
