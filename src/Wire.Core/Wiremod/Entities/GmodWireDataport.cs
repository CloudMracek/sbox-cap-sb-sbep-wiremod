using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_dataport.lua, whole, in the order of the Lua file.

public class GmodWireDataport : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireDataport()
	{
		PrintName = "Wire Data Port";
		WireDebugName = "DataPort";
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.Ports (0-based in the Lua too) and self.OutPorts (nil where unset).</summary>
	public object?[] Ports = null!;
	public object?[] OutPorts = null!;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Outputs = Wire_CreateOutputs( this, new[] { "Port0", "Port1", "Port2", "Port3", "Port4", "Port5", "Port6", "Port7" } );
		Inputs = Wire_CreateInputs( this, new[] { "Port0", "Port1", "Port2", "Port3", "Port4", "Port5", "Port6", "Port7" } );

		Ports = new object?[8];
		for ( var i = 0; i <= 7; i++ )
		{
			Ports[i] = 0.0;
		}
		OutPorts = new object?[8];

		NextThink( CurTime() );
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		for ( var i = 0; i <= 7; i++ )
		{
			if ( OutPorts[i] != null )
			{
				Wire_TriggerOutput( this, "Port" + i, OutPorts[i] );
				OutPorts[i] = null;
			}
		}
		NextThink( CurTime() );
		return true; // for NextThink
	}

	public double? ReadCell( double Address )
	{
		Address = math.floor( Address );
		if ( (Address >= 0) && (Address <= 7) )
		{
			return Lua.ToNumber( Ports[(int)Address] );
		}
		else
		{
			return null;
		}
	}

	public bool WriteCell( double Address, object? value )
	{
		Address = math.floor( Address );
		if ( (Address >= 0) && (Address <= 7) )
		{
			OutPorts[(int)Address] = value;
			return true;
		}
		else
		{
			return false;
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		for ( var i = 0; i <= 7; i++ )
		{
			if ( iname == ("Port" + i) )
			{
				Ports[i] = value;
			}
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

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_dataport", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_dataport", () => new GmodWireDataport() );
		duplicator.RegisterEntityClass( "gmod_wire_dataport", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
