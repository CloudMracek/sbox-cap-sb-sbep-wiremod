using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class DataStorageTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	static WireEntDevice Make( WireWorld w, string cls, Dictionary<string, object>? s = null )
		=> (WireEntDevice)EntityRegistry.Create( w, cls, s )!;

	[Fact]
	public void TransfererReadsAndWritesDataStore()
	{
		var (w, f) = Mk();
		var store = Make( w, "gmod_wire_data_store" );
		Assert.Equal( "gmod_wire_data_store", store.ClassName );
		var sv = ((GmodWireDataStore)store.Scripted).Values;
		sv["C"] = 7.0;
		var t = Make( w, "gmod_wire_data_transferer" );
		Assert.Equal( "gmod_wire_data_transferer", t.ClassName );
		var te = (FakeEntity)f.EntityOf( t )!;
		te.Pos = new Vec3( 1, 2, 3 );
		f.TraceFn = ( _, d ) => new TraceResult { Entity = f.EntityOf( store ), Fraction = 0.5, HitPos = d.EndPos };
		Dev.Set( Dev.Drive( t, "A" ), 4.0 );
		Dev.Set( Dev.Drive( t, "Range" ), 99999.0 );
		for ( int i = 0; i < 20; i++ ) w.Tick();
		Assert.Equal( new Vec3( 1, 2, 3 + 32000 ), f.LastTrace!.EndPos ); // up * clamp( range, 0, 32000 )
		Assert.Equal( new WireColor( 0, 255, 0, 255 ), te.Color );
		Assert.Equal( 7.0, Dev.N( t, "C" ) );
		Assert.Equal( 0.0, sv["A"] ); // not sending
		Dev.Set( Dev.Drive( t, "Send" ), 1.0 );
		for ( int i = 0; i < 20; i++ ) w.Tick();
		Assert.Equal( 4.0, sv["A"] );
		Assert.Equal( 0.0, sv["C"] ); // input C is 0 and is stored
	}

	[Fact]
	public void TransfererToTransfererHonoursIgnoreZeroAndDefaultZero()
	{
		var (w, f) = Mk();
		var a = Make( w, "gmod_wire_data_transferer" );
		var b = Make( w, "gmod_wire_data_transferer", new() { ["Range"] = 25000.0, ["DefaultZero"] = true, ["IgnoreZero"] = true } );
		var be = (GmodWireDataTransferer)b.Scripted;
		f.TraceFn = ( _, d ) => new TraceResult { Entity = f.EntityOf( b ) };
		Dev.Set( Dev.Drive( a, "B" ), 3.0 );
		w.Tick(); // first think at CurTime >= 0.125 needs more ticks
		for ( int i = 0; i < 20; i++ ) w.Tick();
		Assert.Equal( 3.0, Dev.N( b, "B" ) );
		Assert.Equal( 25000.0, ((GmodWireDataTransferer)a.Scripted).GetBeamLength() );
		Assert.True( be.Activated );
		// IgnoreZero: a zero is not forwarded, so b.A keeps its value
		be.ReceiveValue( "A", 9.0 );
		be.ReceiveValue( "A", 0.0 );
		Assert.Equal( 9.0, Dev.N( b, "A" ) );
	}

	[Fact]
	public void TransfererThroughDishNeedsTransmitterElseRed()
	{
		var (w, f) = Mk();
		var a = Make( w, "gmod_wire_data_transferer" );
		var dish = Make( w, "gmod_wire_data_satellitedish" );
		var de = (GmodWireDataSatellitedish)dish.Scripted;
		Assert.Equal( "gmod_wire_data_satellitedish", dish.ClassName );
		Dev.Tick( w, 2 );
		Assert.Equal( "Unlinked", dish.OverlayText );
		var tx = Make( w, "gmod_wire_data_transferer" );
		f.TraceFn = ( _, d ) => d.Filter![0] == f.EntityOf( a ) ? new TraceResult { Entity = f.EntityOf( dish ) } : null;
		Dev.Set( Dev.Drive( a, "D" ), 5.0 );
		for ( int i = 0; i < 20; i++ ) w.Tick();
		Assert.Equal( new WireColor( 255, 0, 0, 255 ), ((FakeEntity)f.EntityOf( a )!).Color );
		Assert.Equal( (false, "Satellite Dishes can only be linked to Wire Data Transferers!"), de.LinkEnt( de ) );
		Assert.Equal( (true, null), de.LinkEnt( tx.Scripted ) );
		Dev.Tick( w, 2 );
		Assert.Equal( "Linked", dish.OverlayText );
		for ( int i = 0; i < 20; i++ ) w.Tick();
		Assert.Equal( 5.0, Dev.N( tx, "D" ) );
		Assert.True( de.UnlinkEnt() );
		Dev.Tick( w, 2 );
		Assert.Equal( "Unlinked", dish.OverlayText );
	}

	[Fact]
	public void ExtBusControlAreaAndMapping()
	{
		var w = new WireWorld();
		var bus = Make( w, "gmod_wire_extbus" );
		Assert.Equal( "gmod_wire_extbus", bus.ClassName );
		var port = Make( w, "gmod_wire_dataport" );
		Assert.Null( WireLib.Link( bus, "Memory2", port, "Port0" ) );
		Dev.Set( Dev.Drive( port, "Port3" ), 8.0 );
		Assert.Equal( true, bus.WriteCell( 2, 10 ) );  // slot 2 start
		Assert.Equal( true, bus.WriteCell( 3, 20 ) );  // slot 2 end
		Assert.Equal( 10.0, bus.ReadCell( 2 ) );
		Assert.Equal( 20.0, bus.ReadCell( 3 ) );
		Assert.Equal( 8.0, bus.ReadCell( 32 + 10 + 3 ) );   // control size 32 + start 10 + cell 3
		Assert.Equal( 0.0, bus.ReadCell( 32 + 10 + 9 ) );   // port 9 does not exist: cell nil -> 0
		Assert.Null( bus.ReadCell( 32 + 30 ) );             // outside every slot
		Assert.Equal( true, bus.WriteCell( 32 + 10 + 4, 6 ) );
		Assert.Equal( false, bus.WriteCell( 32 + 40, 6 ) );
		for ( int i = 0; i < 40; i++ ) w.Tick();
		Assert.Equal( 6.0, Dev.N( port, "Port4" ) );
		Assert.Equal( 32.0, bus.ReadCell( 16 ) );
		Assert.Equal( 1.0, bus.ReadCell( 20 ) );
		Assert.Equal( 0.0, bus.ReadCell( 25 ) );
		Assert.Equal( true, bus.WriteCell( 16, 5 ) );
		Assert.Equal( 32.0, bus.ReadCell( 16 ) ); // max( 32, 5 )
	}

	[Fact]
	public void ExtBusDeviceScanListsRecursiveDevices()
	{
		var w = new WireWorld();
		var bus = Make( w, "gmod_wire_extbus" );
		var inner = Make( w, "gmod_wire_addressbus" );
		var port = Make( w, "gmod_wire_dataport" );
		Assert.Null( WireLib.Link( bus, "Memory1", inner, "Memory" ) );
		Assert.Null( WireLib.Link( bus, "Memory3", port, "Port0" ) );
		Assert.Null( WireLib.Link( inner, "Memory2", port, "Port0" ) );
		bus.WriteCell( 16, 64 ); // ControlData is only readable inside a control area larger than 32
		bus.WriteCell( 17, 1 );
		// slot1: addressbus (3), its slots 1-4 (0, dataport 19, 0, 0) and 5-8 (nil: 0); slot2 empty (0); slot3 dataport (19); slots 4-8 empty
		var expect = new double[] { 3, 0, 19, 0, 0, 0, 0, 0, 0, 0, 19, 0, 0, 0, 0, 0 };
		for ( int i = 0; i < expect.Length; i++ ) Assert.Equal( expect[i], bus.ReadCell( 32 + i ) );
		bus.WriteCell( 20, 0 );  // no recursive scan
		bus.WriteCell( 17, 1 );
		Assert.Equal( new double[] { 3, 0, 19, 0, 0, 0, 0, 0 }, ((GmodWireExtbus)bus.Scripted).ControlData.Select( x => (double)x! ).ToArray() );
	}

	// ---- hdd ----

	static (WireWorld W, FakeWorld F, WireHdd H) Hdd( bool single = false )
	{
		var f = new FakeWorld { SingleP = single };
		var w = new WireWorld { Game = f };
		var h = new WireHdd( w ) { PlayerOverride = new FakePlayer( 7, "Bob" ) };
		return (w, f, h);
	}

	[Fact]
	public void HdWritesBlocksBackThroughThink()
	{
		var (w, f, h) = Hdd();
		Assert.Equal( "gmod_wire_hdd", h.ClassName );
		h.Setup( 1, 300 );
		Assert.Equal( 256.0, h.DriveCap ); // multiplayer cap
		Assert.Equal( 256.0, Dev.N( h, "Capacity" ) );
		Assert.Equal( 1.0, Dev.N( h, "DriveID" ) );
		Assert.Equal( "256", f.Files["WireFlash/SINGLEPLAYER/HDD1/drive.txt"] ); // FlashType 0 writes the bare capacity
		Assert.Equal( 0.0, h.ReadCell( 5 ) );            // switches the owner to STEAM_0_1_2345
		Assert.True( f.Files.ContainsKey( "WireFlash/STEAM_0_1_2345/HDD1/drive.txt" ) );
		Assert.True( h.WriteCell( 70, 3.5 ) );
		Assert.Equal( 3.5, h.ReadCell( 70 ) );
		Assert.False( h.WriteCell( 256 * 1024, 1 ) );
		Assert.Null( h.ReadCell( -1 ) );
		for ( int i = 0; i < 100; i++ ) w.Tick();
		// the first access moved to the owner's (new, FLASH1) drive: 32 values per block; address 70 is block 2 slot 6, 24-char cells
		var text = f.Files["WireFlash/STEAM_0_1_2345/HDD1/2.txt"];
		Assert.Equal( 32 * 24, text.Length );
		Assert.Equal( "3.5".PadRight( 24 ), text.Substring( 6 * 24, 24 ) );
		Assert.Equal( 70.0, h.MaxAddress );
		Assert.Equal( "FLASH1\n256\n70", f.Files["WireFlash/STEAM_0_1_2345/HDD1/drive.txt"] );
	}

	[Fact]
	public void HdWiredClockWritesAndReadsBack()
	{
		var (w, f, h) = Hdd();
		h.Setup( 0, 8 );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( h, s, "AddrWrite", 3.0 );
		Dev.Set( h, s, "AddrRead", 3.0 );
		Dev.Set( h, s, "Data", 42.0 );
		Assert.Equal( 0.0, Dev.N( h, "Data" ) );
		Dev.Set( h, s, "Clk", 1.0 );
		Assert.Equal( 42.0, Dev.N( h, "Data" ) );
		Assert.Equal( "8kb\nWriteAddr:3  Data:42  Clock:1\nReadAddr:3 = 42", h.OverlayText );
		Dev.Set( h, s, "AddrRead", 9000.0 ); // beyond 8 kb: nil, output unchanged
		Assert.Equal( 42.0, Dev.N( h, "Data" ) );
		h.Remove(); // OnRemove flushes the cached block
		Assert.Equal( 32 * 24, f.Files["WireFlash/STEAM_0_1_2345/HDD0/0.txt"].Length );
	}

	[Fact]
	public void HdFlash1FormatUses32ValueBlocks()
	{
		var (w, f, h) = Hdd();
		f.Files["WireFlash/STEAM_0_1_2345/HDD2/drive.txt"] = "FLASH1\n8\n100";
		h.DriveID = 2;
		Assert.Equal( 0.0, h.ReadCell( 33 ) );
		Assert.Equal( 32.0, h.BlockSize );
		Assert.Equal( 8.0, h.DriveCap );
		Assert.Equal( 100.0, h.MaxAddress );
		Assert.True( h.WriteCell( 40, 5 ) );
		Assert.Equal( 100.0, h.MaxAddress ); // below the recorded maximum
	}

	[Fact]
	public void HdLegacyDriveFormatUses16ValueBlocksAndSinglePlayerAllowsMoreDrives()
	{
		var (w, f, h) = Hdd( single: true );
		f.Files["WireFlash/STEAM_0_1_2345/HDD6/drive.txt"] = "4";
		f.Files["WireFlash/STEAM_0_1_2345/HDD6/1.txt"] = "1".PadRight( 24 ) + "2".PadRight( 24 );
		h.DriveID = 6;
		Assert.Equal( 2.0, h.ReadCell( 17 ) ); // block 1, slot 1 at 16 per block
		Assert.Equal( 1.0, h.ReadCell( 16 ) );
		Assert.Equal( 16.0, h.BlockSize );
		Assert.Equal( 4.0, h.DriveCap );
		var (_, _, mp) = Hdd();
		mp.DriveID = 4;
		Assert.Null( mp.ReadCell( 0 ) );
		Assert.False( mp.WriteCell( 0, 1 ) );
	}

	// ---- dhdd ----

	[Fact]
	public void DhddKeepsSparseMemoryAndSizeRules()
	{
		var w = new WireWorld();
		var d = new WireDhdd( w );
		Assert.Equal( "gmod_wire_dhdd", d.ClassName );
		Assert.Equal( "DHDD", d.OverlayText );
		Assert.True( d.WriteCell( 4, 9 ) );
		Assert.Equal( 9.0, d.ReadCell( 4.9 ) );
		Assert.Equal( 0.0, d.ReadCell( -1 ) );
		Assert.False( d.WriteCell( 262144, 1 ) );
		Assert.Equal( "DHDD", d.OverlayText ); // update waits for Think
		for ( int i = 0; i < 10; i++ ) w.Tick();
		Assert.Equal( "DHDD\nSize: 5 bytes", d.OverlayText );
		Assert.Equal( 5.0, Dev.N( d, "Size" ) );
		d.WriteCell( 4, 0 ); // zero removes the entry, Size stays
		Assert.Equal( 0.0, d.ReadCell( 4 ) );
		Dev.Set( Dev.Drive( d, "Data" ), new List<object> { 1.0, 2.0, 3.0 } );
		Assert.Equal( 4.0, d.Size ); // maxn 3, plus one
		Assert.Equal( 0.0, d.ReadCell( 0 ) );
		Assert.Equal( 1.0, d.ReadCell( 1 ) );
		Dev.Set( Dev.Drive( d, "AllowWrite" ), 0.5 );
		Assert.False( d.AllowWrite );
		d.WriteCell( 1, 5 );
		Assert.Equal( 1.0, d.ReadCell( 1 ) );
		Dev.Set( Dev.Drive( d, "AllowWrite" ), 1.0 );
		Dev.Set( Dev.Drive( d, "Clear" ), 1.0 );
		for ( int i = 0; i < 10; i++ ) w.Tick();
		Assert.Equal( 0.0, d.Size );
		Assert.Empty( (List<object>)Dev.Out( d, "Memory" ) );
	}
}
