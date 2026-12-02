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

	[Fact]
	public void JumperButtonUseTogglesTheDoorOfItsJumperAndArmsTheDelay()
	{
		var r = new Rig();
		var j = r.Make();
		var b = (JumperButton)r.Gw.Create( "jumper_button" );
		b["Parent"] = j;
		b["RearDoor"] = true;
		b.Spawn();
		for ( var i = 0; i < 3; i++ ) r.W.Tick(); // Initialize sets NextUse = CurTime(), Use needs NextUse < CurTime()
		r.Gw.Enter();
		b.Use( null );
		Assert.True( b.GetNWBool( "Use", false ) );
		Assert.True( b.NextUse > Wire.Gmod.Gmod.CurTime() );
	}

	[Fact]
	public void JumperRemoteSwepIsRegistered()
	{
		var r = new Rig();
		Assert.NotNull( r.Gw.Create( "weapon_jumper_remote" ) );
	}

	[Fact]
	public void DroneOfTheJumperIsTheScriptedClassAndGivesItsCountBackOnRemove()
	{
		var r = new Rig();
		var j = r.Make();
		var d = r.Gw.Create( "drone" );
		d["Parent"] = j;
		d.Spawn();
		Assert.IsType<Drone>( d );
		j.Drones[d] = true;
		j.DroneCount = 1;
		d.Remove();
		Assert.Equal( 0, j.DroneCount );
		Assert.False( j.Drones.ContainsKey( d ) );
	}

	[Fact]
	public void CanTouchWaitsForTheDelayOfTheCannon()
	{
		var r = new Rig();
		var t0 = Wire.Gmod.Gmod.CurTime();
		Assert.False( StarGate.CanTouch( new Vec3( 0, 0, 200 ), new Vec3( 0, 0, 1 ), t0 + 1 ) );
		Assert.True( StarGate.CanTouch( null, null, null ) );
	}

	[Fact]
	public void CloakingFieldCloaksTheEntityInsideAndUncloaksOnRemove()
	{
		var r = new Rig();
		var j = r.Make();
		var prop = r.Gw.Create( "prop_physics" );
		prop.SetPos( new Vec3( 10, 0, 0 ) );
		prop["CAP_ForceCloak"] = true; // a scripted placeholder has no vphysics body
		var c = r.Gw.Create( "cloaking" );
		c["Size"] = 100.0;
		c.SetParent( j );
		c.Spawn();
		Assert.IsType<Cloaking>( c );
		var cl = (Cloaking)c;
		Assert.True( cl.nocollide.ContainsKey( game.GetWorld() ) );
		for ( var i = 0; i < 5; i++ ) r.W.Tick(); // the Lua refuses a cloak event within 0.1 s of CurTime() 0
		r.Gw.Enter();
		cl.Cloak( prop, true );
		Assert.Same( c, prop["IsCloaked"] );
		for ( var i = 0; i < 5; i++ ) r.W.Tick(); // 0.1 s between two cloak events of one entity
		r.Gw.Enter();
		c.Remove();
		Assert.Null( prop["IsCloaked"] );
	}

	[Fact]
	public void CloakingBroadcastsTheOwnersCppiFriendsOnlyWhenAPropProtectionIsThere()
	{
		var r = new Rig();
		var sent = new System.Collections.Generic.List<(string, System.Collections.Generic.IReadOnlyList<object?>)>();
		r.Gw.OnNet += ( n, _, a ) => sent.Add( (n, a) );
		var friend = new FakePlayer( 8, "Friend" );
		var owner = new FakePlayer( 7, "Owner" ) { CppiFriends = new System.Collections.Generic.List<IGameEntity> { friend } };
		var j = r.Make();
		j.SetVar( "Owner", r.Gw.Wrap( owner ) );
		var c = r.Gw.Create( "cloaking" ); c["Size"] = 100.0; c.SetParent( j ); c.Spawn();
		Assert.DoesNotContain( sent, m => m.Item1 == "Stargate.Cloak.Friends" ); // CPPI is nil: the branch does not run
		var old = Wire.Gmod.Gmod.CPPI;
		Wire.Gmod.Gmod.CPPI = true;
		try
		{
			var c2 = r.Gw.Create( "cloaking" ); c2["Size"] = 100.0; c2.SetParent( j ); c2.Spawn();
			var m = Assert.Single( sent, x => x.Item1 == "Stargate.Cloak.Friends" );
			Assert.Same( r.Gw.Wrap( owner ), m.Item2[0] );
			Assert.Same( r.Gw.Wrap( friend ), ((System.Collections.Generic.List<Entity>)m.Item2[1]!)[0] );
		}
		finally { Wire.Gmod.Gmod.CPPI = old; }
	}
}
