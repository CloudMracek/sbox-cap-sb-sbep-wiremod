using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>
/// How a class's ENT:SpawnFunction places the entity (lua/entities/*): the position is HitPos + Lift + HitNormal * NormalLift,
/// the angle is the player's aim yaw plus YawAdd (pitch Pitch, roll 0) or no angle at all (YawAdd null: the entity keeps angle zero).
/// Freeze is the physics object's EnableMotion(false).
/// GAP: cap_creator runs the translated ENT:SpawnFunction of a class (scripted_ents.GetStored); this table only stands in for the classes whose
/// entity file is not translated yet.
/// </summary>
public readonly record struct CapSpawnRule( double Lift = 0, double NormalLift = 0, double? YawAdd = 180, double Pitch = 0, bool Freeze = false, Vec3 Back = default );

public static class CapSpawn
{
	static readonly Dictionary<string, CapSpawnRule> Rules = new( StringComparer.Ordinal )
	{
		// gates: HitPos + 90, facing the player (Orlin 57, the supergate and the asuran satellite differ)
		["stargate_sg1"] = new( Lift: 90, Freeze: true ), ["stargate_infinity"] = new( Lift: 90, Freeze: true ), ["stargate_movie"] = new( Lift: 90, Freeze: true ),
		["stargate_atlantis"] = new( Lift: 90, Freeze: true ), ["stargate_tollan"] = new( Lift: 90, Freeze: true ), ["stargate_universe"] = new( Lift: 90, Freeze: true ),
		["stargate_orlin"] = new( Lift: 57 ), ["stargate_asuran"] = new( Lift: 1000 ),
		// DHDs: below the hit (7.8 + 7), tilted 15 degrees; the city and concept consoles stand flat on the hit
		["dhd_sg1"] = new( Lift: -14.8, Pitch: 15 ), ["dhd_infinity"] = new( Lift: -14.8, Pitch: 15 ), ["dhd_atlantis"] = new( Lift: -14.8, Pitch: 15 ),
		["dhd_universe"] = new( Lift: -14.8, Pitch: 15 ), ["dhd_city"] = new(), ["dhd_concept"] = new(),
		// rings: facing the player, frozen
		["ring_base_ancient"] = new( Freeze: true ), ["ring_base_goauld"] = new( Freeze: true ), ["ring_base_ori"] = new( Freeze: true ),
		["ring_panel_ancient"] = new( NormalLift: 50, Freeze: true ), ["ring_panel_goauld"] = new( NormalLift: 50, Freeze: true ), ["ring_panel_ori"] = new( NormalLift: 50, Freeze: true ),
		["transporter"] = new( Freeze: true ), ["atlantis_transporter"] = new( Lift: 7 ),
		// turrets and stationary weapons: the aim yaw as is
		["sg_turret_tollan"] = new( YawAdd: 0 ), ["sg_turret_destsmall"] = new( YawAdd: 0 ), ["sg_turret_destmed"] = new( YawAdd: 0 ),
		["sg_turret_destmain"] = new( YawAdd: 0 ), ["sg_turret_shiprail"] = new( YawAdd: 0 ),
		["staff_stationary"] = new( YawAdd: 0, Freeze: true ), ["stationary_railgun"] = new( YawAdd: 0, Freeze: true ),
		["gate_overloader"] = new( YawAdd: 0 ), ["asuran_gate_weapon"] = new( YawAdd: 0, Freeze: true ),
		["launcher_drones"] = new( Freeze: true ), ["drone_launcher"] = new( YawAdd: null, NormalLift: 16 ),
		["ori_beam_cannon"] = new( YawAdd: null, Freeze: true ), ["asgard_beam"] = new( YawAdd: null, Freeze: true ), ["ashen_defence"] = new( YawAdd: null, Freeze: true ),
		["shield_core"] = new( YawAdd: 135, Freeze: true ), ["shield_identifier"] = new( Lift: 20, Freeze: true ), ["iris_computer"] = new( Lift: 20, Freeze: true ),
		// ramps (no angle: the Lua leaves them at zero except the three that face the player)
		["ramp"] = new( Lift: -10 ), ["sgc_ramp"] = new( Lift: 148 ), ["icarus_ramp"] = new( Lift: 41 ), ["ramp_2"] = new( Lift: 90, YawAdd: null ),
		["future_ramp"] = new( Lift: 145, YawAdd: null ), ["sgu_ramp"] = new( Lift: 150, YawAdd: null ), ["goauld_ramp"] = new( YawAdd: null ),
		// power and tech
		["naquadah_generator"] = new( Lift: 50, YawAdd: null ), ["naq_gen_mk2"] = new( Lift: 60, YawAdd: null ), ["naquadah_bottle"] = new( Lift: 10, YawAdd: null ),
		["zpmhub"] = new( Lift: -10, YawAdd: 90 ), ["asuran_zpm_hub"] = new( YawAdd: 90 ), ["sgc_zpm_hub"] = new( YawAdd: 90 ), ["zpm_mk3"] = new(), ["tampered_zpm"] = new( Lift: 10 ),
		["virus"] = new( YawAdd: 90 ), ["molecular_construction_device"] = new( YawAdd: 90 ), ["black_hole_power"] = new( YawAdd: null, NormalLift: 16 ),
		["call_forwarding_device"] = new( Lift: 1, Pitch: 90 ), ["directional_nuke"] = new( Lift: 20, Freeze: true ), ["wraith_bomb"] = new( Lift: 10, YawAdd: null ),
		["sg_adrenaline_thrown"] = new( YawAdd: null, NormalLift: 16 ), ["kino_dispenser"] = new( Freeze: true ), ["kino_ball"] = new( YawAdd: null ),
		["comstones_stone"] = new( Freeze: true ), ["comstones_tablet"] = new( Freeze: true ), ["destiny_timer"] = new( Freeze: true ), ["destiny_console"] = new( Lift: 5, Freeze: true ),
		["ancient_obelisk"] = new( Freeze: true ), ["sodan_obelisk"] = new( Freeze: true ), ["lantean_holo"] = new( Freeze: true ), ["arthur_mantle"] = new( Freeze: true ),
		["anti_prior"] = new( Freeze: true ), ["apple_core"] = new( YawAdd: -60, Freeze: true ), ["telchak"] = new(), ["lucian_door_opener"] = new(),
		["minidrone_platform"] = new( Freeze: true ), ["ship_hangar"] = new( Lift: 100, Freeze: true ), ["ag_3"] = new( Lift: 500, YawAdd: null ),
		["sgc_monitor"] = new( Lift: 20, Freeze: true ), ["sgc_server"] = new( Lift: 20, YawAdd: 0, Freeze: true ), ["control_chair"] = new( Lift: 10, YawAdd: -90 ),
		["dakara_building"] = new( Lift: -15, Freeze: true, Back: new Vec3( 2000, 0, 0 ) ),
		["malp"] = new( Lift: 20, YawAdd: 0 ), ["horizon"] = new( Lift: 80, YawAdd: null ), ["ori_satellite"] = new( Lift: 800, YawAdd: null ),
		// vehicles
		["puddle_jumper"] = new( Lift: 60, YawAdd: 0 ), ["sg_vehicle_f302"] = new( Lift: 115, YawAdd: 0 ), ["sg_vehicle_teltac"] = new( Lift: 180, YawAdd: null ),
		["sg_vehicle_shuttle"] = new( Lift: 90, YawAdd: null ), ["sg_vehicle_glider"] = new( Lift: 90, YawAdd: null ), ["sg_vehicle_gate_glider"] = new( Lift: 80, YawAdd: null ),
		["sg_vehicle_dart"] = new( Lift: 90, YawAdd: 0 ),
	};

	/// <summary>The class's own SpawnFunction placement, null when it has none (the engine default applies).</summary>
	public static CapSpawnRule? RuleOf( string cls ) => Rules.TryGetValue( cls, out var r ) ? r : null;

	/// <summary>Where the SpawnFunction puts the entity and at which angle. <paramref name="aimYaw"/> is the player's aim yaw in degrees.</summary>
	public static (Vec3 Pos, Ang Ang) Place( CapSpawnRule r, Vec3 hitPos, Vec3 hitNormal, double aimYaw )
	{
		var yaw = r.YawAdd is double add ? ((aimYaw + add) % 360 + 360) % 360 : 0;
		var ang = new Ang( r.YawAdd is null ? 0 : r.Pitch, yaw, 0 );
		var pos = hitPos + new Vec3( 0, 0, r.Lift ) + hitNormal * r.NormalLift;
		if ( r.Back != default )
		{
			var rad = yaw * Math.PI / 180;
			pos -= new Vec3( Math.Cos( rad ), Math.Sin( rad ), 0 ) * r.Back.X;
		}
		return (pos, ang);
	}
}
