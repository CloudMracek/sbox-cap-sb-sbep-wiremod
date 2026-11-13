using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class EffectParticleTests
{
	[Theory]
	[InlineData( 0.0, 11 )]
	[InlineData( 7.0, 15 )]
	[InlineData( 100.0, 201 )]
	[InlineData( 9999.0, 501 )]
	public void CountIsTheClampedLoop( double radius, int count )
		=> Assert.Equal( count, WireJumpEffects.Count( radius ) );

	[Fact]
	public void JumpIn()
	{
		Assert.Equal( "jump_in", WireJumpEffects.JumpIn );
		var ps = WireJumpEffects.In( new Vec3( 0, 0, 0 ), new Vec3( 10, 20, 30 ), new Vec3( 1, 1, 1 ), 0, ( lo, hi ) => hi );
		Assert.Equal( 11, ps.Count );
		var p = ps[0];
		Assert.Equal( new Vec3( 1, 1, 1 ), p.Position );
		Assert.Equal( new Vec3( 54, 114, 174 ), p.Velocity );
		Assert.Equal( (0.4, 0.0, 255.0, 0.0, 20.0, 360.0), (p.DieTime, p.StartAlpha, p.EndAlpha, p.StartSize, p.EndSize, p.Roll) );
	}

	[Fact]
	public void JumpOut()
	{
		Assert.Equal( "jump_out", WireJumpEffects.JumpOut );
		var ps = WireJumpEffects.Out( new Vec3( 0, 0, 0 ), new Vec3( 10, 20, 30 ), new Vec3( 1, 1, 1 ), 0, ( lo, hi ) => lo );
		Assert.Equal( 11, ps.Count );
		var p = ps[0];
		Assert.Equal( new Vec3( 0, 0, 0 ), p.Position );
		Assert.Equal( new Vec3( 6, 6, 6 ), p.Velocity );
		Assert.Equal( (0.1, 200.0, 0.0, 20.0, 0.0, 0.0), (p.DieTime, p.StartAlpha, p.EndAlpha, p.StartSize, p.EndSize, p.Roll) );
		Assert.All( ps, q => Assert.Equal( "effects/spark", WireJumpEffects.Material ) );
	}

	[Fact]
	public void ThrusterRingFadesAndGrows()
	{
		Assert.Equal( "thruster_ring", ThrusterRingEffect.Name );
		var r = new ThrusterRingEffect( new Vec3( 0, 0, 10 ), new Vec3( 0, 0, 1 ), 0.5 );
		Assert.Equal( new Vec3( 0, 0, 12 ), r.Pos );
		Assert.True( r.Think( 0.1 ) );
		Assert.Equal( 205.0, r.Alpha );
		Assert.Equal( 16 + 50 * 0.5, r.Size );
		Assert.Equal( new Vec3( 0, 0, 12 + 25.6 ), r.Pos );
		Assert.Equal( new WireColor( 10, 100, 240, 205 ), r.Color( ( lo, hi ) => lo ) );
		Assert.False( new ThrusterRingEffect( default, default, 1 ).Think( 1 ) );
		Assert.Equal( 4, Enumerable.Range( 0, 1000 ).Count( _ => r.Think( 0.1 ) ) );
	}

	[Fact]
	public void WarpcoreBreachBurstsThenFades()
	{
		Assert.Equal( "warpcore_breach", WarpcoreBreachEffect.Name );
		var e = new WarpcoreBreachEffect( new Vec3( 1, 2, 3 ), 700, 10, ( lo, hi ) => lo );
		Assert.Equal( new Vec3( 1, 2, 7 ), e.Position );
		Assert.Equal( new Vec3( 1, 2, -693 ), e.GroundPos );
		Assert.Equal( 10 + 700 / 3500.0, e.MinSplodeTime );
		Assert.Equal( 16, e.MaxSplodeTime );
		Assert.Equal( 2 * 26 * 22, e.Particles.Count );
		Assert.All( e.Particles, p => Assert.Equal( 230.0, p.StartAlpha ) );
		var first = e.Particles[0];
		Assert.Equal( 8.0, first.DieTime );
		Assert.Equal( 5 * 13.0, first.StartSize );
		Assert.Equal( new WireColor( 20, 20, 100 ), first.Color );

		int before = e.Particles.Count;
		Assert.True( e.Think( 0.1, 10.1 ) );
		Assert.Equal( 254 - 1.05, e.GAlpha, 6 );
		Assert.Equal( 100 - 0.12 * 7.5 * 0.1, e.GSize, 6 );
		Assert.Equal( 144.0, e.Size );
		Assert.Equal( 1.3 * 0.1, e.Refract, 6 );
		Assert.Equal( 1, e.Particles.Count - before );
		var ring = e.Particles[^1];
		Assert.Equal( 2.0, ring.DieTime );
		Assert.Equal( Vec3.Zero, ring.Velocity );
		Assert.Equal( 144.0, (ring.Position - e.Position).Length, 6 );

		Assert.False( e.Think( 0.1, 17.7 ) );
	}

	[Fact]
	public void WarpcoreBreachShockRingStopsWhenLarge()
	{
		var e = new WarpcoreBreachEffect( default, 0, 0, ( lo, hi ) => lo );
		for ( int i = 0; i < 7; i++ ) e.Think( 1, 0 );
		int count = e.Particles.Count;
		Assert.True( e.Think( 1, 0 ) );
		Assert.Equal( count, e.Particles.Count );
	}
}
