using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// wire/tool_loader.lua
// WireToolObj is the typed Tools/WireTool.cs (LeftClick, LeftClick_Make/MakeEnt/Update/PostMake, Reload, UpdateGhost, Think, GetAngle, SetPos,
// CheckHitOwnClass, CheckMaxLimit, CheckValidModel, GetModel); this file is the rest of the Lua file: WireToolHelpers, WireToolSetup, the
// WireLinkedEntsRequest net messages and WireLib.SendMarks.
// GAPs (the toolgun host's, as for the CAF tool_helpers): WireToolObj:Create() / TOOL:CreateConVars() (the host registers ClientConVar),
// WireToolObj:DrawToolScreen, the surface fonts, CreateClientConVar and the spawnmenu option (client drawing), vgui ControlPresets
// (WireToolHelpers.MakePresetControl / MakeModelSizer / MakeModelSel record the call on the ToolPanel), debug.getinfo (TOOL.SourceFile).

/// <summary>The TOOL a stool file fills (WireToolObj:Create() made by WireToolSetup.open): the fields of tool_loader.lua over <see cref="WireTool"/>.</summary>
public sealed class WireToolObj : WireTool
{
	readonly string mode;
	public WireToolObj( string mode ) { this.mode = mode; }

	/// <summary>TOOL.Mode = "wire_"..s_mode</summary>
	public override string Mode => mode;
	/// <summary>TOOL.short_name = s_mode</summary>
	public string short_name = "";
	public override string ToolName => short_name;
	/// <summary>TOOL.Category</summary>
	public string? LuaCategory;
	public override string Category => LuaCategory ?? "Wire";
	/// <summary>TOOL.Wire_MultiCategories</summary>
	public List<string>? Wire_MultiCategories;
	public override IReadOnlyList<string>? MultiCategories => Wire_MultiCategories;
	/// <summary>TOOL.Name</summary>
	public string? Name;
	public override string DisplayName => Name ?? "";
	/// <summary>TOOL.PluralName</summary>
	public string? PluralNameField;
	public override string? PluralName => PluralNameField;
	/// <summary>TOOL.WireClass</summary>
	public string? WireClassField;
	public override string? WireClass => WireClassField;
	/// <summary>TOOL.LeftClick_Make = f_toolmakeent: function(self, trace, ply) ... return ent end</summary>
	public Func<WireToolObj, TraceResult, Entity, object?>? LeftClick_MakeFn;
	/// <summary>TOOL.SourceFile (debug.getinfo(2, "S").short_src)</summary>
	public string? SourceFile;
	/// <summary>TOOL.Wire_ToolMenuIcon (client)</summary>
	public string? Wire_ToolMenuIcon;
	/// <summary>TOOL.MaxLimitName / the sbox_max default of WireToolSetup.SetupMax</summary>
	public string? MaxLimitNameField;
	public override string MaxLimitName => MaxLimitNameField ?? base.MaxLimitName;
	public int MaxLimitDefault = 20;
	public override int MaxDefault => MaxLimitDefault;
	/// <summary>TOOL.ClientConVar</summary>
	public Dictionary<string, string> ClientConVarTbl = new();
	public override IReadOnlyDictionary<string, string> ClientConVar => ClientConVarTbl;
	/// <summary>TOOL.SingleLink (set by WireToolSetup.SetupLinking)</summary>
	public bool? SingleLinkField;
	public override bool? SingleLink => SingleLinkField;
	public string LinkedNameField = "entity";
	public override string LinkedName => LinkedNameField;
	string? Help( string prefix )
	{
		foreach ( var info in Information )
			if ( info.stage == 0 && (info.name == prefix || info.name == prefix + "_0") ) return info.text ?? (Lang.TryGetValue( "Tool." + Mode + "." + info.name, out var t ) ? t : null);
		return null;
	}
	public override string? LeftHelp => Information.Count == 0 ? base.LeftHelp : Help( "left" );
	public override string? RightHelp => Information.Count == 0 ? base.RightHelp : Help( "right" );
	public override string? ReloadHelp => Information.Count == 0 ? base.ReloadHelp : Help( "reload" );
	/// <summary>TOOL.Information: { name = "left_0", stage = 0 }, ...</summary>
	public List<(string name, int stage, string? text)> Information = new();
	/// <summary>The strings of language.Add the client side keeps.</summary>
	public readonly Dictionary<string, string> Lang = new();

	/// <summary>The Lua's multiple results of ENT:LinkEnt(ent): success, message.</summary>
	static (bool, string?) Pair( object? r ) => r switch
	{
		ValueTuple<bool, string?> t => (t.Item1, t.Item2),
		object?[] a => (Lua.Truthy( a.Length > 0 ? a[0] : null ), a.Length > 1 ? a[1] as string : null),
		_ => (Lua.Truthy( r ), null),
	};

	// ---- the functions a stool file assigns to TOOL (function TOOL:Name(...) ... end): null keeps the WireToolObj default ----
	/// <summary>function TOOL:GetConVars() return ... end: the positional arguments of ENT:Setup, as the Lua returns them.</summary>
	public Func<WireToolObj, object?[]>? GetConVarsFn;
	/// <summary>function TOOL:GetDataTables() return {...} end</summary>
	public Func<WireToolObj, IReadOnlyDictionary<string, object>>? GetDataTablesFn;
	/// <summary>function TOOL:LeftClick(trace)</summary>
	public Func<WireToolObj, TraceResult, bool>? LeftClickFn;
	/// <summary>function TOOL:RightClick(trace)</summary>
	public Func<WireToolObj, TraceResult, bool>? RightClickFn;
	/// <summary>function TOOL:Reload(trace)</summary>
	public Func<WireToolObj, TraceResult, bool>? ReloadFn;
	/// <summary>function TOOL:Think()</summary>
	public Action<WireToolObj>? ThinkFn;
	/// <summary>function TOOL:CheckHitOwnClass(trace)</summary>
	public Func<WireToolObj, TraceResult, bool>? CheckHitOwnClassFn;
	/// <summary>function TOOL:GetGhostAngle(trace)</summary>
	public Func<WireToolObj, TraceResult, Ang?>? GetGhostAngleFn;
	/// <summary>function TOOL:GetAngle(trace)</summary>
	public Func<WireToolObj, TraceResult, Ang>? GetAngleFn;
	/// <summary>function TOOL:GetGhostMin(min, trace)</summary>
	public Func<WireToolObj, Vec3, TraceResult, double?>? GetGhostMinFn;
	/// <summary>function TOOL:GetModel()</summary>
	public Func<WireToolObj, string>? GetModelFn;
	/// <summary>function TOOL:PostMake(ent, trace)</summary>
	public Action<WireToolObj, IGameEntity, TraceResult>? PostMakeFn;
	/// <summary>function TOOL:MakeEnt(ply, model, Ang, trace) return ent end</summary>
	public Func<WireToolObj, string, Ang, TraceResult, IGameEntity?>? MakeEntFn;
	/// <summary>function TOOL:LeftClick_Make(trace, ply)</summary>
	public Func<WireToolObj, TraceResult, Made>? LeftClick_MakeFn2;
	/// <summary>function TOOL:LeftClick_PostMake(ent, ply, trace)</summary>
	public Func<WireToolObj, Made, TraceResult, bool>? LeftClick_PostMakeFn;
	/// <summary>function TOOL:LeftClick_Update(trace)</summary>
	public Action<WireToolObj, TraceResult>? LeftClick_UpdateFn;
	/// <summary>function TOOL:PostMake_SetPos(ent, trace)</summary>
	public Action<WireToolObj, IGameEntity, TraceResult>? PostMake_SetPosFn;
	/// <summary>The WireToolObj.MakeEnt the file's own MakeEnt may call (WireToolObj.MakeEnt(self, ply, model, Ang, trace)).</summary>
	public IGameEntity? BaseMakeEnt( string model, Ang ang, TraceResult trace ) => base.MakeEnt( model, ang, trace );
	/// <summary>TOOL.NoLeftOnClass / NoGhostOn / ReloadSetsModel / GhostAngle / GhostMin / Model: the fields WireToolObj:LeftClick, GetAngle... read</summary>
	public bool NoLeftOnClassField, ReloadSetsModelField;
	public List<string> NoGhostOnField = new();
	public Ang? GhostAngleField;
	public char? GhostMinField;
	public string? ModelField;
	public override bool NoLeftOnClass => NoLeftOnClassField;
	public override IReadOnlyList<string> NoGhostOn => NoGhostOnField;
	public override bool ReloadSetsModel => ReloadSetsModelField;
	public override Ang? GhostAngle => GhostAngleField;
	public override char? GhostMin => GhostMinField;
	public override string? FallbackModel => ModelField;
	/// <summary>The Setup parameter names of the typed device classes by WireClass (see <see cref="WireToolArgs"/>).</summary>
	public override IReadOnlyDictionary<string, object> GetConVars() => GetConVarsFn == null ? base.GetConVars() : WireToolArgs.ToSettings( WireClass, GetConVarsFn( this ) );
	public override IReadOnlyDictionary<string, object> GetDataTables() => GetDataTablesFn == null ? base.GetDataTables() : GetDataTablesFn( this );
	public override bool LeftClick( TraceResult trace ) => LeftClickFn != null ? LeftClickFn( this, trace ) : base.LeftClick( trace );
	public override bool RightClick( TraceResult trace ) => RightClickFn != null ? RightClickFn( this, trace ) : base.RightClick( trace );
	public override bool Reload( TraceResult trace ) => ReloadFn != null ? ReloadFn( this, trace ) : base.Reload( trace );
	public override void Think() { if ( ThinkFn != null ) ThinkFn( this ); else base.Think(); }
	protected override bool CheckHitOwnClass( TraceResult trace ) => CheckHitOwnClassFn != null ? CheckHitOwnClassFn( this, trace ) : base.CheckHitOwnClass( trace );
	public override Ang GetAngle( TraceResult trace ) => GetAngleFn != null ? GetAngleFn( this, trace ) : base.GetAngle( trace );
	protected override Ang? GetGhostAngle( TraceResult trace ) => GetGhostAngleFn?.Invoke( this, trace );
	protected override double? GetGhostMin( Vec3 min, TraceResult trace ) => GetGhostMinFn?.Invoke( this, min, trace );
	public override string GetModel() => GetModelFn != null ? GetModelFn( this ) : base.GetModel();
	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace ) => MakeEntFn != null ? MakeEntFn( this, model, ang, trace ) : base.MakeEnt( model, ang, trace );
	protected override Made LeftClickMake( TraceResult trace ) => LeftClick_MakeFn2 != null ? LeftClick_MakeFn2( this, trace ) : base.LeftClickMake( trace );
	protected override bool LeftClickPostMake( Made made, TraceResult trace ) => LeftClick_PostMakeFn != null ? LeftClick_PostMakeFn( this, made, trace ) : base.LeftClickPostMake( made, trace );
	protected override void LeftClickUpdate( TraceResult trace ) { if ( LeftClick_UpdateFn != null ) LeftClick_UpdateFn( this, trace ); else base.LeftClickUpdate( trace ); }
	protected override void PostMakeSetPos( IGameEntity ent, TraceResult trace ) { if ( PostMake_SetPosFn != null ) PostMake_SetPosFn( this, ent, trace ); else base.PostMakeSetPos( ent, trace ); }
	protected override void PostMake( IGameEntity ent, TraceResult trace ) { if ( PostMakeFn != null ) PostMakeFn( this, ent, trace ); }

	/// <summary>self:CheckHitOwnClass(trace) / self:CheckMaxLimit() / self:LeftClick_Update(trace) / self:LeftClick_Make(trace): the WireToolObj methods a file's own functions call</summary>
	public bool CallCheckHitOwnClass( TraceResult trace ) => CheckHitOwnClass( trace );
	public bool CallCheckMaxLimit() => CheckMaxLimit();
	public void CallLeftClick_Update( TraceResult trace ) => LeftClickUpdate( trace );
	public Made CallBaseLeftClick_Make( TraceResult trace ) => base.LeftClickMake( trace );
	public bool CallBaseLeftClick_PostMake( Made made, TraceResult trace ) => base.LeftClickPostMake( made, trace );
	public void CallBasePostMake_SetPos( IGameEntity ent, TraceResult trace ) => base.PostMakeSetPos( ent, trace );
	/// <summary>TOOL:GetClientNumber(name)</summary>
	public double GetClientNumber( string name ) => Num( name );
	/// <summary>TOOL:GetClientBool(name)</summary>
	public bool GetClientBool( string name ) => Num( name ) != 0;
	/// <summary>TOOL:GetClientInfo(name)</summary>
	public string GetClientInfo( string name ) => Info( name );
	/// <summary>TOOL:GetOwner()</summary>
	public IGamePlayer GetOwner() => Owner;
	/// <summary>TOOL:GetStage() / SetStage(n)</summary>
	public int GetStage() => Stage;
	public void SetStage( int n ) => Stage = n;

	Entity? Shim( IGameEntity g ) => GmodWorld.For( Env.World ).Enter().Wrap( g );

	/// <summary>GAP (typed device layer): ENT:LinkEnt / UnlinkEnt / ClearEntities of a controller that is a typed device, not a shim Entity; the stool file sets them.</summary>
	public Func<IToolEnv, IGameEntity, IGameEntity, (bool Ok, string? Error)>? LinkFn, UnlinkFn;
	public Func<IToolEnv, IGameEntity, bool>? ClearEntitiesFn;
	public Action<IToolEnv, IGameEntity>? UnlinkAllFn;
	/// <summary>self.Controller:LinkEnt(ent)</summary>
	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => LinkFn != null ? LinkFn( Env, controller, target ) : Env.LookupDevice( controller ) is Wire.Entities.IE2Linkable lk ? (lk.E2Link( target ) ?? false, null) : Pair( Shim( controller )!.Call( "LinkEnt", Shim( target ) ) );
	/// <summary>self.Controller:UnlinkEnt(ent)</summary>
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => UnlinkFn != null ? UnlinkFn( Env, controller, target ) : Env.LookupDevice( controller ) is Wire.Entities.IE2Linkable lk ? (lk.E2Unlink( target ) ?? false, null) : Pair( Shim( controller )!.Call( "UnlinkEnt", Shim( target ) ) );
	/// <summary>if ent.ClearEntities then ent:ClearEntities() ... else ent:UnlinkEnt() end</summary>
	protected override bool ClearEntities( IGameEntity controller )
	{
		if ( ClearEntitiesFn != null ) return ClearEntitiesFn( Env, controller );
		if ( Env.LookupDevice( controller ) is Wire.Entities.IE2Linkable lk ) return lk.E2Clear();
		var e = Shim( controller )!;
		if ( !e.Has( "ClearEntities" ) ) return false;
		e.Call( "ClearEntities" );
		return true;
	}
	protected override void UnlinkAll( IGameEntity controller ) { if ( UnlinkAllFn != null ) UnlinkAllFn( Env, controller ); else Shim( controller )!.Call( "UnlinkEnt" ); }
}

public static class WireToolHelpers
{
	/// <summary>function WireToolHelpers.GetTOOL(mode, ply): the tool of the mode on the player's toolgun.</summary>
	public static WireTool? GetTOOL( string mode, Entity? ply = null ) => ply == null ? null : GmodTools.Of( ply, mode );
	/// <summary>function WireToolHelpers.GetActiveTOOL(mode, ply): only when the toolgun is the held weapon and its Mode is mode.</summary>
	public static WireTool? GetActiveTOOL( string mode, Entity? ply = null ) => ply == null ? null : GmodTools.Active( ply, mode );

	/// <summary>function WireToolHelpers.SetupSingleplayerClickHacks(TOOL) end -- empty stub outside of Singleplayer</summary>
	public static Action<WireToolObj> SetupSingleplayerClickHacks = _ => { };
}

/// <summary>The player's toolgun as the toolgun host gives it (GAP: the host owns the SWEP; set by it).</summary>
public static class GmodTools
{
	/// <summary>wep:GetToolObject(mode) of the player's gmod_tool</summary>
	public static Func<Entity, string, WireTool?>? ToolOf;
	/// <summary>ply:GetActiveWeapon() is a gmod_tool with Mode == mode: wep:GetToolObject(mode)</summary>
	public static Func<Entity, string, WireTool?>? ActiveToolOf;
	public static WireTool? Of( Entity ply, string mode ) => ToolOf?.Invoke( ply, mode );
	public static WireTool? Active( Entity ply, string mode ) => ActiveToolOf?.Invoke( ply, mode );
}

public static class WireToolSetup
{
	/// <summary>CLIENT; the stool files are loaded by the toolgun host (SERVER) with or without a GmodWorld.</summary>
	/// <summary>The realm of the file being run: the toolgun host is the server; ForceClient re-runs a file as the client (Information, language strings). The world a thread last entered is NOT consulted: pooled test threads keep a stale one.</summary>
	public static bool IsClient => ForceClient;
	/// <summary>Set while WireStools runs a file in the CLIENT realm (the toolgun host takes the toolgun texts from that run).</summary>
	[ThreadStatic] public static bool ForceClient;
	/// <summary>The global TOOL of the Lua while a stool file is being set up.</summary>
	[ThreadStatic] public static WireToolObj? TOOL;
	/// <summary>SWEP.Tool[mode]</summary>
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, WireToolObj> SWEP_Tool = new();
	[ThreadStatic] public static string? cat;
	[ThreadStatic] public static List<string>? Wire_MultiCategories;

	/// <summary>sets the ToolCategory for every wire tool made fallowing its call</summary>
	public static void setCategory( string s_cat, params string[] categories )
	{
		cat = s_cat;
		Wire_MultiCategories = categories.Length > 0 ? categories.ToList() : null;
	}

	/// <summary>Sets the icon for the current tool</summary>
	public static void setToolMenuIcon( string icon )
	{
		if ( !WireToolSetup.IsClient ) return;
		TOOL!.Wire_ToolMenuIcon = icon;
	}

	/// <summary>makes a new TOOL</summary>
	public static WireToolObj open( string s_mode, string s_name, string? s_class = null, Func<WireToolObj, TraceResult, Entity, object?>? f_toolmakeent = null, string? s_pluralname = null )
	{
		// close the previous TOOL if not done so already
		if ( TOOL != null ) close();

		// make new TOOL object
		TOOL = new WireToolObj( "wire_" + s_mode );

		// default vars,
		TOOL.short_name = s_mode;
		TOOL.LuaCategory = cat;
		TOOL.Wire_MultiCategories = Wire_MultiCategories;
		TOOL.Name = s_name;
		TOOL.PluralNameField = s_pluralname;
		TOOL.WireClassField = s_class;
		if ( f_toolmakeent != null ) TOOL.LeftClick_MakeFn = f_toolmakeent;
		return TOOL;
	}

	/// <summary>closes and saves the open TOOL obj</summary>
	public static WireToolObj close()
	{
		// TOOL:CreateConVars(): GAP, the host registers TOOL.ClientConVar (mode_name)
		if ( GmodWorld.CurrentOrNull == null || hook.Run( "PreRegisterTOOL", TOOL, TOOL!.Mode ) is not false ) // the typed host loads the file without a world: no hooks yet
		{
			SWEP_Tool[TOOL.Mode] = TOOL;
		}
		var closed = TOOL;
		TOOL = null;
		return closed;
	}

	/// <summary>optional function to add the basic language for basic tools</summary>
	public static void BaseLang()
	{
		if ( WireToolSetup.IsClient )
		{
			TOOL!.Lang["undone_" + TOOL.WireClass] = "Undone Wire " + TOOL.Name;
			if ( TOOL.PluralName != null )
			{
				TOOL.Lang["Cleanup_" + TOOL.WireClass] = "Wire " + TOOL.PluralName;
				TOOL.Lang["Cleaned_" + TOOL.WireClass] = "Cleaned Up Wire " + TOOL.PluralName;
			}
			foreach ( var info in TOOL.Information )
			{
				if ( info.text != null ) TOOL.Lang["Tool." + TOOL.Mode + "." + info.name] = info.text;
			}
		}
		if ( GmodWorld.CurrentOrNull != null ) cleanup.Register( TOOL!.WireClass! ); // the typed host registers the cleanup types itself
	}

	public static void SetupMax( int i_limit, string? s_maxlimitname = null, string? s_warning = null )
	{
		TOOL!.MaxLimitNameField = s_maxlimitname ?? TOOL.WireClass!.Substring( 5 ) + "s"; // TOOL.WireClass:sub(6).."s"
		s_warning ??= "You've hit the Wire " + TOOL.PluralName + " limit!";
		if ( WireToolSetup.IsClient )
		{
			TOOL.Lang["SBoxLimit_" + TOOL.MaxLimitNameField] = s_warning;
			// AddWireAdminMaxDevice(TOOL.PluralName, TOOL.MaxLimitName): the admin menu (client drawing, GAP)
		}
		else
		{
			TOOL.MaxLimitDefault = i_limit; // CreateConVar("sbox_max"..TOOL.MaxLimitName, i_limit): the host creates it from MaxDefault
		}
	}

	/// <summary>
	/// Sets up a tool with RightClick, Reload, and DrawHUD functions that link/unlink entities
	/// The SENT should have ENT:LinkEnt(e), ENT:UnlinkEnt(e), and ENT:ClearEntities()
	/// It should also send ENT.Marks to the client via WireLib.SendMarks(ent)
	/// Pass it true to disable linking multiple entities (ie for Pod Controllers)
	/// RightClick / Reload / Think are WireTool's linking versions (LinkRightClick, LinkReload, Think) once SingleLink is set.
	/// </summary>
	public static void SetupLinking( bool SingleLink = false, string? linkedname = null )
	{
		TOOL!.SingleLinkField = SingleLink;
		linkedname ??= "entity";
		TOOL.LinkedNameField = linkedname;
		if ( WireToolSetup.IsClient )
		{
			if ( TOOL.Information.Count == 0 )
			{
				TOOL.Information = new()
				{
					( "left_0", 0, null ), ( "right_0", 0, null ), ( "reload_0", 0, null ), ( "right_1", 1, null ), ( "right_2", 2, null ),
				};
				if ( !SingleLink )
				{
					TOOL.Information.Add( ( "info_1", 1, null ) );
					TOOL.Information.Add( ( "info_2", 2, null ) );
					TOOL.Information.Add( ( "reload_2", 2, null ) );
				}
			}

			TOOL.Lang["Tool." + TOOL.Mode + ".left_0"] = "Create/Update " + TOOL.Name;
			TOOL.Lang["Tool." + TOOL.Mode + ".right_0"] = "Select a " + TOOL.Name + " to link";
			TOOL.Lang["Tool." + TOOL.Mode + ".reload_0"] = "Unlink everything from a " + TOOL.Name;
			TOOL.Lang["Tool." + TOOL.Mode + ".right_1"] = "Now select the " + linkedname + " to link to";
			TOOL.Lang["Tool." + TOOL.Mode + ".right_2"] = "Now select the " + linkedname + " to unlink";

			if ( !SingleLink )
			{
				TOOL.Lang["Tool." + TOOL.Mode + ".info_1"] = "Hold shift to link to more";
				TOOL.Lang["Tool." + TOOL.Mode + ".info_2"] = "Hold shift to unlink from more";
				TOOL.Lang["Tool." + TOOL.Mode + ".reload_2"] = "Reload on the same controller again to clear all linked entities.";
			}
			// TOOL:DrawHUD(): the yellow lines from the controller to controller.WireLinkedEnts (surface.DrawLine) and the 1 s request
			// net.Start("WireLinkedEntsRequest"): client drawing, GAP (the request is WireLib.RequestLinkedEnts below)
		}
	}
}

public static partial class WireLib
{
	/// <summary>
	/// The file level of tool_loader.lua after the setup tables: the net messages that transmit the yellow lines showing links between
	/// controllers and ents, as used by the Adv Entity Marker (both realms; WireToolHelpers' singleplayer click hack is a net string too).
	/// </summary>
	public static void LoadToolLoader()
	{
		// if game.SinglePlayer() then if SERVER then util.AddNetworkString("wire_singleplayer_tool_wtfgarry") ...
		if ( game.SinglePlayer() ) util.AddNetworkString( "wire_singleplayer_tool_wtfgarry" );

		util.AddNetworkString( "WireLinkedEntsRequest" );
		net.Receive( "WireLinkedEntsRequest", ( int netlen, Entity? ply ) =>
		{
			var controller = net.ReadEntity();
			if ( !IsValid( controller ) ) return;

			if ( controller!.Has( "PrepareMarksData" ) ) controller.Call( "PrepareMarksData" );
			if ( controller["WireLinkedEnts"] is not List<Entity> linkedEnts ) return;

			net.Start( "WireLinkedEntsRequest" );
			net.WriteEntity( controller );
			net.WriteUInt( linkedEnts.Count, MAX_EDICT_BITS );

			foreach ( var linked in linkedEnts )
			{
				net.WriteEntity( linked );
			}
			net.Send( ply );
		} );
	}

	/// <summary>The CLIENT half of the same net receiver.</summary>
	public static void LoadToolLoaderClient()
	{
		net.Receive( "WireLinkedEntsRequest", ( int netlen ) =>
		{
			var controller = net.ReadEntity();

			if ( IsValid( controller ) )
			{
				var list = new List<Entity>();
				controller!["WireLinkedEnts"] = list;

				for ( int i = 1, n = net.ReadUInt( MAX_EDICT_BITS ); i <= n; i++ )
				{
					var linked = net.ReadEntity();

					if ( IsValid( linked ) )
					{
						list.Add( linked! );
					}
				}
			}
		} );
	}
}
