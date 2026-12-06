using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_cd_disk.lua, whole, in the order of the Lua file.

public class GmodWireCdDisk : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireCdDisk()
	{
		PrintName = "Wire CD Disk";
		WireDebugName = "CD";
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.DiskMemory: "sector.track.stack" to a table of blocks (index to value).</summary>
	public Dictionary<string, Dictionary<double, object?>> DiskMemory = new();
	public double Precision, IRadius;
	/// <summary>self.Skin: only set when Setup was given a skin.</summary>
	public object? Skin;
	public double StackStartHeight, DiskStacks, DiskTracks, DiskSectors, FirstTrack, DiskVolume, BytesPerBlock, DiskSize;
	public Dictionary<double, double> TrackSectors = new();
	/// <summary>disk.Lock: the gmod_wire_cd_lock holding the disk.</summary>
	public Entity? Lock;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		DiskMemory = new Dictionary<string, Dictionary<double, object?>>();
		Precision = 1; //1 unit
		IRadius = 12; //units

		//Use Z axis for Sector address
		//Use XY radius for Track address
		//Use Z height for Stack address
		Setup( null, null, null );
	}

	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self) or {}

		info["Precision"] = Precision;
		info["IRadius"] = IRadius;
		info["Skin"] = (double)GetSkin();
		var DiskMemoryInfo = new Dictionary<string, object?>();
		info["DiskMemory"] = DiskMemoryInfo;

		double dataptr = 0;
		foreach ( var (k, _) in DiskMemory )
		{
			DiskMemoryInfo[k] = dataptr;
			var data = new Dictionary<double, object?>();
			info["DiskData" + Lua.Num( dataptr )] = data;
			foreach ( var (k2, v2) in DiskMemory[k] )
			{
				data[k2] = Lua.ToNumber( v2 ) is { } n && v2 is not string ? n : 0.0; // isnumber(v2) and v2 or 0
			}
			dataptr = dataptr + 1;
		}

		return info;
	}


	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		Precision = Lua.ToNumber( info.GetValueOrDefault( "Precision" ) ) ?? Precision;
		IRadius = Lua.ToNumber( info.GetValueOrDefault( "IRadius" ) ) ?? IRadius;
		SetSkin( (int)(Lua.ToNumber( info.GetValueOrDefault( "Skin" ) ) ?? 0) ); // info.Skin or 0
		DiskMemory = new Dictionary<string, Dictionary<double, object?>>();

		foreach ( var (k, _) in (Dictionary<string, object?>)info["DiskMemory"]! )
		{
			var dataptr = ((Dictionary<string, object?>)info["DiskMemory"]!)[k];
			DiskMemory[k] = new Dictionary<double, object?>();
			foreach ( var (k2, v2) in (Dictionary<double, object?>)info["DiskData" + Lua.Num( Lua.ToNumber( dataptr )!.Value )]! )
			{
				DiskMemory[k][k2] = v2 is double or int or float ? v2 : 0.0; // isnumber(v2) and v2 or 0
			}
		}

		Setup( null, null, null );
	}

	public void Setup( object? precision, object? iradius, object? skin )
	{
		var min = OBBMins();
		var max = OBBMaxs();

		if ( Lua.Truthy( precision ) ) Precision = math.floor( math.Clamp( Lua.ToNumber( precision )!.Value, 1, 64 ) );
		if ( Lua.Truthy( iradius ) ) IRadius = math.max( Lua.ToNumber( iradius )!.Value, 0 );
		if ( Lua.Truthy( skin ) ) { Skin = skin; SetSkin( (int)Lua.ToNumber( skin )!.Value ); }

		StackStartHeight = -min.Z;

		DiskStacks = math.max( 1, math.floor( (max.Z - min.Z) / Precision ) + 1 );
		DiskTracks = math.floor( 0.5 * math.min( max.X - min.X, max.Y - min.Y ) / Precision );

		DiskSectors = 0;
		TrackSectors = new Dictionary<double, double>();
		FirstTrack = math.floor( (IRadius) / Precision );
		for ( var i = FirstTrack; i <= DiskTracks - 1; i++ )
		{
			TrackSectors[i] = DiskSectors;
			DiskSectors = DiskSectors + math.floor( 2 * 3.1415926 * i ) + 1;
		}

		DiskVolume = DiskSectors * DiskStacks;
		BytesPerBlock = 512; //*self.Precision
		DiskSize = DiskSectors * BytesPerBlock;

		//	print("Precision: "..(self.Precision))
		//	print("H: "..(max.z - min.z))
		//	print("R: "..(0.5*((max.x - min.x)^2+(max.y - min.y)^2)^0.5))
		//	print("Disk stacks: "..self.DiskStacks)
		//	print("Disk tracks: "..self.DiskTracks)
		//	print("Disk sectors total: "..self.DiskSectors)
		//	print("Disk volume "..self.DiskVolume)

		ShowOutput();
	}

	public void ShowOutput()
	{
		SetOverlayText( "Effective size (per stack): " + Lua.Num( DiskSize ) + " bytes (" + Lua.Num( math.floor( DiskSize / 1024 ) ) + " kb)\n" +
				    "Tracks: " + Lua.Num( DiskTracks ) + "\nSectors: " + Lua.Num( DiskSectors ) + "\nStacks: " + Lua.Num( DiskStacks ) );
	}

	// the fields the duplicator saves (Precision, IRadius, Skin) and the ones the ray and the tests read
	protected override object? TblMember( string key ) => key switch { "Precision" => Precision, "IRadius" => IRadius, "Skin" => Skin, "Lock" => Lock, "DiskSize" => DiskSize, "DiskSectors" => DiskSectors, "DiskTracks" => DiskTracks, "DiskStacks" => DiskStacks, _ => null };

	// ent:Setup by name (WireLib.MakeWireEnt)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( A( args, 0 ), A( args, 1 ), A( args, 2 ) ); return null; }
		return base.Call( name, args );
	}
	static object? A( object?[] a, int i ) => i < a.Length ? a[i] : null;

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_cd_disk", WireLib.MakeWireEnt, "Data", "Precision", "IRadius", "Skin")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_cd_disk", () => new GmodWireCdDisk() );
		duplicator.RegisterEntityClass( "gmod_wire_cd_disk", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "Precision", "IRadius", "Skin" );
	}
}
