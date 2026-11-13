using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class WireHudIndicatorTests
{
	static (WireWorld W, FakeWorld F, WireHudIndicator H, FakePlayer Owner) Make()
	{
		var f = new FakeWorld();
		var owner = Dev.Player( 7 );
		f.GateOwner = owner;
		f.Players.Add( owner );
		var w = new WireWorld { Game = f };
		return (w, f, new WireHudIndicator( w ), owner);
	}

	static void Plain( WireHudIndicator h, bool allowHook = false )
		=> h.Setup( 0, 255, 0, 0, 255, 10, 0, 255, 0, 255, "", false, "", false, 0, 0, allowHook, 0 );

	[Fact]
	public void FactorTintsTheEntityAndShowsPercent()
	{
		var (_, f, h, _) = Make();
		Plain( h );
		Assert.Equal( "gmod_wire_hudindicator", h.ClassName );
		Assert.Equal( "(Hud - Locked) Color = 0.0%", h.OverlayText );
		var a = Dev.Drive( h, "A" );
		var ent = (FakeEntity)f.EntityOf( h )!;
		Dev.Set( a, 5.0 );
		Assert.Equal( "(Hud - Locked) Color = 50.0%", h.OverlayText );
		Assert.Equal( new WireColor( 127, 127, 0, 255 ), ent.Color );
		Dev.Set( a, 20.0 ); // beyond B: clamped to 1
		Assert.Equal( new WireColor( 0, 255, 0, 255 ), ent.Color );
		Assert.Equal( "(Hud - Locked) Color = 100.0%", h.OverlayText );
		Dev.Set( a, -5.0 );
		Assert.Equal( new WireColor( 255, 0, 0, 255 ), ent.Color );
	}

	[Fact]
	public void UnlockedPrefix()
	{
		var (_, _, h, _) = Make();
		Plain( h, allowHook: true );
		Assert.Equal( "(Hud) Color = 0.0%", h.OverlayText );
	}

	[Fact]
	public void RegisteringSendsStyleAndFactor()
	{
		var (_, _, h, owner) = Make();
		h.Setup( 0, 255, 0, 0, 255, 1, 0, 255, 0, 255, "", true, "speed", true, 0, 2, true, 0 );
		Assert.Equal( new[] { "HUDIndicatorRegister", "HUDIndicatorRegister", "HUDIndicatorStylePercent", "HUDIndicatorFactor" },
			h.Messages.Select( m => m.Kind ).ToArray() );
		Assert.All( h.Messages, m => Assert.Same( owner, m.Player ) );
		// The first registration still carries the previous (empty) settings.
		Assert.Equal( new object[] { 100, "", 0.0, 0.0 }, h.Messages[0].Args );
		// A style-0 indicator with no value shown turns the value on; here style 2 keeps it at 0.
		Assert.Equal( new object[] { 100, "speed", 0.0, 2.0 }, h.Messages[1].Args );
		Assert.Equal( new object[] { 100, "255|0|0", "0|255|0" }, h.Messages[2].Args.Take( 3 ).ToArray() );
		Assert.Equal( "speed", h.WireName );
		Assert.Contains( owner, h.RegisteredPlayers );
	}

	[Fact]
	public void StyleZeroWithoutValueShowsValue()
	{
		var (_, _, h, _) = Make();
		h.Setup( 0, 255, 0, 0, 255, 1, 0, 255, 0, 255, "", true, "x", false, 0, 0, true, 0 );
		Assert.Equal( 1.0, h.HudShowValue );
	}

	[Fact]
	public void FactorIsOnlySentOnChange()
	{
		var (_, _, h, _) = Make();
		h.Setup( 0, 255, 0, 0, 255, 10, 0, 255, 0, 255, "", true, "x", false, 1, 1, true, 0 );
		var a = Dev.Drive( h, "A" );
		int before = h.Messages.Count( m => m.Kind == "HUDIndicatorFactor" );
		Dev.Set( a, 5.0 );
		Assert.Equal( before + 1, h.Messages.Count( m => m.Kind == "HUDIndicatorFactor" ) );
		Assert.Equal( new object[] { 100, 0.5, 5.0 }, h.Messages.Last().Args );
		Dev.Set( a, 5.0 );
		Dev.Set( a, 5.0 );
		Assert.Equal( before + 1, h.Messages.Count( m => m.Kind == "HUDIndicatorFactor" ) );
	}

	[Fact]
	public void OwnerDoesNotReceiveWithoutShowInHud()
	{
		var (_, _, h, _) = Make();
		Plain( h );
		Dev.Set( Dev.Drive( h, "A" ), 5.0 );
		Assert.DoesNotContain( h.Messages, m => m.Kind == "HUDIndicatorFactor" );
	}

	[Fact]
	public void HideHudIsSentOnChange()
	{
		var (_, _, h, _) = Make();
		h.Setup( 0, 255, 0, 0, 255, 1, 0, 255, 0, 255, "", true, "x", false, 1, 1, true, 0 );
		h.Messages.Clear();
		var hide = Dev.Drive( h, "HideHUD" );
		Dev.Set( hide, 1.0 );
		Assert.Equal( new object[] { 100, true }, h.Messages.Single( m => m.Kind == "HUDIndicatorHideHUD" ).Args );
		Dev.Set( hide, 3.0 );
		Assert.Single( h.Messages, m => m.Kind == "HUDIndicatorHideHUD" );
		Dev.Set( hide, 0.0 );
		Assert.Equal( new object[] { 100, false }, h.Messages.Last( m => m.Kind == "HUDIndicatorHideHUD" ).Args );
	}

	[Fact]
	public void TurningHudOffUnregisters()
	{
		var (_, _, h, owner) = Make();
		h.Setup( 0, 255, 0, 0, 255, 1, 0, 255, 0, 255, "", true, "x", true, 1, 1, true, 0 );
		Assert.Equal( "x", h.WireName );
		h.Messages.Clear();
		h.Setup( 0, 255, 0, 0, 255, 1, 0, 255, 0, 255, "", false, "x", true, 1, 1, true, 0 );
		Assert.Equal( "HUDIndicatorUnRegister", h.Messages[0].Kind );
		Assert.Empty( h.RegisteredPlayers );
	}

	[Fact]
	public void PodDriverIsRegisteredWhileSeated()
	{
		var (w, f, h, owner) = Make();
		var pod = new FakeEntity( 50, "prop_vehicle_prisoner_pod" ) { Vehicle = true };
		var q = Dev.Player( 8 );
		q.Vehicle_ = pod;
		f.Players.Add( q );
		Plain( h );

		Assert.Equal( (false, "Must link to a vehicle"), h.LinkEnt( new FakeEntity( 51, "prop_physics" ) ) );
		Assert.True( h.LinkEnt( pod ).Ok );
		Assert.Same( q, h.PodPly );
		Assert.Contains( q, h.RegisteredPlayers );

		Dev.Set( Dev.Drive( h, "A" ), 5.0 );
		Assert.Contains( h.Messages, m => m.Kind == "HUDIndicatorFactor" && ReferenceEquals( m.Player, q ) );

		q.Vehicle_ = null;
		Dev.Tick( w, 30 );
		Assert.Null( h.PodPly );
		Assert.DoesNotContain( q, h.RegisteredPlayers );
		Assert.Equal( "HUDIndicatorUnRegister", h.Messages.Last().Kind );

		q.Vehicle_ = pod;
		Dev.Tick( w, 30 );
		Assert.Same( q, h.PodPly );
		Assert.Contains( q, h.RegisteredPlayers );

		h.UnlinkEnt();
		Assert.Null( h.Pod );
		Assert.DoesNotContain( q, h.RegisteredPlayers );
	}
}
