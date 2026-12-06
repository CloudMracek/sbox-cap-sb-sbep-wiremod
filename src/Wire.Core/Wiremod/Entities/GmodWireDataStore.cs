using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_data_store.lua, whole, in the order of the Lua file.

public class GmodWireDataStore : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireDataStore()
	{
		PrintName = "Wire Data Storer";
		WireDebugName = "Data Store";
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.Values = {A=0, B=0, ...}</summary>
	public Dictionary<string, object?> Values = null!;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Values = new Dictionary<string, object?> { ["A"] = 0.0, ["B"] = 0.0, ["C"] = 0.0, ["D"] = 0.0, ["E"] = 0.0, ["F"] = 0.0, ["G"] = 0.0, ["H"] = 0.0 };
	}

	/// <summary>ent.Values read by the transferer (the entity table's field)</summary>
	protected override object? TblMember( string key ) => key == "Values" ? Values : null;

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_data_store", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_data_store", () => new GmodWireDataStore() );
		duplicator.RegisterEntityClass( "gmod_wire_data_store", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
