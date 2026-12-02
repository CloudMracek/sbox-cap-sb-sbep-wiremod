using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Sg1;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated SG1 gate (Cap/Sg1) runs on the GMod shim against the fake game world.</summary>
public class Sg1Tests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateSg1 G;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = Sg1Classes.Register( W );
			G = Sg1Host.For( W ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void TheGateHasARingAndNineChevrons()
	{
		var r = new Rig();
		Assert.Equal( "stargate_sg1", r.G.GetClass() );
		Assert.True( r.G.IsNewSlowDial );
		Assert.NotNull( r.G.Ring );
		Assert.Equal( 9, r.G.Chevron.Count( c => c != null ) );
		Assert.Equal( "M@", r.G.GetGateGroup() );
		Assert.Equal( 40, r.G.SymbolsLockGroup.Count );
		Assert.Equal( 40, r.G.SymbolsLockConceptGalaxy.Count );
		Assert.Equal( 9, r.G.SymbolsLockGroup["0"] );
		Assert.Equal( 9, r.G.SymbolsLockGalaxy["!"] );
		Assert.Equal( 180, r.G.SymbolsLockConceptGroup["?"] );
	}

	[Fact]
	public void StopFormulaMatchesTheRingAngleWindow()
	{
		var r = new Rig();
		r.G.RingDir = -1;
		Assert.True( r.G.StopFormula( 88, 105, 17.4, 16.6 ) );
		Assert.False( r.G.StopFormula( 50, 105, 17.4, 16.6 ) );
		r.G.RingDir = 1;
		Assert.True( r.G.StopFormula( 122, 105, 17.4, 16.6 ) );
		Assert.False( r.G.StopFormula( null, 105, 17.4, 16.6 ) );
	}

	[Fact]
	public void RotateRingSpinsTheGateRing()
	{
		var r = new Rig();
		r.G.TriggerInput( "Rotate Ring", 1.0 );
		Assert.True( r.G.Ring!.WireMoving );
		Assert.True( r.G.DhdRingWireMoving );
		Assert.Equal( 1, r.G.RingDir ); // dir is nil: the Lua toggles RingDir
		r.Run( 2 );
		Assert.NotEqual( 0.0, r.G.GetRingAng() );
		r.G.TriggerInput( "Rotate Ring", 0.0 );
		Assert.False( r.G.Ring.WireMoving );
	}

	[Fact]
	public void EncodeSymbolStopsTheRingOnTheSymbolAndEncodes()
	{
		var r = new Rig();
		r.G.TriggerInput( "Encode Symbol", "J" );
		Assert.True( r.G.WireManualDial );
		r.Run( 30 );
		Assert.Equal( "", r.G.WireEncodeSymbol );
		Assert.False( r.G.Ring!.WireMoving );
		Assert.Equal( "J", r.G.GetWire( "Dialed Symbol", null, true ) );
	}

	[Fact]
	public void OutboundSlowDialSequenceHasTheOriginalShape()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = ( (Sg1Sequence)r.G.Sequence ).Dial( false, false, false, false );
		Assert.True( a.Count > 100 );
		Assert.Equal( 6, a.Count( x => x.d == 0.87 ) ); // PauseActions 0.87 for six, 0.97 for the last
	}

	[Fact]
	public void InstantOpenSetsAllSevenChevrons()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = ( (Sg1Sequence)r.G.Sequence ).InstantOpen( null, 0.5, true, true );
		r.G.RunActions( a );
		r.Run( 2 );
		Assert.Equal( 1, r.G.GetWire( "Chevron Locked", 0, true ) );
		Assert.Equal( 7, r.G.GetWire( "Chevron", 0, true ) );
	}

	[Fact]
	public void ActivateChevronSwitchesTheSkin()
	{
		var r = new Rig();
		r.G.ActivateChevron( 3, true );
		Assert.Equal( 1, r.G.Chevron[3]!.GetSkin() );
		Assert.True( r.G.GetNWBool( "chevron3" ) );
		r.G.ActivateChevron( 3, false );
		Assert.Equal( 0, r.G.Chevron[3]!.GetSkin() );
	}

	[Fact]
	public void SaveVarsReadAndWriteTheMembers()
	{
		var r = new Rig();
		r.G.TriggerInput( "SGC Type", 1.0 );
		Assert.True( r.G.RingInbound );
		r.G.TriggerInput( "9 Chevron Mode", 1.0 );
		Assert.True( r.G.Chev9Special );
	}

	[Fact]
	public void TheClassesAreRegisteredServerAndClient()
	{
		var r = new Rig();
		Assert.IsType<StargateSg1Cl>( r.Gw.Create( "stargate_sg1#cl" ) );
	}
}
