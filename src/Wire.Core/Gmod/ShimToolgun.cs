using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What the legacy CAF tool helpers (caf/core/shared/caf_tools.lua) and the Spacebuild stools call of the sandbox gamemode and the toolgun
// that the shim did not have yet: Player:CheckLimit / AddCount bookkeeping hooks, AddFrozenPhysicsObject, AddCleanup, PrintMessage,
// cleanup.Register, undo.*, list.Remove. The sandbox gamemode and the toolgun are the engine layer's: every call is kept under its Lua
// name and handed to a delegate of the world the engine layer sets, a world without one answers as an empty sandbox (no limits, nothing listed).

public static partial class Gmod
{
	/// <summary>HUD_PRINT* of GMod (Player:PrintMessage).</summary>
	public const int HUD_PRINTNOTIFY = 1, HUD_PRINTCONSOLE = 2, HUD_PRINTTALK = 3, HUD_PRINTCENTER = 4;
}

public sealed partial class GmodWorld
{
	/// <summary>GAP: Player:CheckLimit(name) of the sandbox gamemode (the sbox_max&lt;name&gt; convar against the count of the player); null: no limit.</summary>
	public Func<Entity, string, bool>? CheckLimitEngine;
	/// <summary>GAP: Player:AddFrozenPhysicsObject(ent, phys) of the sandbox gamemode (the unfreeze list of the player).</summary>
	public Action<Entity, Entity, PhysObj>? AddFrozenPhysicsObjectEngine;
	/// <summary>GAP: Player:AddCleanup(type, ent) of the sandbox cleanup library.</summary>
	public Action<Entity, string, object>? AddCleanupEngine;
	/// <summary>GAP: Player:PrintMessage(type, text).</summary>
	public Action<Entity, int, string>? PrintMessageEngine;
	/// <summary>GAP: undo.Finish(): the undo entry (name, player, entities and constraints) the engine layer lists for the player.</summary>
	public Action<string, Entity?, IReadOnlyList<object?>>? UndoFinishEngine;
	/// <summary>cleanup.Register(type): the cleanup types the sandbox menu lists.</summary>
	public readonly HashSet<string> CleanupTypes = new();
}

public partial class Entity
{
	/// <summary>Player:CheckLimit(name).</summary>
	public bool CheckLimit( string name ) => World.CheckLimitEngine?.Invoke( this, name ) ?? true;
	/// <summary>Player:AddFrozenPhysicsObject(ent, phys).</summary>
	public void AddFrozenPhysicsObject( Entity ent, PhysObj phys ) => World.AddFrozenPhysicsObjectEngine?.Invoke( this, ent, phys );
	/// <summary>Player:AddCleanup(type, ent) (the entity or the constraint).</summary>
	public void AddCleanup( string type, object? ent ) { if ( ent != null ) World.AddCleanupEngine?.Invoke( this, type, ent ); }
	/// <summary>Player:PrintMessage(type, text).</summary>
	public void PrintMessage( int type, string text ) => World.PrintMessageEngine?.Invoke( this, type, text );
}

/// <summary>cleanup.Register(type) of the sandbox gamemode.</summary>
public static class cleanup
{
	public static void Register( string type ) => GmodWorld.Current.CleanupTypes.Add( type );
}

/// <summary>undo.Create / AddEntity / SetPlayer / Finish of the sandbox gamemode: the entry is built here and finished by the engine layer's delegate.</summary>
public static class undo
{
	[ThreadStatic] static string? name;
	[ThreadStatic] static List<object?>? entities;
	[ThreadStatic] static Entity? player;
	public static void Create( string undoName ) { name = undoName; entities = new(); player = null; }
	/// <summary>undo.AddEntity(ent): a nil or invalid entity is skipped by GMod.</summary>
	public static void AddEntity( object? ent ) { if ( ent != null ) entities?.Add( ent ); }
	public static void SetPlayer( Entity ply ) => player = ply;
	public static void Finish()
	{
		if ( name != null ) GmodWorld.Current.UndoFinishEngine?.Invoke( name, player, entities ?? new() );
		name = null; entities = null; player = null;
	}
}

