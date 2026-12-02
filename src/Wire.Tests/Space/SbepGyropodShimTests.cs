using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Sbep;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>gyropod_advanced and wireless_gyropod on the shim.</summary>
[Collection( "space" )]
public class SbepGyropodShimTests
{
	[Fact]
	public void AdvancedPodHasTheWirePortsOfTheLua()
	{
		var w = Sp.W();
		var g = Sp.Make<GyropodAdvanced>( w, "gyropod_advanced" );
		Assert.Equal( 33, g.Inputs!.Count );
		Assert.Equal( 9, g.Outputs!.Count );
		var aim = (Dictionary<string, object?>)g.Inputs["AimVec"]!; // self.Inputs: WireLib's name to port table
		Assert.Equal( 33.0, aim["Num"] );
		Assert.Equal( "VECTOR", aim["Type"] );
		var angles = (Dictionary<string, object?>)g.Outputs["Angles"]!;
		Assert.Equal( 9.0, angles["Num"] );
		Assert.Equal( "ANGLE", angles["Type"] );
		Assert.Equal( "AimVec [VECTOR]", g.WireInputNames[32] );
		Assert.Equal( "Angles [ANGLE]", g.WireOutputNames[8] );
		Assert.Equal( 250, g.SpdL );
		Assert.Equal( 5, g.Damper );
	}

	[Fact]
	public void AdvancedPodInputsSetTheFlagsAndClamps()
	{
		var w = Sp.W();
		var g = Sp.Make<GyropodAdvanced>( w, "gyropod_advanced" );
		g.TriggerInput( "Activate", 1.0 );
		g.TriggerInput( "Forward", 5.0 );
		g.TriggerInput( "SpeedAbs", 0.5 );
		g.TriggerInput( "MPH Limit", -2000.0 );
		g.TriggerInput( "Damper", 0.01 );
		g.TriggerInput( "PitchMult", 0.0 );
		g.TriggerInput( "AimX", 7.0 );
		g.TriggerInput( "Level", 1.0 );
		Assert.True( g.SystemOn );
		Assert.Equal( 1, g.Forw );
		Assert.Equal( 0.5, g.SpAbs );
		Assert.Equal( 999, g.SpdL );
		Assert.Equal( 0.1, g.Damper );
		Assert.Equal( 1, g.PMult );
		Assert.Equal( 7, g.TarPos.X );
		Assert.True( g.GyroLvl );
		Assert.Equal( 1, g.GyroLevelerOut );
		g.TriggerInput( "MPH Limit", 0.0 );
		Assert.Equal( 250, g.SpdL );
		g.TriggerInput( "AimVec", new Vec3( 1, 2, 3 ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), g.TarPos );
	}

	[Fact]
	public void AdvancedPodThinkWritesTheOutputsAndTicksAt001()
	{
		var w = Sp.W();
		var g = Sp.Make<GyropodAdvanced>( w, "gyropod_advanced" );
		Assert.True( g.Think() );
		Assert.Equal( 0.0, g.GetWire( "On", null, true ) );
		Assert.Equal( 0.0, g.GetWire( "Frozen", null, true ) );
		Assert.Equal( 0.0, g.GetWire( "Props Linked", null, true ) );
		Assert.NotNull( g.GetWire( "Angles", null, true ) );
	}

	[Fact]
	public void AdvancedPodLinksAPodAndKeepsItInTheDupeModifier()
	{
		var w = Sp.W();
		var g = Sp.Make<GyropodAdvanced>( w, "gyropod_advanced" );
		Assert.False( g.Link( null ) );
		Assert.True( g.Link( g ) );
		Assert.Same( g, g.Pod );
		g.PreEntityCopy();
		Assert.NotNull( g.EntityMods["SBEPGyroAdv"] );
	}

	[Fact]
	public void WirelessPodKeysAccumulateAndToggle()
	{
		var w = Sp.W();
		var g = Sp.Make<WirelessGyropod>( w, "wireless_gyropod" );
		Assert.Equal( 2, g.RMult );
		Assert.Equal( 50, g.TMult );
		Assert.Equal( 1000, g.SpdL );
		g.TriggerInput( "Activate", 1.0 );
		Assert.True( g.SystemOn );
		g.TriggerInput( "Activate", 0.0 );
		Assert.True( g.SystemOn ); // the release keeps it
		g.TriggerInput( "Activate", 1.0 );
		Assert.False( g.SystemOn );
		g.TriggerInput( "Forward", 1.0 );
		g.TriggerInput( "Backward", 1.0 );
		Assert.Equal( 0, g.axialinput.x );
		g.TriggerInput( "Forward", 0.0 );
		Assert.Equal( -1, g.axialinput.x );
		g.TriggerInput( "Backward", 0.0 );
		g.TriggerInput( "RollRight", 1.0 );
		Assert.Equal( 1, g.rotation.z );
		g.TriggerInput( "Level", 1.0 );
		Assert.True( g.LevelOn );
		g.TriggerInput( "Level", 0.0 );
		Assert.False( g.LevelOn );
	}

	[Fact]
	public void WirelessPodSpeedAdjustsAndDamps()
	{
		var w = Sp.W();
		var g = Sp.Make<WirelessGyropod>( w, "wireless_gyropod" );
		Assert.Equal( 50, g.adjustSpeed( 1, 0, 50, 100 ) );
		Assert.Equal( 49.5, g.adjustSpeed( 0, 50, 50, 100 ), 6 );
		Assert.True( g.ZeroCheck( 1.0, true, false ) );
		Assert.False( g.ZeroCheck( 0.0, true, false ) );
		Assert.False( g.Link( null ) );
	}

	[Fact]
	public void WirelessPodKeyHookStaysQuietWithoutAPod()
	{
		var w = Sp.W();
		var g = Sp.Make<WirelessGyropod>( w, "wireless_gyropod" );
		hook.Call( "KeyPress", g, 8192.0 );
		Assert.False( g.SystemOn );
	}
}
