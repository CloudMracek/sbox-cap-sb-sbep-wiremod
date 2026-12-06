using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_dhdd.lua, whole, in the order of the Lua file.

public class GmodWireDhdd : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireDhdd()
	{
		PrintName = "Wire Dupeable Hard Drive";
		// ENT.Author      	= "Divran"
		WireDebugName = "Dupeable HDD";
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.Memory: a Lua table of numeric keys (0-based for the hi-speed interface). GAP: the array wire value is a list, the table key 0 is not part of it.</summary>
	public Dictionary<double, object?> Memory = null!;
	public double Size;
	public bool ROM, AllowWrite, WantsUpdate;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Outputs = Wire_CreateOutputs( this, new[] { "Memory [ARRAY]", "Size" } );
		Inputs = Wire_CreateInputs( this, new[] { "Data [ARRAY]", "Clear", "AllowWrite" } );

		Memory = new Dictionary<double, object?>();
		Size = 0;
		ROM = false;
		AllowWrite = true;

		SetOverlayText( "DHDD" );
	}

	// Read cell
	public object? ReadCell( double Address )
	{
		// 256 KiB limit
		if ( Address < 0 || Address >= 262144 ) return 0.0;
		Address = math.floor( Address );

		var data = Memory.GetValueOrDefault( Address ) ?? 0.0; // self.Memory[Address or 0] or 0
		return isnumber( data ) ? data : 0.0;
	}

	// Write cell
	public bool WriteCell( double Address, object? value )
	{
		// 256 KiB limit
		if ( Address < 0 || Address >= 262144 ) return false;
		Address = math.floor( Address );

		if ( AllowWrite )
		{
			if ( !Lua.RawEq( value, 0.0 ) && Lua.Truthy( value ) ) Memory[Address] = value; else Memory.Remove( Address ); // value ~= 0 and value or nil
			Size = math.max( Size, Address + 1 );
		}

		WantsUpdate = true;
		return true;
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think( self )

		/*
			The workaround using WantsUpdate should not be required.
			However, the server crashes (for no reason whatsoever) if you
			create a string of the following structure too often
			[~11 chars] .. number .. [~3 chars]
			(such as "DHDD\nSize: " .. self.Size .." bytes")
			No, string.format doesn't help
		*/
		if ( WantsUpdate )
		{
			WantsUpdate = false;
			ShowOutputs();
		}
		return false;
	}

	/// <summary>The output carries the table; as the wire array value it is the 1-based part, nil where a key is unset.</summary>
	List<object?> AsArray()
	{
		var list = new List<object?>();
		var max = table.maxn( Memory );
		for ( var i = 1; i <= max; i++ ) list.Add( Memory.GetValueOrDefault( (double)i ) );
		return list;
	}

	public void ShowOutputs()
	{
		Wire_TriggerOutput( this, "Memory", AsArray() );
		Wire_TriggerOutput( this, "Size", Size );
		if ( !ROM )
		{
			SetOverlayText( "DHDD\nSize: " + Lua.Num( Size ) + " bytes" );
		}
		else
		{
			SetOverlayText( "ROM\nSize: " + Lua.Num( Size ) + " bytes" );
		}
	}

	public override void TriggerInput( string name, object? value )
	{
		if ( name == "Data" )
		{
			if ( !Lua.Truthy( value ) ) return; // if the value is invalid, abort
			if ( !AllowWrite ) return; // if we don't allow writing, abort

			var list = (List<object?>)value!;
			Memory = new Dictionary<double, object?>();
			for ( var i = 0; i < list.Count; i++ ) if ( list[i] != null ) Memory[i + 1] = list[i]; // the list is the table's 1-based part

			// HiSpeed interfaces are 0-based, but Lua arrays are typically 1-based.
			// This gives the right 0-based size if the input is a 0-based or 1-based array:
			//     {} => 0
			//     { 0 = 0 } => 1
			//     { 1 = 1 }, { 0 = 0, 1 = 1 } => 2
			var size = table.maxn( list );
			if ( size != 0 /* or value[0] ~= nil: a list has no key 0 */ )
			{
				size = size + 1;
			}
			Size = size;
			WantsUpdate = true;
		}
		else if ( name == "Clear" )
		{
			if ( !Lua.RawEq( value, 0.0 ) )
			{
				Memory = new Dictionary<double, object?>();
				Size = 0;
				WantsUpdate = true;
			}
		}
		else if ( name == "AllowWrite" )
		{
			AllowWrite = (Lua.ToNumber( value ) ?? 0) >= 1;
		}
	}

	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo( self ) or {}

		var DHDD = new Dictionary<string, object?>();
		info["DHDD"] = DHDD;
		info["ROM"] = ROM;
		double n = 0;
		var mem = new Dictionary<double, object?>();
		DHDD["Memory"] = mem;
		foreach ( var (k, v) in Memory ) // Only save the first 512^2 values
		{
			n = n + 1;
			if ( n > 512 * 512 ) break;
			mem[k] = v;
		}

		DHDD["AllowWrite"] = AllowWrite;

		return info;
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		if ( Lua.Truthy( info.GetValueOrDefault( "DHDD" ) ) )
		{
			var DHDD = (Dictionary<string, object?>)info["DHDD"]!;
			var e = (GmodWireDhdd)ent;
			e.Memory = DHDD.GetValueOrDefault( "Memory" ) as Dictionary<double, object?> ?? new Dictionary<double, object?>();

			var size = table.maxn( e.Memory );
			if ( size != 0 || e.Memory.GetValueOrDefault( 0.0 ) != null )
			{
				size = size + 1;
			}
			e.Size = size; // self.Size

			if ( DHDD.GetValueOrDefault( "AllowWrite" ) != null )
			{
				e.AllowWrite = Lua.Truthy( DHDD["AllowWrite"] );
			}
			ShowOutputs();
		}
		ROM = Lua.Truthy( info.GetValueOrDefault( "ROM" ) ); // info.ROM or false

		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)
	}

	// ent:ReadCell / ent:WriteCell by name (the memory callers)
	public override bool Has( string name ) => name is "ReadCell" or "WriteCell" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( args[0] ) );
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( args[0] ), args[1] );
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass( "gmod_wire_dhdd", WireLib.MakeWireEnt, "Data" )</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_dhdd", () => new GmodWireDhdd() );
		duplicator.RegisterEntityClass( "gmod_wire_dhdd", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
