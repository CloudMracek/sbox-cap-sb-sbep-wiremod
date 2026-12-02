using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class MotionSpawnerTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	static FakeEntity E( FakeWorld f, WireNode n ) => (FakeEntity)f.EntityOf( n )!;
	static Dictionary<string, object> S( params (string, object)[] kv ) => kv.ToDictionary( k => k.Item1, k => k.Item2 );

	/// <summary>A translated gmod_wire_* entity spawned the engine way: the registry device, then the tool's settings (MakeWireEnt's Setup args).</summary>
	static WireEntDevice Ent( WireWorld w, string cls, Dictionary<string, object> s )
	{
		var d = (WireEntDevice)EntityRegistry.Create( w, cls, s )!;
		Assert.NotNull( d.Scripted );
		return d;
	}

	[Fact]
	public void GpsStoresRecallsAndLoops()
	{
		var (w, f) = Mk();
		var g = Ent( w, "gmod_wire_gps", S() );
		Assert.Equal( "gmod_wire_gps", g.ClassName );
		Assert.IsType<GmodWireGps>( g.Scripted );
		Assert.Equal( "GPS", g.WireDebugName );
		var e = E( f, g );
		e.Pos = new Vec3( 1, 2, 3 );
		var store = Dev.Drive( g, "Store/Save Pos" );
		var next = Dev.Drive( g, "Next" );
		var rem = Dev.Drive( g, "Remove Save Position" );
		Dev.Set( store, 1.0 );
		e.Pos = new Vec3( 10, 20, 30 );
		Dev.Set( store, 0.0 ); Dev.Set( store, 1.0 );
		Dev.Tick( w, 30 );
		Assert.Equal( 10.0, Dev.N( g, "X" ) );
		Assert.Equal( new Vec3( 10, 20, 30 ), Dev.Out( g, "Vector" ) );
		Assert.Equal( 2.0, Dev.N( g, "Current Memory" ) );
		Assert.Equal( 10.0, Dev.N( g, "Recall X" ) );
		Assert.Equal( "Position = 10.000, 20.000, 30.000", g.OverlayText ); // the CLIENT ENT:Think
		Dev.Set( next, 1.0 ); // 2 is the last: loops to 1
		Dev.Tick( w, 30 );
		Assert.Equal( 1.0, Dev.N( g, "Current Memory" ) );
		Assert.Equal( 3.0, Dev.N( g, "Recall Z" ) );
		Dev.Set( rem, 1.0 ); // removes slot 1, the index now points at the former slot 2
		Dev.Tick( w, 30 );
		Assert.Equal( 1.0, Dev.N( g, "Current Memory" ) );
		Assert.Equal( 20.0, Dev.N( g, "Recall Y" ) );
		Dev.Set( rem, 0.0 ); Dev.Set( rem, 1.0 ); // last one: index back to 0
		Dev.Tick( w, 30 );
		Assert.Equal( 0.0, Dev.N( g, "Current Memory" ) );
		Assert.Equal( 0.0, Dev.N( g, "Recall Y" ) );
	}

	[Fact]
	public void SpeedometerSpeedUnits()
	{
		var (w, f) = Mk();
		var sp = Ent( w, "gmod_wire_speedometer", S() );
		Assert.Equal( "gmod_wire_speedometer", sp.ClassName );
		Assert.Equal( "models/jaanus/wiretool/wiretool_speed.mdl", sp.Scripted!.GetModel() );
		Assert.Equal( new[] { "Out", "MPH", "KPH" }, sp.Outputs!.Keys.ToArray() );
		E( f, sp ).Velocity = new Vec3( 300, 400, 0 );
		Dev.Tick( w, 3 );
		Assert.Equal( 500.0, Dev.N( sp, "Out" ), 3 );
		Assert.Equal( 500.0 * 3600 / 63360 * 0.75, Dev.N( sp, "MPH" ), 3 );
		Assert.Equal( 500.0 * 3600 * 0.0000254 * 0.75, Dev.N( sp, "KPH" ), 3 );
		Assert.Equal( "Speed = 500", sp.OverlayText ); // PrepareOverlayData
	}

	[Fact]
	public void SpeedometerLocalVelocityAndAngularOutputs()
	{
		var (w, f) = Mk();
		var sp = new WireEntDevice( w, "gmod_wire_speedometer" ); // EntityRegistry.Create without its ApplySettings yet
		var e = E( f, sp );
		e.Phys = new FakePhysics { AngleVelocity = new Vec3( 1, 2, 3 ) }; // the engine body exists before ENT:Initialize's PhysicsInit
		sp.ApplySettings( S( ("z_only", true), ("AngVel", true) ) );
		Assert.Equal( new[] { "X", "Y", "Z", "AngVel_P", "AngVel_Y", "AngVel_R" }, sp.Outputs!.Keys.ToArray() );
		e.Velocity = new Vec3( 5, 7, 9 );
		Dev.Tick( w, 3 );
		// fake local space is the world space shifted by the position and yawed by 0: local = (5, 7, 9)
		Assert.Equal( -7.0, Dev.N( sp, "X" ), 3 );
		Assert.Equal( 5.0, Dev.N( sp, "Y" ), 3 );
		Assert.Equal( 9.0, Dev.N( sp, "Z" ), 3 );
		Assert.Equal( 2.0, Dev.N( sp, "AngVel_P" ) ); // the Lua shuffles them: P=y, Y=r, R=p
		Assert.Equal( 3.0, Dev.N( sp, "AngVel_Y" ) );
		Assert.Equal( 1.0, Dev.N( sp, "AngVel_R" ) );
		Assert.Equal( "Velocity = -7.000,5.000,9.000", sp.OverlayText );
		// the duplicator keeps the fields RegisterEntityClass names, and a paste hands them back to Setup
		Assert.Equal( true, sp.Settings["z_only"] );
		Assert.Equal( true, sp.Settings["AngVel"] );
		var copy = Ent( w, "gmod_wire_speedometer", sp.Settings );
		Assert.Equal( sp.Outputs!.Keys.ToArray(), copy.Outputs!.Keys.ToArray() );
	}

	[Fact]
	public void GyroscopeWrapsAnglesUnlessOut180()
	{
		var (w, f) = Mk();
		var g = Ent( w, "gmod_wire_gyroscope", S() );
		Assert.Equal( "gmod_wire_gyroscope", g.ClassName );
		var gy = (GmodWireGyroscope)g.Scripted!;
		var e = E( f, g );
		e.Yaw = -90;
		Dev.Tick( w, 3 );
		Assert.Equal( 270.0, Dev.N( g, "Yaw" ) );
		Assert.Equal( new Ang( 0, 270, 0 ), (Ang)Dev.Out( g, "Angle" ) );
		Assert.Equal( "Angles = 0.000, 270.000, 0.000", g.OverlayText );
		g.ApplySettings( S( ("out180", true) ) ); // the tool's update: ent:Setup(self:GetConVars())
		Assert.True( gy.GetOut180() );
		Dev.Tick( w, 3 );
		Assert.Equal( -90.0, Dev.N( g, "Yaw" ) ); // yaw is only wrapped without Out180
		// Out180 is a network var: the copy carries it as DT
		Assert.Equal( true, g.Settings[WireEntHost.DtPrefix + "Out180"] );
		var copy = Ent( w, "gmod_wire_gyroscope", new Dictionary<string, object> { [WireEntHost.DtPrefix + "Out180"] = true } );
		Assert.True( ((GmodWireGyroscope)copy.Scripted!).GetOut180() );
	}

	static (WireWorld W, FakeWorld F, WireSpawner S, FakeEntity E) Spawner( double delay = 0, double undo = 0 )
	{
		var (w, f) = Mk();
		var s = new WireSpawner( w );
		var e = E( f, s );
		e.Phys = new FakePhysics { Mass = 77, Velocity = new Vec3( 1, 2, 3 ), AngleVelocity = new Vec3( 4, 5, 6 ) };
		e.Pos = new Vec3( 9, 8, 7 );
		e.Model = "models/hunter/blocks/cube1x1x1.mdl";
		s.Setup( delay, undo, 0, "", 10, 20, 30, 255, 2 );
		Dev.Tick( w, 30 ); // past the construction time delay
		return (w, f, s, e);
	}

	[Fact]
	public void SpawnerSpawnsOnRisingEdgeWithOwnerPropertiesAndCountsProps()
	{
		var (w, f, s, e) = Spawner();
		Assert.Equal( "gmod_wire_spawner", s.ClassName );
		Assert.Equal( "Spawn Delay: 0\nUndo Delay: 0\nActive Props: 0", s.OverlayText );
		Assert.Equal( 3, e.RenderMode );
		Assert.Equal( new WireColor( 10, 20, 30, 100 ), e.Color );
		var spawn = Dev.Drive( s, "Spawn" );
		Dev.Set( spawn, 1.0 );
		var p = Assert.Single( f.Spawned );
		Assert.Equal( new Vec3( 9, 8, 7 ), p.Pos );
		Assert.Equal( "models/hunter/blocks/cube1x1x1.mdl", p.Model );
		Assert.Equal( new WireColor( 10, 20, 30, 255 ), p.Color );
		Assert.Equal( 2.0, p.Skin );
		Assert.Equal( 77.0, p.Phys!.Mass );
		Assert.Equal( new Vec3( 1, 2, 3 ), p.Phys.Velocity );
		Assert.Equal( new Vec3( 4, 5, 6 ), p.Phys.AddedAngleVelocity.Single() ); // own spin minus the prop's zero spin
		Assert.Equal( 1.0, Dev.N( s, "Out" ) );
		Assert.Equal( p.EntIndex, ((WireEntityRef)Dev.Out( s, "LastSpawned" )).Target!.EntIndex );
		Assert.Equal( "Spawn Delay: 0\nUndo Delay: 0\nActive Props: 1", s.OverlayText );
		Assert.Single( f.Made, c => c.Kind == "NoCollide" );
		// held high: no second spawn; 0 then 1 within the 0.2 s cvar delay: blocked too
		Dev.Set( spawn, 5.0 );
		Dev.Set( spawn, 0.0 );
		Dev.Set( spawn, 1.0 );
		Assert.Single( f.Spawned );
	}

	[Fact]
	public void SpawnerDelayUndoAndRemovalBookkeeping()
	{
		var (w, f, s, e) = Spawner( delay: 1, undo: 2 );
		var spawn = Dev.Drive( s, "Spawn" );
		Dev.Set( spawn, 1.0 );
		Assert.Empty( f.Spawned ); // 1 s timer
		Dev.Tick( w, 50 );
		Assert.Empty( f.Spawned );
		Dev.Tick( w, 30 );
		var p = Assert.Single( f.Spawned );
		Assert.True( p.IsValid );
		Dev.Tick( w, 100 ); // undo_delay 2 s
		Assert.True( p.IsValid );
		Dev.Tick( w, 60 );
		Assert.False( p.IsValid );
		w.Hooks.EntityRemoved( p );
		Assert.Equal( 0.0, Dev.N( s, "Out" ) );
		Assert.Empty( s.Props );
		Assert.Single( f.Made, c => !c.IsValid ); // the nocollide went with the prop
	}

	[Fact]
	public void SpawnerUndoRemovesOldestAndNotifies()
	{
		var (w, f, s, e) = Spawner();
		var ply = Dev.Player();
		Dev.Own( s, ply );
		var spawn = Dev.Drive( s, "Spawn" );
		var undo = Dev.Drive( s, "Undo" );
		Dev.Set( spawn, 1.0 );
		Dev.Tick( w, 30 );
		f.Spawned[0].Pos = new Vec3( 900, 0, 0 ); // clear of the spawner
		Dev.Set( spawn, 0.0 );
		Dev.Set( spawn, 1.0 );
		Assert.Equal( 2, f.Spawned.Count );
		Dev.Set( undo, 1.0 );
		Assert.False( f.Spawned[0].IsValid ); // table.remove(list, #list): the first spawned
		Assert.True( f.Spawned[1].IsValid );
		Assert.Equal( ("Undone Prop", 2, 2.0), ply.Notifies.Single() );
		w.Hooks.EntityRemoved( f.Spawned[0] );
		Assert.Equal( 1.0, Dev.N( s, "Out" ) );
		// UndoEnt only accepts the spawner's own props
		var stranger = new FakeEntity( 900, "prop_physics" );
		Dev.Set( Dev.Drive( s, "UndoEnt" ), WireEntityRef.Of( stranger ) );
		Assert.True( stranger.IsValid );
		Dev.Set( Dev.Drive( s, "UndoEnt" ), WireEntityRef.Of( f.Spawned[1] ) );
		Assert.False( f.Spawned[1].IsValid );
	}

	[Fact]
	public void SpawnerBlocksWhileLastPropStillTouches()
	{
		var (w, f, s, e) = Spawner();
		e.Phys!.Aabb = (new Vec3( -5, -5, -5 ), new Vec3( 5, 5, 5 ) );
		var spawn = Dev.Drive( s, "Spawn" );
		Dev.Set( spawn, 1.0 );
		Dev.Tick( w, 30 );
		Dev.Set( spawn, 0.0 );
		Dev.Set( spawn, 1.0 ); // the prop sits at the same spot, inside 2 * radius
		Assert.Single( f.Spawned );
		Assert.Single( f.Triggers );
		f.Triggers[0].EndTouch!( f.Spawned[0] ); // it leaves: spawn flag cleared, but the distance check is skipped
		f.Spawned[0].Pos = new Vec3( 500, 0, 0 );
		Dev.Tick( w, 30 );
		Dev.Set( spawn, 0.0 );
		Dev.Set( spawn, 1.0 );
		Assert.Equal( 2, f.Spawned.Count );
	}
}
