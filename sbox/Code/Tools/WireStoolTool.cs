using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Entities;
using Wire.Gates;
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

	public override string Description => ToolRegistry.Has( Stool ) ? ToolRegistry.Create( Stool ).DisplayName : $"Unknown stool '{Stool}'";
	public override IEnumerable<string> TraceIgnoreTags => ["constraint", "collision"];

	protected override void OnStart()
	{
		base.OnStart();
		RegisterAction( ToolInput.Primary, () => ToolRegistry.Create( Stool )?.LeftHelp ?? "Use", () => Click( ToolInput.Primary ) );
		RegisterAction( ToolInput.Secondary, () => ToolRegistry.Create( Stool )?.RightHelp ?? "Use", () => Click( ToolInput.Secondary ) );
		RegisterAction( ToolInput.Reload, () => ToolRegistry.Create( Stool )?.ReloadHelp ?? "Reload", () => Click( ToolInput.Reload ) );
	}

	void Click( ToolInput input )
	{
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
		// Placeholder model: the Lua model path is not available yet, so the scaled dev box stands in.
		var go = WireSpawn.Device( className, new Transform( ToS( pos ), Rot( ang ) ), default, true );
		var ent = go.AddComponent<DeviceEntity>();
		ent.ClassKey = className;
		ent.SettingsSpec = DeviceEntity.FormatSettings( settings );
		Ownable.Set( go, caller );
		go.NetworkSpawn( true, null );
		tool.TrackCreated( go );
		Created.Add( go );
		return sys.Game.Wrap( go );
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
