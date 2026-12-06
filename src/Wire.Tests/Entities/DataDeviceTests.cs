using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class DataDeviceTests
{
	static (WireEntDevice D, GmodWireAddressbus E) Bus( WireWorld w, double[] st, double[] sz, double[]? rw = null )
	{
		var s = new Dictionary<string, object>();
		for ( int i = 0; i < 4; i++ ) { s["Mem" + (i + 1) + "st"] = st[i]; s["Mem" + (i + 1) + "sz"] = sz[i]; if ( rw != null ) s["Mem" + (i + 1) + "rw"] = rw[i]; }
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_addressbus", s )!;
		return (d, Assert.IsType<GmodWireAddressbus>( d.Scripted ));
	}

	[Fact]
	public void AddressBusMapsRangesAndCountsBytes()
	{
		var w = new WireWorld();
		var (bus, _) = Bus( w, new double[] { 0, 100, 0, 0 }, new double[] { 100, 100, 0, 0 }, new double[] { 0, 5, 0, 0 } );
		Assert.Equal( "gmod_wire_addressbus", bus.ClassName );
		Assert.Equal( "Data rate: 0 bps", bus.OverlayText );
		var a = new WireDataPort( w );
		var b = new WireDataPort( w );
		Assert.Null( WireLib.Link( bus, "Memory1", a, "Port0" ) );
		Assert.Null( WireLib.Link( bus, "Memory2", b, "Port0" ) );
		Dev.Set( Dev.Drive( b, "Port5" ), 9.0 );
		Assert.Equal( 9.0, bus.ReadCell( 100.7 ) ); // floor 100 -> b cell 100 + 5 - 100
		Assert.Null( bus.ReadCell( 500 ) );
		Assert.True( bus.WriteCell( 3, 7 ) );
		Assert.False( bus.WriteCell( 500, 1 ) );
		Dev.Tick( w, 1 );
		Assert.Equal( 2.0, Dev.N( bus, "Memory" ) );
		Assert.Equal( "Data rate: 4 bps", bus.OverlayText );
		Assert.Equal( 7.0, Dev.N( a, "Port3" ) );
	}

	[Fact]
	public void AddressBusEmptySlotReadsZeroAndMemoryWithoutReadFallsThrough()
	{
		var w = new WireWorld();
		var (bus, _) = Bus( w, new double[4], new double[] { 10, 0, 0, 0 } );
		Assert.Equal( 0.0, bus.ReadCell( 4 ) );
		Assert.True( bus.WriteCell( 4, 1 ) );
	}

	[Fact]
	public void AddressBusLinkedToATranslatedDeviceSeesItsEntity()
	{
		var w = new WireWorld();
		var (bus, e) = Bus( w, new double[] { 0, 0, 0, 0 }, new double[] { 4, 0, 0, 0 } );
		var v = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_value", new Dictionary<string, object> { ["value"] = new List<ValueEntry> { new( "NORMAL", "6" ) } } )!;
		Assert.Null( WireLib.Link( bus, "Memory1", v, "1" ) );
		Assert.Same( v.Scripted, e.Memory[0] );
		Assert.Equal( 6.0, bus.ReadCell( 0 ) );
		Assert.Equal( new double[] { 0, 0, 0, 0 }.Length, e.MemStart.Length );
		WireLib.LinkClear( bus, "Memory1" );
		Assert.Null( e.Memory[0] );
		Assert.Equal( 0.0, bus.ReadCell( 0 ) );
	}

	[Fact]
	public void DataPortQueuesWritesUntilThink()
	{
		var w = new WireWorld();
		var p = new WireDataPort( w );
		Assert.Equal( "gmod_wire_dataport", p.ClassName );
		Assert.True( p.WriteCell( 2, 5 ) );
		Assert.False( p.WriteCell( 8, 5 ) );
		Assert.Equal( 0.0, Dev.N( p, "Port2" ) );
		w.Tick();
		Assert.Equal( 5.0, Dev.N( p, "Port2" ) );
		Dev.Set( Dev.Drive( p, "Port7" ), 3.0 );
		Assert.Equal( 3.0, p.ReadCell( 7 ) );
		Assert.Null( p.ReadCell( 8 ) );
	}

	[Fact]
	public void DataRateMetersHiSpeedAndWire()
	{
		var w = new WireWorld();
		var r = new WireDataRate( w );
		Assert.Equal( "gmod_wire_datarate", r.ClassName );
		var p = new WireDataPort( w );
		Dev.Set( Dev.Drive( p, "Port2" ), 4.0 );
		Dev.Set( Dev.Drive( r, "Smooth" ), 0.5 );   // smooth = 2 * (1 - 0.5) = 1
		Dev.Set( Dev.Drive( r, "Interval" ), 1.0 );
		Assert.Null( WireLib.Link( r, "Input", p, "Port0" ) ); // one wire byte
		for ( int i = 0; i < 10; i++ ) Assert.Equal( 4.0, r.ReadCell( 2 ) );
		w.Tick();
		Assert.Equal( 5.0, Dev.N( r, "HiSpeed_DataRate" ) ); // (0 * 1 + 10 * 1 * 1) / 2
		Assert.Equal( 0.5, Dev.N( r, "Wire_DataRate" ) );    // (0 * 1 + 1 * 1 * 1) / 2
		Assert.Equal( "Hi-Speed data rate: 5 bps\nWire data rate: 0 bps", r.OverlayText );
	}

	// ---- keyboard ----

	static (WireWorld W, WireKeyboard K, FakePlayer P) Kb()
	{
		var f = new FakeWorld();
		var p = new FakePlayer( 7, "Bob" ) { KeyState = new HashSet<int>() };
		f.Players.Add( p ); f.Entities[7] = p;
		var w = new WireWorld { Game = f };
		var k = new WireKeyboard( w );
		k.Setup( false, false, false );
		w.Tick(); // no player: waits 0.3 s
		k.PlayerAttach( p );
		for ( int i = 0; i < 25; i++ ) w.Tick();
		return (w, k, p);
	}

	[Fact]
	public void KeyboardTypesWithShiftAndBackspace()
	{
		var (w, k, p) = Kb();
		Assert.Equal( "gmod_wire_keyboard", k.ClassName );
		Assert.Equal( 1.0, Dev.N( k, "InUse" ) );
		Assert.Equal( "In use by: Bob\nLock player controls: No\nAutomatic buffer clear: No\nEnter key ASCII output: 13 ('\\r')", k.OverlayText );
		p.KeyState!.Add( 11 ); // KEY_A
		w.Tick();
		Assert.Equal( 97.0, Dev.N( k, "Memory" ) );
		Assert.Equal( "a", Dev.Out( k, "OutputChar" ) );
		Assert.Equal( "a", Dev.Out( k, "Output" ) );
		Assert.Equal( new object[] { 97.0 }, ((List<object>)Dev.Out( k, "ActiveKeys" )).ToArray() );
		Assert.Equal( 1.0, k.ReadCell( 32 + 97 ) );
		p.KeyState.Add( 79 ); // LSHIFT
		p.KeyState.Add( 12 ); // KEY_B
		w.Tick();
		Assert.Equal( "aB", Dev.Out( k, "Output" ) );
		Assert.Equal( 3.0, k.ReadCell( 0 ) );
		Assert.Equal( 154.0, k.ReadCell( 2 ) );
		Assert.Equal( 66.0, k.ReadCell( 3 ) );
		Assert.True( k.WriteCell( 0, 0 ) );
		Assert.Equal( 2.0, k.ReadCell( 0 ) );
		Assert.Equal( 154.0, k.ReadCell( 1 ) );
		p.KeyState.Clear();
		p.KeyState.Add( 66 ); // backspace
		w.Tick();
		Assert.Equal( "a", Dev.Out( k, "Output" ) );
	}

	[Fact]
	public void KeyboardLeaveKeyAndKick()
	{
		var (w, k, p) = Kb();
		p.KeyState!.Add( 81 ); // LALT: the default leave key
		w.Tick();
		Assert.Equal( 0.0, Dev.N( k, "InUse" ) );
		Assert.Equal( "Not in use\nLock player controls: No\nAutomatic buffer clear: No\nEnter key ASCII output: 13 ('\\r')", k.OverlayText );
		p.KeyState.Clear();
		k.PlayerAttach( p );
		Assert.Equal( 1.0, Dev.N( k, "InUse" ) );
		Dev.Set( Dev.Drive( k, "Kick" ), 1.0 );
		Assert.Equal( 1.0, Dev.N( k, "InUse" ) ); // delayed 0.1 s
		Dev.Tick( w, 8 );
		Assert.Equal( 0.0, Dev.N( k, "InUse" ) );
		k.PlayerAttach( p );
		Assert.Equal( 0.0, Dev.N( k, "InUse" ) ); // locked
	}

	// ---- plug and socket ----

	static (WireWorld W, FakeWorld F, WireSocket S, WirePlug P, FakeEntity Se, FakeEntity Pe) Pair( bool dataDevices )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		WireSocket s; WirePlug p;
		if ( dataDevices ) { s = new WireDataSocket( w ); p = new WireDataPlug( w ); }
		else { s = new WireSocket( w ); p = new WirePlug( w ); }
		var se = (FakeEntity)f.EntityOf( s )!; var pe = (FakeEntity)f.EntityOf( p )!;
		se.Model = "models/bull/various/usb_socket.mdl";
		pe.Model = "models/bull/various/usb_stick.mdl";
		pe.Pos = new Vec3( 9, 0, 0 ); // the socket's link point is (8, 0, 0)
		f.Found = new List<IGameEntity> { pe, se };
		if ( !dataDevices ) { s.Setup( false, 5000, 5 ); p.Setup( false ); }
		else ((WireDataSocket)s).Setup( 5000, 5 );
		w.Tick(); // the socket waits 5 seconds before it looks for plugs
		w.SetTime( 6 );
		w.Tick();
		return (w, f, s, p, se, pe);
	}

	[Fact]
	public void SocketLinksPlugAndMirrorsPorts()
	{
		var (w, f, s, p, se, pe) = Pair( false );
		Assert.Equal( "gmod_wire_plug", p.ClassName );
		Assert.Equal( "gmod_wire_socket", s.ClassName );
		Assert.Same( p, s.Plug );
		Assert.Same( s, p.Socket );
		Assert.True( s.Linked && p.Linked );
		Assert.Single( f.Made );
		Assert.Equal( 5000, f.Made[0].ForceLimit );
		Assert.Equal( $"Socket [{se.EntIndex}]\nNumber input/outputs.\nLinked to plug [{pe.EntIndex}]", s.OverlayText );
		Dev.Set( Dev.Drive( p, "C" ), 3.0 );
		Assert.Equal( 3.0, Dev.N( s, "C" ) );
		Dev.Set( Dev.Drive( s, "B" ), 8.0 );
		Assert.Equal( 8.0, Dev.N( p, "B" ) );
		Assert.True( p.WriteCell( 4.5, 77 ) );
		Assert.Equal( 77.0, s.ReadCell( 4 ) );
		Assert.Equal( 0.0, s.ReadCell( 5 ) );
		f.Made[0].Remove(); // unwelded
		Assert.False( s.Linked || p.Linked );
		Assert.Null( s.Plug );
		Assert.Equal( 0.0, Dev.N( s, "C" ) );
		Assert.Equal( 0.0, Dev.N( p, "B" ) );
	}

	[Fact]
	public void SocketIgnoresPlugOfWrongModel()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var s = new WireSocket( w ); var p = new WirePlug( w );
		s.Setup( false, 5000, 5 ); p.Setup( false );
		var se = (FakeEntity)f.EntityOf( s )!; var pe = (FakeEntity)f.EntityOf( p )!;
		se.Model = "models/bull/various/usb_socket.mdl";
		pe.Model = "models/props_lab/tpplug.mdl";
		f.Found = new List<IGameEntity> { pe, se };
		w.Tick(); w.SetTime( 6 ); Dev.Tick( w, 3 );
		Assert.Null( s.Plug );
		Assert.Empty( f.Made );
	}

	[Fact]
	public void ArrayPlugAndSocketExchangeArrays()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var s = new WireSocket( w ); var p = new WirePlug( w );
		s.Setup( true, 5000, 5 ); p.Setup( false );
		s.Plug = p; p.Socket = s;
		Dev.Set( Dev.Drive( s, "In" ), new List<object> { 1.0, 2.0 } );
		Assert.Equal( 1.0, Dev.N( p, "A" ) );
		Assert.Equal( 2.0, Dev.N( p, "B" ) );
		Dev.Set( Dev.Drive( p, "C" ), 6.0 );
		Assert.Equal( new object[] { 0.0, 0.0, 6.0 }, ((List<object>)Dev.Out( s, "Out" )).ToArray() );
	}

	[Fact]
	public void DataPlugAndSocketForwardMemory()
	{
		var (w, f, s, p, _, _) = Pair( true );
		var dp = (WireDataPlug)p; var ds = (WireDataSocket)s;
		Assert.Equal( "gmod_wire_dataplug", dp.ClassName );
		Assert.Equal( "gmod_wire_datasocket", ds.ClassName );
		Assert.Same( p, s.Plug );
		Assert.Equal( 1.0, Dev.N( dp, "Connected" ) );
		var m1 = new WireDataPort( w ); var m2 = new WireDataPort( w );
		Dev.Set( Dev.Drive( m1, "Port2" ), 11.0 );
		Dev.Set( Dev.Drive( m2, "Port2" ), 22.0 );
		Assert.Null( dp.ReadCell( 2 ) ); // the socket has no memory yet
		Assert.Null( WireLib.Link( dp, "Memory", m1, "Port0" ) );
		Assert.Null( WireLib.Link( ds, "Memory", m2, "Port0" ) );
		Assert.Equal( 1.0, Dev.N( ds, "Memory" ) );
		Assert.Equal( 11.0, ds.ReadCell( 2 ) );  // socket side reads the plug's memory
		Assert.Equal( 22.0, dp.ReadCell( 2 ) );  // plug side reads the socket's memory
		Assert.True( ds.WriteCell( 1, 5 ) );
		f.Made[0].Remove();
		Assert.Equal( 0.0, Dev.N( dp, "Connected" ) );
		Assert.Equal( 0.0, Dev.N( ds, "Memory" ) );
		Assert.Null( ds.ReadCell( 2 ) );
	}
}
