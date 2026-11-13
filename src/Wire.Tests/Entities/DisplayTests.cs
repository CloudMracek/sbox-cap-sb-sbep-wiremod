using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class DisplayTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	static T WithModel<T>( WireWorld w, FakeWorld f, T d, string model, Dictionary<string, object>? settings = null ) where T : WireDevice
	{
		((FakeEntity)f.EntityOf( d )!).Model = model;
		d.ApplySettings( settings ?? new Dictionary<string, object>() );
		return d;
	}

	// ---- pixel ----

	[Fact]
	public void PixelTakesTheColourOfItsInputs()
	{
		var (w, f) = Mk();
		var p = new WirePixel( w );
		Assert.Equal( "gmod_wire_pixel", p.ClassName );
		var e = (FakeEntity)f.EntityOf( p )!;
		p.ApplySettings( new Dictionary<string, object>() );
		Assert.Equal( new WireColor( 255, 255, 255 ), e.Color ); // ShowOutput( 0, 0, 0 ) changes nothing: the state is already 0
		Dev.Set( Dev.Drive( p, "Red" ), 12.9 );
		Assert.Equal( new WireColor( 12, 0, 0, 255 ), e.Color );
		Dev.Set( Dev.Drive( p, "PackedRGB" ), 66051.0 ); // 0x010203
		Assert.Equal( new WireColor( 1, 2, 3, 255 ), e.Color );
		Dev.Set( Dev.Drive( p, "RGB" ), 123045.0 ); // rgb digits 123, grey 45: 45 + 24*(1,2,3)
		Assert.Equal( new WireColor( 69, 93, 117, 255 ), e.Color );
		Dev.Set( Dev.Drive( p, "Blue" ), 200.0 );
		Assert.Equal( new WireColor( 69, 93, 200, 255 ), e.Color );
		Dev.Set( Dev.Drive( p, "Color" ), new Vec3( 1, 2, 3 ) ); // value.r is nil on a Vector: the colour stays
		Assert.Equal( new WireColor( 69, 93, 200, 255 ), e.Color );
	}

	// ---- screen ----

	[Fact]
	public void ScreenShowsTheTextOfItsInputsAndDropsBForSingleValue()
	{
		var (w, _) = Mk();
		var s = new WireScreen( w );
		Assert.Equal( "gmod_wire_screen", s.ClassName );
		Assert.Equal( "0", s.DisplayA );
		Dev.Set( Dev.Drive( s, "A" ), 3.5 );
		Dev.Set( Dev.Drive( s, "B" ), 5.0 );
		Assert.Equal( "3.5", s.DisplayA );
		Assert.Equal( "5", s.DisplayB );
		s.ApplySettings( new Dictionary<string, object> { ["TextA"] = "Hello", ["SingleValue"] = true, ["Floor"] = true } );
		Assert.Equal( "Hello", s.TextA );
		Assert.Equal( "", s.TextB ); // not given: unchanged
		Assert.True( s.Floor );
		Assert.True( s.SingleValue );
		Assert.False( s.Inputs!.ContainsKey( "B" ) );
		Assert.True( s.Inputs.ContainsKey( "A" ) );
		var again = s.Settings;
		Assert.Equal( true, again["SingleValue"] );
		Assert.Equal( "Hello", again["TextA"] );
		s.SingleValue = false;
		Assert.True( s.Inputs.ContainsKey( "B" ) );
	}

	// ---- oscilloscope ----

	[Fact]
	public void OscilloscopeSendsClampedPointsAtItsUpdateRate()
	{
		var (w, _) = Mk();
		w.TickInterval = 0.01;
		var o = new WireOscilloscope( w );
		Assert.Equal( "gmod_wire_oscilloscope", o.ClassName );
		var sent = new List<(double, double)>();
		o.NodeSent += ( x, y ) => sent.Add( (x, y) );
		Dev.Set( Dev.Drive( o, "X" ), 2.0 );
		Dev.Set( Dev.Drive( o, "Y" ), -0.5 );
		Dev.Set( Dev.Drive( o, "Update Frequency" ), 0.25 );
		Dev.Tick( w, 100 ); // thinks at ~0.01, 0.26, 0.51, 0.76
		Assert.Equal( 4, sent.Count );
		Assert.Equal( (1.0, -0.5), sent[0] );
		Assert.Equal( 4, o.Nodes.Count );
		var pause = Dev.Drive( o, "Pause" );
		Dev.Set( pause, 1.0 );
		Dev.Tick( w, 100 );
		Assert.Equal( 4, sent.Count ); // paused: no points
	}

	[Fact]
	public void OscilloscopeTrailKeepsTheClientTrimQuirk()
	{
		var (w, _) = Mk();
		var o = new WireOscilloscope( w );
		var x = Dev.Drive( o, "X" );
		Dev.Set( Dev.Drive( o, "Length" ), 3.0 );
		Assert.Equal( 3.0, o.NwLength );
		for ( int i = 1; i <= 5; i++ ) { Dev.Set( x, i / 10.0 ); o.Think(); }
		// 4 points exceed 3: the loop 4..3 removes two from the front, leaving [0.3, 0.4]; the fifth makes three.
		Assert.Equal( new List<(double, double)> { (0.3, 0), (0.4, 0), (0.5, 0) }, o.Nodes );
		Dev.Set( Dev.Drive( o, "Length" ), 0.0 );
		Assert.Equal( 50.0, o.NwLength );
		Dev.Set( Dev.Drive( o, "Length" ), 1000.0 );
		Assert.Equal( 100.0, o.NwLength );
	}

	[Fact]
	public void OscilloscopeCells()
	{
		var (w, _) = Mk();
		var o = new WireOscilloscope( w );
		o.WriteCell( 0, 0.3 );
		Assert.Equal( 0.3, o.Inputs!["X"].Value );
		Assert.Equal( 0.3, o.ReadCell( 0 ) );
		o.WriteCell( 1, -0.2 );
		Assert.Equal( -0.2, o.ReadCell( 1 ) );
		o.WriteCell( 2, 300 );
		Assert.Equal( 255.0, o.ReadCell( 2 ) );
		o.WriteCell( 4, 7 );
		Assert.Equal( 7.0, o.ReadCell( 4 ) );
		Assert.Equal( 0.0, o.ReadCell( 5 ) ); // Length until it is set
		o.WriteCell( 5, 500 );
		Assert.Equal( 100.0, o.ReadCell( 5 ) );
		Assert.Null( o.ReadCell( 3 ) ); // reads the update rate, nil until set
		o.WriteCell( 6, -1 );
		Assert.Equal( 0.08, o.ReadCell( 3 ) );
		Assert.Equal( 0.0, o.ReadCell( 9 ) );
	}

	[Fact]
	public void OscilloscopeInteractiveOnlyWhenSetUp()
	{
		var (w, f) = Mk();
		var o = WithModel( w, f, new WireOscilloscope( w ), "models/props_lab/reciever01b.mdl" );
		Assert.NotNull( o.Outputs );
		Assert.Equal( 10, o.Outputs!.Count );
		Assert.False( o.IsInteractive ); // Setup( nil ) overrides the model check
		var alice = Dev.Player( 11 );
		o.Use( alice, null );
		Assert.Null( o.User );
		var o2 = WithModel( w, f, new WireOscilloscope( w ), "models/props_lab/reciever01b.mdl", new() { ["IsInteractive"] = 1.0 } );
		var shown = new List<IGamePlayer>();
		o2.Prompted += shown.Add;
		o2.Use( alice, null );
		Assert.Same( alice, o2.User );
		Assert.Single( shown );
	}

	// ---- interactive prop ----

	[Fact]
	public void InteractivePropHasOneUserAtATime()
	{
		var (w, f) = Mk();
		var prop = WithModel( w, f, new WireInteractiveProp( w ), "models/props_lab/keypad.mdl" );
		Assert.Equal( "gmod_wire_interactiveprop", prop.ClassName );
		Assert.Equal( new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9" }, prop.Outputs!.Keys.OrderBy( k => k ).ToArray() );
		var alice = new FakePlayer( 11, "Alice" );
		var bob = new FakePlayer( 12, "Bob" );
		var shown = new List<IGamePlayer>();
		prop.Prompted += shown.Add;
		prop.Use( alice, null );
		Assert.Equal( new[] { alice }, shown );
		Assert.Equal( "In use by: Alice", prop.OverlayText );
		prop.Use( bob, null ); // within the 0.1 s anti spam: silently ignored
		Assert.Empty( bob.Notifies );
		Dev.Tick( w, 20 );
		prop.Use( bob, null );
		Assert.Equal( ("That interactive prop is in use by another player!", 1, 5.0), bob.Notifies.Single() );
		prop.ReceiveAction( bob, new double[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 } ); // not the user
		Assert.Equal( 0.0, Dev.N( prop, "3" ) );
		prop.ReceiveAction( alice, new double[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 } );
		Assert.Equal( 3.0, Dev.N( prop, "3" ) );
		Assert.Equal( 9.0, Dev.N( prop, "9" ) );
		prop.CloseAction( bob );
		Assert.Same( alice, prop.User );
		prop.CloseAction( alice );
		Assert.Null( prop.User );
		Assert.Equal( "", prop.OverlayText );
	}

	[Fact]
	public void SinkModelsShareTheBathtubWidgets()
	{
		var (w, f) = Mk();
		var prop = WithModel( w, f, new WireInteractiveProp( w ), "models/props_c17/furnituresink001a.mdl" );
		Assert.Equal( new[] { "Cold", "Hot" }, prop.Outputs!.Keys.OrderBy( k => k ).ToArray() );
	}

	// ---- digital screen ----

	[Fact]
	public void DigitalScreenTracksChangedRanges()
	{
		var (w, _) = Mk();
		var d = new WireDigitalScreen( w );
		Assert.Equal( "gmod_wire_digitalscreen", d.ClassName );
		d.ApplySettings( new Dictionary<string, object> { ["ScreenWidth"] = 4.0, ["ScreenHeight"] = 3.0 } );
		Assert.Equal( 4.0, d.ScreenWidth );
		Assert.Equal( 3.0, d.ReadCell( 1048572 ) );
		Dev.Set( Dev.Drive( d, "PixelX" ), 2.0 );
		Dev.Set( Dev.Drive( d, "PixelY" ), 1.0 );
		Dev.Set( Dev.Drive( d, "PixelG" ), 255.0 ); // pixel (2,1) is cell 1*4+2
		Assert.Equal( 255.0, d.ReadCell( 6 ) );
		Assert.Equal( new[] { (1048572.0, 2.0), (6.0, 1.0) }, d.ChangedCellRanges.Select( r => (r.Start, r.Length) ).ToArray() );
		d.WriteCell( 7, 9 ); // after the end: appended
		d.WriteCell( 5, 9 ); // before the start: prepended
		d.WriteCell( 6, 1 ); // inside: nothing new
		Assert.Equal( new[] { (1048572.0, 2.0), (5.0, 3.0) }, d.ChangedCellRanges.Select( r => (r.Start, r.Length) ).ToArray() );
		Assert.Null( d.ReadCell( -1 ) );
		Assert.Null( d.ReadCell( 1048577 ) );
		Assert.Equal( 0.0, d.ReadCell( 100 ) );
		Assert.False( d.WriteCell( -1, 1 ) );
		Assert.True( d.WriteCell( 3, 0 ) ); // zero over nothing: no change
		Assert.Equal( 2, d.ChangedCellRanges.Count );
	}

	[Fact]
	public void DigitalScreenClkOffStopsPixelWrites()
	{
		var (w, _) = Mk();
		var d = new WireDigitalScreen( w );
		Dev.Set( Dev.Drive( d, "Clk" ), 0.0 );
		Dev.Set( Dev.Drive( d, "PixelG" ), 5.0 );
		Assert.Equal( 0.0, d.ReadCell( 0 ) );
		var fill = Dev.Drive( d, "FillColor" );
		d.WriteCell( 0, 5 );
		Dev.Set( fill, 1.0 ); // writes register 1048574: the pixels clear
		Assert.Equal( 0.0, d.ReadCell( 0 ) );
		Assert.Equal( 1.0, d.ReadCell( 1048574 ) );
	}

	[Fact]
	public void DigitalScreenHardwareClearKeepsRegisters()
	{
		var (w, _) = Mk();
		var d = new WireDigitalScreen( w );
		d.WriteCell( 0, 5 );
		d.WriteCell( 1048574, 1 );
		Assert.Equal( 0.0, d.ReadCell( 0 ) );
		Assert.Equal( 1.0, d.ReadCell( 1048574 ) );
		Assert.Equal( 32.0, d.ReadCell( 1048573 ) );
		Assert.Equal( new[] { (1048569.0, 1.0), (1048572.0, 2.0), (1048574.0, 2.0) }, d.ChangedCellRanges.Select( r => (r.Start, r.Length) ).ToArray() );
	}

	[Fact]
	public void DigitalScreenClearRowAndColumn()
	{
		var (w, _) = Mk();
		var d = new WireDigitalScreen( w );
		d.WriteCell( 40, 7 );
		d.WriteCell( 33, 7 ); // column 1 of row 1 (width 32)
		d.WriteCell( 1048570, 1 ); // clear row 1: cells 32..63
		Assert.Equal( 0.0, d.ReadCell( 40 ) );
		Assert.Equal( 0.0, d.ReadCell( 33 ) );
		d.WriteCell( 3, 4 );
		d.WriteCell( 35, 4 );
		d.WriteCell( 1048571, 3 ); // clear column 3
		Assert.Equal( 0.0, d.ReadCell( 3 ) );
		Assert.Equal( 0.0, d.ReadCell( 35 ) );
		d.WriteCell( 1048569, 99 );
		Assert.Equal( 9.0, d.ReadCell( 1048569 ) ); // colour mode clamps to 9
		d.WriteCell( 1048573, 9999 );
		Assert.Equal( 512.0, d.ScreenWidth );
		d.WriteCell( 1048569, 1 ); // R G B mode: a row is 3 cells per pixel
		d.WriteCell( 100, 3 );
		d.WriteCell( 1048570, 0 );
		Assert.Equal( 0.0, d.ReadCell( 100 ) ); // 512 wide * 3 = 1536 cells cleared
		Dev.Set( Dev.Drive( d, "ClearRow" ), 100.0 ); // input clamps to 31, then the register clamps to height-1
		Assert.Equal( 31.0, d.ReadCell( 1048570 ) );
	}

	[Fact]
	public void DigitalScreenFlushSendsTheChangedRange()
	{
		var (w, _) = Mk();
		var d = new WireDigitalScreen( w );
		d.WriteCell( 0, 258 );
		Dev.Tick( w );
		var p = Assert.Single( d.Sent );
		Assert.Equal( 1, p.PixelFormat );
		// range length 1 (3 bytes), start 0 (3 bytes), 258 as 3 pixel bytes (2,1,0), terminator
		Assert.Equal( new byte[] { 1, 0, 0, 0, 0, 0, 2, 1, 0, 0, 0, 0 }, p.Data );
		Assert.Empty( d.ChangedCellRanges );
		Assert.Equal( 0.05, d.UpdateRate );
		Dev.Tick( w, 10 );
		Assert.Single( d.Sent ); // nothing changed
	}

	[Fact]
	public void DigitalScreenFlushIsCappedPerMessage()
	{
		var (w, _) = Mk();
		var d = new WireDigitalScreen( w );
		d.ApplySettings( new Dictionary<string, object> { ["ScreenWidth"] = 512.0, ["ScreenHeight"] = 512.0 } );
		d.FlushCache(); // drop the setup registers
		d.Sent.Clear();
		for ( int i = 0; i < 20000; i++ ) d.WriteCell( i, 1 );
		Assert.Single( d.ChangedCellRanges );
		d.FlushCache();
		// 32768 - 6 header bytes = 32762 left: 3 bytes per pixel, the loop runs until it is not positive: 10921 pixels
		Assert.Equal( 3 + 3 + 10921 * 3 + 3, d.Sent[0].Data.Length );
		Assert.Equal( new byte[] { 0xA9, 0x2A, 0 }, d.Sent[0].Data.Take( 3 ).ToArray() );
		var r = Assert.Single( d.ChangedCellRanges );
		Assert.Equal( (10921.0, 9079.0), (r.Start, r.Length) );
		Assert.Equal( 3.28, d.UpdateRate ); // round( 32772 / 10000, 2 )
		d.FlushCache();
		Assert.Empty( d.ChangedCellRanges );
		Assert.Equal( 6 + 9079 * 3 + 3, d.Sent[1].Data.Length );
	}

	// ---- console screen ----

	[Fact]
	public void ConsoleScreenWritesCharactersAtTheirCell()
	{
		var (w, _) = Mk();
		var c = new WireConsoleScreen( w );
		Assert.Equal( "gmod_wire_consolescreen", c.ClassName );
		Assert.Equal( 0.75, c.Memory[2022] ); // the stored register; reads answer the monitor ratio
		Dev.Set( Dev.Drive( c, "CharX" ), 2.0 );
		Dev.Set( Dev.Drive( c, "CharY" ), 1.0 );
		Dev.Set( Dev.Drive( c, "Char" ), 65.0 );
		Dev.Set( Dev.Drive( c, "CharParam" ), 999.0 );
		Assert.Equal( 65.0, c.ReadCell( 64 ) ); // (1*30+2)*2
		Assert.Equal( 999.0, c.ReadCell( 65 ) );
		var clk = Dev.Drive( c, "Clk" );
		Dev.Set( clk, 0.0 );
		Dev.Set( Dev.Drive( c, "Char" ), 66.0 );
		Assert.Equal( 65.0, c.ReadCell( 64 ) ); // Clk off
		Dev.Set( clk, 1.0 );
		Assert.Equal( 66.0, c.ReadCell( 64 ) );
		Dev.Set( Dev.Drive( c, "CharX" ), 30.0 );
		Dev.Set( Dev.Drive( c, "Char" ), 70.0 );
		Assert.Equal( 66.0, c.ReadCell( 64 ) ); // out of range column: no write
		Assert.Null( c.ReadCell( 2048 ) );
		Assert.False( c.WriteCell( -1, 0 ) );
	}

	[Fact]
	public void ConsoleScreenReportsTheMonitorRatio()
	{
		var (w, f) = Mk();
		var c = new WireConsoleScreen( w );
		Assert.Null( c.ReadCell( 2022 ) ); // no monitor entry for the empty model
		((FakeEntity)f.EntityOf( c )!).Model = "models/props_lab/monitor01b.mdl";
		Assert.Equal( (5.091 + 4.1) / (3.5 + 5.535), c.ReadCell( 2022 )!.Value, 9 );
		((FakeEntity)f.EntityOf( c )!).Model = "models/hunter/plates/plate1x1.mdl";
		Assert.Equal( 1.0, c.ReadCell( 2022 )!.Value, 9 );
	}

	[Fact]
	public void ConsoleScreenHardwareRegisters()
	{
		var (w, _) = Mk();
		var c = new WireConsoleScreen( w );
		c.WriteCell( 61, 9 );
		c.WriteCell( 2039, 1 ); // clear row 1: cells 60..119
		Assert.Equal( 0.0, c.ReadCell( 61 ) );
		c.WriteCell( 63, 5 );
		c.WriteCell( 1023, 5 );
		c.WriteCell( 2040, 3 ); // clear column 3: cells i*60+3
		Assert.Equal( 0.0, c.ReadCell( 63 ) );
		Assert.Equal( 0.0, c.ReadCell( 1023 ) );
		// shift rows down: row r takes row r+1, the last row clears
		c.WriteCell( 0, 9 );
		c.WriteCell( 60, 1 );
		c.WriteCell( 1020, 4 );
		c.WriteCell( 2038, 1 );
		Assert.Equal( 1.0, c.ReadCell( 0 ) );
		Assert.Equal( 0.0, c.ReadCell( 60 ) );
		Assert.Equal( 0.0, c.ReadCell( 1020 ) );
		// a negative value shifts up by its magnitude (abs is taken first)
		c.WriteCell( 2038, -1 );
		Assert.Equal( 0.0, c.ReadCell( 0 ) );
		Assert.Equal( 1.0, c.ReadCell( 60 ) );
		// shift cells right by two columns (two cells each)
		c.WriteCell( 0, 7 );
		c.WriteCell( 1, 8 );
		c.WriteCell( 2037, 2 );
		Assert.Equal( 7.0, c.ReadCell( 4 ) );
		Assert.Equal( 8.0, c.ReadCell( 5 ) );
		Assert.Equal( 0.0, c.ReadCell( 0 ) );
		Assert.Equal( 0.0, c.ReadCell( 3 ) );
		c.WriteCell( 2037, -2 );
		Assert.Equal( 7.0, c.ReadCell( 0 ) ); // shifted left again
		Assert.Equal( 0.0, c.ReadCell( 4 ) );
		// clear viewport column writes i*60+value for the cell range (Lua uses the cell index as row)
		c.WriteCell( 125, 8 );
		c.WriteCell( 2019, 5 );
		Assert.Equal( 0.0, c.ReadCell( 125 ) );
		// reset input clears the screen
		var reset = Dev.Drive( c, "Reset" );
		c.WriteCell( 10, 3 );
		Dev.Set( reset, 1.0 );
		Assert.Equal( 0.0, c.ReadCell( 10 ) );
	}

	[Fact]
	public void ConsoleScreenInteractiveAddsWidgetOutputs()
	{
		var (w, f) = Mk();
		var c = WithModel( w, f, new WireConsoleScreen( w ), "models/props_lab/keypad.mdl", new() { ["IsInteractive"] = 1.0 } );
		Assert.Equal( 10, c.Outputs!.Count );
		Assert.True( c.Outputs.ContainsKey( "Memory" ) );
		var a = new FakePlayer( 11, "Alice" );
		c.Use( a, null );
		Assert.Equal( "", c.OverlayText ); // only the interactive prop refreshes the overlay when prompted
		c.ReceiveAction( a, new double[] { 0, 0, 0, 0, 5 } );
		Assert.Equal( "In use by: Alice", c.OverlayText );
		Assert.Equal( 5.0, Dev.N( c, "5" ) );
	}

	// ---- character LCD ----

	[Fact]
	public void CharacterLcdSetupAppliesColoursAndLimits()
	{
		var (w, _) = Mk();
		var l = new WireCharacterLcd( w );
		Assert.Equal( "gmod_wire_characterlcd", l.ClassName );
		l.ApplySettings( new Dictionary<string, object>() );
		Assert.Equal( new double?[] { 148, 178, 15, 45, 91, 45, 1 }, new[] { 1003, 1004, 1005, 1006, 1007, 1008, 1023 }.Select( a => l.ReadCell( a ) ).ToArray() );
		l.ApplySettings( new Dictionary<string, object> { ["ScreenWidth"] = 32.0, ["ScreenHeight"] = 4.0 } );
		Assert.Equal( (32.0, 4.0), (l.ScreenWidth, l.ScreenHeight) );
		Assert.Equal( 32.0, l.Settings["ScreenWidth"] );
		l.ApplySettings( new Dictionary<string, object> { ["ScreenWidth"] = 60.0, ["ScreenHeight"] = 2.0 } );
		// 60 wide is over 1024/18: the size is refused but the register still stores the value
		Assert.Equal( 2.0, l.ScreenHeight );
		Assert.Equal( 32.0, l.ScreenWidth );
		Assert.Equal( 60.0, l.ReadCell( 1009 ) );
		Assert.Null( l.ReadCell( 1024 ) );
	}

	[Fact]
	public void CharacterLcdCursorWritesAndAdvances()
	{
		var (w, _) = Mk();
		var l = new WireCharacterLcd( w );
		var ch = Dev.Drive( l, "Char" ); // linking triggers the input with 0 once
		Dev.Set( Dev.Drive( l, "CharAddress" ), 3.0 ); // cursor register 1021
		Assert.Equal( 3.0, l.ReadCell( 1021 ) );
		Dev.Set( ch, 65.0 );
		Assert.Equal( 65.0, l.ReadCell( 3 ) );
		Assert.Equal( 4.0, l.ReadCell( 1021 ) ); // moves right
		Dev.Set( ch, 66.0 );
		Assert.Equal( 66.0, l.ReadCell( 4 ) );
		Assert.Equal( 5.0, l.ReadCell( 1021 ) );
		Dev.Set( Dev.Drive( l, "Clk" ), 1.0 ); // Clk writes Char to CharAddress
		Assert.Equal( 66.0, l.ReadCell( 3 ) );
		l.WriteCell( 1014, 1 ); // direction: left
		Dev.Set( ch, 70.0 );
		Assert.Equal( 70.0, l.ReadCell( 5 ) );
		Assert.Equal( 4.0, l.ReadCell( 1021 ) );
		Dev.Set( Dev.Drive( l, "Contrast" ), 0.5 );
		Assert.Equal( 0.5, l.ReadCell( 1016 ) );
	}

	[Fact]
	public void CharacterLcdScrollAndClear()
	{
		var (w, _) = Mk();
		var l = new WireCharacterLcd( w );
		var reset = Dev.Drive( l, "Reset" );
		l.WriteCell( 1, 9 );
		l.WriteCell( 1015, 1 ); // scroll mode, direction 0: shift left
		l.WriteCell( 1021, 31 );
		l.WriteCell( 1011, 77 );
		Assert.Equal( 9.0, l.ReadCell( 0 ) );
		Assert.Equal( 0.0, l.ReadCell( 1 ) );
		Assert.Equal( 77.0, l.ReadCell( 31 ) );
		Assert.Equal( 77.0, l.ReadCell( 1011 ) );
		// direction right: `for x = W-1, 1` never runs on a 16 wide screen, so only the first column of each row clears
		l.WriteCell( 1014, 1 );
		l.WriteCell( 0, 9 );
		l.WriteCell( 16, 4 );
		l.WriteCell( 5, 6 );
		l.WriteCell( 1021, 2 );
		l.WriteCell( 1011, 11 );
		Assert.Equal( 0.0, l.ReadCell( 0 ) );
		Assert.Equal( 0.0, l.ReadCell( 16 ) );
		Assert.Equal( 6.0, l.ReadCell( 5 ) );
		Assert.Equal( 11.0, l.ReadCell( 2 ) );
		l.WriteCell( 20, 5 );
		l.WriteCell( 1017, 1 ); // clear row 1
		Assert.Equal( 0.0, l.ReadCell( 20 ) );
		Assert.True( l.NeedRefresh );
		l.WriteCell( 5, 3 );
		Dev.Set( reset, 1.0 ); // clears the screen
		Assert.Equal( 0.0, l.ReadCell( 5 ) );
	}

	// ---- graphics tablet ----

	static TraceResult Aim( IGameEntity ent, double x, double y, double z, double fraction = 0.001 ) => new()
	{
		Entity = ent, Fraction = fraction, HitPos = new Vec3( x, y, z ), HitNormal = new Vec3( 0, 0, 1 ), Normal = new Vec3( 0, 0, -1 ), Hit = true
	};

	[Fact]
	public void GraphicsTabletOutputsTheAimedPositionOnTheScreenFace()
	{
		var (w, f) = Mk();
		var t = WithModel( w, f, new WireGraphicsTablet( w ), "models/hunter/plates/plate1x1.mdl" );
		Assert.Equal( "gmod_wire_graphics_tablet", t.ClassName );
		var self = f.EntityOf( t )!;
		var ply = new FakePlayer( 3, "Aimer" );
		f.Players.Add( ply );
		// monitor: offset (0,0,1.7), rot (0,90,0), RS = 46.55/1024, so the face spans 46.55 units; local x = world y, local y = -world x.
		ply.EyeTrace = Aim( self, 0, 11.6375, 1.7 );
		Dev.Tick( w, 12 );
		Assert.Equal( 0.75, Dev.N( t, "X" ), 4 );
		Assert.Equal( 0.5, Dev.N( t, "Y" ), 4 );
		Assert.Equal( 1.0, Dev.N( t, "OnScreen" ) );
		Assert.Equal( 0.0, Dev.N( t, "Use" ) );
		Assert.Equal( "X = 0.750000, Y = 0.500000, Use = 0, On Screen = 1\n", t.OverlayText );
		ply.EyeTrace = Aim( self, -11.6375, 0, 1.7 );
		ply.Keys.Add( 32 );
		Dev.Tick( w, 12 );
		Assert.Equal( 0.5, Dev.N( t, "X" ), 4 );
		Assert.Equal( 0.25, Dev.N( t, "Y" ), 4 );
		Assert.Equal( 1.0, Dev.N( t, "Use" ) );
		ply.EyeTrace = Aim( self, 0, 40, 1.7 ); // beyond the face: off screen, the use key still counts while aiming at the entity
		Dev.Tick( w, 12 );
		Assert.Equal( 0.0, Dev.N( t, "OnScreen" ) );
		Assert.Equal( 0.5, Dev.N( t, "X" ), 4 ); // outputs keep the last on-screen value
		Assert.Equal( 1.0, Dev.N( t, "Use" ) );
		ply.EyeTrace = Aim( self, 0, 11.6375, 1.7, 0.01 ); // 164 units away: too far
		Dev.Tick( w, 12 );
		Assert.Equal( 0.0, Dev.N( t, "Use" ) );
		Assert.Equal( 0.0, Dev.N( t, "OnScreen" ) );
	}

	[Fact]
	public void GraphicsTabletGraphModeCentresTheCursor()
	{
		var (w, f) = Mk();
		var t = WithModel( w, f, new WireGraphicsTablet( w ), "models/hunter/plates/plate1x1.mdl", new Dictionary<string, object> { ["gmode"] = 1.0 } );
		Assert.True( t.CursorMode );
		var ply = new FakePlayer( 3, "Aimer" );
		f.Players.Add( ply );
		ply.EyeTrace = Aim( f.EntityOf( t )!, 0, 11.6375, 1.7 );
		Dev.Tick( w, 12 );
		Assert.Equal( 0.5, Dev.N( t, "X" ), 4 ); // 0.75 * 2 - 1
		Assert.Equal( 0.0, Dev.N( t, "Y" ), 4 );
	}

	[Fact]
	public void GraphicsTabletIgnoresOtherEntities()
	{
		var (w, f) = Mk();
		var t = WithModel( w, f, new WireGraphicsTablet( w ), "models/hunter/plates/plate1x1.mdl" );
		var other = new FakeEntity( 99, "prop_physics" );
		var ply = new FakePlayer( 3, "Aimer" );
		f.Players.Add( ply );
		ply.EyeTrace = Aim( other, 0, 11.6375, 1.7 );
		ply.Keys.Add( 1 );
		Dev.Tick( w, 12 );
		Assert.Equal( 0.0, Dev.N( t, "OnScreen" ) );
		Assert.Equal( 0.0, Dev.N( t, "Use" ) );
	}
}
