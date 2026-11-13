using System.Linq;

namespace Wire.Gmod;

/// <summary>The globals the translated files use by their GMod names (<c>using static Wire.Gmod.GmodGlobals;</c>): enum constants and Entity(index).</summary>
public static class GmodGlobals
{
	// SOLID_*, MOVETYPE_*, RENDERMODE_*, USE_TYPE, NOTIFY_*
	public const int SOLID_NONE = 0, SOLID_VPHYSICS = 6;
	public const int MOVETYPE_NONE = 0, MOVETYPE_WALK = 2, MOVETYPE_VPHYSICS = 6, MOVETYPE_NOCLIP = 8;
	public const int RENDERMODE_NORMAL = 0, RENDERMODE_TRANSALPHA = 4;
	public const int SIMPLE_USE = 3;
	public const int NOTIFY_GENERIC = 0, NOTIFY_ERROR = 1;

	/// <summary>Entity(index): the entity with that index, the invalid NULL when there is none.</summary>
	public static Entity? Entity( int index )
	{
		var w = GmodWorld.Current;
		var s = w.All.FirstOrDefault( e => e.Backing == null && e.Index == index && e.IsValid() );
		if ( s != null ) return s;
		return w.WrapOrNull( w.Game.GetEntity( index ) );
	}
}

public static partial class game
{
	/// <summary>game.SinglePlayer().</summary>
	public static bool SinglePlayer() => GmodWorld.Current.IsSinglePlayer?.Invoke() ?? GmodWorld.Current.Game.SinglePlayer(); // the engine layer knows; a dedicated or multiplayer world answers false
}
