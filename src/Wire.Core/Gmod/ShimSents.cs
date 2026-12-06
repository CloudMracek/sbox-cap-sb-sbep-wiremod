using System.Collections.Generic;

namespace Wire.Gmod;

// Shim pieces sents_registry.lua (wire/server) reaches that no translated file had needed before.

public static partial class Gmod
{
	/// <summary>PrintMessage(type, message): to every player.</summary>
	public static void PrintMessage( int type, string message )
	{
		foreach ( var ply in player.GetAll() ) ply.PrintMessage( type, message );
	}
}

public static partial class constraint
{
	/// <summary>
	/// constraint.Motor( Ent1, Ent2, Bone1, Bone2, LPos1, LPos2, friction, torque, forcetime, nocollide, toggle, pl, forcelimit ): makes the motor
	/// constraint and its axis entity. GAP: vphysics has no motor constraint here; nil until the engine layer provides one (the Lua returns the
	/// constraint entity, or nil when it cannot be made).
	/// </summary>
	public static Entity? Motor( Entity Ent1, Entity Ent2, object? Bone1, object? Bone2, object? LPos1, object? LPos2, object? friction, object? torque, object? forcetime, object? nocollide, bool toggle, Entity? pl, object? forcelimit ) => null;
}
