using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class WeaponTests
{
	static (WireWorld w, FakeWorld g) Mk() { var g = new FakeWorld(); return (new WireWorld { Game = g }, g); }

	[Fact]
	public void TurretFiresAndClamps()
	{
		var (w, g) = Mk();
		var t = new WireTurret( w );
		Assert.Equal( "gmod_wire_turret", t.ClassName );
		t.Setup( 0.5, 500, 9000, "", 99, 9, "Bogus", 40 );
		Assert.Equal( 100, t.Damage );
		Assert.Equal( 5000, t.Force );
		Assert.Equal( 5, t.Spread );
		Assert.Equal( 15, t.TracerNum );
		Assert.Equal( "", t.Tracer );
		var e = (FakeEntity)g.EntityOf( t )!;
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( t, d, "Shoot", 1.0 );
		Assert.Single( e.Bullets );
		Dev.Set( t, d, "Shoot", 1.0 );
		Assert.Single( e.Bullets ); // NextShoot delay
		Dev.Set( t, d, "Delay", 0.0 );
		Assert.Equal( 0.01, t.Delay );
	}

	[Fact]
	public void ExplosiveHealthAndDetonate()
	{
		var (w, g) = Mk();
		var x = new WireExplosive( w );
		Assert.Equal( "gmod_wire_explosive", x.ClassName );
		x.Setup( 1, 2000, 0, false, 9999, false, false, 0, 100, false, false, false, true, false, false, true, false );
		Assert.Equal( 1500, x.Damage );
		Assert.Equal( 512, x.Radius );
		Assert.Equal( "Damage: 1500\n Rad: 512\nHealth: 100/100", x.OverlayText );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( x, d, "Detonate", 1.0 );
		Assert.True( x.Exploding );
		Dev.Tick( w, 10 );
		Assert.True( x.Reloading );
		Assert.Contains( g.Blasts, b => b.Contains( "1500" ) );
	}

	[Fact]
	public void SimpleExplosiveOnce()
	{
		var (w, g) = Mk();
		var x = new WireSimpleExplosive( w );
		Assert.Equal( "gmod_wire_simple_explosive", x.ClassName );
		x.Setup( 1, 3000, false, 100 );
		Assert.Equal( "Explosive\nDamage: 1500\nRadius: 100", x.OverlayText );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( x, d, "Detonate", 1.0 );
		Assert.True( x.Exploded );
		Assert.StartsWith( "Exploded\n", x.OverlayText );
		Assert.Single( g.Blasts );
		Dev.Set( x, d, "Detonate", 0.0 );
		Assert.False( x.Exploded );
	}

	[Fact]
	public void IgniterIgnitesTarget()
	{
		var (w, g) = Mk();
		var i = new WireIgniter( w );
		Assert.Equal( "gmod_wire_igniter", i.ClassName );
		var self = (FakeEntity)g.EntityOf( i )!;
		var victim = new FakeEntity( 900, "prop_physics" );
		g.NextTrace = new TraceResult { Entity = victim, Hit = true, Fraction = 0.5 };
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( i, d, "Length", 100.0 );
		Dev.Set( i, d, "A", 1.0 );
		Assert.Equal( (30.0, 0.0), victim.Ignited );
	}
}
