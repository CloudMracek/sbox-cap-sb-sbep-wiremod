using System;
using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.BatchC;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/gravitycontroller.lua.
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class GravityControllerTool : StargateBaseTool
{
	public override string ToolName => "gravitycontroller";
	protected override string EntityClass => "gravitycontroller"; // TOOL.Entity.Class

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	readonly string name = Msg( "stool_gravc" ); // TOOL.Name
	public override string DisplayName => name;

	public override int MaxDefault => 15; // TOOL.Entity.Limit = 15;
	public override bool CustomSpawnCode => true; // TOOL.CustomSpawnCode = true;

	// TOOL.AddToMenu = false; TOOL.Command=nil; TOOL.ConfigName=""; are the host's menu settings: the engine layer lists the stool itself

	/// <summary>TOOL.List = "GravControllerModels" (list.Set(TOOL.List, model, {})).</summary>
	public const string List = "GravControllerModels";
	readonly IReadOnlyDictionary<string, ToolModel> models = new Dictionary<string, ToolModel>
	{
		["models/props_docks/dock01_cleat01a.mdl"] = new(),
		["models/props_junk/plasticbucket001a.mdl"] = new(),
		["models/props_junk/propanecanister001a.mdl"] = new(),
		["models/props_wasteland/laundry_washer003.mdl"] = new(),
		["models/props_wasteland/laundry_washer001a.mdl"] = new(),
		["models/props_lab/huladoll.mdl"] = new(),
		["models/props_trainstation/trashcan_indoor001a.mdl"] = new(),
		["models/props_c17/clock01.mdl"] = new(),
		["models/props_phx/construct/metal_plate1.mdl"] = new(),
		["models/props_combine/breenclock.mdl"] = new(),
		["models/props_combine/breenglobe.mdl"] = new(),
		["models/props_interiors/pot01a.mdl"] = new(),
		["models/props_junk/metal_paintcan001a.mdl"] = new(),
		["models/props_junk/popcan01a.mdl"] = new(),
		["models/Cebt/sga_pwnode.mdl"] = new(),
	};
	public override IReadOnlyDictionary<string, ToolModel> Models => models;

	static readonly (string Name, string Sound)[] loopsounds =
	{
		("no sound", ""),
		("scanner", "npc/scanner/combat_scan_loop2.wav"),
		("heli rotor", "NPC_CombineGunship.RotorSound"),
		("energy shield", "ambient/machines/combine_shield_loop3.wav"),
		("dog idlemode", "npc/dog/dog_idlemode_loop1.wav"),
		("dropship", "npc/combine_gunship/dropship_engine_distant_loop1.wav"),
		("subway hall 1", "ambient/atmosphere/undercity_loop1.wav"),
		("subway hall 2", "ambient/atmosphere/underground_hall_loop1.wav"),
		("forcefield", "ambient/energy/force_field_loop1.wav"),
		("engine rotor", "npc/combine_gunship/engine_rotor_loop1.wav"),
	};
	/// <summary>The options of the sound ComboBox of UpdatePanel (GAP: ToolPanel records no options).</summary>
	public static IReadOnlyList<(string Name, string Sound)> LoopSounds => loopsounds;

	/// <summary>One convtable entry: {type, value}. Type 0 is a number, 1 a string (GetClientInfo), 2 a number that rebuilds the panel when it changes.</summary>
	public sealed class ConVal
	{
		public int Type;
		public object Value;
		public ConVal( int type, object value ) { Type = type; Value = value; }
		public double Num => Value is double d ? d : 0;
		public string Str => Value as string ?? "";
	}

	/// <summary>The convtable of the Lua: a module level table, so it is shared by every player's tool, as there.</summary>
	static readonly Dictionary<string, ConVal> convtable = new()
	{
		["iActivateKey"] = new( 0, 0.0 ),
		["fAirbrakeX"] = new( 0, 15.0 ),
		["fAirbrakeY"] = new( 0, 15.0 ),
		["fAirbrakeZ"] = new( 0, 15.0 ),
		["fBrakePercent"] = new( 0, 10.0 ),
		["sModel"] = new( 1, "models/props_c17/utilityconducter001.mdl" ),
		["sSound"] = new( 1, "ambient/atmosphere/underground_hall_loop1.wav" ),
		["bAngularBrake"] = new( 2, 0.0 ),
		["bGlobalBrake"] = new( 2, 1.0 ),
		["bDrawSprite"] = new( 0, 1.0 ),
		["bAlwaysBrake"] = new( 0, 0.0 ),
		["bBrakeOnly"] = new( 0, 0.0 ),
		["iKeyUp"] = new( 0, (double)KEY_PAD_6 ),
		["iKeyDown"] = new( 0, (double)KEY_PAD_3 ),
		["iKeyHover"] = new( 0, (double)KEY_PAD_0 ),
		["fHoverSpeed"] = new( 0, 1.0 ),
		["bSHHoverDesc"] = new( 2, 1.0 ),
		["bSHLocalDesc"] = new( 2, 1.0 ),
		["fAngBrakePerc"] = new( 0, 20.0 ),
		["fWeight"] = new( 0, 0.0 ),
		["bRelativeToGrnd"] = new( 2, 0.0 ),
		["fHeightAboveGrnd"] = new( 0, 30.0 ),
		["bSGAPowerNode"] = new( 2, 0.0 ),
		["bLiveGravity"] = new( 0, 0.0 ),
	};

	/// <summary>table.Copy(convtable).</summary>
	static Dictionary<string, ConVal> CopyTable( Dictionary<string, ConVal> t )
	{
		var c = new Dictionary<string, ConVal>();
		foreach ( var kv in t ) c[kv.Key] = new ConVal( kv.Value.Type, kv.Value.Value );
		return c;
	}

	// for s, v in pairs(convtable) do TOOL.ClientConVar[s]=v[2] end
	static IReadOnlyDictionary<string, string> BuildClientConVar()
	{
		var cv = new Dictionary<string, string>();
		foreach ( var kv in convtable )
		{
			cv[kv.Key] = kv.Value.Value is double d ? Wire.Lua.Num( d ) : kv.Value.Str;
		}
		return cv;
	}
	static readonly IReadOnlyDictionary<string, string> clientConVar = BuildClientConVar();
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// if (CLIENT) then language.Add('gravitycontroller', SGLanguage.GetMessage("stool_gravc")) ...
	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = Msg( "stool_gravitycontroller_spawner" ),
		["desc"] = Msg( "stool_gravitycontroller_create" ),
		["0"] = Msg( "stool_gravitycontroller_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = Msg( "stool_gravitycontroller_undone" ),
		["Cleanup"] = Msg( "stool_gravitycontroller_cleanup" ),
		["Cleaned"] = Msg( "stool_gravitycontroller_cleaned" ),
		["SBoxLimit"] = Msg( "stool_gravitycontroller_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	static readonly double[][] sgapowernd =
	{
		new double[] { 0, 0, 0 }, // (Lua index 0 does not exist; the table is 1 based)
		new double[] { -135, 0, 180 },
		new double[] { 68, 118, -60 },
		new double[] { 68, -118, 60 },
	};

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity != null && trace.Entity.IsPlayer() ) return false;
		// if(CLIENT) then return true end
		// if(!SERVER) then return false end
		if ( !CheckLimit() ) return false;
		var ply = GetOwner();
		var Pos = trace.HitPos;
		var Ang = SourceMath.VectorAngles( trace.HitNormal );
		Ang = Ang with { P = Ang.P + 90 }; // Ang.pitch = Ang.pitch+90
		var undo = new List<object>(); // undo.Create('gravitycontroller')
		var te = trace.Entity;
		if ( te is { IsValid: true } && convtable["bSGAPowerNode"].Num == 1 && Fields.Truthy( te, "IsStargate" ) && !Fields.Truthy( te, "IsSupergate" ) )
		{
			var GCTable = Fields.Get( te, "GCTable" ) as IGameEntity?[] ?? new IGameEntity?[4]; // trace.Entity.GCTable=trace.Entity.GCTable or {}
			Fields.Set( te, "GCTable", GCTable );
			for ( var i = 1; i <= 3; i++ )
			{
				if ( GCTable[i] == null || !GCTable[i]!.IsValid )
				{
					var ent = MakeGravitycontroller( ply, Ang, Pos, convtable );
					if ( ent is not { IsValid: true } ) return false; // if (not IsValid(ent)) then return end
					Env.SetPos( ent, te.GetPos() + te.GetUp() * sgapowernd[i][0] - te.GetRight() * sgapowernd[i][1] );
					var ang = te.GetAngles();
					ang = SourceMath.RotateAroundAxis( ang, te.GetUp(), 90 ); // ang:RotateAroundAxis(trace.Entity:GetUp(), 90)
					ang = SourceMath.RotateAroundAxis( ang, te.GetForward(), sgapowernd[i][2] ); // ang:RotateAroundAxis(trace.Entity:GetForward(), sgapowernd[i][3])
					ent.SetAngles( ang );
					GCTable[i] = ent; // trace.Entity.GCTable[i]=ent
					undo.Add( ent ); // undo.AddEntity(ent)
					// local const=constraint.Weld(ent, trace.Entity,0, trace.PhysicsBone, 0, systemmanager)
					var @const = Env.Weld( ent, te, (int)trace.PhysicsBone, false );
					var nocollide = Env.NoCollide( ent, te, (int)trace.PhysicsBone ); // constraint.NoCollide( ent, trace.Entity, 0, trace.PhysicsBone)
					if ( @const != null ) undo.Add( @const );
					if ( nocollide != null ) undo.Add( nocollide );
				}
			}
		}
		else
		{
			if ( te is { IsValid: true } && te.ClassName == "gravitycontroller" )
			{
				Fields.Set( te, "ConTable", CopyTable( convtable ) ); // trace.Entity.ConTable=table.Copy(convtable)
				if ( Fields.Get( te, "phys" ) == null )
				{
					Fields.Set( te, "phys", te.GetPhysicsObject() ); // trace.Entity.phys = trace.Entity:GetPhysicsObject()
				}
				var tphys = Fields.Get( te, "phys" ) as IGamePhysics;
				if ( tphys is { IsValid: true } && convtable["fWeight"].Num != 0 )
				{
					tphys.SetMass( Math.Clamp( convtable["fWeight"].Num, 1, 500 ) );
				}
				if ( Fields.Get( te, "Sound" ) != null ) // if trace.Entity.Sound then
				{
					// GAP: CSoundPatch (CreateSound / :Stop / :Play) is the engine layer's; EntityGap answers
					EntityGap.Call( te, "SoundStop" ); // trace.Entity.Sound:Stop()
					EntityGap.Call( te, "CreateSound", convtable["sSound"].Str ); // trace.Entity.Sound=CreateSound(trace.Entity, convtable["sSound"][2])
					if ( Fields.Truthy( te, "Active" ) ) // if trace.Entity.Active then
					{
						EntityGap.Call( te, "SoundPlay" ); // trace.Entity.Sound:Play()
					}
				}
				return true;
			}
			var ent = MakeGravitycontroller( ply, Ang, Pos, convtable );
			if ( ent is not { IsValid: true } ) return false; // if (not IsValid(ent)) then return end
			Env.SetPos( ent, trace.HitPos - trace.HitNormal * Env.ObbMins( ent ).Z );
			if ( te is { IsValid: true } )
			{
				var @const = Env.Weld( ent, te, (int)trace.PhysicsBone, false ); // constraint.Weld(ent, trace.Entity,0, trace.PhysicsBone, 0, systemmanager)
				var nocollide = Env.NoCollide( ent, te, (int)trace.PhysicsBone ); // constraint.NoCollide( ent, trace.Entity, 0, trace.PhysicsBone)
				if ( @const != null ) undo.Add( @const );
				if ( nocollide != null ) undo.Add( nocollide );
			}
			undo.Add( ent );
		}
		// undo.SetPlayer(ply); undo.Finish()
		Env.Undo( "gravitycontroller", undo );
		return true;
	}

	// if SERVER then
	//CreateConVar('sbox_maxgravitycontroller', 15)
	/// <summary>
	/// function MakeGravitycontroller(ply, Ang, Pos, tbl, Data); duplicator.RegisterEntityClass("gravitycontroller", MakeGravitycontroller, "Ang", "Pos", "tbl", "Data").
	/// Data keys: ConTable, GateSpawnerSpawned, GateSpawnerID.
	/// </summary>
	public IGameEntity? MakeGravitycontroller( IGamePlayer ply, Ang Ang, Vec3 Pos, Dictionary<string, ConVal>? tbl, IReadOnlyDictionary<string, object>? Data = null )
	{
		// if (game.SinglePlayer()) then ply = player.GetByID(1); end  -- GAP: the single player check is the host's; the tool's owner is that player
		if ( ply != null )
		{
			// StarGate_Group.Error / ShowError / "Carter Addon Pack - Unknown Error" and StarGate.NotSpawnable("gravitycontroller",ply,"tool") are the CanSpawn hook
			if ( !CanSpawn( "gravitycontroller", ply ) ) return null;

			// local PropLimit = GetConVar("sbox_maxgravitycontroller"):GetInt(); if ply:GetCount("gravitycontroller")+1 > PropLimit then
			if ( !Env.CheckLimit( "gravitycontroller" ) )
			{
				// ply:SendLua("GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_gravitycontroller_limit\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )")
				// GAP: surface.PlaySound("buttons/button2.wav") is the engine layer's; the notification goes through IToolEnv.Notify
				Env.Notify( Msg( "stool_gravitycontroller_limit" ), NOTIFY_ERROR, 5 );
				return null;
			}
		}

		Dictionary<string, ConVal>? conTable = null;
		if ( tbl != null && tbl.Count > 0 )
		{
			conTable = CopyTable( tbl ); // ent.ConTable=table.Copy(tbl)
		}
		else if ( Data != null && Data.TryGetValue( "ConTable", out var dct ) && dct is Dictionary<string, ConVal> dc )
		{
			conTable = dc; // ent.ConTable = Data.ConTable
			tbl = dc; // tbl = Data.ConTable;
		}

		// local ent=ents.Create('gravitycontroller'); ent:SetAngles(Ang); ent:SetPos(Pos); ent.ConTable before ent:Spawn()
		// (ConTable travels as a setting of MakeWireEnt, which spawns the entity: the entity class reads self.ConTable in Initialize)
		var settings = new Dictionary<string, object>();
		if ( conTable != null ) settings["ConTable"] = conTable;
		var model = conTable != null && conTable.TryGetValue( "sModel", out var sm ) ? sm.Str : convtable["sModel"].Str;
		var ent = Env.MakeWireEnt( "gravitycontroller", Pos, Ang, model, settings );
		if ( ent is not { IsValid: true } ) return null; // if !ent:IsValid() then return false end
		if ( conTable != null ) Fields.Set( ent, "ConTable", conTable );

		if ( Data != null && Data.TryGetValue( "GateSpawnerSpawned", out var gss ) && Truthy( gss ) && Data.TryGetValue( "GateSpawnerID", out var gsid ) && Truthy( gsid ) )
		{
			Fields.Set( ent, "GateSpawnerSpawned", true ); // ent.GateSpawnerSpawned = true;
			EntityGap.Call( ent, "SetNetworkedBool", "GateSpawnerSpawned", true ); // ent:SetNetworkedBool("GateSpawnerSpawned",true);
			Fields.Set( ent, "GateSpawnerID", gsid ); // ent.GateSpawnerID = Data.GateSpawnerID;
		}

		// ent:Spawn() happened in MakeWireEnt
		// if (IsValid(ply)) then ent:SetVar('Owner',ply); ply:AddCount('gravitycontroller', ent) end  -- the owner and the count are MakeWireEnt's

		// tbl[...] is nil for an empty tbl without Data: the Lua errors there, so does this
		var t = tbl!;
		// The numpad functions 'FireGravitycontroller', 'ToggleHoverMode', 'GoUp', 'GoDown', 'GoStop' are numpad.Register'ed by entities/gravitycontroller
		Numpad.OnDown( Env, ply!, t["iActivateKey"].Num, "FireGravitycontroller", ent );
		if ( t["bSGAPowerNode"].Num != 1 )
		{
			if ( t["fWeight"].Num > 1 )
			{
				ent.GetPhysicsObject()!.SetMass( t["fWeight"].Num );
			}
			Numpad.OnDown( Env, ply!, t["iKeyHover"].Num, "ToggleHoverMode", ent );
			Numpad.OnDown( Env, ply!, t["iKeyUp"].Num, "GoUp", ent );
			Numpad.OnDown( Env, ply!, t["iKeyDown"].Num, "GoDown", ent );
			Numpad.OnUp( Env, ply!, t["iKeyUp"].Num, "GoStop", ent );
			Numpad.OnUp( Env, ply!, t["iKeyDown"].Num, "GoStop", ent );
			var StartVector = ent.WorldToLocal( Pos - new Vec3( 0, 0, 1 ) );
			Fields.Set( ent, "StartVector", StartVector ); // ent.StartVector=ent:WorldToLocal(Pos-Vector(0,0,1))
			EntityGap.SetNetworkedVector( ent, "startvector", StartVector ); // ent:SetNetworkedVector("startvector", ent.StartVector)
		}
		else if ( ent.GetPhysicsObject() is { IsValid: true } sgp )
		{
			sgp.SetMass( 200 );
		}
		// table.Merge(ent:GetTable(), {Ang=Ang, Pos=Pos, ply=ply, tbl=tbl})
		Fields.Set( ent, "Ang", Ang );
		Fields.Set( ent, "Pos", Pos );
		Fields.Set( ent, "ply", ply );
		Fields.Set( ent, "tbl", tbl );
		return ent;
	}

	// if CLIENT then
	/// <summary>function TOOL.BuildCPanel(CPanel)</summary>
	public override void ControlsPanel( ToolPanel CPanel )
	{
		if ( CfgGet( "cap_disabled_tool", "gravitycontroller", 0 ) != 0 ) // StarGate.CFG:Get("cap_disabled_tool","gravitycontroller",false)
		{
			CPanel.Help( Msg( "stool_disabled_tool" ) );
			return;
		}
		CPanel.AddControl( "Label", Msg( "stool_gravitycontroller_wait" ), "" );
	}

	/// <summary>local function UpdatePanel(): rebuilds the panel from the convtable (the Think of the client calls it when a type 2 value changes).</summary>
	public ToolPanel UpdatePanel()
	{
		var CPanel = new ToolPanel(); // local CPanel = controlpanel.Get("gravitycontroller"); CPanel:Clear()

		if ( CfgGet( "cap_disabled_tool", "gravitycontroller", 0 ) != 0 )
		{
			CPanel.Help( Msg( "stool_disabled_tool" ) );
			return CPanel;
		}

		// if(StarGate.HasInternet) then SHelpButton "stools/#gravitycontroller" ... GAP: the help button is a Derma panel of the client

		//CPanel:AddHeader()
		//CPanel:AddDefaultControls()
		// {Label=stool_model,ConVar="gravitycontroller_sModel",Category="",Models=list.Get("GravControllerModels")}: see Models
		CPanel.AddControl( "PropSelect", Msg( "stool_model" ), "gravitycontroller_sModel" );
		CPanel.AddControl( "TextBox", Msg( "stool_gravitycontroller_mp" ), "gravitycontroller_sModel" ); // {MaxLength=300, Text="path_of_model.mdl"}
		// combo.Options[v[1]] = {gravitycontroller_sSound = v[2]}: see LoopSounds
		CPanel.AddControl( "Label", "", "" );
		CPanel.AddControl( "Label", Msg( "stool_gravitycontroller_so" ), "" );
		CPanel.AddControl( "ComboBox", Msg( "stool_gravitycontroller_so" ), "gravitycontroller_sSound" ); // {MenuButton=0, Folder="settings/gravitycontroller/"}
		CPanel.AddControl( "TextBox", Msg( "stool_gravitycontroller_sp" ), "gravitycontroller_sSound" ); // {MaxLength=300, Text="path_of_sound"}
		CPanel.AddControl( "Label", "", "" );
		CPanel.CheckBox( Msg( "stool_gravitycontroller_ds" ), "gravitycontroller_bDrawSprite" );
		if ( convtable["bSGAPowerNode"].Num != 1 )
		{
			CPanel.NumSlider( Msg( "stool_gravitycontroller_we" ), "gravitycontroller_fWeight", 0, 500, 2 ); // :SetToolTip(stool_gravitycontroller_we_desc)
			CPanel.AddControl( "Label", "", "" );
			CPanel.CheckBox( Msg( "stool_gravitycontroller_bo" ), "gravitycontroller_bBrakeOnly" );
			CPanel.CheckBox( Msg( "stool_gravitycontroller_ab" ), "gravitycontroller_bAlwaysBrake" );
			CPanel.CheckBox( Msg( "stool_gravitycontroller_ga" ), "gravitycontroller_bGlobalBrake" );
			if ( convtable["bGlobalBrake"].Num == 0 )
			{
				CPanel.NumSlider( Msg( "stool_gravitycontroller_bx" ), "gravitycontroller_fAirbrakeX", 0, 100, 2 );
				CPanel.NumSlider( Msg( "stool_gravitycontroller_by" ), "gravitycontroller_fAirbrakeY", 0, 100, 2 );
				CPanel.NumSlider( Msg( "stool_gravitycontroller_bz" ), "gravitycontroller_fAirbrakeZ", 0, 100, 2 );
			}
			else
			{
				CPanel.NumSlider( Msg( "stool_gravitycontroller_gb" ), "gravitycontroller_fBrakePercent", 0, 100, 2 );
			}
			CPanel.CheckBox( Msg( "stool_gravitycontroller_ant" ), "gravitycontroller_bAngularBrake" );
			if ( convtable["bAngularBrake"].Num == 1 )
			{
				CPanel.NumSlider( Msg( "stool_gravitycontroller_an" ), "gravitycontroller_fAngBrakePerc", 0, 100, 2 );
			}
			CPanel.AddControl( "Label", "", "" );
			// {ButtonSize="22", Label=stool_activate, Command="gravitycontroller_iActivateKey", Label2=stool_gravitycontroller_ho, Command2="gravitycontroller_iKeyHover"}
			CPanel.AddControl( "Numpad", Msg( "stool_activate" ), "gravitycontroller_iActivateKey" );
			CPanel.AddControl( "Numpad", Msg( "stool_gravitycontroller_ho" ), "gravitycontroller_iKeyHover" );
			if ( convtable["bRelativeToGrnd"].Num == 0 )
			{
				// {ButtonSize='22', Label=stool_gravitycontroller_hu, Command="gravitycontroller_iKeyUp", Label2=stool_gravitycontroller_hd, Command2="gravitycontroller_iKeyDown"}
				CPanel.AddControl( "Numpad", Msg( "stool_gravitycontroller_hu" ), "gravitycontroller_iKeyUp" );
				CPanel.AddControl( "Numpad", Msg( "stool_gravitycontroller_hd" ), "gravitycontroller_iKeyDown" );
			}
			CPanel.NumSlider( Msg( "stool_gravitycontroller_hs" ), "gravitycontroller_fHoverSpeed", 0.01, 10, 2 );
			CPanel.CheckBox( "Hover relative to ground", "gravitycontroller_bRelativeToGrnd" );
			if ( convtable["bRelativeToGrnd"].Num == 1 )
			{
				CPanel.NumSlider( Msg( "stool_gravitycontroller_ha" ), "gravitycontroller_fHeightAboveGrnd", 1, 100, 2 ); // :SetToolTip(stool_gravitycontroller_ha)
			}
			CPanel.AddControl( "Label", "", "" );
			CPanel.CheckBox( Msg( "stool_gravitycontroller_hmd" ), "gravitycontroller_bSHHoverDesc" );
			if ( convtable["bSHHoverDesc"].Num == 1 )
			{
				CPanel.AddControl( "Label", Msg( "stool_gravitycontroller_hmd_desc" ), "" );
			}
			CPanel.CheckBox( Msg( "stool_gravitycontroller_lbd" ), "gravitycontroller_bSHLocalDesc" );
			if ( convtable["bSHLocalDesc"].Num == 1 )
			{
				CPanel.AddControl( "Label", Msg( "stool_gravitycontroller_lbd_desc" ), "" );
			}
		}
		else
		{
			CPanel.AddControl( "Label", "", "" );
			CPanel.AddControl( "Numpad", Msg( "stool_activate" ), "gravitycontroller_iActivateKey" ); // {ButtonSize="22", Label=stool_activate, Command="gravitycontroller_iActivateKey"}
		}
		CPanel.CheckBox( Msg( "stool_gravitycontroller_sga" ), "gravitycontroller_bSGAPowerNode" );
		return CPanel;
	}

	//usermessage.Hook("UpdateGravControllerPanel", updatepanel)
	// client: local lastupdate=0; local firstupdate=true; local oldvtable=table.Copy(convtable)
	double clientLastUpdate = 0;
	bool firstupdate = true;
	Dictionary<string, ConVal> oldvtable = CopyTable( convtable );
	/// <summary>The panel UpdatePanel() built last (the host shows it).</summary>
	public ToolPanel? Panel { get; private set; }

	/// <summary>The convtable refresh both Thinks start with.</summary>
	void RefreshConvtable( ref double lastupdate )
	{
		var crt = CurTime( Env );
		if ( lastupdate < crt + 0.3 )
		{
			lastupdate = crt;
			foreach ( var kv in convtable )
			{
				var v = kv.Value;
				if ( v.Type == 1 )
				{
					v.Value = GetClientInfo( kv.Key );
				}
				else
				{
					v.Value = GetClientNumber( kv.Key );
				}
			}
		}
	}

	double lastupdate = 0; // local lastupdate=0 (SERVER)

	/// <summary>function TOOL:Think(): the client's (UpdatePanel) and the server's.</summary>
	public override void Think()
	{
		// CLIENT
		RefreshConvtable( ref clientLastUpdate );
		if ( firstupdate )
		{
			Panel = UpdatePanel();
			firstupdate = false;
		}
		foreach ( var kv in oldvtable )
		{
			if ( kv.Value.Type == 2 && !Equals( kv.Value.Value, convtable[kv.Key].Value ) )
			{
				Panel = UpdatePanel();
				oldvtable = CopyTable( convtable );
				break;
			}
		}
		// SERVER
		RefreshConvtable( ref lastupdate );
		// if (!self:GetClientInfo("sModel")) then return end
		// local model = self:GetClientInfo("sModel")
		// if (!self.GhostEntity || ... GetModel() != model) then self:MakeGhostEntity(model, Vector(0,0,0), Angle(0,0,0)) end
		// self:UpdateSpawnGhost(self.GhostEntity, self:GetOwner())
		// GAP: the ghost entity (MakeGhostEntity) and util.GetPlayerTrace/TraceLine are the host's; it makes the ghost of GetModel() and calls UpdateGhost with the trace
	}

	/// <summary>The ghost's model is the sModel convar.</summary>
	public override string GetModel() => GetClientInfo( "sModel" );

	/// <summary>function TOOL:UpdateSpawnGhost(ent, player) with the trace the host made (util.GetPlayerTrace(player, player:GetAimVector()) and util.TraceLine).</summary>
	public override (Ang Angle, Vec3 Pos)? UpdateGhost( IGameEntity ghost, TraceResult trace )
	{
		if ( ghost == null ) return null; // if (!ent) then return end
		if ( !ghost.IsValid ) return null; // if (!ent:IsValid()) then return end
		if ( !trace.Hit ) return null;
		if ( (trace.Entity != null && trace.Entity.ClassName == "gravitycontroller") || (trace.Entity != null && trace.Entity.IsPlayer()) )
		{
			ghost.SetNoDraw( true ); // ent:SetNoDraw(true)
			return null;
		}
		var Ang = SourceMath.VectorAngles( trace.HitNormal );
		Ang = Ang with { P = Ang.P + 90 };
		ghost.SetAngles( Ang ); // ent:SetAngles( Ang )
		var min = Env.ObbMins( ghost ); // ent:OBBMins()
		ghost.SetNoDraw( false ); // ent:SetNoDraw(false)
		return (Ang, trace.HitPos - trace.HitNormal * min.Z); // ent:SetPos(trace.HitPos-trace.HitNormal*min.z)
	}
}
