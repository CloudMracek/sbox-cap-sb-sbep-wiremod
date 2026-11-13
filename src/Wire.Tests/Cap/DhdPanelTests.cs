using Wire.Cap.Stargate;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Cap;

public class DhdPanelTests
{
	[Fact]
	public void EntryRulesFollowTheDhd()
	{
		var p = new DhdPanel();
		Assert.Equal( 36, DhdPanel.Glyphs.Length );
		Assert.True( p.Add( 'a' ) ); Assert.False( p.Add( 'A' ) );
		Assert.False( p.Add( '#' ) );                       // origin needs 6 symbols first
		foreach ( var c in "BCDEF" ) Assert.True( p.Add( c ) );
		Assert.True( p.CanDial ); Assert.Equal( "ABCDEF#", p.DialString() );
		Assert.True( p.Add( '1' ) ); Assert.True( p.Add( '2' ) ); Assert.False( p.Add( '3' ) );
		Assert.True( p.Toggle( '2' ) ); Assert.Equal( "ABCDEF1", p.Address );
		p.Backspace(); Assert.Equal( "ABCDEF", p.Address );
		Assert.True( p.Add( '#' ) ); Assert.False( p.Add( 'G' ) );
	}

	[Fact]
	public void LocalGatesTakeSixSymbols()
	{
		var p = new DhdPanel { Local = true };
		p.Set( "ABCDEFG" );
		Assert.Equal( "ABCDEF", p.Address );
	}

	[Fact]
	public void DialRunsTheChevronSequenceOnTheDhdsGate()
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var a = (CapEntityDevice)EntityRegistry.Create( w, "stargate_sg1" )!;
		var b = (CapEntityDevice)EntityRegistry.Create( w, "stargate_sg1" )!;
		var d = (CapEntityDevice)EntityRegistry.Create( w, "dhd_sg1" )!;
		((FakeEntity)game.EntityOf( a )!).Pos = new Vec3( 0, 0, 0 );
		((FakeEntity)game.EntityOf( b )!).Pos = new Vec3( 5000, 0, 0 ); ((FakeEntity)game.EntityOf( b )!).Yaw = 180;
		((FakeEntity)game.EntityOf( d )!).Pos = new Vec3( 150, 0, 0 );
		a.GateAddr = "ABCDEF"; b.GateAddr = "GHIJKL"; a.GateGrp = b.GateGrp = "g";
		var host = StargateHost.For( w );
		var p = new DhdPanel(); p.Set( "GHIJKL" );
		Assert.True( p.Dial( host, d ) );
		Assert.Equal( "", p.Address );
		for ( int i = 0; i < 40; i++ ) w.Tick();
		Assert.True( a.ActiveFlag );
		for ( int i = 0; i < 2400; i++ ) w.Tick();
		Assert.True( a.OpenFlag ); Assert.True( b.OpenFlag );
		Assert.False( p.Dial( host, d ) );
	}
}
