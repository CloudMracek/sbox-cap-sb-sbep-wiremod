
namespace Wire.Entities;

/// <summary>
/// The ENT:LinkEnt / UnlinkEnt / ClearEntities trio the wiring E2 extension calls when an entity has it. A null answer means the
/// entity has no such method (Lua: `not this.LinkEnt`).
/// </summary>
public interface IE2Linkable
{
	/// <summary>this:LinkEnt(ent): the first return value, or null when the entity has no LinkEnt.</summary>
	bool? E2Link( IGameEntity ent ) => null;
	/// <summary>this:UnlinkEnt(ent): the first return value, or null when the entity has no UnlinkEnt.</summary>
	bool? E2Unlink( IGameEntity ent ) => null;
	/// <summary>ClearEntities() when present, else UnlinkEnt() with no argument; false when it has neither.</summary>
	bool E2Clear() => false;
}
