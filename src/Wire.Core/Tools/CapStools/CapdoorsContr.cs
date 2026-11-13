using System;
using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/capdoors_contr.lua
/// Door Controller
/// Copyright (C) 2011  Madman07
/// </summary>
public sealed class CapdoorsContrTool : StargateBaseTool
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");

	public override string ToolName => "capdoors_contr";
	// TOOL.Category="Tech";
	public override string CapCategory => "Tech";
	// TOOL.Name=SGLanguage.GetMessage("stool_door_c");
	public override string DisplayName => GetMessage( "stool_door_c" );
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = "models/iziraider/destinybutton/destinybutton.mdl",
	};

	// TOOL.List = "ControllerModels";
	static readonly Dictionary<string, ToolModel> list_ControllerModels = new()
	{
		["models/iziraider/destinybutton/destinybutton.mdl"] = new ToolModel(),
		["models/boba_fett/props/buttons/atlantis_button.mdl"] = new ToolModel(),
		["models/madman07/ring_panel/goauld_panel.mdl"] = new ToolModel( new Ang( 270, 0, 0 ), new Vec3( 0, 0, -12 ) ),
		["models/zsdaniel/ori-ringpanel/panel.mdl"] = new ToolModel( new Ang( 270, 0, 0 ), new Vec3( 0, 0, -5 ) ),
		["models/madman07/ring_panel/ancient/panel.mdl"] = new ToolModel( new Ang( 270, 0, 0 ), new Vec3( 0, 0, -10 ) ),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => list_ControllerModels;

	// TOOL.Entity.Class = "cap_doors_contr";
	protected override string EntityClass => "cap_doors_contr";
	// TOOL.Entity.Keys = {"model"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "model" };
	// TOOL.Entity.Limit = 10;
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_cap_door_contr_spawner" ),
		["desc"] = GetMessage( "stool_cap_door_contr_create" ),
		["0"] = GetMessage( "stool_cap_door_contr_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_cap_door_contr_undone" ),
		["Cleanup"] = GetMessage( "stool_cap_door_contr_cleanup" ),
		["Cleaned"] = GetMessage( "stool_cap_door_contr_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_cap_door_contr_limit" ),
	};

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;  -- server side only
		var p = GetOwner();
		var model = GetClientInfo( "model" );

		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, model );
		var c = Weld( e, t.Entity, tobool( GetClientNumber( "autoweld" ) ) );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = ArgStr( args, 0 );
		e.SetModel( model ?? "" );
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "PropSelect", GetMessage( "stool_model" ), "capdoors_contr_model" ); // Category="",Models=self.Models
		Panel.CheckBox( GetMessage( "stool_autoweld" ), "capdoors_contr_autoweld" );
	}

	// TOOL:Register();
}
