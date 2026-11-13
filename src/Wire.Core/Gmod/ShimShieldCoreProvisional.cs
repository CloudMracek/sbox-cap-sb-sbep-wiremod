using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// PROVISIONAL: the libs the shield_core port calls under their Lua names. The StarGate libs belong to the
// StarGate.Trace / IsInShield port and concommand to the Util.Misc shim; when those land, delete the duplicate here and keep the call sites.

/// <summary>concommand.Add(name, fn(ply, cmd, args)).</summary>
public static class concommand
{
	public static void Add( string name, Action<Entity, string, string[]> fn ) => GmodWorld.Current.ConCommands[name] = fn;
}

public sealed partial class GmodWorld
{
	public readonly Dictionary<string, Action<Entity, string, string[]>> ConCommands = new();
	/// <summary>A player ran a console command: the registered function gets (ply, cmd, args).</summary>
	public bool RunConCommand( Entity ply, string cmd, params string[] args )
	{
		if ( !ConCommands.TryGetValue( cmd, out var fn ) ) return false;
		Enter();
		fn( ply, cmd, args );
		return true;
	}
}

/// <summary>numpad.Register(name, fn(ply, ent)) / numpad.OnDown(ply, key, name, ent): the numpad of the owner presses call fn.</summary>
public static class numpad
{
	public static readonly Dictionary<string, Action<Entity, Entity>> Registered = new();
	public static readonly List<(Entity? Ply, int Key, string Name, Entity Ent)> Down = new();
	public static void Register( string name, Action<Entity, Entity> fn ) => Registered[name] = fn;
	public static void OnDown( Entity? ply, double key, string name, Entity ent ) => Down.Add( (ply, (int)key, name, ent) );
	/// <summary>The engine layer: the key went down for the player.</summary>
	public static void Press( Entity ply, int key )
	{
		foreach ( var d in Down.ToArray() ) if ( d.Ply == ply && d.Key == key && Registered.TryGetValue( d.Name, out var fn ) && d.Ent.IsValid() ) fn( ply, d.Ent );
	}
}

/// <summary>debugoverlay.Line(start, end, time, color): GAP, a debug draw of the engine layer; nothing is drawn.</summary>
public static class debugoverlay
{
	public static void Line( Vec3 start, Vec3 end, double time, WireColor color ) { }
}

public static partial class StarGate
{
	/// <summary>StarGate.IsInsideShieldCore(ent, core) (server/cap.lua); IsInEllipsoid / IsInCuboid / IsInAltantisoid are StarGateSharedCap.cs.</summary>
	public static bool IsInsideShieldCore( Entity ent, Entity core )
	{
		var c = (IShieldCoreShape)core;
		if ( c.ShShap == 1 ) return IsInEllipsoid( ent.GetPos(), core, c.CoreSize );
		if ( c.ShShap == 2 ) return !IsInCuboid( ent.GetPos(), core, c.CoreSize ); // why NOT?? onclient it work correct, strange.
		if ( c.ShShap == 3 ) return IsInAltantisoid( ent.GetPos(), core, c.CoreSize );
		return false;
	}
}
