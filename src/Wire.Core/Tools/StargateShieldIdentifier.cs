using Wire.Gmod;
using System;
using System.Collections.Generic;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/stargate_shield_identifier.lua: the shield identifier stool.</summary>
public sealed class StargateShieldIdentifierTool : StargateBaseTool
{
	//################# Header
	public override string ToolName => "stargate_shield_identifier";
	public override string DisplayName => SGLanguage.GetMessage( "shieldid_title" ); // TOOL.Name

	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["autoweld"] = "1",
		// The default model for the GhostPreview
		["model"] = "models/props_lab/reciever01b.mdl",
	};

	/// <summary>
	/// TOOL.List = "StargateShieldIdentModels": holds models for a selection in the tooltab and allows individual Angle and Position
	/// offsets {Angle=Angle(1,2,3),Position=Vector(1,2,3)} for the GhostPreview.
	/// </summary>
	public override IReadOnlyDictionary<string, ToolModel> Models
	{
		get
		{
			var l = new Dictionary<string, ToolModel>();
			l["models/props_lab/reciever01b.mdl"] = new();
			l["models/micropro/shield_gen.mdl"] = new(); // Thanks micropro for this model!
			l["models/props_combine/weaponstripper.mdl"] = new( new Ang( -90, 0, 0 ), new Vec3( 15, 0, -60 ) );
			l["models/props_docks/dock01_cleat01a.mdl"] = new();
			l["models/props_junk/plasticbucket001a.mdl"] = new();
			l["models/props_junk/propanecanister001a.mdl"] = new();
			l["models/props_trainstation/trashcan_indoor001a.mdl"] = new();
			l["models/props_c17/clock01.mdl"] = new();
			if ( Env is IToolEnvStargate sg ? sg.FileExists( "models/props_c17/pottery08a.mdl" ) : true ) // file.Exists("models/props_c17/pottery08a.mdl","GAME")
				l["models/props_c17/pottery08a.mdl"] = new();
			l["models/props_combine/breenclock.mdl"] = new();
			l["models/props_combine/breenglobe.mdl"] = new();
			l["models/props_junk/metal_paintcan001a.mdl"] = new();
			l["models/props_junk/popcan01a.mdl"] = new();
			return l;
		}
	}

	// Information about the SENT to spawn
	protected override string EntityClass => "shield_identifier"; // TOOL.Entity.Class
	public override IReadOnlyList<string> EntityKeys => new[] { "model" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 5; // TOOL.Entity.Limit: a person generally can spawn 1 shield

	// Add the topic texts, you see in the upper left corner
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_stargate_shield_ident_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_stargate_shield_ident_create" ),
		["0"] = SGLanguage.GetMessage( "stool_stargate_shield_ident_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_stargate_shield_ident_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_stargate_shield_ident_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_stargate_shield_ident_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_stargate_shield_ident_limit" ),
	};
	//################# Code

	//################# LeftClick Toolaction @aVoN
	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end: the client prediction is the host's
		var p = Owner;
		var model = Info( "model" );
		//######## Spawn SENT
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			return false;
		}
		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, model );
		//######## Weld things?
		var c = Weld( e, t.Entity, tobool( Num( "autoweld" ) ) );
		//######## Cleanup and undo register
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	//################# The PreEntitySpawn function is called before a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = (string)args[0]!; // (p,e,model)
		e.SetModel( model );
	}

	//################# Controlpanel @aVoN
	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "Label", new() { ["Text"] = SGLanguage.GetMessage( "stool_stargate_shield_ident_text" ) } );
		Panel.AddControl( "PropSelect", new() { ["Label"] = SGLanguage.GetMessage( "stool_model" ), ["ConVar"] = "stargate_shield_identifier_model", ["Category"] = "", ["Models"] = Models } );
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "stargate_shield_autoweld" );
	}
}
