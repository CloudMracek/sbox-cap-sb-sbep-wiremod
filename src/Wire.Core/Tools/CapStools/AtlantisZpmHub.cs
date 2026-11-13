using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/atlantis_zpm_hub.lua (Atlantis ZPM Hub, Copyright (C) 2010 Llapp).
/// if (StarGate.CheckModule("energy")) is the module gate of the tool loader.
/// </summary>
public sealed class AtlantisZpmHubTool : StargateBaseTool
{
	public override string ToolName => "atlantis_zpm_hub";
	protected override string EntityClass => "zpmhub";

	public override string CapCategory => "Energy"; // TOOL.Category="Energy";
	readonly string name = SGLanguage.GetMessage( "stool_atlantis_hub" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = "models/pg_props/pg_zpm/pg_zpm_hub.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// TOOL.List = "ATLANTISZPMHUB";
	// list.Set(TOOL.List,"models/pg_props/pg_zpm/pg_zpm_hub.mdl",{Angle=Angle(0,30%360,0),Position=Vector(0,0,0)});
	static readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/pg_props/pg_zpm/pg_zpm_hub.mdl"] = new( Angle: new Ang( 0, CapStoolGaps.Mod( 30, 360 ), 0 ), Position: new Vec3( 0, 0, 0 ) ),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" };
	public override int MaxDefault => 5;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_atlantis_zpm_hub_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_atlantis_zpm_hub_create" ),
		["0"] = SGLanguage.GetMessage( "stool_atlantis_zpm_hub_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_atlantis_zpm_hub_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_atlantis_zpm_hub_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_atlantis_zpm_hub_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_atlantis_zpm_hub_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;
		var p = GetOwner();
		var model = GetClientInfo( "model" );
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			return false;
		}
		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, model );
		if ( e is not { IsValid: true } ) return false; // if (not IsValid(e)) then return end
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); // p:GetAimVector():Angle()
		ang = new Ang( 0, CapStoolGaps.Mod( ang.Y + 90, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+90) % 360;
		var pos = t.HitPos + new Vec3( 0, 0, 0 );
		e.SetAngles( ang );
		Env.SetPos( e, pos ); // e:SetPos(pos)
		var c = Weld( e, t.Entity, util.tobool( GetClientNumber( "autoweld" ) ) );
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
		Panel.AddControl( "Label", SGLanguage.GetMessage( "stool_atlantis_zpm_hub_fulldesc" ), "" ); // Panel:AddControl("Label", {Text = ...})
	}
}
