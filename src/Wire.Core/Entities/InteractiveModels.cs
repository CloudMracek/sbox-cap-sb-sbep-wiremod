using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>
/// WireLib.GetInteractiveModel / IsValidInteractiveModel: the widget names of each prop model (the output names an
/// interactive device creates, in order). The widget layout (positions, kinds) is client UI and not kept.
/// The sink models are copies of the bathtub (copyPropUI).
/// </summary>
public static class InteractiveModels
{
	static readonly Dictionary<string, string[]> Table = new()
	{
		["models/props_lab/reciever01a.mdl"] = new[] { "Switch1", "Switch2", "Knob1", "Knob2", "Knob3", "Knob4", "Knob5", "Knob6", "Knob7", "Knob8", "Knob9", "Knob10", "Knob11", "Knob12", "Knob13", "Knob14" },
		["models/props_lab/reciever01b.mdl"] = new[] { "Button1", "Button2", "Button3", "Button4", "Knob1", "Knob2", "Knob3", "Knob4", "Knob5", "Knob6" },
		["models/props_lab/keypad.mdl"] = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9" },
		["models/beer/wiremod/numpad.mdl"] = new[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "Enter", "+", "-", "*", "/", ".", "Numlock" },
		["models/props_interiors/bathtub01a.mdl"] = new[] { "Hot", "Cold" },
		["models/props_lab/citizenradio.mdl"] = new[] { "Knob1", "Knob2", "Knob3", "Knob4", "Knob5", "Knob6", "Knob7", "Knob8" },
		["models/props_lab/reciever01c.mdl"] = new[] { "Knob1", "Knob2", "Knob3", "Knob4", "Knob5", "Knob6" },
		["models/props_lab/reciever01d.mdl"] = new[] { "Knob1", "Knob2", "Knob3", "Knob4", "Knob5", "Knob6" },
		["models/props_interiors/vendingmachinesoda01a.mdl"] = new[] { "1", "2", "3", "4", "5", "6", "7", "8" },
		["models/props_c17/furniturewashingmachine001a.mdl"] = new[] { "Knob" },
		["models/props_trainstation/payphone001a.mdl"] = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#" },
		["models/props_lab/plotter.mdl"] = new[] { "Button1", "Button2", "Button3", "Button4", "Button5", "Button6", "Button7", "Button8", "Button9", "Button10", "Button11", "Button12" },
		["models/props_lab/monitor01b.mdl"] = new[] { "Knob1", "Knob2", "Knob3" },
	};

	static InteractiveModels()
	{
		Table["models/props_c17/furnituresink001a.mdl"] = Table["models/props_interiors/bathtub01a.mdl"];
		Table["models/props_interiors/sinkkitchen01a.mdl"] = Table["models/props_interiors/bathtub01a.mdl"];
		Table["models/props_wasteland/prison_sink001a.mdl"] = Table["models/props_interiors/bathtub01a.mdl"];
	}

	public static bool IsValid( string model ) => Table.ContainsKey( model );
	public static string[]? Widgets( string model ) => Table.TryGetValue( model, out var w ) ? w : null;
}

/// <summary>WireGPU_Monitors[model].RatioX of wire/wiremonitors.lua (only the screens with a fixed box; the two FromBox billboards are absent).</summary>
public static class WireMonitors
{
	static readonly Dictionary<string, double> Ratio = new();

	/// <summary>WireGPU_FromBox_Helper: RatioX = (y2-y1)/(x2-x1) of the box centred on its middle (single-precision vector maths).</summary>
	static void Box( string model, float minx, float miny, float maxx, float maxy )
	{
		float cx = (minx + maxx) * 0.5f, cy = (miny + maxy) * 0.5f;
		float x1 = minx - cx, y1 = miny - cy, x2 = maxx - cx, y2 = maxy - cy;
		Ratio[model] = ((double)y2 - y1) / ((double)x2 - x1);
	}

	/// <summary>WireGPU_AddMonitor: RatioX = (y2-y1)/(x2-x1).</summary>
	static void Mon( string model, double x1, double x2, double y1, double y2 ) => Ratio[model] = (y2 - y1) / (x2 - x1);

	static WireMonitors()
	{
		Box( "models/props_lab/workspace002.mdl", -20f, 49f, 16.2f, 84f );
		Box( "models/props_c17/tv_monitor01.mdl", -9.1f, -4.6f, 5.5f, 5.8f );
		Box( "models/props_lab/monitor01a.mdl", -9.3f, -4.9f, 9.3f, 10.4f );
		Box( "models/props_lab/monitor02.mdl", -9.0f, 6.3f, 9.0f, 21.2f );
		Box( "models/props_wasteland/controlroom_monitor001b.mdl", -10.2f, -12.6f, 10.7f, 4.7f );
		Box( "models/props_lab/reciever01b.mdl", -5.93f, -2f, -1.74f, 2.1f );
		Box( "models/props_c17/consolebox03a.mdl", 4f, 2f, 10.6f, 7.1f );
		Box( "models/props_c17/consolebox05a.mdl", -6f, 0f, 0.9f, 5.1f );
		Box( "models/props_lab/reciever01c.mdl", -5.2f, -1.7f, -0.2f, 0.8f );
		Box( "models/props_lab/reciever01d.mdl", -5.2f, -1.7f, -0.2f, 0.8f );
		Box( "models/props_c17/consolebox01a.mdl", 8.5f, 7.2f, 15f, 9.4f );
		Box( "models/props_combine/combine_interface001.mdl", -9.9f, 25.6f, 5.7f, 33.5f );
		Box( "models/props_c17/cashregister01a.mdl", -9.2f, 8.5f, 4.4f, 11.6f );
		Box( "models/props_combine/combine_monitorbay.mdl", -30.7f, -26f, 38f, 34.7f );
		Box( "models/props_lab/workspace001.mdl", 4f, 37f, 21.2f, 52f );
		Box( "models/props_lab/citizenradio.mdl", -5.8f, 11.7f, 11.3f, 15.3f );
		Box( "models/props_lab/securitybank.mdl", -4.6f, 66f, 25f, 86.5f );
		Box( "models/beer/wiremod/gps.mdl", -2.9f, -2.1f, 2.9f, 2.9f );
		Box( "models/beer/wiremod/gate_e2.mdl", -2.8f, -2.8f, 2.8f, 2.8f );
		Box( "models/beer/wiremod/targetfinder.mdl", -3.2f, -2.3f, 3.2f, 1.2f );
		Box( "models/bull/gates/microcontroller1.mdl", -2.3f, -1.2f, 2.3f, 1.2f );
		Box( "models/bull/gates/microcontroller2.mdl", -4.3f, -1.2f, 4.3f, 1.2f );
		Box( "models/jaanus/wiretool/wiretool_gate.mdl", -2.9f, -2.9f, 2.9f, 2.9f );
		Box( "models/jaanus/wiretool/wiretool_controlchip.mdl", -3.4f, -1.5f, 3.4f, 1.5f );
		Box( "models/props_lab/keypad.mdl", -1.7f, 2f, 1.7f, 4f );
		Box( "models/weapons/w_c4_planted.mdl", 1.5f, 1.35f, 7.8f, 4.6f );
		Box( "models/weapons/w_toolgun.mdl", -1.4f, 4.7f, 1.05f, 7.16f );
		Box( "models/xqm/panel1x1.mdl", -9.2f, -9.2f, 9.2f, 9.2f );
		Box( "models/xqm/panel1x2.mdl", -9.2f, -31.2f, 9.2f, 9.2f );
		Box( "models/xqm/box5s.mdl", -9.2f, -9.2f, 9.2f, 9.2f );
		Box( "models/props_lab/miniteleport.mdl", 20.8f, -8.1f, 30.2f, -3.7f );
		Box( "models/props_lab/plotter.mdl", -10.2f, -19.5f, -6.7f, -18.3f );
		Box( "models/props_combine/combine_interface002.mdl", -14.15f, 27.5f, 11.5f, 32.3f );
		Box( "models/props_combine/combine_interface003.mdl", -20.3f, 48.7f, 19.9f, 50.9f );
		Box( "models/props_combine/combine_intmonitor003.mdl", -17f, 0f, 15f, 48.5f );
		Box( "models/props_combine/combine_intmonitor001.mdl", -16f, 3f, 10f, 48.5f );
		Box( "models/props_lab/workspace003.mdl", 110f, 73.3f, 149f, 96f );
		Box( "models/props_lab/workspace004.mdl", 4.2f, 37f, 21.4f, 52f );
		Box( "models/props_lab/servers.mdl", -18.2f, 7.8f, -4.7f, 19.1f );
		Box( "models/fasteroid/bull/lcd1.mdl", -4.91f, -1.02f, 1.31f, 1.02f );
		Box( "models/fasteroid/bull/lcd2.mdl", -4.91f, -1.02f, 7.52f, 1.02f );
		Box( "models/fasteroid/bull/lcd3.mdl", -4.91f, -3.11f, 7.52f, 1.02f );
		Box( "models/fasteroid/bull/lcd4.mdl", -4.91f, -3.11f, 26.22f, 1.02f );
		Box( "models/fasteroid/bull/lcd5.mdl", -4.91f, -3.11f, 10.65f, 1.02f );
		Box( "models/props/cs_militia/television_console01.mdl", -22f, 23f, 22f, 55f );
		Box( "models/props/cs_militia/tv_console.mdl", -22f, 11f, 22f, 42f );
		Mon( "models/props_lab/monitor01b.mdl", -5.535, 3.5, -4.1, 5.091 );
		Mon( "models/kobilica/wiremonitorsmall.mdl", -4.4, 4.5, 0.6, 9.5 );
		Mon( "models/props/cs_office/computer_monitor.mdl", -10.5, 10.5, 8.6, 24.7 );
		Mon( "models/kobilica/wiremonitorbig.mdl", -11.5, 11.6, 1.6, 24.5 );
		Mon( "models/blacknecro/tv_plasma_4_3.mdl", -27.87, 27.87, -20.93, 20.93 );
		Mon( "models/props/cs_office/tv_plasma.mdl", -28.5, 28.5, 2, 36 );
		Mon( "models/props/cs_assault/billboard.mdl", -110.512, 110.512, -57.647, 57.647 );
		Mon( "models/hunter/blocks/cube1x1x1.mdl", -23.275, 23.275, -23.275, 23.275 );
		Mon( "models/hunter/plates/plate1x1.mdl", -23.275, 23.275, -23.275, 23.275 );
		Mon( "models/hunter/plates/plate2x2.mdl", -47.45, 47.45, -47.45, 47.45 );
		Mon( "models/hunter/plates/plate05x05.mdl", -11.8265, 11.8265, -11.8265, 11.8265 );
		Mon( "models/props/cs_militia/reload_bullet_tray.mdl", 0, 7.68, 0, 4.608 );
		Mon( "models/props_phx/rt_screen.mdl", -28.5, 28.5, 2, 36 );
		Mon( "models/props_phx/construct/windows/window1x1.mdl", -17.3, 17.3, -17.3, 17.3 );
	}

	public static double? RatioX( string model ) => Ratio.TryGetValue( model, out var r ) ? r : null;
}
