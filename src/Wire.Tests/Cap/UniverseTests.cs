using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Universe;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated Universe gate (Cap/Universe) runs on the GMod shim against the fake game world.</summary>
public class UniverseTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateUniverse G;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = UniverseClasses.Register( W );
			G = UniverseHost.For( W ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void TheGateIsMadeOfTheRingTheChevronsAndFortyFiveSymbols()
	{
		var r = new Rig();
		Assert.Equal( "stargate_universe", r.G.GetClass() );
		Assert.True( r.G.IsUniverseGate );
		Assert.True( r.G.IsNewSlowDial );
		Assert.NotNull( r.G.Gate );
		Assert.NotNull( r.G.Chevron );
		Assert.Equal( 45, r.G.Symbols.Count( s => s != null ) );
		Assert.Equal( 1, r.G.GetColor().A ); // invisible but alpha 1 for the dynamic lights
		Assert.Equal( "U@#", r.G.GetGateGroup() );
	}

	[Fact]
	public void SymbolTablesHoldTheOriginalPositions()
	{
		var r = new Rig();
		Assert.Equal( 38, r.G.SymbolsLockGroup.Count );
		Assert.Equal( 38, r.G.SymbolsLockGalaxy.Count );
		Assert.Equal( new[] { 8, 1 }, r.G.SymbolsLockGroup["Z"] );
		Assert.Equal( new[] { 312, 39 }, r.G.SymbolsLockGroup["0"] );
		Assert.Equal( new[] { 312, 39 }, r.G.SymbolsLockGalaxy["!"] );
	}

	[Fact]
	public void ChangeSkinLightsTheSymbolAndTheChevron()
	{
		var r = new Rig();
		r.G.ChangeSkin( 2, false, "Z" );
		Assert.Equal( r.G.MatsSymb.On, r.G.Symbols[1]!.GetMaterial() );
		r.G.ChangeSkin( 1 );
		Assert.Equal( r.G.Mats.On, r.G.Chevron!.GetMaterial() );
		r.G.ChangeSkin( 0 );
		Assert.Equal( r.G.MatsSymb.Off, r.G.Symbols[1]!.GetMaterial() );
		Assert.Equal( r.G.Mats.Off, r.G.Chevron.GetMaterial() );
	}

	[Fact]
	public void ActivateAllSymbolsWire()
	{
		var r = new Rig();
		r.G.TriggerInput( "Activate All Symbols", 1.0 );
		Assert.All( Enumerable.Range( 1, 45 ), i => Assert.Equal( r.G.MatsSymb.On, r.G.Symbols[i]!.GetMaterial() ) );
		Assert.True( r.G.GetNWBool( "ActSymsAL" ) );
		r.G.TriggerInput( "Activate All Symbols", 0.0 );
		Assert.Equal( r.G.MatsSymb.Off, r.G.Symbols[7]!.GetMaterial() );
	}

	[Fact]
	public void InboundSymbolsInputSetsTheNetworkedMode()
	{
		var r = new Rig();
		r.G.TriggerInput( "Inbound Symbols", 2.0 );
		Assert.Equal( 2, r.G.InboundSymbols );
		Assert.Equal( 2, r.G.GetNWInt( "ActSymsI" ) );
	}

	[Fact]
	public void StopFormulaMatchesTheRingAngleWindow()
	{
		var r = new Rig();
		r.G.SpinSpeed = 1;
		Assert.True( r.G.StopFormula( 100, 105, 6, 4 ) );
		Assert.False( r.G.StopFormula( 50, 105, 6, 4 ) );
		r.G.SpinSpeed = -1;
		Assert.True( r.G.StopFormula( 110, 105, 6, 4 ) );
		Assert.False( r.G.StopFormula( null, 105, 6, 4 ) );
	}

	[Fact]
	public void RotateRingSpinsTheGateRing()
	{
		var r = new Rig();
		r.G.TriggerInput( "Rotate Ring", 1.0 );
		Assert.True( r.G.WireSpin );
		Assert.Equal( -1, r.G.SpinSpeed ); // dir is nil: the Lua toggles WireSpinDir (false -> true), SetSpeed(true, true)
		r.Run( 1.5 );
		Assert.NotEqual( 0, r.G.Speroll );
		Assert.True( r.G.GateMoving );
	}

	[Fact]
	public void OutboundSlowDialSequenceHasTheOriginalShape()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = r.G.Seq.Dial( false, false, false, false );
		// the header, seven chevron blocks (one PauseActions with the 1 s delay each) and Floor / Ramp / DHD
		Assert.True( a.Count > 100 );
		Assert.Equal( 8, a.Count( x => x.d == 1 ) ); // seven PauseActions plus the lock chevron of the DialSlowDelay (1.0 of this gate)
	}

	[Fact]
	public void InstantOpenSetsAllSevenChevrons()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = r.G.Seq.InstantOpen( null, 0.5, true, true );
		Assert.True( a.Count > 20 );
		r.G.RunActions( a );
		r.Run( 2 );
		Assert.Equal( 1, r.G.GetWire( "Chevron Locked", 0, true ) );
		Assert.Equal( 7, r.G.GetWire( "Chevron", 0, true ) );
	}

	[Fact]
	public void CloseRunsTheShutdownSequence()
	{
		var r = new Rig();
		r.G.ChangeSkin( 2, false, "Z" );
		r.G.ActivateSymbols();
		r.G.Close();
		r.Run( 8 );
		Assert.Equal( r.G.MatsSymb.Off, r.G.Symbols[3]!.GetMaterial() );
		Assert.Equal( 0, r.G.GetWire( "Chevron", 0, true ) );
	}

	[Fact]
	public void EncodeChevronWithoutARingSymbolFails()
	{
		var r = new Rig();
		r.G.EncodeChevron(); // RingSymbol == "": OnButtonDialFail + DialFail
		r.Run( 6 );
		Assert.False( r.G.Active );
	}

	[Fact]
	public void TheClassesAreRegisteredServerAndClient()
	{
		var r = new Rig();
		Assert.IsType<StargateUniverseCl>( r.Gw.Create( "stargate_universe#cl" ) );
		Assert.IsType<DhdUniverse>( r.Gw.Create( "dhd_universe" ) );
		Assert.True( StarGate.EventHorizonTypes.ContainsKey( "universe" ) );
	}
}
