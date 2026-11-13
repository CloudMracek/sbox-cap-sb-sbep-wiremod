using System.Collections.Generic;

namespace Wire.Tools;

// Generated from lua/weapons/gmod_tool/stools: name, entity class, limit and convars of the plain spawner stools.

public sealed class BearingTool : CapTool
{
	public override string ToolName => "bearing";
	public override string DisplayName => "Bearing";
	public override string CapCategory => "Tech";
	protected override string EntityClass => "bearing";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/Iziraider/gatebearing/bearing.mdl", ["autoweld"] = "1" };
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
