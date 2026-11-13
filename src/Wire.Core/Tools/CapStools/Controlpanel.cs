using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/controlpanel.lua (Control Panel, Copyright (C) 2012 by AlexALX).
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class ControlpanelTool : StargateBaseTool
{
	public override string ToolName => "controlpanel";
	protected override string EntityClass => "control_panel";

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	readonly string name = SGLanguage.GetMessage( "stool_controlpanel" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = "models/madman07/ring_panel/goauld_panel.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// TOOL.List = "ControlPanelModels";
	static readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/madman07/ring_panel/goauld_panel.mdl"] = new( Angle: new Ang( 270, 0, 0 ), Position: new Vec3( 0, 0, -12 ) ),
		["models/zsdaniel/ori-ringpanel/panel.mdl"] = new( Angle: new Ang( 270, 0, 0 ), Position: new Vec3( 0, 0, -5 ) ),
		// wtf? gmod blocking ancient_panel.mdl! because it found "ent_"... That's stupid...
		// Madman if your are reading this, please recompile model with normal way
		// because right now ancient/panel.mdl links to /ancient_panel.mdl, so if remove ancient_panel.mdl, then ancient/panel.mdl also will not work
		// with hex editor i can't change model name, because then it not work...
		["models/madman07/ring_panel/ancient/panel.mdl"] = new( Angle: new Ang( 270, 0, 0 ), Position: new Vec3( 0, 0, -10 ) ),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 10;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_controlpanel_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_controlpanel_create" ),
		["0"] = SGLanguage.GetMessage( "stool_controlpanel_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_controlpanel_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_controlpanel_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_controlpanel_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_controlpanel_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && (t.Entity.IsPlayer() || t.Entity.IsNPC() || t.Entity.ClassName == EntityClass) ) return false;
		// if(CLIENT) then return true end;
		var p = GetOwner();
		var model = GetClientInfo( "model" );
		if ( !CheckLimit() ) return false;
		if ( model == "models/madman07/ring_panel/ancient/panel.mdl" ) { model = "models/madman07/ring_panel/ancient_panel.mdl"; }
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
		Panel.AddControl( "PropSelect", SGLanguage.GetMessage( "stool_model" ), "controlpanel_model" ); // {Label=..., ConVar="controlpanel_model", Category="", Models=self.Models}
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "controlpanel_autoweld" );
	}
}
