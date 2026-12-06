using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class BeaconRadioTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	static Dictionary<string, object> S( params (string, object)[] kv ) => kv.ToDictionary( k => k.Item1, k => k.Item2 );

	static FakeEntity E( FakeWorld f, WireNode n ) => (FakeEntity)f.EntityOf( n )!;

	// ---- locator + sensor ----

	static WireEntDevice Make( WireWorld w, string cls, Dictionary<string, object>? s = null ) => (WireEntDevice)EntityRegistry.Create( w, cls, s )!;

	[Fact]
	public void SensorReportsTheLinkedLocator()
	{
		var (w, f) = Mk();
		var loc = Make( w, "gmod_wire_locator" );
		Assert.Equal( "gmod_wire_locator", loc.ClassName );
		E( f, loc ).Pos = new Vec3( 3, 4, 0 );
		E( f, loc ).Velocity = new Vec3( 0, 0, 10 );
		var sd = Make( w, "gmod_wire_sensor", S( ("xyz_mode", true), ("outdist", true), ("outbrng", true), ("gpscord", true), ("direction_vector", true), ("direction_normalized", true), ("target_velocity", true), ("velocity_normalized", true) ) );
		var s = Assert.IsType<GmodWireSensor>( sd.Scripted );
		Assert.Equal( "gmod_wire_sensor", sd.ClassName );
		Assert.Contains( "model models/props_lab/huladoll.mdl", E( f, sd ).Log );
		Assert.Equal( new[] { "Distance", "X", "Y", "Z", "Bearing", "Elevation", "World_X", "World_Y", "World_Z", "Direction_X", "Direction_Y", "Direction_Z", "Velocity_X", "Velocity_Y", "Velocity_Z" }, s.Outputs!.Keys.ToArray() );
		Dev.Tick( w, 3 );
		Assert.Equal( 0.0, Dev.N( sd, "Distance" ) ); // unlinked: idle
		Assert.Equal( (true, (string?)null), s.LinkEnt( loc.Scripted ) );
		Dev.Tick( w, 20 ); // an idle think waits the default 0.2 s
		Assert.Equal( 5.0, Dev.N( sd, "Distance" ), 4 );
		Assert.Equal( -4.0, Dev.N( sd, "X" ), 4 ); // (-local.y, local.x, local.z)
		Assert.Equal( 3.0, Dev.N( sd, "Y" ), 4 );
		Assert.Equal( -53.1301, Dev.N( sd, "Bearing" ), 3 ); // -yaw of (3,4,0)
		Assert.Equal( 0.0, Dev.N( sd, "Elevation" ), 4 );
		Assert.Equal( 3.0, Dev.N( sd, "World_X" ), 4 );
		Assert.Equal( 0.6, Dev.N( sd, "Direction_X" ), 4 );
		Assert.Equal( 0.8, Dev.N( sd, "Direction_Y" ), 4 );
		Assert.Equal( 1.0, Dev.N( sd, "Velocity_Z" ), 4 );
		Assert.Equal( "Distance = 5.000\nOffset = -4.000, 3.000, 0.000\nBearing = -53.130, 0.000\nWorldPos = 3.000, 4.000, 0.000\nDirectionVector = 0.600, 0.800, 0.000\nTargetVelocity = 0.000, 0.000, 1.000", sd.OverlayText );
	}

	[Fact]
	public void SensorDefaultsToDistanceAndRejectsNonBeacons()
	{
		var (w, f) = Mk();
		var sd = Make( w, "gmod_wire_sensor", S() );
		var s = Assert.IsType<GmodWireSensor>( sd.Scripted );
		Assert.Equal( new[] { "Distance" }, s.Outputs!.Keys.ToArray() );
		Assert.Equal( "Distance = 0.000", sd.OverlayText );
		var loc = Make( w, "gmod_wire_locator" );
		Assert.True( s.LinkEnt( loc.Scripted ).Item1 );
		var (ok, err) = s.LinkEnt( null );
		Assert.False( ok );
		Assert.Equal( "Must link to ent that outputs BeaconPos", err );
		Assert.False( s.Active );
		Assert.Null( s.ToSense );
	}

	[Fact]
	public void SensorLinksATypedBeaconThroughTheProxy()
	{
		var (w, f) = Mk();
		var sd = Make( w, "gmod_wire_sensor", S() );
		var s = Assert.IsType<GmodWireSensor>( sd.Scripted );
		var pod = new WirePod( w );
		var proxy = new TypedDeviceEntity( pod );
		Assert.True( proxy.Has( "GetBeaconPos" ) );
		Assert.True( s.LinkEnt( proxy ).Item1 );
		Assert.Same( proxy, s.ToSense );
	}

	[Fact]
	public void WaypointsChainAndHandTheSensorOn()
	{
		var (w, f) = Mk();
		var ad = Make( w, "gmod_wire_waypoint", S( ("range", 10.0) ) );
		var bd = Make( w, "gmod_wire_waypoint", S( ("range", 10.0) ) );
		var cd = Make( w, "gmod_wire_waypoint", S() );
		var a = Assert.IsType<GmodWireWaypoint>( ad.Scripted ); var b = Assert.IsType<GmodWireWaypoint>( bd.Scripted ); var c = Assert.IsType<GmodWireWaypoint>( cd.Scripted );
		Assert.Equal( "gmod_wire_waypoint", ad.ClassName );
		E( f, ad ).Pos = new Vec3( 0, 0, 0 );
		E( f, bd ).Pos = new Vec3( 100, 0, 0 );
		a.SetNextWaypoint( b );
		Assert.Equal( 2, a.waypoints.Count );
		Assert.Equal( new IWireEntity?[] { E( f, ad ), E( f, bd ) }, ((List<object?>)Dev.Out( bd, "Waypoints" )).Cast<WireEntityRef>().Select( r => r.Target ).ToArray() );
		b.SetNextWaypoint( c );
		Assert.Equal( 3, ((List<object?>)Dev.Out( ad, "Waypoints" )).Count );
		Assert.Equal( 3, ((List<object?>)Dev.Out( cd, "Waypoints" )).Count );

		var sd = Make( w, "gmod_wire_sensor", S() );
		var s = Assert.IsType<GmodWireSensor>( sd.Scripted );
		E( f, sd ).Pos = new Vec3( 50, 0, 0 );
		s.LinkEnt( a );
		Dev.Tick( w, 20 );
		Assert.Equal( 50.0, Dev.N( sd, "Distance" ), 4 );
		Assert.Same( a, s.ToSense ); // out of range
		E( f, sd ).Pos = new Vec3( 5, 0, 0 );
		Dev.Tick( w, 5 ); // linked: thinks every 0.04 s
		Assert.Same( b, s.ToSense ); // within 10 of a: next waypoint

		ad.Remove(); // the chain falls apart
		Assert.Equal( 2, ((List<object?>)Dev.Out( bd, "Waypoints" )).Count );
		Assert.False( a.GetNextWaypoint()?.IsValid() ?? false );
		Assert.Same( c, b.GetNextWaypoint() );
		cd.Remove();
		Assert.Single( (List<object?>)Dev.Out( bd, "Waypoints" ) );
		Assert.False( b.GetNextWaypoint()?.IsValid() ?? false );
	}

	[Fact]
	public void SensorSettingsAreWhatTheDuplicatorSaves()
	{
		var (w, f) = Mk();
		var sd = Make( w, "gmod_wire_sensor", S( ("xyz_mode", true), ("outbrng", true) ) );
		Assert.Equal( true, sd.Settings["xyz_mode"] );
		Assert.Equal( true, sd.Settings["outbrng"] );
		Assert.Equal( false, sd.Settings["gpscord"] );
	}

	// ---- radio ----

	// The channels are process wide (file locals of the Lua), so every test here uses its own channel numbers.
	static WireEntDevice Radio( WireWorld w, FakeWorld f, object? channel, object? values, bool secure = false, IGamePlayer? owner = null )
	{
		f.GateOwner = owner ?? f.GateOwner ?? new FakePlayer( 1, "Owner" );
		return Make( w, "gmod_wire_radio", S( ("Channel", channel!), ("values", values!), ("Secure", secure) ).Where( kv => kv.Value != null ).ToDictionary( kv => kv.Key, kv => kv.Value ) );
	}
	static GmodWireRadio R( WireEntDevice d ) => Assert.IsType<GmodWireRadio>( d.Scripted );

	[Fact]
	public void RadiosOnTheSameChannelShareValues()
	{
		var (w, f) = Mk();
		var a = Radio( w, f, 5001.0, 2.0 );
		var b = Radio( w, f, "5001", 2.0 );
		Assert.Equal( "gmod_wire_radio", a.ClassName );
		Assert.Equal( new[] { "1", "2", "Channel" }, R( a ).Inputs!.Keys.ToArray() );
		Assert.Equal( new[] { "1", "2" }, R( b ).Outputs!.Keys.ToArray() );
		var c = Radio( w, f, 5002.0, 2.0 );
		Dev.Set( Dev.Drive( a, "2" ), 7.0 );
		Assert.Equal( 7.0, Dev.N( b, "2" ) );
		Assert.Equal( 0.0, Dev.N( a, "2" ) ); // the sender does not hear itself
		Assert.Equal( 0.0, Dev.N( c, "2" ) );
		Assert.Equal( 7.0, R( b ).ReadCell( 1 ) );
		Assert.Null( R( b ).ReadCell( 2 ) );
		Assert.True( R( b ).WriteCell( 0, 3.5 ) );
		Assert.Equal( 3.5, Dev.N( a, "1" ) );
		Assert.False( R( b ).WriteCell( 5, 1.0 ) );
		// moving to channel 5002 copies the OLD channel's data onto the new one, which everyone on it hears
		Dev.Set( Dev.Drive( b, "Channel" ), 5002.0 );
		Assert.Equal( 7.0, Dev.N( b, "2" ) );
		Assert.Equal( 7.0, Dev.N( c, "2" ) );
		Assert.Equal( "5002", R( b ).Channel );
	}

	[Fact]
	public void RadioOldStyleHasFourNamedValuesAndAnOverlay()
	{
		var (w, f) = Mk();
		var a = Radio( w, f, 5003.0, null );
		var b = Radio( w, f, 5003.0, "x" );
		Assert.Equal( new[] { "A", "B", "C", "D", "Channel" }, R( a ).Inputs!.Keys.ToArray() );
		Dev.Set( Dev.Drive( a, "C" ), 1.23456 );
		Assert.Equal( 1.23456, Dev.N( b, "C" ) );
		Dev.Tick( w, 20 );
		Assert.Equal( "(Channel 5003)\nTransmit 1:0 2:0 3:1.235 4:0\nReceive 1:0 2:0 3:0 4:0", a.OverlayText );
		Assert.Equal( "(Channel 5003)\nTransmit 1:0 2:0 3:0 4:0\nReceive 1:0 2:0 3:1.235 4:0", b.OverlayText );
	}

	[Fact]
	public void SecureRadiosOnlyHearTheSameOwner()
	{
		var (w, f) = Mk();
		var alice = new FakePlayer( 1, "Alice" ) { Steam = "STEAM_0:0:5004" };
		var bob = new FakePlayer( 2, "Bob" ) { Steam = "STEAM_0:0:5005" };
		var a = Radio( w, f, 5004.0, 1.0, true, alice );
		var a2 = Radio( w, f, 5004.0, 1.0, true, alice );
		var b = Radio( w, f, 5004.0, 1.0, true, bob );
		var open = Radio( w, f, 5004.0, 1.0, false, alice );
		Dev.Set( Dev.Drive( a, "1" ), 4.0 );
		Assert.Equal( 4.0, Dev.N( a2, "1" ) );
		Assert.Equal( 0.0, Dev.N( b, "1" ) );
		Assert.Equal( 0.0, Dev.N( open, "1" ) );
		Dev.Tick( w, 20 );
		Assert.EndsWith( "\nSecured", a.OverlayText );
	}

	[Fact]
	public void ChannelDataIsLostOnceEveryRadioLeaves()
	{
		var (w, f) = Mk();
		var a = Radio( w, f, 5009.0, 1.0 );
		var b = Radio( w, f, 5009.0, 1.0 );
		Dev.Set( Dev.Drive( a, "1" ), 9.0 );
		a.Remove();
		var c = Radio( w, f, 5009.0, 1.0 );
		Assert.Equal( 9.0, Dev.N( c, "1" ) ); // joining reads the channel
		b.Remove(); c.Remove();
		var d = Radio( w, f, 5009.0, 1.0 );
		Assert.Equal( 0.0, Dev.N( d, "1" ) );
	}

	[Fact]
	public void RadioSettingsAreWhatTheDuplicatorSaves()
	{
		var (w, f) = Mk();
		var a = Radio( w, f, 5010.0, 3.0, true );
		Assert.Equal( "5010", a.Settings["Channel"] );
		Assert.Equal( 3.0, a.Settings["values"] );
		Assert.Equal( true, a.Settings["Secure"] );
	}

	// ---- two-way radio ----

	static GmodWireTwowayRadio T( WireEntDevice d ) => Assert.IsType<GmodWireTwowayRadio>( d.Scripted );

	[Fact]
	public void TwoWayRadiosPairAndForwardInputs()
	{
		var (w, f) = Mk();
		var me = new FakePlayer( 1, "Me" );
		f.GateOwner = me;
		var ad = Make( w, "gmod_wire_twoway_radio", S() ); var bd = Make( w, "gmod_wire_twoway_radio", S() );
		var a = T( ad ); var b = T( bd );
		Assert.Equal( "gmod_wire_twoway_radio", ad.ClassName );
		Assert.Equal( "(Not Paired) Transmit: 0, 0, 0, 0", ad.OverlayText );
		Assert.Equal( (false, "Cannot link Two-Way Radio to itself"), a.LinkEnt( a ) );
		Assert.Equal( (false, "Must link to another Two-Way Radio"), a.LinkEnt( Make( w, "gmod_wire_locator" ).Scripted ) );
		Assert.Equal( (true, (string?)null), a.LinkEnt( b ) );
		var id = a.PairID!.Value;
		Assert.Equal( new[] { ("The Radios are now paired. Pair ID is " + id + ".", 0, 7.0) }, me.Notifies.ToArray() );
		Assert.Equal( (false, (string?)null), a.LinkEnt( b ) );
		Dev.Set( Dev.Drive( ad, "B" ), 2.5 );
		Assert.Equal( 2.5, Dev.N( bd, "B" ) );
		Assert.Equal( 0.0, Dev.N( ad, "B" ) );
		Dev.Tick( w, 20 );
		Assert.Equal( "(Pair ID: " + id + ")\nTransmit A: 0 B: 2.5 C: 0 D: 0\nReceive A: 0 B: 0 C: 0 D: 0", ad.OverlayText );
		Assert.Equal( "(Pair ID: " + id + ")\nTransmit A: 0 B: 0 C: 0 D: 0\nReceive A: 0 B: 2.5 C: 0 D: 0", bd.OverlayText );
		Assert.True( a.UnlinkEnt() );
		Assert.Null( a.Other );
		Assert.Null( b.Other );
		Dev.Tick( w, 20 );
		Assert.Equal( "(Not Paired) Transmit: 0, 0, 0, 0", bd.OverlayText );
		var c = T( Make( w, "gmod_wire_twoway_radio", S() ) );
		c.LinkEnt( b );
		Assert.Equal( id + 1, b.PairID ); // ids keep counting
	}

	[Fact]
	public void TwoWayRadioForgetsARemovedPartner()
	{
		var (w, f) = Mk();
		f.GateOwner = new FakePlayer( 1, "Me" );
		var a = T( Make( w, "gmod_wire_twoway_radio", S() ) ); var bd = Make( w, "gmod_wire_twoway_radio", S() );
		a.LinkEnt( T( bd ) );
		bd.Remove();
		Dev.Tick( w, 20 );
		Assert.Null( a.Other );
		Assert.Null( a.PairID );
	}
}
