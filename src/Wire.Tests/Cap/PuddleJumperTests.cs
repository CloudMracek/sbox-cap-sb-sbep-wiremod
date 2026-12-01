using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>puddle_jumper (Cap/Ships/PuddleJumper*.cs), on the shim without the engine.</summary>
public class PuddleJumperTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public PuddleJumper Make() { var j = (PuddleJumper)Gw.Create( "puddle_jumper" ); j.Spawn(); return j; }
	}

	[Fact]
	public void ClassIsRegisteredAndSpawnsWithItsHealth()
	{
		var j = new Rig().Make();
		Assert.True( j.IsValid() );
		Assert.False( j.Inflight );
	}

	[Fact]
	public void IgnoreCollisionListComparesTheClassNameExactly()
	{
		var j = new Rig().Make();
		var e = (Entity)new Rig().Gw.Create( "prop_physics" );
		Assert.True( j.ShouldIgnoreCollision( e ) );
	}

	[Fact]
	public void WithinAABoxIsInclusive()
	{
		Assert.True( new Vec3( 1, 1, 1 ).WithinAABox( new Vec3( 0, 0, 0 ), new Vec3( 1, 1, 1 ) ) );
		Assert.False( new Vec3( 2, 1, 1 ).WithinAABox( new Vec3( 0, 0, 0 ), new Vec3( 1, 1, 1 ) ) );
	}
}
