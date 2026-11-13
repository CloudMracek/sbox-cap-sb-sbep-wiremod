using System;
using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Tools;

/// <summary>
/// lua/weapons/gmod_tool/stools/stargate_shield.lua (Shield Spawner for GarrysMod10, aVoN): the shield generator stool.
/// Client only parts (language.Add, the control panel) are the members <see cref="Topic"/>, <see cref="Language"/> and <see cref="ControlsPanel"/>.
/// </summary>
public sealed class StargateShieldTool : StargateBaseTool
{
	const int KEY_PAD_2 = 39;

	//################# Header
	public override string ToolName => "stargate_shield";
	public override string DisplayName => SGLanguage.GetMessage( "stool_shield" ); // TOOL.Name
	// TOOL.Category="Tech" (CapCategory)

	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["autolink"] = "1",
		["autoweld"] = "1",
		["immunity"] = "0",
		["size"] = "100",
		["toggle"] = KEY_PAD_2.ToString(),
		["strength"] = "0",
		["bubble"] = "1",
		["containment"] = "0",
		["passing_draw"] = "0",
		["anti_noclip"] = "0",
		["r"] = "255",
		["g"] = "255",
		["b"] = "255",
		// The default model for the GhostPreview
		["model"] = "models/micropro/shield_gen.mdl",
	};

	/// <summary>TOOL.MaximumShieldSize: a person generally can spawn 1 shield.</summary>
	public double MaximumShieldSize => GmodWorld.CurrentOrNull != null ? StarGateCfg.Get( "shield", "max_size", 2048.0 ) : 2048.0;

	/// <summary>
	/// TOOL.List = "StargateShieldModels": holds models for a selection in the tooltab and allows individual Angle and Position offsets
	/// {Angle=Angle(1,2,3),Position=Vector(1,2,3)} for the GhostPreview.
	/// </summary>
	protected override IReadOnlyDictionary<string, ModelOffset> Models
	{
		get
		{
			var l = new Dictionary<string, ModelOffset>();
			l["models/micropro/shield_gen.mdl"] = new(); // Thanks micropro for this model!
			l["models/props_combine/weaponstripper.mdl"] = new( new Ang( -90, 0, 0 ), new Vec3( 15, 0, -60 ) );
			l["models/props_docks/dock01_cleat01a.mdl"] = new();
			l["models/props_junk/plasticbucket001a.mdl"] = new();
			l["models/props_junk/propanecanister001a.mdl"] = new();
			l["models/props_trainstation/trashcan_indoor001a.mdl"] = new();
			l["models/props_c17/clock01.mdl"] = new();
			if ( Env is IToolEnvStargate sg ? sg.FileExists( "models/props_c17/pottery08a.mdl" ) : true ) // file.Exists("models/props_c17/pottery08a.mdl","GAME")
				l["models/props_c17/pottery08a.mdl"] = new();
			l["models/props_combine/breenclock.mdl"] = new();
			l["models/props_combine/breenglobe.mdl"] = new();
			l["models/props_junk/metal_paintcan001a.mdl"] = new();
			l["models/props_junk/popcan01a.mdl"] = new();
			return l;
		}
	}

	// Information about the SENT to spawn
	protected override string EntityClass => "shield_generator"; // TOOL.Entity.Class
	// These keys will get saved from the duplicator
	protected override IReadOnlyList<string> EntityKeys => new[] { "toggle_shield", "model", "size", "immunity", "strength_multiplier", "r", "g", "b", "bubble", "containment", "passing_draw", "Strength", "anti_noclip" };
	public override int MaxDefault => 1; // TOOL.Entity.Limit: a person generally can spawn 1 shield

	// Add the topic texts, you see in the upper left corner
	protected override IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>
	{
		["name"] = SGLanguage.GetMessage( "stool_stargate_shield_spawner" ),
		["desc"] = SGLanguage.GetMessage( "stool_stargate_shield_create" ),
		["0"] = SGLanguage.GetMessage( "stool_stargate_shield_desc" ),
	};
	protected override IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>
	{
		["Undone"] = SGLanguage.GetMessage( "stool_stargate_shield_undone" ),
		["Cleanup"] = SGLanguage.GetMessage( "stool_stargate_shield_cleanup" ),
		["Cleaned"] = SGLanguage.GetMessage( "stool_stargate_shield_cleaned" ),
		["SBoxLimit"] = SGLanguage.GetMessage( "stool_stargate_shield_limit" ),
	};

	static StargateShieldTool()
	{
		//################# Numpad bindings
		numpad.Register( "ToggleShield", ( p, e ) =>
		{
			if ( e is not ShieldGeneratorHandle { IsValid: true } h ) return;
			if ( h.Enabled() )
				h.Status( false );
			else
				h.Status( true );
		} );
	}

	//################# Code

	//################# LeftClick Toolaction @aVoN
	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end: the client prediction is the host's
		var p = Owner;
		var toggle = Num( "toggle" );
		var model = Info( "model" );
		var size = Num( "size" );
		var immunity = Num( "immunity" );
		var strength = Num( "strength" );
		var bubble = Num( "bubble" );
		// Due to compatibility issues with Gmod2007, we need to divide by 255
		var r = Num( "r" ) / 255;
		var g = Num( "g" ) / 255;
		var b = Num( "b" ) / 255;
		var containment = Num( "containment" );
		var passing_draw = Num( "passing_draw" );
		var anti_noclip = Num( "anti_noclip" );
		//######## Spawn SENT
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			var ent = new ShieldGeneratorHandle( Env, t.Entity );
			ent.SetSize( size );
			ent.ImmuneOwner = false;
			if ( tobool( immunity ) )
			{
				ent.ImmuneOwner = true;
			}
			ent.DrawBubble = false;
			if ( tobool( bubble ) )
			{
				ent.DrawBubble = true;
			}
			ent.SetMultiplier( strength );
			ent.SetShieldColor( r, g, b );
			ent.PassingDraw = tobool( passing_draw );
			ent.AntiNoclip = tobool( anti_noclip );
			ent.Containment = tobool( containment );
			// Make changes take effect immediately, when shield is turned on
			if ( ent.Enabled() )
			{
				ent.Status( false, true );
				var e2 = ent;
				Env.World.Timers.Simple( 0.1, () => // timer.Simple(0.1, ...)
				{
					if ( e2 != null && e2.IsValid )
					{
						e2.Status( true, true );
					}
				} );
			}
			// THIS FUNCTIONS SAVES THE MODIFIED KEYS TO THE SENT, SO THEY ARE AVAILABLE WHEN COPIED WITH DUPLICATOR!
			ent.UpdateKeys( EntityKeys, null, null, size, immunity, strength, r, g, b, bubble, containment, passing_draw, 0.0, anti_noclip );
			return true;
		}
		if ( !CheckLimit() ) return false;
		var e = SpawnSENT( p, t, toggle, model, size, immunity, strength, r, g, b, bubble, containment, passing_draw, 0.0, anti_noclip );
		if ( tobool( Num( "autolink" ) ) )
		{
			AutoLink( e, t.Entity ); // Link to that energy system, if valid
		}
		//######## Weld things?
		var c = Weld( e, t.Entity, tobool( Num( "autoweld" ) ) );
		//######## Cleanup and undo register
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		return true;
	}

	//################# The PreEntitySpawn function is called before a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	protected override void PreEntitySpawn( IGamePlayer p, SentSpawn e, object?[] args )
	{
		var model = (string)args[1]!; // (p,e,toggle,model,size,immunity,strength_multiplier,r,g,b,bubble,containment,passing_draw,Strength,anti_noclip)
		e.SetModel( model );
	}

	//################# The PostEntitySpawn function is called after a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	protected override void PostEntitySpawn( IGamePlayer p, IGameEntity ge, object?[] args )
	{
		object? toggle = args[0], size = args[2], immunity = args[3], strength_multiplier = args[4], r = args[5], g = args[6], b = args[7];
		object? bubble = args[8], containment = args[9], passing_draw = args[10], Strength = args[11], anti_noclip = args[12];
		var e = new ShieldGeneratorHandle( Env, ge );
		e.ImmuneOwner = tobool( immunity );
		e.DrawBubble = tobool( bubble );
		e.PassingDraw = tobool( passing_draw );
		e.Containment = tobool( containment );
		e.SetSize( size as double? ?? 80 );
		e.SetMultiplier( strength_multiplier as double? );
		e.AntiNoclip = tobool( anti_noclip );
		if ( toggle != null )
		{
			numpad.OnDown( Env.World, p, (double)toggle, "ToggleShield", e );
		}
		var num = Strength is double sd ? sd : Strength is string ss ? Lua.ToNumber( ss ) : (double?)null; // tonumber(Strength)
		if ( Strength != null && num != null )
		{
			e.Strength = num.Value;
		}
		e.SetShieldColor( r as double?, g as double?, b as double? );
	}

	//################# Controlpanel @aVoN
	protected override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "ComboBox", new()
		{
			["Text"] = "Presets",
			["MenuButton"] = 1,
			["Folder"] = "stargate_shield",
			["Options"] = new Dictionary<string, object?>
			{
				["Default"] = GetDefaultSettings(),
				["Goa'uld"] = new Dictionary<string, object?> { ["stargate_shield_r"] = 255, ["stargate_shield_g"] = 128, ["stargate_shield_b"] = 59 },
				["Asgard"] = new Dictionary<string, object?> { ["stargate_shield_r"] = 170, ["stargate_shield_g"] = 189, ["stargate_shield_b"] = 255 },
				["Alteran"] = new Dictionary<string, object?> { ["stargate_shield_r"] = 124, ["stargate_shield_g"] = 255, ["stargate_shield_b"] = 189 },
			},
			["CVars"] = GetSettingsNames(),
		} );
		Panel.NumSlider( SGLanguage.GetMessage( "stool_size" ), "stargate_shield_size", 100, MaximumShieldSize, 0 );
		Panel.NumSlider( SGLanguage.GetMessage( "stool_stargate_shield_str" ), "stargate_shield_strength", -5, 5, 2 ).SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_str_desc" ) );
		Panel.AddControl( "Numpad", new()
		{
			["ButtonSize"] = 22,
			["Label"] = SGLanguage.GetMessage( "stool_toggle" ),
			["Command"] = "stargate_shield_toggle",
		} );
		Panel.AddControl( "Color", new()
		{
			["Label"] = SGLanguage.GetMessage( "stool_stargate_shield_str_color" ),
			["Red"] = "stargate_shield_r",
			["Green"] = "stargate_shield_g",
			["Blue"] = "stargate_shield_b",
			["ShowAlpha"] = 0,
			["ShowHSV"] = 1,
			["ShowRGB"] = 1,
			["Multiplier"] = 255,
		} );
		Panel.AddControl( "PropSelect", new() { ["Label"] = SGLanguage.GetMessage( "stool_model" ), ["ConVar"] = "stargate_shield_model", ["Category"] = "", ["Models"] = Models } );
		Panel.CheckBox( SGLanguage.GetMessage( "stool_immunity" ), "stargate_shield_immunity" ).SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_imm" ) );
		Panel.CheckBox( SGLanguage.GetMessage( "stool_stargate_shield_db" ), "stargate_shield_bubble" ).SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_db_desc" ) );
		Panel.CheckBox( SGLanguage.GetMessage( "stool_stargate_shield_se" ), "stargate_shield_passing_draw" ).SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_se_desc" ) );
		if ( GmodWorld.CurrentOrNull == null || StarGateCfg.Get( "shield", "allow_containment", true ) )
		{
			Panel.CheckBox( SGLanguage.GetMessage( "stool_stargate_shield_co" ), "stargate_shield_containment" ).SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_co_desc" ) );
		}
		Panel.CheckBox( SGLanguage.GetMessage( "stool_stargate_shield_an" ), "stargate_shield_anti_noclip" ).SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_an_desc" ) );
		Panel.CheckBox( SGLanguage.GetMessage( "stool_autoweld" ), "stargate_shield_autoweld" );
		if ( Wire.Gmod.StarGate.HasResourceDistribution )
		{
			Panel.CheckBox( SGLanguage.GetMessage( "stool_autolink" ), "stargate_shield_autolink" ).SetToolTip( SGLanguage.GetMessage( "stool_autolink_desc" ) );
		}
	}
}
