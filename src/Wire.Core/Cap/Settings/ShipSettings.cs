using System.Collections.Generic;
using Wire.Gmod;
using Wire.Tools;
using Wire.Cap.Vgui;

namespace Wire.Cap.Settings;

// ======================================================================================================================================
// lua/stargate/client/ship_settings.lua (CAP)
// ======================================================================================================================================
/*
	Stargate Lib for GarrysMod10
	Copyright (C) 2007-2009  aVoN

	This program is free software: you can redistribute it and/or modify
	it under the terms of the GNU General Public License as published by
	the Free Software Foundation, either version 3 of the License, or
	(at your option) any later version.

	This program is distributed in the hope that it will be useful,
	but WITHOUT ANY WARRANTY; without even the implied warranty of
	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
	GNU General Public License for more details.

	You should have received a copy of the GNU General Public License
	along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

/// <summary>lua/stargate/client/ship_settings.lua: the keybinder controls of the ships (StarGate.DaedalusSettings ... StarGate.TeltakSettings).</summary>
public static class ShipSettings
{
	//################# The keyboard layout, you see in the stargate/Keybinders #################

	//################# Adds the glider's keysettings @aVoN
	/*function StarGate.Hook.AddF302KeysettingsConfig()
		--if(not StarGate.Installed) then return end;
		spawnmenu.AddToolMenuOption("Cap","Keybinders","F302"," F302 Settings","","",StarGate.F302Settings);
	end
	hook.Add("AddToolMenuTabs","StarGate.Hook.AddF302KeysettingsConfig",StarGate.Hook.AddF302KeysettingsConfig);*/

	//################ The controls necessary for keybinding @aVoN
	public static void DaedalusSettings( ToolPanel Panel )
	{
		if ( StarGateCfg.Get<bool>( "cap_disabled_ent", "sg_vehicle_daedalus", false ) ) // StarGate.CFG:Get
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_ship" ) );
			return;
		}
		/*if(StarGate.HasInternet) then
		-- The HELP Button
		local VGUI = vgui.Create("SHelpButton",Panel);
		VGUI:SetHelp("config/jumper");
		VGUI:SetTopic("Help:  Jumper Config");
		Panel:AddPanel(VGUI);
		end */
		var LAYOUT = "Daedalus";
		// Use soo much tables at the bottom to keep the sorting-order in exact this order.
		var KEYS = new List<(string Name, List<string[]> Keys)>
		{
			(
				SGLanguage.GetMessage( "key_move_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_move_forward" ), "FWD" },
					new[] { SGLanguage.GetMessage( "key_turn_left" ), "LEFT" },
					new[] { SGLanguage.GetMessage( "key_turn_right" ), "RIGHT" },
					new[] { SGLanguage.GetMessage( "key_move_back" ), "BACK" },
					new[] { SGLanguage.GetMessage( "key_move_up" ), "UP" },
					new[] { SGLanguage.GetMessage( "key_move_down" ), "DOWN" },
					new[] { SGLanguage.GetMessage( "key_move_boost" ), "SPD" },
				}
			),
			(
				SGLanguage.GetMessage( "key_combat_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_act_target" ), "MODE" },
					new[] { SGLanguage.GetMessage( "key_combat_railgun" ), "FIRE" },
					new[] { SGLanguage.GetMessage( "key_combat_asgard" ), "FIRE2" },
				}
			),
			(
				SGLanguage.GetMessage( "key_act_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_act_exit" ), "EXIT" },
				}
			),
			(
				SGLanguage.GetMessage( "key_rocket_title" ),
				new List<string[]>()
			),
		};
		// yes i'm lazy :D @ AlexALX
		for ( var i = 1; i <= 8; i++ )
		{
			KEYS[3].Keys.Add( new[] { SGLanguage.GetMessage( "key_rocket" ) + " " + i, i.ToString() } ); // KEYS[4].Keys[i] = {...}
		}
		foreach ( var v in KEYS )
		{
			Panel.Help( "" );
			Panel.Help( v.Name );
			foreach ( var v_ in v.Keys ) // (the inner v shadows the group)
			{
				var KEY = (SKeyboardKey)vgui.Create( "SKeyboardKey" ); // vgui.Create("SKeyboardKey",Panel) (GAP: a ToolPanel is no vgui Panel, the parent is nil)
				KEY.SetData( LAYOUT, v_[0], v_[1] );
				Panel.AddPanel( KEY );
			}
		}
	}

	//################ The controls necessary for keybinding @aVoN
	public static void DartSettings( ToolPanel Panel )
	{
		if ( StarGateCfg.Get<bool>( "cap_disabled_ent", "sg_vehicle_dart", false ) ) // StarGate.CFG:Get
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_ship" ) );
			return;
		}
		/*if(StarGate.HasInternet) then
		-- The HELP Button
		local VGUI = vgui.Create("SHelpButton",Panel);
		VGUI:SetHelp("config/dart");
		VGUI:SetTopic("Help:  Destiny Dart Config");
		Panel:AddPanel(VGUI);
		end */
		var LAYOUT = "Dart";
		// Use soo much tables at the bottom to keep the sorting-order in exact this order.
		var KEYS = new List<(string Name, List<string[]> Keys)>
		{
			(
				SGLanguage.GetMessage( "key_move_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_move_forward" ), "FWD" },
					new[] { SGLanguage.GetMessage( "key_move_boost" ), "SPD" },
				}
			),
			(
				SGLanguage.GetMessage( "key_combat_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_combat_primary" ), "FIRE" },
				}
			),
			(
				SGLanguage.GetMessage( "key_act_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_act_destruct" ), "BOOM" },
					new[] { SGLanguage.GetMessage( "key_act_harv" ), "SUCK" },
					new[] { SGLanguage.GetMessage( "key_act_spit" ), "SPIT" },
					new[] { SGLanguage.GetMessage( "key_act_dhd" ), "DHD" },
					new[] { SGLanguage.GetMessage( "key_act_exit" ), "EXIT" },
				}
			),
			(
				SGLanguage.GetMessage( "key_view_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_view_zoomin" ), "Z+" },
					new[] { SGLanguage.GetMessage( "key_view_zoomout" ), "Z-" },
					new[] { SGLanguage.GetMessage( "key_view_up" ), "A+" },
					new[] { SGLanguage.GetMessage( "key_view_down" ), "A-" },
				}
			),
		};
		foreach ( var v in KEYS )
		{
			Panel.Help( "" );
			Panel.Help( v.Name );
			foreach ( var v_ in v.Keys ) // (the inner v shadows the group)
			{
				var KEY = (SKeyboardKey)vgui.Create( "SKeyboardKey" ); // vgui.Create("SKeyboardKey",Panel) (GAP: a ToolPanel is no vgui Panel, the parent is nil)
				KEY.SetData( LAYOUT, v_[0], v_[1] );
				Panel.AddPanel( KEY );
			}
		}
	}

	//################ The controls necessary for keybinding @aVoN
	public static void F302Settings( ToolPanel Panel )
	{
		if ( StarGateCfg.Get<bool>( "cap_disabled_ent", "sg_vehicle_f302", false ) ) // StarGate.CFG:Get
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_ship" ) );
			return;
		}
		/*if(StarGate.HasInternet) then
		-- The HELP Button
		local VGUI = vgui.Create("SHelpButton",Panel);
		VGUI:SetHelp("config/f302");
		VGUI:SetTopic("Help:  F302 Config");
		Panel:AddPanel(VGUI);
		end */
		var LAYOUT = "F302";
		// Use soo much tables at the bottom to keep the sorting-order in exact this order.
		var KEYS = new List<(string Name, List<string[]> Keys)>
		{
			(
				SGLanguage.GetMessage( "key_move_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_move_forward" ), "FWD" },
					new[] { SGLanguage.GetMessage( "key_roll_left" ), "RL" },
					new[] { SGLanguage.GetMessage( "key_roll_right" ), "RR" },
					new[] { SGLanguage.GetMessage( "key_roll_reset" ), "RROLL" },
					new[] { SGLanguage.GetMessage( "key_air_brake" ), "BRAKE" },
					new[] { SGLanguage.GetMessage( "key_move_boost" ), "BOOST" },
				}
			),
			(
				SGLanguage.GetMessage( "key_combat_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_combat_primary" ), "FIRE" },
					new[] { SGLanguage.GetMessage( "key_track_missiles" ), "TRACK" },
					new[] { SGLanguage.GetMessage( "key_combat_toggle" ), "CHGATK" },
				}
			),
			(
				SGLanguage.GetMessage( "key_act_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_act_destruct" ), "BOOM" },
					new[] { SGLanguage.GetMessage( "key_act_eject" ), "EJECT" },
					new[] { SGLanguage.GetMessage( "key_act_wheels" ), "WHEELS" },
					new[] { SGLanguage.GetMessage( "key_act_flares" ), "FLARES" },
					new[] { SGLanguage.GetMessage( "key_act_exit" ), "EXIT" },
					new[] { SGLanguage.GetMessage( "key_act_cockpit" ), "COCKPIT" },
				}
			),
			(
				SGLanguage.GetMessage( "key_view_title" ),
				new List<string[]>
				{
		//	{"Toggle thirdperson view","VIEW"},
					new[] { SGLanguage.GetMessage( "key_view_hud" ), "HIDE" },
					new[] { SGLanguage.GetMessage( "key_view_zoomin" ), "Z+" },
					new[] { SGLanguage.GetMessage( "key_view_zoomout" ), "Z-" },
					new[] { SGLanguage.GetMessage( "key_view_up" ), "A+" },
					new[] { SGLanguage.GetMessage( "key_view_down" ), "A-" },
					new[] { SGLanguage.GetMessage( "key_view_toggle" ), "FPV" },
				}
			),
		};
		foreach ( var v in KEYS )
		{
			Panel.Help( "" );
			Panel.Help( v.Name );
			foreach ( var v_ in v.Keys ) // (the inner v shadows the group)
			{
				var KEY = (SKeyboardKey)vgui.Create( "SKeyboardKey" ); // vgui.Create("SKeyboardKey",Panel) (GAP: a ToolPanel is no vgui Panel, the parent is nil)
				KEY.SetData( LAYOUT, v_[0], v_[1] );
				Panel.AddPanel( KEY );
			}
		}
	}

	//################ The controls necessary for keybinding @aVoN
	public static void GateGliderSettings( ToolPanel Panel )
	{
		if ( StarGateCfg.Get<bool>( "cap_disabled_ent", "sg_vehicle_gate_glider", false ) ) // StarGate.CFG:Get
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_ship" ) );
			return;
		}
		/*if(StarGate.HasInternet) then
		-- The HELP Button
		local VGUI = vgui.Create("SHelpButton",Panel);
		VGUI:SetHelp("config/gateglider");
		VGUI:SetTopic("Help:  GateGlider Config");
		Panel:AddPanel(VGUI);
		end */
		var LAYOUT = "GateGlider";
		// Use soo much tables at the bottom to keep the sorting-order in exact this order.
		var KEYS = new List<(string Name, List<string[]> Keys)>
		{
			(
				SGLanguage.GetMessage( "key_move_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_move_forward" ), "FWD" },
					new[] { SGLanguage.GetMessage( "key_move_left" ), "LEFT" },
					new[] { SGLanguage.GetMessage( "key_move_right" ), "RIGHT" },
					new[] { SGLanguage.GetMessage( "key_move_back" ), "BACK" },
					new[] { SGLanguage.GetMessage( "key_move_up" ), "UP" },
					new[] { SGLanguage.GetMessage( "key_move_down" ), "DOWN" },
					new[] { SGLanguage.GetMessage( "key_roll_left" ), "RL" },
					new[] { SGLanguage.GetMessage( "key_roll_right" ), "RR" },
					new[] { SGLanguage.GetMessage( "key_roll_reset" ), "RROLL" },
				}
			),
			(
				SGLanguage.GetMessage( "key_combat_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_combat_primary" ), "FIRE" },
		//{"Track Drones","TRACK"},
				}
			),
			(
				SGLanguage.GetMessage( "key_act_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_act_destruct" ), "BOOM" },
					new[] { SGLanguage.GetMessage( "key_act_dhd" ), "DHD" },
					new[] { SGLanguage.GetMessage( "key_act_exit" ), "EXIT" },
				}
			),
			(
				SGLanguage.GetMessage( "key_view_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_view_zoomin" ), "Z+" },
					new[] { SGLanguage.GetMessage( "key_view_zoomout" ), "Z-" },
					new[] { SGLanguage.GetMessage( "key_view_up" ), "A+" },
					new[] { SGLanguage.GetMessage( "key_view_down" ), "A-" },
				}
			),
		};
		foreach ( var v in KEYS )
		{
			Panel.Help( "" );
			Panel.Help( v.Name );
			foreach ( var v_ in v.Keys ) // (the inner v shadows the group)
			{
				var KEY = (SKeyboardKey)vgui.Create( "SKeyboardKey" ); // vgui.Create("SKeyboardKey",Panel) (GAP: a ToolPanel is no vgui Panel, the parent is nil)
				KEY.SetData( LAYOUT, v_[0], v_[1] );
				Panel.AddPanel( KEY );
			}
		}
	}

	//################ The controls necessary for keybinding @aVoN
	public static void DeathGliderSettings( ToolPanel Panel )
	{
		if ( StarGateCfg.Get<bool>( "cap_disabled_ent", "sg_vehicle_glider", false ) ) // StarGate.CFG:Get
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_ship" ) );
			return;
		}
		/*if(StarGate.HasInternet) then
		-- The HELP Button
		local VGUI = vgui.Create("SHelpButton",Panel);
		VGUI:SetHelp("config/deathglider");
		VGUI:SetTopic("Help:  DeathGlider Config");
		Panel:AddPanel(VGUI);
		end */
		var LAYOUT = "DeathGlider";
		// Use soo much tables at the bottom to keep the sorting-order in exact this order.
		var KEYS = new List<(string Name, List<string[]> Keys)>
		{
			(
				SGLanguage.GetMessage( "key_move_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_move_forward" ), "FWD" },
					new[] { SGLanguage.GetMessage( "key_roll_left" ), "RL" },
					new[] { SGLanguage.GetMessage( "key_roll_right" ), "RR" },
					new[] { SGLanguage.GetMessage( "key_roll_reset" ), "RROLL" },
				}
			),
			(
				SGLanguage.GetMessage( "key_combat_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_combat_primary" ), "FIRE" },
				}
			),
			(
				SGLanguage.GetMessage( "key_act_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_act_destruct" ), "BOOM" },
					new[] { SGLanguage.GetMessage( "key_act_exit" ), "EXIT" },
				}
			),
			(
				SGLanguage.GetMessage( "key_view_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_view_zoomin" ), "Z+" },
					new[] { SGLanguage.GetMessage( "key_view_zoomout" ), "Z-" },
					new[] { SGLanguage.GetMessage( "key_view_up" ), "A+" },
					new[] { SGLanguage.GetMessage( "key_view_down" ), "A-" },
				}
			),
		};
		foreach ( var v in KEYS )
		{
			Panel.Help( "" );
			Panel.Help( v.Name );
			foreach ( var v_ in v.Keys ) // (the inner v shadows the group)
			{
				var KEY = (SKeyboardKey)vgui.Create( "SKeyboardKey" ); // vgui.Create("SKeyboardKey",Panel) (GAP: a ToolPanel is no vgui Panel, the parent is nil)
				KEY.SetData( LAYOUT, v_[0], v_[1] );
				Panel.AddPanel( KEY );
			}
		}
	}

	//################ The controls necessary for keybinding @aVoN
	public static void JumperSettings( ToolPanel Panel )
	{
		if ( StarGateCfg.Get<bool>( "cap_disabled_ent", "puddle_jumper", false ) ) // StarGate.CFG:Get
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_ship" ) );
			return;
		}
		/*if(StarGate.HasInternet) then
		-- The HELP Button
		local VGUI = vgui.Create("SHelpButton",Panel);
		VGUI:SetHelp("config/jumper");
		VGUI:SetTopic("Help:  Jumper Config");
		Panel:AddPanel(VGUI);
		end */
		var LAYOUT = "PuddleJumper";
		// Use soo much tables at the bottom to keep the sorting-order in exact this order.
		var KEYS = new List<(string Name, List<string[]> Keys)>
		{
			(
				SGLanguage.GetMessage( "key_move_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_move_forward" ), "FWD" },
					new[] { SGLanguage.GetMessage( "key_move_left" ), "LEFT" },
					new[] { SGLanguage.GetMessage( "key_move_right" ), "RIGHT" },
					new[] { SGLanguage.GetMessage( "key_move_back" ), "BACK" },
					new[] { SGLanguage.GetMessage( "key_move_up" ), "UP" },
					new[] { SGLanguage.GetMessage( "key_move_down" ), "DOWN" },
					new[] { SGLanguage.GetMessage( "key_roll_left" ), "RL" },
					new[] { SGLanguage.GetMessage( "key_roll_right" ), "RR" },
					new[] { SGLanguage.GetMessage( "key_roll_reset" ), "RROLL" },
				}
			),
			(
				SGLanguage.GetMessage( "key_combat_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_combat_drones" ), "FIRE" },
					new[] { SGLanguage.GetMessage( "key_track_drones" ), "TRACK" },
				}
			),
			(
				SGLanguage.GetMessage( "key_act_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_act_destruct" ), "BOOM" },
					new[] { SGLanguage.GetMessage( "key_act_cloak" ), "CLOAK" },
					new[] { SGLanguage.GetMessage( "key_act_dhd" ), "DHD" },
					new[] { SGLanguage.GetMessage( "key_act_pods" ), "SPD" },
					new[] { SGLanguage.GetMessage( "key_act_weapon" ), "WEPPODS" },
					new[] { SGLanguage.GetMessage( "key_act_door" ), "DOOR" },
					new[] { SGLanguage.GetMessage( "key_act_light" ), "LIGHT" },
					new[] { SGLanguage.GetMessage( "key_act_shield" ), "SHIELD" },
					new[] { SGLanguage.GetMessage( "key_act_standby" ), "HOVER" },
					new[] { SGLanguage.GetMessage( "key_act_auto" ), "AUTOPILOT" },
					new[] { SGLanguage.GetMessage( "key_act_exit" ), "EXIT" },
				}
			),
			(
				SGLanguage.GetMessage( "key_view_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_view_hud" ), "HIDEHUD" },
					new[] { SGLanguage.GetMessage( "key_view_lsd" ), "HIDELSD" },
					new[] { SGLanguage.GetMessage( "key_view_zoomin" ), "Z+" },
					new[] { SGLanguage.GetMessage( "key_view_zoomout" ), "Z-" },
					new[] { SGLanguage.GetMessage( "key_view_up" ), "A+" },
					new[] { SGLanguage.GetMessage( "key_view_down" ), "A-" },
					new[] { SGLanguage.GetMessage( "key_view_toggle" ), "VIEW" },
				}
			),
		};
		foreach ( var v in KEYS )
		{
			Panel.Help( "" );
			Panel.Help( v.Name );
			foreach ( var v_ in v.Keys ) // (the inner v shadows the group)
			{
				var KEY = (SKeyboardKey)vgui.Create( "SKeyboardKey" ); // vgui.Create("SKeyboardKey",Panel) (GAP: a ToolPanel is no vgui Panel, the parent is nil)
				KEY.SetData( LAYOUT, v_[0], v_[1] );
				Panel.AddPanel( KEY );
			}
		}
	}

	//################ The controls necessary for keybinding @aVoN
	public static void MALPSettings( ToolPanel Panel )
	{
		if ( StarGateCfg.Get<bool>( "cap_disabled_ent", "malp", false ) ) // StarGate.CFG:Get
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_ent" ) );
			return;
		}
		/*if(StarGate.HasInternet) then
		-- The HELP Button
		local VGUI = vgui.Create("SHelpButton",Panel);
		VGUI:SetHelp("config/malp");
		VGUI:SetTopic("Help:  MALP Config");
		Panel:AddPanel(VGUI);
		end */
		var LAYOUT = "MALP";
		// Use soo much tables at the bottom to keep the sorting-order in exact this order.
		var KEYS = new List<(string Name, List<string[]> Keys)>
		{
			(
				SGLanguage.GetMessage( "key_move_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_move_forward" ), "FWD" },
					new[] { SGLanguage.GetMessage( "key_turn_left" ), "LEFT" },
					new[] { SGLanguage.GetMessage( "key_turn_right" ), "RIGHT" },
					new[] { SGLanguage.GetMessage( "key_move_back" ), "BACK" },
				}
			),
			(
				SGLanguage.GetMessage( "key_view_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_cam_view" ), "VIEW" },
					new[] { SGLanguage.GetMessage( "key_cam_left" ), "CAMLEFT" },
					new[] { SGLanguage.GetMessage( "key_cam_right" ), "CAMRIGHT" },
					new[] { SGLanguage.GetMessage( "key_cam_up" ), "CAMUP" },
					new[] { SGLanguage.GetMessage( "key_cam_down" ), "CAMDOWN" },
					new[] { SGLanguage.GetMessage( "key_cam_reset" ), "RESETCAM" },
				}
			),
		};
		foreach ( var v in KEYS )
		{
			Panel.Help( "" );
			Panel.Help( v.Name );
			foreach ( var v_ in v.Keys ) // (the inner v shadows the group)
			{
				var KEY = (SKeyboardKey)vgui.Create( "SKeyboardKey" ); // vgui.Create("SKeyboardKey",Panel) (GAP: a ToolPanel is no vgui Panel, the parent is nil)
				KEY.SetData( LAYOUT, v_[0], v_[1] );
				Panel.AddPanel( KEY );
			}
		}
	}

	//################ The controls necessary for keybinding @aVoN
	public static void ShuttleSettings( ToolPanel Panel )
	{
		if ( StarGateCfg.Get<bool>( "cap_disabled_ent", "sg_vehicle_shuttle", false ) ) // StarGate.CFG:Get
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_ship" ) );
			return;
		}
		/*if(StarGate.HasInternet) then
		-- The HELP Button
		local VGUI = vgui.Create("SHelpButton",Panel);
		VGUI:SetHelp("config/shuttle");
		VGUI:SetTopic("Help:  Destiny Shuttle Config");
		Panel:AddPanel(VGUI);
		end */
		var LAYOUT = "Shuttle";
		// Use soo much tables at the bottom to keep the sorting-order in exact this order.
		var KEYS = new List<(string Name, List<string[]> Keys)>
		{
			(
				SGLanguage.GetMessage( "key_move_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_move_forward" ), "FWD" },
					new[] { SGLanguage.GetMessage( "key_move_left" ), "LEFT" },
					new[] { SGLanguage.GetMessage( "key_move_right" ), "RIGHT" },
					new[] { SGLanguage.GetMessage( "key_move_up" ), "UP" },
					new[] { SGLanguage.GetMessage( "key_move_down" ), "DOWN" },
				}
			),
			(
				SGLanguage.GetMessage( "key_combat_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_combat_primary" ), "FIRE" },
				}
			),
			(
				SGLanguage.GetMessage( "key_act_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_act_destruct" ), "BOOM" },
					new[] { SGLanguage.GetMessage( "key_act_shield" ), "SHIELD" },
					new[] { SGLanguage.GetMessage( "key_act_exit" ), "EXIT" },
				}
			),
			(
				SGLanguage.GetMessage( "key_view_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_view_zoomin" ), "Z+" },
					new[] { SGLanguage.GetMessage( "key_view_zoomout" ), "Z-" },
					new[] { SGLanguage.GetMessage( "key_view_up" ), "A+" },
					new[] { SGLanguage.GetMessage( "key_view_down" ), "A-" },
				}
			),
		};
		foreach ( var v in KEYS )
		{
			Panel.Help( "" );
			Panel.Help( v.Name );
			foreach ( var v_ in v.Keys ) // (the inner v shadows the group)
			{
				var KEY = (SKeyboardKey)vgui.Create( "SKeyboardKey" ); // vgui.Create("SKeyboardKey",Panel) (GAP: a ToolPanel is no vgui Panel, the parent is nil)
				KEY.SetData( LAYOUT, v_[0], v_[1] );
				Panel.AddPanel( KEY );
			}
		}
	}

	//################ The controls necessary for keybinding @aVoN
	public static void TeltakSettings( ToolPanel Panel )
	{
		if ( StarGateCfg.Get<bool>( "cap_disabled_ent", "sg_vehicle_teltac", false ) ) // StarGate.CFG:Get
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_ship" ) );
			return;
		}
		/*if(StarGate.HasInternet) then
		-- The HELP Button
		local VGUI = vgui.Create("SHelpButton",Panel);
		VGUI:SetHelp("config/Teltak");
		VGUI:SetTopic("Help:  Teltak Config");
		Panel:AddPanel(VGUI);
		end */
		var LAYOUT = "Teltak";
		// Use soo much tables at the bottom to keep the sorting-order in exact this order.
		var KEYS = new List<(string Name, List<string[]> Keys)>
		{
			(
				SGLanguage.GetMessage( "key_move_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_move_forward" ), "FWD" },
					new[] { SGLanguage.GetMessage( "key_move_left" ), "LEFT" },
					new[] { SGLanguage.GetMessage( "key_move_right" ), "RIGHT" },
					new[] { SGLanguage.GetMessage( "key_move_back" ), "BACK" },
					new[] { SGLanguage.GetMessage( "key_move_up" ), "UP" },
					new[] { SGLanguage.GetMessage( "key_move_down" ), "DOWN" },
					new[] { SGLanguage.GetMessage( "key_move_boost" ), "SPD" },
				}
			),
			(
				SGLanguage.GetMessage( "key_act_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_act_destruct" ), "BOOM" },
					new[] { "Ring Beam Weapon", "FIRE" },
					new[] { SGLanguage.GetMessage( "key_act_cloak" ), "CLOAK" },
					new[] { SGLanguage.GetMessage( "key_act_door" ), "DOOR" },
					new[] { SGLanguage.GetMessage( "key_act_land" ), "LAND" },
					new[] { SGLanguage.GetMessage( "key_act_hyper" ), "HYPERSPACE" },
					new[] { SGLanguage.GetMessage( "key_act_exit" ), "EXIT" },
				}
			),
			(
				SGLanguage.GetMessage( "key_view_title" ),
				new List<string[]>
				{
					new[] { SGLanguage.GetMessage( "key_view_zoomin" ), "Z+" },
					new[] { SGLanguage.GetMessage( "key_view_zoomout" ), "Z-" },
					new[] { SGLanguage.GetMessage( "key_view_up" ), "A+" },
					new[] { SGLanguage.GetMessage( "key_view_down" ), "A-" },
					new[] { SGLanguage.GetMessage( "key_view_toggle" ), "FPV" },
				}
			),
		};
		foreach ( var v in KEYS )
		{
			Panel.Help( "" );
			Panel.Help( v.Name );
			foreach ( var v_ in v.Keys ) // (the inner v shadows the group)
			{
				var KEY = (SKeyboardKey)vgui.Create( "SKeyboardKey" ); // vgui.Create("SKeyboardKey",Panel) (GAP: a ToolPanel is no vgui Panel, the parent is nil)
				KEY.SetData( LAYOUT, v_[0], v_[1] );
				Panel.AddPanel( KEY );
			}
		}
	}
}
