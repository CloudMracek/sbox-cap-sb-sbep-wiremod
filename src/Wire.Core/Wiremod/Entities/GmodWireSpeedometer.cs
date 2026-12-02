using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_speedometer.lua, whole, in the order of the Lua file.

public class GmodWireSpeedometer : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS("base_wire_entity")
	public GmodWireSpeedometer()
	{
		PrintName = "Wire Speedometer";
		WireDebugName = "Speedo";
	}

	// if CLIENT then return end

	public override void Initialize()
	{
		SetModel( "models/jaanus/wiretool/wiretool_speed.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		WireLib.CreateOutputs( this, new[] { "Out", "MPH", "KPH" } );
	}

	/// <summary>self.z_only, self.XYZMode, self.AngVel: fields of the entity table (the duplicator saves z_only and AngVel).</summary>
	public object? z_only { get => this["z_only"]; set => this["z_only"] = value; }
	public object? XYZMode { get => this["XYZMode"]; set => this["XYZMode"] = value; }
	public object? AngVel { get => this["AngVel"]; set => this["AngVel"] = value; }

	public void Setup( object? xyz_mode, object? ang_vel )
	{
		z_only = xyz_mode; // Was renamed but kept for backwards compat
		XYZMode = xyz_mode;
		AngVel = ang_vel;

		var outputs = Lua.Truthy( xyz_mode ) ? new List<string> { "X", "Y", "Z" } : new List<string> { "Out", "MPH", "KPH" };
		if ( Lua.Truthy( ang_vel ) ) outputs.AddRange( new[] { "AngVel_P", "AngVel_Y", "AngVel_R" } ); // table.Add

		WireLib.AdjustOutputs( this, outputs );
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		// local tab = self:GetTable()

		if ( Lua.Truthy( XYZMode ) )
		{
			var velocity = GetVelocity();
			velocity = velocity + GetPos(); // velocity:Add(self:GetPos())

			var (x, y, z) = WorldToLocal( velocity ); // :Unpack()
			WireLib.TriggerOutput( this, "X", -y );
			WireLib.TriggerOutput( this, "Y", x );
			WireLib.TriggerOutput( this, "Z", z );
		}
		else
		{
			var velocity = GetVelocity().Length;
			WireLib.TriggerOutput( this, "Out", velocity ); // vel = Source Units / sec, Source Units = Inch * 0.75 , more info here: https://developer.valvesoftware.com/wiki/Dimensions#Map_Grid_Units:_quick_reference
			WireLib.TriggerOutput( this, "MPH", velocity * 3600 / 63360 * 0.75 );
			WireLib.TriggerOutput( this, "KPH", velocity * 3600 * 0.0000254 * 0.75 );
		}

		if ( Lua.Truthy( AngVel ) )
		{
			// These are incorrect values ​​for the outputs, but has it always been this way? Does this even work?
			var (p, y, r) = GetPhysicsObject()!.GetAngleVelocity(); // :Unpack()
			WireLib.TriggerOutput( this, "AngVel_P", y );
			WireLib.TriggerOutput( this, "AngVel_Y", r );
			WireLib.TriggerOutput( this, "AngVel_R", p );
		}

		NextThink( CurTime() + 0.04 );

		return true;
	}

	public override bool HasPrepareOverlayData => true;
	public override void PrepareOverlayData()
	{
		if ( Lua.Truthy( XYZMode ) )
		{
			var velocity = GetVelocity();
			velocity = velocity + GetPos(); // velocity:Add(self:GetPos())

			var (x, y, z) = WorldToLocal( velocity ); // :Unpack()
			SetOverlayText( gmstring.format( "Velocity = %.3f,%.3f,%.3f", -y, x, z ) );
		}
		else
		{
			SetOverlayText( "Speed = " + Lua.ToStr( math.Round( GetVelocity().Length, 3 ) ) );
		}
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( args.Length > 0 ? args[0] : null, args.Length > 1 ? args[1] : null ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_speedometer", WireLib.MakeWireEnt, "Data", "z_only", "AngVel")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_speedometer", () => new GmodWireSpeedometer() );
		duplicator.RegisterEntityClass( "gmod_wire_speedometer", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "z_only", "AngVel" );
	}
}
