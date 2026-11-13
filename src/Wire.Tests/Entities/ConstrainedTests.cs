using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

class FakeMotorC : IWireMotorConstraint, IWireElasticConstraint
{
	public bool IsValid { get; set; } = true;
	public void Remove() => IsValid = false;
	public void CallOnRemove( System.Action cb ) { }
	public readonly List<(string, string, double)> Fired = new();
	public void Fire( string i, string p, double d ) => Fired.Add( (i, p, d) );
	public IGameEntity? Ent1 { get; set; }
	public IGameEntity? Ent2 { get; set; }
	public double Torque { get; set; } = 100;
	public double ForceLimit { get; set; } = 0;
	public double Friction { get; set; } = 1;
	public double Speed { get; set; } = 10;
	public bool StretchOnly { get; set; }
	public double Constant { get; set; } = 500;
	public double Damping { get; set; } = 50;
	public double Dist = 80;
	public double Distance() => Dist;
}

public class ConstrainedTests
{
	static (WireWorld W, FakeWorld F) Mk() { var f = new FakeWorld(); return (new WireWorld { Game = f }, f); }

	[Fact]
	public void MotorScalesConstraint()
	{
		var (w, f) = Mk();
		var m = new WireMotor( w );
		Assert.Equal( "gmod_wire_motor", m.ClassName );
		var c = new FakeMotorC();
		m.SetConstraint( c );
		Assert.Equal( "Current Torque: 0\nTorque: 100\nForce Limit: 0\nHinge Friction: 1", m.OverlayText );
		Dev.Set( Dev.Drive( m, "Mul" ), 0.5 );
		Assert.Contains( ("Scale", "0.5", 0.0), c.Fired );
		Assert.Contains( ("Activate", "", 0.0), c.Fired );
		Assert.StartsWith( "Current Torque: 50", m.OverlayText );
	}

	[Fact]
	public void WheelGoAndUse()
	{
		var (w, f) = Mk();
		var wh = new WireWheel( w );
		Assert.Equal( "gmod_wire_wheel", wh.ClassName );
		var c = new FakeMotorC();
		wh.SetMotor( c );
		wh.Setup( 1, -1, 0, 500, 1, null );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( wh, d, "A: Go", 1.0 );
		Assert.Contains( ("Scale", "0.5", 0.0), c.Fired );
		Dev.Set( wh, d, "C: SpeedMod", 100.0 );
		Assert.Contains( ("Scale", "1", 0.0), c.Fired );
		wh.Use( null, null );
		Assert.Equal( -1, wh.Direction );
		Dev.Set( wh, d, "B: Break", 50.0 );
		var p = new FakePhysics { Velocity = new Vec3( 10, 20, 30 ) };
		Assert.Equal( new Vec3( 5, 10, 30 ), wh.PhysicsUpdate( p ) );
	}

	[Fact]
	public void HydraulicTracksLengthAndConstants()
	{
		var (w, f) = Mk();
		var h = new WireHydraulic( w );
		Assert.Equal( "gmod_wire_hydraulic", h.ClassName );
		var c = new FakeMotorC();
		h.SetConstraint( c, null );
		Assert.Equal( 80.0, h.TargetLength );
		Assert.Equal( "Hydraulic length: 80.00\nConstant: 500\nDamping: 50", h.OverlayText );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( h, d, "Length", 0.0 );
		Assert.Equal( 1.0, h.TargetLength );
		Dev.Set( h, d, "Out", 1.0 );
		Dev.Tick( w, 10 );
		Assert.True( h.TargetLength > 1.0 );
		Assert.Contains( c.Fired, x => x.Item1 == "SetSpringLength" );
	}

	[Fact]
	public void HoverballHoldsTarget()
	{
		var (w, f) = Mk();
		var hb = new WireHoverball( w );
		Assert.Equal( "gmod_wire_hoverball", hb.ClassName );
		var e = (FakeEntity)f.EntityOf( hb )!;
		var phys = new FakePhysics();
		e.Phys = phys; e.Pos = new Vec3( 0, 0, 100 );
		hb.Setup( 2, 1, 3, true );
		Assert.Equal( 450.0, phys.Mass );
		Assert.False( phys.GravityEnabled );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( hb, d, "ZTarget", 110.0 );
		phys.Pos = new Vec3( 0, 0, 100 );
		var r = hb.PhysicsSimulate( phys, 0.015 );
		Assert.NotNull( r );
		Assert.Equal( 100 * 0.015 * 300, r!.Value.Linear.Z, 6 );
		Dev.Set( hb, d, "On", 0.0 );
		Assert.Null( hb.PhysicsSimulate( phys, 0.015 ) );
		Assert.Equal( 1.0, phys.Mass );
	}
}
