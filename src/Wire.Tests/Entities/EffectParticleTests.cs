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
}
