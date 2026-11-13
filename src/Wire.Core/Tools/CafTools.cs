using System.Collections.Generic;

namespace Wire.Tools;

/// <summary>lua/caf/stools/ls3_energysystems.lua</summary>
public sealed class Ls3EnergysystemsTool : CafTool
{
	public override string ToolName => "ls3_energysystems";
	public override string DisplayName => "Generators";
	public override string DeviceName => "Generator";
	public override string DefaultType => "generator_gas_o2";
	public override string DefaultSubType => "default_O2";
	public override string DefaultModel => "models/chipstiks_ls3_models/OxygenCompressor/oxygencompressor.mdl";
	public override int Limit => 30;
	public override IReadOnlyDictionary<string, string> ExtraConVars => new Dictionary<string, string> { ["extra_num"] = "0", ["extra_bool"] = "0" };
	static readonly Dictionary<string, string> renamed = new() { ["air_compressor"] = "generator_gas_o2", ["coolant_compressor"] = "generator_liquid_water", ["energy_hydro"] = "generator_energy_hydro", ["energy_solar"] = "generator_energy_solar", ["energy_wind"] = "generator_energy_wind", ["hvywater_electrolyzer"] = "generator_liquid_hvywater", ["warp_core"] = "generator_energy_fusion", ["water_air_extractor"] = "generator_gas_o2h_water", ["water_heater"] = "generator_gas_steam", ["water_pump"] = "generator_liquid_water" };
	public override IReadOnlyDictionary<string, string> RenamedClass => renamed;
	public override IReadOnlyDictionary<string, string> RenamedType => renamed;
	protected override CafGroup[] BuildGroups() => CafData.Ls3Energysystems();
	protected override Dictionary<string, object> GetExtraData() => new() { ["extra_num"] = Num( "extra_num" ), ["extra_bool"] = Num( "extra_bool" ) == 1 };
}

/// <summary>lua/caf/stools/ls3_environmental_control.lua</summary>
public sealed class Ls3EnvironmentalControlTool : CafTool
{
	public override string ToolName => "ls3_environmental_control";
	public override string DisplayName => "Environmental Control";
	public override string DeviceName => "Environmental Control";
	public override string DefaultType => "other_dispenser";
	public override string DefaultSubType => "default_other_dispenser";
	public override string DefaultModel => "models/props_combine/combine_emitter01.mdl";
	public override int Limit => 30;
	public override IReadOnlyDictionary<string, string> ExtraConVars => new Dictionary<string, string> { ["extra_num"] = "0", ["extra_bool"] = "0" };
	protected override CafGroup[] BuildGroups() => CafData.Ls3EnvironmentalControl();
}

/// <summary>lua/caf/stools/ls3_other.lua</summary>
public sealed class Ls3OtherTool : CafTool
{
	public override string ToolName => "ls3_other";
	public override string DisplayName => "Special Devices";
	public override string DeviceName => "Special Device";
	public override string DefaultType => "other_screen";
	public override string DefaultSubType => "Small";
	public override string DefaultModel => "models/SnakeSVx/small_screen_ls_1.mdl";
	public override int Limit => 30;
	protected override CafGroup[] BuildGroups() => CafData.Ls3Other();
}

/// <summary>lua/caf/stools/ls3_other_lights.lua</summary>
public sealed class Ls3OtherLightsTool : CafTool
{
	public override string ToolName => "ls3_other_lights";
	public override string DisplayName => "Special Devices - Lights";
	public override string DeviceName => "Special Device";
	public override string DefaultType => "other_lamp";
	public override string DefaultSubType => "small";
	public override string DefaultModel => "models/props_c17/FurnitureBoiler001a.mdl";
	public override int Limit => 10;
	protected override CafGroup[] BuildGroups() => CafData.Ls3OtherLights();
}

/// <summary>lua/caf/stools/ls3_receptacles.lua</summary>
public sealed class Ls3ReceptaclesTool : CafTool
{
	public override string ToolName => "ls3_receptacles";
	public override string DisplayName => "Storage Devices";
	public override string DeviceName => "Storage Device";
	public override string DefaultType => "storage_gas_o2";
	public override string DefaultSubType => "Small (Phx)";
	public override string DefaultModel => "models/props_phx/life_support/canister_small.mdl";
	public override int Limit => 20;
	public override IReadOnlyDictionary<string, string> ExtraConVars => new Dictionary<string, string> { ["extra_num"] = "0", ["extra_bool"] = "0" };
	static readonly Dictionary<string, string> renamed = new() { ["air_tank"] = "storage_gas_o2", ["coolant_tank"] = "storage_liquid_water", ["energy_cell"] = "storage_energy", ["steam_tank"] = "storage_gas_steam", ["water_tank"] = "storage_liquid_water", ["hvywater_tank"] = "storage_liquid_hvywater" };
	public override IReadOnlyDictionary<string, string> RenamedClass => renamed;
	public override IReadOnlyDictionary<string, string> RenamedType => renamed;
	protected override CafGroup[] BuildGroups() => CafData.Ls3Receptacles();
	protected override Dictionary<string, object> GetExtraData() => new() { ["extra_num"] = Num( "extra_num" ), ["extra_bool"] = Num( "extra_bool" ) == 1 };
}

/// <summary>lua/caf/stools/pumps.lua</summary>
public sealed class PumpsTool : CafTool
{
	public override string ToolName => "pumps";
	public override string DisplayName => "Resource Pumps";
	public override string Category => "Resource Distribution";
	public override string DeviceName => "Resource Pump";
	public override string DefaultType => "rd_pump";
	public override string DefaultSubType => "normal";
	public override string DefaultModel => "models/props_lab/tpplugholder_single.mdl";
	public override int Limit => 10;
	protected override CafGroup[] BuildGroups() => CafData.Pumps();
}

/// <summary>lua/caf/stools/resourcenodes.lua</summary>
public sealed class ResourceNodesTool : CafTool
{
	public override string ToolName => "resourcenodes";
	public override string DisplayName => "Resource Nodes";
	public override string Category => "Resource Distribution";
	public override string DeviceName => "Resource Node";
	public override string DefaultType => "resource_node";
	public override string DefaultSubType => "small_node";
	public override string DefaultModel => "models/SnakeSVx/small_res_node.mdl";
	public override int Limit => 30;
	public override IReadOnlyDictionary<string, string> ExtraConVars => new Dictionary<string, string> { ["auto_link"] = "0", ["custom"] = "" };
	protected override CafGroup[] BuildGroups() => CafData.Resourcenodes();
	protected override Dictionary<string, object> GetExtraData() => new() { ["auto_link"] = Num( "auto_link" ) == 1, ["custom_name"] = Info( "custom" ) };
}

/// <summary>lua/caf/stools/sb_dev_plants.lua</summary>
public sealed class SbDevPlantsTool : CafTool
{
	public override string ToolName => "sb_dev_plants";
	public override string DisplayName => "Dev Plants";
	public override string DeviceName => "Dev Plant";
	public override string DefaultType => "nature_dev_tree";
	public override string DefaultSubType => "default";
	public override string DefaultModel => "models/chipstiks_ls3_models/OxygenCompressor/oxygencompressor.mdl";
	public override int Limit => 30;
	public override bool AdminOnly => true;
	public override bool NeedsSpacebuild => true;
	public override IReadOnlyDictionary<string, string> ExtraConVars => new Dictionary<string, string> { ["rate"] = "0" };
	protected override CafGroup[] BuildGroups() => CafData.SbDevPlants();
	protected override Dictionary<string, object> GetExtraData() => new() { ["rate"] = Num( "rate" ) };
}

/// <summary>lua/caf/stools/sb_terraformer.lua</summary>
public sealed class SbTerraformerTool : CafTool
{
	public override string ToolName => "sb_terraformer";
	public override string DisplayName => "Terraformers";
	public override string DeviceName => "Terraformer";
	public override string DefaultType => "base_terraformer";
	public override string DefaultSubType => "default";
	public override string DefaultModel => "models/chipstiks_ls3_models/OxygenCompressor/oxygencompressor.mdl";
	public override int Limit => 30;
	public override string LimitName => "sb_teraformers";
	public override bool AdminOnly => true;
	public override IReadOnlyDictionary<string, string> ExtraConVars => new Dictionary<string, string> { ["rate"] = "0" };
	protected override CafGroup[] BuildGroups() => CafData.SbTerraformer();
	protected override Dictionary<string, object> GetExtraData() => new() { ["rate"] = Num( "rate" ) };
}

/// <summary>lua/caf/stools/valves.lua</summary>
public sealed class ValvesTool : CafTool
{
	public override string ToolName => "valves";
	public override string DisplayName => "Resource Valves";
	public override string Category => "Resource Distribution";
	public override string DeviceName => "Resource Valve";
	public override string DefaultType => "rd_ent_valve";
	public override string DefaultSubType => "normal";
	public override string DefaultModel => "models/ResourcePump/resourcepump.mdl";
	public override int Limit => 10;
	protected override CafGroup[] BuildGroups() => CafData.Valves();
}
