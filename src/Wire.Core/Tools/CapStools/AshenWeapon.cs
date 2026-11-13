using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/ashen_weapon.lua (Naquada Bomb, Copyright (C) 2010 Madman07, Stargate Extras).
/// if (StarGate.CheckModule("entweapon")) is the module gate of the tool loader.
/// </summary>
public sealed class AshenWeaponTool : StargateBaseTool
{
	public override string ToolName => "ashen_weapon";
	protected override string EntityClass => "ashen_defence";

	// TOOL.Category="Weapons"; TOOL.Name= SGLanguage.GetMessage("entity_asgard_ashen_def");
	public override string CapCategory => "Weapons";
	readonly string name = SGLanguage.GetMessage( "entity_asgard_ashen_def" );
	public override string DisplayName => name;

	// TOOL.ClientConVar["autoweld"] = 1; TOOL.ClientConVar["model"] = "models/Madman07/ashen_defence/ashen_defence.mdl";
	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = "models/Madman07/ashen_defence/ashen_defence.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// TOOL.Entity.Class = "ashen_defence";
	public override IReadOnlyList<string> EntityKeys => new[] { "autoweld" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 10; // TOOL.Entity.Limit

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_ashen_defence_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_ashen_defence_create" ),
		["0"] = SGLanguage.GetMessage( "stool_ashen_defence_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_ashen_defence_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_ashen_defence_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_ashen_defence_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_ashen_defence_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		if ( t.Entity != null && t.Entity.ClassName == EntityClass ) return false;
		// if(CLIENT) then return true end;
		if ( !CheckLimit() ) return false;
		var p = GetOwner();
		var model = GetClientInfo( "model" );
		var e = SpawnSENT( p, t, model );
		var weld = util.tobool( GetClientNumber( "autoweld" ) );
		var c = Weld( e, t.Entity, weld );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}
	/*
	function TOOL:PreEntitySpawn(p,e,model)
		e:SetModel(model);
	end
	*/
	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "ashen_weapon_autoweld" );
	}
}
