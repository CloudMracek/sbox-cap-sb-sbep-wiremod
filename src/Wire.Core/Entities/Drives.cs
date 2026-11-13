using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Wire.Entities;

/// <summary>gmod_wire_hdd: a flash drive persisted per owner and drive id, in blocks cached in memory and written back from Think.</summary>
public class WireHdd : WireDevice
{
	public override string ClassName => "gmod_wire_hdd";
	public override string PrintName => "Wire Flash EEPROM";
	public override string WireDebugName => "WireHDD";

	double clk, aWrite, aRead, data, outv;
	public double FlashType, BlockSize = 16, DriveID, DriveCap, MaxAddress;
	double? prevDriveID;
	readonly Dictionary<double, Dictionary<int, double>> cache = new();
	readonly List<double> cacheUpdated = new();
	string ownerSteamID = "SINGLEPLAYER";

	public WireHdd( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Data", "Capacity", "DriveID" } );
		WireLib.CreateInputs( this, new[] { "Clk", "AddrRead", "AddrWrite", "Data" } );
		NextThink( w.CurTime + 1.0 );
	}

	IGameWorld Game => World.GameOrEmpty;

	public void Setup( double driveId, double driveCap )
	{
		DriveID = driveId;
		DriveCap = driveCap;
		UpdateCap();
		ShowOverlay();
		Out( "DriveID", DriveID );
	}

	void ShowOverlay()
		=> SetOverlayText( T( DriveCap ) + "kb\nWriteAddr:" + T( aWrite ) + "  Data:" + T( data ) + "  Clock:" + T( clk ) + "\nReadAddr:" + T( aRead ) + " = " + T( outv ) );

	string StructName( string name ) => "WireFlash/" + ownerSteamID + "/HDD" + T( DriveID ) + "/" + name + ".txt";
	string StructName( double block ) => StructName( T( block ) );

	void GetCap()
	{
		if ( Game.FileExists( StructName( "drive" ) ) )
		{
			var formatData = Game.FileRead( StructName( "drive" ) ) ?? "";
			if ( Lua.ToNumber( formatData ) is { } n )
			{
				DriveCap = n;
				FlashType = 0;
				BlockSize = 16;
				MaxAddress = DriveCap * 1024;
			}
			else
			{
				var info = formatData.Split( '\n' );
				if ( info[0] == "FLASH1" )
				{
					DriveCap = info.Length > 1 ? Lua.ToNumber( info[1] ) ?? 0 : 0;
					MaxAddress = (info.Length > 2 ? Lua.ToNumber( info[2] ) : null) ?? DriveCap * 1024;
					FlashType = 1;
					BlockSize = 32;
				}
				else Game.FileWrite( StructName( "drive" ), "FLASH1\n" + T( DriveCap ) + "\n" + T( MaxAddress ) );
			}
		}
		else
		{
			Game.FileWrite( StructName( "drive" ), "FLASH1\n" + T( DriveCap ) + "\n" + T( MaxAddress ) );
			FlashType = 1;
			BlockSize = 32;
			MaxAddress = 0;
		}
		if ( !Game.SinglePlayer() && DriveCap > 256 ) DriveCap = 256;
		Out( "Capacity", DriveCap );
	}

	void UpdateCap()
	{
		if ( !Game.SinglePlayer() && DriveCap > 256 ) DriveCap = 256;
		if ( FlashType == 0 ) Game.FileWrite( StructName( "drive" ), T( DriveCap ) );
		else Game.FileWrite( StructName( "drive" ), "FLASH1\n" + T( DriveCap ) + "\n" + T( MaxAddress ) );
		GetCap();
	}

	Dictionary<int, double> GetFloatTable( string text )
	{
		var tbl = new Dictionary<int, double>();
		int ptr = 0;
		while ( text.Length > 0 )
		{
			var value = Lua.Sub( text, 1, 24 );
			text = Lua.Sub( text, 25 );
			if ( Lua.ToNumber( value ) is { } v ) tbl[ptr] = v;
			ptr++;
		}
		return tbl;
	}

	string MakeFloatTable( Dictionary<int, double> table )
	{
		var sb = new StringBuilder();
		for ( int i = 0; i < table.Count; i++ )
		{
			var f = Lua.Sub( T( table.TryGetValue( i, out var v ) ? v : 0 ), 1, 24 );
			sb.Append( f ).Append( ' ', 24 - f.Length );
		}
		return sb.ToString();
	}

	Dictionary<int, double> LoadBlock( double block )
	{
		var blockdata = GetFloatTable( Game.FileRead( StructName( block ) ) ?? "" );
		var b = new Dictionary<int, double>();
		for ( int i = 0; i < (int)BlockSize; i++ ) b[i] = blockdata.TryGetValue( i, out var v ) ? v : 0;
		return b;
	}

	Dictionary<int, double> ZeroBlock()
	{
		var b = new Dictionary<int, double>();
		for ( int i = 0; i < (int)BlockSize; i++ ) b[i] = 0;
		return b;
	}

	void MarkUpdated( double block ) { if ( !cacheUpdated.Contains( block ) ) cacheUpdated.Add( block ); }

	/// <summary>The drive accessor shared by both cell methods; false when the drive id or owner is unusable.</summary>
	bool Prepare()
	{
		if ( DriveID < 0 || (!Game.SinglePlayer() && DriveID >= 4) ) return false;
		if ( Ply is not { IsValid: true } player ) return false;
		var steamid = player.SteamID().Replace( ':', '_' );
		ownerSteamID = steamid != "UNKNOWN" ? steamid : "SINGLEPLAYER";
		if ( prevDriveID != DriveID ) { GetCap(); prevDriveID = DriveID; }
		return true;
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		if ( !Prepare() ) return null;
		if ( !(address < DriveCap * 1024 && address >= 0) ) return null;
		var block = Math.Floor( address / BlockSize );
		int ba = (int)Lua.Mod( address, BlockSize );
		if ( cache.TryGetValue( block, out var cb ) ) return cb.TryGetValue( ba, out var cv ) ? cv : 0;
		if ( !Game.FileExists( StructName( block ) ) )
		{
			cache[block] = ZeroBlock();
			MarkUpdated( block );
			return 0;
		}
		cache[block] = LoadBlock( block );
		return cache[block][ba];
	}

	public override bool WriteCell( double address, double value )
	{
		address = Math.Floor( address );
		if ( !Prepare() ) return false;
		if ( !(address < DriveCap * 1024 && address >= 0) ) return false;
		var block = Math.Floor( address / BlockSize );
		int ba = (int)Lua.Mod( address, BlockSize );
		if ( !cache.ContainsKey( block ) )
			cache[block] = Game.FileExists( StructName( block ) ) ? LoadBlock( block ) : ZeroBlock();
		MarkUpdated( block );
		cache[block][ba] = value;
		if ( address > MaxAddress ) MaxAddress = address;
		return true;
	}

	protected override void OnRemove()
	{
		foreach ( var k in cacheUpdated ) Game.FileWrite( StructName( k ), MakeFloatTable( cache[k] ) );
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		if ( cacheUpdated.Count > 0 )
		{
			var idx = cacheUpdated[0];
			cacheUpdated.RemoveAt( 0 );
			Game.FileWrite( StructName( idx ), MakeFloatTable( cache[idx] ) );
			UpdateCap();
		}
		NextThink( World.CurTime + 0.25 );
		return true;
	}

	void ReadBack()
	{
		if ( ReadCell( aRead ) is { } val ) { Out( "Data", val ); outv = val; }
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		if ( iname == "Clk" )
		{
			clk = v;
			if ( clk >= 1 )
			{
				WriteCell( aWrite, data );
				if ( aRead == aWrite ) ReadBack();
			}
		}
		else if ( iname == "AddrRead" )
		{
			aRead = v;
			ReadBack();
		}
		else if ( iname == "AddrWrite" )
		{
			aWrite = v;
			if ( clk >= 1 ) WriteCell( aWrite, data );
		}
		else if ( iname == "Data" )
		{
			data = v;
			if ( clk >= 1 )
			{
				WriteCell( aWrite, data );
				if ( aRead == aWrite ) ReadBack();
			}
		}
		ShowOverlay();
	}

	public override Dictionary<string, object> Settings => new() { ["DriveID"] = DriveID, ["DriveCap"] = DriveCap };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Num( s, "DriveID", 0 ), Num( s, "DriveCap", 0 ) );
}

/// <summary>gmod_wire_dhdd: a 256 KiB memory that can be filled from or output as an array, saved with the duplicate.</summary>
public class WireDhdd : WireDevice
{
	public override string ClassName => "gmod_wire_dhdd";
	public override string PrintName => "Wire Dupeable Hard Drive";
	public override string WireDebugName => "Dupeable HDD";

	/// <summary>self.Memory: sparse numeric keys; values are numbers (anything else reads as 0).</summary>
	public Dictionary<double, object> Memory = new();
	public double Size;
	public bool ROM, AllowWrite = true, WantsUpdate;

	public WireDhdd( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Memory [ARRAY]", "Size" } );
		WireLib.CreateInputs( this, new[] { "Data [ARRAY]", "Clear", "AllowWrite" } );
		SetOverlayText( "DHDD" );
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		if ( address < 0 || address >= 262144 ) return 0;
		address = Math.Floor( address );
		return Memory.TryGetValue( address, out var d ) && d is double n ? n : 0;
	}

	public override bool WriteCell( double address, double value )
	{
		if ( address < 0 || address >= 262144 ) return false;
		address = Math.Floor( address );
		if ( AllowWrite )
		{
			if ( value != 0 ) Memory[address] = value; else Memory.Remove( address );
			Size = Math.Max( Size, address + 1 );
		}
		WantsUpdate = true;
		return true;
	}

	/// <summary>table.maxn(Memory) over positive keys, plus one unless the table is empty of index 0 and positives.</summary>
	static double SizeOf( Dictionary<double, object> mem )
	{
		double size = 0;
		foreach ( var k in mem.Keys ) if ( k > size ) size = k;
		if ( size != 0 || mem.ContainsKey( 0 ) ) size++;
		return size;
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		if ( WantsUpdate ) { WantsUpdate = false; ShowOutputs(); }
		return false;
	}

	void ShowOutputs()
	{
		// The output carries the table itself; as a list it is the 1-based part (holes read 0).
		var list = new List<object>();
		double max = 0;
		foreach ( var k in Memory.Keys ) if ( k > max && k == Math.Floor( k ) ) max = k;
		for ( double i = 1; i <= max; i++ ) list.Add( Memory.TryGetValue( i, out var v ) ? v : 0.0 );
		Out( "Memory", list );
		Out( "Size", Size );
		SetOverlayText( (ROM ? "ROM" : "DHDD") + "\nSize: " + T( Size ) + " bytes" );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Data" )
		{
			if ( !AllowWrite ) return;
			var mem = new Dictionary<double, object>();
			if ( value is List<object> l ) for ( int i = 0; i < l.Count; i++ ) mem[i + 1] = l[i];
			Memory = mem;
			Size = SizeOf( mem );
			WantsUpdate = true;
		}
		else if ( name == "Clear" )
		{
			if ( (double)value != 0 ) { Memory = new(); Size = 0; WantsUpdate = true; }
		}
		else if ( name == "AllowWrite" ) AllowWrite = (double)value >= 1;
	}

	public override Dictionary<string, object> Settings => new();
}
