using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Tollan;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated Tollan gate (Cap/Tollan) runs on the GMod shim against the fake game world.</summary>
public class TollanTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateTollan G;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = TollanClasses.Register( W );
			G = TollanHost.For( W ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void SpawnMakesTheGateWithNineChevronsInTheMilkywayGroup()
	{
		var r = new Rig();
		Assert.Equal( "stargate_tollan", r.G.GetClass() );
		Assert.Equal( "M@", r.G.GetGateGroup() );
		Assert.Equal( 9, r.G.Chevron.Count( c => c != null ) );
		Assert.Equal( 1.5, r.G.EventHorizonData.OpeningDelay );
		Assert.Equal( 2.2, r.G.EventHorizonData.OpenTime );
		Assert.Equal( -1.0, Convert.ToDouble( r.G.GetWire( "Dialing Mode", null, true ) ) );
	}

	[Fact]
	public void ChevronsAreMappedLikeTheLua()
	{
		var r = new Rig();
		// i >= 6 -> i-2, i <= 3 -> i, i = 4,5 -> i+4
		Assert.Equal( 3, r.G.Chevron.Skip( 1 ).Take( 3 ).Count( c => c != null ) );
		Assert.NotNull( r.G.Chevron[8] );
		Assert.NotNull( r.G.Chevron[9] );
		Assert.NotNull( r.G.Chevron[4] );
		Assert.NotNull( r.G.Chevron[7] );
	}

	[Fact]
	public void ActivateChevronSwitchesTheSkinAndTheNetworkedFlag()
	{
		var r = new Rig();
		r.G.ActivateChevron( 3, true );
		Assert.Equal( 1, r.G.Chevron[3]!.GetSkin() );
		Assert.True( r.G.GetNWBool( "chevron3" ) );
		r.G.ActivateChevron( 3, false );
		Assert.Equal( 0, r.G.Chevron[3]!.GetSkin() );
		Assert.False( r.G.GetNWBool( "chevron3" ) );
	}

	[Fact]
	public void TheWirePortsAreTheTollanOnes()
	{
		var r = new Rig();
		r.G.ChangeSystemType( false );
		Assert.Equal( "A-Z1-9@#!", r.G.WireCharters );
		r.G.ChangeSystemType( true );
		Assert.Equal( "A-Z0-9@#", r.G.WireCharters );
	}

	[Fact]
	public void FastOutboundDialLightsSevenChevronsAndWiresTheLock()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "A", "B", "C", "D", "E", "F", "#" };
		r.G.RunActions( ( (TollanSequence)r.G.Sequence ).Dial( false, true, false, false ) );
		r.Run( 12 );
		Assert.Equal( 1.0, Convert.ToDouble( r.G.GetWire( "Chevron Locked", null, true ) ) );
		Assert.Equal( 7.0, Convert.ToDouble( r.G.GetWire( "Chevron", null, true ) ) );
		Assert.Equal( "ABCDEF#", r.G.GetWire( "Dialing Address", null, true ) );
	}

	[Fact]
	public void FailedDialWiresTheNegativeChevron()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "A", "B", "C", "D", "E", "F", "#" };
		r.G.RunActions( ( (TollanSequence)r.G.Sequence ).Dial( false, true, true, false ) );
		r.Run( 12 );
		Assert.Equal( -7.0, Convert.ToDouble( r.G.GetWire( "Chevron", null, true ) ) );
	}

	[Fact]
	public void InstantOpenSetsAllSevenChevrons()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "A", "B", "C", "D", "E", "F", "#" };
		r.G.RunActions( ( (TollanSequence)r.G.Sequence ).InstantOpen( null, 0.5, true, true ) );
		r.Run( 2 );
		Assert.Equal( 1.0, Convert.ToDouble( r.G.GetWire( "Chevron Locked", null, true ) ) );
		Assert.Equal( 7.0, Convert.ToDouble( r.G.GetWire( "Chevron", null, true ) ) );
	}

	[Fact]
	public void OnButtonSequencesHaveTheLuaShape()
	{
		var r = new Rig();
		var s = (TollanSequence)r.G.Sequence;
		Assert.Equal( 6, s.OnButtonChevron( true, 3, new List<string> { "A", "B", "C" }, "C" ).Count ); // status, 2 wires, chevron wire, activate, chevrons (6)
		var fail = s.OnButtonDialFail( 4, false, true );
		Assert.Equal( 1 + 9 + 1 + 2 + 1, fail.Count );
	}

	[Fact]
	public void DialSlowTimeFollowsTheChevronCount()
	{
		var r = new Rig();
		var o = Wire.Cap.Sg1.Sg1Host.For( r.W ).Create( new Vec3( 500, 0, 0 ), new Ang( 0, 0, 0 ) );
		var t7 = r.G.DialSlowTime( 7, o );
		Assert.True( r.G.DialSlowTime( 9, o ) - t7 == 4.0 );
	}

	[Fact]
	public void ClassesAreRegisteredServerAndClient()
	{
		var r = new Rig();
		Assert.IsType<StargateTollan>( r.Gw.Create( "stargate_tollan" ) );
		Assert.IsType<StargateTollanCl>( r.Gw.Create( "stargate_tollan#cl" ) );
	}
}
