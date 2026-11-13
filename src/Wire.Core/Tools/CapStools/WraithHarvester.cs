using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.BatchC;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/wraith_harvester.lua (Wraith Harvester for GarrysMod10, Copyright (C) 2007 Catdaemon).
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class WraithHarvesterTool : StargateBaseTool
{
	public override string ToolName => "wraith_harvester";
	protected override string EntityClass => "wraith_harvester"; // TOOL.Entity.Class

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	readonly string name = Msg( "stool_harvester" ); // TOOL.Name
	public override string DisplayName => name;

	// CliebtConVars (the model is the default for the GhostPreview: file.Exists decides which)
	readonly IReadOnlyDictionary<string, string> clientConVar;
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// Holds modles for a selection in the tooltab (TOOL.List = "StargateHarvesterModels")
	readonly IReadOnlyDictionary<string, ToolModel> models;
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	// Information about the SENT to spawn
	public override IReadOnlyList<string> EntityKeys => new[] { "spit", "suck", "always_down", "model" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 1; // TOOL.Entity.Limit: Spawnlimit

	// Add the topic texts, you see in the upper left corner
	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = Msg( "stool_wraith_harvester_spawner" ),
		["desc"] = Msg( "stool_wraith_harvester_create" ),
		["0"] = Msg( "stool_wraith_harvester_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = Msg( "stool_wraith_harvester_undone" ),
		["Cleanup"] = Msg( "stool_wraith_harvester_cleanup" ),
		["Cleaned"] = Msg( "stool_wraith_harvester_cleaned" ),
		["SBoxLimit"] = Msg( "stool_wraith_harvester_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public WraithHarvesterTool()
	{
		var cv = new Dictionary<string, string>
		{
			["spit"] = KEY_PAD_1.ToString(),
			["suck"] = KEY_PAD_0.ToString(),
			["always_down"] = "0",
			["autolink"] = "1",
			["autoweld"] = "1",
		};
		// The default model for the GhostPreview
		if ( FileExists( "models/props_c17/pottery03a.mdl" ) ) cv["model"] = "models/props_c17/pottery03a.mdl";
		else cv["model"] = "models/props_c17/lampshade001a.mdl";
		clientConVar = cv;

		var m = new Dictionary<string, ToolModel>();
		if ( FileExists( "models/props_c17/pottery03a.mdl" ) ) m["models/props_c17/pottery03a.mdl"] = new();
		if ( FileExists( "models/props_c17/pottery05a.mdl" ) ) m["models/props_c17/pottery05a.mdl"] = new();
		m["models/combine_helicopter/helicopter_bomb01.mdl"] = new();
		m["models/props_junk/popcan01a.mdl"] = new();
		m["models/props_c17/lampshade001a.mdl"] = new();
		m["models/props_junk/metalbucket02a.mdl"] = new();
		m["models/props_junk/sawblade001a.mdl"] = new();
		m["models/props_trainstation/trainstation_clock001.mdl"] = new();
		models = m;
	}

	//################# Numpad shoot bindings - Only for the server
	static WraithHarvesterTool()
	{
		Numpad.Register( "HarvSuckOn", ( p, e ) =>
		{
			if ( !e.IsValid ) return false;
			EntityGap.Call( e, "AcceptInput", "on" ); // e:AcceptInput("on"); I need to keep this for compatibility reasons, when someone has Catdaemons original SENT installed
			return true;
		} );
		Numpad.Register( "HarvSuckOff", ( p, e ) =>
		{
			if ( !e.IsValid ) return false;
			EntityGap.Call( e, "AcceptInput", "off" ); // e:AcceptInput("off"); I need to keep this for compatibility reasons, when someone has Catdaemons original SENT installed
			return true;
		} );
		Numpad.Register( "HarvSpit", ( p, e ) =>
		{
			if ( !e.IsValid ) return false;
			EntityGap.Call( e, "Spit" ); // e:Spit();
			return true;
		} );
	}

	//################# LeftClick Toolaction @aVoN
	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;
		var always_down = GetClientNumber( "always_down" );
		// Update!
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			EntityGap.SetNWBool( t.Entity, "always_down", tobool( always_down ) ); // t.Entity:SetNetworkedBool("always_down",util.tobool(always_down));
			// THIS FUNCTIONS SAVES THE MODIFIED KEYS TO THE SENT, SO THEY ARE AVAILABLE WHEN COPIED WITH DUPLICATOR!
			EntityGap.Call( t.Entity, "UpdateKeys", null, null, always_down, null ); // t.Entity:UpdateKeys(_,_,always_down,_);
			return true;
		}
		if ( !CheckLimit() ) return false;
		var p = GetOwner();
		var suck = GetClientNumber( "suck" );
		var spit = GetClientNumber( "spit" );
		var model = GetClientInfo( "model" );
		//######## Spawn SENT
		var e = SpawnSENT( p, t, suck, spit, always_down, model );
		if ( tobool( GetClientNumber( "autolink" ) ) )
		{
			AutoLink( e, t.Entity ); // Link to that energy system, if valid
		}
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
		// (p,e,suck,spit,always_down,model)
		var model = ArgStr( args, 3 ) ?? ClientConVar["model"]; // Failsafe for older saves by the Duplicator - model selection just have been recently added
		e.SetModel( model );
	}

	//################# The PostEntitySpawn function is called after a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var suck = ArgNum( args, 0 );
		var spit = ArgNum( args, 1 );
		var always_down = ArgNum( args, 2 );
		var model = ArgStr( args, 3 );
		// For some reasons, Catdaemons harvester seems to switch suck an spit, even when it's in the same order saved with adv dupe
		// Lets correct this here (no model KV given means, it's from Catdaemon)
		if ( model == null )
		{
			var old_suck = suck;
			suck = spit;
			spit = old_suck;
		}
		if ( suck != null )
		{
			Numpad.OnDown( Env, p, suck.Value, "HarvSuckOn", e );
			Numpad.OnUp( Env, p, suck.Value, "HarvSuckOff", e );
		}
		if ( spit != null )
		{
			Numpad.OnDown( Env, p, spit.Value, "HarvSpit", e );
		}
		EntityGap.SetNWBool( e, "always_down", tobool( always_down ?? 0 ) ); // e:SetNWBool("always_down",util.tobool(always_down));
	}

	//################# Controlpanel @aVoN
	public override void ControlsPanel( ToolPanel Panel )
	{
		// {ButtonSize=22,Label=...,Command="wraith_harvester_suck",Label2=...,Command2="wraith_harvester_spit"}
		Panel.AddControl( "Numpad", Msg( "stool_wraith_harvester_suck" ), "wraith_harvester_suck" );
		Panel.AddControl( "Numpad", Msg( "stool_wraith_harvester_spit" ), "wraith_harvester_spit" );
		Panel.AddControl( "PropSelect", Msg( "stool_model" ), "wraith_harvester_model" ); // {Label=...,ConVar="wraith_harvester_model",Category="",Models=self.Models}
		Panel.CheckBox( Msg( "stool_wraith_harvester_beam" ), "wraith_harvester_always_down" );
		Panel.CheckBox( Msg( "stool_autoweld" ), "wraith_harvester_autoweld" );
		if ( CapStoolGaps.HasResourceDistribution ) // StarGate.HasResourceDistribution
		{
			Panel.CheckBox( Msg( "stool_autolink" ), "wraith_harvester_autolink" ); // :SetToolTip(stool_autolink_desc)
		}
	}
}
