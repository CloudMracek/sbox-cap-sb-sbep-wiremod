using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Tools;

/// <summary>TOOL.EnableFunc / group.EnableFunc / devinfo.EnableFunc: function(ply) return true or false end.</summary>
public delegate bool ToolEnableFunc( Entity? ply );

/// <summary>
/// group.func / devinfo.func: function(ent, type, sub_type, devinfo, Extra_Data, ent_extras) ... return mass, maxhealth end
/// (the sizing function of a device group; either result may be nil).
/// </summary>
public delegate (double? mass, double? maxhealth) DeviceFunc( Entity ent, string type, string sub_type, Tbl devinfo, Tbl? Extra_Data, Tbl ent_extras );

/// <summary>TOOL.MakeFunc (DevSelect = true): function(ply, Ang, Pos, class, type, sub_type, model, Frozen, Extra_Data, Data).</summary>
public delegate Entity? ToolMakeFunc( Entity ply, Ang ang, Vec3 pos, string? @class, string? type, string? sub_type, string? model, bool? frozen, Tbl? Extra_Data, Tbl? Data );

/// <summary>TOOL.MakeFunc (DevSelect = false): function(ply, Ang, trace.HitPos, Frozen, Extra_Data).</summary>
public delegate Entity? ToolMakeFuncPlain( Entity ply, Ang ang, Vec3 pos, bool frozen, Tbl? Extra_Data );

/// <summary>TOOL.MakeEnt = CAFEnts.MakeEnt: function(tool, ply, Ang, Pos, class, type, sub_type, model, frozen, Extra_Data, Data).</summary>
public delegate Entity? ToolMakeEnt( CafToolObj tool, Entity ply, Ang ang, Vec3 pos, string? @class, string? type, string? sub_type, string? model, bool? frozen, Tbl? Extra_Data, Tbl? Data );

/// <summary>
/// The TOOL table of a CAF stool: what ToolObj:Create() makes in the Lua (CAFToolSetup.open) and the stool file fills with TOOL.* fields.
/// The fields carry the names of the Lua; the engine side (the toolgun host) drives it through <see cref="WireTool"/>:
/// LeftClick / RightClick / Reload / UpdateGhost / Think are TOOL.LeftClick = CAFTool.LeftClick etc.
/// </summary>
public sealed class CafToolObj : WireTool
{
	readonly string mode;
	public CafToolObj( string s_toolmode ) { mode = s_toolmode; }

	// ---- TOOL.* (tool_helpers.lua documents them) ----
	/// <summary>TOOL.Mode</summary>
	public override string Mode => mode;
	/// <summary>TOOL.Command = nil / TOOL.ConfigName = ""</summary>
	public string? Command = null;
	public string ConfigName = "";
	/// <summary>TOOL.Category (the member of WireTool of the same name reads it).</summary>
	public string LuaCategory = "";
	public string? Name;
	public string? DeviceName, DeviceNamePlural, ClassName;
	public bool DevSelect;
	public string? CCVar_type, CCVar_sub_type, CCVar_model;
	public bool Limited;
	public string? LimitName;
	public double Limit;
	public bool AdminOnly;
	public bool NoRepair;
	public new bool NoLeftOnClass;
	public List<object?>? NoLeftClickOn;
	public List<object?>? CanUpdateClassList;
	public string? Model;
	/// <summary>TOOL.GhostAngle / TOOL.GetGhostAngle(self, Ang) / TOOL.GhostMin / TOOL.GetGhostMin(self, min) / TOOL.GetGhostOffset(self, HitPos, Ang)</summary>
	public Ang? GhostAngle_;
	public Func<CafToolObj, Ang, Ang>? GetGhostAngle_;
	public string? GhostMin_;
	public Func<CafToolObj, Vec3, double>? GetGhostMin_;
	public Func<CafToolObj, Vec3, Ang, Vec3>? GetGhostOffset;
	/// <summary>TOOL.ToolMakeEnt(self, trace, ply): true, an entity, nil or false.</summary>
	public Func<CafToolObj, TraceResult, Entity, object?>? ToolMakeEnt;
	public ToolEnableFunc? EnableFunc;
	public Tbl? ExtraCCVars;
	public Action<CafToolObj, ToolPanel>? ExtraCCVarsCP;
	public Func<CafToolObj, Tbl?>? GetExtraCCVars;
	public Tbl? Renamed;
	public Tbl? Devices;
	public List<object?>? DevClasses;
	public Delegate? MakeFunc;
	public ToolMakeEnt? MakeEnt;
	/// <summary>TOOL.ClientConVar: name to default (numbers or strings).</summary>
	public Tbl? ClientConVarTbl;
	/// <summary>TOOL.BuildCPanel(panel), set by CAFToolSetup.MakeCP.</summary>
	public Action<ToolPanel>? BuildCPanel;
	/// <summary>The strings of language.Add the client side keeps (tool.&lt;mode&gt;.name / .desc / .0, undone_, Cleanup_, Cleaned_, SBoxLimit_).</summary>
	public readonly Dictionary<string, string> Lang = new();

	// ---- WireTool ----
	public override string ToolName => mode;
	public override string Category => LuaCategory;
	public override string DisplayName => Lang.TryGetValue( "tool." + mode + ".name", out var n ) ? n : Name ?? "";
	public override string? LeftHelp => Lang.TryGetValue( "tool." + mode + ".0", out var s ) && s != "" ? s : null;
	public override int MaxDefault => Limited && Limit >= 0 ? (int)Limit : 0;
	public override string MaxLimitName => LimitName ?? mode;

	IReadOnlyDictionary<string, string>? cv;
	/// <summary>TOOL.ClientConVar with the values as the convar strings (a number as Lua's tostring).</summary>
	public override IReadOnlyDictionary<string, string> ClientConVar
	{
		get
		{
			var d = new Dictionary<string, string>();
			if ( ClientConVarTbl != null ) foreach ( var kv in ClientConVarTbl ) d[kv.Key] = kv.Value is double n ? Lua.Num( n ) : kv.Value is bool b ? (b ? "1" : "0") : kv.Value?.ToString() ?? "";
			return cv = d;
		}
	}

	// ---- the names the Lua uses on self ----
	/// <summary>self:GetOwner(): the player as the shim entity.</summary>
	public Entity GetOwner() => GmodWorld.For( Env.World ).Enter().Wrap( Env.Owner );
	public string GetClientInfo( string name ) => Info( name );
	public double GetClientNumber( string name ) => Num( name );
	public IGamePlayer OwnerPlayer => Owner;

	// ---- the scripted entity stands on a game entity: the ones the engine calls (weld, undo, position) take the game entity ----
	static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, IGameEntity> games = new();
	/// <summary>The engine entity a made scripted entity stands on (what ent:SetPos / constraint.Weld / undo.AddEntity act on).</summary>
	public static IGameEntity? GameOf( Entity? e ) => e != null && games.TryGetValue( e, out var g ) ? g : e?.Backing;
	public static void SetGameOf( Entity e, IGameEntity g ) => games.AddOrUpdate( e, g );

	// ---- TOOL.LeftClick = CAFTool.LeftClick etc. ----
	public override bool LeftClick( TraceResult trace ) => CAFTool.LeftClick( this, trace );
	public override bool RightClick( TraceResult trace ) => CAFTool.RightClick( this, trace );
	/// <summary>if not TOOL.NoRepair then TOOL.Reload = CAFTool.Reload end: without it the tool does nothing.</summary>
	public override bool Reload( TraceResult trace ) => !NoRepair && CAFTool.Reload( this, trace );
	public override (Ang Angle, Vec3 Pos)? UpdateGhost( IGameEntity ghost, TraceResult trace ) => CAFTool.UpdateGhost( this, ghost, trace );
	public override void Think() => CAFTool.Think( this );
	/// <summary>CAFTool.Think: `self.Model or self:GetClientInfo("model")` is the model of the ghost.</summary>
	public override string GetModel() => Model ?? Info( "model" );
}
