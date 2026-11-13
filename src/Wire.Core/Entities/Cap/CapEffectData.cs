using System;

namespace Wire.Entities;

public static partial class CapEffects
{
	static void Load()
	{
		Fx( "ag3_beams", 2.7, new[] { "effects/beam_orange", "effects/sprite_orange", "sprites/portalglow" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Sprite" } );
		Fx( "arthur_cloak", null, new[] { "effects/strider_bulge_dudv" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite" } );
		Fx( "arthur_cloak_light", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "avon_energy_muzzle", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "bullet_tracer", 4.0, new[] { "effects/bullet_orange", "effects/bullet_blue" }, System.Array.Empty<string>(), new[] { "energy_hit" }, new[] { "Beam", "Light" } );
		Fx( "cloaking", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "com_device_light", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>() );
		Fx( "const_shield", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "dakara_charging", null, new[] { "Effects/blueblacklargebeam" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Particles", "Model" } );
		Fx( "dakara_wave", null, new[] { "effects/dakara" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "destiny_launch", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Particles", "Light" } );
		Fx( "directional_nuke", 25.0, new[] { "refract_ring" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Particles", "Model" } );
		Fx( "dirtyxplo", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Particles" } );
		Fx( "effect_hit_fnp90", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Particles" } );
		Fx( "energy_beam", null, new[] { "effects/beam_blue_asgard", "effects/beam_orange", "effects/sprite_blue", "effects/sprite_orange" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Sprite" } );
		Fx( "energy_explosion", null, System.Array.Empty<string>(), new[] { "ambient/explosions/explode_" }, System.Array.Empty<string>(), new[] { "Particles", "Light" } );
		Fx( "energy_glow", null, new[] { "sprites/portalglow", "sprites/light_ignorez" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "energy_hit", null, System.Array.Empty<string>(), new[] { "weapons/mortar/mortar_explode" }, System.Array.Empty<string>(), new[] { "Particles", "Light" } );
		Fx( "energy_impact", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Particles", "Light" } );
		Fx( "energy_laser_2p", null, new[] { "effects/beam_blue", "effects/beam_orange", "effects/sprite_blue", "effects/sprite_orange" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Sprite" } );
		Fx( "energy_muzzle", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "energy_muzzle_asuran", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "eventhorizon_collapse", null, new[] { "zup/stargate/eventhorizon_establish", "zup/stargate/eh_closing" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Model" } );
		Fx( "eventhorizon_open", null, new[] { "zup/stargate/eventhorizon_establish", "zup/stargate/eh_closing" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Model" } );
		Fx( "eventhorizon_refract", null, new[] { "zup/stargate/effect_03" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "eventhorizon_stabilize", null, new[] { "zup/stargate/eventhorizon_establish" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "gate_enter", null, new[] { "refract_ring" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite" } );
		Fx( "gate_enter_kawoosh", null, new[] { "refract_ring" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite" } );
		Fx( "gate_enter_super", null, new[] { "refract_ring" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite" } );
		Fx( "gate_nuke_explosion", 25.0, new[] { "refract_ring", "particle/light01", "sprites/light_ignorez" }, System.Array.Empty<string>(), new[] { "gate_nuke_explosion_bits" }, new[] { "Sprite", "Particles", "Model" } );
		Fx( "gate_nuke_explosion_bits", null, new[] { "particle/MultiPurpose04" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Particles", "Light" } );
		Fx( "gateweapon_beams", null, new[] { "sprites/portalglow", "sprites/light_ignorez", "effects/laser_beam", "models/shadertest/predator" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Sprite", "Light" } );
		Fx( "gateweapon_out", null, new[] { "sprites/portalglow", "sprites/light_ignorez", "effects/laser_beam", "models/shadertest/predator" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Sprite" } );
		Fx( "hd_kill", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Sprite" } );
		Fx( "hd_push", null, new[] { "refract_ring" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite" } );
		Fx( "hyperspace", 10.0, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Particles" } );
		Fx( "icarus_zap", null, new[] { "sprites/bluelaser1" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam" } );
		Fx( "inbeam", 2.0, new[] { "Effects/strider_bulge_dudv", "models/shadertest/predator", "refract_ring", "Effects/blueblacklargebeam", "sprites/portalglow" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Sprite", "Particles", "Light" } );
		Fx( "iris_buble", null, new[] { "effects/shielda", "effects/shieldb" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "mcd_spawn", 350.0, new[] { "sprites/light_ignorez" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "old_propspawn", null, new[] { "models/spawn_effect", "models/spawn_effect2" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "oneillbeam", null, new[] { "sprites/portalglow", "sprites/light_ignorez", "effects/laser_beam", "models/shadertest/predator" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Sprite" } );
		Fx( "pshield", 1.0, new[] { "refract_ring" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Model" } );
		Fx( "pshield_hit", 0.5, new[] { "refract_ring" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Model" } );
		Fx( "red_tracer", null, new[] { "effects/spark" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam" } );
		Fx( "shield_core_flash", null, new[] { "effects/shielda", "effects/shieldb" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "shield_core_flash_atl", null, new[] { "effects/atlantisa", "effects/atlantisb" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "shield_core_hit", 0.0, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "shield_core_hit_atl", 0.0, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "shield_core_preview", null, new[] { "effects/shielda", "effects/shieldb" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "shield_engage", null, new[] { "effects/shielda", "effects/shieldb" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "shield_hit", 0.0, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "ship_shield_engage", null, new[] { "effects/shielda", "effects/shieldb" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "sodan_cloak", null, new[] { "effects/strider_bulge_dudv" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite" } );
		Fx( "stargate_kawoosh", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Particles" } );
		Fx( "stargate_kawoosh_movie", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Particles" } );
		Fx( "tac_smoke", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Particles" } );
		Fx( "tampered_zpm_nuke", 25.0, new[] { "refract_ring" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Particles", "Model" } );
		Fx( "teleport_effect", null, new[] { "MuzzleGlow", "models/shadertest/predator" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Model", "Light" } );
		Fx( "tokra_shield", null, new[] { "effects/shielda", "effects/shieldb" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "transportcore", 350.0, new[] { "sprites/light_ignorez" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Sprite", "Light" } );
		Fx( "unstable", 30.0, new[] { "refract_ring", "particle/warp1_warp", "particle/warp_ripple", "sprites/light_ignorez" }, System.Array.Empty<string>(), new[] { "unstable_zap" }, new[] { "Sprite" } );
		Fx( "unstable_zap", 0.5, new[] { "particle/redblacklargebeam", "models/shadertest/predator" }, System.Array.Empty<string>(), new[] { "unstable_zap_explosion" }, new[] { "Beam" } );
		Fx( "unstable_zap_explosion", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Particles" } );
		Fx( "wraith_effect", null, new[] { "models/props_combine/portalball001_sheet" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "wraithbeam", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Model", "Light" } );
		Fx( "zat_disintegrate", null, System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model" } );
		Fx( "zat_impact", null, new[] { "models/props_combine/portalball001_sheet" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Model", "Light" } );
		Fx( "zat_tracer", null, new[] { "jintopack/trail", "effects/tool_tracer" }, System.Array.Empty<string>(), System.Array.Empty<string>(), new[] { "Beam", "Particles" } );
	}
}
