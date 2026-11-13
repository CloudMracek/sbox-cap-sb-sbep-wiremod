using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/goauld_iris.lua
/// Goauld Iris
/// Copyright (C) 2010  Madman07
/// </summary>
public sealed class GoauldIrisTool : StargateBaseTool
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");

	public override string ToolName => "goauld_iris";
	// TOOL.Category="Tech";
	public override string CapCategory => "Tech";
	// TOOL.Name=SGLanguage.GetMessage("stool_giris");
	public override string DisplayName => GetMessage( "stool_giris" );
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["toggle"] = KEY_PAD_2.ToString(),
		["activate"] = KEY_B.ToString(),
		["deactivate"] = KEY_C.ToString(),
	};

	// TOOL.Entity.Class = "goauld_iris";
	protected override string EntityClass => "goauld_iris";
	// TOOL.Entity.Keys = {"toggle","activate","deactivate","IsActivated"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "toggle", "activate", "deactivate", "IsActivated" };
	// TOOL.Entity.Limit = 5;
	public override int MaxDefault => 5;
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_goauld_iris_spawner" ),
		["desc"] = GetMessage( "stool_goauld_iris_create" ),
		["0"] = GetMessage( "stool_goauld_iris_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_goauld_iris_undone" ),
		["Cleanup"] = GetMessage( "stool_goauld_iris_cleanup" ),
		["Cleaned"] = GetMessage( "stool_goauld_iris_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_goauld_iris_limit" ),
	};

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;  -- server side only
		var p = GetOwner();
		var toggle = GetClientNumber( "toggle" );
		var activate = GetClientNumber( "activate" );
		var deactivate = GetClientNumber( "deactivate" );
		if ( t.Entity is not { IsValid: true } || !IsStargate( Env, t.Entity ) )
		{
			SendLuaAddNotify( Env, "stool_stargate_iris_err", NOTIFY_ERROR, 5, "buttons/button2.wav" );
			return false;
		}
		if ( IsSupergate( t.Entity ) || t.Entity.ClassName == "stargate_orlin" )
		{
			SendLuaAddNotify( Env, "stool_stargate_iris_err2", NOTIFY_ERROR, 5, "buttons/button2.wav" );
			return false;
		}
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			return true;
		}
		if ( EntTrue( t.Entity, "GateSpawnerSpawned" ) && !CFGGet( "gatespawner", "spawn_iris", true ) )
		{
			SendLuaAddNotify( Env, "stool_stargate_iris_err3", NOTIFY_ERROR, 5, "buttons/button2.wav" );
			return false;
		}
		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, toggle, activate, deactivate );
		if ( e is not { IsValid: true } ) return false;
		// local stargate = false;  -- unused in the Lua
		if ( t.Entity is { IsValid: true } && IsStargate( Env, t.Entity ) )
		{
			foreach ( var v in FindInSphere( Env, t.Entity.GetPos(), 10 ) )
			{
				if ( IsIris( v ) && !ReferenceEquals( v, e ) )
				{
					if ( EntTrue( v, "GateSpawnerSpawned" ) )
					{
						e.Remove();
						SendLuaAddNotify( Env, "iris_gatespawner", NOTIFY_ERROR, 5, "buttons/button2.wav" );
						return false;
					}
					else
					{
						v.Remove(); // Remove old, existing iri's (replace them with this new one)
					}
				}
			}
		}
		EntSet( e, "GateLink", t.Entity );
		if ( EntTrue( t.Entity, "GateSpawnerSpawned" ) )
		{
			SendLuaAddNotify( Env, "iris_protection", NOTIFY_GENERIC, 5, "buttons/button9.wav" );
			EntCall( e, "IrisProtection" );
		}
		e.SetPos( t.Entity.GetPos() );
		e.SetAngles( t.Entity.GetAngles() );
		EntSet( e, "NextAction", GmodWorld.CurrentOrNull?.CurTime ?? 0 ); // e.NextAction = CurTime()
		if ( !EntTrue( e, "IsActivated" ) )
		{
			EntCall( e, "Toggle", true );
		}
		var c = Weld( e, t.Entity, true );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var toggle = ArgNum( args, 0 ) ?? 0; var activate = ArgNum( args, 1 ) ?? 0; var deactivate = ArgNum( args, 2 ) ?? 0;
		var IsActivated = ArgTrue( args, 3 );
		if ( ArgTrue( args, 0 ) )
		{
			numpad.OnDown( Env, p, toggle, "ToggleIris", e );
		}
		if ( ArgTrue( args, 1 ) )
		{
			numpad.OnDown( Env, p, activate, "ActivateIris", e );
		}
		if ( ArgTrue( args, 2 ) )
		{
			numpad.OnDown( Env, p, deactivate, "DeActivateIris", e );
		}
		if ( (IsActivated && !EntTrue( e, "IsActivated" )) || (!IsActivated && EntTrue( e, "IsActivated" )) )
		{
			EntCall( e, "Toggle" );
		}
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "Numpad", GetMessage( "stool_toggle" ), "goauld_iris_toggle" ); // ButtonSize=22
		Panel.AddControl( "Numpad", GetMessage( "stool_activate" ), "goauld_iris_activate" ); // ButtonSize=22
		Panel.AddControl( "Numpad.Label2", GetMessage( "stool_deactivate" ), "goauld_iris_deactivate" ); // Label2, Command2 of the same Numpad control
	}

	// if SERVER then
	static GoauldIrisTool()
	{
		numpad.Register( "ToggleIris",
			( p, e ) =>
			{
				if ( !e.IsValid ) return null;
				EntCall( e, "Toggle" );
				return null;
			} );
		numpad.Register( "ActivateIris",
			( p, e ) =>
			{
				if ( !e.IsValid ) return null;
				if ( !EntTrue( e, "IsActivated" ) ) EntCall( e, "Toggle" );
				return null;
			} );
		numpad.Register( "DeActivateIris",
			( p, e ) =>
			{
				if ( !e.IsValid ) return null;
				if ( EntTrue( e, "IsActivated" ) ) EntCall( e, "Toggle" );
				return null;
			} );
	}
	// end

	// TOOL:Register();
}
