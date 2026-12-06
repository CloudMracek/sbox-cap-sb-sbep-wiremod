using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_hdd.lua, whole, in the order of the Lua file.

public class GmodWireHdd : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireHdd()
	{
		PrintName = "Wire Flash EEPROM";
		WireDebugName = "WireHDD";
	}

	// if CLIENT then return end -- No more client

	public double Clk, AWrite, ARead, Data, Out;
	public double FlashType, BlockSize, DriveID, DriveCap, MaxAddress;
	public double? PrevDriveID;
	public string? Owner_SteamID;
	/// <summary>self.Cache: block to (address in the block to value, 0-based like the Lua), self.CacheUpdated: the set of block keys.</summary>
	public Dictionary<double, Dictionary<double, object?>> Cache = null!;
	public Dictionary<double, bool> CacheUpdated = null!;

	public override void OnRemove()
	{
		foreach ( var k in CacheUpdated.Keys.ToList() )
		{
			gmfile.Write( GetStructName( k ), MakeFloatTable( Cache[k] ) );
		}

		base.OnRemove(); // BaseClass.OnRemove(self)
	}

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Outputs = Wire_CreateOutputs( this, new[] { "Data", "Capacity", "DriveID" } );
		Inputs = Wire_CreateInputs( this, new[] { "Clk", "AddrRead", "AddrWrite", "Data" } );

		Clk = 0;
		AWrite = 0;
		ARead = 0;
		Data = 0;
		Out = 0;

		// Flash type
		//   0: compatibility 16 values per block mode
		//   1: 128 values per block mode
		FlashType = 0;
		BlockSize = 16;

		// Hard drive id/folder id:
		DriveID = 0;
		PrevDriveID = null;

		// Hard drive capicacity (loaded from hdd)
		DriveCap = 0;
		MaxAddress = 0;

		// Current cache (array of blocks)
		Cache = new Dictionary<double, Dictionary<double, object?>>();
		CacheUpdated = new Dictionary<double, bool>();

		// Owners STEAMID
		Owner_SteamID = "SINGLEPLAYER";
		NextThink( CurTime() + 1.0 );
	}

	string Overlay() => Lua.Num( DriveCap ) + "kb" + "\nWriteAddr:" + Lua.Num( AWrite ) + "  Data:" + Lua.Num( Data ) + "  Clock:" + Lua.Num( Clk ) + "\nReadAddr:" + Lua.Num( ARead ) + " = " + Lua.Num( Out );

	public void Setup( double DriveID, double DriveCap )
	{
		this.DriveID = DriveID;
		this.DriveCap = DriveCap;
		UpdateCap();
		SetOverlayText( Overlay() );
		Wire_TriggerOutput( this, "DriveID", this.DriveID );
	}

	public string GetStructName( double name ) => GetStructName( Lua.Num( name ) );
	public string GetStructName( string name )
	{
		return "WireFlash/" + (Owner_SteamID ?? "UNKNOWN") + "/HDD" + Lua.Num( DriveID ) + "/" + name + ".txt";
	}

	public void GetCap()
	{
		// If hard drive exists
		if ( gmfile.Exists( GetStructName( "drive" ), "DATA" ) )
		{
			// Read format data
			var formatData = gmfile.Read( GetStructName( "drive" ), "DATA" ) ?? "";

			if ( Lua.ToNumber( formatData ) is { } cap )
			{
				DriveCap = cap;
				FlashType = 0;
				BlockSize = 16;
				MaxAddress = DriveCap * 1024;
			}
			else
			{
				var formatInfo = gmstring.Explode( "\n", formatData );
				if ( (string?)formatInfo[0] == "FLASH1" )
				{
					DriveCap = (formatInfo.Count > 1 ? Lua.ToNumber( formatInfo[1] ) : null) ?? 0;
					MaxAddress = (formatInfo.Count > 2 ? Lua.ToNumber( formatInfo[2] ) : null) ?? (DriveCap * 1024);
					FlashType = 1;
					BlockSize = 32;
				}
				else
				{
					gmfile.Write( GetStructName( "drive" ), "FLASH1\n" + Lua.Num( DriveCap ) + "\n" + Lua.Num( MaxAddress ) );
				}
			}
		}
		else
		{
			gmfile.Write( GetStructName( "drive" ), "FLASH1\n" + Lua.Num( DriveCap ) + "\n" + Lua.Num( MaxAddress ) );
			FlashType = 1;
			BlockSize = 32;
			MaxAddress = 0;
		}

		//Can't have cap bigger than 256 in MP
		if ( (!game.SinglePlayer()) && (DriveCap > 256) )
		{
			DriveCap = 256;
		}

		Wire_TriggerOutput( this, "Capacity", DriveCap );
	}

	public void UpdateCap()
	{
		//Can't have cap bigger than 256 in MP
		if ( (!game.SinglePlayer()) && (DriveCap > 256) )
		{
			DriveCap = 256;
		}
		if ( FlashType == 0 )
		{
			gmfile.Write( GetStructName( "drive" ), Lua.Num( DriveCap ) );
		}
		else
		{
			gmfile.Write( GetStructName( "drive" ), "FLASH1\n" + Lua.Num( DriveCap ) + "\n" + Lua.Num( MaxAddress ) );
		}

		GetCap();
	}

	public Dictionary<double, double?> GetFloatTable( string Text )
	{
		var text = Text;
		var tbl = new Dictionary<double, double?>();
		double ptr = 0;
		while ( text.Length > 0 )
		{
			var value = Lua.Sub( text, 1, 24 );
			text = Lua.Sub( text, 25 );
			tbl[ptr] = Lua.ToNumber( value );
			ptr = ptr + 1;
		}
		return tbl;
	}

	public string MakeFloatTable( Dictionary<double, object?> Table )
	{
		var text = "";
		// #Table: a border of the 1-based part of the table
		double n = 0;
		while ( Table.GetValueOrDefault( n + 1 ) != null ) n++;
		for ( double i = 0; i <= n; i++ )
		{
			//Clamp size to 24 chars
			var floatstr = Lua.Sub( tostring( Table.GetValueOrDefault( i ) ), 1, 24 );
			//Make a string, and append missing spaces
			floatstr = floatstr + new string( ' ', (int)System.Math.Max( 0, 24 - floatstr.Length ) );

			text = text + floatstr;
		}

		return text;
	}

	/// <summary>The player, steamid and cap part both cell functions share (the same lines in ReadCell and WriteCell in the Lua), true when the player is valid.</summary>
	bool CheckPlayer()
	{
		var player = GetPlayer();
		if ( player != null && player.IsValid() )
		{
			var steamid = player.AsPlayer?.SteamID() ?? "UNKNOWN";
			steamid = steamid.Replace( ":", "_" ); // string.gsub(steamid, ":", "_")
			if ( steamid != "UNKNOWN" )
			{
				Owner_SteamID = steamid;
			}
			else
			{
				Owner_SteamID = "SINGLEPLAYER";
			}

			// If drive has changed, change cap
			if ( DriveID != PrevDriveID )
			{
				GetCap();
				PrevDriveID = DriveID;
			}
			return true;
		}
		return false;
	}

	public object? ReadCell( double Address )
	{
		Address = math.floor( Address );
		//DriveID should be > 0, and less than  4 in MP
		if ( (DriveID < 0) || (!game.SinglePlayer() && (DriveID >= 4)) )
		{
			return null;
		}

		if ( CheckPlayer() )
		{
			// Check if address is valid
			if ( (Address < DriveCap * 1024) && (Address >= 0) )
			{
				// Compute address
				var block = math.floor( Address / BlockSize );
				var blockaddress = math.floor( Address ) % BlockSize;

				// Check if this address is cached for read
				if ( Cache.TryGetValue( block, out var cached ) )
				{
					return cached.GetValueOrDefault( blockaddress ) ?? 0.0;
				}

				// If sector isn't created yet, return 0
				if ( !gmfile.Exists( GetStructName( block ), "DATA" ) )
				{
					Cache[block] = new Dictionary<double, object?>();
					CacheUpdated[block] = true;
					for ( double i = 0; i <= BlockSize - 1; i++ )
					{
						Cache[block][i] = 0.0;
					}
					return 0.0;
				}

				// Read the block
				var blockdata = GetFloatTable( gmfile.Read( GetStructName( block ), "DATA" ) ?? "" );
				Cache[block] = new Dictionary<double, object?>();
				for ( double i = 0; i <= BlockSize - 1; i++ )
				{
					Cache[block][i] = blockdata.GetValueOrDefault( i ) ?? 0.0;
				}
				return Cache[block][blockaddress];
			}
			else
			{
				return null;
			}
		}
		else
		{
			return null;
		}
	}

	public bool WriteCell( double Address, object? value )
	{
		Address = math.floor( Address );
		//DriveID should be > 0, and less than  4 in MP
		if ( (DriveID < 0) || (!game.SinglePlayer() && (DriveID >= 4)) )
		{
			return false;
		}

		if ( CheckPlayer() )
		{
			// Check if address is valid
			if ( (Address < DriveCap * 1024) && (Address >= 0) )
			{
				// Compute address
				var block = math.floor( Address / BlockSize );
				var blockaddress = math.floor( Address ) % BlockSize;

				// Check if this address is cached
				if ( Cache.TryGetValue( block, out var cached ) )
				{
					CacheUpdated[block] = true;
					cached[blockaddress] = value;
					if ( Address > MaxAddress )
					{
						MaxAddress = Address;
					}
					return true;
				}

				// If sector isn't created yet, cache it
				if ( !gmfile.Exists( GetStructName( block ), "DATA" ) )
				{
					Cache[block] = new Dictionary<double, object?>();
					CacheUpdated[block] = true;
					for ( double i = 0; i <= BlockSize - 1; i++ )
					{
						Cache[block][i] = 0.0;
					}
					Cache[block][blockaddress] = value;
					if ( Address > MaxAddress )
					{
						MaxAddress = Address;
					}
					return true;
				}

				// Read the block
				var blockdata = GetFloatTable( gmfile.Read( GetStructName( block ), "DATA" ) ?? "" );
				Cache[block] = new Dictionary<double, object?>();
				for ( double i = 0; i <= BlockSize - 1; i++ )
				{
					Cache[block][i] = blockdata.GetValueOrDefault( i ) ?? 0.0;
				}
				CacheUpdated[block] = true;
				Cache[block][blockaddress] = value;
				if ( Address > MaxAddress )
				{
					MaxAddress = Address;
				}
				return true;
			}
			else
			{
				return false;
			}
		}
		else
		{
			return false;
		}
	}

	public override bool Think()
	{
		if ( CacheUpdated.Count > 0 ) // local cachedBlockIndex = next(self.CacheUpdated)
		{
			var cachedBlockIndex = CacheUpdated.Keys.First();
			CacheUpdated.Remove( cachedBlockIndex );
			gmfile.CreateDir( gmstring.GetPathFromFilename( GetStructName( cachedBlockIndex ) ) );
			gmfile.Write( GetStructName( cachedBlockIndex ), MakeFloatTable( Cache[cachedBlockIndex] ) );
			UpdateCap();
		}
		NextThink( CurTime() + 0.25 );
		return true;
	}

	void ReadBack()
	{
		var val = ReadCell( ARead );
		if ( val != null )
		{
			Wire_TriggerOutput( this, "Data", val );
			Out = Lua.ToNumber( val ) ?? 0;
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		var v = Lua.ToNumber( value ) ?? 0;
		if ( iname == "Clk" )
		{
			Clk = v;
			if ( Clk >= 1 )
			{
				WriteCell( AWrite, Data );
				if ( ARead == AWrite )
				{
					ReadBack();
				}
			}
		}
		else if ( iname == "AddrRead" )
		{
			ARead = v;
			ReadBack();
		}
		else if ( iname == "AddrWrite" )
		{
			AWrite = v;
			if ( Clk >= 1 )
			{
				WriteCell( AWrite, Data );
			}
		}
		else if ( iname == "Data" )
		{
			Data = v;
			if ( Clk >= 1 )
			{
				WriteCell( AWrite, Data );
				if ( ARead == AWrite )
				{
					ReadBack();
				}
			}
		}

		SetOverlayText( Overlay() );
	}

	// ent:Setup / ReadCell / WriteCell by name (WireLib.MakeWireEnt, the memory callers)
	protected override object? TblMember( string key ) => key switch { "DriveID" => DriveID, "DriveCap" => DriveCap, "Owner_SteamID" => Owner_SteamID, _ => null };
	public override bool Has( string name ) => name is "Setup" or "ReadCell" or "WriteCell" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( System.Convert.ToDouble( args[0] ), System.Convert.ToDouble( args[1] ) ); return null; }
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( args[0] ) );
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( args[0] ), args[1] );
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_hdd", WireLib.MakeWireEnt, "Data", "DriveID", "DriveCap")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_hdd", () => new GmodWireHdd() );
		duplicator.RegisterEntityClass( "gmod_wire_hdd", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "DriveID", "DriveCap" );
	}
}
