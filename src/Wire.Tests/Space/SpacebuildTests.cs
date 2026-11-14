using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using SB = Wire.Space.SB;
using Wire.Space.Caf;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>caf/addons/server/spacebuild.lua: the SB addon table.</summary>
public class SpacebuildTests
{
	[Fact]
	public void TheAddonIsRegisteredAndNotActiveOffASpacebuildMap()
	{
		var w = Sp.W();
		var caf = CAF2.Of( w );
		var sb = SB.Of( w );
		Assert.Same( sb, caf.GetAddon( "Spacebuild" ) );
		Assert.Equal( 3.1, sb.GetVersion().Version );
		Assert.False( sb.GetStatus() );
		var (ok, msg) = sb.__Construct();
		Assert.False( ok );
		Assert.Equal( caf.GetLangVar( "Not on a Spacebuild Map!" ), msg );
	}

	[Fact]
	public void TheOverridesCount()
	{
		var sb = SB.Of( Sp.W() );
		// Life Support started with CAF and holds one of each
		var p0 = sb.PlayerOverride; var h0 = sb.Override_PlayerHeatDestroy;
		sb.AddPlayerOverride(); sb.AddPlayerOverride(); sb.RemovePlayerOverride();
		Assert.Equal( p0 + 1, sb.PlayerOverride );
		sb.AddOverride_PlayerHeatDestroy();
		Assert.Equal( h0 + 1, sb.Override_PlayerHeatDestroy );
	}

	[Fact]
	public void SpaceIsTheSameTableEveryTimeAndAnswersLikeSpace()
	{
		var sb = SB.Of( Sp.W() );
		var space = sb.GetSpace();
		Assert.Same( space, sb.GetSpace() );
		Assert.True( (bool)SB.Call( space, "IsSpace" )! );
		Assert.False( (bool)SB.Call( space, "IsPlanet" )! );
		Assert.Equal( 14.0, SB.Call( space, "GetTemperature" ) );
		Assert.Equal( "Space", SB.Call( space, "GetEnvironmentName" ) );
		Assert.Equal( 0.0, SB.Call( space, "Convert", 0.0, 1.0, 5.0 ) );
	}

	[Fact]
	public void FindVolumeWithoutNameAnswersTheErrorAndAnUnknownVolumeIsNil()
	{
		var sb = SB.Of( Sp.W() );
		Assert.Equal( (null, "No Name Entered!"), sb.FindVolume( null, 1 ) );
		Assert.Null( sb.GetVolume( "x" ) );
		Assert.Null( sb.AddCustomVolume( "x", new Vec3( 1, 2, 3 ), 5 ) );
		Assert.False( sb.AddCustomVolume( "x", new Vec3( 1, 2, 3 ), 5 )!.Value.Ok );
		Assert.Equal( 5.0, sb.GetVolume( "x" )!["radius"] );
		sb.RemoveVolume( "x" );
		Assert.Null( sb.GetVolume( "x" ) );
	}

	[Fact]
	public void AddEnvironmentRejectsWhatIsNotAnSbEnvironment()
	{
		var sb = SB.Of( Sp.W() );
		Assert.Equal( 0, sb.AddEnvironment( null ) );
		Assert.Empty( sb.GetEnvironments() );
	}
}
