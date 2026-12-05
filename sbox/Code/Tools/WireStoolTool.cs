using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Entities;
using Wire.E2;
using Wire.Gates;
using Wire.Menu;
using Wire.Tools;
using CoreTool = Wire.Tools.WireTool;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// Hosts any Wiremod stool (the Wire.Core <see cref="WireTool"/> registry) behind one toolgun mode: "Stool" is the stool name
/// ("button", "thruster", ...), "Settings" the player's client convars of that stool as "name=value" lines (the Lua
/// ClientConVar defaults apply to the rest). Primary / secondary / reload run the stool's LeftClick / RightClick / Reload on the host.
/// </summary>
[Title( "Wire Stool" )]
[Icon( "🧰" )]
[ClassName( "wiremod_stool" )]
[HiddenToolMode]
[Group( "Wire" )]
public sealed class WireStoolTool : ToolMode, IWireTool
{
	[Property, Title( "Stool" )]
	public string Stool { get; set; } = "button";

	[Property, Title( "Settings" )]
	public string Settings { get; set; } = "";

	CoreTool stool;
	string stoolName;

	// wire_adv (the wiring tool) and wire_debugger are not Core stools: the engine layer runs them (see WireAdvDriver).
	bool IsAdv => Stool == WireAdvNames.Adv;
	bool IsDebugger => Stool == WireAdvNames.Debugger;
	WireAdvDriver adv;
	WireAdvDriver Adv => adv ??= new WireAdvDriver( this, () => Settings ) { Upload = Upload };
	WireDebuggerDriver dbg;
	WireDebuggerDriver Dbg => dbg ??= new WireDebuggerDriver( this, () => Settings );
	string lastStool;

	// Cached per stool name: the labels are read every frame by the tool panel.
	string cachedName;
	CoreTool cachedInfo;
	CoreTool Info { get { if ( cachedName != Stool ) { cachedName = Stool; cachedInfo = ToolRegistry.Create( Stool ); } return cachedInfo; } }

	public override string Description => IsAdv ? Adv.Description : IsDebugger ? "Shows selected components info on the HUD." : Info?.DisplayName ?? $"Unknown stool '{Stool}'";
	public override IEnumerable<string> TraceIgnoreTags => ["constraint", "collision"];

	protected override void OnStart()
	{
		base.OnStart();
		RegisterAction( ToolInput.Primary, () => IsAdv ? Adv.Primary : IsDebugger ? WireDebuggerDriver.LeftHelp : Info?.LeftHelp ?? "Use", () => Click( ToolInput.Primary ) );
		RegisterAction( ToolInput.Secondary, () => IsAdv ? Adv.Secondary : IsDebugger ? WireDebuggerDriver.RightHelp : Info?.RightHelp ?? "Use", () => Click( ToolInput.Secondary ) );
		RegisterAction( ToolInput.Reload, () => IsAdv ? Adv.Reload : IsDebugger ? WireDebuggerDriver.ReloadHelp : Info?.ReloadHelp ?? "Reload", () => Click( ToolInput.Reload ) );
	}

	public override void OnControl()
	{
		// SWEP:Think: self.Mode = owner:GetInfo( "gmod_toolmode" ), every frame. The Q menu only writes the convar (CC_GMOD_Tool), so the
		// stool follows the last click whatever this component holds (the cookie ToolMode.OnEnabled loads, the instance from before a hotload).
		var stool = Stool;
		var settings = Settings;
		GmodTool.Local.Think( ref stool, ref settings );
		if ( Stool != stool ) Stool = stool;
		if ( Settings != settings ) Settings = settings;
		if ( lastStool != Stool ) { adv?.OnDisabled(); lastStool = Stool; }
		if ( IsAdv ) IsValidState = Adv.Update( DebugOverlay );
		else if ( IsDebugger ) IsValidState = Dbg.Update();
		else if ( Stool == "expression2" ) PollEditorUpload();
		base.OnControl();
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		adv?.OnDisabled();
		if ( subscribed ) { E2EditorHub.Upload -= OnEditorUpload; subscribed = false; }
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Upload( string data, string settings )
	{
		if ( !FireToolAction( ToolInput.Primary ) ) return;
		foreach ( var err in WireAdvDriver.ApplyUpload( Scene, data, settings ) ) Log.Warning( $"[wire] {err}" );
		FirePostToolAction( ToolInput.Primary );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Unwire( GameObject ent, string names )
	{
		if ( !FireToolAction( ToolInput.Reload ) ) return;
		WireAdvDriver.ApplyUnwire( ent, names );
		FirePostToolAction( ToolInput.Reload );
	}

	/// <summary>net WireExpression2_OpenEditor / the chip download: shows the E2 editor of the Wire tab (with the chip's code for a download).</summary>
	[Rpc.Owner]
	internal void OpenE2Editor( string code ) => E2EditorHub.Open( code );

	/// <summary>net wire_expression2_tool_upload: the editor's script goes to the chip.</summary>
	[Rpc.Owner]
	internal void E2Upload( GameObject chip )
	{
		if ( string.IsNullOrEmpty( E2EditorHub.UploadedCode ) || !chip.IsValid() ) return;
		chip.GetComponentInParent<E2ChipEntity>()?.UploadCode( E2EditorHub.UploadedCode );
	}

	// The editor's Upload button sends the script to the chip the player aims at (a placed chip gets it through E2Upload).
	string pendingUpload;
	void OnEditorUpload( string code ) => pendingUpload = code;
	bool subscribed;

	void PollEditorUpload()
	{
		if ( !subscribed ) { E2EditorHub.Upload += OnEditorUpload; subscribed = true; }
		if ( pendingUpload == null ) return;
		var code = pendingUpload;
		pendingUpload = null;
		var chip = TraceSelect().IsValid() ? TraceSelect().GameObject?.GetComponentInParent<E2ChipEntity>() : null;
		if ( chip != null ) chip.UploadCode( code );
	}

	void Click( ToolInput input )
	{
		if ( IsAdv )
		{
			switch ( input )
			{
				case ToolInput.Primary: Adv.OnPrimary(); break;
				case ToolInput.Secondary: Adv.OnSecondary(); break;
				default: Adv.OnReload( Unwire ); break;
			}
			return;
		}
		if ( IsDebugger )
		{
			switch ( input )
			{
				case ToolInput.Primary: Dbg.OnPrimary(); break;
				case ToolInput.Secondary: Dbg.OnSecondary(); break;
				default: Dbg.OnReload(); break;
			}
			return;
		}
		var select = TraceSelect();
		if ( !select.IsValid() ) return;
		Run( select, input, Settings, Stool );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Run( SelectionPoint point, ToolInput input, string settings, string stoolName )
	{
		if ( !ToolRegistry.Has( stoolName ) ) return;
		if ( !FireToolAction( input ) ) return;
		// One tool object per toolgun mode, so the stages of linking tools survive between clicks.
		if ( stool == null || this.stoolName != stoolName ) { stool = ToolRegistry.Create( stoolName ); this.stoolName = stoolName; }

		var sys = Scene.GetSystem<WireSystem>();
		var env = new SboxToolEnv( this, sys, stool, Rpc.Caller, settings );
		stool.Env = env;
		var trace = env.TraceOf( point );
		var ok = input switch
		{
			ToolInput.Primary => stool.LeftClick( trace ),
			ToolInput.Secondary => stool.RightClick( trace ),
			_ => stool.Reload( trace ),
		};
		if ( !ok ) return;
		foreach ( var go in env.Created ) Track( go );
		CheckContraptionStats( point.GameObject );
		FirePostToolAction( input );
	}

	internal void TrackCreated( GameObject go ) => ApplyPhysicsProperties( go );
}

/// <summary>The stool environment on S&amp;box objects: devices are scaled dev boxes carrying a <see cref="DeviceEntity"/> (see WireSpawn).</summary>
sealed class SboxToolEnv : IToolEnv, IToolEnvE, IToolEnvGroupD
{
	readonly WireStoolTool tool;
	readonly WireSystem sys;
	readonly Connection caller;
	public readonly List<GameObject> Created = new();

	public SboxToolEnv( WireStoolTool tool, WireSystem sys, CoreTool stool, Connection caller, string settings )
	{
		this.tool = tool;
		this.sys = sys;
		this.caller = caller;
		ConVars = new ToolConVars( stool.ClientConVar );
		foreach ( var line in (settings ?? "").Split( '\n', System.StringSplitOptions.RemoveEmptyEntries ) )
		{
			int eq = line.IndexOf( '=' );
			if ( eq > 0 ) ConVars.Set( line[..eq].Trim(), line[(eq + 1)..].Trim() );
		}
	}

	public ToolConVars ConVars { get; }
	public WireWorld World => sys.World;
	public IGamePlayer Owner => sys.Game.Wrap( Player.FindForConnection( caller )?.GameObject ) as IGamePlayer;

	/// <summary>The Core trace of the toolgun's selection: the surface point and its normal (the selection's up).</summary>
	public TraceResult TraceOf( ToolMode.SelectionPoint p )
	{
		var tx = p.WorldTransform();
		var ent = p.IsWorld ? null : sys.Game.Wrap( p.GameObject );
		return new TraceResult
		{
			Hit = true, Entity = ent, HitPos = ToW( tx.Position ), HitNormal = ToW( tx.Rotation.Up ), HitNonWorld = ent != null,
			Fraction = 0.5, HitWorld = p.IsWorld,
		};
	}

	GameObject Go( IGameEntity e ) => (e as SboxEntity)?.Go;

	// Sandbox limits and model validation are the gamemode's own (LimitsSystem checks on NetworkSpawn); nothing to add here.
	public bool CheckLimit( string limitName ) => true;
	public bool IsValidModel( string model ) => true;
	public bool IsValidPhysicsObject( IGameEntity ent, int bone ) => ent == null || Go( ent ) is not { } go || go.GetComponent<Rigidbody>().IsValid();

	public IGameEntity MakeWireEnt( string className, Vec3 pos, Ang ang, string model, IReadOnlyDictionary<string, object> settings )
	{
		if ( !EntityRegistry.Has( className ) ) return null;
		// The stool's model (cap_creator passes none: the class's own model); a model that is not converted or fails to load becomes the dev shape.
		var cap = CapCatalog.Entries.FirstOrDefault( e => e.Class == className );
		var src = string.IsNullOrEmpty( model ) ? (cap?.Model ?? "") : model;
		var m = src.Length > 0 ? ModelMap.Resolve( src ) : new SboxModel( ModelMap.Box, 0.2f );
		var go = WireSpawn.Device( className, new Transform( ToS( pos ), Rot( ang ) ), default, true, m.Path, m.Scale, src.Length > 0 ? ModelMap.Shape( src ) : default, cap?.Kind );
		var ent = go.AddComponent<DeviceEntity>();
		if ( cap != null ) go.AddComponent<CapVisual>();
		ent.ClassKey = className;
		ent.SettingsSpec = DeviceEntity.FormatSettings( settings );
		Ownable.Set( go, caller );
		go.NetworkSpawn( true, null );
		// stargate_base: phys:EnableMotion(false) (a stargate weighs 32 tons), the gate stands where it was placed (set after the spawn: before it the body ignores it)
		if ( cap?.Kind == Wire.Entities.CapKind.Gate && go.GetComponent<Rigidbody>() is { } rb ) rb.MotionEnabled = false;
		tool.TrackCreated( go );
		Created.Add( go );
		return sys.Game.Wrap( go );
	}

	/// <summary>The device object for a Source model of the Wire tab: its mapped S&amp;box model and scale.</summary>
	static GameObject Spawn( string name, Vec3 pos, Ang ang, string model )
	{
		var m = ModelMap.Resolve( model ?? "" );
		return WireSpawn.Device( name, new Transform( ToS( pos ), Rot( ang ) ), default, true, m.Path, m.Scale );
	}

	public void Setup( IGameEntity ent, IReadOnlyDictionary<string, object> settings )
	{
		if ( Go( ent )?.GetComponentInParent<DeviceEntity>() is not { } dev ) return;
		dev.SettingsSpec = DeviceEntity.FormatSettings( settings );
		dev.Device?.ApplySettings( settings );
	}

	public IGameConstraint Weld( IGameEntity ent, IGameEntity target, int bone, bool weldWorld )
	{
		var a = Go( ent );
		var b = target == null ? null : Go( target );
		if ( !a.IsValid() || !b.IsValid() ) return null;
		var joint = a.AddComponent<FixedJoint>();
		joint.Attachment = Joint.AttachmentMode.LocalFrames;
		joint.LocalFrame2 = b.WorldTransform.WithScale( 1 ).ToLocal( a.WorldTransform );
		joint.LocalFrame1 = new Transform();
		joint.AngularFrequency = 0;
		joint.LinearFrequency = 0;
		joint.Body = b;
		joint.EnableCollision = false;
		return new SboxJointHandle( joint );
	}

	public IGameConstraint NoCollide( IGameEntity ent, IGameEntity target, int bone ) => null;
	public void SetCollisionGroupWorld( IGameEntity ent ) { if ( Go( ent ) is { } go ) go.Tags.Add( "debris" ); }
	public void SetParent( IGameEntity ent, IGameEntity parent ) { if ( Go( ent ) is { } go && Go( parent ) is { } p ) go.SetParent( p, true ); }
	public void Unparent( IGameEntity ent, Vec3 pos ) { if ( Go( ent ) is { } go ) { go.SetParent( null, true ); go.WorldPosition = ToS( pos ); } }
	public void SetPos( IGameEntity ent, Vec3 pos ) { if ( Go( ent ) is { } go ) go.WorldPosition = ToS( pos ); }
	public void Undo( string name, IReadOnlyList<object> entities ) { } // the wire undo system records the objects the tool tracked
	public void AddCleanup( string type, IGameEntity ent ) { }
	public void SetConVar( string name, string value ) { }

	public Vec3 ObbMins( IGameEntity ent ) => ent.OBBMins();
	public Vec3 ObbMaxs( IGameEntity ent ) => ent.OBBMaxs();
	// ---- IToolEnvE: gates and chips. Chips (expression2, cpu, gpu...) have no S&box entity yet: the defaults refuse. ----
	public IGameEntity MakeGate( string action, bool noclip, Vec3 pos, Ang ang, string model )
	{
		if ( GateActions.Get( action ) is not { IsBanned: false } ) return null;
		var go = WireSpawn.Device( "wire_gate", new Transform( ToS( pos ), Rot( ang ) ), default, true );
		go.AddComponent<GateEntity>().Action = action;
		Ownable.Set( go, caller );
		go.NetworkSpawn( true, null );
		tool.TrackCreated( go );
		Created.Add( go );
		return sys.Game.Wrap( go );
	}

	// ---- chips: expression2 ----
	public IGameEntity MakeChip( string className, Vec3 pos, Ang ang, string model, IReadOnlyDictionary<string, object> settings )
	{
		if ( className != "gmod_wire_expression2" ) return null;
		var go = Spawn( className, pos, ang, model );
		go.AddComponent<E2ChipEntity>();
		Ownable.Set( go, caller );
		go.NetworkSpawn( true, null );
		tool.TrackCreated( go );
		Created.Add( go );
		return sys.Game.Wrap( go );
	}

	E2ChipEntity ChipOf( IGameEntity e ) => Go( e )?.GetComponentInParent<E2ChipEntity>();

	public void Net( IGamePlayer to, string message, params object[] args )
	{
		switch ( message )
		{
			case "WireExpression2_OpenEditor": tool.OpenE2Editor( null ); break;
			case "wire_expression2_tool_upload":
				if ( args.Length > 0 && args[0] is int idx && sys.Game.GetEntity( idx ) is { } e && Go( e ) is { } go ) tool.E2Upload( go );
				break;
		}
	}

	public void ChipCall( IGameEntity chip, string method, params object[] args )
	{
		var c = ChipOf( chip )?.Chip;
		if ( c == null ) return;
		if ( method == "Reset" ) c.Reset();
		else if ( method == "Expression2Download" ) tool.OpenE2Editor( c.Original ?? "" );
	}

	public bool ChipQuery( IGameEntity chip, string query, object arg = null ) => query switch
	{
		"context" => ChipOf( chip )?.Chip?.Context != null,
		_ => false,
	};

	public string ChipName( IGameEntity chip ) => ChipOf( chip )?.Chip?.Name ?? "";

	// ---- IToolEnvGroupD: the wheel's motor constraint and the value tool's message have no S&box counterpart yet ----
	public WheelMotor CreateMotor( IGameEntity wheel, IGameEntity target, int bone, Vec3 lpos1, Vec3 lpos2, double friction, double torque, double forcetime, double nocollide, double forcelimit ) => null;
	public void AddCleanup( string type, IGameConstraint constraint ) { }
	public void DeleteOnRemove( IGameEntity owner, IGameEntity dependent )
	{
		if ( Go( owner ) is { } o && Go( dependent ) is { } d ) o.GetOrAddComponent<DeleteWith>().Dependents.Add( d );
	}
	public void SendValues( IReadOnlyList<ValueEntry> values ) { }

	public WireDevice LookupDevice( IGameEntity ent ) => ent == null ? null : sys.Game.NodeOf( ent ) as WireDevice;
	public void Notify( string text, int type, double duration ) => Owner?.AddNotify( text, type, duration );
}

/// <summary>owner:DeleteOnRemove(ent): the listed objects are destroyed with the owner.</summary>
public sealed class DeleteWith : Component
{
	public List<GameObject> Dependents { get; } = new();
	protected override void OnDestroy()
	{
		foreach ( var d in Dependents ) if ( d.IsValid() ) d.Destroy();
	}
}
