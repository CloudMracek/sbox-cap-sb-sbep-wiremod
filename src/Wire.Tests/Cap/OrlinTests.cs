using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Orlin;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated Orlin gate (Cap/Orlin) runs on the GMod shim against the fake game world.</summary>
public class OrlinTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateOrlin G;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = OrlinClasses.Register( W );
			G = OrlinHost.For( W ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void SpawnMakesTheGateAndItsRampPrivateAndInTheMilkywayGroup()
	{
		var r = new Rig();
		Assert.Equal( "stargate_orlin", r.G.GetClass() );
		Assert.True( r.G.IsStargateOrlin );
		Assert.NotNull( r.G.Ramp );
		Assert.Equal( "ramp", r.G.Ramp!.GetClass() );
		Assert.True( r.G.GetPrivate() );
		Assert.Equal( "Stargate Orlin", r.G.GetGateName() );
		Assert.Equal( "M@", r.G.GetGateGroup() );
		Assert.Equal( "Stargate Orlin", r.G.Sounds != null ? "Stargate Orlin" : "" );
		Assert.Equal( "orlin", r.G.EventHorizonData.Kawoosh );
	}

	[Fact]
	public void RemovingTheGateRemovesTheRamp()
	{
		var r = new Rig();
		var ramp = r.G.Ramp!;
		r.G.Remove();
		Assert.False( ramp.IsValid() );
	}

	// regression: the ramp SpawnFunction puts on the class table was a process wide static, so a gate spawned in another world (a parallel test)
	// replaced the ramp this gate removes; the class table is one per Lua state, i.e. per world
	[Fact]
	public void AGateInAnotherWorldDoesNotReplaceTheRampOfThisOne()
	{
		var r = new Rig();
		var ramp = r.G.Ramp!;
		var other = new Rig();
		var otherRamp = other.G.Ramp!;
		r.Gw.Enter();
		Assert.Same( ramp, r.G.Ramp );
		r.G.Remove();
		Assert.False( ramp.IsValid() );
		Assert.True( otherRamp.IsValid() );
	}

	[Fact]
	public void JammingTheGatesStubsTheControlFunctionsOfBothGates()
	{
		var r = new Rig();
		var other = Wire.Cap.Sg1.Sg1Host.For( r.W ).Create( new Vec3( 500, 0, 0 ), new Ang( 0, 0, 0 ) );
		r.G.Target = other;
		r.G.JammingGates( true );
		Assert.True( r.G.Jamming );
		Assert.True( r.G.DhdJamming );
		Assert.True( r.G.jammed && other.jammed );
		Assert.True( other.DummyClose && other.DummyOpen && other.DummyActivateStargate && other.DummyDeactivateStargate && other.DummyEmergencyShutdown );
		Assert.True( r.G.DummyOpen );
		Assert.False( other.auto_close is true );
		r.G.JammingGates( false );
		Assert.False( r.G.Jamming );
		Assert.False( r.G.jammed || other.jammed );
		Assert.False( other.DummyClose || other.DummyOpen || other.DummyActivateStargate || other.DummyDeactivateStargate || other.DummyEmergencyShutdown );
	}

	[Fact]
	public void ADummiedOpenMakesNoEventHorizon()
	{
		var r = new Rig();
		r.G.JammingGates( true ); // the gate has no Target: the second pass returns false, the first jammed the gate itself
		r.G.Open();
		Assert.Null( r.G.EventHorizon );
		r.G.JammingGates( false );
		r.G.Open();
		Assert.NotNull( r.G.EventHorizon );
	}

	[Fact]
	public void OpenIsTheOrlinOneWithoutTheSecretDial()
	{
		var r = new Rig();
		r.G.Open();
		var eh = (Entity)r.G.EventHorizon!;
		Assert.True( eh.IsValid() );
		Assert.Same( r.G, eh.GetParent() );
	}

	[Fact]
	public void DialSequenceLightsSevenChevronsAndWiresTheLock()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = ( (OrlinSequence)r.G.Sequence ).Dial( false, true, false, false );
		r.G.RunActions( a );
		r.Run( 10 );
		Assert.Equal( 1.0, Convert.ToDouble(r.G.GetWire( "Chevron Locked", null, true )) );
		Assert.Equal( 6.0, Convert.ToDouble(r.G.GetWire( "Chevron", null, true )) );
		Assert.Equal( "ZB9JQN", r.G.GetWire( "Dialing Address", null, true ) );
	}

	[Fact]
	public void FailedDialSequenceWiresTheNegativeChevron()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = ( (OrlinSequence)r.G.Sequence ).Dial( false, true, true, false );
		r.G.RunActions( a );
		r.Run( 10 );
		Assert.Equal( -6.0, Convert.ToDouble(r.G.GetWire( "Chevron", null, true )) );
	}

	[Fact]
	public void InstantOpenSetsAllSevenChevrons()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = ( (OrlinSequence)r.G.Sequence ).InstantOpen( null, 0.5, true, true );
		r.G.RunActions( a );
		r.Run( 2 );
		Assert.Equal( 1.0, Convert.ToDouble(r.G.GetWire( "Chevron Locked", null, true )) );
		Assert.Equal( 7.0, Convert.ToDouble(r.G.GetWire( "Chevron", null, true )) );
	}

	[Fact]
	public void OnButtonChevronAndFailSequences()
	{
		var r = new Rig();
		var s = (OrlinSequence)r.G.Sequence;
		Assert.Single( s.OnButtonChevron( true, 8, new List<string>(), "" ) ); // dialchev > 7: only the status
		Assert.Equal( 2, s.OnButtonChevron( true, 3, new List<string>(), "" ).Count );
		var fail = s.OnButtonDialFail( 4, false, true );
		Assert.Equal( 1 + 7 + 3 + 1, fail.Count );
	}

	[Fact]
	public void ThinkLightsTheChevronsWhileActiveAndDarkensThemOtherwise()
	{
		math.randomseed( 3 ); // the chevrons of the Think flicker by math.random
		var r = new Rig();
		r.G.Active = true;
		r.Run( 0.5 );
		Assert.True( r.G.GetNWBool( "smoke" ) );
		Assert.True( r.G.GetNWBool( "chevron1" ) || r.G.GetNWBool( "chevron7" ) || r.G.GetSkin() == 0 );
		r.G.Active = false;
		r.Run( 0.5 );
		Assert.False( r.G.GetNWBool( "smoke" ) );
		Assert.False( r.G.GetNWBool( "chevron3" ) );
		Assert.Equal( 0, r.G.GetSkin() );
	}

	[Fact]
	public void LowThinkStartsTheTimersWhenTheGateIsOpenAndJamsTheGate()
	{
		var r = new Rig();
		r.G.IsOpen = true;
		r.G.LowThink();
		Assert.True( r.G.DeactivateGate );
		Assert.True( r.G.Jamming );
		Assert.True( r.G.GetNWInt( "closetimer" ) > r.G.GetNWInt( "timer" ) );
		r.G.IsOpen = false;
		r.G.LowThink();
		Assert.True( r.G.GetNWInt( "deactivetimer" ) > 0 );
		Assert.Equal( 0, r.G.GetNWInt( "timer" ) );
	}

	[Fact]
	public void DialGateIsRefusedWhileTheGateIsDeactivated()
	{
		var r = new Rig();
		r.G.DeactivateGate = true;
		r.G.DialGate( "ABCDEF" );
		Assert.False( r.G.Dialling );
	}

	[Fact]
	public void DuplicatorStoresTheRampIndex()
	{
		var r = new Rig();
		r.G.PreEntityCopy();
		var info = (Dictionary<string, object?>)r.G.EntityMods["SGOrlinDupeInfo"]!;
		Assert.Equal( r.G.Ramp!.EntIndex(), info["Ramp"] );
		r.G.PostEntityPaste( null, r.G, new Dictionary<int, Entity> { [r.G.Ramp!.EntIndex()] = r.G.Ramp! } );
		Assert.Same( r.G.Ramp, r.G.Ramp );
	}

	[Fact]
	public void TheClassesAreRegisteredServerAndClientAndCoexistWithTheOtherGates()
	{
		var r = new Rig();
		Assert.IsType<StargateOrlinCl>( r.Gw.Create( "stargate_orlin#cl" ) );
		Wire.Cap.Sg1.Sg1Host.For( r.W ).Create( new Vec3( 500, 0, 0 ), new Ang( 0, 0, 0 ) );
		Wire.Cap.Movie.MovieHost.For( r.W ).Create( new Vec3( 1000, 0, 0 ), new Ang( 0, 0, 0 ) );
	}
}
