using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/stargate_iris.lua
/// Iris Spawn Tool for GarrysMod10
/// Copyright (C) 2007  aVoN
/// </summary>
public sealed class StargateIrisTool : StargateBaseTool
{
	//################# Header
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");
	public override string ToolName => "stargate_iris";
	// TOOL.Category="Tech";
	public override string CapCategory => "Tech";
	// TOOL.Name=SGLanguage.GetMessage("stool_iris");
	public override string DisplayName => GetMessage( "stool_iris" );

	//TOOL.ClientConVar["autolink"] = 1;
	//TOOL.ClientConVar["autoweld"] = 1;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["toggle"] = KEY_PAD_2.ToString(),
		["activate"] = KEY_B.ToString(),
		["deactivate"] = KEY_C.ToString(),
		// The default model for the GhostPreview
		["model"] = "models/zup/Stargate/iris.mdl",
	};
	// Add your entity class to this, to stop drawing the GhostPreview on this
	public override IReadOnlyList<string> GhostExceptions => new[] { "stargate_atlantis", "stargate_sg1", "stargate_tollan", "stargate_infinity", "stargate_universe", "stargate_ori" };
	// Holds modles for a selection in the tooltab and allows individual Angle and Position offsets {Angle=Angle(1,2,3),Position=Vector(1,2,3} for the GhostPreview
	// TOOL.List = "StargateIrisModels"; -- The listname of garrys "List" Module we use for models
	static readonly Dictionary<string, ToolModel> list_StargateIrisModels = BuildModels();
	static Dictionary<string, ToolModel> BuildModels()
	{
		var list = new Dictionary<string, ToolModel>();
		list["models/zup/stargate/iris.mdl"] = new ToolModel();
		list["models/zup/stargate/sga_shield.mdl"] = new ToolModel(); // I hexed the Eventhorizon model to use a new material
		if ( FileExists( "models/cos/Stargate/iris.mdl" ) )
		{
			list["models/cos/stargate/iris.mdl"] = new ToolModel();
		}
		return list;
	}
	public override IReadOnlyDictionary<string, ToolModel> Models => list_StargateIrisModels;

	// Information about the SENT to spawn
	// TOOL.Entity.Class = "stargate_iris";
	protected override string EntityClass => "stargate_iris";
	// TOOL.Entity.Keys = {"model","toogle","activate","deactivate","IsActivated"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "model", "toogle", "activate", "deactivate", "IsActivated" };
	// TOOL.Entity.Limit = 10;
	public override int MaxDefault => 10;

	// Add the topic texts, you see in the upper left corner
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_stargate_iris_spawner" ),
		["desc"] = GetMessage( "stool_stargate_iris_create" ),
		["0"] = GetMessage( "stool_stargate_iris_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_stargate_iris_undone" ),
		["Cleanup"] = GetMessage( "stool_stargate_iris_cleanup" ),
		["Cleaned"] = GetMessage( "stool_stargate_iris_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_stargate_iris_limit" ),
	};
	//################# Code

	//################# LeftClick Toolaction @aVoN
	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		if ( t.Entity != null && t.Entity.ClassName == EntityClass ) return false;
		// if(CLIENT) then return true end;  -- server side only
		if ( !CheckLimit() ) return false;
		var p = GetOwner();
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
		if ( EntTrue( t.Entity, "GateSpawnerSpawned" ) && !CFGGet( "gatespawner", "spawn_iris", true ) )
		{
			SendLuaAddNotify( Env, "stool_stargate_iris_err3", NOTIFY_ERROR, 5, "buttons/button2.wav" );
			return false;
		}
		//######## Spawn SENT
		var toggle = GetClientNumber( "toggle" );
		var activate = GetClientNumber( "activate" );
		var deactivate = GetClientNumber( "deactivate" );
		var model = GetClientInfo( "model" );
		var e = SpawnSENT( p, t, model, toggle, activate, deactivate );
		if ( e is not { IsValid: true } ) return false;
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
			e.SetPos( t.Entity.GetPos() + t.Entity.GetForward() * 0.4 ); // A little offset, or you can see the EH through iris/shield (ugly!)
			e.SetAngles( t.Entity.GetAngles() );
		}
		EntSet( e, "GateLink", t.Entity );
		if ( EntTrue( t.Entity, "GateSpawnerSpawned" ) )
		{
			SendLuaAddNotify( Env, "iris_protection", NOTIFY_GENERIC, 5, "buttons/button9.wav" );
			EntCall( e, "IrisProtection" );
		}
		EntCall( e, "Toggle", true ); // Always spawn an iris/shield closed! (true means close no matter if we have not enough energy)
		/*
		if(util.tobool(self:GetClientNumber("autolink"))) then
			self:AutoLink(e,t.Entity); -- Link to that energy system, if valid
		end
		*/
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
		var model = ArgStr( args, 0 );
		e.SetModel( model ?? "" );
	}

	//################# The PostEntitySpawn function is called after a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var toggle = ArgNum( args, 1 ) ?? 0; var activate = ArgNum( args, 2 ) ?? 0; var deactivate = ArgNum( args, 3 ) ?? 0;
		var IsActivated = ArgTrue( args, 4 );
		if ( !e.IsValid ) return;
		if ( ArgTrue( args, 1 ) )
		{
			numpad.OnDown( Env, p, toggle, "ToggleIris", e );
		}
		if ( ArgTrue( args, 2 ) )
		{
			numpad.OnDown( Env, p, activate, "ActivateIris", e );
		}
		if ( ArgTrue( args, 3 ) )
		{
			numpad.OnDown( Env, p, deactivate, "DeActivateIris", e );
		}
		if ( (IsActivated && !EntTrue( e, "IsActivated" )) || (!IsActivated && EntTrue( e, "IsActivated" )) )
		{
			EntCall( e, "Toggle" );
		}
	}

	//################# Controlpanel @aVoN
	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "Numpad", GetMessage( "stool_toggle" ), "stargate_iris_toggle" ); // ButtonSize=22
		Panel.AddControl( "Numpad", GetMessage( "stool_activate" ), "stargate_iris_activate" ); // ButtonSize=22
		Panel.AddControl( "Numpad.Label2", GetMessage( "stool_deactivate" ), "stargate_iris_deactivate" ); // Label2, Command2 of the same Numpad control
		Panel.AddControl( "PropSelect", GetMessage( "stool_model" ), "stargate_iris_model" ); // Category="",Models=self.Models
		Panel.CheckBox( GetMessage( "stool_autoweld" ), "stargate_iris_autoweld" );
		/*
		if(StarGate.HasResourceDistribution) then
			Panel:CheckBox(SGLanguage.GetMessage("stool_autolink"),"stargate_iris_autolink"):SetToolTip(SGLanguage.GetMessage("stool_autolink_desc"));
		end
		*/
	}

	//################# Numpad bindings
	// if SERVER then
	static StargateIrisTool()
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

	//################# Register Stargate hooks. Needs to be called after all functions are loaded!
	// TOOL:Register();
}
