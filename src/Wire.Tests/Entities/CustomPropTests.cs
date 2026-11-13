using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class CustomPropTests
{
	static List<Vec3> Convex() => new() { new Vec3( 0, 0, 0 ), new Vec3( 10, 0, 0 ), new Vec3( 0, 10, 0 ), new Vec3( 0, 0, 10 ), new Vec3( 10, 10, 10 ) };

	[Fact]
	public void WireFormatRoundTrips()
	{
		var bytes = WireCustomProp.MeshToStream( new IReadOnlyList<Vec3>[] { Convex() } );
		Assert.Equal( 2 + 2 + 5 * 6, bytes.Length );
		var mesh = WireCustomProp.StreamToMesh( bytes );
		Assert.Single( mesh );
		Assert.Equal( 5, mesh[0].Count );
		Assert.True( Math.Abs( mesh[0][1].X - 10 ) < 0.1 );
		Assert.Equal( 0, WireCustomProp.QuantizeFloat16( -5000, -2048, 2048 ) );
		Assert.Equal( 65535, WireCustomProp.QuantizeFloat16( 5000, -2048, 2048 ) );
	}

	[Fact]
	public void MeshChecks()
	{
		var ok = new IReadOnlyList<Vec3>[] { Convex() };
		WireCustomProp.CheckMesh( ok );
		Assert.Equal( "Invalid number of convexes (0)", Assert.Throws<InvalidOperationException>( () => WireCustomProp.CheckMesh( new IReadOnlyList<Vec3>[0] ) ).Message );
		Assert.Equal( "Invalid number of vertices (4)", Assert.Throws<InvalidOperationException>( () => WireCustomProp.CheckMesh( new IReadOnlyList<Vec3>[] { Convex().Take( 4 ).ToList() } ) ).Message );
		var far = Convex(); far[2] = new Vec3( 0, 3000, 0 );
		Assert.Equal( "The custom prop cannot exceed a hull size of 2048", Assert.Throws<InvalidOperationException>( () => WireCustomProp.CheckMesh( new IReadOnlyList<Vec3>[] { far } ) ).Message );
		var close = Convex(); close[1] = new Vec3( 0.1, 0, 0 );
		Assert.StartsWith( "No two vertices", Assert.Throws<InvalidOperationException>( () => WireCustomProp.CheckMesh( new IReadOnlyList<Vec3>[] { close } ) ).Message );
	}

	[Fact]
	public void SpawnLimitAndCounter()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		f.Cvars["wire_customprops_max"] = 1;
		var ply = new FakePlayer( 7, "Bob" );
		var prop = new FakeEntity( 500, "gmod_wire_customprop" );
		f.CustomProp = prop;
		var (ent, err) = WireCustomProp.Create( w, ply, default, default, new IReadOnlyList<Vec3>[] { Convex() } );
		Assert.Same( prop, ent );
		Assert.Null( err );
		Assert.Equal( 1, WireCustomProp.Spawned( w, ply ) );
		Assert.Equal( "Max amount of custom props spawned for this player reached!", WireCustomProp.Create( w, ply, default, default, new IReadOnlyList<Vec3>[] { Convex() } ).Error );
		w.Hooks.EntityRemoved( prop );
		Assert.Equal( 0, WireCustomProp.Spawned( w, ply ) );
		Assert.Equal( "gmod_wire_customprop", new WireCustomProp().ClassName );
	}

	[Fact]
	public void CustomPhysicsModes()
	{
		var p = new WireCustomProp();
		Assert.Null( p.PhysicsSimulate( null, 0.01 ) );
		p.EnableCustomPhysics( 1 );
		p.CustomForceLinear = new Vec3( 1, 2, 3 );
		Assert.Equal( (default, new Vec3( 1, 2, 3 ), 0), p.PhysicsSimulate( null, 0.01 )!.Value );
		p.EnableCustomPhysics( 2 );
		var seen = 0.0;
		Assert.Null( p.PhysicsSimulate( s => seen = s.DeltaTime, 0.02 ) );
		Assert.Equal( 0.02, seen );
		p.EnableCustomPhysics( null );
		Assert.False( p.HasMotionController );
	}
}
