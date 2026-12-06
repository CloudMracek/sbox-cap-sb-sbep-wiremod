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

	Entity? Shim( IGameEntity g ) => GmodWorld.For( Env.World ).Enter().Wrap( g );

	/// <summary>self.Controller:LinkEnt(ent)</summary>
	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => Pair( Shim( controller )!.Call( "LinkEnt", Shim( target ) ) );
	/// <summary>self.Controller:UnlinkEnt(ent)</summary>
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => Pair( Shim( controller )!.Call( "UnlinkEnt", Shim( target ) ) );
	/// <summary>if ent.ClearEntities then ent:ClearEntities() ... else ent:UnlinkEnt() end</summary>
	protected override bool ClearEntities( IGameEntity controller )
	{
		var e = Shim( controller )!;
		if ( !e.Has( "ClearEntities" ) ) return false;
		e.Call( "ClearEntities" );
		return true;
	}
	protected override void UnlinkAll( IGameEntity controller ) => Shim( controller )!.Call( "UnlinkEnt" );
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
	/// <summary>The global TOOL of the Lua while a stool file is being set up.</summary>
	public static WireToolObj? TOOL;
	/// <summary>SWEP.Tool[mode]</summary>
	public static readonly Dictionary<string, WireToolObj> SWEP_Tool = new();
	public static string? cat;
	public static List<string>? Wire_MultiCategories;

	/// <summary>sets the ToolCategory for every wire tool made fallowing its call</summary>
	public static void setCategory( string s_cat, params string[] categories )
	{
		cat = s_cat;
		Wire_MultiCategories = categories.Length > 0 ? categories.ToList() : null;
	}

	/// <summary>Sets the icon for the current tool</summary>
	public static void setToolMenuIcon( string icon )
	{
		if ( !GmodWorld.Current.IsClient ) return;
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
	public static void close()
	{
		// TOOL:CreateConVars(): GAP, the host registers TOOL.ClientConVar (mode_name)
		if ( hook.Run( "PreRegisterTOOL", TOOL, TOOL!.Mode ) is not false )
		{
			SWEP_Tool[TOOL.Mode] = TOOL;
		}
		TOOL = null;
	}

	/// <summary>optional function to add the basic language for basic tools</summary>
	public static void BaseLang()
	{
		if ( GmodWorld.Current.IsClient )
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
		cleanup.Register( TOOL!.WireClass! );
	}

	public static void SetupMax( int i_limit, string? s_maxlimitname = null, string? s_warning = null )
	{
		TOOL!.MaxLimitNameField = s_maxlimitname ?? TOOL.WireClass!.Substring( 5 ) + "s"; // TOOL.WireClass:sub(6).."s"
		s_warning ??= "You've hit the Wire " + TOOL.PluralName + " limit!";
		if ( GmodWorld.Current.IsClient )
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
		if ( GmodWorld.Current.IsClient )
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
