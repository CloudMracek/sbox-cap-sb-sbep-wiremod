using System.Collections.Generic;
using Wire.Entities;
using static Wire.Tools.CapStools.BatchC;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/sgc_screen.lua.
/// if (StarGate.CheckModule("extra")) is the module gate of the tool loader.
/// </summary>
public sealed class SgcScreenTool : StargateBaseTool
{
	public override string ToolName => "sgc_screen";
	protected override string EntityClass => "sgc_monitor"; // TOOL.Entity.Class

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	readonly string name = Msg( "stool_sgcscreen" ); // TOOL.Name
	public override string DisplayName => name;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["conn_sv"] = "1",
		["conn_sg"] = "1",
		["conn_ic"] = "1",
		["conn_nb"] = "1",
		["autoweld"] = "1",
		["fps"] = "100",
		["model"] = "models/props_lab/monitor01a.mdl",
		["keyboard"] = "0",
		["keyboard_weld"] = "1",
		["program"] = "1",
		["key"] = KEY_LCONTROL.ToString(),
		["keyd"] = KEY_F1.ToString(),
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	public override IReadOnlyList<string> EntityKeys => new string[0]; // TOOL.Entity.Keys = {};
	public override int MaxDefault => 12; // TOOL.Entity.Limit = 12;
	public override bool CustomSpawnCode => true; // TOOL.CustomSpawnCode = true;
	static readonly IReadOnlyDictionary<string, int> limits = new Dictionary<string, int> { ["sgc_server"] = 1 };
	public override IReadOnlyDictionary<string, int>? EntityLimits => limits; // TOOL.Entity.Limits = {["sgc_server"]=1}

	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = Msg( "stool_sgcscreen_spawner" ),
		["desc"] = Msg( "stool_sgcscreen_create" ),
		["0"] = Msg( "stool_sgcscreen_desc" ),
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone"] = Msg( "stool_sgcscreen_undone" ),
		["Cleanup"] = Msg( "stool_sgcscreen_cleanup" ),
		["Cleaned"] = Msg( "stool_sgcscreen_cleaned" ),
		["SBoxLimit"] = Msg( "stool_sgcscreen_limit" ),
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	public override bool LeftClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		if ( t.Entity != null && t.Entity.ClassName == EntityClass ) return false;
		// if(CLIENT) then return true end;
		var p = GetOwner();
		// if(p:GetCount("CAP_sgc_screens")>=GetConVar("sbox_maxsgc_monitor"):GetInt()) then
		// GAP: the count key "CAP_sgc_screens" is the host's (IToolEnv.CheckLimit takes the sbox_max name, here "sgc_monitor")
		if ( !Env.CheckLimit( "sgc_monitor" ) )
		{
			// p:SendLua("GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_sgcscreen_limit\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )");
			// GAP: surface.PlaySound("buttons/button2.wav") is the engine layer's
			Env.Notify( Msg( "stool_sgcscreen_limit" ), NOTIFY_ERROR, 5 );
			return false;
		}

		var e = MakeEntity( p, t, "sgc_monitor" );
		if ( e is not { IsValid: true } ) return false;
		var weld = tobool( GetClientNumber( "autoweld" ) );
		if ( tobool( GetClientNumber( "conn_sv" ) ) )
		{
			var fent = EntityGap.Call( e, "FindNearestClass", "sgc_server", t.HitPos ) as IGameEntity; // e:FindNearestClass("sgc_server",t.HitPos)
			if ( fent is { IsValid: true } )
			{
				Fields.Set( e, "Server", fent ); // e.Server = fent
			}
		}
		IGameEntity? keyb = null;
		if ( tobool( GetClientNumber( "keyboard" ) ) )
		{
			// local tool = p:GetTool( "wire_keyboard" ); local ent = tool:LeftClick_Make(t,p)
			var ent = WireKeyboardLeftClickMake?.Invoke( p, t );
			if ( ent is { IsValid: true } ) // type(ent)!="boolean" and IsValid(ent)
			{
				keyb = ent;
				ent.SetAngles( e.GetAngles() );
				var dir = ent.GetForward();
				var y = Env.ObbMaxs( e ).Y;
				Env.SetPos( ent, ent.GetPos() + dir * (y + 15) );
				Fields.Set( e, "Keyboard", keyb ); // e.Keyboard = keyb
				Fields.Set( e, "KeyboardSpawned", true ); // e.KeyboardSpawned = true
				if ( tobool( GetClientNumber( "keyboard_weld" ) ) )
				{
					Env.SetParent( ent, e ); // ent:SetParent(e)
					Weld( ent, e, true ); // fix dupe
				}
				var phys = ent.GetPhysicsObject();
				if ( phys is { IsValid: true } )
				{
					phys.EnableMotion( false );
				}
			}
		}
		var c = Weld( e, t.Entity, weld );
		var cb = Weld( keyb, t.Entity, weld );
		AddUndo( p, e, c, keyb, cb );
		AddCleanup( p, c, e );
		// p:AddCount("CAP_sgc_screens", e)  -- GAP: IToolEnv has no AddCount; the host counts the entity MakeWireEnt made
		return true;
	}

	public override bool RightClick( TraceResult t )
	{
		if ( t.Entity != null && t.Entity.IsPlayer() ) return false;
		if ( t.Entity != null && t.Entity.ClassName == "sgc_server" ) return false;
		// if(CLIENT) then return true end;
		var p = GetOwner();
		// if(p:GetCount("CAP_sgc_servers")>=GetConVar("sbox_maxsgc_server"):GetInt()) then
		if ( !Env.CheckLimit( "sgc_server" ) )
		{
			// p:SendLua("GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_sgcscreen_limit_sv\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )");
			Env.Notify( Msg( "stool_sgcscreen_limit_sv" ), NOTIFY_ERROR, 5 );
			return false;
		}

		var e = MakeEntity( p, t, "sgc_server" );
		if ( e is not { IsValid: true } ) return false;
		var weld = tobool( GetClientNumber( "autoweld" ) );
		if ( tobool( GetClientNumber( "conn_sg" ) ) )
		{
			var gate = EntityGap.Call( e, "FindNearestGate", t.HitPos ) as IGameEntity; // e:FindNearestGate(t.HitPos)
			if ( gate is { IsValid: true } )
			{
				Fields.Set( e, "LockedGate", gate ); // e.LockedGate = gate
				EntityGap.Call( gate, "TriggerInput", "SGC Type", 1.0 ); // e.LockedGate:TriggerInput("SGC Type",1)
				EntityGap.Call( e, "SetNW2Entity", "Gate", gate ); // e:SetNW2Entity("Gate",gate)
				Fields.Set( gate, "SGCScreen", e ); // gate.SGCScreen = e
			}
			else
			{
				Fields.Set( e, "FindGate", true ); // e.FindGate = true
			}
		}

		if ( tobool( GetClientNumber( "conn_sv" ) ) )
		{
			var pos = t.HitPos;
			var ents = Env.World.Game?.FindInSphere( pos, 2000 ) ?? new List<IGameEntity>(); // ents.FindInSphere(pos,2000)
			foreach ( var v in ents )
			{
				if ( v.ClassName == "sgc_monitor" )
				{
					if ( Fields.Get( v, "Server" ) is not IGameEntity { IsValid: true } ) // not IsValid(v.Server)
					{
						Fields.Set( v, "Server", e ); // v.Server = e
					}
				}
			}
		}

		if ( tobool( GetClientNumber( "conn_ic" ) ) )
		{
			var fent = EntityGap.Call( e, "FindNearestClass", "iris_computer", t.HitPos ) as IGameEntity; // e:FindNearestClass("iris_computer",t.HitPos)
			if ( fent is { IsValid: true } )
			{
				Fields.Set( e, "IDCReceiver", fent ); // e.IDCReceiver = fent
				Fields.Set( fent, "SGCScreen", e ); // fent.SGCScreen = e
			}
			else
			{
				Fields.Set( e, "FindIDC", true ); // e.FindIDC = true
			}
		}

		if ( tobool( GetClientNumber( "conn_nb" ) ) )
		{
			var fent = EntityGap.Call( e, "FindNearestClass", "naquadah_bomb", t.HitPos ) as IGameEntity; // e:FindNearestClass("naquadah_bomb",t.HitPos)
			if ( fent is { IsValid: true } )
			{
				Fields.Set( e, "Bomb", fent ); // e.Bomb = fent
				Fields.Set( fent, "SGCScreen", e ); // fent.SGCScreen = e
			}
			else
			{
				Fields.Set( e, "FindBomb", true ); // e.FindBomb = true
			}
		}

		// has to be delay, or not work in multiplayer
		Env.World.Timers.Simple( 0, () => { if ( e.IsValid ) EntityGap.Call( e, "InitCodes", p ); } ); // timer.Simple(0,function() if IsValid(e) then e:InitCodes(p) end end)
		var c = Weld( e, t.Entity, weld );
		AddUndo( p, e, c );
		AddCleanup( p, c, e );
		// p:AddCount("CAP_sgc_servers", e)  -- GAP: IToolEnv has no AddCount; the host counts the entity MakeWireEnt made

		return true;
	}

	// if(SERVER) then
	public IGameEntity? MakeEntity( IGamePlayer ply, TraceResult tr, string @class )
	{
		if ( ply.IsValid )
		{
			// StarGate_Group.Error check and StarGate.NotSpawnable("sgc_screen",ply,"tool")
			if ( !CanSpawn( "sgc_screen", ply ) ) return null;
		}

		// entity = ents.Create(class); entity:SetVar("Owner", ply); entity:SetNWEntity("Owner", ply); entity.Owner = ply
		// entity.Screen = program; entity.Key = key; entity.KeyD = keyd; entity:SetModel(model); entity:Spawn()
		// GAP: ents.Create + Spawn are one step in IToolEnv.MakeWireEnt, so the three fields go in as its settings (and are set again below)
		var screen = GetClientNumber( "program" );
		var key = GetClientNumber( "key" );
		var keyd = GetClientNumber( "keyd" );
		var settings = new Dictionary<string, object> { ["Screen"] = screen, ["Key"] = key, ["KeyD"] = keyd };
		var entity = Env.MakeWireEnt( @class, new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ), GetClientInfo( "model" ), settings );
		if ( entity == null ) return null;
		Fields.Set( entity, "Screen", screen );
		Fields.Set( entity, "Key", key );
		Fields.Set( entity, "KeyD", keyd );
		SetPositionAndAngles( entity, tr );
		return entity;
	}

	public override void ControlsPanel( ToolPanel Panel )
	{
		//Panel:NumSlider(SGLanguage.GetMessage("stool_sgcs_fps"),"sgc_screen_fps",1,100,0);
		Panel.AddControl( "Button", Msg( "stool_sgcscreen_menu" ), "sgc_screen_menu" ); // Panel:Button(text, command)

		Panel.CheckBox( Msg( "stool_autoweld" ), "sgc_screen_autoweld" );
		Panel.CheckBox( Msg( "stool_sgcscreen_conn_sv" ), "sgc_screen_conn_sv" );
		Panel.AddControl( "Label", Msg( "stool_sgcscreen_sv" ), "" ); // {Text=...}
		Panel.CheckBox( Msg( "stool_sgcscreen_conn_sg" ), "sgc_screen_conn_sg" );
		Panel.CheckBox( Msg( "stool_sgcscreen_conn_ic" ), "sgc_screen_conn_ic" );
		Panel.CheckBox( Msg( "stool_sgcscreen_conn_nb" ), "sgc_screen_conn_nb" );
		Panel.AddControl( "Label", Msg( "stool_sgcscreen_cl" ), "" ); // {Text=...}
		Panel.CheckBox( Msg( "stool_sgcscreen_keyboard" ), "sgc_screen_keyboard" );
		Panel.CheckBox( Msg( "stool_sgcscreen_keyboard_weld" ), "sgc_screen_keyboard_weld" );

		// combo = {Label=stool_sgcscreen_program, MenuButton=0, Options={}}; the options are the screens of
		// file.Find("entities/sgc_monitor/screens/*.lua","LUA") (include() of each file gives SCR.ID and SCR.Name), added sorted by ID as
		// panel:AddOption(name, {sgc_screen_program = SCR.ID}) with name = ValidMessage("stool_sgcscreen_program_"..SCR.ID) and GetMessage(..) or SCR.Name.
		// GAP: the screen files are the entity layer's and ToolPanel records no options; the sorted-choices OpenMenu override is Derma.
		Panel.AddControl( "ComboBox", Msg( "stool_sgcscreen_program" ), "sgc_screen_program" );

		Panel.AddControl( "Numpad", Msg( "stool_sgcscreen_key" ), "sgc_screen_key" ); // {ButtonSize=22,Label=...,Command="sgc_screen_key"}
		Panel.AddControl( "Numpad", Msg( "stool_sgcscreen_keyd" ), "sgc_screen_keyd" ); // {ButtonSize=22,Label=...,Command="sgc_screen_keyd"}

		// local models = list.Get("WireScreenModels"); models["models/props_lab/monitor01a.mdl"]=true; every value becomes {}
		// GAP: ToolPanel records no model list
		Panel.AddControl( "PropSelect", Msg( "stool_model" ), "sgc_screen_model" ); // {Label=...,ConVar="sgc_screen_model",Category="",Models=models}

		Panel.AddControl( "Label", Msg( "stool_sgcscreen_fulldesc" ), "" ); // {Text=...}
		Panel.AddControl( "Label", Msg( "stool_sgcscreen_controls" ), "" ); // {Text=...}
	}
}
