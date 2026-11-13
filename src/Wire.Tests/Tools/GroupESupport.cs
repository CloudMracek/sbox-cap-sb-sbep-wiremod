using System.Collections.Generic;
using Wire.Entities;
using Wire.Gates;
using Wire.Tools;

namespace Wire.Tests.Tools;

/// <summary>Recording host for the group E tools (<see cref="IToolEnvE"/>).</summary>
sealed class FakeHostE : IToolEnvE
{
	readonly FakeToolEnv env;
	public FakeHostE( FakeToolEnv env ) => this.env = env;

	public readonly List<(string Msg, object?[] Args)> Nets = new();
	public readonly List<string> Calls = new();
	public readonly List<(IGamePlayer To, string Msg)> NetTo = new();
	public readonly HashSet<string> Queries = new();
	public bool QueryAnswer;
	public IGamePlayer? Owner2;
	public string Name = "";
	public double Mouse;
	public bool RemovedAny;
	public List<string> Removed = new();
	public bool MakeHydraulicOk = true, MakeMotorOk = true;

	public IGameEntity? MakeGate( string action, bool noclip, Vec3 pos, Ang ang, string model )
	{
		var e = new FakeEntity( 500 + env.Made.Count, "gmod_wire_gate" ) { Pos = pos, Yaw = ang.Y, Model = model, Owner = env.Player, Phys = new FakePhysics() };
		var g = new WireGate( env.World, action, noclip );
		env.Game.AttachWireNode( g, e );
		env.Made.Add( e );
		env.Log.Add( $"gate {action} noclip={noclip} ang={ang}" );
		return e;
	}

	public IGameEntity? MakeChip( string className, Vec3 pos, Ang ang, string model, IReadOnlyDictionary<string, object> settings )
	{
		var e = new FakeEntity( 600 + env.Made.Count, className ) { Pos = pos, Yaw = ang.Y, Model = model, Owner = env.Player, Phys = new FakePhysics() };
		env.Made.Add( e );
		Calls.Add( "make " + className + " " + model );
		return e;
	}

	public void Net( IGamePlayer to, string message, params object?[] args ) { Nets.Add( (message, args) ); NetTo.Add( (to, message) ); }
	public void ChipCall( IGameEntity chip, string method, params object?[] args ) => Calls.Add( method + "(" + string.Join( ",", args ) + ")" );
	public bool ChipQuery( IGameEntity chip, string query, object? arg = null ) { Calls.Add( "?" + query ); return Queries.Contains( query ) || QueryAnswer; }
	public IGamePlayer? ChipOwner( IGameEntity chip ) => Owner2 ?? chip.GetPlayer();
	public string ChipName( IGameEntity chip ) => Name;
	public void SetUploadTarget( IGameEntity? chip, IGamePlayer ply ) => Calls.Add( "uploadtarget " + chip?.EntIndex );
	public void AttachDebugger( IGameEntity? chip, IGamePlayer ply ) => Calls.Add( "debugger " + (chip?.EntIndex.ToString() ?? "nil") );
	public bool RemoveConstraints( IGameEntity ent, string type ) { Removed.Add( type ); return RemovedAny; }
	public double MouseX() => Mouse;
}

static class GroupE
{
	public static readonly Vec3 Up = new( 0, 0, 1 );
	public static FakeEntity World() => new( 0, "worldspawn" ) { World = true };
	public static (FakeToolEnv Env, FakeHostE Host, T Tool) Mk<T>( string name ) where T : WireTool
	{
		var env = new FakeToolEnv( ToolRegistry.Create( name )! );
		var host = new FakeHostE( env );
		((GroupETool)env.Tool).HostE = host;
		return (env, host, (T)env.Tool);
	}

	/// <summary>An engine entity carrying a freshly built device of a registered class.</summary>
	public static FakeEntity Dev( FakeToolEnv env, string cls )
	{
		var e = (FakeEntity)env.MakeWireEnt( cls, Vec3.Zero, default, "m.mdl", new Dictionary<string, object>() )!;
		env.Game.AttachWireNode( env.DeviceOf( e ), e );
		return e;
	}

	public static FakeEntity Prop( int i ) => new( i, "prop_physics" ) { Phys = new FakePhysics() };
}
