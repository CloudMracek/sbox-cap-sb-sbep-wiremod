using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.BatchC;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/stargate_cloaking.lua (Cloaking Spawner for GarrysMod10, Copyright (C) 2007 aVoN).
/// if (StarGate.CheckModule("base")) is the module gate of the tool loader.
/// </summary>
public sealed class StargateCloakingTool : StargateBaseTool
{
	public override string ToolName => "stargate_cloaking";
	protected override string EntityClass => "cloaking_generator"; // TOOL.Entity.Class

	public override string CapCategory => "Tech"; // TOOL.Category="Tech"
	readonly string name = Msg( "stool_cloak" ); // TOOL.Name
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autolink"] = "1",
		["autoweld"] = "1",
		["immunity"] = "0",
		["size"] = "1",
		["attached"] = "1",
		["toggle"] = KEY_PAD_2.ToString(),
		// The default model for the GhostPreview
		["model"] = "models/props_c17/clock01.mdl",
		["phase_shift"] = "0",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// Holds modles for a selection in the tooltab and allows individual Angle and Position offsets {Angle=Angle(1,2,3),Position=Vector(1,2,3} for the GhostPreview
	// TOOL.List = "StargateCloakModels"
	readonly IReadOnlyDictionary<string, ToolModel> models;
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	// Information about the SENT to spawn
	public override IReadOnlyList<string> EntityKeys => new[] { "toggle_cloak", "model", "size", "immunity", "phase_shift", "attached" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 1; // TOOL.Entity.Limit

	// Add the topic texts, you see in the upper left corner
	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = Msg( "stool_stargate_cloaking_spawner" ),
		["desc"] = Msg( "stool_stargate_cloaking_create" ),
		["0"] = Msg( "stool_stargate_cloaking_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = Msg( "stool_stargate_cloaking_undone" ),
		["Cleanup"] = Msg( "stool_stargate_cloaking_cleanup" ),
		["Cleaned"] = Msg( "stool_stargate_cloaking_cleaned" ),
		["SBoxLimit"] = Msg( "stool_stargate_cloaking_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public StargateCloakingTool()
	{
		var m = new Dictionary<string, ToolModel>();
		m["models/props_combine/weaponstripper.mdl"] = new( new Ang( -90, 0, 0 ), new Vec3( 15, 0, -60 ) );
		m["models/props_docks/dock01_cleat01a.mdl"] = new();
		m["models/props_junk/plasticbucket001a.mdl"] = new();
		m["models/props_junk/propanecanister001a.mdl"] = new();
		m["models/props_trainstation/trashcan_indoor001a.mdl"] = new();
		m["models/props_c17/clock01.mdl"] = new();
		if ( FileExists( "models/props_c17/pottery08a.mdl" ) ) m["models/props_c17/pottery08a.mdl"] = new();
		m["models/props_combine/breenclock.mdl"] = new();
		m["models/props_combine/breenglobe.mdl"] = new();
		m["models/props_interiors/pot01a.mdl"] = new();
		m["models/props_junk/metal_paintcan001a.mdl"] = new();
		m["models/props_junk/popcan01a.mdl"] = new();
		models = m;
	}

	//################# Numpad bindings
	static StargateCloakingTool()
	{
		Numpad.Register( "ToggleCloaking", ( p, e ) =>
		{
			if ( !e.IsValid ) return false;
			if ( EntityGap.CallBool( e, "Enabled" ) ) // e:Enabled()
			{
				EntityGap.Call( e, "Status", false ); // e:Status(false);
			}
			else
			{
				EntityGap.Call( e, "Status", true ); // e:Status(true);
			}
			return true;
		} );
	}

	//################# LeftClick Toolaction @aVoN
	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;
		var p = GetOwner();
		var toggle = GetClientNumber( "toggle" );
		var model = GetClientInfo( "model" );
		var size = GetClientNumber( "size" );
		var immunity = GetClientNumber( "immunity" );
		var phase_shift = GetClientNumber( "phase_shift" );
		var attached = tobool( GetClientNumber( "attached" ) );
		//######## Spawn SENT
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			EntityGap.Call( t.Entity, "SetSize", size ); // t.Entity:SetSize(size);
			Fields.Set( t.Entity, "CloakAttached", attached ); // t.Entity.CloakAttached = util.tobool(attached);
			Fields.Set( t.Entity, "ImmuneOwner", false ); // t.Entity.ImmuneOwner = false;
			Fields.Set( t.Entity, "PhaseShifting", tobool( phase_shift ) ); // t.Entity.PhaseShifting = util.tobool(phase_shift);
			if ( tobool( immunity ) )
			{
				Fields.Set( t.Entity, "ImmuneOwner", true ); // t.Entity.ImmuneOwner = true;
			}
			// Make changes take effect immediately, when shield is turned on
			if ( EntityGap.CallBool( t.Entity, "Enabled" ) ) // t.Entity:Enabled()
			{
				EntityGap.Call( t.Entity, "Status", false, true ); // t.Entity:Status(false,true);
				var e = t.Entity;
				Env.World.Timers.Simple( 0.3, () => // timer.Simple(0.3, ...)
				{
					if ( e != null && e.IsValid )
					{
						EntityGap.Call( e, "Status", true, true ); // e:Status(true,true);
					}
				} );
			}
			// THIS FUNCTIONS SAVES THE MODIFIED KEYS TO THE SENT, SO THEY ARE AVAILABLE WHEN COPIED WITH DUPLICATOR!
			EntityGap.Call( t.Entity, "UpdateKeys", null, null, size, immunity, phase_shift, attached ); // t.Entity:UpdateKeys(_,_,size,immunity,phase_shift,attached);
			return true;
		}
		if ( !CheckLimit() ) return false;
		var e2 = SpawnSENT( p, t, toggle, model, size, immunity, phase_shift, attached );
		if ( tobool( GetClientNumber( "autolink" ) ) )
		{
			AutoLink( e2, t.Entity ); // Link to that energy system, if valid
		}
		//######## Weld things?
		var c = Weld( e2, t.Entity, tobool( GetClientNumber( "autoweld" ) ) );
		//######## Cleanup and undo register
		AddUndo( p, e2, c );
		AddCleanup( p, c, e2 );
		return true;
	}

	//################# The PreEntitySpawn function is called before a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		// (p,e,toggle,model,size,immunity,phase_shift,attached)
		e.SetModel( ArgStr( args, 1 ) ?? "" ); // e:SetModel(model);
	}

	//################# The PostEntitySpawn function is called after a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var toggle = ArgNum( args, 0 );
		var size = ArgNum( args, 2 );
		var immunity = ArgNum( args, 3 );
		var phase_shift = ArgNum( args, 4 );
		var attached = ArgBool( args, 5 );
		if ( tobool( immunity ?? 0 ) ) // util.tobool(nil) is false
		{
			Fields.Set( e, "ImmuneOwner", true ); // e.ImmuneOwner = true;
		}
		if ( attached == null )
		{
			Fields.Set( e, "CloakAttached", true ); // e.CloakAttached = true;
		}
		else
		{
			Fields.Set( e, "CloakAttached", attached ); // e.CloakAttached = attached;
		}
		Fields.Set( e, "PhaseShifting", tobool( phase_shift ?? 0 ) ); // e.PhaseShifting = util.tobool(phase_shift);
		EntityGap.Call( e, "SetSize", size ?? 80 ); // e:SetSize(size or 80);
		if ( toggle != null )
		{
			Numpad.OnDown( Env, p, toggle.Value, "ToggleCloaking", e );
		}
	}

	//################# Controlpanel @aVoN
	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "Slider", Msg( "stool_size" ), "stargate_cloaking_size" ); // {Label=...,Type="Integer",Min=1,Max=1000,Command="stargate_cloaking_size"}
		Panel.AddControl( "Label", Msg( "stool_stargate_cloaking_note" ), "" ); // {Text=...}
		Panel.AddControl( "Numpad", Msg( "stool_toggle" ), "stargate_cloaking_toggle" ); // {ButtonSize=22,Label=...,Command="stargate_cloaking_toggle"}
		Panel.AddControl( "PropSelect", Msg( "stool_model" ), "stargate_cloaking_model" ); // {Label=...,ConVar="stargate_cloaking_model",Category="",Models=self.Models}
		Panel.CheckBox( Msg( "stool_stargate_cloaking_ow" ), "stargate_cloaking_immunity" ); // :SetToolTip(stool_stargate_cloaking_ow_desc)
		Panel.CheckBox( Msg( "stool_stargate_cloaking_nc" ), "stargate_cloaking_phase_shift" ); // :SetToolTip(stool_stargate_cloaking_nc_desc)
		Panel.CheckBox( Msg( "stool_stargate_cloaking_ca" ), "stargate_cloaking_attached" ); // :SetToolTip(stool_stargate_cloaking_ca_desc)
		Panel.CheckBox( Msg( "stool_autoweld" ), "stargate_cloaking_autoweld" );
		if ( CapStoolGaps.HasResourceDistribution ) // StarGate.HasResourceDistribution
		{
			Panel.CheckBox( Msg( "stool_autolink" ), "stargate_cloaking_autolink" ); // :SetToolTip(stool_autolink_desc)
		}
	}
}
