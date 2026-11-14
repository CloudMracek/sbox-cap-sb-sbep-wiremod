using Wire.Space.Ent;
using Wire.Gmod;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>caf/addons/server/lifesupport.lua and lsents.lua.</summary>
public class LifeSupportTests
{
	[Fact]
	public void LifeSupportIsRegisteredAndNeedsResourceDistribution()
	{
		var w = Sp.W();
		var caf = CAF2.Of( w );
		var ls = LS.Of( w );
		Assert.Same( ls, caf.GetAddon( "Life Support" ) );
		Assert.Equal( 3.08, ls.GetVersion().Version );
		Assert.Equal( new[] { "Resource Distribution" }, ls.GetRequiredAddons() );
		// CAF started it (Resource Distribution is active)
		Assert.True( ls.GetStatus() );
		var (ok, msg) = ls.__Construct();
		Assert.False( ok );
		Assert.Equal( caf.GetLangVar( "This Addon is already Active!" ), msg );
		Assert.True( ls.__Destruct().Ok );
		Assert.False( ls.GetStatus() );
		var (ok2, msg2) = ls.__Destruct();
		Assert.False( ok2 );
		Assert.Equal( caf.GetLangVar( "This addon wasn't on in the first place" ), msg2 );
		Assert.True( ls.__Construct().Ok );
	}

	[Fact]
	public void TheRegulatorListsStartEmpty()
	{
		var ls = LS.Of( Sp.W() );
		Assert.Empty( ls.GetAirRegulators() );
		Assert.Empty( ls.GetTemperatureRegulators() );
	}

	[Fact]
	public void LifeSupportEntitiesAddonCannotBeDisabled()
	{
		var w = Sp.W();
		var a = LsEnts.Of( w );
		Assert.Same( a, CAF2.Of( w ).GetAddon( "Life Support Entities" ) );
		Assert.Equal( (true, "No Implementation yet"), a.__Construct() );
		Assert.True( a.GetStatus() );
		Assert.Equal( (false, "Can't disable"), a.__Destruct() );
		Assert.Equal( 3.05, a.GetVersion().Version );
	}
}
