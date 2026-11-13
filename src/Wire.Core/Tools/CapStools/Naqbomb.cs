using System;
using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/naqbomb.lua
/// Naquada Bomb
/// Copyright (C) 2010  Madman07, Stargate Extras
/// </summary>
public sealed class NaqbombTool : StargateBaseTool
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");

	public override string ToolName => "naqbomb";
	// TOOL.Category="Weapons";
	public override string CapCategory => "Weapons";
	// TOOL.Name=SGLanguage.GetMessage("stool_naq_bomb");
	public override string DisplayName => GetMessage( "stool_naq_bomb" );
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["detonationCode"] = "",
		["abortCode"] = "",
		["yield"] = "100",
		["chargeTime"] = "4",
		["model"] = "models/MarkJaw/gate_buster.mdl",
		["autoweld"] = "0",
		["hud"] = "0",
		["cart"] = "1",
	};

	// TOOL.List = "BombModels";
	static readonly Dictionary<string, ToolModel> list_BombModels = new()
	{
		["models/boba_fett/props/lucian_bomb/lucian_bomb.mdl"] = new ToolModel(),
		["models/boba_fett/props/goauldbomb/goauldbomb.mdl"] = new ToolModel(),
		["models/markjaw/gate_buster.mdl"] = new ToolModel(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => list_BombModels;

	// TOOL.Entity.Class = "naquadah_bomb";
	protected override string EntityClass => "naquadah_bomb";
	// TOOL.Entity.Keys = {"model","detonationCode","abortCode","chargeTime","yield", "hud", "cart", "autoweld"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "model", "detonationCode", "abortCode", "chargeTime", "yield", "hud", "cart", "autoweld" };
	// TOOL.Entity.Limit = 1;
	public override int MaxDefault => 1;
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_naqbomb_spawner" ),
		["desc"] = GetMessage( "stool_naqbomb_create" ),
		["0"] = GetMessage( "stool_naqbomb_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_naqbomb_undone" ),
		["Cleanup"] = GetMessage( "stool_naqbomb_cleanup" ),
		["Cleaned"] = GetMessage( "stool_naqbomb_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_naqbomb_limit" ),
	};

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;  -- server side only
		var p = GetOwner();
		if ( !CheckLimit() ) return false;

		var model = GetClientInfo( "model" );
		var detcode = GetClientInfo( "detonationCode" );
		var abcode = GetClientInfo( "abortCode" );
		var time = GetClientNumber( "chargeTime" );
		var yield = GetClientNumber( "yield" );
		var hud = tobool( GetClientNumber( "hud" ) );
		var cart = tobool( GetClientNumber( "cart" ) );
		var weld = tobool( GetClientNumber( "autoweld" ) );

		if ( !p.IsAdmin() )
		{
			yield = Math.Clamp( yield, 10, 15 );
		}

		// autoweld is not a local of the Lua function (a global, nil): the last argument of the spawner is nil
		var e = SpawnSENT( p, t, model, detcode, abcode, time, yield, hud, cart, null );
		if ( e is not { IsValid: true } ) return false;
		if ( cart && model == "models/markjaw/gate_buster.mdl" ) e.SetPos( e.GetPos() + new Vec3( 0, 0, 25 ) );
		EntCall( e, "Setup", detcode, abcode, yield, time, hud, cart, p );

		// `local c` of the Lua lives inside the if/else blocks, so the `c` of AddUndo / AddCleanup below is a global (nil)
		if ( weld && !cart ) { var c = Weld( e, t.Entity, true ); }
		else { var c = Weld( e, t.Entity, false ); }

		AddUndo( p, e, null );
		AddCleanup( p, null, e );
		return true;
	}

	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = ArgStr( args, 0 );
		e.SetModel( model ?? "" );
	}

	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var detcode = Arg( args, 1 ); var abcode = Arg( args, 2 ); var time = Arg( args, 3 ); object? yield = Arg( args, 4 ); var hud = Arg( args, 5 ); var cart = Arg( args, 6 );
		if ( p != null && p.IsValid && !p.IsAdmin() )
		{
			yield = Math.Clamp( ArgNum( args, 4 ) ?? 0, 10, 15 );
		}
		EntCall( e, "Setup", detcode, abcode, yield, time, hud, cart, p );
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "PropSelect", GetMessage( "stool_model" ), "naqbomb_model" ); // Category="",Models=self.Models
		Panel.AddControl( "TextBox", GetMessage( "naq_bomb_menu_02" ), "naqbomb_detonationCode" ); // Description = GetMessage("naq_stool_menu_code")
		Panel.AddControl( "TextBox", GetMessage( "naq_bomb_menu_02a" ), "naqbomb_abortCode" ); // Description = GetMessage("naq_stool_menu_abort")
		Panel.NumSlider( GetMessage( "naq_stool_menu_y" ), "naqbomb_yield", 10, 100, 0 );
		Panel.NumSlider( GetMessage( "naq_stool_menu_d" ), "naqbomb_chargeTime", 10, 300, 0 );
		Panel.CheckBox( GetMessage( "naq_stool_menu_h" ), "naqbomb_hud" );
		Panel.AddControl( "SetToolTip", GetMessage( "naq_stool_menu_h_d" ), "naqbomb_hud" ); // :SetToolTip(...) of that CheckBox
		Panel.CheckBox( GetMessage( "naq_stool_menu_c" ), "naqbomb_cart" );
		Panel.AddControl( "SetToolTip", GetMessage( "naq_stool_menu_c_d" ), "naqbomb_cart" ); // :SetToolTip(...) of that CheckBox
		Panel.CheckBox( GetMessage( "stool_autoweld" ), "naqbomb_autoweld" );
		Panel.AddControl( "SetToolTip", GetMessage( "naq_stool_menu_a_d" ), "naqbomb_autoweld" ); // :SetToolTip(...) of that CheckBox
	}

	// TOOL:Register();
}
