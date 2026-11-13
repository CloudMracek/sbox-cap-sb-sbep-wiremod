using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Undo for objects made by the wire tools. Sandbox's own UndoSystem (what the Undo key and the history page use) is
/// internal to the gamemode: entries are added to it through TypeLibrary, so the normal Undo key removes wire objects.
/// If that ever fails (a gamemode change), this keeps a per-player stack of its own instead; bind a key to `wire_undo`.
/// </summary>
public sealed class WireUndoSystem : GameObjectSystem<WireUndoSystem>, IToolActionEvents
{
	readonly Dictionary<long, Stack<List<GameObject>>> stacks = new();

	public WireUndoSystem( Scene scene ) : base( scene ) { }

	void IToolActionEvents.OnPostToolAction( IToolActionEvents.PostActionData e )
	{
		if ( e.CreatedObjects is not { Count: > 0 } || e.Player is null ) return;
		if ( e.Tool is not IWireTool ) return;
		if ( TryAddToGameUndo( e.Player, e.CreatedObjects, UndoName( e.Tool ) ) ) return;
		if ( !stacks.TryGetValue( e.Player.SteamId, out var stack ) )
			stacks[e.Player.SteamId] = stack = new();
		stack.Push( e.CreatedObjects.ToList() );
	}

	static string UndoName( ToolMode tool ) => tool switch
	{
		WireEntityTool => "Wire Entity",
		WireStoolTool st => st.Stool,
		_ => "Wire",
	};

	/// <summary>
	/// Player.Undo.Create() then entry.Add(go) on the gamemode's internal undo stack. TypeLibrary sees internal members.
	/// Returns false (nothing added) when the gamemode has no such stack.
	/// </summary>
	static bool TryAddToGameUndo( Connection owner, List<GameObject> objects, string name )
	{
		try
		{
			var player = Player.FindForConnection( owner );
			if ( !player.IsValid() ) return false;
			var stack = TypeLibrary.GetType( typeof( Player ) )?.GetProperty( "Undo" )?.GetValue( player );
			if ( stack == null ) return false;
			var stackType = TypeLibrary.GetType( stack.GetType() );
			var entry = stackType?.Methods.FirstOrDefault( m => m.Name == "Create" && !m.IsStatic )?.Invoke( stack );
			if ( entry == null ) return false;
			var entryType = TypeLibrary.GetType( entry.GetType() );
			entryType.GetProperty( "Name" )?.SetValue( entry, name );
			var add = entryType.Methods.FirstOrDefault( m => m.Name == "Add" && m.Parameters.Length == 1 && m.Parameters[0].ParameterType == typeof( GameObject ) );
			if ( add == null ) return false;
			foreach ( var go in objects ) add.Invoke( entry, new object[] { go } );
			return true;
		}
		catch ( System.Exception ex )
		{
			Log.Warning( $"[wire] game undo unavailable, using wire_undo: {ex.Message}" );
			return false;
		}
	}

	/// <summary>Destroys the newest entry that still has a live object; returns false when nothing is left.</summary>
	public bool Undo( long steamId )
	{
		if ( !stacks.TryGetValue( steamId, out var stack ) ) return false;
		while ( stack.TryPop( out var entry ) )
		{
			var live = entry.Where( go => go.IsValid() ).ToList();
			if ( live.Count == 0 ) continue;
			foreach ( var go in live ) go.Destroy();
			return true;
		}
		return false;
	}

	[ConCmd( "wire_undo", ConVarFlags.Server )]
	public static void RunUndo( Connection source )
	{
		if ( source is null ) return;
		Current?.Undo( source.SteamId );
	}
}

/// <summary>Marks tool modes whose created objects go on the wire undo stack.</summary>
public interface IWireTool { }
