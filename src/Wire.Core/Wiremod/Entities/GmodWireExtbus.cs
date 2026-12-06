using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_extbus.lua, whole, in the order of the Lua file.

public class GmodWireExtbus : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireExtbus()
	{
		PrintName = "Wire Extended Bus";
		WireDebugName = "Extended Bus";
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.DataRate, self.DataBytes, self.PerformRecursiveScan, self.ControlDataSize, self.ControlData (1-based in the Lua), self.Memory, self.MemStart, self.MemEnd (1-based in the Lua: [i] is [i - 1] here).</summary>
	public double DataRate, DataBytes, PerformRecursiveScan, ControlDataSize;
	public List<object?> ControlData = null!;
	public Entity?[] Memory = null!;
	public double[] MemStart = null!, MemEnd = null!;

	/// <summary>deviceEnt.Memory[i] of another translated bus (GetDeviceInfo reads it off the entity table).</summary>
	protected override object? TblMember( string key ) => key == "Memory" ? Memory : null;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		Outputs = Wire_CreateOutputs( this, new[] { "Memory" } );
		Inputs = Wire_CreateInputs( this, new[] { "Memory1", "Memory2", "Memory3", "Memory4", "Memory5", "Memory6", "Memory7", "Memory8" } );

		DataRate = 0;
		DataBytes = 0;
		PerformRecursiveScan = 1;
		ControlDataSize = 32;
		ControlData = new List<object?>();

		Memory = new Entity?[8];
		MemStart = new double[8];
		MemEnd = new double[8];
		for ( var i = 1; i <= 8; i++ )
		{
			Memory[i - 1] = null;
			MemStart[i - 1] = 0;
			MemEnd[i - 1] = 0;
		}
		SetOverlayText( "Data rate: 0 bps" );
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		DataRate = DataBytes;
		DataBytes = 0;

		Wire_TriggerOutput( this, "Memory", DataRate );
		SetOverlayText( "Data rate: " + Lua.Num( math.floor( DataRate * 2 ) ) + " bps" );
		NextThink( CurTime() + 0.5 );
		return false;
	}

	public object? ReadCell( double Address )
	{
		Address = math.floor( Address );
		if ( (Address >= 0) && (Address < ControlDataSize) )
		{
			if ( Address < 16 )
			{
				if ( Address % 2 == 0 )
				{
					return MemStart[(int)(Address / 2 + 1) - 1];
				}
				else
				{
					return MemEnd[(int)((Address - 1) / 2 + 1) - 1];
				}
			}
			else if ( Address == 16 )
			{
				return ControlDataSize;
			}
			else if ( Address == 18 )
			{
				return DataRate;
			}
			else if ( Address == 20 )
			{
				return PerformRecursiveScan;
			}
			else if ( Address >= 32 )
			{
				var k = (int)(Address - 31); // self.ControlData[Address-31] or 0
				return k >= 1 && k <= ControlData.Count && Lua.Truthy( ControlData[k - 1] ) ? ControlData[k - 1] : 0.0;
			}
			return 0.0;
		}
		else
		{
			for ( var i = 1; i <= 8; i++ )
			{
				if ( (Address - ControlDataSize >= MemStart[i - 1]) &&
					 (Address - ControlDataSize <= MemEnd[i - 1]) )
				{
					if ( Memory[i - 1] != null )
					{
						if ( Memory[i - 1]!.Has( "ReadCell" ) )
						{
							DataBytes = DataBytes + 1;
							var val = Memory[i - 1]!.Call( "ReadCell", Address - ControlDataSize - MemStart[i - 1] );
							return Lua.Truthy( val ) ? val : 0.0;
						}
					}
					else
					{
						return 0.0;
					}
				}
			}
		}
		return null;
	}

	static readonly Dictionary<string, double> DeviceType = new()
	{
		["gmod_wire_extbus"] = 2,
		["gmod_wire_addressbus"] = 3,
		["gmod_wire_cpu"] = 4,
		["gmod_wire_gpu"] = 5,
		["gmod_wire_spu"] = 6,
		["gmod_wire_hdd"] = 7,
		["gmod_wire_dhdd"] = 8,
		["gmod_wire_datarate"] = 9,
		["gmod_wire_cd_ray"] = 10,
		["gmod_wire_consolescreen"] = 11,
		["gmod_wire_digitalscreen"] = 12,
		["gmod_wire_dataplug"] = 13,
		["gmod_wire_datasocket"] = 14,
		["gmod_wire_keyboard"] = 15,
		["gmod_wire_oscilloscope"] = 16,
		["gmod_wire_soundemitter"] = 17,
		["gmod_wire_value"] = 18,
		["gmod_wire_dataport"] = 19,
		["gmod_wire_gate"] = 20,
	};

	static double getDeviceType( string @class )
	{
		return DeviceType.TryGetValue( @class, out var t ) ? t : 1;
	}

	/// <summary>local recursiveCounter = 0 (the file's local, one per world).</summary>
	public sealed class FileLocals
	{
		public double recursiveCounter;
	}
	static FileLocals F => GmodWorld.Current.EntityFile<FileLocals>( "gmod_wire_extbus" );

	/// <summary>deviceEnt.Socket.Inputs.Memory.Src</summary>
	static Entity? MemorySrc( Entity e ) => (e.Inputs?.GetValueOrDefault( "Memory" ) as Dictionary<string, object?>)?.GetValueOrDefault( "Src" ) as Entity;

	/// <summary>deviceEnt.Memory[i] of an addressbus or an extbus (1-based).</summary>
	static Entity? MemoryAt( Entity e, int i ) => e["Memory"] is Entity?[] a && i >= 1 && i <= a.Length ? a[i - 1] : null;

	public void GetDeviceInfo( Entity deviceEnt )
	{
		var deviceType = getDeviceType( deviceEnt.GetClass() );
		if ( deviceEnt["Socket"] is Entity socket )
		{
			if ( MemorySrc( socket ) is { } src )
			{
				GetDeviceInfo( src );
			}
			else
			{
				ControlData.Add( 14.0 ); // table.insert(self.ControlData,14)
			}
			return;
		}
		else if ( deviceEnt["Plug"] is Entity plug )
		{
			if ( MemorySrc( plug ) is { } src )
			{
				GetDeviceInfo( src );
			}
			else
			{
				ControlData.Add( 13.0 );
			}
			return;
		}

		ControlData.Add( deviceType );

		if ( PerformRecursiveScan >= 1 )
		{
			F.recursiveCounter = F.recursiveCounter + 1;
			if ( F.recursiveCounter < 256 )
			{
				if ( (deviceEnt.GetClass() == "gmod_wire_addressbus") ||
					 (deviceEnt.GetClass() == "gmod_wire_extbus") )
				{
					for ( var i = 1; i <= 8; i++ )
					{
						if ( MemoryAt( deviceEnt, i ) is { } m )
						{
							GetDeviceInfo( m );
						}
						else
						{
							ControlData.Add( 0.0 );
						}
					}
				}
			}
		}
	}

	public bool WriteCell( double Address, object? Value )
	{
		Address = math.floor( Address );
		if ( (Address >= 0) && (Address < ControlDataSize) )
		{
			// [0..15] Address bus settings
			// [16] Control data area size
			// [17] Write to request device info
			// [18] Data transfer rate
			// [19] Override returned device type (0: no override)
			// [20] Perform recursive scan
			// [32..] Device types
			if ( Address < 16 )
			{
				if ( Address % 2 == 0 )
				{
					MemStart[(int)(Address / 2 + 1) - 1] = math.floor( Lua.ToNumber( Value ) ?? 0 );
				}
				else
				{
					MemEnd[(int)((Address - 1) / 2 + 1) - 1] = math.floor( Lua.ToNumber( Value ) ?? 0 );
				}
			}
			else if ( Address == 16 )
			{
				ControlDataSize = math.max( 32, math.floor( Lua.ToNumber( Value ) ?? 0 ) );
			}
			else if ( Address == 17 )
			{
				F.recursiveCounter = 0;
				ControlData = new List<object?>();
				for ( var i = 1; i <= 8; i++ )
				{
					if ( Memory[i - 1] != null )
					{
						GetDeviceInfo( Memory[i - 1]! );
					}
					else
					{
						ControlData.Add( 0.0 );
					}
				}
			}
			else if ( Address == 20 )
			{
				PerformRecursiveScan = Lua.ToNumber( Value ) ?? 0;
			}
			return true;
		}
		else
		{
			var res = false;
			for ( var i = 1; i <= 8; i++ )
			{
				if ( (Address - ControlDataSize >= MemStart[i - 1]) &&
					 (Address - ControlDataSize <= MemEnd[i - 1]) )
				{
					if ( Memory[i - 1] != null )
					{
						if ( Memory[i - 1]!.Has( "WriteCell" ) )
						{
							Memory[i - 1]!.Call( "WriteCell", Address - ControlDataSize - MemStart[i - 1], Value );
						}
					}
					DataBytes = DataBytes + 1;
					res = true;
				}
			}
			return res;
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		for ( var i = 1; i <= 8; i++ )
		{
			if ( iname == "Memory" + i )
			{
				Memory[i - 1] = ((Dictionary<string, object?>)Inputs!["Memory" + i]!)["Src"] as Entity; // self.Inputs["Memory"..i].Src
			}
		}
	}

	// ent:ReadCell / ent:WriteCell by name (the memory callers)
	public override bool Has( string name ) => name is "ReadCell" or "WriteCell" or "GetDeviceInfo" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( args[0] ) );
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( args[0] ), args.Length > 1 ? args[1] : null );
		if ( name == "GetDeviceInfo" ) { GetDeviceInfo( (Entity)args[0]! ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_extbus", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_extbus", () => new GmodWireExtbus() );
		duplicator.RegisterEntityClass( "gmod_wire_extbus", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
