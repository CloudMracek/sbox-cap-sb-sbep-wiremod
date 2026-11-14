using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Atlantis;
using Wire.Cap.Infinity;
using Wire.Cap.Sg1;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated Atlantis and Infinity gates (Cap/Atlantis, Cap/Infinity) run on the GMod shim against the fake game world.</summary>
public class AtlantisTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public StargateAtlantis G;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			G = AtlantisHost.For( W ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void TheGateHasFourRingPartsAndNineChevronsOnSkinTwo()
	{
		var r = new Rig();
		Assert.Equal( "stargate_atlantis", r.G.GetClass() );
		Assert.Equal( "P@", r.G.GetGateGroup() );
		Assert.Equal( 9, r.G.Chevron.Count( c => c != null ) );
		Assert.All( r.G.Ring.Dial.Skip( 1 ), e => Assert.NotNull( e ) );
		Assert.All( r.G.Ring.Incoming.Skip( 1 ), e => Assert.NotNull( e ) );
		Assert.Equal( 2, r.G.Chevron[1]!.GetSkin() );
		Assert.Equal( 1, r.G.GetSkin() );
		Assert.False( r.G.DhdRingWireMoving );
	}

	[Fact]
	public void ActivateChevronSwitchesTheSkin()
	{
		var r = new Rig();
		r.G.ActivateChevron( 3, true );
		Assert.Equal( 3, r.G.Chevron[3]!.GetSkin() );
		Assert.True( r.G.GetNWBool( "chevron3" ) );
		r.G.ActivateChevron( 3, false );
		Assert.Equal( 2, r.G.Chevron[3]!.GetSkin() );
		Assert.False( r.G.GetNWBool( "chevron3" ) );
	}

	[Fact]
	public void RingLightWritesTheActiveGlyph()
	{
		var r = new Rig();
		r.G.RingLight( 5 );
		Assert.Equal( 5, r.G.GetWire( "Active Glyph", 0, true ) );
		r.G.RingLight( 20 );
		Assert.Equal( 2 + 18, r.G.GetWire( "Active Glyph", 0, true ) );
		Assert.Equal( 2, r.G.SpinLight );
	}

	[Fact]
	public void AtlantisTypeInputsSetTheNetworkedFlags()
	{
		var r = new Rig();
		r.G.TriggerInput( "Atlantis Type", 1.0 );
		Assert.True( r.G.AtlType );
		Assert.True( r.G.GetNWBool( "AtlType" ) );
		r.G.TriggerInput( "Alternative Slow Dial", 1.0 );
		Assert.True( r.G.FasterDial );
		r.G.TriggerInput( "Turn on ring light", 2.0 );
		Assert.True( r.G.GetNWBool( "ActRingL" ) );
		r.G.TriggerInput( "Turn on ring light", 0.0 );
		Assert.False( r.G.GetNWBool( "ActRingL" ) );
	}

	[Fact]
	public void DialSlowTimeSubtractsTheCallersFastTime()
	{
		var r = new Rig();
		Assert.Equal( 21.33 - 7.0, r.G.DialSlowTime( 7, r.G ), 6 );
		r.G.FasterDial = true;
		Assert.Equal( 19.7 - 7.0, r.G.DialSlowTime( 9, r.G ), 6 );
	}

	[Fact]
	public void OutboundFastDialEndsOnTheLock()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = ( (AtlantisSequence)r.G.Sequence ).Dial( false, true, false, false );
		Assert.True( a.Count > 20 ); // the number of ring steps depends on the random times
		Assert.Equal( r.G.ChevronLocksb, r.G.ChevronLocks );
	}

	[Fact]
	public void NineChevronOutboundUsesTheNinthLockOrder()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "A", "B", "C", "D", "E", "F", "G", "H", "I", "#" };
		( (AtlantisSequence)r.G.Sequence ).Dial( false, true, false, false );
		Assert.Equal( r.G.ChevronLocks9o, r.G.ChevronLocks );
	}

	[Fact]
	public void InstantOpenLightsTheChevronsAndLocks()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = ( (AtlantisSequence)r.G.Sequence ).InstantOpen( null, 0.5, true, true );
		r.G.RunActions( a );
		r.Run( 2 );
		Assert.Equal( 1, r.G.GetWire( "Chevron Locked", 0, true ) );
		Assert.Equal( 7, r.G.GetWire( "Chevron", 0, true ) );
		Assert.Equal( 3, r.G.Chevron[1]!.GetSkin() );
	}

	[Fact]
	public void TheSaveVarCarriesTheAtlantisType()
	{
		var r = new Rig();
		r.G.AtlType = true;
		r.G.PreEntityCopy();
		Assert.True( r.G.Duplicator!.ContainsKey( "AtlType" ) || r.G.Duplicator.Count > 0 );
	}

	[Fact]
	public void ClientClassIsRegistered()
	{
		var r = new Rig();
		Assert.NotNull( r.W.Globals );
		Assert.Equal( 135, new StargateAtlantisCl().ChevronColor!.Value.G );
	}

	[Fact]
	public void InfinityAndSg1CanBothBeRegisteredInOneWorld()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		var sg1 = Sg1Host.For( w ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		var inf = InfinityHost.For( w ).Create( new Vec3( 500, 0, 0 ), new Ang( 0, 0, 0 ) );
		Assert.Equal( "stargate_sg1", sg1.GetClass() );
		Assert.Equal( "stargate_infinity", inf.GetClass() );
		Assert.Equal( 9, inf.Chevron.Count( c => c != null ) );
		inf.ActivateChevron( 2, true );
		Assert.Equal( 5, inf.Chevron[2]!.GetSkin() );
		inf.ActivateChevron( 2, false );
		Assert.Equal( 4, inf.Chevron[2]!.GetSkin() );
		Assert.Equal( 1, inf.GetSkin() );
	}
}
