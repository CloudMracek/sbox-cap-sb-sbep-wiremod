using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_dataplug.lua, whole, in the order of the Lua file.

public class GmodWireDataplug : GmodWirePlug
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "gmod_wire_plug" )
	public GmodWireDataplug()
	{
		PrintName = "Wire Plug";
		WireDebugName = "DataPlug";
	}

	public override string GetSocketClass()
	{
		return "gmod_wire_datasocket";
	}

	// if CLIENT then
	public override void DrawEntityOutline() { } // never draw outline
	// return
	// end -- No more client

	/// <summary>self.Memory = nil: here the entity wired to the Memory input (the base class keeps its cells table under the same name).</summary>
	public new Entity? Memory;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Memory = null;

		Inputs = WireLib.CreateInputs( this, new[] { "Memory" } );
		Outputs = WireLib.CreateOutputs( this, new[] { "Connected" } );
		WireLib.TriggerOutput( this, "Connected", 0.0 );
	}

	// Override some functions from gmod_wire_plug
	public override void Setup( object? ArrayInput ) { }
	public override void ResendValues() { WireLib.TriggerOutput( this, "Connected", 1.0 ); }
	public override void ResetValues() { WireLib.TriggerOutput( this, "Connected", 0.0 ); }

	/// <summary>self.Socket.OwnMemory</summary>
	static Entity? OwnMemory( GmodWireSocket socket ) => socket is GmodWireDatasocket ds ? ds.OwnMemory : null;

	public override object? ReadCell( double Address, object? infloop = null )
	{
		var inf = Lua.ToNumber( infloop ) ?? 0; // infloop = infloop or 0
		if ( inf > 50 ) return null;
		Address = math.floor( Address );

		if ( IsValid( Socket ) && OwnMemory( Socket! ) is { } own && own.Has( "ReadCell" ) )
		{
			return own.Call( "ReadCell", Address, inf + 1 );
		}
		return null;
	}

	public override object? WriteCell( double Address, object? value, object? infloop = null )
	{
		var inf = Lua.ToNumber( infloop ) ?? 0; // infloop = infloop or 0
		if ( inf > 50 ) return null;
		Address = math.floor( Address );

		if ( IsValid( Socket ) && OwnMemory( Socket! ) is { } own && own.Has( "WriteCell" ) )
		{
			return own.Call( "WriteCell", Address, value, inf + 1 );
		}
		return false;
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Memory" )
		{
			Memory = ((Dictionary<string, object?>)Inputs!["Memory"]!)["Src"] as Entity; // self.Inputs.Memory.Src
			if ( IsValid( Socket ) )
			{
				((GmodWireDatasocket)Socket!).SetMemory( Memory );
			}
		}
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_dataplug", WireLib.MakeWireEnt, "Data")</summary>
	public new static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_dataplug", () => new GmodWireDataplug() );
		duplicator.RegisterEntityClass( "gmod_wire_dataplug", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
