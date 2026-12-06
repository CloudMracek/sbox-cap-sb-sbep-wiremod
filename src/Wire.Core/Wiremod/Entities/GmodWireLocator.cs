using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_locator.lua, whole, in the order of the Lua file.

public class GmodWireLocator : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireLocator()
	{
		PrintName = "Wire Locator Beacon";
		WireDebugName = "Locator";
	}

	// if CLIENT then return end -- No more client

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
	}

	public Vec3 GetBeaconPos( Entity? sensor )
	{
		return GetPos();
	}
	public Vec3 GetBeaconVelocity( Entity? sensor )
	{
		return GetVelocity();
	}

	// ent:GetBeaconPos / GetBeaconVelocity by name (the sensor)
	public override bool Has( string name ) => name is "GetBeaconPos" or "GetBeaconVelocity" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "GetBeaconPos" ) return GetBeaconPos( args.Length > 0 ? args[0] as Entity : null );
		if ( name == "GetBeaconVelocity" ) return GetBeaconVelocity( args.Length > 0 ? args[0] as Entity : null );
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_locator", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_locator", () => new GmodWireLocator() );
		duplicator.RegisterEntityClass( "gmod_wire_locator", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
