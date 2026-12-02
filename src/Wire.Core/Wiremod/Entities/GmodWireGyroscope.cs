using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_gyroscope.lua, whole, in the order of the Lua file.

public class GmodWireGyroscope : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireGyroscope()
	{
		PrintName = "Wire Gyroscope";
		WireDebugName = "Gyroscope";
	}

	public override void SetupDataTables()
	{
		NetworkVar( "Bool", 0, "Out180" );
	}

	/// <summary>The accessors self:NetworkVar( "Bool", 0, "Out180" ) makes.</summary>
	public void SetOut180( object? v ) => SetNetworkVar( "Out180", Lua.Truthy( v ) );
	public bool GetOut180() => (bool)GetNetworkVar( "Out180" )!;

	// if CLIENT then
	//handle overlay text client side instead (TAD2020)
	public override void ThinkClient()
	{
		base.ThinkClient();

		if ( GetModel() == "models/bull/various/gyroscope.mdl" )
		{
			var lineOfNodes = WorldToLocal( SourceMath.Normalized( new Vec3( 0, 0, 1 ).Cross( GetUp() ) ) + GetPos() );

			SetPoseParameter( "rot_yaw", math.deg( math.atan2( lineOfNodes.Y, lineOfNodes.X ) ) );
			SetPoseParameter( "rot_roll", -math.deg( math.acos( GetUp().Dot( new Vec3( 0, 0, 1 ) ) ) ) ); // or 0: acos never answers nil
		}

		var ang = GetAngles();
		if ( ang.P < 0 && !GetOut180() ) ang = ang with { P = ang.P + 360 };
		if ( ang.Y < 0 && !GetOut180() ) ang = ang with { Y = ang.Y + 360 };
		if ( ang.R < 0 && !GetOut180() ) ang = ang with { R = ang.R + 360 };
		else if ( ang.R > 180 && GetOut180() ) ang = ang with { R = ang.R - 360 };
		ShowOutput( ang.P, ang.Y, ang.R );

		NextThink( CurTime() + 0.04 );
		// return true
	}

	public void ShowOutput( double p, double y, double r )
	{
		SetOverlayText( gmstring.format( "Angles = %.3f, %.3f, %.3f", p, y, r ) );
	}

	// return  -- No more client
	// end

	// Server

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Outputs = WireLib.CreateSpecialOutputs( this, new[] { "Pitch", "Yaw", "Roll", "Angle" }, new[] { "NORMAL", "NORMAL", "NORMAL", "ANGLE" } );
	}

	public void Setup( object? out180 )
	{
		if ( out180 != null ) SetOut180( out180 );

		Wire_TriggerOutput( this, "Pitch", 0.0 );
		Wire_TriggerOutput( this, "Yaw", 0.0 );
		Wire_TriggerOutput( this, "Roll", 0.0 );
		WireLib.TriggerOutput( this, "Angle", new Ang( 0, 0, 0 ) );
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		var ang = GetAngles();
		if ( ang.P < 0 && !GetOut180() ) ang = ang with { P = ang.P + 360 };
		if ( ang.Y < 0 && !GetOut180() ) ang = ang with { Y = ang.Y + 360 };
		if ( ang.R < 0 && !GetOut180() ) ang = ang with { R = ang.R + 360 };
		else if ( ang.R > 180 && GetOut180() ) ang = ang with { R = ang.R - 360 };
		Wire_TriggerOutput( this, "Pitch", ang.P );
		Wire_TriggerOutput( this, "Yaw", ang.Y );
		Wire_TriggerOutput( this, "Roll", ang.R );
		Wire_TriggerOutput( this, "Angle", new Ang( ang.P, ang.Y, ang.R ) );
		//now handled client side (TAD2020)
		//self:ShowOutput(ang.p, ang.y, ang.r)

		NextThink( CurTime() + 0.04 );
		return true;
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( args.Length > 0 ? args[0] : null ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_gyroscope", WireLib.MakeWireEnt, "Data", "out180")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_gyroscope", () => new GmodWireGyroscope() );
		duplicator.RegisterEntityClass( "gmod_wire_gyroscope", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "out180" );
	}
}
