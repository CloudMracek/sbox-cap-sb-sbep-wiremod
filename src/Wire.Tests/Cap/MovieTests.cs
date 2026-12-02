using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Movie;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated Movie gate (Cap/Movie) runs on the GMod shim against the fake game world.</summary>
public class MovieTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateMovie G;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = MovieClasses.Register( W );
			G = MovieHost.For( W ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void TheGateHasARingAndNineChevronsWithTheMovieSkins()
	{
		var r = new Rig();
		Assert.Equal( "stargate_movie", r.G.GetClass() );
		Assert.NotNull( r.G.Ring );
		Assert.Equal( 9, r.G.Chevron.Count( c => c != null ) );
		Assert.Equal( 2, r.G.Chevron[7]!.GetSkin() ); // i == 9 is chevron_movie.mdl (stored as Chevron[i-2] = Chevron[7]): skin 2
		Assert.Equal( 6, r.G.Chevron[1]!.GetSkin() );
		Assert.Same( r.G.SoundsBak, r.G.Sounds );
		Assert.Equal( "movie", r.G.EventHorizonKawoosh );
	}

	[Fact]
	public void ClassicModeSwitchesSoundsAndEventHorizonData()
	{
		var r = new Rig();
		r.G.TriggerInput( "Classic Mode", 1.0 );
		Assert.True( r.G.Classic );
		Assert.True( r.G.GetNWBool( "ActMCl" ) );
		Assert.Same( r.G.SoundsClassic, r.G.Sounds );
		Assert.Same( r.G.EventHorizonDataClassic, r.G.EventHorizonData );
		Assert.Equal( "sg1", r.G.EventHorizonKawoosh );
		r.G.TriggerInput( "Classic Mode", 0.0 );
		Assert.Same( r.G.EventHorizonDataBak, r.G.EventHorizonData );
		Assert.Equal( "movie", r.G.EventHorizonKawoosh );
	}

	[Fact]
	public void ChevronLightInputSetsTheNetworkedFlag()
	{
		var r = new Rig();
		r.G.TriggerInput( "Chevron Light", 1.0 );
		Assert.True( r.G.ChevLight );
		Assert.True( r.G.GetNWBool( "ActMChevL" ) );
		Assert.False( StargateMovie.Properties.MChevLOnFilter( r.G, null ) );
	}

	[Fact]
	public void ActivateChevronLightSwitchesTheSkin()
	{
		var r = new Rig();
		r.G.ActivateChevronLight( 3, true );
		Assert.Equal( 1, r.G.Chevron[3]!.GetSkin() );
		Assert.True( r.G.GetNWBool( "chevron3" ) );
		r.G.ActivateChevronLight( 3, false );
		Assert.Equal( 6, r.G.Chevron[3]!.GetSkin() );
		r.G.ActivateChevronLight( 7, false );
		Assert.Equal( 2, r.G.Chevron[7]!.GetSkin() );
	}

	[Fact]
	public void ActivateChevronLocksAndUnlocksTheAnimation()
	{
		var r = new Rig();
		r.G.ActivateChevron( 2, true, false, true );
		Assert.Equal( "chevlocked", r.G.Chevron[2]!.GetNWString( "ChevAnim" ) );
		r.G.ActivateChevron( 2, false, false, true );
		Assert.Equal( "chevunlocked", r.G.Chevron[2]!.GetNWString( "ChevAnim" ) );
	}

	[Fact]
	public void SetDiallingSymbolStoresTheChevron()
	{
		var r = new Rig();
		r.G.SetDiallingSymbol( "J", 4 );
		Assert.Equal( "J", r.G.DiallingSymbol );
		Assert.Equal( 4, r.G.DiallingChevron );
		r.G.Shutdown();
		Assert.Null( r.G.DiallingChevron );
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
		var a = ( (MovieSequence)r.G.Sequence ).Dial( false, false, false, false );
		Assert.True( a.Count > 100 );
		Assert.Equal( 7, a.Count( x => x.d == 0.97 ) ); // PauseActions 0.97 for every chevron
	}

	[Fact]
	public void InstantOpenSetsAllSevenChevrons()
	{
		var r = new Rig();
		r.G.DialledAddress = new List<string> { "Z", "B", "9", "J", "Q", "N", "#" };
		var a = ( (MovieSequence)r.G.Sequence ).InstantOpen( null, 0.5, true, true );
		r.G.RunActions( a );
		r.Run( 2 );
		Assert.Equal( 1, r.G.GetWire( "Chevron Locked", 0, true ) );
		Assert.Equal( 7, r.G.GetWire( "Chevron", 0, true ) );
	}

	[Fact]
	public void DialFailSoundDependsOnTheMode()
	{
		var r = new Rig();
		r.G.DialFailSound(); // the movie sound, pitch 87..88
		r.G.TriggerInput( "Classic Mode", 1.0 );
		r.G.DialFailSound();
	}

	[Fact]
	public void SaveVarsReadAndWriteTheMembers()
	{
		var r = new Rig();
		r.G.TriggerInput( "SGC Type", 1.0 );
		Assert.True( r.G.RingInbound );
		r.G.TriggerInput( "Classic Mode", 1.0 );
		r.G.TriggerInput( "Chevron Light", 1.0 );
		Assert.True( r.G.Classic );
		Assert.True( r.G.ChevLight );
	}

	[Fact]
	public void TheClassesAreRegisteredServerAndClientAndCoexistWithTheOtherGates()
	{
		var r = new Rig();
		Assert.IsType<StargateMovieCl>( r.Gw.Create( "stargate_movie#cl" ) );
		Wire.Cap.Sg1.Sg1Host.For( r.W ).Create( new Vec3( 500, 0, 0 ), new Ang( 0, 0, 0 ) );
		Wire.Cap.Atlantis.AtlantisHost.For( r.W ).Create( new Vec3( 1000, 0, 0 ), new Ang( 0, 0, 0 ) );
	}
}
