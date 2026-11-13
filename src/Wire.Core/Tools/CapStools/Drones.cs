using System;
using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/drones.lua
/// Stargate Staff Weapon Tool for GarrysMod10
/// Copyright (C) 2007  aVoN
/// </summary>
public sealed class DronesTool : StargateBaseTool
{
	//################# Header
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");

	public override string ToolName => "drones";
	// TOOL.Category="Weapons";
	public override string CapCategory => "Weapons";
	// TOOL.Name=SGLanguage.GetMessage("stool_drones");
	public override string DisplayName => GetMessage( "stool_drones" );

	// The keys for the numpad. 1 is shoot, 2 is explode all current shots
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["explode"] = KEY_PAD_MINUS.ToString(),
		["shoot"] = KEY_PAD_0.ToString(),
		["track"] = KEY_PAD_1.ToString(),
		["eye_track"] = KEY_PAD_2.ToString(),
		["autolink"] = "1",
		["autoweld"] = "1",
		// The default model for the GhostPreview
		["model"] = "models/props_trainstation/trashcan_indoor001b.mdl",
	};

	// Holds modles for a selection in the tooltab and allows individual Angle and Position offsets {Angle=Angle(1,2,3),Position=Vector(1,2,3} for the GhostPreview
	// TOOL.List = "DroneLauncherModels"; -- The listname of garrys "List" Module we use for models
	static readonly Dictionary<string, ToolModel> list_DroneLauncherModels = BuildModels();
	static Dictionary<string, ToolModel> BuildModels()
	{
		var list = new Dictionary<string, ToolModel>();
		list["models/props_borealis/bluebarrel001.mdl"] = new ToolModel();
		list["models/props_c17/furnitureboiler001a.mdl"] = new ToolModel();
		list["models/props_c17/canister_propane01a.mdl"] = new ToolModel();
		list["models/props_c17/canister01a.mdl"] = new ToolModel();
		list["models/props_c17/canister02a.mdl"] = new ToolModel();
		list["models/combine_helicopter/helicopter_bomb01.mdl"] = new ToolModel();
		list["models/props_junk/propane_tank001a.mdl"] = new ToolModel();
		list["models/props_junk/propanecanister001a.mdl"] = new ToolModel();
		list["models/props_trainstation/trashcan_indoor001b.mdl"] = new ToolModel();
		list["models/props_wasteland/buoy01.mdl"] = new ToolModel();
		if ( FileExists( "models/props_c17/pottery05a.mdl" ) )
		{
			list["models/props_c17/pottery05a.mdl"] = new ToolModel();
		}
		list["models/props_junk/popcan01a.mdl"] = new ToolModel();
		return list;
	}
	public override IReadOnlyDictionary<string, ToolModel> Models => list_DroneLauncherModels;

	// Information about the SENT to spawn
	// TOOL.Entity.Class = "drone_launcher";
	protected override string EntityClass => "drone_launcher";
	// TOOL.Entity.Keys = {"shoot","explode","track","model","eye_track"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "shoot", "explode", "track", "model", "eye_track" };
	// TOOL.Entity.Limit = 2;
	public override int MaxDefault => 2;

	// Add the topic texts, you see in the upper left corner
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_drones_spawner" ),
		["desc"] = GetMessage( "stool_drones_create" ),
		["0"] = GetMessage( "stool_drones_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_drones_undone" ),
		["Cleanup"] = GetMessage( "stool_drones_cleanup" ),
		["Cleaned"] = GetMessage( "stool_drones_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_drones_limit" ),
	};
	//################# Code

	//################# LeftClick Toolaction @aVoN
	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		if ( t.Entity != null && t.Entity.ClassName == EntityClass ) return false;
		// if(CLIENT) then return true end;  -- server side only
		if ( !CheckLimit() ) return false;
		var p = GetOwner();
		var shoot = GetClientNumber( "shoot" );
		var explode = GetClientNumber( "explode" );
		var track = GetClientNumber( "track" );
		var model = GetClientInfo( "model" );
		var eye_track = GetClientNumber( "eye_track" );
		//######## Spawn SENT
		var e = SpawnSENT( p, t, shoot, explode, track, model, eye_track );
		if ( tobool( GetClientNumber( "autolink" ) ) )
		{
			AutoLink( e, t.Entity ); // Link to that energy system, if valid
		}
		//######## Weld things?
		var c = Weld( e, t.Entity, tobool( GetClientNumber( "autoweld" ) ) );
		//######## Cleanup and undo register
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	//################# The PreEntitySpawn function is called before a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = ArgStr( args, 3 );
		e.SetModel( model ?? "" );
	}

	//################# The PostEntitySpawn function is called after a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var shoot = ArgNum( args, 0 ) ?? 0; var explode = ArgNum( args, 1 ) ?? 0; var track = ArgNum( args, 2 ) ?? 0; var eye_track = ArgNum( args, 4 ) ?? 0;
		if ( ArgTrue( args, 0 ) )
		{
			numpad.OnDown( Env, p, shoot, "DroneOn", e );
			numpad.OnUp( Env, p, shoot, "DroneOff", e );
		}
		if ( ArgTrue( args, 1 ) )
		{
			numpad.OnDown( Env, p, explode, "DroneExplode", e );
		}
		// Track (Wire or Players)
		if ( ArgTrue( args, 2 ) )
		{
			numpad.OnDown( Env, p, track, "DroneTrackOn", e );
			numpad.OnUp( Env, p, track, "DroneTrackOff", e );
		}
		// Track by EyeTrace
		if ( ArgTrue( args, 4 ) )
		{
			numpad.OnDown( Env, p, eye_track, "DroneEyeOn", e );
			numpad.OnUp( Env, p, eye_track, "DroneEyeOff", e );
		}
	}

	//################# Controlpanel @aVoN
	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "Numpad", GetMessage( "stool_drones_shoot" ), "drones_shoot" ); // ButtonSize=22
		Panel.AddControl( "Numpad.Label2", GetMessage( "stool_drones_kill" ), "drones_explode" ); // Label2, Command2 of the same Numpad control
		var auto_track = CFGGet( "drone", "auto_track", true ); // StarGate.CFG:Get("drone","auto_track") -- data/stargate/config.lua: auto_track = true
		var eye_track = CFGGet( "drone", "eye_track", true ); // StarGate.CFG:Get("drone","eye_track") -- data/stargate/config.lua: eye_track = true
		if ( (HasWire || auto_track) && eye_track )
		{
			// Allow both tracking
			Panel.AddControl( "Numpad", GetMessage( "stool_drones_track" ), "drones_track" ); // ButtonSize=22
			Panel.AddControl( "Numpad.Label2", GetMessage( "stool_drones_eye_track" ), "drones_eye_track" ); // Label2, Command2
		}
		else if ( auto_track )
		{
			// Only autotrack
			Panel.AddControl( "Numpad", GetMessage( "stool_drones_track" ), "drones_track" ); // ButtonSize=22
		}
		else if ( eye_track )
		{
			// Only eye track
			Panel.AddControl( "Numpad", GetMessage( "stool_drones_eye_track" ), "drones_eye_track" ); // ButtonSize=22
		}
		Panel.AddControl( "PropSelect", GetMessage( "stool_model" ), "drones_model" ); // Category="",Models=self.Models
		Panel.CheckBox( GetMessage( "stool_autoweld" ), "drones_autoweld" );
		if ( HasResourceDistribution )
		{
			Panel.CheckBox( GetMessage( "stool_autolink" ), "drones_autolink" );
			Panel.AddControl( "SetToolTip", GetMessage( "stool_autolink_desc" ), "drones_autolink" ); // :SetToolTip(...) of that CheckBox
		}
	}

	//################# Numpad shoot bindings - Only for the server
	// if SERVER then
	static DronesTool()
	{
		numpad.Register( "DroneOn",
			( p, e ) =>
			{
				if ( !e.IsValid ) return null;
				EntCall( e, "TriggerInput", "Launch", 1.0 );
				return null;
			} );
		numpad.Register( "DroneOff",
			( p, e ) =>
			{
				if ( !e.IsValid ) return null;
				EntCall( e, "TriggerInput", "Launch", 0.0 );
				return null;
			} );
		numpad.Register( "DroneExplode",
			( p, e ) =>
			{
				if ( !e.IsValid ) return false;
				EntCall( e, "KillDrones" );
				return null;
			} );
		numpad.Register( "DroneTrackOn",
			( p, e ) =>
			{
				if ( !(CFGGet( "drone", "auto_track", true ) || HasWire) ) return null;
				if ( !e.IsValid ) return null;
				EntSet( e, "HasTrackedBefore", EntGet( e, "Track" ) );
				EntSet( e, "Track", true );
				EntCall( e, "ShowOutput" );
				return null;
			} );
		numpad.Register( "DroneTrackOff",
			( p, e ) =>
			{
				if ( !(CFGGet( "drone", "auto_track", true ) || HasWire) ) return null;
				if ( !e.IsValid ) return null;
				if ( !EntTrue( e, "HasTrackedBefore" ) )
				{
					EntSet( e, "Track", false );
					EntCall( e, "ShowOutput" );
				}
				return null;
			} );
		numpad.Register( "DroneEyeOn",
			( p, e ) =>
			{
				if ( !CFGGet( "drone", "eye_track", true ) ) return null;
				if ( !e.IsValid ) return null;
				EntSet( e, "HasTrackedBefore", EntGet( e, "Track" ) );
				EntSet( e, "EyeTrack", true );
				EntSet( e, "Track", true );
				EntCall( e, "ShowOutput" );
				return null;
			} );
		numpad.Register( "DroneEyeOff",
			( p, e ) =>
			{
				if ( !CFGGet( "drone", "eye_track", true ) ) return null;
				if ( !e.IsValid ) return null;
				EntSet( e, "EyeTrack", false );
				if ( !EntTrue( e, "HasTrackedBefore" ) )
				{
					EntSet( e, "Track", false );
					EntCall( e, "ShowOutput" );
				}
				return null;
			} );
	}
	// end

	//################# Register Stargate hooks. Needs to be called after all functions are loaded!
	// TOOL:Register();
}
