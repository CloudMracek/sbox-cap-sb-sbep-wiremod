using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_datarate.lua, whole, in the order of the Lua file.

public class GmodWireDatarate : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireDatarate()
	{
		PrintName = "Wire Data Transferrer";
		WireDebugName = "DataTransfer";
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.Memory, self.Smooth, self.Interval, self.WDataRate, self.WDataBytes, self.HDataRate, self.HDataBytes</summary>
	public Entity? Memory;
	public double Smooth, Interval;
	public double WDataRate, WDataBytes, HDataRate, HDataBytes;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		Outputs = Wire_CreateOutputs( this, new[] { "Output", "HiSpeed_DataRate", "Wire_DataRate" } );
		Inputs = Wire_CreateInputs( this, new[] { "Input", "Smooth", "Interval" } );

		Memory = null;
		Smooth = 0.1;
		Interval = 0.25;

		WDataRate = 0;
		WDataBytes = 0;
		HDataRate = 0;
		HDataBytes = 0;

		SetOverlayText( "Hi-Speed data rate: 0 bps\nWire data rate: 0 bps" );
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		WDataRate = (WDataRate * (2 - Smooth) + WDataBytes * (1 / Interval) * (Smooth)) / 2;
		WDataBytes = 0;

		HDataRate = (HDataRate * (2 - Smooth) + HDataBytes * (1 / Interval) * (Smooth)) / 2;
		HDataBytes = 0;

		Wire_TriggerOutput( this, "HiSpeed_DataRate", HDataRate );
		Wire_TriggerOutput( this, "Wire_DataRate", WDataRate );

		SetOverlayText( "Hi-Speed data rate: " + Lua.Num( math.floor( HDataRate ) ) + " bps\nWire data rate: " + Lua.Num( math.floor( WDataRate ) ) + " bps" );
		NextThink( CurTime() + Interval );

		return true;
	}

	/// <summary>self.Memory.LatchStore (a gate's table of cells; nil on anything else)</summary>
	Dictionary<double, object>? LatchStore() => Memory?["LatchStore"] as Dictionary<double, object>;

	public object? ReadCell( double Address )
	{
		Address = math.floor( Address );
		if ( Memory != null )
		{
			var LatchStore = this.LatchStore();
			if ( LatchStore != null && Wire.Gates.G.TGet( LatchStore, math.floor( Address ) ) != null )
			{
				HDataBytes = HDataBytes + 1;
				return Wire.Gates.G.TGet( LatchStore, math.floor( Address ) );
			}
			else if ( Memory.Has( "ReadCell" ) )
			{
				HDataBytes = HDataBytes + 1;
				var val = Memory.Call( "ReadCell", Address );
				if ( Lua.Truthy( val ) ) return val;
				else return 0.0;
			}
		}
		return null;
	}

	public object? WriteCell( double Address, object? value )
	{
		Address = math.floor( Address );
		if ( Memory != null )
		{
			var LatchStore = this.LatchStore();
			if ( LatchStore != null && Wire.Gates.G.TGet( LatchStore, math.floor( Address ) ) != null )
			{
				Wire.Gates.G.TSet( LatchStore, math.floor( Address ), value );
				HDataBytes = HDataBytes + 1;
				return true;
			}
			else if ( Memory.Has( "WriteCell" ) )
			{
				var res = Memory.Call( "WriteCell", Address, value );
				HDataBytes = HDataBytes + 1;
				return res;
			}
		}
		return false;
	}

	public override void TriggerInput( string iname, object? value )
	{
		var v = Lua.ToNumber( value ) ?? 0;
		if ( iname == "Input" )
		{
			Memory = ((Dictionary<string, object?>)Inputs!["Input"]!)["Src"] as Entity; // self.Inputs.Input.Src
			WDataBytes = WDataBytes + 1;
			Wire_TriggerOutput( this, "Output", value );
		}
		else if ( iname == "Smooth" )
		{
			Smooth = 2 * (1 - math.Clamp( v, 0, 1 ));
		}
		else if ( iname == "Interval" )
		{
			Interval = math.Clamp( v, 0.1, 2 );
		}
	}

	// ent:ReadCell / ent:WriteCell by name (the memory callers)
	public override bool Has( string name ) => name is "ReadCell" or "WriteCell" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( args[0] ) );
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( args[0] ), args[1] );
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_datarate", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_datarate", () => new GmodWireDatarate() );
		duplicator.RegisterEntityClass( "gmod_wire_datarate", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
