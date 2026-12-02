using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Sbep;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>Optional engine queries of the SBEP stools.</summary>
public interface IToolEnvSbep
{
	/// <summary>util.TraceHull(start, endpos) with the filter did not hit anything.</summary>
	bool HullClear( Vec3 start, Vec3 end, IReadOnlyList<IGameEntity?> filter ) => false;
}

/// <summary>
/// Base of the SBEP stools (spacebuild_sbep/lua/weapons/gmod_tool/stools): the TOOL table of a stool file (TOOL.Category, TOOL.Tab, TOOL.Name,
/// TOOL.Command, TOOL.ConfigName, TOOL.ClientConVar, language.Add strings, TOOL.BuildCPanel) and the names the Lua uses on self. The stool name is the mode.
/// GAPs, all in the toolgun host:
///  - `TOOL:CreateConVars()`: the host makes the convars of TOOL.ClientConVar as mode_name; <see cref="CreateConVars"/> does it for the shim world of a panel.
///  - the CLIENT block of a stool file (language.Add, usermessage.Hook) runs on the tool object, which is server and client here.
///  - `umsg.Start(name, RecipientFilter():AddPlayer(ply))`: the shim's umsg reaches the usermessage.Hook of the stool through <see cref="BridgeUserMessages"/>.
///  - `undo.Create / undo.AddEntity / undo.SetPlayer / undo.Finish` are <see cref="UndoCreate"/> and friends, which hand the entry to IToolEnv.Undo.
///  - `ents.Create( class ) ... :Spawn()` of a scripted entity is IToolEnv.MakeWireEnt, which spawns the scripted entity on its engine device.
/// </summary>
public abstract class SbepTool : WireTool
{
	// ---- TOOL.* of the stool files ----
	/// <summary>TOOL.Mode is ToolName (the stool file name).</summary>
	public override string Mode => ToolName;
	/// <summary>TOOL.Category</summary>
	public string Category_ = "SBEP";
	public override string Category => Category_;
	/// <summary>TOOL.Tab</summary>
	public string? Tab = "Spacebuild";
	/// <summary>TOOL.Name ("#Door": a language key without a translation shows the text after #).</summary>
	public string? Name;
	/// <summary>TOOL.Command / TOOL.ConfigName</summary>
	public string? Command = null, ConfigName = "";
	public override int MaxDefault => 0;
	public override string DisplayName => Lang.TryGetValue( "tool." + Mode + ".name", out var n ) ? n : Name?.TrimStart( '#' ) ?? "";
	public override string? LeftHelp => Lang.TryGetValue( "tool." + Mode + ".0", out var s ) ? s : null;

	/// <summary>The language.Add strings of the stool (key, lower case, to text).</summary>
	public readonly Dictionary<string, string> Lang = new();
	/// <summary>language.Add(key, text)</summary>
	protected void LanguageAdd( string key, string text ) { Lang[key.ToLowerInvariant()] = text; language.Add( key, text ); }

	/// <summary>TOOL.ClientConVar[name] = value, in declaration order.</summary>
	public readonly Dictionary<string, string> ClientConVarTable = new();
	public override IReadOnlyDictionary<string, string> ClientConVar => ClientConVarTable;

	/// <summary>function TOOL.BuildCPanel( panel ): the stool fills the panel (vgui controls of the shim).</summary>
	public virtual void BuildCPanel( Panel panel ) { }

	/// <summary>TOOL:CreateConVars() for the shim world: every TOOL.ClientConVar as mode_name, unless the world has it.</summary>
	public void CreateConVars( GmodWorld w )
	{
		foreach ( var (k, v) in ClientConVarTable ) if ( !w.ConVars.ContainsKey( Mode + "_" + k ) ) w.ConVars[Mode + "_" + k] = new ConVar( v );
	}

	// ---- the names the Lua uses on self ----
	protected readonly IReadOnlyDictionary<string, object> NoSettings2 = new Dictionary<string, object>();
	/// <summary>self:GetOwner() as the shim entity.</summary>
	protected Wire.Gmod.Entity GetOwner() => GmodWorld.For( Env.World ).Enter().Wrap( Env.Owner );
	/// <summary>self:GetClientInfo(name)</summary>
	protected string GetClientInfo( string name ) => Info( name );
	/// <summary>ply:GetInfoNum( "mode_name", default ): the convar of this stool (the player's value, else the default of ClientConVar, else the argument).</summary>
	protected double GetInfoNum( string convar, double def )
	{
		var name = convar.StartsWith( Mode + "_", StringComparison.Ordinal ) ? convar.Substring( Mode.Length + 1 ) : convar;
		return Cv.Info( name ).Length > 0 ? Num( name ) : def;
	}
	/// <summary>ply:GetInfo( "mode_name" ).</summary>
	protected string GetInfo( string convar )
	{
		var name = convar.StartsWith( Mode + "_", StringComparison.Ordinal ) ? convar.Substring( Mode.Length + 1 ) : convar;
		return Info( name );
	}

	protected void Chat( string text ) => Env.Notify( text, 0, 7 );
	/// <summary>self:GetOwner():SendLua( "GAMEMODE:AddNotify(text, type, length)" ): the host's notification.</summary>
	protected void AddNotify( string text, double type, double length ) => Env.Notify( text, (int)type, length );
	protected WireDevice? Dev( IGameEntity? e ) => e == null ? null : Env.LookupDevice( e );
	/// <summary>The scripted (shim) entity that stands on the engine entity: what the Lua of the stool holds as trace.Entity.</summary>
	protected T? Scripted<T>( IGameEntity? e ) where T : Wire.Gmod.Entity => Dev( e ) is SpaceDevice sd ? sd.Scripted as T : null;
	/// <summary>The shim entity of an engine entity.</summary>
	protected Wire.Gmod.Entity Wrap( IGameEntity e ) => GmodWorld.For( Env.World ).Wrap( e );
	protected static bool Valid( IGameEntity? e ) => e is { IsValid: true };
	protected static bool IsClass( IGameEntity? e, string cls ) => e is { IsValid: true } && e.ClassName == cls;
	protected IToolEnvSbep? HostSbep => Env as IToolEnvSbep;
	protected IGameEntity? EntityOfDevice( WireNode n ) => Env.World.GameOrEmpty.EntityOf( n );

	/// <summary>The placement angle the gyropod stools use: the surface angle with 90 added to the pitch.</summary>
	protected static Ang PodAngle( TraceResult trace )
	{
		var a = SourceMath.VectorAngles( trace.HitNormal );
		return new Ang( a.P + 90, a.Y, a.R );
	}

	/// <summary>hitpos - hitnormal * OBBMins.z for the gyropods.</summary>
	protected Vec3 PodPos( IGameEntity ent, TraceResult trace ) => trace.HitPos - trace.HitNormal * Env.ObbMins( ent ).Z;

	// ---- undo.Create( name ) / undo.AddEntity( ent ) / undo.SetPlayer( ply ) / undo.Finish() ----
	string? undoName;
	List<object>? undoList;
	/// <summary>The calls go to the undo library of the shim (the entry of the shim player, Gmod/ShimToolgun.cs) and to the host (IToolEnv.Undo: the engine's undo list).</summary>
	protected void UndoCreate( string name ) { undoName = name; undoList = new(); undo.Create( name ); }
	/// <summary>undo.AddEntity( ent ): a nil entity is skipped.</summary>
	protected void UndoAddEntity( object? ent ) { if ( ent != null ) undoList?.Add( ent ); undo.AddEntity( ent is IGameEntity g ? Wrap( g ) : ent ); }
	/// <summary>undo.SetPlayer( ply ): the owner of the toolgun is the player of the entry.</summary>
	protected void UndoSetPlayer( Wire.Gmod.Entity ply ) => undo.SetPlayer( ply );
	protected void UndoFinish()
	{
		if ( undoName != null ) Env.Undo( undoName, undoList ?? new() );
		undoName = null; undoList = null;
		undo.Finish();
	}

	// ---- usermessage.Hook of the CLIENT block ----
	static readonly ConditionalWeakTable<GmodWorld, object> bridged = new();
	/// <summary>
	/// GAP (toolgun host): the engine layer hands the umsg of the server to the usermessage.Hook of the client. The SBEP umsgs of the stools are
	/// delivered here to the hooks the stool files registered.
	/// </summary>
	protected void BridgeUserMessages()
	{
		var gw = GmodWorld.For( Env.World ).Enter();
		if ( bridged.TryGetValue( gw, out _ ) ) return;
		bridged.Add( gw, new object() );
		gw.OnUmsg += ( name, ply, args ) => { if ( name.StartsWith( "SBEP", StringComparison.Ordinal ) ) gw.RunUserMessage( name, args.ToArray() ); };
	}
}
