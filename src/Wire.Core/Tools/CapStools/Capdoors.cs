using System;
using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/capdoors.lua
/// Doors
/// Copyright (C) 2010  Madman07
/// </summary>
public sealed class CapdoorsTool : StargateBaseTool
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");

	public override string ToolName => "capdoors";
	// TOOL.Category="Tech";
	public override string CapCategory => "Tech";
	// TOOL.Name=SGLanguage.GetMessage("stool_door");
	public override string DisplayName => GetMessage( "stool_door" );
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["toggle"] = KEY_PAD_2.ToString(),
		["diff_text"] = "0",
		["model"] = "models/cryptalchemy_models/destiny/bridge_door/bridge_door.mdl",
		["doormodel"] = "",
		["short_frame"] = "0",
	};

	// TOOL.List = "DoorsModels";
	static readonly Dictionary<string, ToolModel> list_DoorsModels = new()
	{
		["models/madman07/doors/dest_door.mdl"] = new ToolModel(),
		["models/cryptalchemy_models/destiny/bridge_door/bridge_door.mdl"] = new ToolModel(),
		["models/madman07/doors/atl_door1.mdl"] = new ToolModel(),
		["models/madman07/doors/atl_door2.mdl"] = new ToolModel(),
		["models/madman07/doors/atl_door3.mdl"] = new ToolModel(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => list_DoorsModels;

	// TOOL.Entity.Class = "cap_doors_frame";
	protected override string EntityClass => "cap_doors_frame";
	// TOOL.Entity.Keys = {"model","toggle", "diff_text", "doormodel","short_frame"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "model", "toggle", "diff_text", "doormodel", "short_frame" };
	// TOOL.Entity.Limit = 10;
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_cap_doors_spawner" ),
		["desc"] = GetMessage( "stool_cap_doors_create" ),
		["0"] = GetMessage( "stool_cap_doors_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_cap_doors_undone" ),
		["Cleanup"] = GetMessage( "stool_cap_doors_cleanup" ),
		["Cleaned"] = GetMessage( "stool_cap_doors_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_cap_doors_limit" ),
	};

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;  -- server side only
		var p = GetOwner();
		var model = GetClientInfo( "model" ).ToLowerInvariant();
		var toggle = GetClientNumber( "toggle" );
		var diff_text = tobool( GetClientNumber( "diff_text" ) );
		var short_frame = tobool( GetClientNumber( "short_frame" ) );
		var doormodel = model;
		if ( model == "models/madman07/doors/dest_door.mdl" ) model = "models/madman07/doors/dest_frame.mdl";
		else if ( model == "models/cryptalchemy_models/destiny/bridge_door/bridge_door.mdl" ) model = "models/cryptalchemy_models/destiny/bridge_door/bridge_door_frame.mdl";
		else if ( model == "models/madman07/doors/atl_door3.mdl" )
		{
			if ( short_frame )
				model = "models/gmod4phun/atl_frame3.mdl"; // New door and frame
			else
				model = "models/gmod4phun/props/atlantis_door_frame_2.mdl"; // New door and frame
		}
		else model = "models/madman07/doors/atl_frame.mdl";

		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, model, toggle, diff_text, doormodel );
		if ( e is not { IsValid: true } ) return false;
		var c = Weld( e, t.Entity, tobool( GetClientNumber( "autoweld" ) ) );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );

		EntSet( e, "DoorModel", doormodel );
		if ( EntGet( e, "Door" ) is IGameEntity { IsValid: true } door ) door.SetAngles( e.GetAngles() ); // fix
		if ( model == "models/madman07/doors/atl_frame.mdl" )
		{
			if ( diff_text ) e.SetMaterial( "madman07/doors/atlwall_red" );
		}
		if ( model == "models/madman07/doors/dest_frame.mdl" ) EntCall( e, "SoundType", 1 );
		else if ( model == "models/cryptalchemy_models/destiny/bridge_door/bridge_door_frame.mdl" ) EntCall( e, "SoundType", 3 );
		else EntCall( e, "SoundType", 2 );

		return true;
	}

	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = ArgStr( args, 0 ); var toggle = Arg( args, 1 ); var diff_text = ArgTrue( args, 2 ); var doormodel = Arg( args, 3 ); // short_frame = Arg( args, 4 )
		e.SetModel( model ?? "" );
		if ( model == "models/madman07/doors/atl_frame.mdl" )
		{
			if ( diff_text ) e.SetMaterial( "madman07/doors/atlwall_red" );
		}
		EntSet( e, "DoorModel", doormodel );
		EntSet( e, "Owner", p ); // e.Owner = p;
	}

	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var toggle = ArgNum( args, 1 );
		if ( ArgTrue( args, 1 ) )
		{
			numpad.OnDown( Env, p, ArgNum( args, 1 ) ?? 0, "ToggleDoors", e );
		}
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "PropSelect", GetMessage( "stool_model" ), "capdoors_model" ); // Category="",Models=self.Models
		Panel.AddControl( "Numpad", GetMessage( "stool_toggle" ), "capdoors_toggle" ); // ButtonSize=22
		Panel.CheckBox( GetMessage( "stool_cap_doors_redt" ), "capdoors_diff_text" );
		Panel.CheckBox( GetMessage( "stool_cap_doors_short" ), "capdoors_short_frame" );
		Panel.CheckBox( GetMessage( "stool_autoweld" ), "capdoors_autoweld" );
	}

	// if SERVER then
	static CapdoorsTool()
	{
		numpad.Register( "ToggleDoors",
			( p, e ) =>
			{
				if ( e.IsValid )
				{
					EntCall( e, "Toggle" );
				}
				return null;
			} );
	}
	// end

	// TOOL:Register();
}
