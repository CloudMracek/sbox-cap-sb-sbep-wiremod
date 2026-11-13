using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/cappanel.lua (Console, Copyright (C) 2011 Madman07).
/// if (StarGate.CheckModule("devices")) is the module gate of the tool loader.
/// </summary>
public sealed class CappanelTool : StargateBaseTool
{
	public override string ToolName => "cappanel";
	protected override string EntityClass => "cap_console";

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	readonly string name = SGLanguage.GetMessage( "stool_console" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = "models/MarkJaw/ancient_console/console.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// TOOL.List = "ConsoleModels"; list.Set(TOOL.List, model, {}) for each
	static readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/MarkJaw/atlantis_console/console.mdl"] = new(),
		["models/ZsDaniel/atlantis_console/console.mdl"] = new(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 50;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_cappanel_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_cappanel_create" ),
		["0"] = SGLanguage.GetMessage( "stool_cappanel_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_cappanel_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_cappanel_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_cappanel_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_cappanel_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;
		var p = GetOwner();
		var model = GetClientInfo( "model" );
		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, model );
		var c = Weld( e, t.Entity, util.tobool( GetClientNumber( "autoweld" ) ) );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = (string)args[0]!; // (p,e,model,toggle)
		e.SetModel( model );
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "PropSelect", SGLanguage.GetMessage( "stool_model" ), "cappanel_model" ); // {Label=..., ConVar="cappanel_model", Category="", Models=self.Models}
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "cappanel_autoweld" );
	}
}
