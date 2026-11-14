using System.Collections.Generic;
using Wire.Entities;
using Wire.Tools;

namespace Wire.Tests.Tools;

/// <summary>A tool environment on the fake game: devices come from the entity registry and every call is recorded in <see cref="Log"/>.</summary>
sealed class FakeToolEnv : IToolEnv
{
	public FakeToolEnv( WireTool tool )
	{
		Tool = tool;
		World = new WireWorld { Game = Game };
		ConVars = new ToolConVars( tool.ClientConVar );
		tool.Env = this;
	}

	public WireTool Tool { get; }
	public FakeWorld Game { get; } = new();
	public FakePlayer Player { get; } = new( 1, "Tooler" ) { Phys = new FakePhysics() };
	public IGamePlayer Owner => Player;
	public ToolConVars ConVars { get; }
	public WireWorld World { get; }
	public readonly List<string> Log = new();
	public readonly List<FakeEntity> Made = new();
	public readonly Dictionary<FakeEntity, WireDevice> Devices = new();
	public bool LimitReached;
	public HashSet<string> BadModels = new();
	public Vec3 Mins = new( -1, -2, -3 ), Maxs = new( 4, 5, 6 );
	int next = 200;

	public bool CheckLimit( string limitName ) { Log.Add( "limit " + limitName ); return !LimitReached; }
	public bool IsValidModel( string model ) => !BadModels.Contains( model );
	public bool IsValidPhysicsObject( IGameEntity? ent, int bone ) => ent == null || ent.IsWorld() || !ent.IsValid || ent.GetPhysicsObject() is { IsValid: true };

	public IGameEntity? MakeWireEnt( string className, Vec3 pos, Ang ang, string model, IReadOnlyDictionary<string, object> settings )
	{
		var dev = EntityRegistry.Create( World, className, settings, Player );
		if ( dev == null ) return null;
		var e = new FakeEntity( next++, className ) { Pos = pos, Yaw = ang.Y, Model = model, Owner = Player, Phys = new FakePhysics() };
		Made.Add( e );
		Devices[e] = dev;
		Game.AttachWireNode( dev, e ); // the engine entity the scripted entity of the device stands on
		Log.Add( $"make {className} {model} pos={pos} ang={ang}" );
		return e;
	}
	public void Setup( IGameEntity ent, IReadOnlyDictionary<string, object> settings )
	{
		Log.Add( "setup " + ent.ClassName );
		if ( ent is FakeEntity f && Devices.TryGetValue( f, out var d ) ) d.ApplySettings( settings );
	}
	public IGameConstraint? Weld( IGameEntity ent, IGameEntity? target, int bone, bool weldWorld )
	{
		Log.Add( $"weld bone={bone} world={weldWorld}" );
		if ( target == null || (!target.IsValid && !weldWorld) ) return null;
		return new FakeConstraint { Kind = "Weld" };
	}
	public IGameConstraint? NoCollide( IGameEntity ent, IGameEntity target, int bone ) { Log.Add( "nocollide" ); return new FakeConstraint { Kind = "NoCollide" }; }
	public void SetCollisionGroupWorld( IGameEntity ent ) => Log.Add( "collisiongroup world" );
	public void SetParent( IGameEntity ent, IGameEntity parent ) { Log.Add( "parent" ); ((FakeEntity)ent).Parent = parent; }
	public void Unparent( IGameEntity ent, Vec3 pos ) { Log.Add( "unparent" ); ((FakeEntity)ent).Parent = null; }
	public void SetPos( IGameEntity ent, Vec3 pos ) { Log.Add( "setpos " + pos ); ((FakeEntity)ent).Pos = pos; }
	public readonly List<(string Name, int Count)> Undos = new();
	public void Undo( string name, IReadOnlyList<object> entities ) => Undos.Add( (name, entities.Count) );
	public void AddCleanup( string type, IGameEntity ent ) => Log.Add( "cleanup " + type );
	public readonly List<(string Name, IReadOnlyDictionary<string, object> Data)> Modifiers = new();
	public void StoreEntityModifier( IGameEntity ent, string name, IReadOnlyDictionary<string, object> data ) => Modifiers.Add( (name, data) );
	public void SetConVar( string name, string value ) { Log.Add( $"convar {name}={value}" ); }
	public Vec3 ObbMins( IGameEntity ent ) => Mins;
	public Vec3 ObbMaxs( IGameEntity ent ) => Maxs;
	public readonly List<string> Notes = new();
	public void Notify( string text, int type, double duration ) => Notes.Add( text );

	public WireDevice? LookupDevice( IGameEntity e ) => e is FakeEntity f && Devices.TryGetValue( f, out var d ) ? d : null;
	public WireDevice DeviceOf( IGameEntity e ) => Devices[(FakeEntity)e];
	public static TraceResult Hit( IGameEntity? ent, Vec3 pos, Vec3 normal ) => new() { Hit = true, Entity = ent, HitPos = pos, HitNormal = normal, HitNonWorld = ent != null && !ent.IsWorld(), Fraction = 0.5 };
}
