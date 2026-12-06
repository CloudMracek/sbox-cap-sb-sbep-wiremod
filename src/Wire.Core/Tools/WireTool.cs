using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>
/// The player's client convars of one tool (GetClientInfo / GetClientNumber): the tool's ClientConVar defaults overlaid
/// with the values the player changed. Names are the short ones ("toggle"), without the "wire_button_" prefix.
/// </summary>
public sealed class ToolConVars
{
	readonly Dictionary<string, string> defaults;
	readonly Dictionary<string, string> values = new( StringComparer.OrdinalIgnoreCase ); // convar names are case-insensitive

	public ToolConVars( IReadOnlyDictionary<string, string> defaults ) => this.defaults = new Dictionary<string, string>( defaults, StringComparer.OrdinalIgnoreCase );

	public void Set( string name, string value ) => values[name] = value;

	/// <summary>TOOL:GetClientInfo(name): the player's value, else the default; "" for an unknown name.</summary>
	public string Info( string name ) => values.TryGetValue( name, out var v ) ? v : defaults.TryGetValue( name, out var d ) ? d : "";

	/// <summary>TOOL:GetClientNumber(name): GetInfoNum with the default converted by tonumber (0 when it is not a number).</summary>
	public double Num( string name )
	{
		var def = defaults.TryGetValue( name, out var d ) ? Lua.ToNumber( d ) ?? 0 : 0;
		return values.TryGetValue( name, out var v ) ? Lua.ToNumber( v ) ?? def : def;
	}
	public bool Flag( string name ) => Num( name ) != 0;
	public int Int( string name ) => (int)Num( name );
}

/// <summary>What a tool needs from the game: the owner, the spawn/weld/undo plumbing of WireToolObj and a few engine queries.</summary>
public interface IToolEnv
{
	IGamePlayer Owner { get; }
	/// <summary>The player's convars of the tool being run.</summary>
	ToolConVars ConVars { get; }
	/// <summary>The wire world (device lookup, timers).</summary>
	WireWorld World { get; }
	/// <summary>The device behind a game entity (what ENT:LinkEnt etc. are called on); null for plain props.</summary>
	WireDevice? LookupDevice( IGameEntity ent ) => null;

	/// <summary>SWEP:CheckLimit(name): below the sbox_max&lt;name&gt; limit (the host shows the limit hint otherwise).</summary>
	bool CheckLimit( string limitName );
	/// <summary>util.IsValidModel(model) and util.IsValidProp(model).</summary>
	bool IsValidModel( string model );
	/// <summary>util.IsValidPhysicsObject(ent, bone).</summary>
	bool IsValidPhysicsObject( IGameEntity? ent, int bone );
	/// <summary>WireLib.MakeWireEnt(ply, {Class, Pos, Angle, Model}, settings...): creates the device with its Setup values; null on failure.</summary>
	IGameEntity? MakeWireEnt( string className, Vec3 pos, Ang ang, string model, IReadOnlyDictionary<string, object> settings );
	/// <summary>ent:Setup(...) of an existing device with the settings.</summary>
	void Setup( IGameEntity ent, IReadOnlyDictionary<string, object> settings );
	/// <summary>The wire device (WireNode) behind a game entity, null when it has none (the entity is not a wire device).</summary>
	Wire.Entities.WireDevice? DeviceOf( IGameEntity ent ) => World.Game?.NodeOf( ent ) as Wire.Entities.WireDevice;
	/// <summary>ply:AddCleanup(type, constraint) for a constraint that is not an entity of ours.</summary>
	void AddCleanupConstraint( string type, IGameConstraint constraint ) { }
	/// <summary>ent:RestoreNetworkVars(tbl).</summary>
	void RestoreNetworkVars( IGameEntity ent, IReadOnlyDictionary<string, object> vars ) { }
	/// <summary>WireLib.Weld(ent, target, bone, true, false, weldWorld): the weld constraint, null when none was made.</summary>
	IGameConstraint? Weld( IGameEntity ent, IGameEntity? target, int bone, bool weldWorld );
	/// <summary>constraint.NoCollide(ent, target, 0, bone).</summary>
	IGameConstraint? NoCollide( IGameEntity ent, IGameEntity target, int bone );
	/// <summary>ent:SetCollisionGroup(COLLISION_GROUP_WORLD).</summary>
	void SetCollisionGroupWorld( IGameEntity ent );
	void SetParent( IGameEntity ent, IGameEntity parent );
	/// <summary>ent:SetParent() then SetPos(pos) and wake the physics object.</summary>
	void Unparent( IGameEntity ent, Vec3 pos );
	void SetPos( IGameEntity ent, Vec3 pos );
	/// <summary>undo.Create(name) + AddEntity + SetPlayer + Finish.</summary>
	void Undo( string name, IReadOnlyList<object> entities );
	/// <summary>ply:AddCount(name, ent): GAP, the host counts the entity against sbox_max&lt;name&gt; (a host without it counts nothing).</summary>
	void AddCount( string limitName, IGameEntity ent ) { }
	/// <summary>ply:AddFrozenPhysicsObject(ent, phys): GAP, the host's unfreeze list (a host without it keeps none).</summary>
	void AddFrozenPhysicsObject( IGameEntity ent, IGamePhysics phys ) { }
	/// <summary>ply:AddCleanup(type, ent).</summary>
	void AddCleanup( string type, IGameEntity ent );
	/// <summary>duplicator.ApplyEntityModifiers(ply, ent).</summary>
	void ApplyEntityModifiers( IGameEntity ent ) { }
	/// <summary>duplicator.StoreEntityModifier(ent, name, data).</summary>
	void StoreEntityModifier( IGameEntity ent, string name, IReadOnlyDictionary<string, object> data ) { }
	/// <summary>WireLib.SetConvar(ply, name, value).</summary>
	void SetConVar( string name, string value );
	/// <summary>ent:OBBMins() / ent:OBBMaxs() of the ghost / placed model.</summary>
	Vec3 ObbMins( IGameEntity ent );
	Vec3 ObbMaxs( IGameEntity ent );
	/// <summary>WireLib.AddNotify(ply, text, type, duration).</summary>
	void Notify( string text, int type, double duration );
}

/// <summary>
/// A Wiremod tool (stool): the data and rules of lua/wire/tool_loader.lua's WireToolObj plus what each tool file overrides.
/// The defaults are WireToolObj's: LeftClick spawns or updates the tool's device (weld, nocollide, parent, undo, cleanup), Reload unparents.
/// <see cref="ToolName"/> is the stool name without "wire_" (TOOL.short_name); the engine layer hosts it behind the toolgun.
/// </summary>
public abstract class WireTool
{
	// ---- declaration (WireToolSetup.open / TOOL.* fields) ----
	/// <summary>WireToolSetup.open(s_mode): the name, "button" for wire_button.</summary>
	public abstract string ToolName { get; }
	public virtual string Mode => ToolName.StartsWith( "wire_" ) ? ToolName : "wire_" + ToolName;
	/// <summary>TOOL.Name (s_name).</summary>
	public abstract string DisplayName { get; }
	/// <summary>The device class the tool makes (s_class); null for tools that make nothing.</summary>
	public virtual string? WireClass => null;
	/// <summary>TOOL.PluralName.</summary>
	public virtual string? PluralName => null;
	/// <summary>WireToolSetup.setCategory.</summary>
	public virtual string Category => "Wire";
	/// <summary>TOOL.Wire_MultiCategories: the extra spawnmenu categories (WireToolSetup.setCategory(cat, ...)).</summary>
	public virtual IReadOnlyList<string>? MultiCategories => null;
	/// <summary>WireToolSetup.SetupMax(limit): the sbox_max default; 0 when the tool has no limit.</summary>
	public virtual int MaxDefault => 20;
	/// <summary>TOOL.MaxLimitName (SetupMax's second argument, default the class without "gmod_wire_" plus "s").</summary>
	public virtual string MaxLimitName => WireClass != null && WireClass.Length > 5 ? WireClass.Substring( 5 ) + "s" : Mode + "s";
	/// <summary>TOOL.ClientConVar: name to default value, in declaration order.</summary>
	public virtual IReadOnlyDictionary<string, string> ClientConVar => Empty;
	protected static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>();
	/// <summary>TOOL.Model (the fallback model).</summary>
	public virtual string? FallbackModel => null;
	/// <summary>TOOL.GhostAngle: added to the surface angle.</summary>
	public virtual Ang? GhostAngle => null;
	/// <summary>TOOL.GhostMin: "x", "y" or "z" axis of OBBMins the ghost is offset by.</summary>
	public virtual char? GhostMin => null;
	/// <summary>TOOL.NoLeftOnClass: left click on a device of the tool's own class does nothing.</summary>
	public virtual bool NoLeftOnClass => false;
	/// <summary>TOOL.NoGhostOn: classes the ghost is hidden on (and, with NoLeftOnClass, left click is refused on).</summary>
	public virtual IReadOnlyList<string> NoGhostOn => Array.Empty<string>();
	/// <summary>TOOL.ReloadSetsModel.</summary>
	public virtual bool ReloadSetsModel => false;
	/// <summary>WireToolSetup.SetupLinking: null for no linking, else the single-link flag.</summary>
	public virtual bool? SingleLink => null;
	/// <summary>The "linkedname" argument of SetupLinking.</summary>
	public virtual string LinkedName => "entity";
	/// <summary>Information lines of the toolgun: left, right, reload text (null for none).</summary>
	public virtual string? LeftHelp => "Create/Update " + DisplayName;
	public virtual string? RightHelp => null;
	public virtual string? ReloadHelp => null;

	// ---- runtime state ----
	public IToolEnv Env { get; set; } = null!;
	protected IGamePlayer Owner => Env.Owner;
	protected ToolConVars Cv => Env.ConVars;
	/// <summary>A player convar outside the tool (wire_tool_weldworld): the menu's settings first, else the player's own, else the default.</summary>
	protected string GlobalConVar( string name, string def ) { var v = Cv.Info( name ); return v.Length > 0 ? v : (Owner.GetInfo( name ) ?? def); }
	/// <summary>TOOL:GetStage().</summary>
	public int Stage { get; protected set; }
	public IGameEntity? Controller { get; protected set; }
	protected bool HasLinked;

	// ---- convar accessors (GetClientInfo / GetClientNumber) ----
	protected string Info( string name ) => Cv.Info( name );
	protected double Num( string name ) => Cv.Num( name );
	protected bool Flag( string name ) => Cv.Num( name ) != 0;

	/// <summary>TOOL:GetConVars(): the Setup values as the entity's duplicator dictionary (see the entity's ApplySettings).</summary>
	public virtual IReadOnlyDictionary<string, object> GetConVars() => NoSettings;
	protected static readonly IReadOnlyDictionary<string, object> NoSettings = new Dictionary<string, object>();
	/// <summary>TOOL:GetDataTables(): network vars restored on the device.</summary>
	public virtual IReadOnlyDictionary<string, object> GetDataTables() => NoSettings;

	// ---- model, angle, position ----
	readonly Dictionary<string, bool> validModels = new() { [""] = false };
	/// <summary>WireToolObj:CheckValidModel (cached).</summary>
	public bool CheckValidModel( string? model )
	{
		model ??= "";
		if ( validModels.TryGetValue( model, out var v ) ) return v;
		return validModels[model] = Env.IsValidModel( model );
	}

	/// <summary>WireToolObj:GetModel(): the model convar (with the modelsize variants), else a valid fallback.</summary>
	public virtual string GetModel()
	{
		var modelConvar = Info( "model" );
		if ( ClientConVar.ContainsKey( "modelsize" ) )
		{
			var modelsize = Info( "modelsize" );
			if ( modelsize != "" && modelConvar.Length >= 4 )
			{
				var model = modelConvar.Substring( 0, modelConvar.Length - 4 ) + "_" + modelsize + modelConvar.Substring( modelConvar.Length - 4 );
				if ( CheckValidModel( model ) ) return model;
				int slash = modelConvar.LastIndexOf( '/' );
				model = modelConvar.Substring( 0, slash + 1 ) + modelsize + "_" + modelConvar.Substring( slash + 1 );
				if ( CheckValidModel( model ) ) return model;
			}
		}
		if ( CheckValidModel( modelConvar ) ) return modelConvar;
		return FallbackModel ?? (ClientConVar.TryGetValue( "model", out var m ) ? m : null) ?? "models/props_c17/oildrum001.mdl";
	}

	/// <summary>TOOL:GetGhostAngle(trace), when the tool has one (WireToolObj:GetAngle uses it instead of the surface angle).</summary>
	protected virtual Ang? GetGhostAngle( TraceResult trace ) => null;
	/// <summary>TOOL:GetGhostMin(min, trace), when the tool has one.</summary>
	protected virtual double? GetGhostMin( Vec3 min, TraceResult trace ) => null;
	/// <summary>Whether the tool's ClientConVar has "createflat" (screens): the angle and position adjust for it.</summary>
	bool HasCreateFlat => ClientConVar.ContainsKey( "createflat" );

	/// <summary>WireToolObj:GetAngle(trace).</summary>
	public virtual Ang GetAngle( TraceResult trace )
	{
		Ang ang;
		var n = trace.HitNormal;
		if ( Math.Abs( n.X ) < 0.001 && Math.Abs( n.Y ) < 0.001 ) ang = SourceMath.VectorAngles( new Vec3( 0, 0, n.Z ) );
		else ang = SourceMath.VectorAngles( n );
		if ( GetGhostAngle( trace ) is { } ga ) ang = ga;
		else if ( GhostAngle is { } add ) ang += add;
		if ( HasCreateFlat )
		{
			if ( Num( "createflat" ) == 0 ) ang = ang with { P = ang.P + 90 };
			var model = GetModel();
			if ( model.Contains( "pcb" ) || model.Contains( "hunter" ) ) ang = ang with { P = ang.P + 90 };
		}
		else ang = ang with { P = ang.P + 90 };
		return ang;
	}

	/// <summary>WireToolObj:SetPos(ent, trace): where the entity (ghost or new device) goes so it sits on the surface.</summary>
	public Vec3 PlacePos( IGameEntity ent, TraceResult trace )
	{
		var min = Env.ObbMins( ent );
		if ( GetGhostMin( min, trace ) is { } gm ) return trace.HitPos - trace.HitNormal * gm;
		if ( GhostMin is { } axis ) return trace.HitPos - trace.HitNormal * (axis == 'x' ? min.X : axis == 'y' ? min.Y : min.Z);
		if ( HasCreateFlat )
		{
			var model = GetModel();
			bool phx = model.Contains( "pcb" ) || model.Contains( "hunter" );
			if ( (Num( "createflat" ) == 1) != phx ) return trace.HitPos + trace.HitNormal * Env.ObbMaxs( ent ).X;
		}
		return trace.HitPos - trace.HitNormal * min.Z;
	}
	/// <summary>WireToolObj:PostMake_SetPos (SERVER) is SetPos.</summary>
	protected virtual void PostMakeSetPos( IGameEntity ent, TraceResult trace ) => Env.SetPos( ent, PlacePos( ent, trace ) );

	/// <summary>The ghost update: false when the ghost is hidden (nothing hit, player, NPC, own class or NoGhostOn); else its angle and position.</summary>
	public virtual (Ang Angle, Vec3 Pos)? UpdateGhost( IGameEntity ghost, TraceResult trace )
	{
		if ( !trace.Hit ) return null;
		if ( trace.Entity is { IsValid: true } e && (e.IsPlayer() || e.IsNPC() || e.ClassName == WireClass || IsNoGhost( e )) ) return null;
		return (GetAngle( trace ), PlacePos( ghost, trace ));
	}
	bool IsNoGhost( IGameEntity? e ) => e != null && NoGhostOn.Contains( e.ClassName );

	// ---- clicks ----
	protected virtual bool CheckHitOwnClass( TraceResult trace ) => trace.Entity is { IsValid: true } e && WireClass != null && e.ClassName == WireClass;
	protected bool CheckMaxLimit() => Env.CheckLimit( MaxLimitName );

	/// <summary>WireToolObj:LeftClick (server side).</summary>
	public virtual bool LeftClick( TraceResult trace )
	{
		var te = trace.Entity;
		if ( !trace.Hit || (te != null && (te.IsPlayer() || te.IsNPC())) || !Env.IsValidPhysicsObject( te, (int)trace.PhysicsBone ) ) return false;
		if ( NoLeftOnClass && trace.HitNonWorld && te != null && (te.ClassName == WireClass || IsNoGhost( te )) ) return false;
		var made = LeftClickMake( trace );
		return LeftClickPostMake( made, trace );
	}

	/// <summary>The result of LeftClick_Make: nothing, "true" (handled, no entity) or the new entity.</summary>
	public readonly struct Made
	{
		public IGameEntity? Entity { get; }
		public bool IsTrue { get; }
		Made( IGameEntity? e, bool t ) { Entity = e; IsTrue = t; }
		public static Made None => new( null, false );
		public static Made True => new( null, true );
		public static Made Of( IGameEntity? e ) => new( e, false );
	}

	protected virtual Made LeftClickMake( TraceResult trace )
	{
		if ( CheckHitOwnClass( trace ) ) { LeftClickUpdate( trace ); return Made.True; }
		var model = GetModel();
		if ( !CheckMaxLimit() || !CheckValidModel( model ) ) return Made.None;
		var ang = GetAngle( trace );
		var ent = MakeEnt( model, ang, trace );
		if ( ent is { IsValid: true } ) PostMakeSetPos( ent, trace );
		return Made.Of( ent );
	}

	/// <summary>WireToolObj:MakeEnt: WireLib.MakeWireEnt with the tool's convars and data tables.</summary>
	protected virtual IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		if ( WireClass == null ) return null;
		var ent = Env.MakeWireEnt( WireClass, trace.HitPos, ang, model, GetConVars() );
		if ( ent != null ) { var dt = GetDataTables(); if ( dt.Count > 0 ) Env.RestoreNetworkVars( ent, dt ); }
		return ent;
	}

	/// <summary>WireToolObj:LeftClick_Update: Setup on the hit device with the tool's current convars.</summary>
	protected virtual void LeftClickUpdate( TraceResult trace )
	{
		if ( trace.Entity is { IsValid: true } e )
		{
			Env.Setup( e, GetConVars() );
			var dt = GetDataTables();
			if ( dt.Count > 0 ) Env.RestoreNetworkVars( e, dt );
		}
	}

	/// <summary>Called after the device is made (TOOL:PostMake).</summary>
	protected virtual void PostMake( IGameEntity ent, TraceResult trace ) { }

	/// <summary>WireToolObj:LeftClick_PostMake: parent or weld, nocollide, undo and cleanup entries.</summary>
	protected virtual bool LeftClickPostMake( Made made, TraceResult trace )
	{
		if ( made.IsTrue ) return true;
		var ent = made.Entity;
		if ( ent is not { IsValid: true } ) return false;
		IGameConstraint? nocollide = null, weld = null;
		if ( Num( "parent" ) == 1 )
		{
			if ( trace.Entity is { IsValid: true } te )
			{
				if ( !ClientConVar.ContainsKey( "noclip" ) || Num( "noclip" ) == 1 ) nocollide = Env.NoCollide( ent, te, (int)trace.PhysicsBone );
				Env.SetParent( ent, te );
			}
		}
		else if ( !Owner.KeyDown( InWalk ) )
		{
			weld = Env.Weld( ent, trace.Entity, (int)trace.PhysicsBone, (GlobalConVar( "wire_tool_weldworld", "0" )) != "0" );
			if ( GlobalConVar( "wire_tool_nocollide", "1" ) != "0" ) Env.SetCollisionGroupWorld( ent );
		}
		var undo = new List<object> { ent };
		if ( weld != null ) undo.Add( weld );
		if ( nocollide != null ) undo.Add( nocollide );
		Env.Undo( WireClass!, undo );
		Env.AddCleanup( WireClass!, ent );
		PostMake( ent, trace );
		Env.ApplyEntityModifiers( ent );
		return true;
	}

	/// <summary>The toolgun's right click; tools without one refuse (the base tool has none, except linking tools).</summary>
	public virtual bool RightClick( TraceResult trace ) => SingleLink != null ? LinkRightClick( trace ) : false;

	/// <summary>WireToolObj:Reload (or the linking tools' Reload).</summary>
	public virtual bool Reload( TraceResult trace ) => SingleLink != null ? LinkReload( trace ) : BaseReload( trace );

	protected bool BaseReload( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } e ) return false;
		if ( ReloadSetsModel )
		{
			Env.SetConVar( Mode + "_model", e.GetModel() );
			Owner.PrintMessage( 3, DisplayName + " model set to " + e.GetModel() );
			return true;
		}
		if ( e.GetParent() is { IsValid: true } )
		{
			Env.Unparent( e, e.GetPos() );
			Owner.ChatPrint( "Entity unparented." );
			return true;
		}
		return false;
	}

	protected const int InSpeed = 131072, InWalk = 262144;

	/// <summary>The linking tools' Think (SetupLinking without SingleLink): lets go of the stage once shift is released.</summary>
	public virtual void Think()
	{
		if ( SingleLink == false && HasLinked )
		{
			if ( !Owner.KeyDown( InSpeed ) ) Stage = 0;
			if ( Stage == 0 ) HasLinked = false;
		}
	}

	// ---- linking (WireToolSetup.SetupLinking) ----
	/// <summary>ENT:LinkEnt(ent) of the controller: (ok, message).</summary>
	protected virtual (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => (false, "That entity cannot be linked");
	/// <summary>ENT:UnlinkEnt(ent).</summary>
	protected virtual (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => (false, null);
	/// <summary>ENT:ClearEntities(); false when the device has none (then ENT:UnlinkEnt() is called by <see cref="UnlinkAll"/>).</summary>
	protected virtual bool ClearEntities( IGameEntity controller ) => false;
	protected virtual void UnlinkAll( IGameEntity controller ) { }

	bool ShiftHeld => Owner.KeyDown( InSpeed );

	protected bool LinkRightClick( TraceResult trace )
	{
		var ent = trace.Entity;
		if ( ent is not { IsValid: true } || ent.IsPlayer() ) return false;
		if ( Stage == 0 )
		{
			if ( CheckHitOwnClass( trace ) ) { Controller = ent; Stage = 1; return true; }
			return false;
		}
		if ( Stage == 1 )
		{
			if ( Controller is not { IsValid: true } ) { Stage = 0; return false; }
			var (ok, msg) = Link( Controller, ent );
			if ( ok )
			{
				if ( SingleLink == true || !ShiftHeld ) Stage = 0;
				HasLinked = true;
				Env.Notify( "Linked entity: " + ent + " to the " + DisplayName, 0, 5 );
			}
			else Env.Notify( msg ?? "That entity is already linked to the " + DisplayName, 1, 5 );
			return ok;
		}
		return false;
	}

	protected bool LinkReload( TraceResult trace )
	{
		var ent = trace.Entity;
		if ( ent is not { IsValid: true } || ent.IsPlayer() ) { Stage = 0; return false; }
		if ( CheckHitOwnClass( trace ) )
		{
			Stage = 0;
			if ( ClearEntities( ent ) ) Env.Notify( "All entities unlinked from the " + DisplayName, 0, 7 );
			else { UnlinkAll( ent ); Env.Notify( "Unlinked " + DisplayName, 0, 5 ); }
			return true;
		}
		if ( Stage == 1 )
		{
			var (ok, msg) = Unlink( Controller!, ent );
			if ( ok )
			{
				if ( !ShiftHeld ) Stage = 0;
				HasLinked = true;
				Env.Notify( "Unlinked entity: " + ent + " from the " + DisplayName, 0, 5 );
			}
			else Env.Notify( msg ?? "That entity is not linked to the " + DisplayName, 1, 5 );
			return ok;
		}
		return false;
	}
}
