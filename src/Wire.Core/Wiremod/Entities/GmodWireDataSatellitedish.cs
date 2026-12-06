using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_data_satellitedish.lua, whole, in the order of the Lua file.

public class GmodWireDataSatellitedish : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireDataSatellitedish()
	{
		PrintName = "Wire Data Satellite Dish";
		WireDebugName = "Satellite Dish";
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.Transmitter</summary>
	public Entity? Transmitter;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		ShowOutput();
	}

	public (bool, string?) LinkEnt( Entity? transmitter )
	{
		if ( !IsValid( transmitter ) || transmitter!.GetClass() != "gmod_wire_data_transferer" )
		{
			return (false, "Satellite Dishes can only be linked to Wire Data Transferers!");
		}
		Transmitter = transmitter;
		ShowOutput();
		WireLib.SendMarks( this, new List<Entity> { transmitter } );
		return (true, null);
	}

	public bool UnlinkEnt()
	{
		Transmitter = null;
		ShowOutput();
		WireLib.SendMarks( this, new List<Entity>() );
		return true;
	}

	public void ShowOutput()
	{
		SetOverlayText( IsValid( Transmitter ) ? "Linked" : "Unlinked" );
	}

	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self) or {}
		if ( IsValid( Transmitter ) )
		{
			info["Transmitter"] = (double)Transmitter!.EntIndex();
		}
		return info;
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		Transmitter = GetEntByID( info.GetValueOrDefault( "Transmitter" ) );
		ShowOutput();
	}

	// ent:LinkEnt / ent:UnlinkEnt by name (the tools)
	public override bool Has( string name ) => name is "LinkEnt" or "UnlinkEnt" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "LinkEnt" )
		{
			var (ok, err) = LinkEnt( args.Length > 0 ? args[0] as Entity : null );
			return err == null ? ok : new object?[] { ok, err };
		}
		if ( name == "UnlinkEnt" ) return UnlinkEnt();
		return base.Call( name, args );
	}

	/// <summary>ent.Transmitter read by the transferer (the entity table's field)</summary>
	protected override object? TblMember( string key ) => key == "Transmitter" ? Transmitter : null;

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_data_satellitedish", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_data_satellitedish", () => new GmodWireDataSatellitedish() );
		duplicator.RegisterEntityClass( "gmod_wire_data_satellitedish", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
