using System.Linq;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>lua/effects/jump_in, jump_out and thruster_ring of Wiremod on the shim.</summary>
public class WireEffectsTests
{
	static GmodWorld NewWorld()
	{
		var w = WeaponClasses.Register( new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 } );
		w.Enter();
		w.EnableClientEffects();
		return w;
	}

	static Entity Prop( GmodWorld w )
	{
		var p = new FakePlayer( 1, "ply" );
		((FakeWorld)w.Wire.Game).Players.Add( p ); ((FakeWorld)w.Wire.Game).All.Add( p );
		var e = w.Wrap( p );
		e.SetPos( new Vec3( 100, 0, 0 ) );
		return e;
	}

	[Fact]
	public void JumpInSparksFlyFromTheOriginIntoTheBoxAndTheEffectDiesAtOnce()
	{
		var w = NewWorld();
		var e = Prop( w );
		util.Effect( "jump_in", new EffectData { Entity = e, Origin = new Vec3( 0, 0, 0 ) } );
		Assert.NotEmpty( w.Particles );
		Assert.All( w.Particles, p => { Assert.Equal( "effects/spark", p.Material ); Assert.Equal( 0, p.StartAlpha ); Assert.Equal( 20, p.EndSize ); } );
		Assert.DoesNotContain( w.ActiveEffects, fx => fx.Think() );
	}

	[Fact]
	public void JumpOutSparksStartInTheBoxAndFlyToTheOrigin()
	{
		var w = NewWorld();
		var e = Prop( w );
		util.Effect( "jump_out", new EffectData { Entity = e, Origin = new Vec3( 0, 0, 0 ) } );
		Assert.NotEmpty( w.Particles );
		Assert.All( w.Particles, p => { Assert.Equal( 20, p.StartSize ); Assert.Equal( 0, p.EndSize ); Assert.Equal( -6 * p.Pos.X, p.Velocity.X, 6 ); } );
	}

	[Fact]
	public void ThrusterRingGrowsAndFadesUntilTheAlphaIsGone()
	{
		var w = NewWorld();
		util.Effect( "thruster_ring", new EffectData { Origin = new Vec3( 0, 0, 0 ), Normal = new Vec3( 0, 0, 1 ), Magnitude = 0.01 } );
		var fx = Assert.Single( w.ActiveEffects );
		Assert.Equal( 2, fx.GetPos().Z, 6 );
		var frames = 0;
		while ( fx.Think() && frames < 1000 ) { fx.Render(); frames++; }
		Assert.InRange( frames, 1, 999 );
	}
}
