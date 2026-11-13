using System.Collections.Generic;
using System.Text.RegularExpressions;
using Wire.Entities;
using static Wire.Tools.CapStools.BatchC;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/staff_weapon.lua.
/// if (StarGate.CheckModule("entweapon")) is the module gate of the tool loader.
/// </summary>
public sealed class StaffWeaponTool : StargateBaseTool
{
	public override string ToolName => "staff_weapon";
	protected override string EntityClass => "staff_weapon_glider"; // TOOL.Entity.Class

	public override string CapCategory => "Weapons"; // TOOL.Category="Weapons";
	readonly string name = Msg( "stool_staff" ); // TOOL.Name
	public override string DisplayName => name;

	// The keys for the numpad. 1 is shoot, 2 is explode all current shots
	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["shoot"] = KEY_PAD_0.ToString(),
		["explode"] = KEY_PAD_1.ToString(),
		["autolink"] = "1",
		["autoweld"] = "1",
		["shaft"] = "1",
		["explosion"] = "1",
		["explosion_colorize"] = "0",
		["r"] = "255",
		["g"] = "200",
		["b"] = "120",
		["add_cannon_velocity"] = "0",
		// The default model for the GhostPreview
		["model"] = "models/votekick/s_turret.mdl",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// Holds modles for a selection in the tooltab and allows individual Angle and Position offsets {Angle=Angle(1,2,3),Position=Vector(1,2,3} for the GhostPreview
	// TOOL.List = "StaffWeaponModels"
	readonly IReadOnlyDictionary<string, ToolModel> models;
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	// Information about the SENT to spawn
	public override IReadOnlyList<string> EntityKeys => new[] { "shoot", "explode", "model", "r", "g", "b", "shaft", "explosion", "explosion_colorize", "add_cannon_velocity" }; // These keys will get saved from the duplicator
	public override int MaxDefault => 2; // TOOL.Entity.Limit

	// Add the topic texts, you see in the upper left corner
	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = Msg( "stool_staff_weapon_spawner" ),
		["desc"] = Msg( "stool_staff_weapon_create" ),
		["0"] = Msg( "stool_staff_weapon_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = Msg( "stool_staff_weapon_undone" ),
		["Cleanup"] = Msg( "stool_staff_weapon_cleanup" ),
		["Cleaned"] = Msg( "stool_staff_weapon_cleaned" ),
		["SBoxLimit"] = Msg( "stool_staff_weapon_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public StaffWeaponTool()
	{
		var m = new Dictionary<string, ToolModel>();
		m["models/votekick/s_turret.mdl"] = new();
		m["models/props_combine/combine_binocular01.mdl"] = new( new Ang( 180, 0, 0 ) );
		m["models/props_c17/furnitureboiler001a.mdl"] = new();
		m["models/props_c17/canister_propane01a.mdl"] = new();
		m["models/props_c17/canister01a.mdl"] = new();
		m["models/props_c17/canister02a.mdl"] = new();
		m["models/combine_helicopter/helicopter_bomb01.mdl"] = new();
		m["models/props_junk/propane_tank001a.mdl"] = new();
		m["models/props_junk/propanecanister001a.mdl"] = new();
		m["models/props_trainstation/trashcan_indoor001b.mdl"] = new();
		m["models/props_wasteland/buoy01.mdl"] = new();
		if ( FileExists( "models/props_c17/pottery05a.mdl" ) ) m["models/props_c17/pottery05a.mdl"] = new();
		m["models/props_junk/popcan01a.mdl"] = new();
		models = m;
	}

	//################# Numpad shoot bindings - Only for the server
	static StaffWeaponTool()
	{
		Numpad.Register( "StaffOn", ( p, e ) =>
		{
			if ( !e.IsValid ) return false;
			EntityGap.Call( e, "TriggerInput", "Fire", 1.0 ); // e:TriggerInput("Fire",1);
			return true;
		} );
		Numpad.Register( "StaffOff", ( p, e ) =>
		{
			if ( !e.IsValid ) return false;
			EntityGap.Call( e, "TriggerInput", "Fire", 0.0 ); // e:TriggerInput("Fire",0);
			return true;
		} );
		Numpad.Register( "StaffExplode", ( p, e ) =>
		{
			if ( !e.IsValid ) return false;
			EntityGap.Call( e, "ExplodeShots" ); // e:ExplodeShots();
			return true;
		} );
	}

	//################# LeftClick Toolaction @aVoN
	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end;
		var r = GetClientNumber( "r" );
		var g = GetClientNumber( "g" );
		var b = GetClientNumber( "b" );
		var shaft = GetClientNumber( "shaft" );
		var explosion = GetClientNumber( "explosion" );
		var explosion_colorize = GetClientNumber( "explosion_colorize" );
		var add_cannon_velocity = GetClientNumber( "add_cannon_velocity" );
		if ( t.Entity != null && t.Entity.ClassName == EntityClass )
		{
			Fields.Set( t.Entity, "Color", new WireColor( r, g, b, 255 ) ); // t.Entity.Color = Color(r,g,b,255);
			EntityGap.SetNWBool( t.Entity, "shaft", tobool( shaft ) ); // t.Entity:SetNetworkedBool("shaft",util.tobool(shaft));
			Fields.Set( t.Entity, "DrawExplosion", tobool( explosion ) ); // t.Entity.DrawExplosion = util.tobool(explosion);
			Fields.Set( t.Entity, "ColorizeExplosion", tobool( explosion_colorize ) ); // t.Entity.ColorizeExplosion = util.tobool(explosion_colorize);
			Fields.Set( t.Entity, "AddCannonVelocity", tobool( add_cannon_velocity ) ); // t.Entity.AddCannonVelocity = util.tobool(add_cannon_velocity);
			// THIS FUNCTIONS SAVES THE MODIFIED KEYS TO THE SENT, SO THEY ARE AVAILABLE WHEN COPIED WITH DUPLICATOR!
			EntityGap.Call( t.Entity, "UpdateKeys", null, null, null, r, g, b, shaft, explosion, explosion_colorize, add_cannon_velocity ); // t.Entity:UpdateKeys(_,_,_,r,g,b,shaft,explosion,explosion_colorize,add_cannon_velocity);
			return true;
		}
		if ( !CheckLimit() ) return false;
		var p = GetOwner();
		var shoot = GetClientNumber( "shoot" );
		var explode = GetClientNumber( "explode" );
		var model = GetClientInfo( "model" );
		//######## Spawn SENT
		var e = SpawnSENT( p, t, shoot, explode, model, r, g, b, shaft, explosion, explosion_colorize, add_cannon_velocity );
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
		// (p,e,shoot,explode,model,r,g,b,shaft,explosion,explosion_colorize,add_cannon_velocity)
		var model = ArgStr( args, 2 ) ?? ClientConVar["model"];
		e.SetModel( model );
	}

	//################# The PostEntitySpawn function is called after a SENT got spawned. Either by the duplicator or with the stool.@aVoN
	public override void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args )
	{
		var shoot = ArgNum( args, 0 );
		var explode = ArgNum( args, 1 );
		var r = ArgNum( args, 3 );
		var g = ArgNum( args, 4 );
		var b = ArgNum( args, 5 );
		var explosion = ArgNum( args, 7 );
		if ( shoot != null )
		{
			Numpad.OnDown( Env, p, shoot.Value, "StaffOn", e );
			Numpad.OnUp( Env, p, shoot.Value, "StaffOff", e );
		}
		if ( explode != null )
		{
			Numpad.OnDown( Env, p, explode.Value, "StaffExplode", e );
		}
		if ( r != null && g != null && b != null )
		{
			Fields.Set( e, "Color", new WireColor( r.Value, g.Value, b.Value, 255 ) ); // e.Color = Color(r,g,b,255);
		}
		/*if(shaft) then
			e:SetNWBool("shaft",util.tobool(shaft));
		end
		e.DrawExplosion = true; */
		if ( explosion != null )
		{
			Fields.Set( e, "Explosion", tobool( explosion.Value ) ); // e.Explosion = util.tobool(explosion);
		}
		/*
		e.AddCannonVelocity = util.tobool(add_cannon_velocity);
		e.ColorizeExplosion = util.tobool(explosion_colorize);*/
		// Little workaround for that special model - It is turned upside down by 180, so we need to alter the shoot position and direction with "this"
		if ( Regex.IsMatch( e.GetModel(), "combine_binocular01.mdl" ) ) // e:GetModel():find("combine_binocular01.mdl") (a Lua pattern, "." is any character)
		{
			Fields.Set( e, "ShootDirection", -1.0 ); // e.ShootDirection = -1;
		}
	}

	/// <summary>
	/// The preset options of the ComboBox of ControlsPanel (Default is TOOL:GetDefaultSettings(): every ClientConVar as "staff_weapon_"..key).
	/// GAP: ToolPanel records no options, so the table is kept here as the Lua has it.
	/// </summary>
	public IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> Presets
	{
		get
		{
			var d = new Dictionary<string, double>();
			foreach ( var kv in ClientConVar ) if ( double.TryParse( kv.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n ) ) d[Mode + "_" + kv.Key] = n;
			return new Dictionary<string, IReadOnlyDictionary<string, double>>
			{
				["Default"] = d, // Default=self:GetDefaultSettings() (the model string is not a number, so it is left out here)
				["Goa'uld"] = new Dictionary<string, double> { ["staff_weapon_r"] = 255, ["staff_weapon_g"] = 128, ["staff_weapon_b"] = 0, ["staff_weapon_shaft"] = 1, ["staff_weapon_explosion"] = 1, ["staff_weapon_explosion_colorize"] = 0 },
				["Bird of Prey"] = new Dictionary<string, double> { ["staff_weapon_r"] = 0, ["staff_weapon_g"] = 255, ["staff_weapon_b"] = 100, ["staff_weapon_shaft"] = 1, ["staff_weapon_explosion"] = 1, ["staff_weapon_explosion_colorize"] = 1 },
				["Tuned Staff"] = new Dictionary<string, double> { ["staff_weapon_r"] = 255, ["staff_weapon_g"] = 114, ["staff_weapon_b"] = 72, ["staff_weapon_shaft"] = 1, ["staff_weapon_explosion"] = 1, ["staff_weapon_explosion_colorize"] = 1 },
				["Quantum Torpedo"] = new Dictionary<string, double> { ["staff_weapon_r"] = 108, ["staff_weapon_g"] = 255, ["staff_weapon_b"] = 228, ["staff_weapon_shaft"] = 0, ["staff_weapon_explosion"] = 0, ["staff_weapon_explosion_colorize"] = 0 },
			};
		}
	}

	//################# Controlpanel @aVoN
	public override void ControlsPanel( ToolPanel Panel )
	{
		// {Label="Presets",MenuButton=1,Folder="staff_weapon",Options=<see cref="Presets"/>,CVars=self:GetSettingsNames()}
		Panel.AddControl( "ComboBox", "Presets", "staff_weapon" );
		// {ButtonSize=22,Label=...,Command="staff_weapon_shoot",Label2=...,Command2="staff_weapon_explode"}
		Panel.AddControl( "Numpad", Msg( "stool_staff_weapon_shoot" ), "staff_weapon_shoot" );
		Panel.AddControl( "Numpad", Msg( "stool_staff_weapon_explode" ), "staff_weapon_explode" );
		// {Label=...,Red="staff_weapon_r",Green="staff_weapon_g",Blue="staff_weapon_b",ShowAlpha=0,ShowHSV=1,ShowRGB=1,Multiplier=255}
		Panel.AddControl( "Color", Msg( "stool_staff_weapon_color" ), "staff_weapon_r" );
		Panel.AddControl( "PropSelect", Msg( "stool_model" ), "staff_weapon_model" ); // {Label=...,ConVar="staff_weapon_model",Category="",Models=self.Models}
		//Panel:CheckBox("Add Cannon's Velocity","staff_weapon_add_cannon_velocity"):SetToolTip("This will add the velocity of the cannon to the shot");
		//Panel:CheckBox("Draw Shaft","staff_weapon_shaft");
		Panel.CheckBox( Msg( "stool_staff_weapon_explosion" ), "staff_weapon_explosion" );
		//Panel:CheckBox("Colorize Explosion","staff_weapon_explosion_colorize");
		Panel.CheckBox( Msg( "stool_autoweld" ), "staff_weapon_autoweld" );
		if ( CapStoolGaps.HasResourceDistribution ) // StarGate.HasResourceDistribution
		{
			Panel.CheckBox( Msg( "stool_autolink" ), "staff_weapon_autolink" ); // :SetToolTip(stool_autolink_desc)
		}
	}
}
