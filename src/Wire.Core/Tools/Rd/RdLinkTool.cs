using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Ent;
using static Wire.Gmod.Gmod;
using CoreTool = Wire.Tools.WireTool;

namespace Wire.Tools;

/// <summary>
/// ToolObj of GMod (the TOOL table the stool files of lua/weapons/gmod_tool/stools fill) for the Spacebuild stools: TOOL.* fields, SetObject, GetEnt, GetPos,
/// NumObjects, ClearObjects, SetStage, GetOwner, GetClientInfo. They work on the scripted Spacebuild entities
/// (<see cref="Entity"/> standing on the engine entities, see <see cref="SpaceHost"/>) and on the RD addon.
/// GAPs, all in the toolgun host (the host reads these members; none of them has a Lua body):
///  - `TOOL:CreateConVars()` (convars of TOOL.ClientConVar as mode_name), `TOOL.Tab` / the spawn menu (<see cref="Tab"/>, <see cref="Category"/> are kept),
///    `cleanup.Register`, `SWEP.Tool[mode]` registration (ToolsGroupSpace.All).
///  - `language.Add(...)` of the CLIENT block: the strings are kept in <see cref="Lang"/> and given to the shim's language library (<see cref="LanguageAdd"/>);
///    the tool object is both server and client here, so a CLIENT block runs.
///  - `self:GetOwner():SendLua("GAMEMODE:AddNotify(text, 0, 7 /* NOTIFY_GENERIC */);")` is <see cref="AddNotify"/>: the host's notification (IToolEnv.Notify), the client
///    GAMEMODE does not exist.
///  - the panel (`TOOL.BuildCPanel(panel)`) is recorded as data by <see cref="ToolPanel"/> (S&amp;box has no DForm).
/// </summary>
public abstract class RdLinkTool : CoreTool
{
	// ---- TOOL.* of the stool files ----
	/// <summary>TOOL.Mode is ToolName (the stool file name); TOOL.Category is <see cref="Category"/>.</summary>
	public override string Mode => ToolName;
	/// <summary>TOOL.Name ("#Link Tool": a language key without a translation shows the text after #).</summary>
	public string? Name;
	/// <summary>TOOL.Command / TOOL.ConfigName</summary>
	public string? Command = null, ConfigName = "";
	/// <summary>TOOL.Tab</summary>
	public string? Tab;
	/// <summary>TOOL.AddToMenu</summary>
	public bool AddToMenu = true;
	/// <summary>TOOL.Category</summary>
	public string Category_ = "";
	public override string Category => Category_;
	public override int MaxDefault => 0;
	public override string DisplayName => Lang.TryGetValue( "tool." + Mode + ".name", out var n ) ? n : Name?.TrimStart( '#' ) ?? "";
	public override string? LeftHelp => Lang.TryGetValue( "tool." + Mode + ".0", out var s ) ? s : null;

	/// <summary>The language.Add strings of the stool (key to text).</summary>
	public readonly Dictionary<string, string> Lang = new();
	/// <summary>language.Add(key, text)</summary>
	protected void LanguageAdd( string key, string text ) { Lang[key] = text; language.Add( key, text ); }

	/// <summary>TOOL.ClientConVar[name] = value, in declaration order.</summary>
	public readonly Dictionary<string, string> ClientConVarTable = new();
	public override IReadOnlyDictionary<string, string> ClientConVar => ClientConVarTable;

	/// <summary>if (CLIENT and GetConVarNumber("CAF_UseTab") == 1) then TOOL.Tab = "Custom Addon Framework" end</summary>
	protected void SetTab()
	{
		if ( CLIENT && GetConVarNumber( "CAF_UseTab" ) == 1 ) Tab = "Custom Addon Framework";
	}

	/// <summary>function TOOL.BuildCPanel( panel ): the stool fills the recorded panel.</summary>
	public virtual void BuildCPanel( ToolPanel panel ) { }

	// ---- ToolObj ----
	protected readonly List<ToolObject> Objects = new();
	/// <summary>TOOL:NumObjects().</summary>
	public int NumObjects => Objects.Count;
	/// <summary>TOOL:SetObject(n, trace.Entity, trace.HitPos, trace.Entity:GetPhysicsObjectNum(trace.PhysicsBone), trace.PhysicsBone, trace.HitNormal).</summary>
	protected void SetObject( int iNum, TraceResult t, Vec3? pos = null ) { var o = ToolObject.From( t, pos ); if ( iNum - 1 < Objects.Count ) Objects[iNum - 1] = o; else Objects.Add( o ); }
	/// <summary>TOOL:GetEnt(n).</summary>
	protected Entity GetEnt( int n ) => E( Objects[n - 1].Ent );
	/// <summary>TOOL:GetPos(n).</summary>
	protected Vec3 GetPos( int n ) => Objects[n - 1].WPos;
	/// <summary>TOOL:ClearObjects().</summary>
	protected void ClearObjects() { Objects.Clear(); Stage = 0; }
	/// <summary>TOOL:SetStage(n).</summary>
	protected void SetStage( int n ) => Stage = n;
	/// <summary>TOOL:GetClientNumber(name).</summary>
	protected double GetClientNumber( string name ) => Env.ConVars.Num( name );
	/// <summary>self:GetOwner():SendLua( "GAMEMODE:AddNotify('text', 0, 7 /* NOTIFY_GENERIC */);" )</summary>
	protected void AddNotify( string text ) => Env.Notify( text, 0, 7 /* NOTIFY_GENERIC */ );
	/// <summary>self:GetOwner(): the player as the shim entity.</summary>
	protected Entity GetOwner() => GmodWorld.For( Env.World ).Enter().Wrap( Env.Owner );
	/// <summary>TOOL:GetClientInfo(name).</summary>
	protected string GetClientInfo( string name ) => Env.ConVars.Info( name );
	/// <summary>The scripted entity of an engine entity: the one standing on its device (SpaceHost), else the plain wrapper of GmodWorld.</summary>
	protected Entity E( IGameEntity? e )
	{
		if ( e == null ) throw new InvalidOperationException( "attempt to index a NULL entity" );
		if ( Env.LookupDevice( e ) is SpaceDevice sd && sd.Scripted is { } scripted ) return scripted;
		return GmodWorld.For( Env.World ).Enter().Wrap( e );
	}
	/// <summary>CAF.GetAddon("Resource Distribution")</summary>
	protected RD RDAddon => RD.Of( Env.World );
	protected bool IsValidPhysicsObject( IGameEntity? e, double bone ) => Env.IsValidPhysicsObject( e, (int)bone );
	/// <summary>trace.Entity:IsValid() and trace.Entity:IsPlayer()</summary>
	protected static bool IsPlayerHit( TraceResult t ) => t.Entity is { IsValid: true } e && e.IsPlayer();
	/// <summary>table.Count(RD.GetEntityTable(ent)) > 0</summary>
	protected bool HasTable( Entity e ) => RDAddon.GetEntityTable( e ).ent != null;
	protected static bool T( object? v ) => Truthy( v );
	protected static double N( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, string s => tonumber( s ) ?? 0, _ => 0 };
	protected static double Netid( Entity e ) => N( e["netid"] );
	protected static double Range( Entity e ) => N( e["range"] );
	protected static double Distance( Vec3 a, Vec3 b ) => SourceMath.Distance( a, b );
}
