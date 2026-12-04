using System.Linq;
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

	[Fact]
	public void TheSchemesAreGlobalsOfOneWorld()
	{
		var (a, _) = Rig();
		var sa = StarGate.KeyBoard.Get( "OnlyInA" );
		var (b, _) = Rig();
		Assert.False( StarGateKeyBoard.Schemes.ContainsKey( "OnlyInA" ) );
		var sb = StarGate.KeyBoard.Get( "OnlyInA" );
		Assert.NotSame( sa, sb );
		a.Enter();
		Assert.Same( sa, StarGateKeyBoard.Schemes["OnlyInA"] );
	}

	// regression: the Schemes were one static Dictionary; worlds loading malp / puddle_jumper on two threads corrupted it (the type initializer of
	// EntityRegistry failed and took 661 tests with it) and the client "Think" hook that enumerates them threw (no dynamic lights that frame)
	[Fact]
	public void WorldsOnParallelThreadsKeepTheirOwnSchemes()
	{
		var errors = new System.Collections.Concurrent.ConcurrentBag<System.Exception>();
		var threads = Enumerable.Range( 0, 8 ).Select( t => new System.Threading.Thread( () =>
		{
			try
			{
				for ( var n = 0; n < 5; n++ )
				{
					var (g, _) = Rig();
					for ( var i = 0; i < 200; i++ )
					{
						StarGate.KeyBoard.Get( $"S{t}_{i}" );
						StarGateKeyBoard.Think( null );
					}
					Assert.Equal( 200, StarGateKeyBoard.Schemes.Keys.Count( k => k.StartsWith( $"S{t}_" ) ) );
					Assert.DoesNotContain( StarGateKeyBoard.Schemes.Keys, k => System.Text.RegularExpressions.Regex.IsMatch( k, @"^S\d+_" ) && !k.StartsWith( $"S{t}_" ) );
				}
			}
			catch ( System.Exception e ) { errors.Add( e ); }
		} ) ).ToList();
		threads.ForEach( t => t.Start() );
		threads.ForEach( t => t.Join() );
		Assert.Empty( errors );
	}

	[Fact]
	public void AnEngineKeyEventReachesTheGmodKeyPressHookAndTheServerInitHookIsRegistered()
	{
		var W = new WireWorld(); var Game = new FakeWorld();
		W.Game = Game; W.TickInterval = 0.05;
		GateHost.For( W );
		var G = GmodWorld.For( W );
		G.Enter();
		var fp = new FakePlayer( 1, "p" ) { Phys = new FakePhysics() }; Game.Players.Add( fp ); Game.All.Add( fp );
		var seen = new System.Collections.Generic.List<(string, int)>();
		hook.Add( "KeyPress", "t", a => { seen.Add( ("down", System.Convert.ToInt32( a[1] )) ); return null; } );
		hook.Add( "KeyRelease", "t", a => { seen.Add( ("up", System.Convert.ToInt32( a[1] )) ); return null; } );
		W.Hooks.Key( fp, 8, true );
		W.Hooks.Key( fp, 8, false );
		Assert.Equal( new[] { ("down", 8), ("up", 8) }, seen );
		Assert.True( hook.GetTable()["KeyPress"].ContainsKey( "StarGate.KeyPress.SendGateData" ) );
	}
}
