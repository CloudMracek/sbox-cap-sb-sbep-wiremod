using System;
using System.Collections;
using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/supergate_dhd.lua
/// DHD Supergate
/// Copyright (C) 2011 Assasin21
/// </summary>
public sealed class SupergateDhdTool : StargateBaseTool
{
	//################# Header
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");
	public override string ToolName => "supergate_dhd";
	// TOOL.Category="Tech";
	public override string CapCategory => "Tech";
	// TOOL.Name=SGLanguage.GetMessage("stool_sdhd");
	public override string DisplayName => GetMessage( "stool_sdhd" );

	//TOOL.ClientConVar["autolink"] = 1; -- No lifesupport added yet
	//TOOL.ClientConVar["autoweld"] = 1;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["toggle"] = KEY_PAD_8.ToString(),
		// The default model for the GhostPreview
		["model"] = "models/Madman07/supergate_dhd/supergate_dhd.mdl",
	};
	// Holds modles for a selection in the tooltab and allows individual Angle and Position offsets {Angle=Angle(1,2,3),Position=Vector(1,2,3} for the GhostPreview

	// Information about the SENT to spawn
	// TOOL.Entity.Class = "supergate_dhd";
	protected override string EntityClass => "supergate_dhd";
	// TOOL.Entity.Keys = {"toggle","model"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "toggle", "model" };
	// TOOL.Entity.Limit = 2;
	public override int MaxDefault => 2;

	// Add the topic texts, you see in the upper left corner
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_supergate_dhd_spawner" ),
		["desc"] = GetMessage( "stool_supergate_dhd_create" ),
		["0"] = GetMessage( "stool_supergate_dhd_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_supergate_dhd_undone" ),
		["Cleanup"] = GetMessage( "stool_supergate_dhd_cleanup" ),
		["Cleaned"] = GetMessage( "stool_supergate_dhd_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_supergate_dhd_limit" ),
	};
	//################# Code
	// TOOL.Seg = Angle(0,0,0);  -- (assigned a segment entity by LeftClick)
	public object? Seg = new Ang( 0, 0, 0 );

	/// <summary>t.Entity.Segments[1] (Lua arrays start at 1).</summary>
	static IGameEntity? FirstSegment( IGameEntity? gate )
	{
		if ( gate == null ) return null;
		return EntGet( gate, "Segments" ) is IList { Count: > 0 } l ? l[0] as IGameEntity : null;
	}

	//################# LeftClick Toolaction @aVoN
	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;  -- server side only
		var p = GetOwner();
		var toggle = GetClientNumber( "toggle" );
		var model = GetClientInfo( "model" );
		IGameEntity? seg;
		foreach ( var v in FindByClass( Env, "supergate_dhd" ) )
		{
			if ( v.GetParent() != null )
			{
				if ( ReferenceEquals( v.GetParent(), t.Entity ) )
				{
					SendLuaAddNotify( Env, "stool_supergate_dhd_exs", NOTIFY_ERROR, 5, "buttons/button2.wav" );
					return false;
				}
			}
		}
		if ( t.Entity != null && t.Entity.ClassName == "stargate_supergate" )
		{
			seg = FirstSegment( t.Entity );
			Seg = seg;
		}
		else
		{
			// Lua: `return` and the next line `p:SendLua(...)` form ONE statement (return explist): the notification is sent, then the function returns.
			SendLuaAddNotify( Env, "stool_supergate_dhd_err", NOTIFY_ERROR, 5, "buttons/button2.wav" );
			return false;
		}
		//######## Spawn SENT
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			return true;
		}
		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, toggle, model );
		if ( e is not { IsValid: true } ) return false;
		seg = FirstSegment( t.Entity );
		if ( seg == null ) return false; // Lua: seg:GetAngles() on nil raises an error and the click ends here
		e.SetAngles( seg.GetAngles() + new Ang( 90, 0, 0 ) );
		e.SetPos( seg.GetPos() + seg.GetUp() * 66.2 + seg.GetForward() * 23.8 );
		e.SetParent( t.Entity );
		//######## Weld things?
		var c = Weld( e, t.Entity, true );
		//######## Cleanup and undo register
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	//################# The PreEntitySpawn function is called before a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = ArgStr( args, 1 );
		e.SetModel( model ?? "" );
	}

	//################# The PostEntitySpawn function is called after a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var toggle = ArgNum( args, 0 ) ?? 0;
		if ( ArgTrue( args, 0 ) )
		{
			numpad.OnDown( Env, p, toggle, "ToggleDHDMenu", e );
		}
	}

	//################# Controlpanel @aVoN
	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "Numpad", GetMessage( "stool_toggle" ), "supergate_dhd_toggle" ); // ButtonSize=22
	}

	//################# Numpad bindings
	// if SERVER then
	static SupergateDhdTool()
	{
		numpad.Register( "ToggleDHDMenu",
			( p, e ) =>
			{
				if ( !e.IsValid ) return null;
				EntCall( e, "OpenMenu", p );
				return null;
			} );
	}
	// end

	//################# Register Stargate hooks. Needs to be called after all functions are loaded!
	// TOOL:Register();
}
