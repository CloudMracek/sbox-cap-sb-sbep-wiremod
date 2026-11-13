using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class ThrusterTests
{
	[Fact]
	public void ThrusterSwitchesAndPushes()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var t = new WireThruster( w );
		Assert.Equal( "gmod_wire_thruster", t.ClassName );
		var e = (FakeEntity)f.EntityOf( t )!;
		var phys = new FakePhysics();
		e.Phys = phys; e.ObbMax = new Vec3( 1, 1, 4 ); e.ObbMin = new Vec3( -1, -1, -4 );
		t.InitOffsets();
		t.ApplySettings( new Dictionary<string, object> { ["force"] = 10.0, ["force_min"] = 0.0, ["force_max"] = 100.0, ["bidir"] = false, ["soundname"] = "" } );
		Assert.Null( t.SoundName );
		var a = Dev.Drive( t, "A" );
		Dev.Set( a, 2.0 );
		Assert.True( t.NetOn );
		Assert.Equal( "Force Mul: 10.00\nModel Mul: 4.00\nInput: 2.00\nForce Applied: 80.00", t.OverlayText );
		var r = t.PhysicsSimulate( phys );
		Assert.NotNull( r );
		Assert.Equal( 3, r!.Value.Mode );
		Assert.Equal( -10 * 2 * 50 * 4.0 / phys.Mass, r.Value.Linear.Z, 6 ); // force at the offset
		Dev.Set( a, -5.0 ); // bidir off: ignored as an "on"
		Assert.False( t.NetOn );
		Assert.Null( t.PhysicsSimulate( phys ) );
	}

	[Fact]
	public void VectorThrusterModesAndOverlay()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var t = new WireVectorThruster( w );
		Assert.Equal( "gmod_wire_vectorthruster", t.ClassName );
		var e = (FakeEntity)f.EntityOf( t )!;
		var phys = new FakePhysics();
		e.Phys = phys;
		t.Setup( 5, 0, 1000, "fire", "same", true, true, false, "", 1, false, false );
		Assert.True( t.Inputs!.ContainsKey( "Vector" ) );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( t, d, "X", 1.0 );
		Dev.Set( t, d, "Mul", 2.0 );
		Assert.True( t.NetOn );
		Assert.Equal( "Force Mul: 5.00\nInput: 2.00\nForce Applied: 10.00\nMode: XYZ World", t.OverlayText );
		var r = t.PhysicsSimulate( phys );
		Assert.NotNull( r );
		Assert.Equal( 1.0, t.Normal.X, 6 ); // SetNormal(-ThrustNormal) of the unit (-1,0,0)
	}
}
