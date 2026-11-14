using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Horizon;
using Wire.Cap.Universe;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated event_horizon (Cap/EventHorizon) opened by a translated gate.</summary>
public class EventHorizonTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateUniverse A, B;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = UniverseClasses.Register( W );
			var h = UniverseHost.For( W );
			A = h.Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
			B = h.Create( new Vec3( 2000, 0, 0 ), new Ang( 0, 180, 0 ) );
			A.Target = B; A.Outbound = true;
			B.Target = A; B.Outbound = false;
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void OpeningTheGateCreatesTheEventHorizonEntity()
	{
		var r = new Rig();
		r.A.Open();
		var eh = Assert.IsType<EventHorizonEntity>( r.A.EventHorizon );
		Assert.Equal( "event_horizon", eh.GetClass() );
		Assert.Same( r.A, eh.GetParent() );
		Assert.Equal( "event_horizon", ( (Entity)r.A.EventHorizon! ).GetClass() );
	}

	[Fact]
	public void TheHorizonOfTheCallerKnowsItsTarget()
	{
		var r = new Rig();
		r.A.Open();
		r.B.Open();
		var a = (EventHorizonEntity)r.A.EventHorizon!;
		var b = (EventHorizonEntity)r.B.EventHorizon!;
		a.SetTarget( r.B );
		Assert.Same( r.B, a.TargetGate );
		r.Run( 3 ); // ENT:Think looks up self.TargetGate.EventHorizon
		Assert.Same( b, a.Target );
	}

	[Fact]
	public void ATeleportedVectorIsMirroredThroughTheHorizon()
	{
		var r = new Rig();
		r.A.Open();
		r.B.Open();
		var a = (EventHorizonEntity)r.A.EventHorizon!;
		var b = (EventHorizonEntity)r.B.EventHorizon!;
		a.Target = b;
		var (pos, dir) = a.GetTeleportedVector( new Vec3( 0, 30, 10 ), new Vec3( -1, 0, 0 ) );
		// A looks along +X, B along -X: a bullet flying into A (-X) leaves B flying out of it (-X); the y offset flips
		Assert.Equal( b.GetPos().X, pos.X, 3 );
		Assert.Equal( b.GetPos().Y + 30, pos.Y, 3 );
		Assert.Equal( 10, pos.Z - b.GetPos().Z, 3 );
		Assert.Equal( -1, dir.X, 3 );
	}

	[Fact]
	public void AGateWithoutTargetReturnsTheVectorUntouched()
	{
		var r = new Rig();
		r.A.Open();
		var a = (EventHorizonEntity)r.A.EventHorizon!;
		a.Target = null;
		var (pos, dir) = a.GetTeleportedVector( new Vec3( 1, 2, 3 ), new Vec3( 0, 1, 0 ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), pos );
		Assert.Equal( new Vec3( 0, 1, 0 ), dir );
	}

	[Fact]
	public void APropTeleportedThroughTheHorizonLandsAtTheTarget()
	{
		var r = new Rig();
		r.A.Open();
		r.B.Open();
		var a = (EventHorizonEntity)r.A.EventHorizon!;
		var b = (EventHorizonEntity)r.B.EventHorizon!;
		a.Target = b;
		r.Gw.Enter();
		var prop = ents.Create( "prop_physics" )!;
		prop.SetModel( "models/props_junk/wood_crate001a.mdl" );
		prop.SetPos( new Vec3( 0, 10, 0 ) );
		prop.Spawn();
		prop.Activate();
		Assert.True( a.Allowed( prop ) );
		a.TeleportEnt( prop, false );
		Assert.True( prop.GetPos().X > 1900 );
	}
}
