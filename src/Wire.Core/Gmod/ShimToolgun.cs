using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// What the legacy CAF tool helpers (caf/core/shared/caf_tools.lua) and the Spacebuild / SBEP stools call of the sandbox gamemode and the
// toolgun. Translated 1:1 from the sandbox Lua that is on disk (read-only reference copy, NOT in sources/):
//   Player:CheckLimit / GetCount / AddCount / AddCleanup / LimitHit   garrysmod/gamemodes/sandbox/gamemode/player_extension.lua
//   Player:AddFrozenPhysicsObject / PhysgunUnfreeze / UnfreezePhysicsObjects   garrysmod/gamemodes/base/gamemode/obj_player_extend.lua
//   GM:CanPlayerUnfreeze, GM:PlayerFrozeObject / PlayerUnfrozeObject   gamemodes/sandbox/gamemode/player.lua, init.lua
//   cleanup.*   garrysmod/lua/includes/modules/cleanup.lua     undo.*   garrysmod/lua/includes/modules/undo.lua
//   ToolObj:MakeGhostEntity / StartGhostEntity / ReleaseGhostEntity   gamemodes/sandbox/entities/weapons/gmod_tool/ghostentity.lua
// The reference copy lives at /home/kompatiq/work/tools-dl/gmodlua/gm/garrysmod/. What the Lua leaves to the engine (the net messages' client
// side, saverestore, Player:PrintMessage, ents.CreateClientProp, util.IsValidProp) is handed to the delegates of the world the engine layer sets.

public static partial class Gmod
{
	/// <summary>HUD_PRINT* of GMod (Player:PrintMessage).</summary>
	public const int HUD_PRINTNOTIFY = 1, HUD_PRINTCONSOLE = 2, HUD_PRINTTALK = 3, HUD_PRINTCENTER = 4;

	/// <summary>IsFirstTimePredicted(): GAP, the shim has no prediction, every call is the first.</summary>
	public static bool IsFirstTimePredicted() => true;

	/// <summary>The global DisablePropCreateEffect of the sandbox gamemode (nil unless a script sets it).</summary>
	public static bool DisablePropCreateEffect;

	/// <summary>string.format( "%q", s ): the string as a Lua literal (quote, backslash and newline escaped with a backslash, CR as \r, NUL as \0).</summary>
	public static string FormatQ( string s )
	{
		var sb = new System.Text.StringBuilder( "\"" );
		foreach ( var ch in s )
		{
			switch ( ch )
			{
				case '"': sb.Append( "\\\"" ); break;
				case '\\': sb.Append( "\\\\" ); break;
				case '\n': sb.Append( "\\\n" ); break;
				case '\r': sb.Append( "\\r" ); break;
				case '\0': sb.Append( "\\0" ); break;
				default: sb.Append( ch ); break;
			}
		}
		return sb.Append( '"' ).ToString();
	}
}

/// <summary>engine.TickCount(): server ticks the world has run (GmodWorld.Think counts them).</summary>
public static partial class engine
{
	public static int TickCount() => GmodWorld.Current.TickCountValue;
}

/// <summary>player.GetByUniqueID(uid).</summary>
public static partial class player
{
	public static Entity? GetByUniqueID( string uid ) => GetAll().FirstOrDefault( p => p.UniqueID() == uid );
	/// <summary>player.GetByID(id): the player with that entity index (GAP: the shim's entity index of the engine layer).</summary>
	public static Entity? GetByID( int id ) => GetAll().FirstOrDefault( p => p.EntIndex() == id );
}

/// <summary>One entry of the undo list: `Current_Undo = { Name, Entities, Owner, Functions }` of undo.lua.</summary>
public sealed class UndoEntry
{
	public string? Name;
	public List<object?> Entities = new();
	public Entity? Owner;
	/// <summary>Current_Undo.Functions: { func, {...} }; func( undo, ... ).</summary>
	public List<(Func<UndoEntry, object?[], object?> Func, object?[] Args)> Functions = new();
	public string? CustomUndoText;
	public string? NiceText;
}

public sealed partial class GmodWorld
{
	/// <summary>Player:PrintMessage(type, text): the client prints it (HUD_PRINT*), the engine layer shows it.</summary>
	public Action<Entity, int, string>? PrintMessageEngine;
	/// <summary>util.IsValidProp(model): the engine layer knows ragdolls and effects; null: every named model is one.</summary>
	public Func<string, bool>? IsValidPropEngine;
	/// <summary>ents.CreateClientProp(model): the client prop the ghost of a tool is; null: ents.Create( "prop_physics" ).</summary>
	public Func<string, Entity?>? CreateClientPropEngine;

	/// <summary>Server ticks run: engine.TickCount().</summary>
	public int TickCountValue;

	/// <summary>player_extension.lua g_SBoxObjects[ UniqueID ][ countType ].</summary>
	internal Dictionary<string, Dictionary<string, List<Entity>>> SBoxObjects = new();
	/// <summary>cleanup.lua cleanup_types.</summary>
	internal readonly List<string> CleanupTypes = new();
	/// <summary>cleanup.lua cleanup_list[ UniqueID ][ type ].</summary>
	internal Dictionary<string, Dictionary<string, List<object?>>> CleanupList = new();
	internal int CleanupNum;
	internal bool CleanupRunning;
	/// <summary>undo.lua PlayerUndo[ UniqueID ][ index ] (a Lua table with holes: the keys are kept).</summary>
	internal Dictionary<string, SortedDictionary<int, UndoEntry>> PlayerUndo = new();
	internal UndoEntry? CurrentUndo;
	internal int UndoNum;
	/// <summary>Player:PrintMessage log in the order they were sent: what the client of the player would print.</summary>
	public readonly List<(Entity Ply, int Type, string Text)> PrintedMessages = new();

	/// <summary>The hooks and console commands the Lua modules register as they load (cleanup.lua, undo.lua), per world.</summary>
	void InstallToolgun()
	{
		hook.Add( "EntityRemoved", "Cleanup_RemoveInvalidEntities", args => { cleanup.QueueRemoveInvalid(); return null; } );
		hook.Add( "EntityRemoved", "Undo_RemoveInvalidUndos", args => { undo.QueueRemoveInvalid(); return null; } );
		concommand.Add( "gmod_cleanup", cleanup.CC_Cleanup );
		concommand.Add( "gmod_admin_cleanup", cleanup.CC_AdminCleanup );
		concommand.Add( "undo", undo.CC_UndoLast );
		concommand.Add( "gmod_undo", undo.CC_UndoLast );
		concommand.Add( "gmod_undonum", undo.CC_UndoNum );
	}

	/// <summary>gamemode.Call( name, ... ) with the sandbox GM:* the Lua falls back on: hooks first, then GAMEMODE:name.</summary>
	internal object? GamemodeCall( string name, params object?[] args )
	{
		var r = gamemode.Call( name, args );
		if ( r != null ) return r;
		switch ( name )
		{
			case "CanPlayerUnfreeze": // sandbox/gamemode/player.lua GM:CanPlayerUnfreeze
			{
				var entity = (Entity)args[1]!;
				if ( entity.GetPersistent() && Gmod.GetConVarString( "sbox_persist" ).Trim() != "" ) return false;
				return true;
			}
			case "PlayerUnfrozeObject": // sandbox/gamemode/init.lua GM:PlayerUnfrozeObject
			{
				var effectdata = new EffectData();
				effectdata.SetOrigin( ((PhysObj)args[2]!).GetPos() );
				effectdata.SetEntity( (Entity)args[1]! );
				util.Effect( "phys_unfreeze", effectdata, true, true );
				return null;
			}
			case "PlayerFrozeObject": // sandbox/gamemode/init.lua GM:PlayerFrozeObject
			{
				if ( Gmod.DisablePropCreateEffect ) return null;
				var effectdata = new EffectData();
				effectdata.SetOrigin( ((PhysObj)args[2]!).GetPos() );
				effectdata.SetEntity( (Entity)args[1]! );
				util.Effect( "phys_freeze", effectdata, true, true );
				return null;
			}
		}
		return null;
	}
}

public partial class Entity
{
	bool persistent;
	bool unFreezable;
	/// <summary>Entity:GetPersistent() / SetPersistent(persistent).</summary>
	public bool GetPersistent() => persistent;
	public void SetPersistent( bool p ) => persistent = p;
	/// <summary>Entity:GetUnFreezable() / SetUnFreezable(unfreezable).</summary>
	public bool GetUnFreezable() => Backing?.GetUnFreezable() ?? unFreezable;
	public void SetUnFreezable( bool u ) { unFreezable = u; Backing?.SetUnFreezable( u ); }
	/// <summary>Entity:IsMarkedForDeletion(): Remove() has been called (it takes effect at the end of the frame in the engine).</summary>
	public bool IsMarkedForDeletion() => removed || removing;

	// ---- player_extension.lua ----

	/// <summary>meta:CheckLimit( str )</summary>
	public bool CheckLimit( string str )
	{
		// No limits in single player
		if ( game.SinglePlayer() ) return true;

		var c = World.ConVars.TryGetValue( "sbox_max" + str, out var cv ) ? cv.GetFloat() : 0; // cvars.Number( "sbox_max" .. str, 0 )
		var count = GetCount( str );

		var ret = hook.Run( "PlayerCheckLimit", this, str, count, c );
		if ( ret != null )
		{
			var b = Gmod.tobool( ret );
			if ( !b && !World.IsClient ) LimitHit( str );
			return b;
		}

		if ( c < 0 ) return true;

		if ( count > c - 1 )
		{
			if ( !World.IsClient ) LimitHit( str );
			return false;
		}

		return true;
	}

	static void CleanInvalidEntities( GmodWorld w, string uid )
	{
		if ( !w.SBoxObjects.TryGetValue( uid, out var byType ) ) return;

		foreach ( var countType in byType.Keys.ToArray() )
		{
			var entities = byType[countType];
			entities.RemoveAll( v => !Gmod.IsValid( v ) );

			// Clear the table for this "count type" if its empty
			if ( entities.Count == 0 ) byType.Remove( countType );
		}

		if ( byType.Count == 0 ) w.SBoxObjects.Remove( uid );
	}

	static void QueueUpdateCleanup( string uid, string countType )
	{
		var w = GmodWorld.Current;
		timer.Create( "SBoxCountUpdate_" + countType + "_" + uid, 0, 1, () => CleanInvalidEntities( w, uid ) );
	}

	static void QueueUpdateCounts( Entity ply, string countType )
	{
		// Instead of running ply:GetCount for each deletion or creation immediately,
		// we use a timer to batch them together in the next frame.
		// This helps immenseley when a lot of entities are being removed or created at once.
		var w = GmodWorld.Current;
		var key = ply.UniqueID();
		timer.Create( "SBoxCountUpdate_" + countType + "_" + key, 0, 1, () =>
		{
			if ( Gmod.IsValid( ply ) ) ply.GetCount( countType ); else CleanInvalidEntities( w, key );
		} );
	}

	/// <summary>meta:GetCount( str, minus ); GAP: Lua answers nil for an invalid player, the shim 0.</summary>
	public int GetCount( string str, int? minus = null )
	{
		if ( World.IsClient )
		{
			return GetNWInt( "Count." + str, 0 );
		}

		if ( !IsValid() ) return 0;

		var key = this.UniqueID();
		World.SBoxObjects.TryGetValue( key, out var tab );
		if ( tab == null || !tab.ContainsKey( str ) )
		{
			SetNWInt( "Count." + str, 0 );
			return 0;
		}

		var c = 0;
		var list = tab[str];
		for ( var k = 0; k < list.Count; )
		{
			var v = list[k];
			if ( Gmod.IsValid( v ) && !v.IsMarkedForDeletion() )
			{
				c = c + 1;
				k++;
			}
			else
			{
				list.RemoveAt( k );
			}
		}

		// Clear the table for this "count type" if its empty
		if ( c == 0 ) tab.Remove( str );

		// Clear the top level table for the player if there's nothing in it left
		if ( tab.Count == 0 ) World.SBoxObjects.Remove( key );

		SetNWInt( "Count." + str, (int)Math.Max( c - (minus ?? 0), 0 ) );

		return c;
	}

	static void GetCountUpdate( Entity ent, Entity ply, string countType, string uid )
	{
		if ( !Gmod.IsValid( ply ) ) ply = player.GetByUniqueID( uid )!;
		if ( !Gmod.IsValid( ply ) ) { QueueUpdateCleanup( uid, countType ); return; }

		QueueUpdateCounts( ply, countType );
	}

	/// <summary>meta:AddCount( str, ent )</summary>
	public void AddCount( string str, Entity ent )
	{
		if ( World.IsClient ) return; // if ( SERVER ) then

		var key = this.UniqueID();
		if ( !World.SBoxObjects.TryGetValue( key, out var byType ) ) World.SBoxObjects[key] = byType = new();
		if ( !byType.TryGetValue( str, out var tab ) ) byType[str] = tab = new();

		tab.Add( ent );

		// Update count (for client)
		QueueUpdateCounts( this, str );

		// Update count on deletion
		var self = this;
		ent.CallOnRemove( "GetCountUpdate", e => GetCountUpdate( e, self, str, key ) );
	}

	/// <summary>meta:AddCleanup( type, ent )</summary>
	public void AddCleanup( string type, object? ent ) => cleanup.Add( this, type, ent );

	/// <summary>meta:LimitHit( str )</summary>
	public void LimitHit( string str )
	{
		// Prevent spamming the same limit hit message within the same tick
		if ( this["__lastLimitHit"] is string last && last == str && this["__lastLimitHitTime"] is int t && engine.TickCount() == t ) return;

		SendLua( "hook.Run('LimitHit'," + Gmod.FormatQ( str ) + ")" ); // string.format( "hook.Run('LimitHit',%q)", str )
		this["__lastLimitHitTime"] = engine.TickCount();
		this["__lastLimitHit"] = str;
	}

	// ---- obj_player_extend.lua ----

	/// <summary>One { ent, phys } of tab.FrozenPhysicsObjects.</summary>
	sealed class FrozenEntry { public Entity? ent; public PhysObj? phys; }

	/// <summary>meta:AddFrozenPhysicsObject( ent, phys )</summary>
	public void AddFrozenPhysicsObject( Entity ent, PhysObj phys )
	{
		// Get the player's table
		// Make sure the physics objects table exists
		if ( this["FrozenPhysicsObjects"] is not List<object?> list ) this["FrozenPhysicsObjects"] = list = new();

		// Make a new table that contains the info
		var entry = new FrozenEntry { ent = ent, phys = phys };

		list.Add( entry );

		World.GamemodeCall( "PlayerFrozeObject", this, ent, phys );
	}

	static int PlayerUnfreezeObject( Entity ply, Entity ent, PhysObj @object )
	{
		// Not frozen!
		if ( @object.IsMoveable() ) return 0;

		// Unfreezable means it can't be frozen or unfrozen.
		// This prevents the player unfreezing the gmod_anchor entity.
		if ( ent.GetUnFreezable() ) return 0;

		// NOTE: IF YOU'RE MAKING SOME KIND OF PROP PROTECTOR THEN HOOK "CanPlayerUnfreeze"
		if ( !Gmod.tobool( ply.World.GamemodeCall( "CanPlayerUnfreeze", ply, ent, @object ) ) ) return 0;

		@object.EnableMotion( true );
		@object.Wake();

		ply.World.GamemodeCall( "PlayerUnfrozeObject", ply, ent, @object );

		return 1;
	}

	/// <summary>meta:PhysgunUnfreeze()</summary>
	public int PhysgunUnfreeze()
	{
		// Get the player's table
		if ( this["FrozenPhysicsObjects"] == null ) return 0;

		// Detect double click. Unfreeze all objects on double click.
		if ( this["LastPhysUnfreeze"] is double last && World.CurTime - last < 0.25 )
		{
			return UnfreezePhysicsObjects();
		}

		var tr = GetEyeTrace();
		if ( tr.HitNonWorld && Gmod.IsValid( tr.Entity ) )
		{
			var Ents = constraint.GetAllConstrainedEntities( tr.Entity! );
			var UnfrozenObjects = 0;

			foreach ( var ent in Ents )
			{
				var objects = ent.GetPhysicsObjectCount();

				for ( var i = 1; i <= objects; i++ )
				{
					var physobject = ent.GetPhysicsObjectNum( i - 1 );
					UnfrozenObjects = UnfrozenObjects + PlayerUnfreezeObject( this, ent, physobject! );
				}
			}

			return UnfrozenObjects;
		}

		this["LastPhysUnfreeze"] = World.CurTime;
		return 0;
	}

	/// <summary>meta:UnfreezePhysicsObjects()</summary>
	public int UnfreezePhysicsObjects()
	{
		// If the table doesn't exist then quit here
		if ( this["FrozenPhysicsObjects"] is not List<object?> list ) return 0;

		var Count = 0;

		// Loop through each table in our table
		foreach ( FrozenEntry v in list.ToArray() )
		{
			// Make sure the entity to which the physics object
			// is attached is still valid (still exists)
			if ( v.ent != null && Gmod.IsValid( v.ent ) )
			{
				// We can't directly test to see if EnableMotion is false right now
				// but IsMovable seems to do the job just fine.
				// We only test so the count isn't wrong
				if ( v.phys != null && v.phys.IsValid() && !v.phys.IsMoveable() )
				{
					// We need to freeze/unfreeze all physobj's in jeeps to stop it spazzing
					if ( v.ent.GetClass() == "prop_vehicle_jeep" || v.ent.GetClass() == "prop_vehicle_apc" )
					{
						// How many physics objects we have
						var objects = v.ent.GetPhysicsObjectCount();

						// Loop through each one
						for ( var i = 0; i <= objects - 1; i++ )
						{
							var physobject = v.ent.GetPhysicsObjectNum( i );
							PlayerUnfreezeObject( this, v.ent, physobject! );
						}
					}

					Count = Count + PlayerUnfreezeObject( this, v.ent, v.phys );
				}
			}
		}

		// Remove the table
		this["FrozenPhysicsObjects"] = null;

		return Count;
	}

	/// <summary>The entities of the player's FrozenPhysicsObjects table (tab.FrozenPhysicsObjects), for the engine layer and tests.</summary>
	public IReadOnlyList<(Entity? Ent, PhysObj? Phys)> GetFrozenPhysicsObjects()
		=> this["FrozenPhysicsObjects"] is List<object?> l ? l.Cast<FrozenEntry>().Select( e => (e.ent, e.phys) ).ToList() : new();

	/// <summary>Entity:PhysicsDestroy(): the entity has no physics object left. GAP: a Backing entity keeps the engine's own body (SetNotSolid hands the rest on).</summary>
	public void PhysicsDestroy() { phys = null; }

	/// <summary>Player:PrintMessage(type, text): the client prints it as HUD_PRINT* says. GAP: C++ in the engine, so the shim logs it and hands it on.</summary>
	public void PrintMessage( int type, string text )
	{
		World.PrintedMessages.Add( (this, type, text) );
		World.PrintMessageEngine?.Invoke( this, type, text );
	}
}

/// <summary>cleanup.lua</summary>
public static class cleanup
{
	static bool IsType( string type ) => GmodWorld.Current.CleanupTypes.Contains( type );

	public static void Register( string type )
	{
		if ( type == "all" ) return;

		if ( GmodWorld.Current.CleanupTypes.Contains( type ) ) return;

		GmodWorld.Current.CleanupTypes.Add( type );
	}

	public static IReadOnlyList<string> GetTable() => GmodWorld.Current.CleanupTypes;

	static bool Valid( object? o ) => o switch { Entity e => e.IsValid(), IGameEntity g => g.IsValid, IGameConstraint c => c.IsValid, null => false, _ => true };
	static void Remove( object? o ) { switch ( o ) { case Entity e: e.Remove(); break; case IGameEntity g: g.Remove(); break; case IGameConstraint c: c.Remove(); break; } }

	static void CleanupInvalidEntities( GmodWorld w )
	{
		foreach ( var uniqId in w.CleanupList.Keys.ToArray() )
		{
			var cleanupTypes = w.CleanupList[uniqId];
			foreach ( var cleanupType in cleanupTypes.Keys.ToArray() )
			{
				var entities = cleanupTypes[cleanupType];
				entities.RemoveAll( ent => !Valid( ent ) );

				// Clear the table for this "cleanup type" if its empty
				if ( entities.Count == 0 ) cleanupTypes.Remove( cleanupType );
			}

			// Clear the top level table for the player if there's nothing in it left
			if ( cleanupTypes.Count == 0 ) w.CleanupList.Remove( uniqId );
		}
	}

	/// <summary>The EntityRemoved hook "Cleanup_RemoveInvalidEntities".</summary>
	internal static void QueueRemoveInvalid()
	{
		var w = GmodWorld.Current;
		// Use a timer to guard against many entities being removed at once
		timer.Create( "Cleanup_QueuedRemoveInvalidEntities", 0, 1, () =>
		{
			w.CleanupNum = w.CleanupNum + 1;

			// Cleanup invalid entities only every once in a while
			// The value is arbitrary, we just don't want to go through the entire table on every entity removal
			// As the memory savings would not be worth the execution time
			if ( w.CleanupNum >= 16 )
			{
				w.CleanupNum = 0;
				CleanupInvalidEntities( w );
			}
		} );
	}

	/// <summary>GetList()</summary>
	public static IReadOnlyDictionary<string, Dictionary<string, List<object?>>> GetList() => GmodWorld.Current.CleanupList;

	// saverestore.AddSaveHook / AddRestoreHook( "CleanupTable" ): GAP, the shim has no save games.

	/// <summary>Add( pl, type, ent )</summary>
	public static void Add( Entity pl, string type, object? ent )
	{
		if ( ent == null ) return;

		if ( !IsType( type ) ) return;

		var w = pl.World;
		var id = pl.UniqueID();

		if ( !w.CleanupList.TryGetValue( id, out var byType ) ) w.CleanupList[id] = byType = new();
		if ( !byType.TryGetValue( type, out var list ) ) byType[type] = list = new();

		if ( !Valid( ent ) ) return;

		list.Add( ent );
	}

	/// <summary>ReplaceEntity( from, to )</summary>
	public static bool ReplaceEntity( object? from, object? to )
	{
		var ActionTaken = false;

		foreach ( var PlayerTable in GmodWorld.Current.CleanupList.Values )
		{
			foreach ( var TypeTable in PlayerTable.Values )
			{
				for ( var key = 0; key < TypeTable.Count; key++ )
				{
					if ( Equals( TypeTable[key], from ) )
					{
						TypeTable[key] = to;
						ActionTaken = true;
					}
				}
			}
		}

		return ActionTaken;
	}

	/// <summary>CC_Cleanup( pl, command, args )</summary>
	public static void CC_Cleanup( Entity pl, string command, string[] args )
	{
		if ( !Gmod.IsValid( pl ) ) return;

		var w = pl.World;
		var id = pl.UniqueID();

		if ( !w.CleanupList.TryGetValue( id, out var mine ) ) return;

		if ( args.Length == 0 )
		{
			var count = 0;

			foreach ( var val in mine.Values )
			{
				foreach ( var ent in val.ToArray() )
				{
					if ( Valid( ent ) ) Remove( ent );
					count = count + 1;
				}

				val.Clear(); // table.Empty( val )
			}

			// Send tooltip command to client
			if ( count > 0 )
			{
				pl.SendLua( "hook.Run('OnCleanup','all')" );
			}

			return;
		}

		if ( !IsType( args[0] ) ) return;
		if ( !mine.TryGetValue( args[0], out var typeList ) ) return;

		foreach ( var ent in typeList.ToArray() )
		{
			if ( Valid( ent ) ) Remove( ent );
		}

		typeList.Clear();

		// Send tooltip command to client
		pl.SendLua( "hook.Run('OnCleanup'," + Gmod.FormatQ( args[0] ) + ")" );
	}

	/// <summary>CC_AdminCleanup( pl, command, args )</summary>
	public static void CC_AdminCleanup( Entity pl, string command, string[] args )
	{
		var w = GmodWorld.Current;
		if ( Gmod.IsValid( pl ) && !pl.IsAdmin() ) return;

		if ( args.Length == 0 )
		{
			if ( w.CleanupRunning ) return;

			foreach ( var ply in w.CleanupList.Values )
			{
				foreach ( var type in ply.Values )
				{
					foreach ( var ent in type.ToArray() )
					{
						if ( Valid( ent ) ) Remove( ent );
					}

					type.Clear();
				}
			}

			w.CleanupRunning = true;

			// game.CleanUpMap( false, nil, function() ... end ): GAP, the shim's CleanUpMap takes no completion callback, so the engine layer's
			// CleanUpMapEngine runs it and the callback body follows at once.
			game.CleanUpMap( false, null );
			w.CleanupRunning = false;

			// Send tooltip command to client
			if ( Gmod.IsValid( pl ) ) pl.SendLua( "hook.Run('OnCleanup','all')" );

			return;
		}

		if ( !IsType( args[0] ) ) return;

		foreach ( var ply in w.CleanupList.Values )
		{
			if ( ply.TryGetValue( args[0], out var list ) )
			{
				foreach ( var ent in list.ToArray() )
				{
					if ( Valid( ent ) ) Remove( ent );
				}

				list.Clear();
			}
		}

		// Send tooltip command to client
		if ( Gmod.IsValid( pl ) ) pl.SendLua( "hook.Run('OnCleanup'," + Gmod.FormatQ( args[0] ) + ")" );
	}
}

/// <summary>undo.lua (the server half; the CLIENT half is the spawnmenu list of the client).</summary>
public static class undo
{
	static bool Valid( object? o ) => o switch { Entity e => e.IsValid(), IGameEntity g => g.IsValid, IGameConstraint c => c.IsValid, null => false, _ => true };

	/// <summary>GetTable()</summary>
	public static IReadOnlyDictionary<string, SortedDictionary<int, UndoEntry>> GetTable() => GmodWorld.Current.PlayerUndo;

	// saverestore.AddSaveHook / AddRestoreHook( "UndoTable" ): GAP, the shim has no save games.

	/// <summary>Create( text )</summary>
	public static void Create( string text )
	{
		GmodWorld.Current.CurrentUndo = new UndoEntry { Name = text, Entities = new(), Owner = null, Functions = new() };
	}

	/// <summary>SetCustomUndoText( CustomUndoText )</summary>
	public static void SetCustomUndoText( string CustomUndoText )
	{
		var cur = GmodWorld.Current.CurrentUndo;
		if ( cur == null ) return;

		cur.CustomUndoText = CustomUndoText;
	}

	/// <summary>AddEntity( ent )</summary>
	public static void AddEntity( object? ent )
	{
		var cur = GmodWorld.Current.CurrentUndo;
		if ( cur == null ) return;
		if ( !Valid( ent ) ) return;

		cur.Entities.Add( ent );
	}

	/// <summary>AddFunction( func, ... )</summary>
	public static void AddFunction( Func<UndoEntry, object?[], object?>? func, params object?[] args )
	{
		var cur = GmodWorld.Current.CurrentUndo;
		if ( cur == null ) return;
		if ( func == null ) return;

		cur.Functions.Add( (func, args) );
	}

	/// <summary>ReplaceEntity( from, to )</summary>
	public static bool ReplaceEntity( object? from, object? to )
	{
		var ActionTaken = false;

		foreach ( var PlayerTable in GmodWorld.Current.PlayerUndo.Values )
		{
			foreach ( var UndoTable in PlayerTable.Values )
			{
				for ( var key = 0; key < UndoTable.Entities.Count; key++ )
				{
					if ( Equals( UndoTable.Entities[key], from ) )
					{
						UndoTable.Entities[key] = to;
						ActionTaken = true;
					}
				}
			}
		}

		return ActionTaken;
	}

	/// <summary>SetPlayer( ply )</summary>
	public static void SetPlayer( Entity? ply )
	{
		var cur = GmodWorld.Current.CurrentUndo;
		if ( cur == null ) return;
		if ( !Gmod.IsValid( ply ) ) return;

		cur.Owner = ply;
	}

	static void SendUndoneMessage( Entity ent, int id, Entity? ply )
	{
		if ( !Gmod.IsValid( ply ) ) return;

		// For further optimization we could queue up the ids and send them
		// in one batch every 0.5 seconds or something along those lines.

		net.Start( "Undo_Undone" );
		net.WriteInt( id, 16 );
		net.Send( ply );
	}

	static bool Can_CreateUndo( UndoEntry undo )
	{
		var call = hook.Run( "CanCreateUndo", undo.Owner, undo );

		return call is true || call == null;
	}

	/// <summary>table.insert( t, v ) on a table with holes: the key after the border.</summary>
	static int Insert( SortedDictionary<int, UndoEntry> t, UndoEntry v )
	{
		var n = 0;
		while ( t.ContainsKey( n + 1 ) ) n++;
		t[n + 1] = v;
		return n + 1;
	}

	/// <summary>Finish( NiceText )</summary>
	public static bool Finish( string? NiceText = null )
	{
		var w = GmodWorld.Current;
		var cur = w.CurrentUndo;
		if ( cur == null ) return false; // Lua: return (nil)

		// Do not add undos that have no owner or anything to undo
		if ( !Gmod.IsValid( cur.Owner ) || ( cur.Entities.Count == 0 && cur.Functions.Count == 0 ) || !Can_CreateUndo( cur ) )
		{
			w.CurrentUndo = null;
			return false;
		}

		var index = cur.Owner!.UniqueID();
		if ( !w.PlayerUndo.TryGetValue( index, out var mine ) ) w.PlayerUndo[index] = mine = new();

		cur.NiceText = NiceText ?? ( "#" + cur.Name );

		var id = Insert( mine, cur );

		net.Start( "Undo_AddUndo" );
		net.WriteInt( id, 16 );
		net.WriteString( cur.NiceText );
		net.Send( cur.Owner );

		// Have one of the entities in the undo tell us when it gets undone.
		if ( cur.Entities.Count > 0 && Valid( cur.Entities[0] ) )
		{
			var owner = cur.Owner;
			var cb = (Action<Entity>)( ent => SendUndoneMessage( ent, id, owner ) );
			switch ( cur.Entities[0] )
			{
				case Entity e: e.CallOnRemove( "undo" + id, cb ); break;
				case IGameEntity g: w.Wrap( g ).CallOnRemove( "undo" + id, cb ); break;
			}
		}

		w.CurrentUndo = null;

		return true;
	}

	static void CleanupInvalidUndos( GmodWorld w )
	{
		foreach ( var uniqId in w.PlayerUndo.Keys.ToArray() )
		{
			var playerUndos = w.PlayerUndo[uniqId];
			var invalidUndos = 0;
			var allUndos = 0;

			foreach ( var undoData in playerUndos.Values )
			{
				allUndos = allUndos + 1;

				// If the undo has functions, we cannot discard it
				if ( undoData.Functions.Count > 0 ) continue;

				var allInvalid = true;
				for ( var entIdx = 0; entIdx < undoData.Entities.Count; entIdx++ )
				{
					if ( Valid( undoData.Entities[entIdx] ) ) allInvalid = false;
					else undoData.Entities[entIdx] = null;
				}

				// If there are still valid entities, can't remove it
				if ( !allInvalid ) continue;

				// Null out the invalid undo entry
				// Undone: causes issues somehow
				//playerUndos[ undoIndex ] = nil
				invalidUndos = invalidUndos + 1;

				// CallOnRemove already handles this for players on the server
				//SendUndoneMessage( nil, undoIndex, undoData.Owner )
			}

			// If the player has no undos left or they are all invalid, remove their entry
			if ( playerUndos.Count == 0 || invalidUndos == allUndos ) w.PlayerUndo.Remove( uniqId );
		}
	}

	/// <summary>The EntityRemoved hook "Undo_RemoveInvalidUndos".</summary>
	internal static void QueueRemoveInvalid()
	{
		var w = GmodWorld.Current;
		// Use a timer to guard against many entities being removed at once
		timer.Create( "Undo_QueuedRemoveInvalidUndos", 0, 1, () =>
		{
			w.UndoNum = w.UndoNum + 1;

			// Cleanup invalid undo entries only every once in a while
			// The value is arbitrary, we just don't want to go through the entire table on every entity removal
			// As the memory savings would not be worth the execution time
			if ( w.UndoNum >= 16 )
			{
				w.UndoNum = 0;
				CleanupInvalidUndos( w );
			}
		} );
	}

	/// <summary>Do_Undo( undo ): answers the count, null for Lua's false / nil (no undo, or PreUndo said false).</summary>
	public static int? Do_Undo( UndoEntry? undo )
	{
		if ( undo == null ) return null;

		if ( hook.Run( "PreUndo", undo ) is false ) return null;

		var count = 0;

		// Call each function
		foreach ( var func in undo.Functions.ToArray() )
		{
			var success = func.Func( undo, func.Args );
			if ( success is not false )
			{
				count = count + 1;
			}
		}

		// Remove each entity in this undo
		foreach ( var entity in undo.Entities.ToArray() )
		{
			if ( Valid( entity ) )
			{
				switch ( entity ) { case Entity e: e.Remove(); break; case IGameEntity g: g.Remove(); break; case IGameConstraint c: c.Remove(); break; }
				count = count + 1;
			}
		}

		if ( count > 0 )
		{
			net.Start( "Undo_FireUndo" );
			net.WriteString( undo.Name ?? "" );
			net.WriteBool( undo.CustomUndoText != null );
			if ( undo.CustomUndoText != null )
			{
				net.WriteString( undo.CustomUndoText );
			}
			net.Send( undo.Owner );
		}

		hook.Run( "PostUndo", undo, count );

		return count;
	}

	static bool Can_Undo( Entity ply, UndoEntry undo )
	{
		var call = hook.Run( "CanUndo", ply, undo );

		return call is true || call == null;
	}

	/// <summary>CC_UndoLast( pl, command, args ): concommand "undo" and "gmod_undo".</summary>
	public static void CC_UndoLast( Entity pl, string command, string[] args )
	{
		var w = pl.World;
		var index = pl.UniqueID();
		if ( !w.PlayerUndo.TryGetValue( index, out var mine ) ) w.PlayerUndo[index] = mine = new();

		UndoEntry? last = null;
		var lastk = 0;

		foreach ( var (k, v) in mine )
		{
			lastk = k;
			last = v;
		}

		// No undos
		if ( last == null ) return;

		// This is quite messy, but if the player rejoined the server
		// 'Owner' might no longer be a valid entity. So replace the Owner
		// with the player that is doing the undoing
		last.Owner = pl;

		if ( !Can_Undo( pl, last ) ) return;

		var count = Do_Undo( last );

		net.Start( "Undo_Undone" );
		net.WriteInt( lastk, 16 );
		net.Send( pl );

		mine.Remove( lastk );

		// If our last undo object is already deleted then compact
		// the undos until we hit one that does something
		if ( count == 0 )
		{
			CC_UndoLast( pl, command, args );
		}
	}

	/// <summary>CC_UndoNum( ply, command, args ): concommand "gmod_undonum".</summary>
	public static void CC_UndoNum( Entity ply, string command, string[] args )
	{
		if ( args.Length == 0 ) return;

		var w = ply.World;
		var index = ply.UniqueID();
		if ( !w.PlayerUndo.TryGetValue( index, out var mine ) ) w.PlayerUndo[index] = mine = new();

		if ( !double.TryParse( args[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n ) ) return; // tonumber
		var UndoNum = (int)n;

		if ( !mine.TryGetValue( UndoNum, out var TheUndo ) ) return;

		// Do the same as above
		TheUndo.Owner = ply;

		if ( !Can_Undo( ply, TheUndo ) ) return;

		// Undo!
		Do_Undo( TheUndo );

		// Notify the client UI that the undo happened
		// This is normally called by the deleted entity via SendUndoneMessage
		// But in cases where the undo only has functions that will not do
		net.Start( "Undo_Undone" );
		net.WriteInt( UndoNum, 16 );
		net.Send( ply );

		// Don't delete the entry completely so nothing new takes its place and ruin CC_UndoLast's logic (expecting newest entry be at highest index)
		mine[UndoNum] = new UndoEntry { Name = null };
	}
}

/// <summary>
/// The ghost entity of the toolgun (gmod_tool/ghostentity.lua: ToolObj:MakeGhostEntity / StartGhostEntity / ReleaseGhostEntity). The tool object
/// implements <see cref="GhostEntity"/>; the default methods are the Lua bodies, with the same server/client split: the ghost is made on the client in
/// multiplayer (a client world, or the server of single player), ents.CreateClientProp being <see cref="GmodWorld.CreateClientPropEngine"/>.
/// </summary>
public interface IToolGhost
{
	/// <summary>self.GhostEntity</summary>
	Entity? GhostEntity { get; set; }
	/// <summary>self.GhostEntities (unused in the Lua)</summary>
	List<Entity>? GhostEntities { get => null; set { } }
	/// <summary>self.GhostOffset (unused in the Lua)</summary>
	Dictionary<object, object?>? GhostOffset { get => null; set { } }

	/// <summary>ToolObj:MakeGhostEntity( model, pos, angle )</summary>
	void MakeGhostEntity( string model, Vec3 pos, Ang angle )
	{
		var w = GmodWorld.Current;
		util.PrecacheModel( model );

		// We do ghosting serverside in single player
		// It's done clientside in multiplayer
		if ( !w.IsClient && !game.SinglePlayer() ) return;
		if ( w.IsClient && game.SinglePlayer() ) return;

		// The reason we need this is because in multiplayer, when you holster a tool serverside,
		// either by using the spawnnmenu's Weapons tab or by simply entering a vehicle,
		// the Think hook is called once after Holster is called on the client, recreating the ghost entity right after it was removed.
		if ( !Gmod.IsFirstTimePredicted() ) return;

		// Release the old ghost entity
		ReleaseGhostEntity();

		// Don't allow ragdolls/effects to be ghosts
		if ( !util.IsValidProp( model ) ) return;

		if ( w.IsClient )
		{
			GhostEntity = w.CreateClientPropEngine?.Invoke( model ) ?? ents.Create( "prop_physics" ); // ents.CreateClientProp( model )
		}
		else
		{
			GhostEntity = ents.Create( "prop_physics" );
		}

		// If there's too many entities we might not spawn..
		if ( !Gmod.IsValid( GhostEntity ) )
		{
			GhostEntity = null;
			return;
		}

		GhostEntity!.SetModel( model );
		GhostEntity.SetPos( pos );
		GhostEntity.SetAngles( angle );
		GhostEntity.Spawn();

		// We do not want physics at all
		GhostEntity.PhysicsDestroy();

		// SOLID_NONE causes issues with Entity.NearestPoint used by Wheel tool
		//self.GhostEntity:SetSolid( SOLID_NONE )
		GhostEntity.SetMoveType( GmodGlobals.MOVETYPE_NONE );
		GhostEntity.SetNotSolid( true );
		GhostEntity.SetRenderMode( GmodConst.RENDERMODE_TRANSCOLOR );
		GhostEntity.SetColor( new WireColor( 255, 255, 255, 150 ) );

		// Do not save this thing in saves/dupes
		GhostEntity["DoNotDuplicate"] = true;

		// Mark this entity as ghost prop for other code
		GhostEntity["IsToolGhost"] = true;
	}

	/// <summary>ToolObj:StartGhostEntity( ent )</summary>
	void StartGhostEntity( Entity ent )
	{
		var w = GmodWorld.Current;
		// We do ghosting serverside in single player
		// It's done clientside in multiplayer
		if ( !w.IsClient && !game.SinglePlayer() ) return;
		if ( w.IsClient && game.SinglePlayer() ) return;

		MakeGhostEntity( ent.GetModel(), ent.GetPos(), ent.GetAngles() );
	}

	/// <summary>ToolObj:ReleaseGhostEntity()</summary>
	void ReleaseGhostEntity()
	{
		if ( GhostEntity != null )
		{
			if ( !Gmod.IsValid( GhostEntity ) ) { GhostEntity = null; return; }
			GhostEntity!.Remove();
			GhostEntity = null;
		}

		// This is unused!
		if ( GhostEntities != null )
		{
			foreach ( var v in GhostEntities.ToArray() )
			{
				if ( Gmod.IsValid( v ) ) v.Remove();
			}

			GhostEntities = null;
		}

		// This is unused!
		if ( GhostOffset != null )
		{
			GhostOffset.Clear();
		}
	}
}

public static partial class util
{
	/// <summary>util.IsValidProp(model): C++ in the engine (false for ragdolls and effects); the engine layer answers, an empty name is none.</summary>
	public static bool IsValidProp( string model ) => !string.IsNullOrEmpty( model ) && ( GmodWorld.Current.IsValidPropEngine?.Invoke( model ) ?? true );
}
