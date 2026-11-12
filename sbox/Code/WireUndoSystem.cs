using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Undo for objects made by the wire tools. Sandbox's own UndoSystem is internal to the gamemode, so an
/// addon can't add entries to it; this keeps a per-player stack instead. Bind a key to `wire_undo`.
/// </summary>
public sealed class WireUndoSystem : GameObjectSystem<WireUndoSystem>, IToolActionEvents
{
	readonly Dictionary<long, Stack<List<GameObject>>> stacks = new();

	public WireUndoSystem( Scene scene ) : base( scene ) { }

	void IToolActionEvents.OnPostToolAction( IToolActionEvents.PostActionData e )
	{
		if ( e.CreatedObjects is not { Count: > 0 } || e.Player is null ) return;
		if ( e.Tool is not IWireTool ) return;
		if ( !stacks.TryGetValue( e.Player.SteamId, out var stack ) )
			stacks[e.Player.SteamId] = stack = new();
		stack.Push( e.CreatedObjects.ToList() );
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
