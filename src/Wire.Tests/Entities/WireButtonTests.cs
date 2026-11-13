using System.Collections.Generic;
using Wire.Entities;
using System.Linq;
using Xunit;

namespace Wire.Tests.Entities;

public class WireButtonTests
{
	[Fact]
	public void ClassNames()
	{
		var w = new WireWorld();
		Assert.Equal( "gmod_wire_button", new WireButton( w ).ClassName );
		Assert.Equal( "gmod_wire_dynamic_button", new WireDynamicButton( w ).ClassName );
	}

	[Fact]
	public void MomentaryPressHoldsWhileUseKeyIsDown()
	{
		var w = new WireWorld();
		var b = new WireButton( w );
		b.Setup( false, 0, 5, "", false );
		Assert.Equal( "(0 - 5) = 0", b.OverlayText );
		Assert.Null( b.Inputs!.GetValueOrDefault( "Set" ) );

		var p = Dev.Player();
		p.Keys.Add( 32 ); // IN_USE
		b.Use( p, null );
		Assert.Equal( 5.0, Dev.N( b ) );
		Assert.Equal( "(0 - 5) = 5", b.OverlayText );
		Dev.Tick( w, 20 );
		Assert.Equal( 5.0, Dev.N( b ) );

		p.Keys.Clear();
		Dev.Tick( w, 20 );
		Assert.Equal( 0.0, Dev.N( b ) );
		Assert.Null( b.PrevUser );
	}

	[Fact]
	public void PodPressUsesAttackKey()
	{
		var w = new WireWorld();
		var b = new WireButton( w );
		b.Setup( false, 0, 1, "", false );
		var p = Dev.Player();
		p.Keys.Add( 1 ); // IN_ATTACK
		b.Use( p, new FakeEntity( 9, "gmod_wire_pod" ) );
		Dev.Tick( w, 20 );
		Assert.Equal( 1.0, Dev.N( b ) );
		p.Keys.Clear();
		Dev.Tick( w, 20 );
		Assert.Equal( 0.0, Dev.N( b ) );
	}

	[Fact]
	public void ToggleStaysOnAndSetInputSwitches()
	{
		var w = new WireWorld();
		var b = new WireButton( w );
		b.Setup( true, 0, 3, "", false );
		var p = Dev.Player();
		p.Keys.Add( 32 );
		b.Use( p, null );
		p.Keys.Clear();
		Dev.Tick( w, 20 ); // released: stays on (toggle) but PrevUser is dropped
		Assert.Equal( 3.0, Dev.N( b ) );
		b.Use( p, null ); // second use turns it off
		Assert.Equal( 0.0, Dev.N( b ) );

		var set = Dev.Drive( b, "Set" );
		Dev.Set( set, 1.0 );
		Assert.Equal( 3.0, Dev.N( b ) );
		Dev.Set( set, 0.0 );
		Assert.Equal( 0.0, Dev.N( b ) );
	}

	[Fact]
	public void EntityOutputReportsThePresser()
	{
		var w = new WireWorld();
		var b = new WireButton( w );
		b.Setup( false, 0, 1, "", true );
		Assert.Equal( new[] { "Out", "EntID", "Entity" }, WireLib.Sorted( b.Outputs ).Select( o => o.Name ).ToArray() );
		var p = Dev.Player( 12 );
		p.Keys.Add( 32 );
		b.Use( p, null );
		Assert.Equal( 12.0, Dev.N( b, "EntID" ) );
		Assert.Same( WireEntityRef.Of( p ), Dev.Out( b, "Entity" ) );
		p.Keys.Clear();
		Dev.Tick( w, 20 );
		Assert.Equal( 0.0, Dev.N( b, "EntID" ) );
	}

	[Fact]
	public void SettingsRoundTrip()
	{
		var w = new WireWorld();
		var b = (WireButton)EntityRegistry.Create( w, "gmod_wire_button", new Dictionary<string, object> { ["toggle"] = true, ["value_on"] = 7.0, ["value_off"] = 2.0 } )!;
		Assert.Equal( "(2 - 7) = 2", b.OverlayText );
		Assert.True( (bool)b.Settings["toggle"] );
		Assert.NotNull( b.Inputs!.GetValueOrDefault( "Set" ) );
	}

	[Fact]
	public void DynamicButtonChangesMaterialAndColour()
	{
		var w = new WireWorld();
		var b = new WireDynamicButton( w );
		b.Setup( false, 1, 0, "", false, "on_mat", "off_mat", 0, 255, 0, 255, 0, 0 );
		Assert.Equal( "off_mat", b.Material );
		Assert.Equal( new WireColor( 255, 0, 0, 255 ), b.Color );
		var p = Dev.Player();
		p.Keys.Add( 32 );
		b.Use( p, null );
		Assert.Equal( 1.0, Dev.N( b ) );
		Assert.Equal( "on_mat", b.Material );
		Assert.Equal( new WireColor( 0, 255, 0, 255 ), b.Color );
		Assert.Equal( "(0 - 1) = 1", b.OverlayText );
	}
}
