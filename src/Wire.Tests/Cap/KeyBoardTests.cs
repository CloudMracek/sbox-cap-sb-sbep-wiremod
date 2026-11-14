using Wire.Cap.Stargate;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>lua/stargate/shared/keyboard.lua and client/keyboard.lua.</summary>
public class KeyBoardTests
{
	static (GmodWorld G, Entity P) Rig()
	{
		var W = new WireWorld(); var Game = new FakeWorld();
		W.Game = Game; W.TickInterval = 0.05;
		GateHost.For( W );
		var G = GmodWorld.For( W );
		G.Enter();
		var fp = new FakePlayer( 1, "p" ) { Phys = new FakePhysics() }; Game.Players.Add( fp ); Game.All.Add( fp ); var p = G.Wrap( fp );
		return (G, p);
	}

	[Fact]
	public void TheServerKeepsTheKeysTheClientSent()
	{
		var (G, p) = Rig();
		Assert.False( p.KeyDown( "F302", "FWD" ) );
		Assert.True( G.RunConCommand( p, "_StarGate.KeyPressed", "F302", "FWD" ) );
		Assert.True( p.KeyDown( "F302", "FWD" ) );
		Assert.False( p.KeyDown( "F302", "BACK" ) );
		G.RunConCommand( p, "_StarGate.KeyReleased", "F302", "FWD" );
		Assert.False( p.KeyDown( "F302", "FWD" ) );
	}

	[Fact]
	public void AHookThatAnswersFalseBlocksTheKeyAndResetKeysClears()
	{
		var (G, p) = Rig();
		hook.Add( "StarGate.Player.KeyPressed", "t", a => (string)a[2]! == "BOOM" ? false : null );
		G.RunConCommand( p, "_StarGate.KeyPressed", "V", "BOOM" );
		Assert.False( p.KeyDown( "V", "BOOM" ) );
		G.RunConCommand( p, "_StarGate.KeyPressed", "V", "UP" );
		Assert.True( p.KeyDown( "V", "UP" ) );
		StarGateKeyBoard.ResetKeys( p, "V" );
		Assert.False( p.KeyDown( "V", "UP" ) );
	}

	[Fact]
	public void TheSchemeSetsADefaultKeyOnlyOnce()
	{
		var (G, _) = Rig();
		StarGateKeyBoard.Keys["W"] = 33;
		var s = StarGate.KeyBoard.Get( "TestScheme" );
		s.SetDefaultKey( "FWD", "w" );
		Assert.Equal( "FWD", s.__Keys[33] );
		s.SetDefaultKey( "FWD", "W" );
		Assert.Single( s.__Keys );
		var inst = s.CreateInstance( null );
		inst.SetActive( true );
		Assert.True( s.GetActive() );
	}
}
