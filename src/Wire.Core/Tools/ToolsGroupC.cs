using System;
using System.Collections.Generic;

namespace Wire.Tools;

public static class ToolsGroupC
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new LampTool(),
		() => new LatchTool(),
		() => new LeverTool(),
		() => new LightTool(),
		() => new PlugTool(),
		
		() => new RomTool(),
		() => new RtCameraTool(),
		() => new ScreenTool(),
	};
}


/// <summary>wire_lever (lua/wire/stools/lever.lua): the model is fixed.</summary>
public sealed class LeverTool : WireTool
{
	public override string ToolName => "lever";
	public override string DisplayName => "Lever";
	public override string WireClass => "gmod_wire_lever";
	public override string PluralName => "Levers";
	public override string Category => "Input, Output";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["min"] = "0", ["max"] = "1" };
	public override string GetModel() => "models/props_wasteland/tram_leverbase01.mdl";
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["Min"] = Num( "min" ), ["Max"] = Num( "max" ) };
}












/// <summary>wire_rt_camera (lua/wire/stools/rt_camera.lua)</summary>
public sealed class RtCameraTool : WireTool
{
	public override string ToolName => "rt_camera";
	public override string DisplayName => "RT Camera";
	public override string WireClass => "gmod_wire_rt_camera";
	public override string PluralName => "RT Cameras";
	public override string Category => "Visuals";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["default_fov"] = "80", ["model"] = "models/maxofs2d/camera.mdl",
	};
	// GetClientInfo: the FOV is handed over as the convar's string; SetCamFOV (an Int network var) reads it as a number
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["CamFOV"] = Lua.ToNumber( Info( "default_fov" ) ) is { } fov ? (object)fov : Info( "default_fov" ),
	};
}


/// <summary>wire_screen (lua/wire/stools/screen.lua): the settings are network vars (GetDataTables).</summary>
public sealed class ScreenTool : WireTool
{
	public override string ToolName => "screen";
	public override string DisplayName => "Screen";
	public override string WireClass => "gmod_wire_screen";
	public override string PluralName => "Screens";
	public override string Category => "Visuals/Screens";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_lab/monitor01b.mdl", ["singlevalue"] = "0", ["singlebigfont"] = "1", ["texta"] = "Value A",
		["textb"] = "Value B", ["createflat"] = "1", ["leftalign"] = "0", ["floor"] = "0", ["formatnumber"] = "0", ["formattime"] = "0",
	};
	public override IReadOnlyDictionary<string, object> GetDataTables() => new Dictionary<string, object>
	{
		["SingleValue"] = Num( "singlevalue" ) == 1, ["SingleBigFont"] = Num( "singlebigfont" ) == 1, ["TextA"] = Info( "texta" ),
		["TextB"] = Info( "textb" ), ["LeftAlign"] = Num( "leftalign" ) == 1, ["Floor"] = Num( "floor" ) == 1,
		["FormatNumber"] = Num( "formatnumber" ) == 1, ["FormatTime"] = Num( "formattime" ) == 1,
	};
}

