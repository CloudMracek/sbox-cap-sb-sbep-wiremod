using System;
using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.CapStoolShimB;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/stargate_dhd.lua
/// Shield Spawner for GarrysMod10 (header of the Lua file; the tool spawns the mobile DHD)
/// Copyright (C) 2007  aVoN
/// </summary>
public sealed class StargateDhdTool : StargateBaseTool
{
	//################# Header
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base") or SGLanguage==nil or SGLanguage.GetMessage==nil) then return end
	// include("weapons/gmod_tool/stargate_base_tool.lua");
	public override string ToolName => "stargate_dhd";
	// TOOL.Category="Tech";
	public override string CapCategory => "Tech";
	// TOOL.Name=SGLanguage.GetMessage("stool_mdhd");
	public override string DisplayName => GetMessage( "stool_mdhd" );

	//TOOL.ClientConVar["autolink"] = 1; -- No lifesupport added yet
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["toggle"] = KEY_PAD_6.ToString(),
		// The default model for the GhostPreview
		["model"] = "models/props_c17/clock01.mdl",
	};
	// Holds modles for a selection in the tooltab and allows individual Angle and Position offsets {Angle=Angle(1,2,3),Position=Vector(1,2,3} for the GhostPreview
	// TOOL.List = "MobileDHDModels"; -- The listname of garrys "List" Module we use for models
	static readonly Dictionary<string, ToolModel> list_MobileDHDModels = new()
	{
		["models/props_docks/dock01_cleat01a.mdl"] = new ToolModel(),
		["models/props_junk/plasticbucket001a.mdl"] = new ToolModel(),
		["models/props_junk/propanecanister001a.mdl"] = new ToolModel(),
		["models/props_c17/clock01.mdl"] = new ToolModel(),
		["models/props_combine/breenclock.mdl"] = new ToolModel(),
		["models/props_combine/breenglobe.mdl"] = new ToolModel(),
		["models/props_interiors/pot01a.mdl"] = new ToolModel(),
		["models/props_junk/metal_paintcan001a.mdl"] = new ToolModel(),
		["models/props_junk/popcan01a.mdl"] = new ToolModel(),
		["models/props_c17/computer01_keyboard.mdl"] = new ToolModel(),
		["models/props_lab/keypad.mdl"] = new ToolModel( new Ang( -90, 0, 0 ), new Vec3( -5, 0, 0 ) ),
		["models/props_combine/breenconsole.mdl"] = new ToolModel( new Ang( 0, 90, 0 ) ),
		["models/zsdaniel/atlantis-dhd/dhd.mdl"] = new ToolModel(),
		//list.Set(TOOL.List,"models/micropro/atlantisdhd/atlantis_dhd.mdl",{});
		["models/iziraider/kinoremote/w_kinoremote.mdl"] = new ToolModel(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => list_MobileDHDModels;

	// Information about the SENT to spawn
	// TOOL.Entity.Class = "mobile_dhd";
	protected override string EntityClass => "mobile_dhd";
	// TOOL.Entity.Keys = {"toggle","model"}; -- These keys will get saved from the duplicator
	public override IReadOnlyList<string> EntityKeys => new[] { "toggle", "model" };
	// TOOL.Entity.Limit = 3; -- A person generally can spawn 1 mobile dhd
	public override int MaxDefault => 3;

	// Add the topic texts, you see in the upper left corner
	public override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = GetMessage( "stool_stargate_dhd_spawner" ),
		["desc"] = GetMessage( "stool_stargate_dhd_create" ),
		["0"] = GetMessage( "stool_stargate_dhd_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = GetMessage( "stool_stargate_dhd_undone" ),
		["Cleanup"] = GetMessage( "stool_stargate_dhd_cleanup" ),
		["Cleaned"] = GetMessage( "stool_stargate_dhd_cleaned" ),
		["SBoxLimit"] = GetMessage( "stool_stargate_dhd_limit" ),
	};
	//################# Code

	//################# LeftClick Toolaction @aVoN
	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;  -- server side only
		var p = GetOwner();
		var toggle = GetClientNumber( "toggle" );
		var model = GetClientInfo( "model" );
		//######## Spawn SENT
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			return true; // We have nothing to update a mobile DHD
		}
		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, toggle, model );
		/* -- No life support added yet
		if(util.tobool(self:GetClientNumber("autolink"))) then
			self:AutoLink(e,t.Entity); -- Link to that energy system, if valid
		end
		*/
		//######## Weld things?
		var c = Weld( e, t.Entity, tobool( GetClientNumber( "autoweld" ) ) );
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
		/*Panel:AddControl("ComboBox",{
			Label="Presets",
			MenuButton=1,
			Folder="stargate_dhd",
			Options={
				Default=self:GetDefaultSettings(),
			},
			CVars=self:GetSettingsNames(),
		});*/
		Panel.AddControl( "Numpad", GetMessage( "stool_toggle" ), "stargate_dhd_toggle" ); // ButtonSize=22
		Panel.AddControl( "PropSelect", GetMessage( "stool_model" ), "stargate_dhd_model" ); // Category="",Models=self.Models
		Panel.CheckBox( GetMessage( "stool_autoweld" ), "stargate_dhd_autoweld" );
		/* -- No LifeSupport added yet
		if(StarGate.HasResourceDistribution) then
			Panel:CheckBox(SGLanguage.GetMessage("stool_autolink"),"stargate_dhd_autolink"):SetToolTip(SGLanguage.GetMessage("stool_autolink_desc"));
		end
		*/
	}

	//################# Numpad bindings
	// if SERVER then
	static StargateDhdTool()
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
