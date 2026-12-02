using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Sbep;
using Wire.Cap.Weapons;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using Entity = Wire.Gmod.Entity;

namespace Wire.Tools;

/// <summary>SBEPDoc.OpenPage(category, page) of the SBEP help browser.</summary>
public interface ISbepDoc { void OpenPage( string category, string page ); }

/// <summary>
/// sources/spacebuild_sbep lua/weapons/gmod_tool/stools/sbep_lift_designer.lua: the lift system designer. The left click starts a sbep_elev_system, the
/// menu (CreateSBEPLiftDesignerMenu, the camera of the CalcView hook, the net messages of the server) builds it through the SBEP_Lift*_ser console commands.
/// </summary>
public sealed class SbepLiftDesignerTool : SbepTool
{
	/// <summary>The global SBEPDoc (the SBEP help browser): never assigned in the sources, so it stays nil.</summary>
	public static ISbepDoc? SBEPDoc = null;

	public override string ToolName => "sbep_lift_designer";

	static readonly Dictionary<string, object?>[] BMT_ = Array.Empty<Dictionary<string, object?>>();

	// local BMT = { { type = "M" } , { type = "ME" } , { type = "MEdh" } , { type = "MEdw" } , { type = "MR" } , { type = "MT" } , { type = "MX" } , { type = "S" } }
	static readonly string[] BMT = { "M", "ME", "MEdh", "MEdw", "MR", "MT", "MX", "S" }; // each entry is { type = ... }

	// local SMT = { { type = "MV" } , { type = "H" } }
	static readonly string[] SMT = { "MV", "H" }; // each entry is { type = ... }

	// local LHMT = list.Get( "SBEP_LiftHousingModels" )
	IReadOnlyDictionary<string, object?> LHMT = null!;

	// local BEM = { S = true , S2 = true , H = true }
	static readonly HashSet<string> BEM = new() { "S", "S2", "H" };

	/// <summary>The menu of CreateSBEPLiftDesignerMenu: LDT.Frame, LDT.SFrame and the groups of buttons (Lua tables, kept by name and index).</summary>
	public sealed class LDTable
	{
		public Panel Frame = null!, SFrame = null!;
		public readonly Dictionary<string, Panel> SButtons = new();
		public readonly PButtonsTable PButtons = new();
		public readonly Dictionary<string, Panel> BButtons = new();
		public readonly Dictionary<string, Panel> CButtons = new();
	}
	public sealed class PButtonsTable
	{
		/// <summary>LDT.PButtons.Part[k] (1 based).</summary>
		public readonly Dictionary<int, Panel> Part = new();
		public readonly SpecialTable Special = new();
	}
	public sealed class SpecialTable
	{
		public Panel B = null!;
		/// <summary>LDT.PButtons.Special.Part[k] (1 based).</summary>
		public readonly Dictionary<int, Panel> Part = new();
	}

	/// <summary>CL.LiftDes: the table the client keeps on LocalPlayer().</summary>
	public sealed class LiftDesTable
	{
		public Entity? LiftSystem;
		public LDTable? SBEPLDDM;
		public string? DIR;
		public Vec3 StartPos;
		public double? MVYaw, MVPitch, MVRange;
		public double? CVYaw, CVPitch, CVRange;
		public double? CBRange, MBRange;
		public double? CHOffset, PHOffset;
		public double? PC;
		public Vec3 CRVec;
		public Ang CRAng;
		public Vec3 MVOffset;
	}

	/// <summary>The locals of the file (local CL, LiftSystem_SER, the global LiftSystem): one set per shim world.</summary>
	sealed class FileLocals
	{
		/// <summary>local CL = {} ... CL = LocalPlayer().</summary>
		public Entity? CL;
		/// <summary>LiftSystem = nil (CLIENT).</summary>
		public Entity? LiftSystem;
		/// <summary>local LiftSystem_SER = {}.</summary>
		public readonly Dictionary<Entity, SbepElevSystem> LiftSystem_SER = new();
		/// <summary>The stool of each player: what ply:GetInfo( ... ) and ply:ConCommand( "convar value" ) reach in the toolgun host.</summary>
		public readonly Dictionary<Entity, SbepLiftDesignerTool> Tools = new();
	}
	static readonly ConditionalWeakTable<GmodWorld, FileLocals> files = new();
	static FileLocals F => files.GetValue( GmodWorld.Current, _ => new FileLocals() );
	static readonly ConditionalWeakTable<GmodWorld, object> ready = new();

	public SbepLiftDesignerTool()
	{
		Category_ = "SBEP"; // TOOL.Category		= "SBEP"
		Tab = "Spacebuild"; // TOOL.Tab 			= "Spacebuild"
		Name = "#Lift System Designer"; // TOOL.Name			= "#Lift System Designer"
		Command = null; // TOOL.Command		= nil
		ConfigName = ""; // TOOL.ConfigName 	= ""

		LHMT = list.Get( "SBEP_LiftHousingModels" ); // local LHMT = list.Get( "SBEP_LiftHousingModels" )

		// if CLIENT then (the tool object is server and client here)
		LanguageAdd( "tool.sbep_lift_designer.name", "SBEP Lift System Designer" );
		LanguageAdd( "tool.sbep_lift_designer.desc", "Create a lift system." );
		LanguageAdd( "tool.sbep_lift_designer.0", "Left click somewhere to begin." ); //, or right click an existing lift shaft to start from there."
		LanguageAdd( "undone_SBEP Lift System", "Undone SBEP Lift System" );
		// end

		// local ConVars = { editing = 0, skin = 0, enableuse = 0, doors = 0, size = 1, type = "M" } / for k,v in pairs(ConVars) do TOOL.ClientConVar[k] = v end
		ClientConVarTable["editing"] = "0";
		ClientConVarTable["skin"] = "0";
		ClientConVarTable["enableuse"] = "0";
		ClientConVarTable["doors"] = "0";
		ClientConVarTable["size"] = "1";
		ClientConVarTable["type"] = "M";

		// if SERVER then (after the function MakeLift)
		duplicator.RegisterEntityClass( "sbep_elev_housing", (Func<Entity, Dictionary<string, object?>, Entity>)MakeLift, "Data" );
		duplicator.RegisterEntityClass( "sbep_elev_system", (Func<Entity, Dictionary<string, object?>, Entity>)MakeLift, "Data" );
		// end
	}

	/// <summary>
	/// The statements the file runs when it loads that need the shim world (net.Receive, concommand.Add, hook.Add, util.AddNetworkString): run once per
	/// world, on the first use of the tool (the tool is constructed before a world exists).
	/// </summary>
	public void Ensure()
	{
		var gw = GmodWorld.For( Env.World ).Enter();
		if ( ready.TryGetValue( gw, out _ ) ) return;
		ready.Add( gw, new object() );

		// if CLIENT then
		net.Receive( "SBEP_OpenLiftDesignMenu_cl", (Action<int>)( len => SBEP_OpenLiftDesignMenu( len ) ) );
		net.Receive( "SBEP_CloseLiftDesignMenu_cl", (Action<int>)( len => SBEP_CloseLiftDesignMenu() ) );
		net.Receive( "SBEPDisableButtons_cl", (Action<int>)( len => SBEPDisableButtons() ) );
		net.Receive( "SBEP_ReCalcViewAngles_LiftDesignMenu_cl", (Action<int>)( len => ReCalcViewAngles() ) );

		hook.Add( "InitPostEntity", "GetSBEPLocalPlayer", a =>
		{
			// GAP: the world of the shim fires InitPostEntity before its first player exists; LocalPlayer() is always valid in the game
			if ( !GmodWorld.Current.Game.GetAllPlayers().Any() ) return null;
			var CL = F.CL = LocalPlayer();
			CL["LiftDes"] = new LiftDesTable();
			return null;
		} );

		net.Receive( "SBEP_SetPHOffsetLiftDesignMenu_cl", (Action<int>)( len => SBEPSetPHOffset() ) );

		hook.Add( "CalcView", "SBEP_LiftDesigner_CalcView", a => SBEP_LiftCalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, Convert.ToDouble( a[3] ) ) );

		hook.Add( "OnEntityCreated", "SBEPLiftCreateDelay", a => { CLNWLift( (Entity)a[0]! ); return null; } );
		// end

		// if SERVER then
		util.AddNetworkString( "SBEP_OpenLiftDesignMenu_cl" );
		util.AddNetworkString( "SBEP_CloseLiftDesignMenu_cl" );
		util.AddNetworkString( "SBEPDisableButtons_cl" );
		util.AddNetworkString( "SBEP_ReCalcViewAngles_LiftDesignMenu_cl" );
		util.AddNetworkString( "SBEP_SetPHOffsetLiftDesignMenu_cl" );

		concommand.Add( "SBEP_LiftSys_SetLiftPartType_ser", SBEP_SetLiftPartType );
		concommand.Add( "SBEP_LiftSys_InvertLiftPart_ser", SBEP_InvertLiftPart );
		concommand.Add( "SBEP_LiftSys_SetLiftPartYaw_ser", SBEP_SetLiftPartYaw );
		concommand.Add( "SBEP_LiftCancelMenu_ser", SBEP_LiftCancelMenu );
		concommand.Add( "SBEP_LiftGetCamHeight_ser", SBEP_LiftGetCamHeight );
		concommand.Add( "SBEP_LiftConstructPart_ser", SBEP_LiftConstructPart );
		concommand.Add( "SBEP_LiftFinishSystem_ser", SBEP_LiftFinishSystem );
		concommand.Add( "SBEP_LiftDeletePart_ser", SBEP_LiftDeletePart );

		// cleanup
		hook.Add( "PlayerDisconnected", "SBEPPlayerDisconnected", a =>
		{
			F.LiftSystem_SER.Remove( (Entity)a[0]! ); // LiftSystem_SER[ply] = nil
			return null;
		} );
		// end
	}

	// ---- the names the Lua uses on its tables and on the player ----

	/// <summary>CL.LiftDes (nil when CL is not the player or has none).</summary>
	static LiftDesTable? LiftDes => F.CL?["LiftDes"] as LiftDesTable;
	/// <summary>CL.LiftDes where the Lua indexes it without a check: a nil is the Lua error.</summary>
	static LiftDesTable LD_ => LiftDes ?? throw new InvalidOperationException( "attempt to index field 'LiftDes' (a nil value)" );

	/// <summary>LiftSystem_SER[ply] where the Lua indexes it without a check: a nil is the Lua error.</summary>
	static SbepElevSystem SER( Entity ply ) => F.LiftSystem_SER.GetValueOrDefault( ply ) ?? throw new InvalidOperationException( "attempt to index a nil value (field '?')" );

	/// <summary>PartTable[n] (1 based): nil for a missing part.</summary>
	static SbepElevHousing? PT( SbepElevSystem sys, double n ) => n >= 1 && n <= sys.PartTable.Count && n == Math.Floor( n ) ? sys.PartTable[(int)n - 1] : null;
	/// <summary>PartTable[n] where the Lua calls a method on it: a nil is the Lua error.</summary>
	static SbepElevHousing PTx( SbepElevSystem sys, double n ) => PT( sys, n ) ?? throw new InvalidOperationException( "attempt to index a nil value (field '?')" );

	/// <summary>LiftSystem_SER[ply] (nil: null); the file's local table, read by the tests.</summary>
	public static SbepElevSystem? LiftSystemOf( Entity ply ) => F.LiftSystem_SER.GetValueOrDefault( ply );

	/// <summary>The stool of a player.</summary>
	SbepLiftDesignerTool ToolOf( Entity ply ) => F.Tools.GetValueOrDefault( ply ) ?? this;

	/// <summary>ply:GetInfo( "convar" ).</summary>
	string GetInfoOf( Entity ply, string convar ) => ToolOf( ply ).GetInfo( convar );

	/// <summary>
	/// ply:ConCommand( "name args" ). A console command of the file (SBEP_LiftGetCamHeight_ser) runs through concommand.Add; a convar of the stool
	/// is set by the toolgun host. GAP: the host sets the convar of the player (IToolEnv.SetConVar), the shim's ply:ConCommand has no convars.
	/// </summary>
	void ConCommand( Entity ply, string line )
	{
		var parts = line.Split( ' ', StringSplitOptions.RemoveEmptyEntries );
		if ( parts.Length == 0 ) return;
		if ( GmodWorld.Current.ConCommands.ContainsKey( parts[0] ) ) { ply.ConCommand( line ); return; }
		ToolOf( ply ).Env.SetConVar( parts[0], parts.Length > 1 ? parts[1] : "" );
	}

	/// <summary>
	/// RunConsoleCommand( cmd, args ) of the client. GAP: one process holds both realms, so a console command the server registered with
	/// concommand.Add runs as the local player (the engine layer's RunConsoleCommandHook does it for the others).
	/// </summary>
	void RunConsoleCommand( string cmd, params object[] args )
	{
		var a = args.Select( x => x is double d ? Lua.Num( d ) : Convert.ToString( x, System.Globalization.CultureInfo.InvariantCulture ) ?? "" ).ToArray();
		Wire.Gmod.Gmod.RunConsoleCommand( cmd, a );
		if ( GmodWorld.Current.ConCommands.ContainsKey( cmd ) ) GmodWorld.Current.RunConCommand( LocalPlayer(), cmd, a );
	}

	// if CLIENT then

	// LiftSystem = nil: FileLocals.LiftSystem

	public LDTable CreateSBEPLiftDesignerMenu()
	{
		var LDT = new LDTable();
		LDT.Frame = vgui.Create( "DFrame" );
		LDT.Frame.SetPos( 30, 30 );
		LDT.Frame.SetSize( 325, 548 );
		LDT.Frame.SetTitle( "SBEP Lift System Designer" );
		LDT.Frame.SetVisible( false );
		LDT.Frame.SetDraggable( false );
		LDT.Frame.SetMouseInputEnabled( true );
		LDT.Frame.ShowCloseButton( false );
		LDT.Frame.MakePopup();

		LDT.SFrame = vgui.Create( "DFrame" );
		LDT.SFrame.SetPos( 360, 193 );
		LDT.SFrame.SetSize( 165, 85 );
		LDT.SFrame.SetTitle( " " );
		LDT.SFrame.SetBackgroundBlur( true );
		LDT.SFrame.SetVisible( false );
		LDT.SFrame.SetDraggable( false );
		LDT.SFrame.SetMouseInputEnabled( true );
		LDT.SFrame.ShowCloseButton( false );
		LDT.SFrame.MakePopup();

		//					MENU CONTROLS

		LDT.SButtons["Close"] = vgui.Create( "DButton", LDT.Frame );
		LDT.SButtons["Close"].SetPos( 285, 4 );
		LDT.SButtons["Close"].SetSize( 35, 13 );
		LDT.SButtons["Close"].SetText( "close" );
		LDT.SButtons["Close"].DoClick = _ =>
		{
			RunConsoleCommand( "SBEP_LiftCancelMenu_ser" );
			LD_.SBEPLDDM = null;
			LDT.Frame.Remove();
			LDT.SFrame.Remove();
			F.LiftSystem = null;
		};

		LDT.SButtons["finish"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.SButtons["finish"].SetPos( 5, 508 );
		LDT.SButtons["finish"].SetSize( 315, 35 );
		LDT.SButtons["finish"].SetImage( "sbep_icons/finish.vmt" );
		LDT.SButtons["finish"].DoClick = _ =>
		{
			RunConsoleCommand( "SBEP_LiftFinishSystem_ser" );
			LDT.Frame.Remove();
			LDT.SFrame.Remove();
		};

		//					MODEL CONTROLS

		var k = 0;
		foreach ( var v in BMT )
		{
			k++;
			var kk = k;
			var type = v; // v.type
			LDT.PButtons.Part[k] = vgui.Create( "DImageButton", LDT.Frame );
			LDT.PButtons.Part[k].SetImage( "sbep_icons/" + type + ".vmt" );
			LDT.PButtons.Part[k].SetPos( 5 + 80 * ((k - 1) % 4), 28 + 80 * math.floor( (k - 1) / 4.0 ) );
			LDT.PButtons.Part[k].SetSize( 75, 75 );
			LDT.PButtons.Part[k].DoClick = _ =>
			{
				RunConsoleCommand( "SBEP_LiftSys_SetLiftPartType_ser", type );
			};
		}

		// LDT.PButtons.Special = {} / LDT.PButtons.Special.Part = {}: SpecialTable

		LDT.PButtons.Special.B = vgui.Create( "DImageButton", LDT.Frame );
		LDT.PButtons.Special.B.SetPos( 165, 188 );
		LDT.PButtons.Special.B.SetSize( 155, 35 );
		LDT.PButtons.Special.B.SetImage( "sbep_icons/special.vmt" );
		LDT.PButtons.Special.B.DoClick = _ =>
		{
			LDT.SFrame["visible"] = !Lua.Truthy( LDT.SFrame["visible"] );
			LDT.SFrame.SetVisible( Lua.Truthy( LDT.SFrame["visible"] ) );
		};

		LDT.PButtons.Special.Part[1] = vgui.Create( "DImageButton", LDT.SFrame );
		LDT.PButtons.Special.Part[1].SetImage( "sbep_icons/mv.vmt" );
		LDT.PButtons.Special.Part[1].SetPos( 5, 5 );
		LDT.PButtons.Special.Part[1].SetSize( 75, 75 );
		LDT.PButtons.Special.Part[1].DoClick = _ =>
		{
			LDT.SFrame["visible"] = false;
			LDT.SFrame.SetVisible( Lua.Truthy( LDT.SFrame["visible"] ) );
			RunConsoleCommand( "SBEP_LiftSys_SetLiftPartType_ser", SMT[0] );
		};

		LDT.PButtons.Special.Part[2] = vgui.Create( "DImageButton", LDT.SFrame );
		LDT.PButtons.Special.Part[2].SetImage( "sbep_icons/h.vmt" );
		LDT.PButtons.Special.Part[2].SetPos( 85, 5 );
		LDT.PButtons.Special.Part[2].SetSize( 75, 75 );
		LDT.PButtons.Special.Part[2].DoClick = _ =>
		{
			LDT.SFrame["visible"] = false;
			LDT.SFrame.SetVisible( Lua.Truthy( LDT.SFrame["visible"] ) );
			RunConsoleCommand( "SBEP_LiftSys_SetLiftPartType_ser", SMT[1] );
		};

		//					CONSTRUCTION CONTROLS

		LDT.BButtons["Construct"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.BButtons["Construct"].SetPos( 5, 268 );
		LDT.BButtons["Construct"].SetSize( 155, 195 );
		LDT.BButtons["Construct"].SetImage( "sbep_icons/construct.vmt" );
		LDT.BButtons["Construct"].DoClick = _ =>
		{
			double pos = LD_.LiftSystem!.GetNWInt( "ActivePart" );
			pos = pos + 1;
			RunConsoleCommand( "SBEP_LiftConstructPart_ser", pos );
		};

		LDT.BButtons["up"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.BButtons["up"].SetPos( 45, 228 );
		LDT.BButtons["up"].SetSize( 75, 35 );
		LDT.BButtons["up"].SetImage( "sbep_icons/arrowup.vmt" );
		LDT.BButtons["up"].DoClick = _ =>
		{
			double pos = LD_.LiftSystem!.GetNWInt( "ActivePart" );
			LD_.DIR = "UP";
			pos = math.Clamp( pos + 1, 1, LD_.LiftSystem!.GetNWInt( "SBEP_LiftPartCount" ) );
			LD_.LiftSystem!.SetNWInt( "ActivePart", (int)pos );
			RunConsoleCommand( "SBEP_LiftGetCamHeight_ser", pos );
		};

		LDT.BButtons["down"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.BButtons["down"].SetPos( 45, 468 );
		LDT.BButtons["down"].SetSize( 75, 35 );
		LDT.BButtons["down"].SetImage( "sbep_icons/arrowdown.vmt" );
		LDT.BButtons["down"].DoClick = _ =>
		{
			double pos = LD_.LiftSystem!.GetNWInt( "ActivePart" );
			/*if pos == 1 then
				CL.LiftDes.DIR = "DOWN"
				RunConsoleCommand( "SBEP_LiftConstructPart_ser" , 1 , "DOWN" )
			end*/
			pos = math.Clamp( pos - 1, 1, LD_.LiftSystem!.GetNWInt( "SBEP_LiftPartCount" ) );
			LD_.LiftSystem!.SetNWInt( "ActivePart", (int)pos );
			RunConsoleCommand( "SBEP_LiftGetCamHeight_ser", pos );
		};

		LDT.BButtons["inv"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.BButtons["inv"].SetPos( 45, 188 );
		LDT.BButtons["inv"].SetSize( 75, 35 );
		LDT.BButtons["inv"].SetImage( "sbep_icons/invert.vmt" );
		LDT.BButtons["inv"].DoClick = _ =>
		{
			RunConsoleCommand( "SBEP_LiftSys_InvertLiftPart_ser" );
		};

		LDT.BButtons["RotC"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.BButtons["RotC"].SetPos( 5, 188 );
		LDT.BButtons["RotC"].SetSize( 35, 35 );
		LDT.BButtons["RotC"].SetImage( "sbep_icons/rotc.vmt" );
		LDT.BButtons["RotC"].DoClick = _ =>
		{
			RunConsoleCommand( "SBEP_LiftSys_SetLiftPartYaw_ser", 270d );
		};

		LDT.BButtons["RotAC"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.BButtons["RotAC"].SetPos( 125, 188 );
		LDT.BButtons["RotAC"].SetSize( 35, 35 );
		LDT.BButtons["RotAC"].SetImage( "sbep_icons/rotac.vmt" );
		LDT.BButtons["RotAC"].DoClick = _ =>
		{
			RunConsoleCommand( "SBEP_LiftSys_SetLiftPartYaw_ser", 90d );
		};

		LDT.BButtons["Delete"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.BButtons["Delete"].SetPos( 125, 228 );
		LDT.BButtons["Delete"].SetSize( 35, 35 );
		LDT.BButtons["Delete"].SetImage( "sbep_icons/delete.vmt" );
		LDT.BButtons["Delete"].DoClick = _ =>
		{
			RunConsoleCommand( "SBEP_LiftDeletePart_ser" );
		};

		//					CAMERA CONTROLS

		LDT.CButtons["up"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.CButtons["up"].SetPos( 205, 348 );
		LDT.CButtons["up"].SetSize( 75, 35 );
		LDT.CButtons["up"].SetImage( "sbep_icons/arrowup.vmt" );
		LDT.CButtons["up"]["Hold"] = true;
		LDT.CButtons["up"].OnMousePressedFn = () => { LDT.CButtons["up"]["Pressed"] = true; };
		LDT.CButtons["up"].OnMouseReleasedFn = () => { LDT.CButtons["up"]["Pressed"] = false; };
		LDT.CButtons["up"].DoClick = _ =>
		{
			LD_.MVPitch = math.Clamp( LD_.MVPitch!.Value + 0.1, -89, 89 );
			LD_.CVPitch = LD_.MVPitch;
			ReCalcViewAngles();
		};

		LDT.CButtons["down"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.CButtons["down"].SetPos( 205, 468 );
		LDT.CButtons["down"].SetSize( 75, 35 );
		LDT.CButtons["down"].SetImage( "sbep_icons/arrowdown.vmt" );
		LDT.CButtons["down"]["Hold"] = true;
		LDT.CButtons["down"].OnMousePressedFn = () => { LDT.CButtons["down"]["Pressed"] = true; };
		LDT.CButtons["down"].OnMouseReleasedFn = () => { LDT.CButtons["down"]["Pressed"] = false; };
		LDT.CButtons["down"].DoClick = _ =>
		{
			LD_.MVPitch = math.Clamp( LD_.MVPitch!.Value - 0.1, -89, 89 );
			LD_.CVPitch = LD_.MVPitch;
			ReCalcViewAngles();
		};

		LDT.CButtons["left"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.CButtons["left"].SetPos( 165, 388 );
		LDT.CButtons["left"].SetSize( 35, 75 );
		LDT.CButtons["left"].SetImage( "sbep_icons/arrowleft.vmt" );
		LDT.CButtons["left"]["Hold"] = true;
		LDT.CButtons["left"].OnMousePressedFn = () => { LDT.CButtons["left"]["Pressed"] = true; };
		LDT.CButtons["left"].OnMouseReleasedFn = () => { LDT.CButtons["left"]["Pressed"] = false; };
		LDT.CButtons["left"].DoClick = _ =>
		{
			LD_.MVYaw = LD_.MVYaw!.Value - 0.1;
			LD_.CVYaw = LD_.MVYaw;
			ReCalcViewAngles();
		};

		LDT.CButtons["right"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.CButtons["right"].SetPos( 285, 388 );
		LDT.CButtons["right"].SetSize( 35, 75 );
		LDT.CButtons["right"].SetImage( "sbep_icons/arrowright.vmt" );
		LDT.CButtons["right"]["Hold"] = true;
		LDT.CButtons["right"].OnMousePressedFn = () => { LDT.CButtons["right"]["Pressed"] = true; };
		LDT.CButtons["right"].OnMouseReleasedFn = () => { LDT.CButtons["right"]["Pressed"] = false; };
		LDT.CButtons["right"].DoClick = _ =>
		{
			LD_.MVYaw = LD_.MVYaw!.Value + 0.1;
			LD_.CVYaw = LD_.MVYaw;
			ReCalcViewAngles();
		};

		LDT.CButtons["default"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.CButtons["default"].SetPos( 205, 388 );
		LDT.CButtons["default"].SetSize( 75, 75 );
		LDT.CButtons["default"].SetImage( "sbep_icons/camera.vmt" );
		LDT.CButtons["default"].DoClick = _ =>
		{
			SetBaseViewAngles();
		};

		LDT.CButtons["Zplus"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.CButtons["Zplus"].SetPos( 285, 348 );
		LDT.CButtons["Zplus"].SetSize( 35, 35 );
		LDT.CButtons["Zplus"].SetImage( "sbep_icons/zoomin.vmt" );
		LDT.CButtons["Zplus"]["Hold"] = true;
		LDT.CButtons["Zplus"].OnMousePressedFn = () => { LDT.CButtons["Zplus"]["Pressed"] = true; };
		LDT.CButtons["Zplus"].OnMouseReleasedFn = () => { LDT.CButtons["Zplus"]["Pressed"] = false; };
		LDT.CButtons["Zplus"].DoClick = _ =>
		{
			LD_.MVRange = LD_.MVRange!.Value - 0.007;
			LD_.CVRange = LD_.MVRange;
			ReCalcViewAngles();
		};

		LDT.CButtons["Zminus"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.CButtons["Zminus"].SetPos( 165, 348 );
		LDT.CButtons["Zminus"].SetSize( 35, 35 );
		LDT.CButtons["Zminus"].SetImage( "sbep_icons/zoomout.vmt" );
		LDT.CButtons["Zminus"]["Hold"] = true;
		LDT.CButtons["Zminus"].OnMousePressedFn = () => { LDT.CButtons["Zminus"]["Pressed"] = true; };
		LDT.CButtons["Zminus"].OnMouseReleasedFn = () => { LDT.CButtons["Zminus"]["Pressed"] = false; };
		LDT.CButtons["Zminus"].DoClick = _ =>
		{
			LD_.MVRange = LD_.MVRange!.Value + 0.007;
			LD_.CVRange = LD_.MVRange;
			ReCalcViewAngles();
		};

		LDT.CButtons["RotC"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.CButtons["RotC"].SetPos( 165, 468 );
		LDT.CButtons["RotC"].SetSize( 35, 35 );
		LDT.CButtons["RotC"].SetImage( "sbep_icons/rotc.vmt" );
		LDT.CButtons["RotC"].DoClick = _ =>
		{
			LD_.MVYaw = LD_.MVYaw!.Value - 90;
			ReCalcViewAngles();
		};

		LDT.CButtons["RotAC"] = vgui.Create( "DImageButton", LDT.Frame );
		LDT.CButtons["RotAC"].SetPos( 285, 468 );
		LDT.CButtons["RotAC"].SetSize( 35, 35 );
		LDT.CButtons["RotAC"].SetImage( "sbep_icons/rotac.vmt" );
		LDT.CButtons["RotAC"].DoClick = _ =>
		{
			LD_.MVYaw = LD_.MVYaw!.Value + 90;
			ReCalcViewAngles();
		};

		return LDT;
	}

	//					CLIENT FUNCTIONS

	/// <summary>function LD.SBEP_OpenLiftDesignMenu(entLift): as a net.Receive handler it is given the length of the message, not an entity.</summary>
	public void SBEP_OpenLiftDesignMenu( object? entLift )
	{
		var CL = F.CL = LocalPlayer();
		CL["LiftDes"] = new LiftDesTable();
		if ( !(IsEntity( entLift ) && IsValid( entLift as Entity )) )
		{
			return;
		}

		var LiftSystem = F.LiftSystem = (Entity)entLift!;
		LD_.LiftSystem = LiftSystem;
		LD_.SBEPLDDM = CreateSBEPLiftDesignerMenu();
		LD_.DIR = "UP";

		LD_.SBEPLDDM.Frame["visible"] = true;
		LD_.SBEPLDDM.Frame.SetVisible( true );

		LD_.StartPos = LD_.LiftSystem.GetPos() + 60.45 * LD_.LiftSystem.GetUp(); // or Vector(0,0,0)

		SetBaseViewAngles();
		LD_.CVYaw = LD_.MVYaw;
		LD_.CVPitch = LD_.MVPitch;
		LD_.CVRange = LD_.MVRange;
		LD_.CBRange = 168.15;
		LD_.MBRange = 168.15;
		LD_.CHOffset = 0;
		LD_.PHOffset = 0;
		SetBaseViewAngles();
		LD_.PC = LD_.LiftSystem.GetNWInt( "SBEP_LiftPartCount" );
		SBEPDisableButtonsFirstTime();
	}
	// net.Receive("SBEP_OpenLiftDesignMenu_cl", LD.SBEP_OpenLiftDesignMenu): in Ensure

	public void SBEP_CloseLiftDesignMenu()
	{
		LD_.SBEPLDDM!.SFrame.Remove();
		LD_.SBEPLDDM!.Frame.Remove();
		LD_.SBEPLDDM = null;
	}
	// net.Receive("SBEP_CloseLiftDesignMenu_cl", LD.SBEP_CloseLiftDesignMenu): in Ensure

	public void SBEPDisableButtons()
	{
		var size = GetConVarNumber( "sbep_lift_designer_size" );

		var pos = net.ReadInt( 16 );
		LD_.PC = net.ReadInt( 16 );
		var CanDown = net.ReadBit();
		var type1 = net.ReadString();
		var type2 = net.ReadString();
		var typeC = net.ReadString();

		LD_.SBEPLDDM!.PButtons.Part[4].SetDisabled( size == 2 );
		LD_.SBEPLDDM!.PButtons.Special.B.SetDisabled( size == 2 );
		LD_.SBEPLDDM!.PButtons.Part[8].SetDisabled( pos == 1 );
		LD_.SBEPLDDM!.PButtons.Special.Part[2].SetDisabled( pos == 1 );
		LD_.SBEPLDDM!.BButtons["Delete"].SetDisabled( LD_.PC == 1 || (pos == 1 && BEM.Contains( type2 )) );
		LD_.SBEPLDDM!.BButtons["down"].SetDisabled( pos == 1 );
		LD_.SBEPLDDM!.BButtons["up"].SetDisabled( pos == LD_.PC );
		LD_.SBEPLDDM!.BButtons["Construct"].SetDisabled( pos != LD_.PC );
		LD_.SBEPLDDM!.SButtons["finish"].SetDisabled( (LD_.PC < 3) || BEM.Contains( type1 ) || BEM.Contains( typeC ) );
	}
	// net.Receive("SBEPDisableButtons_cl", LD.SBEPDisableButtons): in Ensure

	public void SBEPDisableButtonsFirstTime() //merge this into the other function somehow
	{
		var size = GetConVarNumber( "sbep_lift_designer_size" );
		LD_.SBEPLDDM!.PButtons.Part[4].SetDisabled( size == 2 );
		LD_.SBEPLDDM!.PButtons.Part[8].SetDisabled( true );
		LD_.SBEPLDDM!.PButtons.Special.B.SetDisabled( size == 2 );
		LD_.SBEPLDDM!.BButtons["Delete"].SetDisabled( true );
		LD_.SBEPLDDM!.BButtons["down"].SetDisabled( true );
		LD_.SBEPLDDM!.BButtons["up"].SetDisabled( true );
		LD_.SBEPLDDM!.SButtons["finish"].SetDisabled( true );
	}

	public void SetBaseViewAngles()
	{
		LD_.MVYaw = 45;
		LD_.MVPitch = 20;
		LD_.MVRange = 2.35;
		ReCalcViewAngles();
	}

	public void ReCalcViewAngles()
	{
		// if  not net.BytesWritten() == 0 then ...: `not` binds tighter than `==`, so this compares a boolean with 0 and is never true
		if ( Equals( !Lua.Truthy( net.BytesWritten() ), 0d ) ) LD_.MBRange = net.ReadFloat(); // net:ReadFloat()
		if ( F.LiftSystem != null && LD_.LiftSystem != null && IsValid( LD_.LiftSystem ) )
		{
			LD_.StartPos = LD_.LiftSystem.GetPos() + 60.45 * LD_.LiftSystem.GetUp(); // or Vector(0,0,0) --breaks stuff
		}
	}
	// net.Receive("SBEP_ReCalcViewAngles_LiftDesignMenu_cl", LD.ReCalcViewAngles): in Ensure

	// hook.Add("InitPostEntity", "GetSBEPLocalPlayer", function() CL = LocalPlayer() CL.LiftDes = {} end): in Ensure

	public void SBEPSetPHOffset()
	{
		LD_.PHOffset = net.ReadFloat(); // net:ReadFloat()
	}
	// net.Receive("SBEP_SetPHOffsetLiftDesignMenu_cl", LD.SBEPSetPHOffset): in Ensure

	object? SBEP_LiftCalcView( Entity ply, Vec3 origin, Ang angles, double fov )
	{
		var CL = F.CL;
		if ( CL == null || LiftDes == null ) return null;
		if ( LD_.MVYaw == null ) SetBaseViewAngles();
		if ( F.LiftSystem != null && CL != null )
		{
			if ( LD_.CVYaw != null && LD_.SBEPLDDM != null && LD_.SBEPLDDM.Frame != null && Lua.Truthy( LD_.SBEPLDDM.Frame["visible"] ) )
			{
				var view = new CalcViewTable();
				LD_.CVYaw = LD_.CVYaw + math.Clamp( LD_.MVYaw!.Value - LD_.CVYaw.Value, -2.5, 2.5 );
				LD_.CVPitch = LD_.CVPitch + math.Clamp( LD_.MVPitch!.Value - LD_.CVPitch!.Value, -2.5, 2.5 );
				LD_.CVRange = LD_.CVRange + math.Clamp( LD_.MVRange!.Value - LD_.CVRange!.Value, -5, 5 );
				LD_.CBRange = LD_.CBRange + math.Clamp( LD_.MBRange!.Value - LD_.CBRange!.Value, -5, 5 );
				LD_.CHOffset = LD_.CHOffset + math.Clamp( LD_.PHOffset!.Value - LD_.CHOffset!.Value, -5, 5 );

				LD_.CRVec = Vector( 1, 0, 0 );
				LD_.CRAng = Angle( -1 * LD_.CVPitch.Value, LD_.CVYaw.Value, LD_.CVPitch.Value );
				LD_.CRVec = LD_.CRVec.Rotate( LD_.CRAng ); // CL.LiftDes.CRVec:Rotate( CL.LiftDes.CRAng )
				LD_.MVOffset = LD_.CVRange.Value * LD_.CRVec * LD_.CBRange.Value;

				view.origin = LD_.StartPos + LD_.MVOffset + Vector( 0, 0, 1 ) * LD_.CHOffset.Value;
				view.angles = (-1 * LD_.MVOffset).Angle();

				return view;
			}
		}
		return null;
	}
	// hook.Add("CalcView", "SBEP_LiftDesigner_CalcView", SBEP_LiftCalcView): in Ensure

	/*function TOOL:GetViewModelPosition( pos , ang )
		if GetConVarNumber( "sbep_lift_designer_editing" ) == 1 then
			return Vector(0, 0, -1000), ang
		else
			return pos, ang
		end
	end*/

	bool? CLSendLift( Entity entLift )
	{
		if ( entLift.GetNWBool( "Sendable" ) )
		{
			SBEP_OpenLiftDesignMenu( entLift );
			RunConsoleCommand( "SBEP_LiftGetCamHeight_ser" );
			return true;
		}
		return null;
	}

	void CLDelayLift( Entity entLift )
	{
		timer.Simple( 0.1, () =>
		{
			// timerFunc(entLift): timerFunc is a nil global, calling it is an error of the Lua
			throw new InvalidOperationException( "attempt to call global 'timerFunc' (a nil value)" );
#pragma warning disable CS0162
			if ( CLSendLift( entLift ) != true )
			{
				CLDelayLift( entLift );
			}
#pragma warning restore CS0162
		} );
	}

	void CLNWLift( Entity entLift )
	{
		timer.Simple( 0.2, () =>
		{
			if ( IsValid( entLift ) && entLift.GetNWBool( "Sendable" ) && LocalPlayer() == entLift.GetOwner() )
			{
				SBEP_OpenLiftDesignMenu( entLift );
				RunConsoleCommand( "SBEP_LiftGetCamHeight_ser" );
				return; // return true
			}
		} );
	}
	// hook.Add("OnEntityCreated", "SBEPLiftCreateDelay", CLNWLift ): in Ensure

	// end

	public override void Think()
	{
		// if CLIENT then
		var CL = F.CL;
		if ( CL != null && LiftDes != null && LD_.SBEPLDDM != null )
		{
			foreach ( var B in LD_.SBEPLDDM.CButtons.Values.ToArray() )
			{
				if ( Lua.Truthy( B["Hold"] ) && Lua.Truthy( B["Pressed"] ) )
				{
					B.DoClick?.Invoke( B ); // B:DoClick()
				}
			}
		}
		// end
	}

	//					SERVER FUNCTIONS

	// if SERVER then

	// util.AddNetworkString x5: in Ensure

	public void SBEP_SetLiftPartType( Entity ply, string cmd, string[] args )
	{
		var n = SER( ply ).GetNWInt( "ActivePart" );
		var type = args.ElementAtOrDefault( 0 ) ?? "nil"; // tostring( args[1] )
		if ( PT( SER( ply ), n ) == null ) return;

		ConCommand( ply, "sbep_lift_designer_type " + type );
		PTx( SER( ply ), n ).SetPartType( type );
		SER( ply ).RefreshParts( n );

		ConCommand( ply, "SBEP_LiftGetCamHeight_ser" );
	}
	// concommand.Add( "SBEP_LiftSys_SetLiftPartType_ser" , SBEP_SetLiftPartType ): in Ensure

	public void SBEP_InvertLiftPart( Entity ply, string cmd, string[] args )
	{
		var n = SER( ply ).GetNWInt( "ActivePart" );
		if ( PT( SER( ply ), n ) == null ) return;
		PTx( SER( ply ), n ).Invert();
		ConCommand( ply, "SBEP_LiftGetCamHeight_ser" );
	}
	// concommand.Add( "SBEP_LiftSys_InvertLiftPart_ser" , SBEP_InvertLiftPart ): in Ensure

	public void SBEP_SetLiftPartYaw( Entity ply, string cmd, string[] args )
	{
		var n = SER( ply ).GetNWInt( "ActivePart" );
		if ( PT( SER( ply ), n ) == null ) return;
		PTx( SER( ply ), n ).RotatePartYaw( tonumber( args.ElementAtOrDefault( 0 ) ) ?? throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ) );
	}
	// concommand.Add( "SBEP_LiftSys_SetLiftPartYaw_ser" , SBEP_SetLiftPartYaw ): in Ensure

	public void SBEP_LiftCancelMenu( Entity ply, string cmd, string[] args )
	{
		SER( ply ).Remove();
		ConCommand( ply, "sbep_lift_designer_editing 0" );
	}
	// concommand.Add( "SBEP_LiftCancelMenu_ser" , SBEP_LiftCancelMenu ): in Ensure

	public void SBEP_LiftGetCamHeight( Entity ply, string cmd, string[] args )
	{
		var n = tonumber( args.ElementAtOrDefault( 0 ) );
		if ( n == null )
		{
			n = SER( ply ).GetNWInt( "ActivePart" );
		}
		SER( ply ).SetNWInt( "ActivePart", (int)n.Value );

		var C = SER( ply ).GetNWInt( "SBEP_LiftPartCount" );
		net.Start( "SBEP_SetPHOffsetLiftDesignMenu_cl" );
		net.WriteFloat( Convert.ToDouble( PTx( SER( ply ), n.Value ).PartData["HO"] ) );
		net.Send( ply );
		foreach ( var v in SER( ply ).PartTable )
		{
			v.SetRenderMode( RENDERMODE_TRANSCOLOR );
			v.SetColor( Color( 255, 255, 255, 255 ) );
		}
		if ( n == C )
		{
			PTx( SER( ply ), n.Value ).SetRenderMode( RENDERMODE_TRANSCOLOR );
			PTx( SER( ply ), n.Value ).SetColor( Color( 255, 255, 255, 180 ) );
		}
		else
		{
			PTx( SER( ply ), n.Value ).SetRenderMode( RENDERMODE_TRANSCOLOR );
			PTx( SER( ply ), n.Value ).SetColor( Color( 200, 255, 200, 255 ) );
			PTx( SER( ply ), C ).SetRenderMode( RENDERMODE_TRANSCOLOR );
			PTx( SER( ply ), C ).SetColor( Color( 255, 255, 255, 180 ) );
		}

		net.Start( "SBEP_ReCalcViewAngles_LiftDesignMenu_cl" );
		net.WriteFloat( PTx( SER( ply ), n.Value ).OBBMaxs().Length );
		net.Send( ply );

		SER( ply )["CanDown"] = false;
		if ( n == 1 && Lua.Truthy( SER( ply )["MDB"] ) )
		{
			var tracedata = new Trace();
			tracedata.start = PTx( SER( ply ), 1 ).GetPos();
			if ( Lua.Truthy( PTx( SER( ply ), 1 ).PartData.GetValueOrDefault( "Inv" ) ) )
			{
				tracedata.endpos = tracedata.start + 200 * PTx( SER( ply ), 1 ).GetUp();
			}
			else
			{
				tracedata.endpos = tracedata.start - 200 * PTx( SER( ply ), 1 ).GetUp();
			}
			tracedata.filter = new List<Entity> { SER( ply ), PTx( SER( ply ), 1 ) };
			var trace = util.TraceHull( tracedata );
			if ( !trace.Hit ) SER( ply )["CanDown"] = true;
		}
		net.Start( "SBEPDisableButtons_cl" );
		net.WriteInt( (int)n.Value, 16 );
		net.WriteInt( C, 16 );
		if ( Lua.Truthy( SER( ply )["CanDown"] ) )
		{
			net.WriteBit( true ); // net.WriteBit( 1 )
		}
		else net.WriteBit( false ); // net.WriteBit( 0 )
		net.WriteString( PTx( SER( ply ), 1 ).GetPartType()! );
		if ( C > 1 ) net.WriteString( PTx( SER( ply ), 2 ).GetPartType()! );
		if ( C > 2 ) net.WriteString( PTx( SER( ply ), C - 1 ).GetPartType()! );
		net.Send( ply );
	}
	// concommand.Add( "SBEP_LiftGetCamHeight_ser" , SBEP_LiftGetCamHeight ): in Ensure

	public void SBEP_LiftConstructPart( Entity ply, string cmd, string[] args )
	{
		var type = GetInfoOf( ply, "sbep_lift_designer_type" ); // ply:GetInfo( "sbep_lift_designer_type" )
		var n = tonumber( args.ElementAtOrDefault( 0 ) );
		var D = args.ElementAtOrDefault( 1 );
		/*if n == 1 and D == "DOWN" then
			local NP = LiftSystem_SER[ply]:CreatePart()
		end*/

		SER( ply ).SetNWInt( "ActivePart", (int)(n ?? throw new InvalidOperationException( "bad argument #2 to 'SetNWInt' (number expected, got nil)" )) );

		var NP = SER( ply ).CreatePart();
		SER( ply ).AddPartToTable( NP, (int)n.Value );
		NP.SetPartType( type );

		SER( ply ).RefreshParts( (int)n.Value );

		ConCommand( ply, "SBEP_LiftGetCamHeight_ser" );
	}
	// concommand.Add( "SBEP_LiftConstructPart_ser" , SBEP_LiftConstructPart ): in Ensure

	public void SBEP_LiftFinishSystem( Entity ply, string cmd, string[] args )
	{
		net.Start( "SBEP_CloseLiftDesignMenu_cl" );
		net.Send( ply );
		if ( SER( ply ).GetPartCount() > 1 )
		{
			SER( ply ).FinishSystem();
		}
		else
		{
			SER( ply ).Remove();
		}
		ConCommand( ply, "sbep_lift_designer_editing 0" );
	}
	// concommand.Add( "SBEP_LiftFinishSystem_ser" , SBEP_LiftFinishSystem ): in Ensure

	public void SBEP_LiftDeletePart( Entity ply, string cmd, string[] args )
	{
		var n = SER( ply ).GetNWInt( "ActivePart" );
		if ( n == 1 && BEM.Contains( PTx( SER( ply ), 2 ).GetPartType() ?? "" ) ) return;

		SER( ply ).RemovePartFromTable( n );
		SER( ply ).RefreshParts( 1 );

		var C = SER( ply ).GetPartCount();
		if ( n > C )
		{
			SER( ply ).SetNWInt( "ActivePart", C );
		}
		ConCommand( ply, "SBEP_LiftGetCamHeight_ser" );
	}
	// concommand.Add( "SBEP_LiftDeletePart_ser" , SBEP_LiftDeletePart ): in Ensure

	/// <summary>function MakeLift( Player, Data ): ents.Create( Data.Class ).</summary>
	public static Entity MakeLift( Entity Player, Dictionary<string, object?> Data )
	{
		var ent = ents.Create( (string)Data["Class"]! );
		// duplicator.DoGeneric( ent, Data ): GAP, the generic position/model of the dupe is applied by the engine layer
		ent.Spawn();

		// duplicator.DoGenericPhysics( ent, Player, Data ): GAP, as above

		return ent;
	}
	// duplicator.RegisterEntityClass( "sbep_elev_housing", MakeLift, "Data" ) / ( "sbep_elev_system", MakeLift, "Data" ): in the constructor

	// cleanup: hook.Add("PlayerDisconnected", "SBEPPlayerDisconnected", ...) in Ensure

	/*reset convars to defaults on load
	for k,v in pairs( ConVars ) do
	ply:ConCommand( "sbep_lift_designer_"..k , v )
	end*/

	// end

	public override bool LeftClick( TraceResult trace )
	{
		// if CLIENT then return end
		Ensure();

		var ply = GetOwner();
		F.Tools[ply] = this;
		var Editing = GetInfoNum( "sbep_lift_designer_editing", 0 );

		if ( Editing == 0 )
		{
			var startpos = trace.HitPos;
			// LiftSystem_SER[ply] = ents.Create( "sbep_elev_system" ) ... SetPos, SetAngles, SetModel: the engine entity of the scripted entity.
			// GAP: the host spawns the scripted entity itself once the engine entity exists, so the fields the Lua sets before :Spawn() go in as a hook it runs first.
			var host = SpaceHost.For( Env.World );
			host.PreSpawn["sbep_elev_system"] = e =>
			{
				var s = (SbepElevSystem)e;
				F.LiftSystem_SER[ply] = s;
				s.Skin = GetInfoNum( "sbep_lift_designer_skin", 0 );
				s.SetNWBool( "Sendable", true );
				s["PLY"] = ply;
				s.SetOwner( ply );
				// if CPPI and LiftSystem_SER[ply].CPPISetOwner then LiftSystem_SER[ply]:CPPISetOwner(ply) end   (CPPI is false)

				s.Usable = GetInfoNum( "sbep_lift_designer_enableuse", 0 ) == 1;
			};
			var ent = Env.MakeWireEnt( "sbep_elev_system", startpos + Vector( 0, 0, 4.65 ), Angle( 0, -90, 0 ), "models/smallbridge/elevators_small/sbselevp3.mdl", NoSettings2 );
			var sys = ent == null ? null : Scripted<SbepElevSystem>( ent ); // Scripted makes the scripted entity (the host runs the hook just before its Spawn)
			host.PreSpawn.Remove( "sbep_elev_system" );
			if ( sys == null ) return false;
			F.LiftSystem_SER[ply] = sys;

			sys.SetSystemSize( GetInfoNum( "sbep_lift_designer_size", 1 ) );

			var hatchconvar = GetInfoNum( "sbep_lift_designer_doors", 0 );
			sys.SystemTable["UseHatches"] = hatchconvar == 2;
			sys.SystemTable["UseDoors"] = hatchconvar == 3;
			sys.SetNWInt( "ActivePart", 1 );

			var NP = sys.CreatePart();
			sys.AddPartToTable( NP, 1 );
			NP.SetPartType( "M" );
			sys.RefreshParts( 1 );

			sys.PartTable[0].SetRenderMode( RENDERMODE_TRANSCOLOR );
			sys.PartTable[0].SetColor( Color( 255, 255, 255, 180 ) );

			ConCommand( ply, "sbep_lift_designer_editing 1" );

			return true;
		}
		return false;
	}

	public override bool RightClick( TraceResult trace )
	{
		return false;
	}

	public override bool Reload( TraceResult trace )
	{
		return false;
	}

	public override void BuildCPanel( Panel panel )
	{
		panel.SetSpacing( 10 );
		panel.SetName( "SBEP Lift System Designer" );

		var SkinTable = new[]
		{
			"Scrappers",
			"Advanced",
			"SlyBridge",
			"MedBridge2",
			"Jaanus",
		};

		var SLV = (DListView)vgui.Create( "DListView" );
		SLV.SetSize( 100, 101 );
		SLV.SetMultiSelect( false );
		SLV.AddColumn( "Skin" );
		SLV.OnClickLine = ( parent, line, isselected ) =>
		{
			parent.ClearSelection();
			line.SetSelected( true );
			RunConsoleCommand( "sbep_lift_designer_skin", (double)(line.GetID() - 1) );
		};

		foreach ( var v in SkinTable )
		{
			SLV.AddLine( v );
		}
		SLV.GetLine( 1 )!.SetSelected( true );
		RunConsoleCommand( "sbep_lift_designer_skin", 0d );
		panel.AddItem( SLV );

		var DoorTable = new[]
		{
			"None",
			"Shaft Hatches",
			"Floor Doors",
		};

		var DLV = (DListView)vgui.Create( "DListView" );
		DLV.SetSize( 100, 67 );
		DLV.SetMultiSelect( false );
		DLV.AddColumn( "Doors and Hatches" );
		DLV.OnClickLine = ( parent, line, isselected ) =>
		{
			parent.ClearSelection();
			line.SetSelected( true );
			RunConsoleCommand( "sbep_lift_designer_doors", (double)line.GetID() );
		};

		foreach ( var v in DoorTable )
		{
			DLV.AddLine( v );
		}
		DLV.GetLine( 1 )!.SetSelected( true );
		RunConsoleCommand( "sbep_lift_designer_doors", 1d );
		panel.AddItem( DLV );

		var SizeTable = new[]
		{
			"Small",
			"Large",
		};

		var SiLV = (DListView)vgui.Create( "DListView" );
		SiLV.SetSize( 100, 50 );
		SiLV.SetMultiSelect( false );
		SiLV.AddColumn( "Size" );
		SiLV.OnClickLine = ( parent, line, isselected ) =>
		{
			parent.ClearSelection();
			line.SetSelected( true );
			RunConsoleCommand( "sbep_lift_designer_size", (double)line.GetID() );
		};

		foreach ( var v in SizeTable )
		{
			SiLV.AddLine( v );
		}
		SiLV.GetLine( 1 )!.SetSelected( true );
		RunConsoleCommand( "sbep_lift_designer_size", 1d );
		panel.AddItem( SiLV );

		var UseCheckBox = vgui.Create( "DCheckBoxLabel" );
		UseCheckBox.SetText( "Enable Use Key on Housings" );
		UseCheckBox.SetTextColor( Color( 0, 0, 0, 255 ) );
		UseCheckBox.SetConVar( "sbep_lift_designer_enableuse" );
		UseCheckBox.SetValue( 0d );
		UseCheckBox.SizeToContents();
		panel.AddItem( UseCheckBox );

		var ResetLabel = vgui.Create( "DLabel" );
		ResetLabel.SetText( "This tool is still a prototype. If the tool bugs,\nyou may need to reset it with this button." );
		ResetLabel.SetTextColor( Color( 0, 0, 0, 255 ) );
		ResetLabel.SizeToContents();
		panel.AddItem( ResetLabel );

		var ResetButton = vgui.Create( "DButton" );
		ResetButton.SetSize( 100, 20 );
		ResetButton.SetText( "Reset" );
		ResetButton.DoClick = _ =>
		{
			RunConsoleCommand( "sbep_lift_designer_editing", 0d );
		};
		panel.AddItem( ResetButton );

		// SBEPDoc is a global that no file of the SBEP source defines (checked with grep over sources/): nil, so the block is skipped as in the Lua
		if ( SBEPDoc != null )
		{
			var HelpB = vgui.Create( "DButton" );
			HelpB.DoClick = _ =>
			{
				SBEPDoc.OpenPage( "Construction", "Lift Systems.txt" );
			};
			HelpB.SetText( "Lift Designer Help Page" );
			panel.AddItem( HelpB );
		}
	}
}
