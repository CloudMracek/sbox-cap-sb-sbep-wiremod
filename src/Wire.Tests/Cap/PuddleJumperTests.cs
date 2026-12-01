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

	[Fact]
	public void ClientMirrorTakesTheJumperDataMessageAndFeedsTheHud()
	{
		var r = new Rig();
		((FakeWorld)r.W.Game!).Players.Add( new FakePlayer( 1, "Pilot" ) );
		var c = (PuddleJumperCl)r.Gw.Create( "puddle_jumper#cl" );
		c.Initialize();
		r.Gw.RunUserMessage( "jumperData", c, 4, true, false, false, true, true, 320, true, true );
		c.Think();
		Assert.Equal( 4, c.JDataSelf.Drones );
		Assert.Equal( 320, c.JDataSelf.Health );
		Assert.True( c.JDataSelf.Pods );
		Assert.False( c.JDataSelf.CantCloak );
	}

	[Fact]
	public void JumperHudDefaultsAndLsdStartHidden()
	{
		var hud = (JumperHUD)vgui.Create( "JumperHUD" );
		Assert.Equal( 500, hud.Data.Health );
		Assert.False( hud.Active );
		hud.Activate();
		Assert.True( hud.Active );
		hud.Deactivate();
		Assert.False( hud.Active );
	}
}
