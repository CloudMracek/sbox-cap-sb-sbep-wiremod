using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>
/// lua/weapons/gmod_tool/stargate_base_tool.lua: the Stargate Base Tool every CAP stool includes (TOOL.Entity, TOOL.Topic,
/// TOOL.Language, TOOL.Models, TOOL.GhostExceptions, TOOL:Register, SpawnSENT, AddUndo, AddCleanup, CheckLimit, Weld, AutoLink,
/// SetPositionAndAngles). A stool file is one class derived from this one that fills the TOOL fields and overrides LeftClick etc.
/// The infrastructure the WireTool host drives (clicks, convars, Env) is the one of <see cref="CapTool"/>.
/// </summary>
public abstract class StargateBaseTool : CapTool
{
	// TOOL.Tab="Stargate"; TOOL.AddToMenu = false; TOOL.Command=nil; TOOL.ConfigName="";
	public const string Tab = "Stargate";

	/// <summary>TOOL.Entity.Angle: angle offset.</summary>
	public virtual Ang EntityAngle => new( 0, 0, 0 );
	/// <summary>TOOL.Entity.Keys: these keys will be saved by the duplicator on a copy.</summary>
	public virtual IReadOnlyList<string> EntityKeys => Array.Empty<string>();
	/// <summary>TOOL.Entity.Limit (default 1000: "Lol, wut?"); the tool's MaxDefault.</summary>
	public override int MaxDefault => 1000;
	/// <summary>TOOL.Entity.Limits: more sbox_max convars the tool creates.</summary>
	public virtual IReadOnlyDictionary<string, int>? EntityLimits => null;
	/// <summary>TOOL.Topic: ["name"], ["desc"], [0] ... (client language strings).</summary>
	public virtual IReadOnlyDictionary<string, string> Topic => NoStrings;
	/// <summary>TOOL.Language: Undone, Cleanup, Cleaned, SBoxLimit.</summary>
	public virtual IReadOnlyDictionary<string, string> Language => NoStrings;
	static readonly IReadOnlyDictionary<string, string> NoStrings = new Dictionary<string, string>();
	/// <summary>TOOL.Models: model (lower case, "/" separators) to its Angle / Position offsets (the "list" module of the stool).</summary>
	public virtual IReadOnlyDictionary<string, ToolModel> Models => NoModels;
	static readonly IReadOnlyDictionary<string, ToolModel> NoModels = new Dictionary<string, ToolModel>();
	/// <summary>TOOL.GhostExceptions: classes the GhostPreview is not drawn on.</summary>
	public virtual IReadOnlyList<string> GhostExceptions => Array.Empty<string>();
	/// <summary>TOOL.CustomSpawnCode: the stool has its own spawn code (no StarGate.TOOL.CreateSpawner).</summary>
	public virtual bool CustomSpawnCode => false;

	protected static bool tobool( object? v ) => Wire.Gmod.util.tobool( v );

	/// <summary>TOOL:GetSettingsNames(): every ClientConVar as mode_key.</summary>
	public List<string> GetSettingsNames() { var l = new List<string>(); foreach ( var k in ClientConVar.Keys ) l.Add( Mode + "_" + k ); return l; }
	/// <summary>TOOL:GetDefaultSettings(): every ClientConVar default under mode_key.</summary>
	public Dictionary<string, object?> GetDefaultSettings() { var d = new Dictionary<string, object?>(); foreach ( var kv in ClientConVar ) d[Mode + "_" + kv.Key] = kv.Value; return d; }

	// The names the Lua uses on self.
	protected IGamePlayer GetOwner() => Owner;
	protected string GetClientInfo( string name ) => Info( name );
	protected double GetClientNumber( string name ) => Num( name );

	/// <summary>TOOL:ControlsPanel(Panel): the client's controls (the UI layer renders the recorded panel; GAP: no Derma in the addon).</summary>
	public virtual void ControlsPanel( ToolPanel Panel ) { }

	/// <summary>TOOL.PreEntitySpawn(p, e, ...): called by the spawner before e:Spawn().</summary>
	public virtual void PreEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args ) { }
	/// <summary>TOOL.PostEntitySpawn(p, e, ...): called by the spawner after e:Spawn().</summary>
	public virtual void PostEntitySpawn( IGamePlayer p, IGameEntity e, params object?[] args ) { }

	//################# Adds an undo event @aVoN
	protected void AddUndo( IGamePlayer p, params object?[] ents )
	{
		var list = new List<object>();
		foreach ( var v in ents ) if ( v != null ) list.Add( v );
		Env.Undo( EntityClass, list );
	}

	//################# Adds entities to cleanup @aVoN
	protected void AddCleanup( IGamePlayer p, params object?[] ents )
	{
		foreach ( var v in ents )
		{
			if ( v is IGameEntity e ) Env.AddCleanup( EntityClass, e );
			else if ( v is IGameConstraint c ) Env.AddCleanupConstraint( EntityClass, c );
		}
	}

	//################# Quick reference for CheckLimit @aVoN
	protected bool CheckLimit() => Env.CheckLimit( EntityClass );

	//################# First is the new SENT, second the one we shot. Last one means "weld" (true) or "dont weld" (false) @aVoN
	protected IGameConstraint? Weld( IGameEntity? e, IGameEntity? e2, bool weld )
	{
		if ( e is not { IsValid: true } ) return null;
		if ( weld && e2 is { IsValid: true } )
		{
			var c = Env.Weld( e, e2, 0, false );
			// if(IsValid(e2)) then e2:DeleteOnRemove(e) end;  -- GAP: IToolEnv has no DeleteOnRemove; the engine layer's weld removes e with e2
			return c;
		}
		var phys = e.GetPhysicsObject();
		if ( phys is { IsValid: true } ) phys.EnableMotion( false );
		return null;
	}

	//################# Automatically links two SENTs, when they use Resource Distribution if installed @aVoN
	/// <summary>TOOL:AutoLink(e1, e2): GAP, Dev_Link / CAF.RD.Link / Environments link are the resource layer's; the engine layer answers through this hook.</summary>
	public Action<IGameEntity, IGameEntity>? AutoLinkHook;
	protected void AutoLink( IGameEntity? e1, IGameEntity? e2 )
	{
		if ( e1 is { IsValid: true } && e2 is { IsValid: true } && !ReferenceEquals( e1, e2 ) ) AutoLinkHook?.Invoke( e1, e2 );
	}

	//################# Sets position and angles using the trace we got @aVoN
	protected void SetPositionAndAngles( IGameEntity e, TraceResult trace )
	{
		var mdl = Info( "model" ).Replace( '\\', '/' );
		var ang = SourceMath.VectorAngles( trace.HitNormal ) + EntityAngle;
		ang = ang with { P = ((ang.P + 90) % 360 + 360) % 360 }; // Correct this little default Anglepitch!
		Models.TryGetValue( mdl, out var m );
		// Special Angle Offset? Do this first
		if ( m?.Angle is { } ma ) ang = ang + ma;
		// Now, rotate the prop around the surface normal (but only do this, if we hit some "ground" (not a on a wall - this looks strange and sometimes sucks!)
		if ( Math.Abs( SourceMath.Dot( trace.HitNormal, new Vec3( 0, 0, 1 ) ) ) >= 1 / Math.Sqrt( 2 ) ) // angle is smaller than 45 degree
			ang = SourceMath.RotateAroundAxis( ang, trace.HitNormal, SourceMath.VectorAngles( Owner.GetAimVector() ).Y + 180 );
		e.SetAngles( ang );
		Env.SetPos( e, trace.HitPos - trace.HitNormal * Env.ObbMins( e ).Z );
		// Add offset (if required by the model)
		if ( m?.Position is { } mp ) Env.SetPos( e, SourceMath.LocalToWorld( mp, new Ang( 0, 0, 0 ), e.GetPos(), e.GetAngles() ).Pos );
	}

	//################# StarGate.TOOL.Entities[class].func + SpawnSENT
	/// <summary>TOOL:SpawnSENT(p, trace, ...): StarGate.TOOL.Entities[class].func(p, Angle(), trace.HitPos, ...) then SetPositionAndAngles.</summary>
	protected IGameEntity? SpawnSENT( IGamePlayer p, TraceResult trace, params object?[] args )
	{
		var e = StarGateTool.Spawn( this, p, EntityClass, new Ang( 0, 0, 0 ), trace.HitPos, args );
		if ( e == null ) return null;
		SetPositionAndAngles( e, trace );
		// if(DoPropSpawnedEffect) then DoPropSpawnedEffect(e); end  -- GAP: the spawn effect of the sandbox is the engine layer's
		return e;
	}

	//################# Updates the GhostPreview for the SENT @aVoN
	// function TOOL:UpdateGhostSENT(e,p)
	//   if(not (self.Entity.Class and IsValid(e))) then return end;
	//   local trace = util.TraceLine(util.GetPlayerTrace(p,p:GetAimVector())) if(not trace.Hit) then return end;
	//   self:SetPositionAndAngles(e,trace);
	//   if(IsValid(trace.Entity)) then local class = trace.Entity:GetClass();
	//     if(trace.Entity:IsPlayer() or (class == self.Entity.Class or table.HasValue(self.GhostExceptions,class))) then e:SetNoDraw(true); end return; end
	//   e:SetNoDraw(false);
	// end
	// The engine layer calls this with the trace of the owner's aim (util.TraceLine(util.GetPlayerTrace(p,p:GetAimVector()))) and draws the ghost when it answers
	// an angle and position; null is "not drawn": NoDraw as the Lua left it (a trace that hit nothing or a valid entity the ghost is allowed on leaves it as it was).
	bool ghostNoDraw;
	public override (Ang Angle, Vec3 Pos)? UpdateGhost( IGameEntity e, TraceResult trace )
	{
		if ( !(!string.IsNullOrEmpty( EntityClass ) && e.IsValid) ) return null;
		if ( !trace.Hit ) return ghostNoDraw ? null : (e.GetAngles(), e.GetPos());
		SetPositionAndAngles( e, trace );
		if ( trace.Entity is { IsValid: true } te )
		{
			if ( GhostHiddenOn( trace ) ) ghostNoDraw = true; // e:SetNoDraw(true)
			return ghostNoDraw ? null : (e.GetAngles(), e.GetPos());
		}
		ghostNoDraw = false; // e:SetNoDraw(false)
		return (e.GetAngles(), e.GetPos());
	}

	/// <summary>TOOL:UpdateGhostSENT: the ghost is hidden on a player, the tool's own class and GhostExceptions.</summary>
	public bool GhostHiddenOn( TraceResult trace )
		=> trace.Entity is { IsValid: true } e && (e.IsPlayer() || e.ClassName == EntityClass || Array.IndexOf( new List<string>( GhostExceptions ).ToArray(), e.ClassName ) >= 0);

	//################# Draws the GhostEntity @aVoN
	/// <summary>self.GhostEntity: the ghost model the engine layer made (TOOL:MakeGhostEntity of gmod_tool/ghostentity.lua, <see cref="MakeGhostEntity"/>).</summary>
	public IGameEntity? GhostEntity;
	/// <summary>TOOL:MakeGhostEntity(mdl, Vector(0,0,0), Angle(0,0,0)): GAP, the engine layer makes the client prop; it assigns <see cref="GhostEntity"/>.</summary>
	public Action<string>? MakeGhostEntity;
	public void DrawGhostEntity( TraceResult trace )
	{
		var mdl = GetClientInfo( "model" );
		if ( GhostEntity is { IsValid: true } )
		{
			if ( GhostEntity.GetModel() != mdl )
			{
				MakeGhostEntity?.Invoke( mdl );
			}
		}
		else
		{
			if ( !string.IsNullOrEmpty( mdl ) )
			{
				MakeGhostEntity?.Invoke( mdl );
			}
		}
		if ( GhostEntity != null ) UpdateGhost( GhostEntity, trace );
	}
	/// <summary>function TOOL:Think() self:DrawGhostEntity() end</summary>
	public void Think( TraceResult trace ) => DrawGhostEntity( trace );

	/// <summary>The spawner of StarGate.TOOL (tool.lua) calls these on the tool.</summary>
	internal IGameEntity? SpawnerMake( IGamePlayer p, string cls, Ang ang, Vec3 pos, object?[] args )
	{
		// local e = ents.Create(class); e:SetAngles(ang); e:SetPos(pos);
		var e = Env.MakeWireEnt( cls, pos, ang, Info( "model" ), GetConVars() );
		if ( e == null ) return null;
		PreEntitySpawn( p, e, args );   // e:Spawn(); e:Activate(); e.Owner = p happen inside the engine layer's MakeWireEnt
		PostEntitySpawn( p, e, args );
		return e;
	}
}

/// <summary>TOOL.Models[model]: Angle and Position offsets.</summary>
public sealed record ToolModel( Ang? Angle = null, Vec3? Position = null );

/// <summary>stargate/server/tool.lua: StarGate.TOOL.CreateSpawner(class, ...).func(p, ang, pos, ...).</summary>
public static class StarGateTool
{
	public static IGameEntity? Spawn( StargateBaseTool tool, IGamePlayer p, string cls, Ang ang, Vec3 pos, object?[] args )
	{
		if ( !tool.Env.CheckLimit( cls ) ) return null; // Spawned too much!
		return tool.SpawnerMake( p, cls, ang, pos, args );
	}
}

/// <summary>
/// The Panel a tool's BuildCPanel / ControlsPanel fills (DForm). GAP: S&box has no DForm; the calls are recorded in order as data
/// (control type and the table the Lua passes) for the Razor tool panel to draw: Panel:AddControl(type, data), Panel:NumSlider, Panel:CheckBox, Panel:Help.
/// </summary>
public sealed class ToolPanel
{
	public readonly List<ToolPanelControl> Controls = new();
	public ToolPanelControl AddControl( string type, Dictionary<string, object?> data )
	{
		var c = new ToolPanelControl { Type = type, Data = data };
		Controls.Add( c );
		return c;
	}
	public ToolPanelControl NumSlider( string label, string command, double min, double max, int decimals )
		=> AddControl( "NumSlider", new() { ["Label"] = label, ["Command"] = command, ["Min"] = min, ["Max"] = max, ["Decimals"] = decimals } );
	public ToolPanelControl CheckBox( string label, string command ) => AddControl( "CheckBox", new() { ["Label"] = label, ["Command"] = command } );
	/// <summary>Panel:AddControl(type, label, convar) as the stools without a table record it.</summary>
	public ToolPanelControl AddControl( string type, string label, string command )
		=> AddControl( type, new() { ["Label"] = label, ["Command"] = command } );
	/// <summary>Panel:TextEntry(label, command)</summary>
	public ToolPanelControl TextEntry( string label, string command ) => AddControl( "TextEntry", label, command );
	public ToolPanelControl Help( string text ) => AddControl( "Help", new() { ["Text"] = text } );
	/// <summary>The vgui panels Panel:AddPanel(panel) put into the form, in order.</summary>
	public readonly List<Wire.Gmod.Panel> Panels = new();
	/// <summary>Panel:AddPanel(panel)</summary>
	public void AddPanel( Wire.Gmod.Panel panel ) => Panels.Add( panel );
	/// <summary>Panel:ClearControls(): the form is emptied (the controls and the panels).</summary>
	public void ClearControls() { Controls.Clear(); Panels.Clear(); }
	/// <summary>Panel:Button(text, concommand, ...): a button that runs the console command.</summary>
	public ToolPanelControl Button( string text, string command ) => AddControl( "Button", new() { ["Text"] = text, ["Command"] = command } );
}
