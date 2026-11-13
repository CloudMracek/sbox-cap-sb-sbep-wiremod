using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/tampered_zpm.lua (Tampered ZPM, Copyright (C) 2010 Llapp).
/// if (StarGate.CheckModule("energy")) is the module gate of the tool loader.
/// </summary>
public sealed class TamperedZpmTool : StargateBaseTool
{
	public override string ToolName => "tampered_zpm";
	protected override string EntityClass => "tampered_zpm";

	public override string CapCategory => "Weapons"; // TOOL.Category="Weapons";
	readonly string name = SGLanguage.GetMessage( "stool_tzpm" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["autolink"] = "1",
		["model"] = "models/pg_props/pg_zpm/pg_zpm.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" };
	public override int MaxDefault => 3;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_tampered_zpm_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_tampered_zpm_create" ),
		["0"] = SGLanguage.GetMessage( "stool_tampered_zpm_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_tampered_zpm_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_tampered_zpm_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_tampered_zpm_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_tampered_zpm_limit" ),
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
		// The Lua never declares "weld" here (it is a global, nil unless the ZPM hub branch ran), so Weld(e,t.Entity,weld) never welds.
		bool weld = false;
		if ( CapStoolGaps.IsZPMHub( t.Entity ) ) // if(SERVER and t.Entity and t.Entity.ZPMHub) then
		{
			CapStoolGaps.Touch( t.Entity!, e ); // t.Entity:Touch(e);
			weld = false;
		}
		else if ( util.tobool( GetClientNumber( "autolink" ) ) )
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
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "tampered_zpm_autoweld" );
		if ( CapStoolGaps.HasResourceDistribution ) // if(StarGate.HasResourceDistribution) then
		{
			Panel.CheckBox( SGLanguage.GetMessage( "stool_autolink" ), "tampered_zpm_autolink" ); // :SetToolTip(SGLanguage.GetMessage("stool_autolink_desc"));
		}
		Panel.AddControl( "Label", SGLanguage.GetMessage( "stool_tampered_zpm_fulldesc" ), "" ); // Panel:AddControl("Label", {Text = ...,})
		Panel.AddControl( "Label", "\n" + SGLanguage.GetMessage( "stool_desc" ) + "\n\n" + SGLanguage.GetMessage( "stool_tampered_zpm_fulldesc2" ), "" );
	}
}
