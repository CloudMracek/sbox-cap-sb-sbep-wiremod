using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>One wire_digitalscreen net message: the pixel format and the (uncompressed) change data; Target null is a broadcast.</summary>
public sealed record DigitalScreenPacket( int PixelFormat, byte[] Data, IGamePlayer? Target );

/// <summary>gmod_wire_digitalscreen: a hi-speed memory of pixels (32x32 .. 512x512) whose changes are streamed to the clients in ranges.</summary>
public class WireDigitalScreen : InteractiveDevice, Wire.Gates.IWireMemory
{
	public override string ClassName => "gmod_wire_digitalscreen";
	public override string PrintName => "Wire Digital Screen";
	public override string WireDebugName => "DigitalScreen";
	protected override string[] LeadingOutputs => new[] { "Memory" };

	public sealed class Range { public double Start, Length; }

	public readonly Dictionary<double, double> Memory = new();
	public double PixelX, PixelY, PixelG, ScreenWidth = 32, ScreenHeight = 32, NumOfWrites, UpdateRate = 0.1;
	public List<Range> ChangedCellRanges = new();
	int changedStep = 1;
	double? deltaStep, deltaN;
	/// <summary>Everything FlushCache sent so far; hosts forward it with <see cref="PacketSent"/>.</summary>
	public event Action<DigitalScreenPacket>? PacketSent;
	public readonly List<DigitalScreenPacket> Sent = new();

	const double DefaultMaxBandwidth = 10000, DefaultMaxGlobalBandwidth = 20000;
	static readonly int[] PixelBits = { 3, 1, 3, 4, 1 };

	HashSet<WireDigitalScreen> Sending
	{
		get
		{
			if ( !World.Globals.TryGetValue( "digitalscreen.bandwidth", out var o ) ) World.Globals["digitalscreen.bandwidth"] = o = new HashSet<WireDigitalScreen>();
			return (HashSet<WireDigitalScreen>)o;
		}
	}
	double maxBandwidth = DefaultMaxBandwidth;

	public WireDigitalScreen( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "PixelX", "PixelY", "PixelG", "Clk", "FillColor", "ClearRow", "ClearCol" } );
		WireLib.CreateOutputs( this, new[] { "Memory" } );
		Memory[1048569] = 0;
		Memory[1048572] = 32;
		Memory[1048573] = 32;
		Memory[1048575] = 1;
	}

	public void Setup( double? screenWidth, double? screenHeight, bool isInteractive )
	{
		WriteCell( 1048572, screenHeight ?? 32 );
		WriteCell( 1048573, screenWidth ?? 32 );
		IsInteractive = ModelIsInteractive && isInteractive;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		CheckModel();
		Setup( s.ContainsKey( "ScreenWidth" ) ? Num( s, "ScreenWidth", 32 ) : null, s.ContainsKey( "ScreenHeight" ) ? Num( s, "ScreenHeight", 32 ) : null, Flag( s, "IsInteractive", false ) );
	}

	public override Dictionary<string, object> Settings => new() { ["ScreenWidth"] = ScreenWidth, ["ScreenHeight"] = ScreenHeight, ["IsInteractive"] = IsInteractive ? 1.0 : 0.0 };

	double Mem( double a ) => Memory.TryGetValue( a, out var v ) ? v : 0;

	void SendPixel()
	{
		if ( Mem( 1048575 ) == 0 ) return;
		if ( PixelX < 0 || PixelY < 0 || PixelX >= ScreenWidth || PixelY >= ScreenHeight ) return;
		WriteCell( PixelY * ScreenWidth + PixelX, PixelG );
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		if ( address < 0 ) return null;
		if ( address >= 1048577 ) return null;
		return Mem( address );
	}

	void MarkCellChanged( double address )
	{
		NumOfWrites++;
		Range? last = ChangedCellRanges.Count > 0 ? ChangedCellRanges[^1] : null;
		if ( last != null )
		{
			if ( address == last.Start + last.Length ) last.Length++;
			else if ( address == last.Start - 1 ) { last.Start--; last.Length++; }
			else if ( address < last.Start - 1 || address > last.Start + last.Length ) last = null;
		}
		if ( last == null ) ChangedCellRanges.Add( new Range { Start = address, Length = 1 } );
	}

	void ClearPixel( double i )
	{
		if ( Mem( 1048569 ) == 1 )
		{
			i *= 3;
			Memory[i] = 0; Memory[i + 1] = 0; Memory[i + 2] = 0;
			MarkCellChanged( i ); MarkCellChanged( i + 1 ); MarkCellChanged( i + 2 );
			return;
		}
		Memory[i] = 0;
		MarkCellChanged( i );
	}

	void ClearCellRange( double start, double length )
	{
		for ( double i = start; i <= start + length - 1; i++ ) { Memory[i] = 0; MarkCellChanged( i ); }
	}

	public override bool WriteCell( double address, double value )
	{
		address = Math.Floor( address );
		value = Math.Floor( value );
		if ( address < 0 ) return false;
		if ( address >= 1048577 ) return false;

		if ( address < 1048500 )
		{
			if ( (Memory.TryGetValue( address, out var cur ) && cur == value) || (value == 0 && !Memory.ContainsKey( address )) ) return true;
		}
		else if ( address == 1048569 ) value = Math.Clamp( value, 0, 9 );
		else if ( address == 1048570 )
		{
			var row = Math.Clamp( value, 0, ScreenHeight - 1 );
			if ( Mem( 1048569 ) == 1 ) ClearCellRange( row * ScreenWidth * 3, ScreenWidth * 3 );
			else ClearCellRange( row * ScreenWidth, ScreenWidth );
		}
		else if ( address == 1048571 )
		{
			var col = Math.Clamp( value, 0, ScreenWidth - 1 );
			for ( double i = col; i <= col + ScreenWidth * (ScreenHeight - 1); i += ScreenWidth ) ClearPixel( i );
		}
		else if ( address == 1048572 ) ScreenHeight = Math.Clamp( value, 1, 512 );
		else if ( address == 1048573 ) ScreenWidth = Math.Clamp( value, 1, 512 );
		else if ( address == 1048574 )
		{
			ChangedCellRanges = new();
			changedStep = 1;
			var mem = new Dictionary<double, double>();
			for ( double a = 1048500; a <= 1048575; a++ )
				if ( Memory.TryGetValue( a, out var v ) ) { mem[a] = v; MarkCellChanged( a ); }
			Memory.Clear();
			foreach ( var (k, v) in mem ) Memory[k] = v;
		}

		Memory[address] = value;
		MarkCellChanged( address );
		return true;
	}

	static void NumberToBytes( List<byte> t, double number, int bytes )
	{
		for ( int j = 0; j < bytes; j++ )
		{
			t.Add( (byte)Lua.Mod( number, 256 ) );
			number = Math.Floor( number / 256 );
		}
	}

	double BuildData( List<byte> data, int pixelBits, Range range, double bytesRemaining )
	{
		if ( bytesRemaining < 15 ) return 0;
		int lengthIndex = data.Count;
		data.Add( 0 ); data.Add( 0 ); data.Add( 0 ); // the length, filled in below
		NumberToBytes( data, range.Start, 3 );
		bytesRemaining -= 6;
		double i = range.Start, iend = range.Start + range.Length;
		while ( i < iend && bytesRemaining > 0 )
		{
			if ( i >= 1048500 ) { NumberToBytes( data, Mem( i ), 2 ); bytesRemaining -= 2; }
			else { NumberToBytes( data, Mem( i ), pixelBits ); bytesRemaining -= pixelBits; }
			i++;
		}
		var len = new List<byte>();
		NumberToBytes( len, i - range.Start, 3 );
		for ( int k = 0; k < 3; k++ ) data[lengthIndex + k] = len[k];
		range.Length = iend - i;
		range.Start = i;
		return bytesRemaining;
	}

	/// <summary>Wire.Gmod.math.Round(num, 2) of GMod: floor( num * 100 + 0.5 ) / 100.</summary>
	static double Round2( double v ) => Math.Floor( v * 100 + 0.5 ) / 100;

	void CalcGlobalBandwidth()
	{
		double n = Sending.Count;
		n += Math.Max( 0, (World.Game?.GetAllPlayers().Count ?? 0) - 2 ) / 4.0;
		n *= 2;
		maxBandwidth = Math.Max( 100, Round2( Math.Min( DefaultMaxBandwidth, DefaultMaxGlobalBandwidth / n ) ) );
	}

	public void FlushCache( IGamePlayer? ply = null )
	{
		if ( ChangedCellRanges.Count == 0 )
		{
			Sending.Remove( this );
			return;
		}

		int pixelFormat = (int)Math.Floor( Mem( 1048569 ) ) + 1;
		if ( pixelFormat < 1 || pixelFormat > PixelBits.Length ) pixelFormat = 1;
		int pixelBit = PixelBits[pixelFormat - 1];
		double bytesRemaining = 32768;
		var data = new List<byte>();

		Range? range = changedStep <= ChangedCellRanges.Count ? ChangedCellRanges[changedStep - 1] : null;
		while ( range != null && bytesRemaining > 0 )
		{
			bytesRemaining = BuildData( data, pixelBit, range, bytesRemaining );
			if ( range.Length == 0 )
			{
				changedStep++;
				range = changedStep <= ChangedCellRanges.Count ? ChangedCellRanges[changedStep - 1] : null;
			}
		}

		int n = ChangedCellRanges.Count;
		deltaStep = (deltaStep ?? 0) * 0.5 + changedStep * 0.5;
		deltaN = (deltaN ?? 0) * 0.5 + n * 0.5;
		if ( changedStep > n || (n > ScreenWidth * ScreenHeight && deltaStep * 4 < deltaN) )
		{
			ChangedCellRanges = new();
			changedStep = 1;
		}

		NumberToBytes( data, 0, 3 );
		var packet = new DigitalScreenPacket( pixelFormat, data.ToArray(), ply );
		Sent.Add( packet );
		PacketSent?.Invoke( packet );

		Sending.Add( this );
		CalcGlobalBandwidth();
		// util.Compress shrinks the data; the uncompressed length is used here, so the rate is an upper bound.
		UpdateRate = Round2( Math.Max( data.Count / maxBandwidth, 0.05 ) );
	}

	/// <summary>Resend everything to a newly joined player.</summary>
	public void Retransmit( IGamePlayer? ply )
	{
		FlushCache();
		MarkCellChanged( 1048569 );
		MarkCellChanged( 1048572 );
		MarkCellChanged( 1048573 );
		MarkCellChanged( 1048575 );
		FlushCache( ply );
		for ( double addr = 0; addr <= ScreenWidth * ScreenHeight; addr++ )
			if ( Memory.ContainsKey( addr ) ) MarkCellChanged( addr );
		MarkCellChanged( 1048575 );
		FlushCache( ply );
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		FlushCache();
		NextThink( World.CurTime + UpdateRate );
		return true;
	}

	protected override void OnRemove()
	{
		base.OnRemove();
		Sending.Remove( this );
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		switch ( iname )
		{
			case "PixelX": PixelX = Math.Floor( v ); SendPixel(); break;
			case "PixelY": PixelY = Math.Floor( v ); SendPixel(); break;
			case "PixelG": PixelG = Math.Floor( v ); SendPixel(); break;
			case "Clk": WriteCell( 1048575, v ); SendPixel(); break;
			case "FillColor": WriteCell( 1048574, v ); break;
			case "ClearCol": WriteCell( 1048571, Math.Clamp( v, 0, 31 ) ); break;
			case "ClearRow": WriteCell( 1048570, Math.Clamp( v, 0, 31 ) ); break;
		}
	}
}

/// <summary>gmod_wire_consolescreen: 30x18 character cells (character + colour pairs) with hardware scroll/clear registers.</summary>
public class WireConsoleScreen : InteractiveDevice
{
	public override string ClassName => "gmod_wire_consolescreen";
	public override string PrintName => "Wire Console Screen";
	public override string WireDebugName => "ConsoleScreen";
	protected override string[] LeadingOutputs => new[] { "Memory" };

	public readonly Dictionary<double, double> Memory = new();
	public double CharX, CharY, Char, CharParam;

	public WireConsoleScreen( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "CharX", "CharY", "Char (ASCII/Unicode)", "CharParam (RGBrgb; White=999)", "Clk", "Reset" } );
		WireLib.CreateOutputs( this, new[] { "Memory" } );
		for ( int i = 0; i <= 2047; i++ ) Memory[i] = 0;
		Memory[2020] = 0; Memory[2021] = 0;
		Memory[2022] = 3.0 / 4;
		Memory[2023] = 0; Memory[2024] = 0;
		Memory[2025] = 1; Memory[2026] = 1; Memory[2027] = 1; Memory[2028] = 1; Memory[2029] = 1; Memory[2030] = 1;
		Memory[2031] = 0; Memory[2032] = 29; Memory[2033] = 0; Memory[2034] = 17;
		Memory[2035] = 0; Memory[2036] = 0;
		Memory[2042] = 0; Memory[2043] = 0.5; Memory[2044] = 0.25; Memory[2045] = 0; Memory[2046] = 0;
		Memory[2047] = 1; // CLK
	}

	public void Setup( bool isInteractive ) => IsInteractive = ModelIsInteractive && isInteractive;

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		CheckModel();
		Setup( Flag( s, "IsInteractive", false ) );
	}

	public override Dictionary<string, object> Settings => new() { ["IsInteractive"] = IsInteractive ? 1.0 : 0.0 };

	double? M( double a ) => Memory.TryGetValue( a, out var v ) ? v : null;
	void Set( double a, double? v ) { if ( v is { } x ) Memory[a] = x; else Memory.Remove( a ); }
	double P( double a ) => M( a ) ?? 0;

	void SendPixel()
	{
		if ( P( 2047 ) != 0 && CharX >= 0 && CharX < 30 && CharY >= 0 && CharY < 18 )
		{
			double pixelno = Math.Floor( CharY ) * 30 + Math.Floor( CharX );
			WriteCell( pixelno * 2, Char );
			WriteCell( pixelno * 2 + 1, CharParam );
		}
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		if ( address < 0 ) return null;
		if ( address >= 2048 ) return null;
		if ( address == 2022 ) return WireMonitors.RatioX( GameEntity?.GetModel() ?? "" );
		return M( address );
	}

	public override bool WriteCell( double address, double value )
	{
		address = Math.Floor( address );
		if ( address < 0 ) return false;
		if ( address >= 2048 ) return false;
		if ( address < 2000 )
		{
			if ( M( address ) == value ) return true;
		}
		else ClientWriteCell( address, value );
		Memory[address] = value;
		return true;
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		NextThink( World.CurTime + 0.1 );
		return true;
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		switch ( iname )
		{
			case "CharX": CharX = v; SendPixel(); break;
			case "CharY": CharY = v; SendPixel(); break;
			case "Char": Char = v; SendPixel(); break;
			case "CharParam": CharParam = v; SendPixel(); break;
			case "Clk": WriteCell( 2047, v ); SendPixel(); break;
			case "Reset": WriteCell( 2041, 0 ); WriteCell( 2046, 0 ); WriteCell( 2042, 0 ); break;
		}
	}

	/// <summary>The hardware registers 2019 and 2037..2041 act on the text area when written.</summary>
	void ClientWriteCell( double address, double value )
	{
		if ( address == 2019 ) // clear viewport column
		{
			double low = Math.Floor( Math.Clamp( P( 2033 ), 0, 17 ) ), high = Math.Floor( Math.Clamp( P( 2034 ), 0, 17 ) );
			double lowc = Math.Floor( Math.Clamp( P( 2031 ), 0, 29 ) ), highc = Math.Floor( Math.Clamp( P( 2032 ), 0, 29 ) );
			for ( double j = low; j <= high; j++ )
				for ( double i = 2 * lowc; i <= 2 * highc + 1; i++ ) Memory[i * 60 + value] = 0;
		}
		else if ( address == 2037 ) // shift cells
		{
			double delta = Math.Floor( Math.Clamp( Math.Abs( value ), -30, 30 ) );
			double low = Math.Floor( Math.Clamp( P( 2033 ), 0, 17 ) ), high = Math.Floor( Math.Clamp( P( 2034 ), 0, 17 ) );
			double lowc = Math.Floor( Math.Clamp( P( 2031 ), 0, 29 ) ), highc = Math.Floor( Math.Clamp( P( 2032 ), 0, 29 ) );
			if ( value > 0 )
			{
				for ( double j = low; j <= high; j++ )
					for ( double i = highc; i >= lowc + delta; i-- )
					{
						Set( j * 60 + i * 2, M( j * 60 + i * 2 - delta * 2 ) );
						Set( j * 60 + i * 2 + 1, M( j * 60 + i * 2 + 1 - delta * 2 ) );
					}
				for ( double j = low; j <= high; j++ )
					for ( double i = lowc; i <= lowc + delta - 1; i++ ) { Memory[j * 60 + i * 2] = 0; Memory[j * 60 + i * 2 + 1] = 0; }
			}
			else
			{
				for ( double j = low; j <= high; j++ )
					for ( double i = lowc; i <= highc - delta; i++ )
					{
						Set( j * 60 + i * 2, M( j * 60 + i * 2 + delta * 2 ) );
						Set( j * 60 + i * 2 + 1, M( j * 60 + i * 2 + 1 + delta * 2 ) );
					}
				for ( double j = low; j <= high; j++ )
					for ( double i = highc - delta + 1; i <= highc; i++ ) { Memory[j * 60 + i * 2] = 0; Memory[j * 60 + i * 2 + 1] = 0; }
			}
		}
		else if ( address == 2038 ) // shift rows
		{
			double delta = Math.Floor( Math.Clamp( Math.Abs( value ), -30, 30 ) );
			double low = Math.Floor( Math.Clamp( P( 2033 ), 0, 17 ) ), high = Math.Floor( Math.Clamp( P( 2034 ), 0, 17 ) );
			double lowc = Math.Floor( Math.Clamp( P( 2031 ), 0, 29 ) ), highc = Math.Floor( Math.Clamp( P( 2032 ), 0, 29 ) );
			if ( value > 0 )
			{
				for ( double j = low; j <= high - delta; j++ )
					for ( double i = 2 * lowc; i <= 2 * highc + 1; i++ ) Set( j * 60 + i, M( (j + delta) * 60 + i ) );
				for ( double j = high - delta + 1; j <= high; j++ )
					for ( double i = 2 * lowc; i <= 2 * highc + 1; i++ ) Memory[j * 60 + i] = 0;
			}
			else
			{
				for ( double j = high; j >= low + delta; j-- )
					for ( double i = 2 * lowc; i <= 2 * highc + 1; i++ ) Set( j * 60 + i, M( (j - delta) * 60 + i ) );
				for ( double j = low; j <= low + delta - 1; j++ )
					for ( double i = 2 * lowc; i <= 2 * highc + 1; i++ ) Memory[j * 60 + i] = 0;
			}
		}
		else if ( address == 2039 ) for ( int i = 0; i <= 59; i++ ) Memory[value * 60 + i] = 0; // clear row
		else if ( address == 2040 ) for ( int i = 0; i <= 17; i++ ) Memory[i * 60 + value] = 0; // clear column
		else if ( address == 2041 ) for ( int i = 0; i <= 18 * 30 * 2 - 1; i++ ) Memory[i] = 0; // clear screen
	}
}

/// <summary>gmod_wire_characterlcd: a small character LCD (default 16x2) with cursor, scrolling and colour registers.</summary>
public class WireCharacterLcd : InteractiveDevice
{
	public override string ClassName => "gmod_wire_characterlcd";
	public override string PrintName => "Wire Character LCD";
	public override string WireDebugName => "CharacterLcdScreen";
	protected override string[] LeadingOutputs => new[] { "Memory" };

	public readonly Dictionary<double, double> Memory = new();
	public double CharAddress, Char, CharParam, ScreenWidth = 16, ScreenHeight = 2;
	double? contrast;
	/// <summary>self.NeedRefresh: set by the clear registers for the client.</summary>
	public bool NeedRefresh;

	public WireCharacterLcd( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "CharAddress", "Char (ASCII/Unicode)", "Contrast", "Clk", "Reset" } );
		WireLib.CreateOutputs( this, new[] { "Memory" } );
		for ( int i = 0; i <= 1023; i++ ) Memory[i] = 0;
		Memory[1009] = 16; Memory[1010] = 2;
		Memory[1012] = 0; Memory[1013] = 0; Memory[1014] = 0; Memory[1015] = 0;
		Memory[1016] = 1; Memory[1017] = 0; Memory[1018] = 0;
		Memory[1019] = 0.5; Memory[1020] = 0.25; Memory[1021] = 0;
		Memory[1022] = 1; Memory[1023] = 1;
	}

	/// <summary>Setup( ScreenWidth, ScreenHeight, bgred, bggreen, bgblue, fgred, fggreen, fgblue, IsInteractive ): nil or non-numbers fall back to the default.</summary>
	public void Setup( double? screenWidth, double? screenHeight, double? bgred, double? bggreen, double? bgblue, double? fgred, double? fggreen, double? fgblue, bool isInteractive )
	{
		WriteCell( 1010, screenHeight ?? 2 );
		WriteCell( 1009, screenWidth ?? 16 );
		WriteCell( 1008, fgblue ?? 45 );
		WriteCell( 1007, fggreen ?? 91 );
		WriteCell( 1006, fgred ?? 45 );
		WriteCell( 1005, bgblue ?? 15 );
		WriteCell( 1004, bggreen ?? 178 );
		WriteCell( 1003, bgred ?? 148 );
		WriteCell( 1023, 1 );
		IsInteractive = ModelIsInteractive && isInteractive;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		CheckModel();
		double? N( string k ) => s.TryGetValue( k, out var v ) ? v switch { double d => d, int i => i, string str => Lua.ToNumber( str ), _ => null } : null;
		Setup( N( "ScreenWidth" ), N( "ScreenHeight" ), N( "bgred" ), N( "bggreen" ), N( "bgblue" ), N( "fgred" ), N( "fggreen" ), N( "fgblue" ), Flag( s, "IsInteractive", false ) );
	}

	public override Dictionary<string, object> Settings => new()
	{
		["ScreenWidth"] = ScreenWidth, ["ScreenHeight"] = ScreenHeight,
		["bgred"] = P( 1003 ), ["bggreen"] = P( 1004 ), ["bgblue"] = P( 1005 ),
		["fgred"] = P( 1006 ), ["fggreen"] = P( 1007 ), ["fgblue"] = P( 1008 ),
		["IsInteractive"] = IsInteractive ? 1.0 : 0.0,
	};

	double? M( double a ) => Memory.TryGetValue( a, out var v ) ? v : null;
	void Set( double a, double? v ) { if ( v is { } x ) Memory[a] = x; else Memory.Remove( a ); }
	double P( double a ) => M( a ) ?? 0;

	void SendPixel()
	{
		if ( P( 1023 ) != 0 && CharAddress >= 0 && CharAddress < ScreenWidth * ScreenHeight )
			WriteCell( Math.Floor( CharAddress ), Char );
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		if ( address < 0 ) return null;
		if ( address >= 1024 ) return null;
		return M( address );
	}

	public override bool WriteCell( double address, double value )
	{
		address = Math.Floor( address );
		if ( address < 0 ) return false;
		if ( address >= 1024 ) return false;
		if ( address < 1003 )
		{
			if ( M( address ) == value ) return true;
		}
		else
		{
			if ( address == 1009 && value * ScreenHeight < 1003 && value * 18 <= 1024 ) ScreenWidth = value;
			if ( address == 1010 && value * ScreenWidth < 1003 && value * 24 <= 1024 ) ScreenHeight = value;
			ClientWriteCell( address, value );
		}
		Memory[address] = value;
		return true;
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		NextThink( World.CurTime + 0.1 );
		return true;
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		switch ( iname )
		{
			case "CharAddress": CharAddress = v; WriteCell( 1021, v ); break;
			case "Char": Char = v; WriteCell( 1011, v ); break;
			case "Contrast": contrast = v; WriteCell( 1016, v ); break;
			case "Clk": WriteCell( 1023, v ); SendPixel(); break;
			case "Reset": WriteCell( 1018, 0 ); break;
		}
	}

	/// <summary>Lua's `for x = W-1, 1 do` has no negative step, so it only runs for a width of 2 or less.</summary>
	void ShiftScreenRight()
	{
		for ( double y = 0; y <= ScreenHeight - 1; y++ )
		{
			for ( double x = ScreenWidth - 1; x <= 1; x++ ) Set( x + y * ScreenWidth, M( x + y * ScreenWidth - 1 ) );
			Memory[y * ScreenWidth] = 0;
		}
	}

	void ShiftScreenLeft()
	{
		for ( double y = 0; y <= ScreenHeight - 1; y++ )
		{
			for ( double x = 0; x <= ScreenWidth - 2; x++ ) Set( x + y * ScreenWidth, M( x + y * ScreenWidth + 1 ) );
			Memory[y * ScreenWidth + ScreenWidth - 1] = 0;
		}
	}

	void ClientWriteCell( double address, double value )
	{
		// A refused size is a return from this helper only; WriteCell stores the value regardless.
		if ( address == 1009 && (value * P( 1010 ) > 1003 || value * 18 > 1024) ) return;
		if ( address == 1010 && (value * P( 1009 ) > 1003 || value * 24 > 1024) ) return;
		if ( address == 1011 )
		{
			if ( P( 1015 ) >= 1 )
			{
				if ( P( 1014 ) >= 1 ) ShiftScreenRight(); else ShiftScreenLeft();
				Memory[P( 1021 )] = value;
			}
			else
			{
				Memory[P( 1021 )] = value;
				if ( P( 1014 ) >= 1 ) Memory[1021] = Math.Max( 0, P( 1021 ) - 1 );
				else Memory[1021] = Math.Min( 1023, P( 1021 ) + 1 );
			}
		}
		if ( address == 1017 )
		{
			for ( double i = 0; i <= ScreenWidth - 1; i++ ) Memory[value * ScreenWidth + i] = 0;
			NeedRefresh = true;
		}
		if ( address == 1018 )
		{
			for ( double i = 0; i <= ScreenWidth * ScreenHeight - 1; i++ ) Memory[i] = 0;
			NeedRefresh = true;
		}
	}
}
