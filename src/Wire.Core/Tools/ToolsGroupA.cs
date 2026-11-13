using System;
using System.Collections.Generic;

namespace Wire.Tools;

public static class ToolsGroupA
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new ButtonTool(),
		() => new SevenSegTool(), () => new AdvEmarkerTool(), () => new AdvInputTool(), () => new AddressBusTool(),
		() => new BalloonDeployerTool(), () => new BuoyancyTool(), () => new CamTool(), () => new CdDiskTool(),
		() => new CdRayTool(), () => new CharacterLcdTool(), () => new ColorerTool(), () => new ConsoleScreenTool(),
		() => new DamageDetectorTool(), () => new DataPlugTool(), () => new DataPortTool(), () => new DataRateTool(),
		() => new DataSatelliteDishTool(), () => new DataStoreTool(), () => new DataTransfererTool(), () => new DetonatorTool(),
		() => new DhddTool(), () => new DigitalScreenTool(), () => new DualInputTool(), () => new DynamicButtonTool(),
	};
}

/// <summary>wire_button (lua/wire/stools/button.lua)</summary>
public sealed class ButtonTool : WireTool
{
	public override string ToolName => "button";
	public override string DisplayName => "Button";
	public override string WireClass => "gmod_wire_button";
	public override string PluralName => "Buttons";
	public override string Category => "Input, Output";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_c17/clock01.mdl", ["model_category"] = "button", ["toggle"] = "0", ["value_off"] = "0",
		["value_on"] = "1", ["description"] = "", ["entityout"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["toggle"] = Flag( "toggle" ), ["value_off"] = Num( "value_off" ), ["value_on"] = Num( "value_on" ),
		["description"] = Info( "description" ), ["entityout"] = Flag( "entityout" ),
	};
}
