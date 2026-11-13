using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools;

// The shim of the CAP stools: what weapons/gmod_tool/stargate_base_tool.lua, lua/stargate/server/tool.lua (StarGate.TOOL.CreateSpawner)
// and the GMod libraries they call (numpad, usermessage, surface, SGLanguage, the control panel) stand for. The stools themselves
// (shield_door.lua, stargate_shield.lua ...) are translated one file each and read like the Lua on top of this.

/// <summary>SGLanguage.GetMessage(message): the English messages of lua/data/language/en that the shield stools use; an unknown key answers itself (Lua: SGLanguage_Messages[message] or message).</summary>
public static class SGLanguage
{
	static readonly Dictionary<string, string> Messages = new()
	{
		["stool_shield"] = "Shield",
		["stool_tshield"] = "Tokra Shield Emmiter",
		["stool_tshieldc"] = "Tokra Shield Controller",
		["shieldid_title"] = "Shield Identifier",
		["stool_autoweld"] = "Autoweld",
		["stool_autolink"] = "Autolink",
		["stool_autolink_desc"] = "Autolink this to resouce node using Entities?",
		["stool_disabled_tool"] = "This tool are disabled on server!",
		["stool_model"] = "Model:",
		["stool_size"] = "Size:",
		["stool_toggle"] = "Toggle:",
		["stool_immunity"] = "Immunity",
	};
	public static string GetMessage( string message ) => Messages.TryGetValue( message, out var m ) ? m : message;
}

/// <summary>usermessage.Hook(name, fn) (client) and SendUserMessage(name, ply) (server): the client is the same process here, so the hook runs where the message is sent.</summary>
public static class usermessage
{
	static readonly Dictionary<string, Action> Hooks = new();
	public static void Hook( string name, Action fn ) => Hooks[name] = fn;
	/// <summary>SendUserMessage(name, ply): the message goes out through umsg (the engine layer), and the client hook answers.</summary>
	public static void SendUserMessage( GmodWorld world, string name, Entity? ply )
	{
		world.Enter();
		umsg.Start( name, ply );
		umsg.End();
		if ( Hooks.TryGetValue( name, out var fn ) ) fn();
	}
}

/// <summary>surface.PlaySound(path) (client); the engine layer plays it.</summary>
public static class surface
{
	public static event Action<string>? OnPlaySound;
	public static void PlaySound( string path ) => OnPlaySound?.Invoke( path );
}

/// <summary>numpad.Register / OnDown / OnUp / Remove over the impulses of <see cref="WireNumpad"/>.</summary>
public static class numpad
{
	static readonly Dictionary<string, Action<IGamePlayer?, object?>> Registered = new();
	public static void Register( string name, Action<IGamePlayer?, object?> fn ) => Registered[name] = fn;
	public static int OnDown( WireWorld w, IGamePlayer? ply, double key, string name, object? ent )
		=> w.Numpad.OnDown( ply, (int)key, () => { if ( Registered.TryGetValue( name, out var f ) ) f( ply, ent ); return true; } );
	public static int OnUp( WireWorld w, IGamePlayer? ply, double key, string name, object? ent )
		=> w.Numpad.OnUp( ply, (int)key, () => { if ( Registered.TryGetValue( name, out var f ) ) f( ply, ent ); return true; } );
	public static void Remove( WireWorld w, int? id ) { if ( id is int i ) w.Numpad.Remove( i ); }
}

/// <summary>undo.AddFunction(fn, ...): an undo entry that runs a function (the host runs it when the undo happens).</summary>
public sealed record UndoFunction( Action Run );

/// <summary>What a tool environment may add to <see cref="IToolEnv"/> for the CAP stools (the host implements it where it can).</summary>
public interface IToolEnvStargate
{
	/// <summary>ent:DeleteOnRemove(other): other goes when ent is removed.</summary>
	void DeleteOnRemove( IGameEntity ent, IGameEntity other );
	/// <summary>file.Exists(path, "GAME").</summary>
	bool FileExists( string path );
}

/// <summary>One control of a tool's control panel (AddControl type and its table).</summary>
public sealed class ToolPanelControl
{
	public string Type = "";
	public Dictionary<string, object?> Data = new();
	public string? ToolTip;
	public ToolPanelControl SetToolTip( string tip ) { ToolTip = tip; return this; }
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
	public ToolPanelControl Help( string text ) => AddControl( "Help", new() { ["Text"] = text } );
}

/// <summary>An entity angle and position offset of a model of TOOL.List (list.Set(TOOL.List, model, {Angle=..., Position=...})).</summary>
public sealed record ModelOffset( Ang? Angle = null, Vec3? Position = null );

/// <summary>The entity a StarGate.TOOL spawner is about to spawn: PreEntitySpawn(p, e, ...) sets what ents.Create made before Spawn (e:SetModel).</summary>
public sealed class SentSpawn
{
	public string Model = "";
	public void SetModel( string m ) => Model = m;
}

/// <summary>A scripted entity that stands on an engine entity and takes Lua's per-instance function fields (ent.TriggerInput = fn, ent.PreEntityCopy = fn, ent:CallOnRemove).</summary>
public sealed class FadingDoorEntity : Entity
{
	public const string Class = "cap_tool_fading_door";
	readonly List<(string Name, Action<Entity> Fn)> onRemove = new();
	/// <summary>Entity:CallOnRemove(name, fn). GAP: the engine layer must call Entity.Remove when the engine entity goes.</summary>
	public void CallOnRemove( string name, Action<Entity> fn ) { onRemove.RemoveAll( x => x.Name == name ); onRemove.Add( (name, fn) ); }
	public override void OnRemove() { foreach ( var (_, fn) in onRemove.ToArray() ) fn( this ); }
	public override void TriggerInput( string name, object? value ) { if ( Tbl.TryGetValue( "TriggerInput", out var f ) && f is Action<string, object?> fn ) fn( name, value ); }
	public override void PreEntityCopy() { if ( Tbl.TryGetValue( "PreEntityCopy", out var f ) && f is Action fn ) fn(); }
	public override void PostEntityPaste( Entity? ply, Entity ent, object? created ) { if ( Tbl.TryGetValue( "PostEntityPaste", out var f ) && f is Action<Entity?, Entity, object?> fn ) fn( ply, ent, created ); }
}

/// <summary>Helpers the stools need that GMod gives them for free: the shim world of the tool environment, entity key tables, WireLib gaps.</summary>
public static class StargateToolShim
{
	/// <summary>The GmodWorld of the wire world the tool runs in (created on first use).</summary>
	public static GmodWorld GmodOf( IToolEnv env )
	{
		return GmodWorld.For( env.World );
	}

	/// <summary>The engine entity as the translated code sees it, as a FadingDoorEntity (per-instance function fields).</summary>
	public static FadingDoorEntity AsFadingDoor( IToolEnv env, IGameEntity e )
	{
		var g = GmodOf( env );
		if ( g.Wrap( e ) is FadingDoorEntity f ) return f;
		g.Register( FadingDoorEntity.Class, () => new FadingDoorEntity() );
		return g.Attach<FadingDoorEntity>( FadingDoorEntity.Class, e );
	}

	/// <summary>The entity of a duplicator modifier as a FadingDoorEntity (the one that takes per-instance function fields); null for a scripted entity that is not one.</summary>
	public static FadingDoorEntity? AsFadingDoor( Entity e )
	{
		if ( e is FadingDoorEntity f ) return f;
		if ( e.Backing == null || e.World.Wrap( e.Backing ) != e ) return null;
		e.World.Register( FadingDoorEntity.Class, () => new FadingDoorEntity() );
		return e.World.Attach<FadingDoorEntity>( FadingDoorEntity.Class, e.Backing );
	}

	/// <summary>PhysObj:IsMoveable() (the PhysObj of the shim names it IsMotionEnabled).</summary>
	public static bool IsMoveable( this PhysObj p ) => p.IsMotionEnabled();

	// ---- e[key] = value of StarGate.TOOL (the keys the duplicator saves) ----
	static readonly ConditionalWeakTable<IGameEntity, Dictionary<string, object?>> Keys = new();
	public static Dictionary<string, object?> KeysOf( IGameEntity e ) => Keys.GetOrCreateValue( e );

	/// <summary>e[k] = v.</summary>
	public static void SetKey( IToolEnv env, IGameEntity e, string k, object? v )
	{
		KeysOf( e )[k] = v;
		if ( k == "Strength" && v is double n && GmodWorld.CurrentOrNull?.Wrap( e ) is ShieldParent sp ) sp.Strength = n;
	}

	/// <summary>e:UpdateKeys(...) built by StarGate.TOOL.CreateSpawner: the non-nil arguments go to the key of their position.</summary>
	public static void UpdateKeys( IToolEnv env, IGameEntity e, IReadOnlyList<string> keys, params object?[] argc )
	{
		for ( int k = 0; k < argc.Length; k++ )
		{
			var v = argc[k];
			if ( v != null && k < keys.Count ) SetKey( env, e, keys[k], v );
		}
	}

	/// <summary>The settings a spawned entity gets: the duplicator keys with the values of the call.</summary>
	public static Dictionary<string, object> SettingsOf( IReadOnlyList<string> keys, object?[] arg )
	{
		var d = new Dictionary<string, object>();
		for ( int k = 0; k < keys.Count && k < arg.Length; k++ ) if ( arg[k] != null ) d[keys[k]] = arg[k]!;
		return d;
	}

	/// <summary>WireLib.BuildDupeInfo(ent). GAP: the wire dupe info of a plain engine entity is the wire layer's; none here.</summary>
	public static object? BuildDupeInfo( Entity ent ) => null;
	/// <summary>WireLib.ApplyDupeInfo(ply, ent, info, GetEntByID). GAP: see <see cref="BuildDupeInfo"/>.</summary>
	public static void ApplyDupeInfo( Entity? ply, Entity ent, object? info, Func<int, Entity?> getEntById ) { }
	/// <summary>WireLib.AdjustSpecialInputs(ent, names, types, descs): the entity's inputs become names.</summary>
	public static void AdjustSpecialInputs( Entity ent, List<string> names, List<string?> types, List<string?> descs ) => ent.WireInputNames = names;
	/// <summary>WireLib.AdjustSpecialOutputs(ent, names, types, descs).</summary>
	public static void AdjustSpecialOutputs( Entity ent, List<string> names, List<string?> types, List<string?> descs ) => ent.WireOutputNames = names;
}

/// <summary>
/// The shield generator a CAP shield stool updates, behind the Lua's duck typing (t.Entity:SetSize(size), t.Entity.ImmuneOwner = ...,
/// t.Entity:Status(...)). A scripted shield_generator (the ShieldParent of the shim) takes the Lua bodies of shield_generator.lua;
/// until the engine layer stands one on the engine entity the device of the entity registry takes the settings (Setup) and the shield host the status.
/// </summary>
public sealed class ShieldGeneratorHandle
{
	readonly IToolEnv env;
	readonly IGameEntity ent;
	readonly ShieldParent? sp;
	readonly CapEntityDevice? dev;

	public ShieldGeneratorHandle( IToolEnv env, IGameEntity ent )
	{
		this.env = env;
		this.ent = ent;
		sp = GmodWorld.CurrentOrNull is { } g && g.Wire == env.World ? g.Wrap( ent ) as ShieldParent : null;
		dev = env.LookupDevice( ent ) as CapEntityDevice;
	}

	void Setup( string key, object value ) { if ( sp == null && dev != null ) env.Setup( ent, new Dictionary<string, object> { [key] = value } ); }

	/// <summary>IsValid() of the entity.</summary>
	public bool IsValid => ent.IsValid;

	public bool ImmuneOwner { set { if ( sp != null ) sp.ImmuneOwner = value; Setup( "immunity", value ? 1.0 : 0.0 ); } }
	public bool DrawBubble { set { if ( sp != null ) sp.DrawBubble = value; } }
	public bool PassingDraw { set { if ( sp != null ) sp.PassingDraw = value; } }
	public bool AntiNoclip { set { if ( sp != null ) sp.AntiNoclip = value; } }
	public bool Containment { set { if ( sp != null ) sp.Containment = value; Setup( "containment", value ? 1.0 : 0.0 ); } }
	public double Strength { set { if ( sp != null ) sp.Strength = value; } }

	/// <summary>ENT:SetSize(size) of shield_generator.lua.</summary>
	public void SetSize( double size )
	{
		if ( sp != null ) sp.Size = Math.Clamp( size, 1, sp.MaxSize );
		Setup( "size", size );
	}

	/// <summary>ENT:SetMultiplier(n) of shield_generator.lua.</summary>
	public void SetMultiplier( double? n0 )
	{
		var n = Math.Clamp( n0 ?? 0, -5, 5 ); // Backwarts compatibility and idiot-proof
		if ( sp != null )
		{
			if ( n > 0 )
			{
				n = 1 + n;
				sp.StrengthMultiplier[0] = n;
				sp.StrengthMultiplier[1] = Math.Pow( n, 1.5 );
			}
			else
			{
				n = 1 / (1 - n);
				sp.StrengthMultiplier[0] = Math.Pow( n, 1.5 );
				sp.StrengthMultiplier[1] = n;
			}
			sp.Strength = Math.Clamp( (sp.StrengthMultiplier[2] / n) * sp.Strength, 0, 100 ); // This avoids cheating
			sp.StrengthMultiplier[2] = n;
		}
		else if ( dev != null ) Wire.Cap.Shield.ShieldHost.For( env.World ).Input( dev, "Strength", n0 ?? 0 );
	}

	/// <summary>ENT:SetShieldColor(r,g,b) of shield_generator.lua. GAP: the device of the registry keeps no shield colour.</summary>
	public void SetShieldColor( double? r, double? g, double? b )
	{
		if ( sp == null ) return;
		sp.ShieldColor = new Vec3( r ?? 1, g ?? 1, b ?? 1 );
		sp.SetNetworkedVector( "shield_color", sp.ShieldColor );
	}

	/// <summary>ENT:Enabled().</summary>
	public bool Enabled()
	{
		if ( sp != null ) return sp.Enabled();
		return dev != null && Wire.Cap.Shield.ShieldHost.For( env.World ).Of( dev )?.Enabled == true;
	}

	/// <summary>ENT:Status(b, nosound).</summary>
	public void Status( bool b, bool nosound = false )
	{
		if ( sp != null ) { sp.Status( b, nosound ); return; }
		if ( dev != null ) Wire.Cap.Shield.ShieldHost.For( env.World ).Input( dev, "Activate", b ? 1.0 : 0.0 );
	}

	/// <summary>e:UpdateKeys(...) with the shield generator keys.</summary>
	public void UpdateKeys( IReadOnlyList<string> keys, params object?[] argc ) => StargateToolShim.UpdateKeys( env, ent, keys, argc );
}

/// <summary>
/// weapons/gmod_tool/stargate_base_tool.lua: the base the CAP stools include (TOOL.Entity, TOOL.Topic, TOOL.Language, TOOL.Models, Register,
/// CheckLimit, Weld, AddUndo, AddCleanup, AutoLink, SpawnSENT, SetPositionAndAngles ...), with StarGate.TOOL.CreateSpawner of lua/stargate/server/tool.lua.
/// </summary>
public abstract class StargateBaseTool : CapTool
{
	// TOOL.Entity = { Angle, Keys, Class, Limit }
	/// <summary>TOOL.Entity.Angle: angle offset.</summary>
	protected virtual Ang EntityAngle => Ang.Zero;
	/// <summary>TOOL.Entity.Keys: these keys will be saved by the duplicator on a copy.</summary>
	protected virtual IReadOnlyList<string> EntityKeys => Array.Empty<string>();
	/// <summary>TOOL.Entity.Class (EntityClass), TOOL.Entity.Limit (MaxDefault).</summary>
	public override string CapCategory => "Tech";
	/// <summary>TOOL.Topic: ["name"], ["desc"], [0].</summary>
	protected virtual IReadOnlyDictionary<string, string> Topic => new Dictionary<string, string>();
	/// <summary>TOOL.Language: Undone, Cleanup, Cleaned, SBoxLimit.</summary>
	protected virtual IReadOnlyDictionary<string, string> Language => new Dictionary<string, string>();
	/// <summary>TOOL.Models (list.GetForEdit(TOOL.List)): model to offsets.</summary>
	protected virtual IReadOnlyDictionary<string, ModelOffset> Models => new Dictionary<string, ModelOffset>();
	public override string? LeftHelp => Topic.TryGetValue( "0", out var t ) ? t : null;
	protected static bool tobool( object? v ) => Wire.Gmod.util.tobool( v );

	/// <summary>TOOL:GetSettingsNames().</summary>
	public List<string> GetSettingsNames() => ClientConVar.Keys.Select( k => Mode + "_" + k ).ToList();
	/// <summary>TOOL:GetDefaultSettings().</summary>
	public Dictionary<string, object?> GetDefaultSettings() => ClientConVar.ToDictionary( kv => Mode + "_" + kv.Key, kv => (object?)kv.Value );

	/// <summary>TOOL:ControlsPanel(Panel): the tool's panel.</summary>
	protected virtual void ControlsPanel( ToolPanel Panel ) { }

	/// <summary>TOOL.BuildCPanel (set by TOOL:Register on the client when the tool has a ControlsPanel).</summary>
	public void BuildCPanel( ToolPanel Panel )
	{
		if ( GmodWorld.CurrentOrNull != null && StarGateCfg.Get( "cap_disabled_tool", Mode, false ) )
		{
			Panel.Help( SGLanguage.GetMessage( "stool_disabled_tool" ) );
			return;
		}
		// if (StarGate.HasInternet and self.Mode) then vgui.Create("SHelpButton") ...: GAP, no internet help button in S&box (StarGate.HasInternet is false)
		ControlsPanel( Panel );
	}

	// ---- cleanups and limits ----

	/// <summary>TOOL:AddUndo(p, ...).</summary>
	protected void AddUndo( IGamePlayer p, params object?[] args )
	{
		var list = new List<object>();
		foreach ( var v in args ) if ( v != null ) list.Add( v );
		Env.Undo( EntityClass, list );
	}

	/// <summary>TOOL:AddCleanup(p, ...).</summary>
	protected void AddCleanup( IGamePlayer p, params object?[] args )
	{
		foreach ( var v in args )
		{
			if ( v is IGameEntity e ) Env.AddCleanup( EntityClass, e );
			else if ( v is IGameConstraint c ) Env.AddCleanupConstraint( EntityClass, c );
		}
	}

	/// <summary>TOOL:CheckLimit().</summary>
	protected bool CheckLimit() => Env.CheckLimit( EntityClass );

	/// <summary>TOOL:Weld(e, e2, weld): first is the new SENT, second the one we shot; weld or freeze.</summary>
	protected IGameConstraint? Weld( IGameEntity? e, IGameEntity? e2, bool weld )
	{
		if ( e is not { IsValid: true } ) return null;
		if ( weld && e2 is { IsValid: true } )
		{
			var c = Env.Weld( e, e2, 0, false ); // constraint.Weld(e,e2,0,0,0,true)
			if ( Env is IToolEnvStargate sg ) sg.DeleteOnRemove( e2, e ); // e2:DeleteOnRemove(e)
			return c;
		}
		var phys = e.GetPhysicsObject();
		if ( phys is { IsValid: true } ) phys.EnableMotion( false );
		return null;
	}

	/// <summary>TOOL:AutoLink(e1, e2): links two SENTs with Resource Distribution.</summary>
	protected void AutoLink( IGameEntity? e1, IGameEntity? e2 )
	{
		if ( !Wire.Gmod.StarGate.HasResourceDistribution ) return;
		// Dev_Link(e1,e2,...) / CAF.GetAddon("Resource Distribution").Link(e1,e2.netid) / Environments e1:Link(e2): GAP, S&box has no resource distribution (HasResourceDistribution is false)
	}

	// ---- ghost entities ----

	static double Mod( double a, double n ) => a - Math.Floor( a / n ) * n; // Lua's %

	/// <summary>The angle half of TOOL:SetPositionAndAngles(e, trace).</summary>
	protected Ang PositionAndAnglesAngle( TraceResult trace )
	{
		var mdl = Info( "model" ).Replace( '\\', '/' );
		var ang = SourceMath.VectorAngles( trace.HitNormal ) + EntityAngle;
		ang = ang with { P = Mod( ang.P + 90, 360 ) }; // Correct this little default Anglepitch!
		// Special Angle Offset? Do this first
		if ( Models.TryGetValue( mdl, out var m ) && m.Angle is { } ma ) ang = ang + ma;
		// Now, rotate the prop around the surface normal (but only do this, if we hit some "ground" (not a on a wall - this looks strange and sometimes sucks!)
		if ( Math.Abs( Dot( trace.HitNormal, new Vec3( 0, 0, 1 ) ) ) >= 1 / Math.Sqrt( 2 ) ) // angle is smaller than 45 degree
			ang = SourceMath.RotateAroundAxis( ang, trace.HitNormal, SourceMath.VectorAngles( Owner.GetAimVector() ).Y + 180 );
		return ang;
	}
	static double Dot( Vec3 a, Vec3 b ) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

	/// <summary>TOOL:SetPositionAndAngles(e, trace). GAP: IToolEnv has no SetAngles; e:SetAngles(ang) is done by MakeWireEnt taking <see cref="PositionAndAnglesAngle"/>, here the position.</summary>
	protected void SetPositionAndAngles( IGameEntity e, TraceResult trace )
	{
		var mdl = Info( "model" ).Replace( '\\', '/' );
		var ang = PositionAndAnglesAngle( trace );
		var pos = trace.HitPos - trace.HitNormal * Env.ObbMins( e ).Z;
		Env.SetPos( e, pos );
		// Add offset (if required by the model)
		if ( Models.TryGetValue( mdl, out var m ) && m.Position is { } mp )
			Env.SetPos( e, SourceMath.LocalToWorld( mp, Ang.Zero, pos, ang ).Pos );
	}

	// ---- StarGate.TOOL.CreateSpawner(class, unpack(self.Entity.Keys)) ----

	/// <summary>TOOL.PreEntitySpawn(p, e, ...): called before a SENT got spawned.</summary>
	protected virtual void PreEntitySpawn( IGamePlayer p, SentSpawn e, object?[] args ) { }
	/// <summary>TOOL.PostEntitySpawn(p, e, ...): called after a SENT got spawned.</summary>
	protected virtual void PostEntitySpawn( IGamePlayer p, IGameEntity e, object?[] args ) { }

	/// <summary>
	/// TOOL.SpawnSENT(self, p, trace, ...) with StarGate.TOOL.Entities[class].func(p, Angle(), trace.HitPos, ...): spawns the SENT.
	/// GAPS: StarGate_Group.Error (the group system's load check), DoPropSpawnedEffect(e) (client eyecandy) and p:AddCount(class, e)
	/// (the host counts the entity for sbox_max in MakeWireEnt).
	/// </summary>
	protected IGameEntity? SpawnSENT( IGamePlayer p, TraceResult trace, params object?[] arg )
	{
		if ( Wire.Gmod.StarGate.NotSpawnable( Mode, null ) ) return null; // StarGate.NotSpawnable(self.Mode,p,"tool")
		// the spawner func
		if ( !Env.CheckLimit( EntityClass ) ) return null; // Spawned too much!
		var sent = new SentSpawn(); // ents.Create(class)
		PreEntitySpawn( p, sent, arg ); // Calls the PreEntitySpawn function. There, you can add special things like setting modles etc
		var e = Env.MakeWireEnt( EntityClass, trace.HitPos, PositionAndAnglesAngle( trace ), sent.Model, StargateToolShim.SettingsOf( EntityKeys, arg ) ); // e:SetAngles(ang) e:SetPos(pos) e:Spawn() e:Activate()
		if ( e == null ) return null; // not e:IsValid()
		PostEntitySpawn( p, e, arg ); // Calls the PostEntitySpawn function. There, you can add e.g. numpad bindings and other things
		// Tell the duplicator, what to save for a restore
		for ( int k = 0; k < EntityKeys.Count; k++ ) StargateToolShim.SetKey( Env, e, EntityKeys[k], k < arg.Length ? arg[k] : null );
		SetPositionAndAngles( e, trace );
		return e;
	}
}
