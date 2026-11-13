using System.Collections.Generic;

namespace Wire.Tools;

// Generated from lua/weapons/gmod_tool/stools: name, entity class, limit and convars of the plain spawner stools.

public sealed class AshenWeaponTool : CapTool
{
	public override string ToolName => "ashen_weapon";
	public override string DisplayName => "Ashen Weapon";
	public override string CapCategory => "Weapons";
	protected override string EntityClass => "ashen_defence";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/Madman07/ashen_defence/ashen_defence.mdl" };
}

public sealed class AsuranZpmHubTool : CapTool
{
	public override string ToolName => "asuran_zpm_hub";
	public override string DisplayName => "Asuran Zpm Hub";
	public override string CapCategory => "Energy";
	protected override string EntityClass => "asuran_zpm_hub";
	public override int MaxDefault => 5;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/pg_props/pg_stargate/pg_asuran_hub.mdl" };
}

public sealed class AtlantisLightTool : CapTool
{
	public override string ToolName => "atlantis_light";
	public override string DisplayName => "Atlantis Light";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "atlantis_light";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["brightness"] = "5", ["size"] = "400", ["r"] = "255", ["g"] = "255", ["b"] = "255", ["model"] = "models/Madman07/wall_decoration/decoration1.mdl" };
}

public sealed class AtlantisZpmHubTool : CapTool
{
	public override string ToolName => "atlantis_zpm_hub";
	public override string DisplayName => "Atlantis Zpm Hub";
	public override string CapCategory => "Energy";
	protected override string EntityClass => "zpmhub";
	public override int MaxDefault => 5;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/pg_props/pg_zpm/pg_zpm_hub.mdl" };
}

public sealed class BearingTool : CapTool
{
	public override string ToolName => "bearing";
	public override string DisplayName => "Bearing";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "bearing";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/Iziraider/gatebearing/bearing.mdl", ["autoweld"] = "1" };
}

public sealed class BraziersTool : CapTool
{
	public override string ToolName => "braziers";
	public override string DisplayName => "Braziers";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "brazier";
	public override int MaxDefault => 50;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/Boba_Fett/props/brazier.mdl" };
}

public sealed class CapdoorsTool : CapTool
{
	public override string ToolName => "capdoors";
	public override string DisplayName => "Capdoors";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "cap_doors_frame";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["toggle"] = "39", ["diff_text"] = "0", ["model"] = "models/cryptalchemy_models/destiny/bridge_door/bridge_door.mdl", ["doormodel"] = "", ["short_frame"] = "0" };
}

public sealed class CapdoorsContrTool : CapTool
{
	public override string ToolName => "capdoors_contr";
	public override string DisplayName => "Capdoors Contr";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "cap_doors_contr";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/iziraider/destinybutton/destinybutton.mdl" };
}

public sealed class CappanelTool : CapTool
{
	public override string ToolName => "cappanel";
	public override string DisplayName => "Cappanel";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "cap_console";
	public override int MaxDefault => 50;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/MarkJaw/ancient_console/console.mdl" };
}

public sealed class ControlpanelTool : CapTool
{
	public override string ToolName => "controlpanel";
	public override string DisplayName => "Controlpanel";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "control_panel";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/madman07/ring_panel/goauld_panel.mdl" };
}

public sealed class DronesTool : CapTool
{
	public override string ToolName => "drones";
	public override string DisplayName => "Drones";
	public override string CapCategory => "Weapons";
	protected override string EntityClass => "drone_launcher";
	public override int MaxDefault => 2;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["explode"] = "49", ["shoot"] = "37", ["track"] = "38", ["eye_track"] = "39", ["autolink"] = "1", ["autoweld"] = "1", ["model"] = "models/props_trainstation/trashcan_indoor001b.mdl" };
}

public sealed class FloorchevronTool : CapTool
{
	public override string ToolName => "floorchevron";
	public override string DisplayName => "Floorchevron";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "floorchevron";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/The_Sniper_9/Universe/Stargate/floorchevron.mdl", ["autoweld"] = "1" };
}

public sealed class GoauldIrisTool : CapTool
{
	public override string ToolName => "goauld_iris";
	public override string DisplayName => "Goauld Iris";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "goauld_iris";
	public override int MaxDefault => 5;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["toggle"] = "39", ["activate"] = "12", ["deactivate"] = "13" };
}

public sealed class JammingTool : CapTool
{
	public override string ToolName => "jamming";
	public override string DisplayName => "Jamming";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "jamming_device";
	public override int MaxDefault => 5;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["immunity"] = "0", ["size"] = "100", ["toggle"] = "39", ["model"] = "models/micropro/shield_gen.mdl" };
}

public sealed class NaqBottleTool : CapTool
{
	public override string ToolName => "naq_bottle";
	public override string DisplayName => "Naq Bottle";
	public override string CapCategory => "Energy";
	protected override string EntityClass => "naquadah_bottle";
	public override int MaxDefault => 5;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autolink"] = "1", ["autoweld"] = "1", ["model"] = "models/sandeno/naquadah_bottle.mdl" };
}

public sealed class NaqbombTool : CapTool
{
	public override string ToolName => "naqbomb";
	public override string DisplayName => "Naqbomb";
	public override string CapCategory => "Weapons";
	protected override string EntityClass => "naquadah_bomb";
	public override int MaxDefault => 1;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["detonationCode"] = "", ["abortCode"] = "", ["yield"] = "100", ["chargeTime"] = "4", ["model"] = "models/MarkJaw/gate_buster.mdl", ["autoweld"] = "0", ["hud"] = "0", ["cart"] = "1" };
}

public sealed class SgcZpmHubTool : CapTool
{
	public override string ToolName => "sgc_zpm_hub";
	public override string DisplayName => "Sgc Zpm Hub";
	public override string CapCategory => "Energy";
	protected override string EntityClass => "sgc_zpm_hub";
	public override int MaxDefault => 5;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/micropro/zpmslot/zpm_slot.mdl" };
}

public sealed class StaffWeaponTool : CapTool
{
	public override string ToolName => "staff_weapon";
	public override string DisplayName => "Staff Weapon";
	public override string CapCategory => "Weapons";
	protected override string EntityClass => "staff_weapon_glider";
	public override int MaxDefault => 2;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["shoot"] = "37", ["explode"] = "38", ["autolink"] = "1", ["autoweld"] = "1", ["shaft"] = "1", ["explosion"] = "1", ["explosion_colorize"] = "0", ["r"] = "255", ["g"] = "200", ["b"] = "120", ["add_cannon_velocity"] = "0", ["model"] = "models/votekick/s_turret.mdl" };
}

public sealed class StargateCloakingTool : CapTool
{
	public override string ToolName => "stargate_cloaking";
	public override string DisplayName => "Stargate Cloaking";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "cloaking_generator";
	public override int MaxDefault => 1;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autolink"] = "1", ["autoweld"] = "1", ["immunity"] = "0", ["size"] = "1", ["attached"] = "1", ["toggle"] = "39", ["model"] = "models/props_c17/clock01.mdl", ["phase_shift"] = "0" };
}

public sealed class StargateDhdTool : CapTool
{
	public override string ToolName => "stargate_dhd";
	public override string DisplayName => "Stargate Dhd";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "mobile_dhd";
	public override int MaxDefault => 3;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autolink"] = "1", ["autoweld"] = "1", ["toggle"] = "43", ["model"] = "models/props_c17/clock01.mdl" };
}

public sealed class StargateIrisTool : CapTool
{
	public override string ToolName => "stargate_iris";
	public override string DisplayName => "Stargate Iris";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "stargate_iris";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autolink"] = "1", ["autoweld"] = "1", ["toggle"] = "39", ["activate"] = "12", ["deactivate"] = "13", ["model"] = "models/zup/Stargate/iris.mdl" };
}

public sealed class StargateShieldTool : CapTool
{
	public override string ToolName => "stargate_shield";
	public override string DisplayName => "Stargate Shield";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "shield_generator";
	public override int MaxDefault => 1;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autolink"] = "1", ["autoweld"] = "1", ["immunity"] = "0", ["size"] = "100", ["toggle"] = "39", ["strength"] = "0", ["bubble"] = "1", ["containment"] = "0", ["passing_draw"] = "0", ["anti_noclip"] = "0", ["r"] = "255", ["g"] = "255", ["b"] = "255", ["model"] = "models/micropro/shield_gen.mdl" };
}

public sealed class StargateShieldIdentifierTool : CapTool
{
	public override string ToolName => "stargate_shield_identifier";
	public override string DisplayName => "Stargate Shield Identifier";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "shield_identifier";
	public override int MaxDefault => 5;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/props_lab/reciever01b.mdl" };
}

public sealed class SupergateDhdTool : CapTool
{
	public override string ToolName => "supergate_dhd";
	public override string DisplayName => "Supergate Dhd";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "supergate_dhd";
	public override int MaxDefault => 2;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autolink"] = "1", ["autoweld"] = "1", ["toggle"] = "45", ["model"] = "models/Madman07/supergate_dhd/supergate_dhd.mdl" };
}

public sealed class TamperedZpmTool : CapTool
{
	public override string ToolName => "tampered_zpm";
	public override string DisplayName => "Tampered Zpm";
	public override string CapCategory => "Weapons";
	protected override string EntityClass => "tampered_zpm";
	public override int MaxDefault => 3;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["autolink"] = "1", ["model"] = "models/pg_props/pg_zpm/pg_zpm.mdl" };
}

public sealed class TokraShieldEmmiterTool : CapTool
{
	public override string ToolName => "tokra_shield_emmiter";
	public override string DisplayName => "Tokra Shield Emmiter";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "tokra_emmiter";
	public override int MaxDefault => 2;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/Madman07/tokra_shield/generator.mdl" };
}

public sealed class TokraShieldKeyTool : CapTool
{
	public override string ToolName => "tokra_shield_key";
	public override string DisplayName => "Tokra Shield Key";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "tokra_key";
	public override int MaxDefault => 1;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = "models/Madman07/tokra_shield/controller.mdl" };
}

public sealed class TollanDisablerTool : CapTool
{
	public override string ToolName => "tollan_disabler";
	public override string DisplayName => "Tollan Disabler";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "tollan_disabler";
	public override int MaxDefault => 2;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["immunity"] = "0", ["size"] = "100", ["toggle"] = "40", ["model"] = "models/Iziraider/disabler/disabler.mdl" };
}

public sealed class WraithBombTool : CapTool
{
	public override string ToolName => "wraith_bomb";
	public override string DisplayName => "Wraith Bomb";
	public override string CapCategory => "Weapons";
	protected override string EntityClass => "wraith_bomb";
	public override int MaxDefault => 1;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["power"] = "5", ["yield"] = "500", ["timer"] = "5", ["model"] = "models/Assassin21/wraith_bomb/stunner_bomb.mdl", ["autoweld"] = "0" };
}

public sealed class WraithHarvesterTool : CapTool
{
	public override string ToolName => "wraith_harvester";
	public override string DisplayName => "Wraith Harvester";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "wraith_harvester";
	public override int MaxDefault => 1;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["spit"] = "38", ["suck"] = "37", ["always_down"] = "0", ["autolink"] = "1", ["autoweld"] = "1", ["model"] = "models/props_c17/lampshade001a.mdl" };
}

public sealed class ZpmMk3Tool : CapTool
{
	public override string ToolName => "zpm_mk3";
	public override string DisplayName => "Zpm Mk3";
	public override string CapCategory => "Energy";
	protected override string EntityClass => "zpm_mk3";
	public override int MaxDefault => 6;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autolink"] = "1", ["autoweld"] = "1", ["capacity"] = "100", ["model"] = "models/pg_props/pg_zpm/pg_zpm.mdl" };
}
