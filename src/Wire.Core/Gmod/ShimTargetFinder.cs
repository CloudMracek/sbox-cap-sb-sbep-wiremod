using Wire.Gmod;

namespace Wire.Gmod;

// What entities/gmod_wire_target_finder.lua needs on top of the shim: Entity:IsEFlagSet, EFL_SERVER_ONLY, Player:SteamID64.

public static partial class GmodConst
{
	/// <summary>EFL_SERVER_ONLY (Source's eflags, 1 &lt;&lt; 9): the entity is not networked to the clients.</summary>
	public const int EFL_SERVER_ONLY = 1 << 9;
}

public partial class Entity
{
	/// <summary>
	/// Entity:IsEFlagSet(flag). GAP: the engine layer exposes no eflags, so no flag is ever set (every entity counts as networked); the Lua calls
	/// `tt:IsEFlagSet(EFL_SERVER_ONLY)` in the target finder's painter.
	/// </summary>
	public bool IsEFlagSet( int flag ) => false;
}

public static class ShimTargetFinderExt
{
	/// <summary>Player:SteamID64().</summary>
	public static string SteamID64( this Entity ply ) => (ply.Backing as Wire.IGamePlayer)?.SteamID64() ?? "NULL";
}
