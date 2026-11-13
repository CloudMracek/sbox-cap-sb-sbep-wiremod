using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/naq_bottle.lua (ZPM MK III Spawn Tool for GarrysMod10, Copyright (C) 2010 Llapp).
/// if (StarGate.CheckModule("energy")) is the module gate of the tool loader.
/// </summary>
public sealed class NaqBottleTool : StargateBaseTool
{
	public override string ToolName => "naq_bottle";
	protected override string EntityClass => "naquadah_bottle";

	public override string CapCategory => "Energy"; // TOOL.Category="Energy";
	// if (SGLanguage and SGLanguage.GetMessage) then TOOL.Name=SGLanguage.GetMessage("stool_naq_bottle"); end
	readonly string name = SGLanguage.GetMessage( "stool_naq_bottle" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autolink"] = "1",
		["autoweld"] = "1",
		["model"] = "models/sandeno/naquadah_bottle.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" };
	public override int MaxDefault => 5;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_naq_bottle_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_naq_bottle_create" ),
		["0"] = SGLanguage.GetMessage( "stool_naq_bottle_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_naq_bottle_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_naq_bottle_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_naq_bottle_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_naq_bottle_limit" ),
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
		if ( util.tobool( GetClientNumber( "autolink" ) ) )
		{
			AutoLink( e, t.Entity );
		}
		var c = Weld( e, t.Entity, weld );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = (string)args[0]!;
		e.SetModel( model );
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "naq_bottle_autoweld" );
		if ( CapStoolGaps.HasResourceDistribution ) // if(StarGate.HasResourceDistribution) then
		{
			Panel.CheckBox( SGLanguage.GetMessage( "stool_autolink" ), "naq_bottle_autolink" ); // :SetToolTip(SGLanguage.GetMessage("stool_autolink_desc"));
		}
		Panel.AddControl( "Label", SGLanguage.GetMessage( "stool_naq_bottle_fulldesc" ), "" ); // Panel:AddControl("Label", {Text = ...,})
	}
}
