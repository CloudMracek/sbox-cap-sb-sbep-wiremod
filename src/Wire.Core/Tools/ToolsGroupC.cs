using System;
using System.Collections.Generic;

namespace Wire.Tools;

public static class ToolsGroupC
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new LampTool(),
		() => new LasReceiverTool(),
		() => new LatchTool(),
		() => new LeverTool(),
		() => new LightTool(),
		() => new LocatorTool(),
		() => new MaterializerTool(),
		() => new NailerTool(),
		() => new NumpadTool(),
		() => new OscilloscopeTool(),
		() => new OutputTool(),
		() => new PainterTool(),
		() => new PixelTool(),
		() => new PlugTool(),
		() => new PodTool(),
		() => new RadioTool(),
		() => new RangerTool(),
		() => new RelayTool(),
		() => new RomTool(),
		() => new RtCameraTool(),
		() => new RtScreenTool(),
		() => new ScreenTool(),
		() => new SensorTool(),
		() => new SimpleExplosiveTool(),
	};
}

/// <summary>wire_las_receiver (lua/wire/stools/las_receiver.lua)</summary>
public sealed class LasReceiverTool : WireTool
{
	public override string ToolName => "las_receiver";
	public override string DisplayName => "Laser Pointer Receiver";
	public override string WireClass => "gmod_wire_las_receiver";
	public override string PluralName => "Laser Pointer Receivers";
	public override string Category => "Detection";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_range.mdl",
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

/// <summary>wire_locator (lua/wire/stools/locator.lua)</summary>
public sealed class LocatorTool : WireTool
{
	public override string ToolName => "locator";
	public override string DisplayName => "Locator";
	public override string WireClass => "gmod_wire_locator";
	public override string PluralName => "Locators";
	public override string Category => "Detection/Beacon";
	public override int MaxDefault => 30;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_lab/powerbox02d.mdl", ["createflat"] = "1",
	};
}

/// <summary>wire_materializer (lua/wire/stools/materializer.lua)</summary>
public sealed class MaterializerTool : WireTool
{
	public override string ToolName => "materializer";
	public override string DisplayName => "Materializer";
	public override string WireClass => "gmod_wire_materializer";
	public override string PluralName => "Materializers";
	public override string Category => "Visuals";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["material"] = "debug/env_cubemap_model", ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["range"] = "2048",
	};
	// the Lua passes the model as a third Setup argument, which ENT:Setup(material, range) does not take
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Material"] = Info( "material" ), ["Range"] = Num( "range" ),
	};
}

/// <summary>wire_nailer (lua/wire/stools/nailer.lua)</summary>
public sealed class NailerTool : WireTool
{
	public override string ToolName => "nailer";
	public override string DisplayName => "Nailer";
	public override string WireClass => "gmod_wire_nailer";
	public override string PluralName => "Nailers";
	public override string Category => "Physics/Constraints";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["forcelim"] = "0", ["range"] = "100", ["beam"] = "1",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Flim"] = Num( "forcelim" ), ["Range"] = Num( "range" ), ["ShowBeam"] = Num( "beam" ) == 1,
	};
}

/// <summary>wire_numpad (lua/wire/stools/numpad.lua)</summary>
public sealed class NumpadTool : WireTool
{
	public override string ToolName => "numpad";
	public override string DisplayName => "Numpad";
	public override string WireClass => "gmod_wire_numpad";
	public override string PluralName => "Numpads";
	public override string Category => "Input, Output/Keyboard Interaction";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/beer/wiremod/numpad.mdl", ["modelsize"] = "", ["toggle"] = "0", ["value_off"] = "0", ["value_on"] = "0",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["toggle"] = Num( "toggle" ) == 1, ["value_off"] = Num( "value_off" ), ["value_on"] = Num( "value_on" ),
	};
}

/// <summary>wire_oscilloscope (lua/wire/stools/oscilloscope.lua)</summary>
public sealed class OscilloscopeTool : WireTool
{
	public override string ToolName => "oscilloscope";
	public override string DisplayName => "Oscilloscope";
	public override string WireClass => "gmod_wire_oscilloscope";
	public override string PluralName => "Oscilloscopes";
	public override string Category => "Visuals/Screens";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_lab/monitor01b.mdl", ["createflat"] = "0", ["interactive"] = "1",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["IsInteractive"] = Num( "interactive" ) };
}

/// <summary>wire_output (lua/wire/stools/output.lua)</summary>
public sealed class OutputTool : WireTool
{
	public override string ToolName => "output";
	public override string DisplayName => "Numpad Output";
	public override string WireClass => "gmod_wire_output";
	public override string PluralName => "Numpad Outputs";
	public override string Category => "Input, Output/Keyboard Interaction";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/beer/wiremod/numpad.mdl", ["modelsize"] = "", ["keygroup"] = "1",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["key"] = Num( "keygroup" ) };
}

/// <summary>wire_painter (lua/wire/stools/painter.lua)</summary>
public sealed class PainterTool : WireTool
{
	public override string ToolName => "painter";
	public override string DisplayName => "Painter";
	public override string WireClass => "gmod_wire_painter";
	public override string PluralName => "Painters";
	public override string Category => "Visuals";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["decal"] = "Blood", ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["range"] = "2048",
	};
	// the model is a third Setup argument in the Lua that ENT:Setup(decal, range) does not take
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Decal"] = Info( "decal" ), ["Range"] = Num( "range" ),
	};
}

/// <summary>wire_pixel (lua/wire/stools/pixel.lua): clicking a pixel does nothing (no update function).</summary>
public sealed class PixelTool : WireTool
{
	public override string ToolName => "pixel";
	public override string DisplayName => "Pixel";
	public override string WireClass => "gmod_wire_pixel";
	public override string PluralName => "Pixels";
	public override string Category => "Visuals/Indicators";
	public override bool NoLeftOnClass => true;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
	};
}

/// <summary>wire_radio (lua/wire/stools/radio.lua)</summary>
public sealed class RadioTool : WireTool
{
	public override string ToolName => "radio";
	public override string DisplayName => "Radio";
	public override string WireClass => "gmod_wire_radio";
	public override string PluralName => "Radios";
	public override string Category => "Input, Output/Data Transfer";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["channel"] = "1", ["values"] = "4", ["secure"] = "0", ["model"] = "models/props_lab/binderblue.mdl",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Channel"] = Info( "channel" ), ["values"] = Num( "values" ), ["Secure"] = Num( "secure" ) != 0,
	};
}

/// <summary>wire_ranger (lua/wire/stools/ranger.lua)</summary>
public sealed class RangerTool : WireTool
{
	public override string ToolName => "ranger";
	public override string DisplayName => "Ranger";
	public override string WireClass => "gmod_wire_ranger";
	public override string PluralName => "Rangers";
	public override string Category => "Detection";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_range.mdl", ["range"] = "1500", ["default_zero"] = "1", ["show_beam"] = "1",
		["ignore_world"] = "0", ["trace_water"] = "0", ["out_dist"] = "1", ["out_pos"] = "0", ["out_vel"] = "0", ["out_ang"] = "0",
		["out_col"] = "0", ["out_val"] = "0", ["out_sid"] = "0", ["out_uid"] = "0", ["out_eid"] = "0", ["out_hnrm"] = "0", ["hires"] = "0",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["range"] = Num( "range" ), ["default_zero"] = Flag( "default_zero" ), ["show_beam"] = Flag( "show_beam" ),
		["ignore_world"] = Flag( "ignore_world" ), ["trace_water"] = Flag( "trace_water" ), ["out_dist"] = Flag( "out_dist" ),
		["out_pos"] = Flag( "out_pos" ), ["out_vel"] = Flag( "out_vel" ), ["out_ang"] = Flag( "out_ang" ), ["out_col"] = Flag( "out_col" ),
		["out_val"] = Flag( "out_val" ), ["out_sid"] = Flag( "out_sid" ), ["out_uid"] = Flag( "out_uid" ), ["out_eid"] = Flag( "out_eid" ),
		["out_hnrm"] = Flag( "out_hnrm" ), ["hires"] = Flag( "hires" ),
	};
}

/// <summary>wire_relay (lua/wire/stools/relay.lua)</summary>
public sealed class RelayTool : WireTool
{
	public override string ToolName => "relay";
	public override string DisplayName => "Relay";
	public override string WireClass => "gmod_wire_relay";
	public override string PluralName => "Relays";
	public override string Category => "Input, Output/Data Transfer";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["keygroupoff"] = "0", ["keygroup1"] = "1", ["keygroup2"] = "2", ["keygroup3"] = "3", ["keygroup4"] = "4", ["keygroup5"] = "5",
		["nokey"] = "0", ["toggle"] = "1", ["normclose"] = "0", ["poles"] = "1", ["throws"] = "2", ["model"] = "models/kobilica/relay.mdl",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["keygroup1"] = Num( "keygroup1" ), ["keygroup2"] = Num( "keygroup2" ), ["keygroup3"] = Num( "keygroup3" ),
		["keygroup4"] = Num( "keygroup4" ), ["keygroup5"] = Num( "keygroup5" ), ["keygroupoff"] = Num( "keygroupoff" ),
		["toggle"] = Num( "toggle" ) != 0, ["normclose"] = Num( "normclose" ), ["poles"] = Num( "poles" ), ["throws"] = Num( "throws" ),
		["nokey"] = Num( "nokey" ) != 0,
	};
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

/// <summary>wire_rt_screen (lua/wire/stools/rt_screen.lua)</summary>
public sealed class RtScreenTool : WireTool
{
	public override string ToolName => "rt_screen";
	public override string DisplayName => "RT Screen";
	public override string WireClass => "gmod_wire_rt_screen";
	public override string PluralName => "RT Screens";
	public override string Category => "Visuals";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/kobilica/wiremonitorbig.mdl", ["screenmaterial"] = "normal",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["ScreenMaterial"] = Info( "screenmaterial" ) };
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

/// <summary>wire_simple_explosive (lua/wire/stools/simple_explosive.lua)</summary>
public sealed class SimpleExplosiveTool : WireTool
{
	public override string ToolName => "simple_explosive";
	public override string DisplayName => "Explosives (Simple)";
	public override string WireClass => "gmod_wire_simple_explosive";
	public override string PluralName => "Simple Explosives";
	public override string Category => "Physics";
	public override bool ReloadSetsModel => true;
	public override string? ReloadHelp => "Copy model";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_c17/oildrum001_explosive.mdl", ["modelman"] = "", ["trigger"] = "1", ["damage"] = "200", ["radius"] = "300",
		["removeafter"] = "0",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["key"] = Num( "trigger" ), ["damage"] = Num( "damage" ), ["removeafter"] = Num( "removeafter" ) == 1, ["radius"] = Num( "radius" ),
	};
}
