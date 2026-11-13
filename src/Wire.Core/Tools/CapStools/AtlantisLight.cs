using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/atlantis_light.lua (Shield Spawner for GarrysMod10, Copyright (C) 2007 aVoN).
/// if (StarGate.CheckModule("base")) is the module gate of the tool loader.
/// </summary>
public sealed class AtlantisLightTool : StargateBaseTool
{
	public override string ToolName => "atlantis_light";
	protected override string EntityClass => "atlantis_light";

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	readonly string name = SGLanguage.GetMessage( "stool_light" );
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["autoweld"] = "1",
		["brightness"] = CapStoolGaps.Cfg( "atlantis_light", "max_brightness", 5.0 ).ToString( System.Globalization.CultureInfo.InvariantCulture ),
		["size"] = CapStoolGaps.Cfg( "atlantis_light", "max_size", 400.0 ).ToString( System.Globalization.CultureInfo.InvariantCulture ),
		["r"] = "255",
		["g"] = "255",
		["b"] = "255",
		// The default model for the GhostPreview
		["model"] = "models/Madman07/wall_decoration/decoration1.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// TOOL.List = "StargateAtlantisLights"; -- The listname of garrys "List" Module we use for models
	static readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/Madman07/wall_decoration/decoration1.mdl"] = new(), // Thanks micropro for this model!
		["models/Madman07/wall_decoration/decoration2.mdl"] = new(),
		["models/Madman07/wall_decoration/decoration3.mdl"] = new(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	// Information about the SENT to spawn
	public override IReadOnlyList<string> EntityKeys => new[] { "brightness", "model", "r", "g", "b", "size" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 10; // A person generally can spawn 1 shield

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_atlantis_light_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_atlantis_light_create" ),
		["0"] = SGLanguage.GetMessage( "stool_atlantis_light_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_atlantis_light_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_atlantis_light_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_atlantis_light_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_atlantis_light_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	// GAP: CapAtlantisLight has no SetLightColour / SetBrightness / SetLightSize / UpdateKeys. They stand for the ENT functions of
	// atlantis_light.lua and go through IToolEnv.Setup with the named values (the device Setup of the entity port).
	void SetLightColour( IGameEntity e, double r, double g, double b ) => Env.Setup( e, new Dictionary<string, object> { ["r"] = r, ["g"] = g, ["b"] = b } ); // e:SetLightColour(r,g,b)
	void SetBrightness( IGameEntity e, double brightness ) => Env.Setup( e, new Dictionary<string, object> { ["brightness"] = brightness } ); // e:SetBrightness(brightness)
	void SetLightSize( IGameEntity e, double size ) => Env.Setup( e, new Dictionary<string, object> { ["size"] = size } ); // e:SetLightSize(size)
	void UpdateKeys( IGameEntity e, double brightness, string model, double r, double g, double b, double size ) =>
		Env.Setup( e, new Dictionary<string, object> { ["brightness"] = brightness, ["model"] = model, ["r"] = r, ["g"] = g, ["b"] = b, ["size"] = size } ); // e:UpdateKeys(_,_,brightness,model,r,g,b,size)

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;
		var p = GetOwner();

		var model = GetClientInfo( "model" );
		var brightness = GetClientNumber( "brightness" );
		var size = GetClientNumber( "size" );
		var r = GetClientNumber( "r" );
		var g = GetClientNumber( "g" );
		var b = GetClientNumber( "b" );

		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			SetLightColour( t.Entity, r, g, b );
			SetBrightness( t.Entity, brightness );
			SetLightSize( t.Entity, size );
			// THIS FUNCTIONS SAVES THE MODIFIED KEYS TO THE SENT, SO THEY ARE AVAILABLE WHEN COPIED WITH DUPLICATOR!
			UpdateKeys( t.Entity, brightness, model, r, g, b, size );
			return true;
		}

		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, brightness, model, r, g, b, size );
		//######## Spawn SENT

		//######## Weld things?
		var c = Weld( e, t.Entity, util.tobool( GetClientNumber( "autoweld" ) ) );
		//######## Cleanup and undo register
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	// The PreEntitySpawn function is called before a SENT got spawned. Either by the duplicator or with the stool.
	public override void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var model = (string)args[1]!; // (p,e,brightness,model,r,g,b,size)
		e.SetModel( model );
	}

	// The PostEntitySpawn function is called after a SENT got spawned. Either by the duplicator or with the stool.
	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var brightness = System.Convert.ToDouble( args[0] );
		var r = System.Convert.ToDouble( args[2] );
		var g = System.Convert.ToDouble( args[3] );
		var b = System.Convert.ToDouble( args[4] );
		var size = System.Convert.ToDouble( args[5] );

		SetBrightness( e, brightness );
		SetLightColour( e, r, g, b );
		SetLightSize( e, size );
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.NumSlider( SGLanguage.GetMessage( "stool_brightness" ), "atlantis_light_brightness", 1, CapStoolGaps.Cfg( "atlantis_light", "max_brightness", 5.0 ), 0 );
		Panel.NumSlider( SGLanguage.GetMessage( "stool_size" ), "atlantis_light_size", 10, CapStoolGaps.Cfg( "atlantis_light", "max_size", 1000.0 ), 0 );

		// {Label=..., Red="atlantis_light_r", Green="atlantis_light_g", Blue="atlantis_light_b", ShowAlpha=0, ShowHSV=1, ShowRGB=1, Multiplier=255}
		Panel.AddControl( "Color", SGLanguage.GetMessage( "stool_atlantis_light_colour" ), "atlantis_light_r,atlantis_light_g,atlantis_light_b" );
		Panel.AddControl( "PropSelect", SGLanguage.GetMessage( "stool_model" ), "atlantis_light_model" );
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "atlantis_light_autoweld" );
	}
}
