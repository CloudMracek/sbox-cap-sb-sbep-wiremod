using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Supergate;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated Supergate (Cap/Supergate) runs on the GMod shim against the fake game world.</summary>
public class SupergateTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateSupergate G;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = SupergateClasses.Register( W );
			G = SupergateHost.For( W ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void SpawnMakesTheGateWithTheSharedConstants()
	{
		var r = new Rig();
		Assert.Equal( "stargate_supergate", r.G.GetClass() );
		Assert.True( r.G.IsSupergate && r.G.IsSuper && !r.G.IsGroupStargate && r.G.StargateNoEHSelect );
		Assert.Equal( "Supergate", r.G.PrintName );
		Assert.Equal( 5.3, r.G.EventHorizonData.OpenTime );
		Assert.Equal( "supergate", r.G.EventHorizonData.Kawoosh );
		Assert.Equal( "stargate/supergate/supergate.wav", r.G.Sounds["Dial"] );
		Assert.Equal( 180.0, r.G.GetAngles().Y );
	}

	[Fact]
	public void The72SegmentsAndEffectSegmentsAreSpawnedOneEveryTenthOfASecond()
	{
		var r = new Rig();
		Assert.Empty( r.G.Segments );
		r.Run( 1.05 );
		Assert.InRange( r.G.Segments.Count, 9, 11 );
		Assert.Equal( r.G.Segments.Count, r.G.EffectSegments.Count );
		r.Run( 12 ); // the timers fire once per tick of the test world
		Assert.Equal( 72, r.G.Segments.Count );
		Assert.Equal( 72, r.G.EffectSegments.Count );
		Assert.All( r.G.Segments, s => Assert.Equal( "models/Iziraider/supergate/segment.mdl", s.GetModel() ) );
	}

	[Fact]
	public void TheWirePortsAreThoseOfTheSupergate()
	{
		var r = new Rig();
		Assert.Equal( "A-Z0-9@#!", r.G.WireCharters );
		Assert.Equal( -1.0, Convert.ToDouble( r.G.GetWire( "Dialing Mode", null, true ) ) );
	}

	[Fact]
	public void FastOutboundDialIsTheLightUpSequence()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "A", "B", "C", "D", "E", "F", "#" };
		var a = ( (SupergateSequence)r.G.Sequence ).Dial( false, true, false, false );
		Assert.Equal( 4, a.Count ); // SetWire, GateSound, SetStatus, LightUp
		Assert.Equal( new[] { 0.0, 0.0, 0.1, 7.0 }, a.Select( x => (double)x.d ).ToArray() );
	}

	[Fact]
	public void SlowOutboundDialIsTheLongLightUpSequence()
	{
		var r = new Rig();
		var a = ( (SupergateSequence)r.G.Sequence ).Dial( false, false, false, false );
		Assert.Equal( new[] { 0.0, 0.0, 0.1, 36.0 }, a.Select( x => (double)x.d ).ToArray() );
	}

	[Fact]
	public void InboundDialsAreTheLightUpsSequences()
	{
		var r = new Rig();
		var s = (SupergateSequence)r.G.Sequence;
		Assert.Equal( new[] { 0.0, 0.0, 29.0, 0.1, 7.0 }, s.Dial( true, false, false, false ).Select( x => (double)x.d ).ToArray() );
		Assert.Equal( new[] { 0.0, 0.0, 0.1, 7.0 }, s.Dial( true, true, false, false ).Select( x => (double)x.d ).ToArray() );
	}

	[Fact]
	public void LightUpsWalksTheActiveSegmentWire()
	{
		var r = new Rig();
		r.Run( 12 );
		r.G.LightUps( 0.07 );
		r.Run( 0.5 );
		var seg = Convert.ToDouble( r.G.GetWire( "Active Segment", null, true ) );
		Assert.InRange( seg, 5, 8 );
		r.Run( 12 );
		Assert.Equal( 72.0, Convert.ToDouble( r.G.GetWire( "Active Segment", null, true ) ) );
	}

	[Fact]
	public void FadeFadesTheEffectSegmentInInSixteenSteps()
	{
		var r = new Rig();
		r.Run( 12 );
		var e = r.G.EffectSegments[0];
		r.G.Fade( e, true );
		r.Run( 2 );
		Assert.Equal( 255.0, (double)e["alpha"]! );
		Assert.Equal( 255.0, e.GetColor().A );
	}

	[Fact]
	public void DisActivateLightsClearsTheSegmentWireAndRemovesTheEffectsWhenInstant()
	{
		var r = new Rig();
		r.Run( 12 );
		r.G.Active = true;
		r.G.SetWire( "Active Segment", 5 );
		var eff = r.G.EffectSegments[3];
		r.G.DisActivateLights( true );
		Assert.Equal( 0.0, Convert.ToDouble( r.G.GetWire( "Active Segment", null, true ) ) );
		Assert.False( eff.IsValid() );
	}

	[Fact]
	public void DisActivateLightsDoesNothingWhenTheGateIsNotActive()
	{
		var r = new Rig();
		r.Run( 12 );
		r.G.SetWire( "Active Segment", 5 );
		r.G.DisActivateLights( true );
		Assert.Equal( 5.0, Convert.ToDouble( r.G.GetWire( "Active Segment", null, true ) ) );
	}

	[Fact]
	public void RemovingTheGateRemovesTheSegments()
	{
		var r = new Rig();
		r.Run( 12 );
		var segs = r.G.Segments.ToList();
		r.G.Remove();
		Assert.All( segs, s => Assert.False( s.IsValid() ) );
	}

	[Fact]
	public void RemovingTheGateWhileSpawningStopsTheSpawnTimer()
	{
		var r = new Rig();
		r.Run( 0.5 );
		r.G.Remove();
		r.Run( 2 );
		Assert.True( r.G.Segments.Count < 72 );
	}

	[Fact]
	public void OpenPlacesTheHorizonAboveAndOnEventHorizonTypeBringsItBack()
	{
		var r = new Rig();
		r.G.Open();
		var eh = (Entity)r.G.EventHorizon!;
		Assert.NotNull( eh );
		// stargate_base Open: SetPos(GetPos()+GetUp()*2375) for a supergate, EHType (ENT:OnEventHorizonType) subtracts it again
		Assert.True( ( eh.GetPos() - r.G.GetPos() ).Length < 1 );
		var before = eh.GetPos();
		r.G.OnEventHorizonType( r.G.EventHorizon!, false, "sg1", null );
		Assert.Equal( 2375.0, Math.Round( ( before - eh.GetPos() ).Length ) );
		before = eh.GetPos();
		r.G.OnEventHorizonType( r.G.EventHorizon!, true, "sg1", null );
		Assert.Equal( before, eh.GetPos() );
	}

	[Fact]
	public void ClassesAreRegisteredServerAndClient()
	{
		var r = new Rig();
		Assert.IsType<StargateSupergateCl>( r.Gw.Create( "stargate_supergate#cl" ) );
		Wire.Cap.Sg1.Sg1Host.For( r.W ).Create( new Vec3( 9000, 0, 0 ), new Ang( 0, 0, 0 ) );
		Wire.Cap.Orlin.OrlinHost.For( r.W ).Create( new Vec3( 9500, 0, 0 ), new Ang( 0, 0, 0 ) );
	}
}
