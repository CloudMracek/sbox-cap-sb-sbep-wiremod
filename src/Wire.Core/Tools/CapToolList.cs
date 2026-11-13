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
