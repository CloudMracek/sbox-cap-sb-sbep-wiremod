using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/floorchevron.lua (Copyright (C) 2011 by Llapp).
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class FloorchevronTool : StargateBaseTool
{
	public override string ToolName => "floorchevron";
	protected override string EntityClass => "floorchevron";

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	readonly string name = SGLanguage.GetMessage( "stool_fchev" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["model"] = "models/The_Sniper_9/Universe/Stargate/floorchevron.mdl",
		["autoweld"] = "1",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// TOOL.List = "FloorChevronModels"; list.Set(TOOL.List, model, {}) for each
	static readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/The_Sniper_9/Universe/Stargate/floorchevron.mdl"] = new(),
		["models/Boba_Fett/ramps/sgu_ramp/floor_chev.mdl"] = new(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" };
	public override int MaxDefault => 10;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_floorchevron_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_floorchevron_create" ),
		["0"] = SGLanguage.GetMessage( "stool_floorchevron_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_floorchevron_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_floorchevron_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_floorchevron_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_floorchevron_limit" ),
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
			CapStoolGaps.SendLuaNotifyError( p, SGLanguage.GetMessage( "stool_floorchevron_err" ) );
			return false;
		}
		// StarGate.GetConstrainedEnts(t.Entity,2) or {}   GAP: the depth limit 2 is not modelled (same gap as the StarGate shim)
		foreach ( var v in Env.World.Game?.GetAllConstrainedEntities( t.Entity ) ?? new List<IGameEntity>() )
		{
			if ( v is { IsValid: true } && v.ClassName.Contains( "floorchevron" ) )
			{
				CapStoolGaps.SendLuaNotifyError( p, SGLanguage.GetMessage( "stool_floorchevron_exs" ) );
				return false;
			}
		}
		var e = SpawnSENT( p, t, model );
		if ( e is not { IsValid: true } ) return false; // if (not IsValid(e)) then return end
		var ang = t.Entity.GetAngles(); ang = ang with { Y = ang.Y + 180 };
		var vec = new Vec3( 40, 0, -90 );
		Env.SetPos( e, t.Entity.LocalToWorld( vec ) ); // e:SetPos(t.Entity:LocalToWorld(vec))
		e.SetAngles( ang );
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
		Panel.AddControl( "PropSelect", SGLanguage.GetMessage( "stool_model" ), "floorchevron_model" ); // {Label=..., ConVar="floorchevron_model", Category="", Models=self.Models}
		Panel.AddControl( "Label", "\n" + SGLanguage.GetMessage( "stool_desc" ) + "\n\n" + SGLanguage.GetMessage( "stool_floorchevron_fulldesc" ), "" );
	}
}
