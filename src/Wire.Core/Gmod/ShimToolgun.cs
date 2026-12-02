using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// What the legacy CAF tool helpers (caf/core/shared/caf_tools.lua) and the Spacebuild / SBEP stools call of the sandbox gamemode and the
// toolgun: Player:CheckLimit / GetCount / AddCount / LimitHit (gamemodes/sandbox/gamemode/player_extension.lua), Player:AddFrozenPhysicsObject,
// Player:AddCleanup + cleanup.* (gamemodes/sandbox/gamemode/cleanup.lua), undo.* (undo.lua), Player:PrintMessage, Entity:CallOnRemove and the
// ghost entity of the toolgun (weapons/gmod_tool/stool.lua: ToolObj:MakeGhostEntity / ReleaseGhostEntity). The sandbox Lua is not in sources/, so the bodies are
// written from the sandbox gamemode of GMod 13 under the original names. What the sandbox leaves to the engine (the client UI, the unfreeze
// of physics objects, the entry list of the undo panel) is handed to the delegates of the world the engine layer sets.

public static partial class Gmod
{
	/// <summary>HUD_PRINT* of GMod (Player:PrintMessage).</summary>
	public const int HUD_PRINTNOTIFY = 1, HUD_PRINTCONSOLE = 2, HUD_PRINTTALK = 3, HUD_PRINTCENTER = 4;
}

/// <summary>One entry of the undo list: `Current_Undo = { Name, Entities, Functions, Owner }` of undo.lua.</summary>
public sealed class UndoEntry
{
	public string Name = "";
	public Entity? Owner;
	public readonly List<object?> Entities = new();
	/// <summary>undo.AddFunction( fn, ... ): fn( undo, ... ) returns false to stop the undo.</summary>
	public readonly List<Func<UndoEntry, bool?>> Functions = new();
	/// <summary>undo.SetCustomUndoText( text ).</summary>
	public string? CustomText;
}

public sealed partial class GmodWorld
{
	/// <summary>Player:CheckLimit(name) override of the engine layer (its own limit bookkeeping); null: the sandbox gamemode body (sbox_max&lt;name&gt; against GetCount).</summary>
	public Func<Entity, string, bool>? CheckLimitEngine;
	/// <summary>Player:AddFrozenPhysicsObject(ent, phys): the engine layer sees every entry the sandbox list takes.</summary>
	public Action<Entity, Entity, PhysObj>? AddFrozenPhysicsObjectEngine;
	/// <summary>Player:AddCleanup(type, ent): the engine layer sees every entry cleanup.Add takes (the entity or the constraint).</summary>
	public Action<Entity, string, object>? AddCleanupEngine;
	/// <summary>Player:PrintMessage(type, text): the client prints it (HUD_PRINT*), the engine layer shows it.</summary>
	public Action<Entity, int, string>? PrintMessageEngine;
	/// <summary>undo.Finish(): the engine layer sees every finished entry (name, player, entities and constraints).</summary>
	public Action<string, Entity?, IReadOnlyList<object?>>? UndoFinishEngine;
	/// <summary>util.IsValidProp(model): the engine layer knows ragdolls and effects; null: every named model is one.</summary>
	public Func<string, bool>? IsValidPropEngine;
	/// <summary>ents.CreateClientProp(model): the client prop the ghost of a tool is; null: ents.Create( "prop_physics" ).</summary>
	public Func<string, Entity?>? CreateClientPropEngine;

	/// <summary>cleanup.Register(type): the cleanup types the sandbox menu lists (cleanup_types).</summary>
	public readonly HashSet<string> CleanupTypes = new();
	/// <summary>g_SBoxObjects[ UniqueID ][ type ]: what Player:AddCount counted.</summary>
	internal readonly Dictionary<string, Dictionary<string, List<Entity>>> SBoxObjects = new();
	/// <summary>The NetworkedInt "Count.&lt;type&gt;" of a player is the client's copy of the count (GetCount sets it).</summary>
	/// <summary>g_CleanupList[ UniqueID ][ type ]: what Player:AddCleanup listed.</summary>
	internal readonly Dictionary<string, Dictionary<string, List<object>>> CleanupList = new();
	/// <summary>PlayerUndo[ UniqueID ]: the finished undo entries of a player, oldest first.</summary>
	internal readonly Dictionary<string, List<UndoEntry>> PlayerUndo = new();
	/// <summary>self.FrozenPhysicsObjects of a player.</summary>
	internal readonly Dictionary<Entity, List<(Entity Ent, PhysObj Phys)>> FrozenPhysicsObjects = new();
	/// <summary>Player:PrintMessage log in the order they were sent (type, text): what the client of the player would print.</summary>
	public readonly List<(Entity Ply, int Type, string Text)> PrintedMessages = new();
}

public partial class Entity
{
	/// <summary>cvars.Number( "sbox_max" .. str, 0 ) of the sandbox limit: a convar nobody created is 0.</summary>
	static double SboxMax( GmodWorld w, string str ) => w.ConVars.TryGetValue( "sbox_max" + str, out var c ) ? c.GetFloat() : 0;

	/// <summary>
	/// Player:CheckLimit(str) of player_extension.lua: no limit in single player or when sbox_max&lt;str&gt; is negative, otherwise the player
	/// may have at most that many of them (GetCount(str) &gt; c - 1 is the limit hit, with the LimitHit hint on the client).
	/// </summary>
	public bool CheckLimit( string str )
	{
		if ( World.CheckLimitEngine is { } eng ) return eng( this, str );
		// No limits in single player
		if ( game.SinglePlayer() ) return true;
		var c = SboxMax( World, str );
		if ( c < 0 ) return true;
		if ( GetCount( str ) > c - 1 )
		{
			if ( !World.IsClient ) LimitHit( str );
			return false;
		}
		return true;
	}

	/// <summary>Player:LimitHit(str): the client shows the "hit the limit" hint.</summary>
	public void LimitHit( string str ) => SendLua( "hook.Run('LimitHit','" + str + "')" );

	/// <summary>
	/// Player:GetCount(str, minus): the valid entities counted with AddCount (the removed ones are dropped from the list); the client's copy
	/// is the NetworkedInt "Count.str" (this value less minus).
	/// </summary>
	public int GetCount( string str, int minus = 0 )
	{
		if ( World.IsClient ) return GetNetworkedInt( "Count." + str, 0 );
		if ( !IsValid() ) return 0;
		var key = this.UniqueID();
		if ( !World.SBoxObjects.TryGetValue( key, out var tab ) || !tab.TryGetValue( str, out var list ) )
		{
			SetNetworkedInt( "Count." + str, 0 );
			return 0;
		}
		list.RemoveAll( v => !v.IsValid() );
		var c = list.Count;
		SetNetworkedInt( "Count." + str, c - minus );
		return c;
	}

	/// <summary>Player:AddCount(str, ent): the entity counts against sbox_max&lt;str&gt; until it is removed.</summary>
	public void AddCount( string str, Entity ent )
	{
		if ( World.IsClient ) return;
		var key = this.UniqueID();
		if ( !World.SBoxObjects.TryGetValue( key, out var tab ) ) World.SBoxObjects[key] = tab = new();
		if ( !tab.TryGetValue( str, out var list ) ) tab[str] = list = new();
		list.Add( ent );
		// Update count (for client)
		GetCount( str );
		var ply = this;
		ent.CallOnRemove( "GetCountUpdate", e => ply.GetCount( str, 1 ) );
	}

	/// <summary>
	/// Player:AddFrozenPhysicsObject(ent, phys): the physics object the toolgun froze, which the physgun reload gives back (<see cref="GetFrozenPhysicsObjects"/>).
	/// </summary>
	public void AddFrozenPhysicsObject( Entity ent, PhysObj phys )
	{
		// Get the player's table, make a new one if it doesn't exist
		if ( !World.FrozenPhysicsObjects.TryGetValue( this, out var tab ) ) World.FrozenPhysicsObjects[this] = tab = new();
		tab.Add( (ent, phys) );
		World.AddFrozenPhysicsObjectEngine?.Invoke( this, ent, phys );
	}
	/// <summary>The list of AddFrozenPhysicsObject (self.FrozenPhysicsObjects), still valid entries only.</summary>
	public IReadOnlyList<(Entity Ent, PhysObj Phys)> GetFrozenPhysicsObjects()
		=> World.FrozenPhysicsObjects.TryGetValue( this, out var tab ) ? tab.Where( p => p.Ent.IsValid() ).ToList() : new();
	/// <summary>The physgun reload (GM:UnfreezeAll of the sandbox): every frozen object of the player is moved again, the list is emptied; answers the count.</summary>
	public int UnfreezePhysicsObjects()
	{
		var n = 0;
		if ( !World.FrozenPhysicsObjects.TryGetValue( this, out var tab ) ) return 0;
		foreach ( var (ent, phys) in tab.ToArray() ) if ( ent.IsValid() && phys.IsValid() ) { phys.EnableMotion( true ); phys.Wake(); n++; }
		tab.Clear();
		return n;
	}

	/// <summary>Player:AddCleanup(type, ent) (the entity or the constraint): cleanup.Add( self, type, ent ).</summary>
	public void AddCleanup( string type, object? ent ) => cleanup.Add( this, type, ent );

	/// <summary>Entity:PhysicsDestroy(): the entity has no physics object left. GAP: a Backing entity keeps the engine's own body (SetNotSolid hands the rest on).</summary>
	public void PhysicsDestroy() { phys = null; }

	/// <summary>Player:PrintMessage(type, text): the client prints it as HUD_PRINT* says.</summary>
	public void PrintMessage( int type, string text )
	{
		World.PrintedMessages.Add( (this, type, text) );
		World.PrintMessageEngine?.Invoke( this, type, text );
	}
}

/// <summary>cleanup.* of cleanup.lua: the cleanup types the sandbox menu lists and what each player made of them.</summary>
public static class cleanup
{
	/// <summary>cleanup.Register(type): the type is listed (and the client can ask for it by name).</summary>
	public static void Register( string type ) => GmodWorld.Current.CleanupTypes.Add( type );

	static bool Valid( object? o ) => o switch { Entity e => e.IsValid(), IGameEntity g => g.IsValid, IGameConstraint c => c.IsValid, null => false, _ => true };
	static void RemoveObject( object? o )
	{
		if ( !Valid( o ) ) return;
		switch ( o ) { case Entity e: e.Remove(); break; case IGameEntity g: g.Remove(); break; case IGameConstraint c: c.Remove(); break; }
	}

	/// <summary>cleanup.Add(pl, type, ent): an invalid entity is not listed.</summary>
	public static void Add( Entity pl, string type, object? ent )
	{
		if ( !Valid( ent ) ) return;
		var w = pl.World;
		var id = pl.UniqueID();
		if ( !w.CleanupList.TryGetValue( id, out var byType ) ) w.CleanupList[id] = byType = new();
		if ( !byType.TryGetValue( type, out var list ) ) byType[type] = list = new();
		list.Add( ent! );
		w.AddCleanupEngine?.Invoke( pl, type, ent! );
	}

	/// <summary>cleanup.GetList(): g_CleanupList (UniqueID, type, entities).</summary>
	public static IReadOnlyDictionary<string, Dictionary<string, List<object>>> GetList() => GmodWorld.Current.CleanupList;

	/// <summary>cleanup.GetTable(): the registered types.</summary>
	public static IReadOnlyCollection<string> GetTable() => GmodWorld.Current.CleanupTypes;

	/// <summary>CC_Cleanup( pl, "gmod_cleanup", { type } ): "all" or one registered type; answers the number of removed objects.</summary>
	public static int CC_Cleanup( Entity pl, string type )
	{
		var w = pl.World;
		if ( !pl.IsValid() ) return 0;
		var id = pl.UniqueID();
		w.CleanupList.TryGetValue( id, out var byType );
		var n = 0;
		if ( type == "all" )
		{
			if ( byType != null ) foreach ( var t in byType.Keys.ToArray() ) n += DoCleanup( byType, t );
			pl.SendLua( "GAMEMODE:AddNotify('Cleaned up all', NOTIFY_CLEANUP, 5)" );
			return n;
		}
		if ( !w.CleanupTypes.Contains( type ) ) return 0;
		if ( byType != null ) n = DoCleanup( byType, type );
		pl.SendLua( "GAMEMODE:AddNotify('Cleaned up all " + type + "', NOTIFY_CLEANUP, 5)" );
		return n;
	}

	static int DoCleanup( Dictionary<string, List<object>> byType, string type )
	{
		var n = 0;
		if ( !byType.TryGetValue( type, out var list ) ) return 0;
		foreach ( var o in list.ToArray() ) if ( Valid( o ) ) { RemoveObject( o ); n++; }
		list.Clear();
		return n;
	}

	/// <summary>CC_AdminCleanup( pl ): an admin removes everything of everyone; the others are told so.</summary>
	public static int CC_AdminCleanup( Entity pl )
	{
		if ( !pl.IsValid() ) return 0;
		if ( !pl.IsAdmin() ) { pl.SendLua( "GAMEMODE:AddNotify('You must be an admin to do this', NOTIFY_ERROR, 5)" ); return 0; }
		var n = 0;
		foreach ( var byType in pl.World.CleanupList.Values ) foreach ( var t in byType.Keys.ToArray() ) n += DoCleanup( byType, t );
		return n;
	}
}

/// <summary>undo.* of undo.lua: the entry is built by Create / AddEntity / SetPlayer / Finish and then listed for the player.</summary>
public static class undo
{
	[ThreadStatic] static UndoEntry? current;

	public static void Create( string undoName ) => current = new UndoEntry { Name = undoName };
	/// <summary>undo.AddEntity(ent): a nil or invalid entity is skipped by GMod.</summary>
	public static void AddEntity( object? ent )
	{
		if ( current == null || !Valid( ent ) ) return;
		current.Entities.Add( ent );
	}
	public static void SetPlayer( Entity ply ) { if ( current != null ) current.Owner = ply; }
	/// <summary>undo.AddFunction( fn, ... ): fn(undo) runs when the entry is undone; false stops the undo.</summary>
	public static void AddFunction( Func<UndoEntry, bool?> fn ) => current?.Functions.Add( fn );
	/// <summary>undo.SetCustomUndoText(text): the notification text "Undone ..." uses.</summary>
	public static void SetCustomUndoText( string text ) { if ( current != null ) current.CustomText = text; }

	/// <summary>undo.Finish(): an entry with neither entities nor functions is dropped; the rest is listed for the player.</summary>
	public static void Finish()
	{
		var e = current;
		current = null;
		if ( e == null ) return;
		var w = GmodWorld.Current;
		if ( e.Entities.Count > 0 || e.Functions.Count > 0 )
		{
			if ( e.Owner != null )
			{
				var id = e.Owner.UniqueID();
				if ( !w.PlayerUndo.TryGetValue( id, out var list ) ) w.PlayerUndo[id] = list = new();
				list.Add( e );
			}
			w.UndoFinishEngine?.Invoke( e.Name, e.Owner, e.Entities );
		}
	}

	/// <summary>undo.GetTable(): the finished entries of a player, oldest first.</summary>
	public static IReadOnlyList<UndoEntry> GetTable( Entity ply )
		=> GmodWorld.Current.PlayerUndo.TryGetValue( ply.UniqueID(), out var l ) ? l : new List<UndoEntry>();

	static bool Valid( object? o ) => o switch { Entity e => e.IsValid(), IGameEntity g => g.IsValid, IGameConstraint c => c.IsValid, null => false, _ => true };

	/// <summary>Do_Undo(undo): the functions run in order (false stops), then every valid entity is removed; answers the number removed.</summary>
	public static int Do_Undo( UndoEntry entry )
	{
		var count = 0;
		foreach ( var f in entry.Functions ) if ( f( entry ) == false ) return count;
		foreach ( var o in entry.Entities )
		{
			if ( !Valid( o ) ) continue;
			switch ( o ) { case Entity e: e.Remove(); break; case IGameEntity g: g.Remove(); break; case IGameConstraint c: c.Remove(); break; }
			count++;
		}
		return count;
	}

	/// <summary>The "undo" console command (CC_UndoLast): the newest entry that still removes something; "Undone name" or "Unable to undo".</summary>
	public static bool CC_UndoLast( Entity ply )
	{
		if ( !GmodWorld.Current.PlayerUndo.TryGetValue( ply.UniqueID(), out var list ) ) return false;
		while ( list.Count > 0 )
		{
			var last = list[^1];
			list.RemoveAt( list.Count - 1 );
			if ( Do_Undo( last ) > 0 || last.Functions.Count > 0 )
			{
				ply.SendLua( "GAMEMODE:AddNotify('" + ( last.CustomText ?? "Undone " + last.Name ) + "', NOTIFY_UNDO, 2)" );
				return true;
			}
		}
		ply.SendLua( "GAMEMODE:AddNotify('Nothing to undo', NOTIFY_ERROR, 2)" );
		return false;
	}
}

/// <summary>
/// The ghost entity of the toolgun (weapons/gmod_tool/stool.lua: ToolObj:MakeGhostEntity / ReleaseGhostEntity). The tool object implements
/// <see cref="GhostEntity"/>; the default methods are the Lua bodies, with the same server/client split: the ghost is made on the client in
/// multiplayer (a client world, or the server of single player), ents.CreateClientProp being <see cref="GmodWorld.CreateClientPropEngine"/>.
/// </summary>
public interface IToolGhost
{
	/// <summary>self.GhostEntity</summary>
	Entity? GhostEntity { get; set; }

	/// <summary>ToolObj:MakeGhostEntity( model, pos, angle )</summary>
	void MakeGhostEntity( string model, Vec3 pos, Ang angle )
	{
		var w = GmodWorld.Current;
		util.PrecacheModel( model );

		// We do ghosting serverside in single player
		// It's done clientside in multiplayer
		if ( !w.IsClient && !game.SinglePlayer() ) return;
		if ( w.IsClient && game.SinglePlayer() ) return;

		// Release the old ghost entity
		ReleaseGhostEntity();

		// Don't allow ragdolls/effects to be ghosts
		if ( !util.IsValidProp( model ) ) return;

		var ghost = w.IsClient ? ( w.CreateClientPropEngine?.Invoke( model ) ?? ents.Create( "prop_physics" ) ) : ents.Create( "prop_physics" );
		// If there's no physics object then we can't ghost it
		if ( !Gmod.IsValid( ghost ) ) { GhostEntity = null; return; }
		GhostEntity = ghost;

		ghost.SetModel( model );
		ghost.SetPos( pos );
		ghost.SetAngles( angle );
		ghost.Spawn();

		// We do not want physics at all
		ghost.PhysicsDestroy();

		// SOLID_NONE causes issues with Entity.NearestPoint used by Wheel tool
		ghost.SetMoveType( GmodGlobals.MOVETYPE_NONE );
		ghost.SetNotSolid( true );
		ghost.SetRenderMode( GmodGlobals.RENDERMODE_TRANSALPHA );
		ghost.SetColor( new WireColor( 255, 255, 255, 150 ) );
	}

	/// <summary>ToolObj:ReleaseGhostEntity()</summary>
	void ReleaseGhostEntity()
	{
		if ( GhostEntity != null )
		{
			if ( !GhostEntity.IsValid() ) { GhostEntity = null; return; }
			GhostEntity.Remove();
			GhostEntity = null;
		}
	}
}

public static partial class util
{
	/// <summary>util.IsValidProp(model): false for ragdolls and effects (the engine layer knows), an empty name is none.</summary>
	public static bool IsValidProp( string model ) => !string.IsNullOrEmpty( model ) && ( GmodWorld.Current.IsValidPropEngine?.Invoke( model ) ?? true );
}
