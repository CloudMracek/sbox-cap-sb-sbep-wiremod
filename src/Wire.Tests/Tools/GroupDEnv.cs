using System.Collections.Generic;
using Wire.Entities;
using Wire.Tools;

namespace Wire.Tests.Tools;

/// <summary>A motor constraint stand-in for the wheel tool.</summary>
sealed class FakeMotor : FakeConstraint, IWireMotorConstraint
{
	public double Torque { get; set; } = 1000;
	public double ForceLimit_ { get; set; }
	double IWireMotorConstraint.ForceLimit => ForceLimit_;
	public double Friction { get; set; }
	public IGameEntity? Ent1 { get; set; }
	public IGameEntity? Ent2 { get; set; }
	public void Fire( string input, string param, double delay ) { }
}

/// <summary>FakeToolEnv plus the group D host facilities (motor, delete-on-remove, value net message); made devices are attached to their entity.</summary>
sealed class DEnv : IToolEnv, IToolEnvGroupD
{
	public DEnv( string toolName )
	{
		Inner = new FakeToolEnv( ToolRegistry.Create( toolName )! );
		Tool.Env = this;
	}

	public FakeToolEnv Inner { get; }
	public WireTool Tool => Inner.Tool;
	public ToolConVars ConVars => Inner.ConVars;
	public FakePlayer Player => Inner.Player;
	public FakeWorld Game => Inner.Game;
	public List<string> Log => Inner.Log;
	public List<FakeEntity> Made => Inner.Made;
	public WireDevice DeviceOf( IGameEntity e ) => Inner.DeviceOf( e );
	public WireDevice? LookupDevice( IGameEntity e ) => Inner.LookupDevice( e );

	// ---- IToolEnv (delegated) ----
	public IGamePlayer Owner => Inner.Owner;
	public WireWorld World => Inner.World;
	public bool CheckLimit( string limitName ) => Inner.CheckLimit( limitName );
	public bool IsValidModel( string model ) => Inner.IsValidModel( model );
	public bool IsValidPhysicsObject( IGameEntity? ent, int bone ) => Inner.IsValidPhysicsObject( ent, bone );
	public IGameEntity? MakeWireEnt( string className, Vec3 pos, Ang ang, string model, IReadOnlyDictionary<string, object> settings )
	{
		var e = Inner.MakeWireEnt( className, pos, ang, model, settings );
		if ( e is FakeEntity f && Inner.Devices.TryGetValue( f, out var d ) ) Inner.Game.AttachWireNode( d, f );
		return e;
	}
	public void Setup( IGameEntity ent, IReadOnlyDictionary<string, object> settings ) => Inner.Setup( ent, settings );
	public IGameConstraint? Weld( IGameEntity ent, IGameEntity? target, int bone, bool weldWorld ) => Inner.Weld( ent, target, bone, weldWorld );
	public IGameConstraint? NoCollide( IGameEntity ent, IGameEntity target, int bone ) => Inner.NoCollide( ent, target, bone );
	public void SetCollisionGroupWorld( IGameEntity ent ) => Inner.SetCollisionGroupWorld( ent );
	public void SetParent( IGameEntity ent, IGameEntity parent ) => Inner.SetParent( ent, parent );
	public void Unparent( IGameEntity ent, Vec3 pos ) => Inner.Unparent( ent, pos );
	public void SetPos( IGameEntity ent, Vec3 pos ) => Inner.SetPos( ent, pos );
	public void Undo( string name, IReadOnlyList<object> entities ) => Inner.Undo( name, entities );
	public void AddCleanup( string type, IGameEntity ent ) => Inner.AddCleanup( type, ent );
	public void SetConVar( string name, string value ) => Inner.SetConVar( name, value );
	public Vec3 ObbMins( IGameEntity ent ) => Inner.ObbMins( ent );
	public Vec3 ObbMaxs( IGameEntity ent ) => Inner.ObbMaxs( ent );
	public void Notify( string text, int type, double duration ) => Inner.Notify( text, type, duration );

	// ---- IToolEnvGroupD ----
	public readonly List<(IGameEntity Wheel, IGameEntity? Target, int Bone, Vec3 L1, Vec3 L2, double Friction, double Torque, double ForceTime, double NoCollide, double ForceLimit)> Motors = new();
	public readonly List<string> Cleanups = new();
	public readonly List<(IGameEntity Owner, IGameEntity Dependent)> Dependents = new();
	public readonly List<IReadOnlyList<ValueEntry>> Sent = new();
	public int MotorDirection = -1;
	public FakeConstraint? LastAxis;
	public FakeMotor? LastMotor;

	public WheelMotor? CreateMotor( IGameEntity wheel, IGameEntity? target, int bone, Vec3 lpos1, Vec3 lpos2, double friction, double torque, double forcetime, double nocollide, double forcelimit )
	{
		Motors.Add( (wheel, target, bone, lpos1, lpos2, friction, torque, forcetime, nocollide, forcelimit) );
		LastAxis = new FakeConstraint { Kind = "Axis" };
		LastMotor = new FakeMotor { Friction = friction, Torque = torque };
		return new WheelMotor( LastMotor, LastAxis, MotorDirection );
	}
	public void AddCleanup( string type, IGameConstraint constraint ) => Cleanups.Add( type );
	public void DeleteOnRemove( IGameEntity owner, IGameEntity dependent ) => Dependents.Add( (owner, dependent) );
	public void SendValues( IReadOnlyList<ValueEntry> values ) => Sent.Add( values );
}
