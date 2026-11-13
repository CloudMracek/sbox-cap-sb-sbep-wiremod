using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/zpm_mk3.lua (ZPM MK III Spawn Tool for GarrysMod10, Copyright (C) 2010 Llapp).
/// if (StarGate.CheckModule("energy")) is the module gate of the tool loader.
/// </summary>
public sealed class ZpmMk3Tool : StargateBaseTool
{
	public override string ToolName => "zpm_mk3";
	protected override string EntityClass => "zpm_mk3";

	public override string CapCategory => "Energy"; // TOOL.Category="Energy";
	readonly string name = SGLanguage.GetMessage( "stool_zpm_mk3" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autolink"] = "1",
		["autoweld"] = "1",
		["capacity"] = "100",
		["model"] = "models/pg_props/pg_zpm/pg_zpm.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" };
	public override int MaxDefault => 6;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_zpm_mk3_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_zpm_mk3_create" ),
		["0"] = SGLanguage.GetMessage( "stool_zpm_mk3_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_zpm_mk3_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_zpm_mk3_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_zpm_mk3_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_zpm_mk3_limit" ),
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
		if ( e is not { IsValid: true } ) return false; // if (not IsValid(e)) then return false end
		var weld = util.tobool( GetClientNumber( "autoweld" ) );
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
		var capacity = Lua.ToNumber( GetClientInfo( "capacity" ) ) ?? 0; // tonumber(self:GetClientInfo("capacity"))
		// e.Energy = (e.Energy / 100) * math.Clamp(capacity,1,100)
		if ( Env.LookupDevice( e ) is CapEntityDevice dev ) dev.Energy = (dev.Energy / 100) * Math.Clamp( capacity, 1, 100 );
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
		Panel.NumSlider( SGLanguage.GetMessage( "stool_zpm_mk3_capacity" ), "zpm_mk3_capacity", 1, 100, 0 );
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "zpm_mk3_autoweld" );
		if ( CapStoolGaps.HasResourceDistribution ) // if(StarGate.HasResourceDistribution) then
		{
			Panel.CheckBox( SGLanguage.GetMessage( "stool_autolink" ), "zpm_mk3_autolink" ); // :SetToolTip(SGLanguage.GetMessage("stool_autolink_desc"));
		}
		Panel.AddControl( "Label", SGLanguage.GetMessage( "stool_zpm_mk3_fulldesc" ), "" );
	}
}
