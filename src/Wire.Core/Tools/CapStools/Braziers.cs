using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/braziers.lua (Braziers, Copyright (C) 2010 Madman07).
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class BraziersTool : StargateBaseTool
{
	public override string ToolName => "braziers";
	protected override string EntityClass => "brazier";

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	readonly string name = SGLanguage.GetMessage( "stool_brazier" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = "models/Boba_Fett/props/brazier.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// TOOL.List = "BrazierModels"; list.Set(TOOL.List, model, {}) for each
	static readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/Boba_Fett/props/brazier.mdl"] = new(),
		["models/Boba_Fett/props/brazier2.mdl"] = new(),
		["models/Boba_Fett/props/goauld_brazier.mdl"] = new(),
		["models/Boba_Fett/props/jaffa_brazier.mdl"] = new(),
		["models/Boba_Fett/props/ori_brazier.mdl"] = new(),
		["models/Boba_Fett/props/ori_brazier2.mdl"] = new(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 50;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_braziers_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_braziers_create" ),
		["0"] = SGLanguage.GetMessage( "stool_braziers_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_braziers_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_braziers_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_braziers_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_braziers_limit" ),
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
		Panel.AddControl( "PropSelect", SGLanguage.GetMessage( "stool_model" ), "braziers_model" ); // {Label=..., ConVar="braziers_model", Category="", Models=self.Models}
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "braziers_autoweld" );
	}
}
