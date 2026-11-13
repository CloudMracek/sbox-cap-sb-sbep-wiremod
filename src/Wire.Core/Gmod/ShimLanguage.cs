using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>
/// SGLanguage.GetMessage(key, ...) of lua/stargate/shared/language.lua: the English strings of lua/data/language/en/stargate_cap.lua the
/// translated files read. GAP: the other languages and the keys no ported file asks for yet are not loaded; an unknown key answers the key
/// (what the Lua does when a string is missing).
/// </summary>
public static class SGLanguage
{
	static readonly Dictionary<string, string> en = new()
	{
		["atl_tp_01"] = "Atlantis Transporter Settings",
		["atl_tp_02"] = "Destination transporter name:",
		["atl_tp_03"] = "Save",
		["atl_tp_04"] = "Teleport",
		["atl_tp_05"] = "Destination",
		["atl_tp_06"] = "Private",
		["atl_tp_07"] = "Private transporters do not show in the dial menu, but they can still be called!",
		["atl_tp_08"] = "Sets whether to use a Local Group or not",
		["atl_tp_error"] = "This name already in use!",
		["atl_tp_local"] = "Local",
		["atl_tp_group"] = "Group",
		["atl_tp_name"] = "Name",
		["stargate_vgui_refresh"] = "Refresh List",
		["asgardtp_title"] = "Asgard transporter",
		["asgardtp_target"] = "Target",
		["asgardtp_target_desc"] = "Choose target what you want to teleport",
		["asgardtp_dest"] = "Destination",
		["asgardtp_dest_desc"] = "Choose where you want to teleport target",
		["asgardtp_ents"] = "Teleport with ents and props",
		["asgardtp_ents_desc"] = "Teleport with entities and props near target",
		["asgardtp_action"] = "Action:",
		["asgardtp_noact"] = "No action choosed!",
		["asgardtp_none"] = "No action.",
		["asgardtp_act"] = "Teleport %s\nto %s",
		["asgardtp_act2"] = "Teleport player/npc\nnear %s\nto %s",
		["asgardtp_acte"] = "with ents and props",
		["asgardtp_send"] = "Send",
		["asgardtp_retrieve"] = "Retrieve",
		["asgardtp_refresh"] = "Refresh list",
		["asgardtp_type1"] = "Players",
		["asgardtp_type2"] = "NPCs",
		["asgardtp_type3"] = "Wire GPS",
		["asgardtp_busy"] = "Asgard transporter is busy!",
		["asgardtp_energy"] = "Not enough energy!",
		["asgardtp_wrong"] = "Wrong coordinates! (maybe not in world?)",
		["asgardtp_error"] = "Invalid target or destination! (refresh list?)",
		["asgardtp_jamming"] = "Can't teleport by this coordinates - jamming device online.",
		["asgardtp_succ"] = "Successful teleportation.",
		// weapon_staff, ori_staff_weapon, weapon_zat, weapon_gdo, iris_computer, energy_pulse
		["weapon_staff"] = "Staff Weapon",
		["weapon_cat"] = "Player Weapons",
		["liquid_naquadah"] = "Liquid Naquadah",
		["weapon_ori_staff"] = "Ori Staff Weapon",
		["weapon_zat"] = "Zat'nik'tel",
		["naquadah"] = "Naquadah",
		["weapon_misc_gdo"] = "Stargate GDO",
		["weapon_misc_cat"] = "Misc Weapons",
		["entity_main_cat"] = "Misc devices",
		["entity_iris_comp"] = "Stargate Iris Computer",
		["iriscomp_title"] = "Iris Computer Menu",
		["iriscomp_code"] = "Iris Code",
		["iriscomp_desc"] = "Description",
		["iriscomp_time"] = "Close Time",
		["iriscomp_time_desc"] = "The time in seconds the iris will stay open after a correct code is sent. Set to 0 to stay open forever.",
		["iriscomp_ok"] = "Save",
		["iriscomp_close"] = "Auto-close?",
		["iriscomp_close_desc"] = "If checked, the iris will close as soon as an incoming connection is established.",
		["iriscomp_open"] = "Don't Auto-open?",
		["iriscomp_open_desc"] = "If checked, the iris will not open until the wire input tells it to.",
		["iriscomp_cancel"] = "Cancel",
		["iriscomp_toggle"] = "Toggle Iris",
		["energy_pulse_kill"] = "Energy Pulse",
	};

	/// <summary>SGLanguage.GetMessage(key, ...): the %s of the string are filled in order.</summary>
	public static string GetMessage( string key, params string[] args )
	{
		if ( !en.TryGetValue( key, out var s ) ) return key;
		foreach ( var a in args )
		{
			var i = s.IndexOf( "%s", System.StringComparison.Ordinal );
			if ( i < 0 ) break;
			s = s.Remove( i, 2 ).Insert( i, a );
		}
		return s;
	}
}
