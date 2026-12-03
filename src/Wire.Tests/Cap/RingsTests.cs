using System.Linq;
using Wire.Cap.Rings;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The ring entities (src/Wire.Core/Cap/Rings, 1:1 of the Lua) run through RingsHost on the shim, against FakeWorld.</summary>
public class RingsHostTests
{
	static (WireWorld w, FakeWorld game, CapEntityDevice a, CapEntityDevice b) Pair( string cls = "ring_base_goauld" )
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var a = (CapEntityDevice)EntityRegistry.Create( w, cls )!;
		var b = (CapEntityDevice)EntityRegistry.Create( w, cls )!;
		((FakeEntity)game.EntityOf( a )!).Pos = new Vec3( 0, 0, 0 );
		((FakeEntity)game.EntityOf( b )!).Pos = new Vec3( 2000, 0, 0 );
		((ICapDevice)a).RingAddress = "11"; ((ICapDevice)b).RingAddress = "22";
		RingsHost.For( w ).Flush(); w.Tick();
		return (w, game, a, b);
	}
	static void Run( WireWorld w, double seconds ) { for ( var i = 0; i < (int)(seconds / w.TickInterval); i++ ) w.Tick(); }

	[Fact]
	public void SpawnedBasesAreScriptedEntitiesWithTheirAddresses()
	{
		var (w, _, a, b) = Pair();
		var host = RingsHost.For( w );
		Assert.IsType<RingBaseGoauld>( host.BaseOf( a ) );
		Assert.Equal( "11", host.BaseOf( a )!.GetRingAddress() );
		Assert.Equal( "22", host.BaseOf( b )!.GetRingAddress() );
	}

	[Fact]
	public void DeviceDialTeleportsAPropAndFreesTheRings()
	{
		var (w, game, a, b) = Pair();
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 5, 0, 55 ), Phys = new FakePhysics() };
		game.Entities[900] = prop; game.Found.Add( prop );
		a.TriggerInput( "Dial Address", "22", null );
		Assert.Equal( 0.0, a.Outputs!["Usable"].Value );
		Assert.Equal( 1.0, b.Outputs!["Active"].Value );
		Run( w, 8 );
		Assert.Equal( 2005, prop.Pos.X, 1 );
		Run( w, 8 );
		Assert.Equal( 1.0, a.Outputs["Usable"].Value );
		Assert.Equal( 1.0, b.Outputs["Usable"].Value );
	}

	/// <summary>The client of a ring pair with a player on base a: what the server sends to the clients reaches it as on the host (CapNet).</summary>
	static (WireWorld w, CapEntityDevice a, Wire.Cap.Stargate.GateClient client, System.Collections.Generic.List<string> heard) ClientOfPair()
	{
		var (w, game, a, _) = Pair();
		var fp = new FakePlayer( 1, "p" ) { Pos = new Vec3( 5, 0, 10 ), Phys = new FakePhysics() };
		game.Entities[1] = fp; game.Players.Add( fp ); game.All.Add( fp ); game.Found.Add( fp );
		var client = new Wire.Cap.Stargate.GateClient( game, () => fp );
		return (w, a, client, new());
	}

	[Fact]
	public void ATeleportShinesOnTheClient()
	{
		// ring_base ReadyChecks: util.Effect("transportcore") at both EndPos, Magnitude 1; effects/transportcore.lua: DynamicLight 250 211 169, Brightness 10,
		// Size 150, and the light_ignorez sprite 600 x 600 in 244 247 172
		var (w, a, client, heard) = ClientOfPair();
		System.Action<WireWorld, string, string> fx = ( x, n, t ) => { if ( x != w ) return; heard.Add( n ); client.ReceiveEffect( n, t ); };
		Wire.Cap.Stargate.GateHost.EffectToClients += fx;
		try
		{
			a.TriggerInput( "Dial Address", "22", null );
			for ( var i = 0; i < 200 && !heard.Contains( "transportcore" ); i++ ) w.Tick();
		}
		finally { Wire.Cap.Stargate.GateHost.EffectToClients -= fx; }
		Assert.Equal( 2, heard.Count( n => n == "transportcore" ) );
		Assert.Equal( 2, client.World.ActiveEffects.Count( e => e is TransportCore ) );
		client.Frame( 0.05, 0.05 );
		Assert.Equal( 2, client.DynamicLights.Count );
		var l = client.DynamicLights[0];
		Assert.Equal( (250, 211, 169), ((int)l.r, (int)l.g, (int)l.b) );
		Assert.Equal( 10, l.Brightness );
		Assert.Equal( 150, l.Size );
		var sprite = client.RenderCalls.First( c => c.Name == "DrawSprite" );
		Assert.Equal( 600, sprite.W );
		Assert.Equal( "sprites/light_ignorez", sprite.Material!.Name );
		Assert.Equal( (244, 247, 172, 16), ((int)sprite.Color.R, (int)sprite.Color.G, (int)sprite.Color.B, (int)sprite.Color.A) ); // Alpha 1 + 15
	}

	[Fact]
	public void ThePlayerOnTheBaseSeesTheWhiteFlash()
	{
		// ring_base/cl_init.lua: usermessage "RingTransporterTele" true starts the HUDPaint rectangle over the screen, alpha (CurTime() - start) * 2000
		var (w, a, client, heard) = ClientOfPair();
		System.Action<WireWorld, string, IGamePlayer?, bool, string> um = ( x, n, p, u, t ) => { if ( x != w || !u ) return; heard.Add( n ); client.ReceiveUmsg( n, t ); };
		Wire.Cap.Stargate.GateHost.ToClients += um;
		try
		{
			a.TriggerInput( "Dial Address", "22", null );
			for ( var i = 0; i < 200 && !heard.Contains( "RingTransporterTele" ); i++ ) w.Tick();
		}
		finally { Wire.Cap.Stargate.GateHost.ToClients -= um; }
		Assert.Contains( "RingTransporterTele", heard );
		Assert.Empty( client.HudCalls ); // the client has not drawn a frame since: start = CurTime() of its last frame
		client.Frame( 0.05, 0.05 );
		var rect = Assert.Single( client.HudCalls, c => c.Name == "DrawRect" );
		Assert.Equal( (0, 0, Gmod.Gmod.ScrW(), Gmod.Gmod.ScrH()), (rect.A.X, rect.A.Y, rect.W, rect.H) );
		var start = 0.0; // CurTime() of the client when the message came: it had drawn no frame
		Assert.InRange( rect.Color.A, 1, 254 );
		Assert.Equal( ( client.World.CurTime - start ) * 2000, rect.Color.A, 3 );
		client.Frame( 0.2, 0.05 );
		Assert.Equal( 255, Assert.Single( client.HudCalls, c => c.Name == "DrawRect" ).Color.A );
	}

	// regression: the translation passed GAMEMODE/nil as the first argument of the shim's hook.Call (which has no gamemode parameter), so the
	// hooks got (nil, ent, self) instead of (ent, self)
	[Fact]
	public void TheTeleportHookGetsTheEntityAndTheRingFirst()
	{
		var (w, game, a, b) = Pair();
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 5, 0, 55 ), Phys = new FakePhysics() };
		game.Entities[900] = prop; game.Found.Add( prop );
		var gw = GmodWorld.For( w ).Enter();
		object?[]? got = null;
		hook.Add( "StarGate.Rings.TeleportEnt", "t", x => { got ??= x; return false; } );
		a.TriggerInput( "Dial Address", "22", null );
		Run( w, 8 );
		Assert.NotNull( got );
		Assert.Equal( 2, got!.Length );
		Assert.Same( gw.Wrap( prop ), got[0] );
		Assert.Same( RingsHost.For( w ).BaseOf( a ), got[1] );
		Assert.Equal( 5, prop.Pos.X, 1 ); // false: the entity stays
	}

	[Fact]
	public void TheCanModifyHookGetsThePlayerAndTheRingFirst()
	{
		var (w, game, a, _) = Pair();
		var gw = GmodWorld.For( w ).Enter();
		var fp = new FakePlayer( 1, "p" ) { Phys = new FakePhysics() }; game.Players.Add( fp ); game.All.Add( fp );
		var p = gw.Wrap( fp );
		var ring = RingsHost.For( w ).BaseOf( a )!;
		Assert.True( ring.CAP_CanModify( p ) );
		hook.Add( "StarGate.Player.CanModify.Ring", "t", x => x[0] == p && x[1] == ring ? false : null );
		Assert.False( ring.CAP_CanModify( p ) );
	}

	[Fact]
	public void DoorsAndGatesStayInPlace()
	{
		var (w, game, a, b) = Pair();
		var door = new FakeEntity( 901, "func_door" ) { Pos = new Vec3( 5, 0, 55 ), Phys = new FakePhysics() };
		var gate = new FakeEntity( 902, "stargate_sg1" ) { Pos = new Vec3( 5, 0, 55 ), Phys = new FakePhysics() };
		game.Entities[901] = door; game.Entities[902] = gate; game.Found.Add( door ); game.Found.Add( gate );
		a.TriggerInput( "Dial Address", "22", null );
		Run( w, 8 );
		Assert.Equal( 5, door.Pos.X, 1 );
		Assert.Equal( 5, gate.Pos.X, 1 );
	}

	[Fact]
	public void PanelButtonSetsTheSkinTheLuaFires()
	{
		var (w, _, _, _, panel, ply) = PanelSetup();
		var host = RingsHost.For( w );
		host.PanelUse( panel, ply, "2" );
		Assert.Equal( 2, host.PanelOf( panel )!.GetSkin() );
		Run( w, 1 );
		Assert.Equal( 10, host.PanelOf( panel )!.GetSkin() );
	}

	[Fact]
	public void UnknownAddressDoesNothing()
	{
		var (w, _, a, b) = Pair();
		a.TriggerInput( "Dial Address", "999", null );
		Run( w, 0.2 ); // ENT:Think sets the Usable output
		Assert.Equal( 1.0, a.Outputs!["Usable"].Value );
		Assert.False( RingsHost.For( w ).BaseOf( a )!.Busy );
	}

	[Fact]
	public void DialClosestPicksTheNearestFreeRing()
	{
		var (w, game, a, b) = Pair();
		var c = (CapEntityDevice)EntityRegistry.Create( w, "ring_base_goauld" )!;
		((FakeEntity)game.EntityOf( c )!).Pos = new Vec3( 500, 0, 0 );
		((ICapDevice)c).RingAddress = "33";
		RingsHost.For( w ).Flush(); w.Tick();
		a.TriggerInput( "Dial Closest", 1.0, null );
		Assert.True( RingsHost.For( w ).BaseOf( c )!.Busy );
		Assert.False( RingsHost.For( w ).BaseOf( b )!.Busy );
	}

	[Fact]
	public void AddressesAreUnique()
	{
		var (w, _, a, b) = Pair();
		((ICapDevice)b).RingAddress = "11";
		RingsHost.For( w ).Flush(); w.Tick();
		Assert.Equal( "22", ((ICapDevice)b).RingAddress );
		Assert.Equal( "22", RingsHost.For( w ).BaseOf( b )!.GetRingAddress() );
	}

	[Fact]
	public void WireUnusableBlocksDialAndClosestDials()
	{
		var (w, _, a, b) = Pair();
		a.TriggerInput( "UnUsable", 1.0, null );
		Assert.True( RingsHost.For( w ).BaseOf( a )!.Busy );
		a.TriggerInput( "Dial Closest", 1.0, null );
		Assert.False( RingsHost.For( w ).BaseOf( b )!.Busy );
		a.TriggerInput( "UnUsable", 0.0, null );
		a.TriggerInput( "Dial Closest", 1.0, null );
		Assert.True( RingsHost.For( w ).BaseOf( b )!.Busy );
	}

	[Fact]
	public void RemovedPartnerReturnsTheRings()
	{
		var (w, _, a, b) = Pair();
		a.TriggerInput( "Dial Address", "22", null );
		Run( w, 1 );
		b.Remove();
		Run( w, 20 );
		Assert.False( RingsHost.For( w ).BaseOf( a )!.Busy );
	}

	static (WireWorld w, FakeWorld game, CapEntityDevice a, CapEntityDevice b, CapEntityDevice panel, FakePlayer ply) PanelSetup( string panelClass = "ring_panel_ancient" )
	{
		var (w, game, a, b) = Pair( "ring_base_ancient" );
		var panel = (CapEntityDevice)EntityRegistry.Create( w, panelClass )!;
		((FakeEntity)game.EntityOf( panel )!).Pos = new Vec3( 100, 0, 0 );
		var ply = new FakePlayer( 1, "p" ) { Pos = new Vec3( 90, 0, 0 ) };
		game.Entities[1] = ply; game.Players.Add( ply );
		RingsHost.For( w ).Flush(); w.Tick();
		return (w, game, a, b, panel, ply);
	}

	[Fact]
	public void PlainRingPanelAndRingBaseClassesAttachWithoutCastFailure()
	{
		// ring_panel / ring_base are the Lua Base classes: only the three variants are registered, the host must attach through a registered one
		foreach ( var cls in new[] { "ring_panel", "ring_base" } )
		{
			var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
			var d = (CapEntityDevice)EntityRegistry.Create( w, cls )!;
			var host = RingsHost.For( w );
			host.Flush(); w.Tick();
			Assert.NotNull( cls == "ring_panel" ? host.PanelOf( d ) : (object?)host.BaseOf( d ) );
		}
	}

	[Fact]
	public void PanelButtonsTypeAnAddressAndDialDials()
	{
		var (w, _, a, b, panel, ply) = PanelSetup();
		var host = RingsHost.For( w );
		Assert.Equal( RingPanelUse.Pressed, host.PanelUse( panel, ply, "2" ) );
		var p = host.PanelOf( panel )!;
		Assert.Equal( "2", p.GetNetworkedString( "ADDRESS", "" ) );
		Run( w, 1 );
		host.PanelUse( panel, ply, "2" ); // a digit is only taken once
		Assert.Equal( "2", p.GetNetworkedString( "ADDRESS", "" ) );
		host.PanelUse( panel, ply, "DIAL" );
		Assert.False( host.BaseOf( a )!.Busy ); // no ring has address 2: nothing moves
	}

	[Fact]
	public void PanelWithoutAimOpensTheMenuAndDialsTheTypedAddress()
	{
		var (w, _, a, b, panel, ply) = PanelSetup();
		var host = RingsHost.For( w );
		Assert.Equal( RingPanelUse.Menu, host.PanelUse( panel, ply, null ) );
		Assert.True( host.PanelDial( panel, ply, "22" ) );
		Assert.True( host.BaseOf( b )!.Busy || host.BaseOf( a )!.Busy );
	}

	[Fact]
	public void PanelAimingPicksTheButtonUnderTheCrosshair()
	{
		Assert.Equal( "DIAL", RingPanel.Aiming( "ring_panel_ancient", new Vec3( 1.53, 0.2, 8.0 ) ) );
		Assert.Equal( "8", RingPanel.Aiming( "ring_panel_ancient", new Vec3( 1.53, 2.5, 4.6 ) ) );
		Assert.Null( RingPanel.Aiming( "ring_panel_goauld", new Vec3( 2.55, 0, 0 ) ) );
	}
}
