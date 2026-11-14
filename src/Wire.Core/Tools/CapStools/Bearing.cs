using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/bearing.lua (Copyright (C) 2010 by Llapp).
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class BearingTool : StargateBaseTool
{
	public override string ToolName => "bearing";
	protected override string EntityClass => "bearing";

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	readonly string name = SGLanguage.GetMessage( "stool_bearing" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["model"] = "models/Iziraider/gatebearing/bearing.mdl",
		["autoweld"] = "1",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// TOOL.List = "BearingModels"; list.Set(TOOL.List,"models/Iziraider/gatebearing/bearing.mdl",{});
	static readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/Iziraider/gatebearing/bearing.mdl"] = new(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" };
	public override int MaxDefault => 10;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_bearing_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_bearing_create" ),
		["0"] = SGLanguage.GetMessage( "stool_bearing_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_bearing_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_bearing_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_bearing_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_bearing_limit" ),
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
			return true;
		}
		if ( !CheckLimit() ) return false;
		if ( t.Entity is not { IsValid: true } || !t.Entity.ClassName.Contains( "stargate_universe" ) )
		{
			CapStoolGaps.SendLuaNotifyError( p, SGLanguage.GetMessage( "stool_bearing_err" ) );
			return false;
		}
		// StarGate.GetConstrainedEnts(t.Entity,2) or {}   GAP: the depth limit 2 is not modelled (same gap as the StarGate shim)
		foreach ( var v in Env.World.Game?.GetAllConstrainedEntities( t.Entity ) ?? new List<IGameEntity>() )
		{
			if ( v is { IsValid: true } && v.ClassName.Contains( "bearing" ) )
			{
				CapStoolGaps.SendLuaNotifyError( p, SGLanguage.GetMessage( "stool_bearing_exs" ) );
				return false;
			}
		}
		var e = SpawnSENT( p, t, model );
		if ( e is not { IsValid: true } ) return false; // if (not IsValid(e)) then return end
		e.SetAngles( t.Entity.GetAngles() );
		Env.SetPos( e, t.Entity.LocalToWorld( new Vec3( 2, 0, 136 ) ) ); // e:SetPos(t.Entity:LocalToWorld(Vector(2,0,136)))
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
		Panel.AddControl( "Label", "\n" + SGLanguage.GetMessage( "stool_desc" ) + "\n\n" + SGLanguage.GetMessage( "stool_bearing_fulldesc" ), "" ); // {Text = ...}
	}
}
