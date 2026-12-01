using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// ======================================================================================================================================
// What the translated stargate_base (Cap/Stargate/StargateBase*.cs) needs of the GMod / CAP environment, under the names of the Lua.
// ======================================================================================================================================

public static partial class GmodConst
{
	/// <summary>KEY_* (the input enum of GMod).</summary>
	public const int KEY_ENTER = 64, KEY_SPACE = 65, KEY_BACKSPACE = 66, KEY_TAB = 67, KEY_ESCAPE = 70, KEY_INSERT = 72, KEY_DELETE = 73, KEY_HOME = 74, KEY_END = 75,
		KEY_PAGEUP = 76, KEY_PAGEDOWN = 77, KEY_UP = 88, KEY_LEFT = 89, KEY_DOWN = 90, KEY_RIGHT = 91,
		KEY_LSHIFT = 79, KEY_LCONTROL = 83;
}

public static partial class StarGate
{
	/// <summary>StarGate.CAP_SGConvars (lua/stargate/server/convars.lua): name -> default.</summary>
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> CAP_SGConvars = new();

	/// <summary>
	/// The sgconvars loop of lua/stargate/server/convars.lua: CreateConVar(val[1], tostring(val[2]), flags) of every entry ("From stargate group
	/// system by AlexALX"). The flags (FCVAR_ARCHIVE, and FCVAR_NOTIFY / FCVAR_GAMEDLL for stargate_group_system) and the change callbacks
	/// (cvars.AddChangeCallback of stargate_gatespawner_enabled / _protect / stargate_group_system) are GAP: S&amp;box convars have no flags
	/// and no callback registry in this shim.
	/// </summary>
	public static void CreateSGConvars()
	{
		var sgconvars = new (string, double)[]
		{
			("stargate_candial_groups_dhd", 1),
			("stargate_candial_groups_menu", 1),
			("stargate_candial_groups_wire", 1),
			("stargate_sgu_find_range", 16000),
			("stargate_energy_dial", 1),
			("stargate_energy_dial_spawner", 0),
			("stargate_dhd_protect", 0),
			("stargate_dhd_protect_spawner", 0),
			("stargate_dhd_destroyed_energy", 1),
			("stargate_dhd_close_incoming", 1),
			("stargate_show_inbound_address", 2),
			("stargate_protect", 0),
			("stargate_protect_spawner", 1),
			("stargate_block_address", 2),
			("stargate_dhd_letters", 1),
			("stargate_energy_target", 1),
			("stargate_vgui_glyphs", 2),
			("stargate_dhd_menu", 1),
			("stargate_atlantis_override", 1),
			("stargate_dhd_ring", 1),
			("stargate_different_dial_menu", 0),
			("stargate_gatespawner_enabled", 1),
			("stargate_random_address", 1),
			("stargate_gatespawner_protect", 1),
			("stargate_physics_clipping", 1),
			("stargate_model_clipping", 1),
			("stargate_group_system", 1),
		};
		foreach ( var val in sgconvars )
		{
			Gmod.CreateConVar( val.Item1, val.Item2.ToString( System.Globalization.CultureInfo.InvariantCulture ) );
			CAP_SGConvars[val.Item1] = val.Item2;
		}
	}

	/// <summary>
	/// StarGate.KeysConst (lua/stargate/server/wire_rd.lua): <c>{[KEY_ENTER] = 10, [KEY_BACKSPACE] = 127}</c>. The "Initialize" hook that
	/// replaces them from Wire_Keyboard_Remap.American.normal (the Wiremod keyboard remap) is GAP: the values of the table stay the defaults.
	/// </summary>
	public static readonly Dictionary<int, int> KeysConst = new()
	{
		[GmodConst.KEY_ENTER] = 10,
		[GmodConst.KEY_BACKSPACE] = 127,
	};
}

public partial class Entity
{
	// StarGate.WireRD.GetResource / ConsumeResource / SupplyResource / GetUnitCapacity / GetNetworkCapacity (wire_rd.lua). GAP: Resource
	// Distribution is not part of S&box. The Lua of each starts with "if(self.HasRD) then ... end" and answers like this when there is none.
	// GetResource / ConsumeResource / SupplyResource: ShimShield.cs
	/// <summary>self:GetUnitCapacity(resource, default)</summary>
	public double GetUnitCapacity( string resource, double def = 0 ) => def;
	/// <summary>self:GetNetworkCapacity(resource, default)</summary>
	public double GetNetworkCapacity( string resource, double def = 0 ) => def;
}
