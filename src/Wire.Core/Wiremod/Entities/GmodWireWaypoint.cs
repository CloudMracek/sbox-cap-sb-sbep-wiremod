using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_waypoint.lua, whole, in the order of the Lua file.

public class GmodWireWaypoint : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireWaypoint()
	{
		PrintName = "Wire Waypoint Beacon";
		WireDebugName = "Waypoint";
	}

	public Entity? GetNextWaypoint()
	{
		return GetNWEntity( "NextWaypoint" );
	}

	// if CLIENT then
	static readonly MaterialRef physBeamMat = Material( "cable/physbeam" );
	public override void Draw( int flags )
	{
		base.Draw( flags ); // BaseClass.Draw(self)

		var nextWP = GetNextWaypoint();
		if ( IsValid( nextWP ) && (LocalPlayer().GetEyeTrace().Entity == this) && (EyePos().Distance( GetPos() ) < 4096) )
		{
			var start = GetPos();
			var endpos = nextWP!.GetPos();
			var scroll = -3 * CurTime();

			render.SetMaterial( physBeamMat );
			render.DrawBeam( start, endpos, 8, scroll, SourceMath.Length( endpos - start ) / 10 + scroll, new WireColor( 255, 255, 255, 192 ) );
		}
	}

	// return -- No more client

	/// <summary>self.range and self.waypoints (a table of waypoint entities).</summary>
	public double range;
	public List<GmodWireWaypoint> waypoints = null!;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Outputs = Wire_CreateOutputs( this, new[] { "Waypoints [ARRAY]" } );

		waypoints = new List<GmodWireWaypoint> { this };
		Wire_TriggerOutput( this, "Waypoints", Arr( waypoints ) );
	}

	/// <summary>The array wire value of a waypoint table.</summary>
	static List<object?> Arr( List<GmodWireWaypoint> t ) => t.ConvertAll( e => (object?)e );

	public void Setup( double range )
	{
		this.range = range;
	}

	public Vec3 GetBeaconPos( Entity sensor )
	{
		if ( SourceMath.Length( sensor.GetPos() - GetPos() ) < range )
		{
			sensor.Call( "LinkEnt", GetNextWaypoint() );
		}

		return GetPos();
	}
	public Vec3 GetBeaconVelocity( Entity? sensor )
	{
		return GetVelocity();
	}

	public void SetNextWaypoint( Entity? wp )
	{
		var SavedNextWaypoint = GetNextWaypoint();

		if ( SavedNextWaypoint != null && SavedNextWaypoint.IsValid() && SavedNextWaypoint != wp )
		{
			SetNWEntity( "NextWaypoint", wp );

			var waypoints = this.waypoints;
			foreach ( var ent in waypoints ) // for _,ent in ipairs(waypoints) do
			{
				ent.waypoints = new List<GmodWireWaypoint> { ent };
			}

			foreach ( var ent in waypoints )
			{
				ent.SetNextWaypoint( ent.GetNextWaypoint() );
			}

			return;
		}

		SetNWEntity( "NextWaypoint", wp );

		if ( wp is GmodWireWaypoint w && waypoints.Contains( w ) ) return; // table.HasValue(self.waypoints, wp)

		// table.Add(self.waypoints, wp.waypoints): a source that is not a table (NULL has no waypoints) adds nothing
		if ( wp is GmodWireWaypoint wpw ) waypoints.AddRange( wpw.waypoints.ToArray() );
		foreach ( var ent in waypoints.ToArray() )
		{
			ent.waypoints = waypoints;
			Wire_TriggerOutput( ent, "Waypoints", Arr( ent.waypoints ) );
		}
	}

	public override void OnRemove()
	{
		// empty tables on all ents from current table and update all tables

		var waypoints = this.waypoints;
		foreach ( var ent in waypoints )
		{
			ent.waypoints = new List<GmodWireWaypoint> { ent };
		}

		foreach ( var ent in waypoints.ToArray() )
		{
			if ( ent == this || ent.GetNextWaypoint() == this )
			{
				ent.SetNextWaypoint( null ); // NULL
			}
			else if ( ent.IsValid() )
			{
				ent.SetNextWaypoint( ent.GetNextWaypoint() );
			}
		}

		base.OnRemove(); // BaseClass.OnRemove(self)
	}

	// ent:Setup / SetNextWaypoint / GetNextWaypoint / GetBeaconPos / GetBeaconVelocity by name (MakeWireEnt, the waypoint tool, the sensor)
	protected override object? TblMember( string key ) => key == "waypoints" ? Arr( waypoints ) : key == "range" ? range : null;
	public override bool Has( string name ) => name is "Setup" or "SetNextWaypoint" or "GetNextWaypoint" or "GetBeaconPos" or "GetBeaconVelocity" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( System.Convert.ToDouble( args[0] ) ); return null; }
		if ( name == "SetNextWaypoint" ) { SetNextWaypoint( args[0] as Entity ); return null; }
		if ( name == "GetNextWaypoint" ) return GetNextWaypoint();
		if ( name == "GetBeaconPos" ) return GetBeaconPos( (Entity)args[0]! );
		if ( name == "GetBeaconVelocity" ) return GetBeaconVelocity( args.Length > 0 ? args[0] as Entity : null );
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_waypoint", WireLib.MakeWireEnt, "Data", "range")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_waypoint", () => new GmodWireWaypoint() );
		duplicator.RegisterEntityClass( "gmod_wire_waypoint", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "range" );
	}
}
