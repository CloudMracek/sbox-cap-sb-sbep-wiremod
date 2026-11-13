using System.Collections.Generic;
using Sandbox;

namespace Wire.Sbox;

/// <summary>One extra prop the Lua spawns with an entity: its model and where it sits in the entity's local frame (Source units).</summary>
public readonly record struct CapPart( string Model, Vector3 Pos, Rotation Rot );

/// <summary>The button props the DHD classes attach to their base model (dhd_base ENT.ChevronModel, dhd_concept, dhd_city), read from the Lua by hand.</summary>
public static class CapParts
{
	static readonly string[] Standard =
	{
		"models/MarkJaw/dhd_new/buttons/b33.mdl",
		"models/MarkJaw/dhd_new/buttons/b34.mdl",
		"models/MarkJaw/dhd_new/buttons/b35.mdl",
		"models/MarkJaw/dhd_new/buttons/b36.mdl",
		"models/MarkJaw/dhd_new/buttons/b37.mdl",
		"models/MarkJaw/dhd_new/buttons/b38.mdl",
		"models/MarkJaw/dhd_new/buttons/b20.mdl",
		"models/MarkJaw/dhd_new/buttons/b21.mdl",
		"models/MarkJaw/dhd_new/buttons/b22.mdl",
		"models/MarkJaw/dhd_new/buttons/b23.mdl",
		"models/MarkJaw/dhd_new/buttons/b24.mdl",
		"models/MarkJaw/dhd_new/buttons/b25.mdl",
		"models/MarkJaw/dhd_new/buttons/b26.mdl",
		"models/MarkJaw/dhd_new/buttons/b27.mdl",
		"models/MarkJaw/dhd_new/buttons/b28.mdl",
		"models/MarkJaw/dhd_new/buttons/b29.mdl",
		"models/MarkJaw/dhd_new/buttons/b30.mdl",
		"models/MarkJaw/dhd_new/buttons/b31.mdl",
		"models/MarkJaw/dhd_new/buttons/b32.mdl",
		"models/MarkJaw/dhd_new/buttons/b14.mdl",
		"models/MarkJaw/dhd_new/buttons/b15.mdl",
		"models/MarkJaw/dhd_new/buttons/b16.mdl",
		"models/MarkJaw/dhd_new/buttons/b17.mdl",
		"models/MarkJaw/dhd_new/buttons/b18.mdl",
		"models/MarkJaw/dhd_new/buttons/b19.mdl",
		"models/MarkJaw/dhd_new/buttons/b1.mdl",
		"models/MarkJaw/dhd_new/buttons/b2.mdl",
		"models/MarkJaw/dhd_new/buttons/b3.mdl",
		"models/MarkJaw/dhd_new/buttons/b4.mdl",
		"models/MarkJaw/dhd_new/buttons/b5.mdl",
		"models/MarkJaw/dhd_new/buttons/b6.mdl",
		"models/MarkJaw/dhd_new/buttons/b7.mdl",
		"models/MarkJaw/dhd_new/buttons/b8.mdl",
		"models/MarkJaw/dhd_new/buttons/b9.mdl",
		"models/MarkJaw/dhd_new/buttons/b10.mdl",
		"models/MarkJaw/dhd_new/buttons/b11.mdl",
		"models/MarkJaw/dhd_new/buttons/b12.mdl",
		"models/MarkJaw/dhd_new/buttons/b13.mdl",
		"models/MarkJaw/dhd_new/buttons/dialorb.mdl",
	};
	static readonly string[] Concept =
	{
		"models/MarkJaw/dhd/buttons/b1.mdl",
		"models/MarkJaw/dhd/buttons/b2.mdl",
		"models/MarkJaw/dhd/buttons/b3.mdl",
		"models/MarkJaw/dhd/buttons/b4.mdl",
		"models/MarkJaw/dhd/buttons/b5.mdl",
		"models/MarkJaw/dhd/buttons/b6.mdl",
		"models/MarkJaw/dhd/buttons/b7.mdl",
		"models/MarkJaw/dhd/buttons/b8.mdl",
		"models/MarkJaw/dhd/buttons/b9.mdl",
		"models/MarkJaw/dhd/buttons/b10.mdl",
		"models/MarkJaw/dhd/buttons/b11.mdl",
		"models/MarkJaw/dhd/buttons/b12.mdl",
		"models/MarkJaw/dhd/buttons/b13.mdl",
		"models/MarkJaw/dhd/buttons/b14.mdl",
		"models/MarkJaw/dhd/buttons/b15.mdl",
		"models/MarkJaw/dhd/buttons/b16.mdl",
		"models/MarkJaw/dhd/buttons/b17.mdl",
		"models/MarkJaw/dhd/buttons/b18.mdl",
		"models/MarkJaw/dhd/buttons/b19.mdl",
		"models/MarkJaw/dhd/buttons/b20.mdl",
		"models/MarkJaw/dhd/buttons/b21.mdl",
		"models/MarkJaw/dhd/buttons/b22.mdl",
		"models/MarkJaw/dhd/buttons/b23.mdl",
		"models/MarkJaw/dhd/buttons/b24.mdl",
		"models/MarkJaw/dhd/buttons/b25.mdl",
		"models/MarkJaw/dhd/buttons/b26.mdl",
		"models/MarkJaw/dhd/buttons/b27.mdl",
		"models/MarkJaw/dhd/buttons/b28.mdl",
		"models/MarkJaw/dhd/buttons/b29.mdl",
		"models/MarkJaw/dhd/buttons/b30.mdl",
		"models/MarkJaw/dhd/buttons/b31.mdl",
		"models/MarkJaw/dhd/buttons/b32.mdl",
		"models/MarkJaw/dhd/buttons/b33.mdl",
		"models/MarkJaw/dhd/buttons/b34.mdl",
		"models/MarkJaw/dhd/buttons/b35.mdl",
		"models/MarkJaw/dhd/buttons/b36.mdl",
		"models/MarkJaw/dhd/buttons/b37.mdl",
		"models/MarkJaw/dhd/buttons/b38.mdl",
		"models/MarkJaw/dhd/buttons/b39.mdl",
		"models/MarkJaw/dhd/buttons/chev.mdl",
	};
	static readonly string[] City =
	{
		"models/ZsDaniel/atlantis_console/buttons/b1.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b2.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b3.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b4.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b5.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b6.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b7.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b8.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b9.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b10.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b11.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b12.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b13.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b14.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b15.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b16.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b17.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b18.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b19.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b20.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b21.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b22.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b23.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b24.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b25.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b26.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b27.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b28.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b29.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b30.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b31.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b32.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b33.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b34.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b35.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b36.mdl",
		"models/ZsDaniel/atlantis_console/buttons/b37.mdl",
	};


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

	/// <summary>Everything the class adds on top of its base model (the gates' ring and chevrons and the DHD buttons are made elsewhere).</summary>
	public static IEnumerable<CapPart> Extra( string cls )
	{
		if ( cls.StartsWith( "sg_turret_" ) ) return Turret( cls );
		return cls switch
		{
			// socket and weapon are physics props at the stand's origin, ball-socketed to it
			"staff_stationary" => new[] { P( "models/Iziraider/staffweapon/socket.mdl", 0, 0, 0 ), P( "models/Iziraider/staffweapon/weapon.mdl", 0, 0, 0 ) },
			// turn at the origin; the cannon at the turn's "Ball" attachment (10.86, 11.51, 48.46 read from turn.mdl) + right * 10.25, pitched 25
			"stationary_railgun" => new[] { P( "models/Madman07/railgun/turn.mdl", 0, 0, 0 ), P( "models/Madman07/railgun/cann.mdl", 10.86f, 1.25f, 48.46f, 25 ) },
			// AddRing: two dial and two incoming glyph rings share the gate's origin
			"stargate_atlantis" => new[]
			{
				P( "models/zup/stargate/sga_dial_part1.mdl", 0, 0, 0 ), P( "models/zup/stargate/sga_dial_part2.mdl", 0, 0, 0 ),
				P( "models/zup/stargate/sga_incoming_part1.mdl", 0, 0, 0 ), P( "models/zup/stargate/sga_incoming_part2.mdl", 0, 0, 0 ),
			},
			// AddModels: the chevron overlay (the entity itself is invisible in the Lua, the base prop child draws the gate)
			"stargate_universe" => new[] { P( "models/The_Sniper_9/Universe/Stargate/universechevrons.mdl", 0, 0, 0 ) },
			_ => System.Array.Empty<CapPart>(),
		};
	}

	public static string[] DhdButtons( string cls ) => cls switch
	{
		"dhd_concept" => Concept,
		"dhd_city" => City,
		"dhd_sg1" or "dhd_atlantis" or "dhd_infinity" or "dhd_universe" or "dhd_base" => Standard,
		_ => System.Array.Empty<string>(),
	};
}
