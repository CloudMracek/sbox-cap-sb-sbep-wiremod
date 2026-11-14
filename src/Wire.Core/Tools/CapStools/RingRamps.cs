using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/ring_ramps.lua (Copyright (C) 2010 by Llapp).
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class RingRampsTool : StargateBaseTool
{
	public override string ToolName => "ring_ramps";
	protected override string EntityClass => "ramp";

	public override string CapCategory => "Ramps"; // TOOL.Category="Ramps";
	readonly string name = SGLanguage.GetMessage( "stool_ring_ramps" );
	public override string DisplayName => name;

	// StarGate.Ramps.RingDefault (lua/stargate/shared/init.lua)
	const string RingDefault = "models/madman07/spawn_ramp/spawn_ring.mdl";

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = RingDefault,
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// StarGate.Ramps.Ring (lua/stargate/shared/init.lua): every entry is {}
	// TOOL.List = "RingRampModels"; list.Set(TOOL.List,k,{}) for each
	static readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/madman07/spawn_ramp/spawn_ring.mdl"] = new(),
		["models/boba_fett/rings/ring_platform.mdl"] = new(),
		["models/boba_fett/ramps/ring_ramps/ring_ramp.mdl"] = new(),
		["models/boba_fett/ramps/ring_ramps/ring_ramp2.mdl"] = new(),
		["models/boba_fett/ramps/ring_ramps/ring_ramp3.mdl"] = new(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" };
	public override int MaxDefault => 50;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_ring_ramps_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_ring_ramps_create" ),
		["0"] = SGLanguage.GetMessage( "stool_ring_ramps_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_ring_ramps_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_ring_ramps_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_ring_ramps_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_ring_ramps_limit" ),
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
		var e = SpawnSENT( p, t, model );
		if ( e is not { IsValid: true } ) return false; // if (not IsValid(e)) then return end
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
		Panel.AddControl( "PropSelect", SGLanguage.GetMessage( "stool_model" ), "ring_ramps_model" ); // {Label=..., ConVar="ring_ramps_model", Category="", Models=self.Models}
	}
}
