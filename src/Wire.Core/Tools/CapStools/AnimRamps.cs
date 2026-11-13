using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/anim_ramps.lua (Copyright (C) 2010 by Llapp).
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class AnimRampsTool : StargateBaseTool
{
	public override string ToolName => "anim_ramps";
	protected override string EntityClass => "anim_ramps";

	public override string CapCategory => "Ramps"; // TOOL.Category="Ramps";
	readonly string name = SGLanguage.GetMessage( "stool_anim_ramps" );
	public override string DisplayName => name;

	// StarGate.Ramps.AnimDefault = {model, class, Position[, Angle]} (lua/stargate/shared/init.lua)
	const string AnimDefaultModel = "models/markjaw/2010_ramp.mdl";
	const string AnimDefaultClass = "future_ramp";
	static readonly Vec3 AnimDefaultPos = new( 0, 0, 145 );

	// StarGate.Ramps.Anim = { [model] = {class, Position?, Angle?} }
	static readonly IReadOnlyDictionary<string, (string Class, Vec3? Pos, Ang? Ang)> Anim = new Dictionary<string, (string, Vec3?, Ang?)>
	{
		["models/markjaw/2010_ramp.mdl"] = ("future_ramp", new Vec3( 0, 0, 145 ), null),
		["models/markjaw/sgu_ramp.mdl"] = ("sgu_ramp", new Vec3( 0, 0, 150 ), null),
		["models/iziraider/sguramp/sgu_ramp.mdl"] = ("sgu_ramp", new Vec3( 0, 0, 41 ), null),
		["models/iziraider/ramp2/ramp2.mdl"] = ("ramp_2", new Vec3( 0, 0, -5 ), null),
		["models/zup/ramps/sgc_ramp.mdl"] = ("sgc_ramp", new Vec3( 0, 0, 148 ), null),
		["models/zsdaniel/icarus_ramp/icarus_ramp.mdl"] = ("icarus_ramp", new Vec3( 0, 0, 41 ), null),
		["models/boba_fett/ramps/ramp8.mdl"] = ("goauld_ramp", null, null),
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp.mdl"] = ("sgu_ramp", null, null),
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp_old.mdl"] = ("sgu_ramp", null, null),
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp_small.mdl"] = ("sgu_ramp", null, null),
	};

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["model"] = AnimDefaultModel, // StarGate.Ramps.AnimDefault[1]
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	const string entityName = "anim_ramps";
	public override int MaxDefault => 10;
	public override bool CustomSpawnCode => true;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_ramp_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_ramp_create" ),
		["0"] = SGLanguage.GetMessage( "stool_ramp_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_ramp_remove" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_ramp_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_ramp_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_ramp_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		if ( t.Entity != null && t.Entity.ClassName == EntityClass ) return false;
		// if(CLIENT) then return true end;
		var p = GetOwner();
		// GAP: if(p:GetCount("CAP_anim_ramps")>=GetConVar("sbox_maxanim_ramps"):GetInt()) -- the per-player count is the limit check of the shim
		if ( !CheckLimit() )
		{
			CapStoolGaps.SendLuaNotifyError( p, SGLanguage.GetMessage( "stool_ramp_anim_limit" ) );
			return false;
		}
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); // p:GetAimVector():Angle()
		ang = new Ang( 0, CapStoolGaps.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360
		var model = GetClientInfo( "model" );
		var e = MakeEntity( p, t.HitPos, ang, model );
		if ( e is not { IsValid: true } ) return false; // if (not IsValid(e)) then return end
		var c = Weld( e, t.Entity, util.tobool( GetClientNumber( "autoweld" ) ) );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		// GAP: p:AddCount("CAP_anim_ramps", e)
		return true;
	}

	IGameEntity? MakeEntity( IGamePlayer ply, Vec3 position, Ang angle, string model )
	{
		// GAP: StarGate_Group.Error / StarGate_Group.ShowError(ply) and StarGate.NotSpawnable("anim_ramps",ply,"tool"): no group check in the shim.

		var @class = "";
		var pos = new Vec3( 0, 0, 0 );
		if ( Anim.TryGetValue( model, out var entry ) )
		{
			@class = entry.Class;
			if ( entry.Pos is { } ep )
			{
				pos = ep;
			}
			if ( entry.Ang is { } ea )
			{
				angle = angle + ea;
			}
		}
		else
		{
			@class = AnimDefaultClass;
			pos = AnimDefaultPos; // StarGate.Ramps.AnimDefault[3]
			// if (StarGate.Ramps.AnimDefault[4]) then angle = angle + AnimDefault[4]: the default has no angle
		}
		// ents.Create(class); SetAngles(angle); SetPos(position+pos); SetVar("Owner", ply); SetModel(model); Spawn()
		var entity = Env.MakeWireEnt( @class, position + pos, angle, model, NoSettings2 );
		// GAP: ply:AddCount("CAP_anim_ramps", entity)
		return entity;
	}

	// function TOOL.BuildCPanel(panel)
	public override void ControlsPanel( ToolPanel Panel )
	{
		// GAP: if (StarGate.CFG:Get("cap_disabled_tool","anim_ramps",false)) then Panel:Help(SGLanguage.GetMessage("stool_disabled_tool")); return end
		// (the shared Register wrapper does this check for every CAP tool)
		// GAP: if(StarGate.HasInternet) then SHelpButton "stools/#anim_ramps" end

		Panel.AddControl( "Header", "#Tool_" + entityName + "_name", "#Tool." + entityName + ".desc" ); // {Text=..., Description=...}

		// for model, _ in pairs(StarGate.Ramps.Anim) do if(file.Exists(model,"GAME")) then list.Set(entityName.."Models", model, {}) end end
		// GAP: file.Exists(model,"GAME") is the engine's; every model of the table is offered.
		Panel.AddControl( "PropSelect", SGLanguage.GetMessage( "stool_model" ), entityName + "_model" ); // {Label=..., ConVar=entityName.."_model", Category="Stargate", Models=list.Get(entityName.."Models")}
	}
}
