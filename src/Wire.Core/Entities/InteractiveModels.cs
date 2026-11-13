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

/// <summary>One WireGPU_Monitors[model] entry of wire/wiremonitors.lua.</summary>
public sealed record WireMonitor( string Name, Vec3 Offset, double RS, double RatioX, double X1, double X2, double Y1, double Y2, double Z, Ang Rot, bool Translucent );

/// <summary>WireGPU_Monitors: where on each model the screen sits (offset, rotation, size) as the wire screens and the graphics tablet use it.</summary>
public static class WireMonitors
{
	static readonly Dictionary<string, WireMonitor> Table = new();

	public static WireMonitor? Get( string model ) => Table.TryGetValue( model, out var m ) ? m : null;
	public static double? RatioX( string model ) => Get( model )?.RatioX;

	static Vec3 V( double x, double y, double z ) => SourceMath.Vec( x, y, z );
	static Ang Ang( double p, double y, double r ) => SourceMath.Ang( p, y, r );

	/// <summary>WireGPU_AddMonitor(name, model, tof, tou, tor, trs, x1, x2, y1, y2, rot, translucent); rot true is "not an angle" and becomes Angle(0,90,0), nil Angle(0,90,90).</summary>
	static void AddMonitor( string name, string model, double tof, double tou, double tor, double? trs, double x1, double x2, double y1, double y2, bool? rot, bool translucent )
	{
		var rotation = rot == null ? Ang( 0, 90, 90 ) : Ang( 0, 90, 0 );
		Table[model] = new WireMonitor( name, V( tof, -tor, tou ), (trs ?? (y2 - y1) / 512) / 2, (y2 - y1) / (x2 - x1), x1, x2, y1, y2, tof, rotation, translucent );
	}

	static int MinDimension( Vec3 v ) => v.X - 0.002 < v.Y ? (v.X - 0.002 < v.Z ? 0 : 2) : (v.Y < v.Z ? 1 : 2);
	static int MaxDimension( Vec3 v ) => v.X - 0.002 > v.Y ? (v.X > v.Z ? 0 : 2) : (v.Y + 0.002 > v.Z ? 1 : 2);
	static Vec3 Axis( int i ) => i == 0 ? new Vec3( 1, 0, 0 ) : i == 1 ? new Vec3( 0, 1, 0 ) : new Vec3( 0, 0, 1 );

	/// <summary>WireGPU_FromBox: the box is rotated so the thinnest side faces up, the widest runs forward.</summary>
	static void FromBox( string name, string model, Vec3 boxmin, Vec3 boxmax )
	{
		var dim = SourceMath.Sub( boxmax, boxmin );
		var mindim = Axis( MinDimension( dim ) );
		var maxdim = Axis( MaxDimension( dim ) );
		var rot = SourceMath.Add( SourceMath.VectorAngles( mindim ), Ang( 90, 0, 0 ) );
		if ( Math.Abs( SourceMath.Dot( maxdim, SourceMath.AngleVectors( rot ).Forward ) ) < 0.01 )
			rot = SourceMath.RotateAroundAxis( rot, mindim, 90 );
		var b1 = SourceMath.WorldToLocal( boxmin, Ang( 0, 0, 0 ), V( 0, 0, 0 ), rot ).Pos;
		var b2 = SourceMath.WorldToLocal( boxmax, Ang( 0, 0, 0 ), V( 0, 0, 0 ), rot ).Pos;
		var lo = V( Math.Min( b1.X, b2.X ), Math.Min( b1.Y, b2.Y ), Math.Min( b1.Z, b2.Z ) );
		var hi = V( Math.Max( b1.X, b2.X ), Math.Max( b1.Y, b2.Y ), Math.Max( b1.Z, b2.Z ) );
		BoxHelper( name, model, lo, hi, rot );
	}

	/// <summary>WireGPU_FromBox_Helper: boxmin/boxmax are already in the screen's rotation.</summary>
	static void BoxHelper( string name, string model, Vec3 boxmin, Vec3 boxmax, Ang rot )
	{
		var center = SourceMath.Mul( SourceMath.Add( boxmin, boxmax ), 0.5 );
		var offset = V( center.X, center.Y, boxmax.Z + 0.2 );
		boxmin = SourceMath.Sub( boxmin, offset );
		boxmax = SourceMath.Sub( boxmax, offset );
		double x1 = boxmin.X, y1 = boxmin.Y, x2 = boxmax.X, y2 = boxmax.Y;
		offset = SourceMath.Rotate( offset, rot );
		Table[model] = new WireMonitor( name, offset, (y2 - y1) / 1024, (y2 - y1) / (x2 - x1), x1, x2, y1, y2, offset.Z, rot, false );
	}

	static WireMonitors()
	{
		BoxHelper( "Workspace 002", "models/props_lab/workspace002.mdl", V( -20, 49, -34 ), V( 16.2, 84, -30.5 ), Ang( 0, 133.34, 59.683 ) );
		AddMonitor( "Small TV", "models/props_lab/monitor01b.mdl", 6.53, 0.45, 1.0, 0.0185, -5.535, 3.5, -4.1, 5.091, null, false );
		BoxHelper( "Old TV", "models/props_c17/tv_monitor01.mdl", V( -9.1, -4.6, -3 ), V( 5.5, 5.8, 6 ), Ang( 0, 90, 90 ) );
		AddMonitor( "Monitor Small", "models/kobilica/wiremonitorsmall.mdl", 0.3, 5.0, 0, 0.0175, -4.4, 4.5, 0.6, 9.5, null, false );
		AddMonitor( "LCD Monitor (4:3)", "models/props/cs_office/computer_monitor.mdl", 3.3, 16.7, 0, 0.031, -10.5, 10.5, 8.6, 24.7, null, false );
		AddMonitor( "Monitor Big", "models/kobilica/wiremonitorbig.mdl", 0.2, 13, 0, 0.045, -11.5, 11.6, 1.6, 24.5, null, false );
		AddMonitor( "Plasma TV (4:3)", "models/blacknecro/tv_plasma_4_3.mdl", 0.1, -0.5, 0, 0.082, -27.87, 27.87, -20.93, 20.93, null, false );
		AddMonitor( "Plasma TV (16:10)", "models/props/cs_office/tv_plasma.mdl", 6.1, 18.93, 0, 0.065, -28.5, 28.5, 2, 36, null, false );
		AddMonitor( "Billboard", "models/props/cs_assault/billboard.mdl", 1, 0, 0, 0.23, -110.512, 110.512, -57.647, 57.647, null, false );
		BoxHelper( "Beige CRT Monitor", "models/props_lab/monitor01a.mdl", V( -9.3, -4.9, -3 ), V( 9.3, 10.4, 12.45 ), Ang( 0, 90, 85 ) );
		BoxHelper( "White CRT Monitor", "models/props_lab/monitor02.mdl", V( -9.0, 6.3, -3 ), V( 9.0, 21.2, 12.8 ), Ang( 0, 90, 82.5 ) );
		AddMonitor( "Cube 1x1x1", "models/hunter/blocks/cube1x1x1.mdl", 24, 0, 0, null, -23.275, 23.275, -23.275, 23.275, null, false );
		AddMonitor( "Panel 1x1", "models/hunter/plates/plate1x1.mdl", 0, 1.7, 0, null, -23.275, 23.275, -23.275, 23.275, true, false );
		AddMonitor( "Panel 2x2", "models/hunter/plates/plate2x2.mdl", 0, 1.7, 0, null, -47.45, 47.45, -47.45, 47.45, true, false );
		AddMonitor( "Panel 0.5x0.5", "models/hunter/plates/plate05x05.mdl", 0, 1.7, 0, null, -11.8265, 11.8265, -11.8265, 11.8265, true, false );
		AddMonitor( "Tray", "models/props/cs_militia/reload_bullet_tray.mdl", 0, 0.8, 0, null, 0, 7.68, 0, 4.608, true, false );
		BoxHelper( "Wall-mounted TV", "models/props_wasteland/controlroom_monitor001b.mdl", V( -10.2, -12.6, -3 ), V( 10.7, 4.7, 15.38 ), Ang( 0, 90, 103.2 ) );
		BoxHelper( "Oscilloscope", "models/props_lab/reciever01b.mdl", V( -5.93, -2, -3 ), V( -1.74, 2.1, 6.225 ), Ang( 0, 90, 90 ) );
		BoxHelper( "Oscilloscope 2", "models/props_c17/consolebox03a.mdl", V( 4, 2, -10 ), V( 10.6, 7.1, 10 ), Ang( 0, 90, 90 ) );
		BoxHelper( "Oscilloscope 3", "models/props_c17/consolebox05a.mdl", V( -6, 0, -10 ), V( 0.9, 5.1, 11 ), Ang( 0, 90, 87 ) );
		BoxHelper( "Receiver", "models/props_lab/reciever01c.mdl", V( -5.2, -1.7, -3 ), V( -0.2, 0.8, 5.5 ), Ang( 0, 90, 90 ) );
		BoxHelper( "Receiver 2", "models/props_lab/reciever01d.mdl", V( -5.2, -1.7, -3 ), V( -0.2, 0.8, 5.5 ), Ang( 0, 90, 90 ) );
		BoxHelper( "Oscilloscope 4", "models/props_c17/consolebox01a.mdl", V( 8.5, 7.2, -10 ), V( 15, 9.4, 16.4 ), Ang( 0, 90, 90 ) );
		BoxHelper( "Combine Console", "models/props_combine/combine_interface001.mdl", V( -9.9, 25.6, -10 ), V( 5.7, 33.5, 34.2 ), Ang( 0, 90, 41.5 ) );
		BoxHelper( "Cash Register", "models/props_c17/cashregister01a.mdl", V( -9.2, 8.5, -10 ), V( 4.4, 11.6, -5.9 ), Ang( 0, 180, 90 ) );
		BoxHelper( "Combine Monitor", "models/props_combine/combine_monitorbay.mdl", V( -30.7, -26, -10 ), V( 38, 34.7, -2 ), Ang( 0, 90, 90 ) );
		BoxHelper( "Workspace 001", "models/props_lab/workspace001.mdl", V( 4, 37, 0 ), V( 21.2, 52, 11.1 ), Ang( 0, 15, 83 ) );
		BoxHelper( "Radio", "models/props_lab/citizenradio.mdl", V( -5.8, 11.7, -3 ), V( 11.3, 15.3, 8.2 ), Ang( 0, 90, 90 ) );
		BoxHelper( "Security Bank", "models/props_lab/securitybank.mdl", V( -4.6, 66, -3 ), V( 25, 86.5, 12 ), Ang( 0, 90, 90 ) );
		BoxHelper( "GPS", "models/beer/wiremod/gps.mdl", V( -2.9, -2.1, -3 ), V( 2.9, 2.9, 1.18 ), Ang( 0, 90, 0 ) );
		BoxHelper( "E2", "models/beer/wiremod/gate_e2.mdl", V( -2.8, -2.8, -3 ), V( 2.8, 2.8, 0.55 ), Ang( 0, 90, 0 ) );
		BoxHelper( "Target Finder", "models/beer/wiremod/targetfinder.mdl", V( -3.2, -2.3, -3 ), V( 3.2, 1.2, 1.5 ), Ang( 0, 90, 0 ) );
		BoxHelper( "4-pin DIP", "models/bull/gates/microcontroller1.mdl", V( -2.3, -1.2, -3 ), V( 2.3, 1.2, 0.96 ), Ang( 0, 90, 0 ) );
		BoxHelper( "8-pin DIP", "models/bull/gates/microcontroller2.mdl", V( -4.3, -1.2, -3 ), V( 4.3, 1.2, 0.96 ), Ang( 0, 90, 0 ) );
		BoxHelper( "Gate", "models/jaanus/wiretool/wiretool_gate.mdl", V( -2.9, -2.9, -3 ), V( 2.9, 2.9, 0.82 ), Ang( 0, 90, 0 ) );
		BoxHelper( "Controller", "models/jaanus/wiretool/wiretool_controlchip.mdl", V( -3.4, -1.5, -3 ), V( 3.4, 1.5, 0.82 ), Ang( 0, 90, 0 ) );
		BoxHelper( "Keypad", "models/props_lab/keypad.mdl", V( -1.7, 2, -3 ), V( 1.7, 4, 0.68 ), Ang( 0, 90, 90 ) );
		BoxHelper( "C4", "models/weapons/w_c4_planted.mdl", V( 1.5, 1.35, -3 ), V( 7.8, 4.6, 8.65 ), Ang( 0, -90, 0 ) );
		BoxHelper( "Toolgun", "models/weapons/w_toolgun.mdl", V( -1.4, 4.7, -3 ), V( 1.05, 7.16, -0.14 ), Ang( 0, -90, 45 ) );
		BoxHelper( "Blue Panel 1x1", "models/xqm/panel1x1.mdl", V( -9.2, -9.2, -3 ), V( 9.2, 9.2, -0.3 ), Ang( 0, -90, 0 ) );
		BoxHelper( "Blue Panel 1x2", "models/xqm/panel1x2.mdl", V( -9.2, -31.2, -3 ), V( 9.2, 9.2, -0.3 ), Ang( 0, -90, 0 ) );
		BoxHelper( "Blue Box", "models/xqm/box5s.mdl", V( -9.2, -9.2, -3 ), V( 9.2, 9.2, 9.3 ), Ang( 0, -90, 90 ) );
		BoxHelper( "Teleporter", "models/props_lab/miniteleport.mdl", V( 20.8, -8.1, -3 ), V( 30.2, -3.7, 17.8 ), Ang( 0, 90, 55 ) );
		BoxHelper( "Printer", "models/props_lab/plotter.mdl", V( -10.2, -19.5, -3 ), V( -6.7, -18.3, 39.6 ), Ang( 0, 90, 0 ) );
		BoxHelper( "Combine Console 2", "models/props_combine/combine_interface002.mdl", V( -14.15, 27.5, -10 ), V( 11.5, 32.3, 34.2 ), Ang( 0, 90, 41.5 ) );
		BoxHelper( "Combine Console 3", "models/props_combine/combine_interface003.mdl", V( -20.3, 48.7, -10 ), V( 19.9, 50.9, 13 ), Ang( 0.5, 91, 70 ) );
		BoxHelper( "Combine Monitor 2", "models/props_combine/combine_intmonitor003.mdl", V( -17, 0, -10 ), V( 15, 48.5, 22.8 ), Ang( 0, 90, 90 ) );
		BoxHelper( "Combine Monitor 3", "models/props_combine/combine_intmonitor001.mdl", V( -16, 3, -10 ), V( 10, 48.5, -4.1 ), Ang( 0, 90, 90 ) );
		BoxHelper( "Workspace 003", "models/props_lab/workspace003.mdl", V( 110, 73.3, -3 ), V( 149, 96, -1 ), Ang( 0, 90, 101 ) );
		BoxHelper( "Workspace 004", "models/props_lab/workspace004.mdl", V( 4.2, 37, 0 ), V( 21.4, 52, 11.1 ), Ang( 0, 15, 83 ) );
		BoxHelper( "Servers", "models/props_lab/servers.mdl", V( -18.2, 7.8, 0 ), V( -4.7, 19.1, 12.1 ), Ang( 0, 90, 82 ) );
		AddMonitor( "Plasma TV (16:10) 2", "models/props_phx/rt_screen.mdl", 6.1, 18.93, 0, 0.065, -28.5, 28.5, 2, 36, null, false );
		BoxHelper( "8x2 LCD", "models/fasteroid/bull/lcd1.mdl", V( -4.91, -1.02, -3 ), V( 1.31, 1.02, 0.8 ), Ang( 0, 90, 0 ) );
		BoxHelper( "16x2 LCD", "models/fasteroid/bull/lcd2.mdl", V( -4.91, -1.02, -3 ), V( 7.52, 1.02, 0.8 ), Ang( 0, 90, 0 ) );
		BoxHelper( "16x4 LCD", "models/fasteroid/bull/lcd3.mdl", V( -4.91, -3.11, -3 ), V( 7.52, 1.02, 0.8 ), Ang( 0, 90, 0 ) );
		BoxHelper( "40x4 LCD", "models/fasteroid/bull/lcd4.mdl", V( -4.91, -3.11, -3 ), V( 26.22, 1.02, 0.8 ), Ang( 0, 90, 0 ) );
		BoxHelper( "20x4 LCD", "models/fasteroid/bull/lcd5.mdl", V( -4.91, -3.11, -3 ), V( 10.65, 1.02, 0.8 ), Ang( 0, 90, 0 ) );
		BoxHelper( "TV Console", "models/props/cs_militia/television_console01.mdl", V( -22, 23, 13.5 ), V( 22, 55, 13.5 ), Ang( 0, 90, 90 ) );
		BoxHelper( "TV Console 2", "models/props/cs_militia/tv_console.mdl", V( -22, 11, 21.5 ), V( 22, 42, 21.5 ), Ang( 0, 90, 90 ) );
		FromBox( "TF2 Red billboard", "models/props_mining/billboard001.mdl", V( 0, -168, 0 ), V( 3, 168, 192 ) );
		FromBox( "TF2 Red vs Blue billboard", "models/props_mining/billboard002.mdl", V( 0, -306, 96 ), V( 3, 306, 288 ) );
		AddMonitor( "Window", "models/props_phx/construct/windows/window1x1.mdl", 0, 1.7, 0, null, -17.3, 17.3, -17.3, 17.3, true, true );
	}
}
