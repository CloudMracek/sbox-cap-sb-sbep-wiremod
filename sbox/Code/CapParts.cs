using System.Collections.Generic;
using Sandbox;

namespace Wire.Sbox;

/// <summary>One extra prop the Lua spawns with an entity: its model and where it sits in the entity's local frame (Source units).</summary>
public readonly record struct CapPart( string Model, Vector3 Pos, Rotation Rot );

/// <summary>The props the classes that are not translated yet spawn with their entity, read from the Lua by hand (the gates and DHDs make theirs through GateHost / GateClient).</summary>
public static class CapParts
{
	// ---- the props the entities spawn besides the base (SpawnRest / AddModels / AddRing), read from lua/entities/* ----

	static CapPart P( string model, float x, float y, float z, float pitch = 0, float yaw = 0 ) => new( model, new Vector3( x, y, z ), Rotation.From( pitch, yaw, 0 ) );

	/// <summary>The turret's turn part and barrels (sg_turret_base:SpawnRest and the destmain/destmed overrides). Light overlays (alpha 0 until a shot) are not made.</summary>
	static IEnumerable<CapPart> Turret( string cls )
	{
		switch ( cls )
		{
			case "sg_turret_destmain":
				// the turn part faces 180 degrees; the barrel positions are in its frame (x, y -> -x, -y)
				yield return P( "models/Madman07/main_weapon/main_turn.mdl", 0, 0, 17, 0, 180 );
				foreach ( var (x, y, z, m) in new[] { (20f, 60f, 87f, "big_barrel"), (20f, 0f, 87f, "big_barrel"), (20f, -60f, 87f, "big_barrel"), (20f, 0f, 161f, "small_barrel") } )
					yield return P( $"models/Madman07/main_weapon/{m}.mdl", x, y, z, 0, -180 );
				break;
			case "sg_turret_destmed":
				yield return P( "models/Madman07/middle_cannon/middle_turn.mdl", 0, 0, 4.75f );
				foreach ( var (y, z) in new[] { (20f, 24.75f), (0f, 36.75f), (-20f, 24.75f) } )
					yield return P( "models/Madman07/middle_cannon/middle_cann.mdl", 0, y, z, 25, -180 );
				break;
			case "sg_turret_destsmall":
				yield return P( "models/Madman07/small_cannon/small_turn.mdl", 0, 0, 6.5f );
				yield return P( "models/Madman07/small_cannon/small_cann.mdl", 0, 0, 23 );
				break;
			case "sg_turret_shiprail":
				yield return P( "models/Madman07/ship_rail/ship_turn.mdl", 0, 0, 22.75f );
				yield return P( "models/Madman07/ship_rail/ship_cann.mdl", 0, 0, 39.25f );
				break;
			case "sg_turret_tollan":
				yield return P( "models/Iziraider/ioncannon/ioncannon_turn.mdl", 0, 0, 22.5f );
				yield return P( "models/Iziraider/ioncannon/ioncannon_cann.mdl", 0, 0, 147.5f );
				break;
		}
	}

	/// <summary>Everything the class adds on top of its base model (the gates and DHDs are not here: their props are the translated entities').</summary>
	public static IEnumerable<CapPart> Extra( string cls )
	{
		if ( cls.StartsWith( "sg_turret_" ) ) return Turret( cls );
		return cls switch
		{
			// socket and weapon are physics props at the stand's origin, ball-socketed to it
			"staff_stationary" => new[] { P( "models/Iziraider/staffweapon/socket.mdl", 0, 0, 0 ), P( "models/Iziraider/staffweapon/weapon.mdl", 0, 0, 0 ) },
			// turn at the origin; the cannon at the turn's "Ball" attachment (10.86, 11.51, 48.46 read from turn.mdl) + right * 10.25, pitched 25
			"stationary_railgun" => new[] { P( "models/Madman07/railgun/turn.mdl", 0, 0, 0 ), P( "models/Madman07/railgun/cann.mdl", 10.86f, 1.25f, 48.46f, 25 ) },
			_ => System.Array.Empty<CapPart>(),
		};
	}
}
