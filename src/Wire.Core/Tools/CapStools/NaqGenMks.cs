using System;
using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.BatchC;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/naq_gen_mks.lua (Copyright (C) 2010 by Llapp).
/// if (StarGate.CheckModule("energy")) is the module gate of the tool loader.
/// </summary>
public sealed class NaqGenMksTool : StargateBaseTool
{
	public override string ToolName => "naq_gen_mks";
	protected override string EntityClass => "naq_gen_mks"; // TOOL.Entity.Class

	public override string CapCategory => "Energy"; // TOOL.Category="Energy";
	readonly string name = Msg( "stool_naq_gen" ); // TOOL.Name
	public override string DisplayName => name;

	static readonly string[] models =
	{
		"models/naquada-reactor.mdl",
		"models/MarkJaw/naquadah_generator.mdl",
	};
	const string entityName = "naq_gen_mks";

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["autolink"] = "1",
		["model"] = models[1], // TOOL.ClientConVar['model'] = models[2]
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	public override int MaxDefault => 10; // TOOL.Entity.Limit = 10;

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = Msg( "stool_naq_gen_mks_spawner" ),
		["desc"] = Msg( "stool_naq_gen_mks_create" ),
		["0"] = Msg( "stool_naq_gen_mks_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = Msg( "stool_naq_gen_mks_undone" ),
		["Cleanup"] = Msg( "stool_naq_gen_mks_cleanup" ),
		["Cleaned"] = Msg( "stool_naq_gen_mks_cleaned" ),
		["SBoxLimit"] = Msg( "stool_naq_gen_mks_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		if ( t.Entity != null && (t.Entity.ClassName == EntityClass || t.Entity.ClassName == "naquadah_generator" || t.Entity.ClassName == "naq_gen_mk2") ) return false;
		// if(CLIENT) then return true end;
		var p = GetOwner();
		// if(p:GetCount("naq_gen_mks")>=GetConVar("sbox_maxnaq_gen_mks"):GetInt()) then
		if ( !Env.CheckLimit( "naq_gen_mks" ) )
		{
			// p:SendLua("GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_naq_gen_mks_limit\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )");
			// GAP: surface.PlaySound("buttons/button2.wav") is the engine layer's; the notification goes through IToolEnv.Notify
			Env.Notify( Msg( "stool_naq_gen_mks_limit" ), NOTIFY_ERROR, 5 );
			return false;
		}
		var aim = SourceMath.VectorAngles( p.GetAimVector() );
		var ang = new Ang( 0, CapStoolGaps.Mod( aim.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360
		var model = GetClientInfo( "model" );
		var e = MakeEntity( p, t.HitPos, ang, model );
		if ( e is not { IsValid: true } ) return false;
		if ( tobool( GetClientNumber( "autolink" ) ) )
		{
			AutoLink( e, t.Entity );
		}
		var c = Weld( e, t.Entity, tobool( GetClientNumber( "autoweld" ) ) );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	public override bool RightClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		if ( t.Entity != null && (t.Entity.ClassName != "naquadah_generator" && t.Entity.ClassName != "naq_gen_mk2") ) return false;
		// if(CLIENT) then return true end;
		var e = t.Entity;
		if ( e == null ) return false; // (the Lua goes on with t.Entity = NULL, which has no class: nothing happens, nothing is returned)
		Fields.Set( e, "LastRefill", Fields.Number( e, "LastRefill" ) ?? 0 ); // t.Entity.LastRefill = t.Entity.LastRefill or 0;
		var now = CurTime( Env ); // CurTime()
		if ( e.ClassName == "naquadah_generator" )
		{
			// GAP: ent.Energy / ent.MaxEnergy are fields of the entity class (Fields.Resolver / Fields.Writer); without the host a nil compare is an error in the Lua, the refill is skipped
			if ( Fields.Number( e, "Energy" ) is { } energy && Fields.Number( e, "MaxEnergy" ) is { } maxEnergy && energy < maxEnergy && Fields.Number( e, "LastRefill" )! < now )
			{
				Fields.Set( e, "Energy", Math.Clamp( energy + maxEnergy * 0.25, 0, maxEnergy ) ); // t.Entity.Energy = math.Clamp((t.Entity.Energy + t.Entity.MaxEnergy*0.25),0,t.Entity.MaxEnergy);
				Fields.Set( e, "LastRefill", now + 30 ); // t.Entity.LastRefill = CurTime()+30;
				Fields.Set( e, "depleted", false ); // t.Entity.depleted = false;
				EntityGap.Call( e, "AddResource", "energy", CfgGet( "naq_gen_mk1", "energy", 10000 ) ); // t.Entity:AddResource("energy",StarGate.CFG:Get("naq_gen_mk1","energy",10000));
			}
		}
		else
		{
			if ( Fields.Number( e, "Naquadah" ) is { } naquadah && Fields.Number( e, "MaxEnergy" ) is { } maxEnergy && naquadah < maxEnergy && Fields.Number( e, "LastRefill" )! < now )
			{
				Fields.Set( e, "Naquadah", Math.Clamp( naquadah + maxEnergy * 0.25, 0, maxEnergy ) ); // t.Entity.Naquadah = math.Clamp((t.Entity.Naquadah + t.Entity.MaxEnergy*0.25),0,t.Entity.MaxEnergy);
				Fields.Set( e, "LastRefill", now + 30 ); // t.Entity.LastRefill = CurTime()+30;
				Fields.Set( e, "depleted", false ); // t.Entity.depleted = false;
				EntityGap.Call( e, "AddResource", "energy", CfgGet( "naq_gen_mk2", "energy", 10000 ) ); // t.Entity:AddResource("energy",StarGate.CFG:Get("naq_gen_mk2","energy",10000));
			}
		}
		return true;
	}

	// if(SERVER) then
	public IGameEntity? MakeEntity( IGamePlayer ply, Vec3 position, Ang angle, string model )
	{
		// StarGate_Group.Error check and StarGate.NotSpawnable("naq_gen_mks",ply,"tool")
		if ( !CanSpawn( "naq_gen_mks", ply ) ) return null;

		var @class = "naquadah_generator";
		var pos = new Vec3( 0, 0, 0 );
		if ( model == "models/naquada-reactor.mdl" )
		{
			@class = "naquadah_generator";
			pos = new Vec3( 0, 0, 0 );
		}
		else if ( model == "models/markjaw/naquadah_generator.mdl" )
		{
			@class = "naq_gen_mk2";
			pos = new Vec3( 0, 0, 0 );
		}
		// entity = ents.Create(class); SetAngles(angle); SetPos(position+pos); SetVar("Owner", ply); SetModel(model); Spawn(); entity.Owner = ply
		// ply:AddCount("naq_gen_mks", entity)  -- GAP: IToolEnv has no AddCount; MakeWireEnt counts the entity for the owner
		return Env.MakeWireEnt( @class, position + pos, angle, model, NoSettings2 );
	}

	/// <summary>TOOL.BuildCPanel(panel): the list "naq_gen_mksModels" has the models that file.Exists(model,"GAME") finds.</summary>
	public IReadOnlyList<string> PropSelectModels()
	{
		var l = new List<string>();
		foreach ( var model in models )
		{
			if ( FileExists( model ) ) l.Add( model ); // list.Set(entityName.."Models", model, {})
		}
		return l;
	}

	public override void ControlsPanel( ToolPanel panel )
	{
		// (TOOL.BuildCPanel of the Lua is this function; the "cap_disabled_tool" check and the SHelpButton are the base tool's wrapper)
		panel.CheckBox( Msg( "stool_autoweld" ), "naq_gen_mks_autoweld" );
		if ( CapStoolGaps.HasResourceDistribution ) // StarGate.HasResourceDistribution
		{
			panel.CheckBox( Msg( "stool_autolink" ), "naq_gen_mks_autolink" ); // :SetToolTip(stool_autolink_desc)
		}
		// {Text="#Tool_"..entityName.."_name",Description="#Tool."..entityName..".desc"}
		panel.AddControl( "Header", "#Tool_" + entityName + "_name", "" );
		// {Label=stool_model,ConVar=entityName.."_model",Category="Stargate",Models=list.Get(entityName.."Models")}: see PropSelectModels()
		panel.AddControl( "PropSelect", Msg( "stool_model" ), entityName + "_model" );
		panel.AddControl( "Label", Msg( "stool_naq_gen_mks_fulldesc" ), "" ); // {Text=...}
	}
}
