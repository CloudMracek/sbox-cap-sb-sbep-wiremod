using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class DataDeviceTests
{
	static WireEntDevice Make( WireWorld w, string cls, Dictionary<string, object>? s = null )
		=> (WireEntDevice)EntityRegistry.Create( w, cls, s )!;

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
		var a = Make( w, "gmod_wire_dataport" );
		var b = Make( w, "gmod_wire_dataport" );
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
		var p = Make( w, "gmod_wire_dataport" );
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
		var r = Make( w, "gmod_wire_datarate" );
		Assert.Equal( "gmod_wire_datarate", r.ClassName );
		var p = Make( w, "gmod_wire_dataport" );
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

	static GmodWireSocket Sk( WireEntDevice d ) => (GmodWireSocket)d.Scripted;
	static GmodWirePlug Pl( WireEntDevice d ) => (GmodWirePlug)d.Scripted;

	static (WireWorld W, FakeWorld F, WireEntDevice S, WireEntDevice P, FakeEntity Se, FakeEntity Pe) Pair( bool dataDevices, bool arrays = false )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var s = Make( w, dataDevices ? "gmod_wire_datasocket" : "gmod_wire_socket", new() { ["ArrayInput"] = arrays, ["WeldForce"] = 5000.0, ["AttachRange"] = 5.0 } );
		var p = Make( w, dataDevices ? "gmod_wire_dataplug" : "gmod_wire_plug", new() { ["ArrayInput"] = false } );
		var se = (FakeEntity)f.EntityOf( s )!; var pe = (FakeEntity)f.EntityOf( p )!;
		se.Model = "models/bull/various/usb_socket.mdl";
		pe.Model = "models/bull/various/usb_stick.mdl";
		Sk( s ).CacheData(); // the tool sets the model before Spawn, Initialize caches it
		pe.Pos = new Vec3( 9, 0, 0 ); // the socket's link point is (8, 0, 0)
		f.Found = new List<IGameEntity> { pe, se };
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
		Assert.Same( p.Scripted, Sk( s ).Plug );
		Assert.Same( s.Scripted, Pl( p ).Socket );
		Assert.True( Sk( s ).GetLinked() && Pl( p ).GetLinked() );
		Assert.Single( f.Made, c => c.Kind == "Weld" ); // plus the nocollide
		Assert.Equal( 5000, f.Made.First( c => c.Kind == "Weld" ).ForceLimit );
		Dev.Tick( w, 2 );
		Assert.Equal( $"Socket [{se.EntIndex}]\nNumber input/outputs.\nLinked to plug [{pe.EntIndex}]", s.OverlayText );
		Dev.Set( Dev.Drive( p, "C" ), 3.0 );
		Assert.Equal( 3.0, Dev.N( s, "C" ) );
		Dev.Set( Dev.Drive( s, "B" ), 8.0 );
		Assert.Equal( 8.0, Dev.N( p, "B" ) );
		Assert.Equal( true, p.WriteCell( 4.5, 77 ) );
		Assert.Equal( 77.0, s.ReadCell( 4 ) );
		Assert.Equal( 0.0, s.ReadCell( 5 ) );
		f.Made.First( c => c.Kind == "Weld" ).Remove(); // unwelded
		Assert.False( Sk( s ).GetLinked() || Pl( p ).GetLinked() );
		Assert.Null( Sk( s ).Plug );
		Assert.Equal( 0.0, Dev.N( s, "C" ) );
		Assert.Equal( 0.0, Dev.N( p, "B" ) );
	}

	[Fact]
	public void SocketIgnoresPlugOfWrongModel()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var s = Make( w, "gmod_wire_socket", new() { ["ArrayInput"] = false, ["WeldForce"] = 5000.0, ["AttachRange"] = 5.0 } );
		var p = Make( w, "gmod_wire_plug", new() { ["ArrayInput"] = false } );
		var se = (FakeEntity)f.EntityOf( s )!; var pe = (FakeEntity)f.EntityOf( p )!;
		se.Model = "models/bull/various/usb_socket.mdl";
		pe.Model = "models/props_lab/tpplug.mdl";
		Sk( s ).CacheData();
		f.Found = new List<IGameEntity> { pe, se };
		w.Tick(); w.SetTime( 6 ); Dev.Tick( w, 3 );
		Assert.Null( Sk( s ).Plug );
		Assert.Empty( f.Made );
	}

	[Fact]
	public void ArrayPlugAndSocketExchangeArrays()
	{
		var (w, f, s, p, _, _) = Pair( false, true );
		Assert.Same( p.Scripted, Sk( s ).Plug );
		Dev.Tick( w, 3 ); // the link resends the ports: Wire_TriggerOutput allows 8 triggers per frame
		Dev.Set( Dev.Drive( s, "In" ), new List<object> { 1.0, 2.0 } );
		Assert.Equal( 1.0, Dev.N( p, "A" ) );
		Assert.Equal( 2.0, Dev.N( p, "B" ) );
		Dev.Set( Dev.Drive( p, "C" ), 6.0 );
		Dev.Tick( w );
		Assert.Equal( new object[] { 0.0, 0.0, 6.0 }, ((List<object>)Dev.Out( s, "Out" )).Take( 3 ).ToArray() );
	}

	[Fact]
	public void DataPlugAndSocketForwardMemory()
	{
		var (w, f, s, p, _, _) = Pair( true );
		Assert.Equal( "gmod_wire_dataplug", p.ClassName );
		Assert.Equal( "gmod_wire_datasocket", s.ClassName );
		Assert.Same( p.Scripted, Sk( s ).Plug );
		Assert.Equal( 1.0, Dev.N( p, "Connected" ) );
		var m1 = Make( w, "gmod_wire_dataport" ); var m2 = Make( w, "gmod_wire_dataport" );
		Dev.Set( Dev.Drive( m1, "Port2" ), 11.0 );
		Dev.Set( Dev.Drive( m2, "Port2" ), 22.0 );
		Assert.Null( p.ReadCell( 2 ) ); // the socket has no memory yet
		Assert.Null( WireLib.Link( p, "Memory", m1, "Port0" ) );
		Assert.Null( WireLib.Link( s, "Memory", m2, "Port0" ) );
		Assert.Equal( 11.0, s.ReadCell( 2 ) );  // socket side reads the plug's memory
		Assert.Equal( 22.0, p.ReadCell( 2 ) );  // plug side reads the socket's memory
		Assert.Equal( true, s.WriteCell( 1, 5 ) );
		f.Made.First( c => c.Kind == "Weld" ).Remove();
		Assert.Equal( 0.0, Dev.N( p, "Connected" ) );
		Assert.Null( s.ReadCell( 2 ) );
	}
}
