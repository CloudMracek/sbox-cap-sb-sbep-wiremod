using System;
using System.Collections.Generic;
using System.Globalization;
using Wire.Entities;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/wraith_bomb.lua
/// Naquada Bomb (header of the Lua file)
/// Copyright (C) 2010  Madman07, Stargate Extras
/// </summary>
public sealed class WraithBombTool : StargateBaseTool
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");

	public override string ToolName => "wraith_bomb";
	// TOOL.Category="Weapons";
	public override string CapCategory => "Weapons";
	// TOOL.Name=SGLanguage.GetMessage("stool_wh_bomb");
	public override string DisplayName => GetMessage( "stool_wh_bomb" );
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["power"] = "5",
		["yield"] = "500",
		["timer"] = "5",
		["model"] = "models/Assassin21/wraith_bomb/stunner_bomb.mdl",
		["autoweld"] = "0",
	};

	// TOOL.Entity.Class = "wraith_bomb";
	protected override string EntityClass => "wraith_bomb";
	// TOOL.Entity.Keys = {"model","power","yield", "timer","autoweld"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "model", "power", "yield", "timer", "autoweld" };
	// TOOL.Entity.Limit = 1;
	public override int MaxDefault => 1;
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_wraith_bomb_spawner" ),
		["desc"] = GetMessage( "stool_wraith_bomb_create" ),
		["0"] = GetMessage( "stool_wraith_bomb_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_wraith_bomb_undone" ),
		["Cleanup"] = GetMessage( "stool_wraith_bomb_cleanup" ),
		["Cleaned"] = GetMessage( "stool_wraith_bomb_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_wraith_bomb_limit" ),
	};

	/// <summary>tonumber(string): nil (0 here, the Lua would error later on the nil) for a string that is no number.</summary>
	static double tonumber( string s ) => double.TryParse( s, NumberStyles.Float, CultureInfo.InvariantCulture, out var n ) ? n : 0;

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;  -- server side only
		var p = GetOwner();
		if ( !CheckLimit() ) return false;

		var model = GetClientInfo( "model" );
		var power = tonumber( GetClientInfo( "power" ) );
		var time = GetClientNumber( "timer" );
		var yield = GetClientNumber( "yield" );
		var weld = tobool( GetClientNumber( "autoweld" ) ); // unused in the Lua

		if ( !p.IsAdmin() )
		{
			yield = Math.Clamp( yield, 100, 500 );
			time = Math.Clamp( time, 5, 60 );
			power = Math.Clamp( power, 5, 30 );
		}

		// autoweld is not a local of the Lua function (a global, nil): the last argument of the spawner is nil
		var e = SpawnSENT( p, t, model, power, time, yield, null );
		if ( e is not { IsValid: true } ) return false;
		EntSet( e, "Timer", time );
		EntSet( e, "Yield", yield );
		EntSet( e, "Power", power );

		var c = Weld( e, t.Entity, true );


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
		EntSet( e, "Timer", Arg( args, 2 ) );
		EntSet( e, "Yield", Arg( args, 3 ) );
		EntSet( e, "Power", Arg( args, 1 ) );
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.NumSlider( GetMessage( "stool_wraith_bomb_yield" ), "wraith_bomb_yield", 100, 1000, 0 );
		Panel.NumSlider( GetMessage( "stool_wraith_bomb_timer" ), "wraith_bomb_timer", 5, 60, 0 );
		Panel.NumSlider( GetMessage( "stool_wraith_bomb_power" ), "wraith_bomb_power", 5, 30, 0 );
		Panel.CheckBox( GetMessage( "stool_autoweld" ), "wraith_bomb_autoweld" );
		Panel.AddControl( "SetToolTip", "Autoweld", "wraith_bomb_autoweld" ); // :SetToolTip("Autoweld") of that CheckBox
	}

	// TOOL:Register();
}
