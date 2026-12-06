using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_addressbus.lua, whole, in the order of the Lua file.

public class GmodWireAddressbus : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireAddressbus()
	{
		PrintName = "Wire Address Bus";
		WireDebugName = "AddressBus";
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.DataRate, self.DataBytes, and the tables Memory, MemStart, MemEnd, MemOffsets (1-based in the Lua: [i] is [i - 1] here).</summary>
	public double DataRate, DataBytes;
	public Entity?[] Memory = null!;
	public double[] MemStart = null!, MemEnd = null!;
	public double[] MemOffsets = null!;

	/// <summary>deviceEnt.Memory[i] of the extbus' GetDeviceInfo (the entity table's field).</summary>
	protected override object? TblMember( string key ) => key == "Memory" ? Memory : null;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		Outputs = Wire_CreateOutputs( this, new[] { "Memory" } );
		Inputs = Wire_CreateInputs( this, new[] { "Memory1", "Memory2", "Memory3", "Memory4" } );
		DataRate = 0;
		DataBytes = 0;

		Memory = new Entity?[4];
		MemStart = new double[4];
		MemEnd = new double[4];
		MemOffsets = new double[4];
		for ( var i = 1; i <= 4; i++ )
		{
			Memory[i - 1] = null;
			MemStart[i - 1] = 0;
			MemEnd[i - 1] = 0;
			MemOffsets[i - 1] = 0;
		}
		SetOverlayText( "Data rate: 0 bps" );
	}

	public void Setup( object? Mem1st, object? Mem2st, object? Mem3st, object? Mem4st, object? Mem1sz, object? Mem2sz, object? Mem3sz, object? Mem4sz, object? Mem1rw, object? Mem2rw, object? Mem3rw, object? Mem4rw )
	{
		var starts = new[] { Mem1st, Mem2st, Mem3st, Mem4st };
		var sizes = new[] { Mem1sz, Mem2sz, Mem3sz, Mem4sz };
		var offsets = new[] { Mem1rw, Mem2rw, Mem3rw, Mem4rw };
		for ( var i = 1; i <= 4; i++ )
		{
			var start = Lua.ToNumber( starts[i - 1] ) ?? 0; // starts[i] = tonumber(starts[i]) or 0
			var size = Lua.ToNumber( sizes[i - 1] ) ?? 0;
			starts[i - 1] = start;
			sizes[i - 1] = size;

			MemStart[i - 1] = start;
			MemEnd[i - 1] = start + size - 1;
			MemOffsets[i - 1] = Lua.ToNumber( offsets[i - 1] ) ?? 0; // offsets[i] or 0
			this["Mem" + i + "st"] = start;
			this["Mem" + i + "sz"] = size;
			this["Mem" + i + "rw"] = offsets[i - 1];
		}
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		DataRate = DataBytes;
		DataBytes = 0;

		Wire_TriggerOutput( this, "Memory", DataRate );
		SetOverlayText( "Data rate: " + Lua.Num( math.floor( DataRate * 2 ) ) + " bps" );
		NextThink( CurTime() + 0.5 );
		return true;
	}

	public double? ReadCell( double Address )
	{
		Address = math.floor( Address );
		for ( var i = 1; i <= 4; i++ )
		{
			if ( (Address >= MemStart[i - 1]) && (Address <= MemEnd[i - 1]) )
			{
				if ( Memory[i - 1] != null )
				{
					if ( Memory[i - 1]!.Has( "ReadCell" ) )
					{
						DataBytes = DataBytes + 1;
						var val = Memory[i - 1]!.Call( "ReadCell", Address + MemOffsets[i - 1] - MemStart[i - 1] );
						return Lua.Truthy( val ) ? System.Convert.ToDouble( val ) : 0; // return val or 0
					}
				}
				else
				{
					return 0;
				}
			}
		}
		return null;
	}

	public bool WriteCell( double Address, double value )
	{
		Address = math.floor( Address );
		var res = false;
		for ( var i = 1; i <= 4; i++ )
		{
			if ( (Address >= MemStart[i - 1]) && (Address <= MemEnd[i - 1]) )
			{
				if ( Memory[i - 1] != null )
				{
					if ( Memory[i - 1]!.Has( "WriteCell" ) )
					{
						Memory[i - 1]!.Call( "WriteCell", Address + MemOffsets[i - 1] - MemStart[i - 1], value );
					}
				}
				DataBytes = DataBytes + 1;
				res = true;
			}
		}
		return res;
	}

	public override void TriggerInput( string iname, object? value )
	{
		for ( var i = 1; i <= 4; i++ )
		{
			if ( iname == "Memory" + i )
			{
				Memory[i - 1] = ((Dictionary<string, object?>)Inputs!["Memory" + i]!)["Src"] as Entity; // self.Inputs["Memory"..i].Src
			}
		}
	}

	// ent:Setup(...) / ent:ReadCell / ent:WriteCell by name (WireLib.MakeWireEnt, the tool's update, the memory callers)
	public override bool Has( string name ) => name is "Setup" or "ReadCell" or "WriteCell" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => i < args.Length ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ), A( 3 ), A( 4 ), A( 5 ), A( 6 ), A( 7 ), A( 8 ), A( 9 ), A( 10 ), A( 11 ) ); return null; }
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( args[0] ) );
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( args[0] ), System.Convert.ToDouble( args[1] ) );
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_addressbus", WireLib.MakeWireEnt, "Data", "Mem1st", ...)</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_addressbus", () => new GmodWireAddressbus() );
		duplicator.RegisterEntityClass( "gmod_wire_addressbus", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "Mem1st", "Mem2st", "Mem3st", "Mem4st", "Mem1sz", "Mem2sz", "Mem3sz", "Mem4sz", "Mem1rw", "Mem2rw", "Mem3rw", "Mem4rw" );
	}
}
