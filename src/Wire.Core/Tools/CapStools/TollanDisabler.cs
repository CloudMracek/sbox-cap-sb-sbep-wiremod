using System;
using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/tollan_disabler.lua
/// Tollan Weapon Disabler
/// Copyright (C) 2010  Madman07
/// </summary>
public sealed class TollanDisablerTool : StargateBaseTool
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");

	public override string ToolName => "tollan_disabler";
	// TOOL.Category="Tech";
	public override string CapCategory => "Tech";
	// TOOL.Name=SGLanguage.GetMessage("stool_tolland");
	public override string DisplayName => GetMessage( "stool_tolland" );
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["immunity"] = "0",
		["size"] = "100",
		["toggle"] = KEY_PAD_3.ToString(),
		["model"] = "models/Iziraider/disabler/disabler.mdl",
	};

	// TOOL.List = "DisablerModels";
	static readonly Dictionary<string, ToolModel> list_DisablerModels = BuildModels();
	static Dictionary<string, ToolModel> BuildModels()
	{
		var list = new Dictionary<string, ToolModel>();
		list["models/iziraider/disabler/disabler.mdl"] = new ToolModel();
		list["models/micropro/shield_gen.mdl"] = new ToolModel();
		list["models/props_combine/weaponstripper.mdl"] = new ToolModel( new Ang( -90, 0, 0 ), new Vec3( 15, 0, -60 ) );
		list["models/props_docks/dock01_cleat01a.mdl"] = new ToolModel();
		list["models/props_junk/plasticbucket001a.mdl"] = new ToolModel();
		list["models/props_junk/propanecanister001a.mdl"] = new ToolModel();
		list["models/props_trainstation/trashcan_indoor001a.mdl"] = new ToolModel();
		list["models/props_c17/clock01.mdl"] = new ToolModel();
		if ( FileExists( "models/props_c17/pottery08a.mdl" ) )
		{
			list["models/props_c17/pottery08a.mdl"] = new ToolModel();
		}
		list["models/props_combine/breenclock.mdl"] = new ToolModel();
		list["models/props_combine/breenglobe.mdl"] = new ToolModel();
		list["models/props_junk/metal_paintcan001a.mdl"] = new ToolModel();
		list["models/props_junk/popcan01a.mdl"] = new ToolModel();
		return list;
	}
	public override IReadOnlyDictionary<string, ToolModel> Models => list_DisablerModels;

	// TOOL.Entity.Class = "tollan_disabler";
	protected override string EntityClass => "tollan_disabler";
	// TOOL.Entity.Keys = {"model","toggle","size","immunity"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "model", "toggle", "size", "immunity" };
	// TOOL.Entity.Limit = 2;
	public override int MaxDefault => 2;
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_tollan_disabler_spawner" ),
		["desc"] = GetMessage( "stool_tollan_disabler_create" ),
		["0"] = GetMessage( "stool_tollan_disabler_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_tollan_disabler_undone" ),
		["Cleanup"] = GetMessage( "stool_tollan_disabler_cleanup" ),
		["Cleaned"] = GetMessage( "stool_tollan_disabler_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_tollan_disabler_limit" ),
	};

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;  -- server side only
		var p = GetOwner();
		var model = GetClientInfo( "model" );
		var toggle = GetClientNumber( "toggle" );
		var size = GetClientNumber( "size" );
		var immunity = GetClientNumber( "immunity" );
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			EntCall( t.Entity, "Setup", size, tobool( immunity ) );
			return true;
		}
		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, model, toggle, size, immunity );
		if ( e is not { IsValid: true } ) return false;
		EntCall( e, "Setup", size, tobool( immunity ), p );
		var c = Weld( e, t.Entity, tobool( GetClientNumber( "autoweld" ) ) );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = ArgStr( args, 0 );
		e.SetModel( model ?? "" );
	}

	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var toggle = ArgNum( args, 1 ) ?? 0;
		EntCall( e, "Setup", ArgNum( args, 2 ) ?? 100, tobool( Arg( args, 3 ) ) ); // e:Setup(size or 100, util.tobool(immunity))
		if ( ArgTrue( args, 1 ) )
		{
			numpad.OnDown( Env, p, toggle, "ToggleDisabler", e );
		}
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "PropSelect", GetMessage( "stool_model" ), "tollan_disabler_model" ); // Category="",Models=self.Models
		Panel.NumSlider( GetMessage( "stool_size" ), "tollan_disabler_size", 100, 1024, 0 );
		Panel.AddControl( "Numpad", GetMessage( "stool_toggle" ), "tollan_disabler_toggle" ); // ButtonSize=22
		Panel.CheckBox( GetMessage( "stool_immunity" ), "tollan_disabler_immunity" );
		Panel.AddControl( "SetToolTip", GetMessage( "stool_tollan_disabler_imm" ), "tollan_disabler_immunity" ); // :SetToolTip(...) of that CheckBox
		Panel.CheckBox( GetMessage( "stool_autoweld" ), "tollan_disabler_autoweld" );
	}

	// if SERVER then
	static TollanDisablerTool()
	{
		numpad.Register( "ToggleDisabler",
			( p, e ) =>
			{
				if ( !e.IsValid ) return null;
				if ( EntTrue( e, "IsEnabled" ) )
				{
					EntSet( e, "IsEnabled", false );
				}
				else
				{
					EntSet( e, "IsEnabled", true );
				}
				return null;
			} );
	}
	// end

	// TOOL:Register();
}
