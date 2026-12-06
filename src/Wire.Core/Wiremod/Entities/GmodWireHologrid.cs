using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_hologrid.lua, whole, in the order of the Lua file.

public class GmodWireHologrid : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireHologrid()
	{
		PrintName = "Wire Holo Grid";
		WireDebugName = "Holo Grid";
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.usesgps, self.reference</summary>
	public bool usesgps;
	public Entity? reference;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Setup( false );

		// create inputs.
		Inputs = WireLib.CreateSpecialInputs( this, new[] { "UseGPS", "Reference" }, new[] { "NORMAL", "ENTITY" } );
		reference = this;
	}

	public void Setup( object? UseGPS )
	{
		if ( Lua.Truthy( UseGPS ) )
		{
			usesgps = true;
			SetNWEntity( "reference", ents.GetByIndex( -1 ) );
			SetOverlayText( "(GPS)" );
		}
		else
		{
			usesgps = false;
			SetNWEntity( "reference", reference );
			SetOverlayText( "(Local)" );
		}
	}

	public override void TriggerInput( string inputname, object? value )
	{
		// store values.
		if ( inputname == "UseGPS" )
		{
			Setup( value is not 0.0 );
		}
		else if ( inputname == "Reference" )
		{
			if ( IsValid( value as Entity ) )
			{
				reference = (Entity)value!;
			}
			else
			{
				reference = this;
			}
			Setup( usesgps );
		}
	}

	public override void Use( Entity? activator, Entity? caller )
	{
		if ( caller!.IsPlayer() ) Setup( !usesgps );
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update); the entity keeps usegps as the duplicator copies it (self.usegps)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( args.Length > 0 ? args[0] : null ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_hologrid", WireLib.MakeWireEnt, "Data", "usegps")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_hologrid", () => new GmodWireHologrid() );
		duplicator.RegisterEntityClass( "gmod_wire_hologrid", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "usegps" );
	}

	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo() ?? new Dictionary<string, object?>(); // BaseClass.BuildDupeInfo(self) or {}

		info["hologrid_usegps"] = usesgps ? 1.0 : 0.0;

		if ( IsValid( reference ) )
		{
			info["reference"] = (double)reference!.EntIndex();
		}
		else
		{
			info["reference"] = null;
		}

		return info;
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		reference = GetEntByID( info.GetValueOrDefault( "reference" ) ); // GetEntByID(info.reference, self): the second argument is not used by the callers
		Setup( !Equals( info.GetValueOrDefault( "hologrid_usegps" ), 0.0 ) );
	}
}
