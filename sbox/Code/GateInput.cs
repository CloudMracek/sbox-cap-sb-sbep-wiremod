using System;
using System.Collections.Generic;
using Sandbox;
using Wire.Gmod;

namespace Wire.Sbox;

/// <summary>
/// The input library of the local player for the client Lua (lua/stargate/client/keyboard.lua calls input.GetKeyName / IsKeyDown / IsMouseDown /
/// LookupBinding and vgui.CursorVisible): GMod's key codes (Enums/KEY) against the S&amp;box key names.
/// GAP: the S&amp;box key name strings and the mouse actions (attack1, attack2) are the closest the engine has; the middle and the side
/// mouse buttons and the bind lookup have no S&amp;box equivalent (null / false). The "_StarGate.KeyPressed" console command the Lua sends to the
/// server has no channel yet (nothing consumes it until the sg_vehicle classes are translated).
/// </summary>
public static class GateInput
{
	// (GMod KEY_ code, name input.GetKeyName gives, S&box key name)
	static readonly (int Code, string Name, string Sbox)[] table = Build();

	static (int, string, string)[] Build()
	{
		var l = new List<(int, string, string)>();
		for ( var i = 0; i < 10; i++ ) l.Add( (1 + i, i.ToString(), i.ToString()) );
		for ( var i = 0; i < 26; i++ ) l.Add( (11 + i, ((char)('a' + i)).ToString(), ((char)('a' + i)).ToString()) );
		string[] pad = { "kp_ins", "kp_end", "kp_downarrow", "kp_pgdn", "kp_leftarrow", "kp_5", "kp_rightarrow", "kp_home", "kp_uparrow", "kp_pgup" };
		for ( var i = 0; i < 10; i++ ) l.Add( (37 + i, pad[i], "kp" + i) );
		l.AddRange( new (int, string, string)[]
		{
			(47, "kp_slash", "kp_divide"), (48, "kp_multiply", "kp_multiply"), (49, "kp_minus", "kp_minus"), (50, "kp_plus", "kp_plus"), (51, "kp_enter", "kp_enter"), (52, "kp_del", "kp_decimal"),
			(53, "[", "["), (54, "]", "]"), (55, ";", ";"), (56, "'", "'"), (57, "`", "`"), (58, ",", ","), (59, ".", "."), (60, "/", "/"), (61, "\\", "\\"), (62, "-", "-"), (63, "=", "="),
			(64, "enter", "enter"), (65, "space", "space"), (66, "backspace", "backspace"), (67, "tab", "tab"), (68, "capslock", "capslock"), (69, "numlock", "numlock"),
			(71, "scrolllock", "scrolllock"), (72, "ins", "insert"), (73, "del", "delete"), (74, "home", "home"), (75, "end", "end"), (76, "pgup", "pageup"), (77, "pgdn", "pagedown"),
			(78, "break", "pause"), (79, "shift", "shift"), (80, "rshift", "rshift"), (81, "alt", "alt"), (82, "ralt", "ralt"), (83, "ctrl", "ctrl"), (84, "rctrl", "rctrl"),
			(88, "uparrow", "up"), (89, "leftarrow", "left"), (90, "downarrow", "down"), (91, "rightarrow", "right"),
		} );
		for ( var i = 1; i <= 12; i++ ) l.Add( (91 + i, "f" + i, "f" + i) );
		return l.ToArray();
	}

	static readonly Dictionary<int, (string Name, string Sbox)> byCode = new();
	static GateInput() { foreach ( var (c, n, s) in table ) byCode[c] = (n, s); }

	/// <summary>Sets the providers of the shim (once, the client world exists then).</summary>
	public static void Install()
	{
		input.KeyNameProvider = code => code switch
		{
			107 => "mouse1", 108 => "mouse2", 109 => "mouse3", 110 => "mouse4", 111 => "mouse5", 112 => "mwheelup", 113 => "mwheeldown",
			_ => byCode.TryGetValue( code, out var k ) ? k.Name : "",
		};
		input.KeyDownProvider = code => byCode.TryGetValue( code, out var k ) && Input.Keyboard.Down( k.Sbox );
		input.MouseDownProvider = button => button switch { 107 => Input.Down( "attack1" ), 108 => Input.Down( "attack2" ), _ => false };
		vgui.CursorVisibleProvider = () => Mouse.Visibility == MouseVisibility.Visible;
	}
}
