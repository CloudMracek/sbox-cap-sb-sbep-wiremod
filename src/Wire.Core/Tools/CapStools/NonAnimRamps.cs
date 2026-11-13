using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/non_anim_ramps.lua (Copyright (C) 2010 by Llapp).
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class NonAnimRampsTool : StargateBaseTool
{
	public override string ToolName => "non_anim_ramps";
	protected override string EntityClass => "ramp";

	public override string CapCategory => "Ramps"; // TOOL.Category="Ramps";
	readonly string name = SGLanguage.GetMessage( "stool_nanim_ramps" );
	public override string DisplayName => name;

	// StarGate.Ramps.NonAnimDefault (lua/stargate/shared/init.lua)
	const string NonAnimDefault = "models/iziraider/ramp1/ramp1.mdl";

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = NonAnimDefault,
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// StarGate.Ramps.NonAnim (lua/stargate/shared/init.lua): {} or {Position, Angle}
	// TOOL.List = "RampModels"; if (v[1]&&v[2]) list.Set(TOOL.List,k,{Position=v[1],Angle=v[2]}) elseif (v[1]) {Position=v[1]} else {}
	static readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/iziraider/ramp1/ramp1.mdl"] = new(),
		["models/iziraider/ramp2/ramp2.mdl"] = new(),
		["models/iziraider/ramp3/ramp3.mdl"] = new( Position: new Vec3( 0, 0, 0 ), Angle: new Ang( 0, 270, 0 ) ),
		["models/iziraider/ramp4/ramp4.mdl"] = new(),
		["models/iziraider/sguramp/sgu_ramp.mdl"] = new(),
		["models/iziraider/sga_ramp/sga_ramp.mdl"] = new(),
		["models/zup/ramps/sgc_ramp.mdl"] = new(),
		["models/zup/ramps/brick_01.mdl"] = new(),
		["models/markjaw/sgu_ramp.mdl"] = new(),
		["models/zsdaniel/ramp/ramp.mdl"] = new(),
		["models/zsdaniel/icarus_ramp/icarus_ramp.mdl"] = new(),
		["models/madman07/ori_ramp/ori_ramp.mdl"] = new(),
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp.mdl"] = new(),
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp_old.mdl"] = new(),
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp_small.mdl"] = new(),
		["models/boba_fett/ramps/moebius_ramp/moebius_ramp.mdl"] = new(),
		["models/boba_fett/catwalk_build/hover_ramp.mdl"] = new(),
		["models/boba_fett/ramps/ramp.mdl"] = new(),
		["models/boba_fett/ramps/ramp2.mdl"] = new(),
		["models/boba_fett/ramps/ramp3.mdl"] = new(),
		["models/boba_fett/ramps/ramp4.mdl"] = new(),
		["models/boba_fett/ramps/ramp5.mdl"] = new(),
		["models/boba_fett/ramps/ramp6.mdl"] = new(),
		["models/boba_fett/ramps/ramp7.mdl"] = new(),
		["models/boba_fett/ramps/ramp9.mdl"] = new(),
		["models/boba_fett/ramps/ramp10.mdl"] = new(),
		["models/boba_fett/ramps/ramp11.mdl"] = new(),
		["models/boba_fett/ramps/ramp12.mdl"] = new(),
		["models/markjaw/midway/midway.mdl"] = new(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	public override IReadOnlyList<string> EntityKeys => new[] { "model" };
	public override int MaxDefault => 50;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_ramp_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_ramp_create" ),
		["0"] = SGLanguage.GetMessage( "stool_ramp_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_ramp_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_ramp_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_ramp_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_ramp_limit" ),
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
		Panel.AddControl( "PropSelect", SGLanguage.GetMessage( "stool_model" ), "non_anim_ramps_model" ); // {Label=..., ConVar="non_anim_ramps_model", Category="", Models=self.Models}
	}
}
