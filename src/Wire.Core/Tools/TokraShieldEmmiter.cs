using Wire.Gmod;
using System;
using System.Collections.Generic;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/tokra_shield_emmiter.lua (Tokra Shield Emmiter, Madman07): the stool of the Tokra shield emitter.</summary>
public sealed class TokraShieldEmmiterTool : StargateBaseTool
{
	public override string ToolName => "tokra_shield_emmiter";
	public override string DisplayName => SGLanguage.GetMessage( "stool_tshield" ); // TOOL.Name
	// TOOL.Category="Tech" (CapCategory)
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = "models/Madman07/tokra_shield/generator.mdl",
	};

	protected override string EntityClass => "tokra_emmiter"; // TOOL.Entity.Class
	public override IReadOnlyList<string> EntityKeys => new[] { "model" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 2; // TOOL.Entity.Limit
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_tokra_shield_emmiter_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_tokra_shield_emmiter_create" ),
		["0"] = SGLanguage.GetMessage( "stool_tokra_shield_emmiter_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_tokra_shield_emmiter_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_tokra_shield_emmiter_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_tokra_shield_emmiter_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_tokra_shield_emmiter_limit" ),
	};

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end: the client prediction is the host's
		var p = Owner;
		var model = Info( "model" );
		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, model );
		var c = Weld( e, t.Entity, tobool( Num( "autoweld" ) ) );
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
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "tokra_shield_emmiter_autoweld" );
	}
}
