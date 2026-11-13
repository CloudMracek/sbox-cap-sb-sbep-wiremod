using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>What a beacon sensor can lock on to: ENT:GetBeaconPos(sensor) and ENT:GetBeaconVelocity(sensor).</summary>
public interface IBeacon
{
	bool IsValid { get; }
	Vec3 GetBeaconPos( WireSensor sensor );
	Vec3 GetBeaconVelocity( WireSensor sensor );
}

/// <summary>gmod_wire_locator: a plain beacon at its own position.</summary>
public class WireLocator : WireDevice, IBeacon
{
	public override string ClassName => "gmod_wire_locator";
	public override string PrintName => "Wire Locator Beacon";
	public override string WireDebugName => "Locator";

	public WireLocator( WireWorld w ) : base( w ) { }

	public Vec3 GetBeaconPos( WireSensor sensor ) => GameEntity?.GetPos() ?? default;
	public Vec3 GetBeaconVelocity( WireSensor sensor ) => GameEntity?.GetVelocity() ?? default;
}

/// <summary>gmod_wire_sensor: reports distance, offset, bearing, world position, direction and velocity of the linked beacon.</summary>
public class WireSensor : WireDevice
{
	public override string ClassName => "gmod_wire_sensor";
	public override string PrintName => "Wire Beacon Sensor";
	public override string WireDebugName => "Beacon Sensor";

	public const string Model = "models/props_lab/huladoll.mdl";

	public bool XyzMode, OutDist, OutBrng, GpsCord, DirectionVector, DirectionNormalized, TargetVelocity, VelocityNormalized;
	public IBeacon? ToSense { get; private set; }
	public bool Active { get; private set; }

	public WireSensor( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Target" } );
		WireLib.CreateOutputs( this, new[] { "Out" } );
	}

	public void Setup( bool xyzMode, bool outdist, bool outbrng, bool gpscord, bool directionVector, bool directionNormalized, bool targetVelocity, bool velocityNormalized )
	{
		if ( !xyzMode && !outdist && !outbrng && !gpscord && !directionVector && !targetVelocity ) outdist = true;
		XyzMode = xyzMode; OutDist = outdist; OutBrng = outbrng; GpsCord = gpscord;
		DirectionVector = directionVector; DirectionNormalized = directionNormalized;
		TargetVelocity = targetVelocity; VelocityNormalized = velocityNormalized;

		var onames = new List<string>();
		if ( outdist ) onames.Add( "Distance" );
		if ( xyzMode ) { onames.Add( "X" ); onames.Add( "Y" ); onames.Add( "Z" ); }
		if ( outbrng ) { onames.Add( "Bearing" ); onames.Add( "Elevation" ); }
		if ( gpscord ) { onames.Add( "World_X" ); onames.Add( "World_Y" ); onames.Add( "World_Z" ); }
		if ( directionVector ) { onames.Add( "Direction_X" ); onames.Add( "Direction_Y" ); onames.Add( "Direction_Z" ); }
		if ( targetVelocity ) { onames.Add( "Velocity_X" ); onames.Add( "Velocity_Y" ); onames.Add( "Velocity_Z" ); }
		WireLib.AdjustOutputs( this, onames );
		TriggerOutputs( 0, SourceMath.Ang( 0, 0, 0 ), default, default, default, default );
		ShowOutput();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		GameEntity?.SetModel( Model );
		Setup( Flag( s, "xyz_mode", false ), Flag( s, "outdist", false ), Flag( s, "outbrng", false ), Flag( s, "gpscord", false ),
			Flag( s, "direction_vector", false ), Flag( s, "direction_normalized", false ), Flag( s, "target_velocity", false ), Flag( s, "velocity_normalized", false ) );
	}

	public override Dictionary<string, object> Settings => new()
	{
		["xyz_mode"] = B( XyzMode ), ["outdist"] = B( OutDist ), ["outbrng"] = B( OutBrng ), ["gpscord"] = B( GpsCord ),
		["direction_vector"] = B( DirectionVector ), ["direction_normalized"] = B( DirectionNormalized ),
		["target_velocity"] = B( TargetVelocity ), ["velocity_normalized"] = B( VelocityNormalized ),
	};
	static object B( bool v ) => v ? 1.0 : 0.0;

	public override bool WantsThink => true;
	public override bool Think()
	{
		if ( ToSense is not { IsValid: true } ) return false;
		if ( !Active ) return false;
		var self = GameEntity;
		if ( self == null ) return false;
		double dist = 0;
		Vec3 distc = default, gpscords = default, dirvec = default, velo = default;
		var brng = SourceMath.Ang( 0, 0, 0 );
		var myPos = self.GetPos();
		var beaconPos = ToSense.GetBeaconPos( this );
		if ( OutDist ) dist = SourceMath.Length( SourceMath.Sub( beaconPos, myPos ) );
		if ( XyzMode )
		{
			var d = self.WorldToLocal( beaconPos );
			distc = SourceMath.Vec( -d.Y, d.X, d.Z );
		}
		if ( OutBrng ) brng = SourceMath.VectorAngles( self.WorldToLocal( beaconPos ) );
		if ( GpsCord ) gpscords = beaconPos;
		if ( DirectionVector )
		{
			dirvec = SourceMath.Sub( beaconPos, myPos );
			if ( DirectionNormalized ) dirvec = SourceMath.Normalized( dirvec );
		}
		if ( TargetVelocity )
		{
			// the beacon may have been unlinked by its own GetBeaconPos (a waypoint reaching its range)
			if ( ToSense == null ) return false;
			velo = ToSense.GetBeaconVelocity( this );
			if ( VelocityNormalized ) velo = SourceMath.Normalized( velo );
		}
		TriggerOutputs( dist, brng, distc, gpscords, dirvec, velo );
		ShowOutput();
		NextThink( World.CurTime + 0.04 );
		return true;
	}

	void ShowOutput()
	{
		string txt = "";
		double O( string n ) => (double)Outputs![n].Value;
		if ( OutDist ) txt = G.Fmt( "%s\nDistance = %.3f", txt, O( "Distance" ) );
		if ( XyzMode ) txt = G.Fmt( "%s\nOffset = %.3f, %.3f, %.3f", txt, O( "X" ), O( "Y" ), O( "Z" ) );
		if ( OutBrng ) txt = G.Fmt( "%s\nBearing = %.3f, %.3f", txt, O( "Bearing" ), O( "Elevation" ) );
		if ( GpsCord ) txt = G.Fmt( "%s\nWorldPos = %.3f, %.3f, %.3f", txt, O( "World_X" ), O( "World_Y" ), O( "World_Z" ) );
		if ( DirectionVector ) txt = G.Fmt( "%s\nDirectionVector = %.3f, %.3f, %.3f", txt, O( "Direction_X" ), O( "Direction_Y" ), O( "Direction_Z" ) );
		if ( TargetVelocity ) txt = G.Fmt( "%s\nTargetVelocity = %.3f, %.3f, %.3f", txt, O( "Velocity_X" ), O( "Velocity_Y" ), O( "Velocity_Z" ) );
		SetOverlayText( txt.Substring( 1 ) ); // cut off the first \n
	}

	void TriggerOutputs( double dist, Ang brng, Vec3 distc, Vec3 gpscords, Vec3 dirvec, Vec3 velo )
	{
		if ( OutDist ) WireLib.TriggerOutput( this, "Distance", dist );
		if ( XyzMode )
		{
			WireLib.TriggerOutput( this, "X", distc.X );
			WireLib.TriggerOutput( this, "Y", distc.Y );
			WireLib.TriggerOutput( this, "Z", distc.Z );
		}
		if ( GpsCord )
		{
			WireLib.TriggerOutput( this, "World_X", gpscords.X );
			WireLib.TriggerOutput( this, "World_Y", gpscords.Y );
			WireLib.TriggerOutput( this, "World_Z", gpscords.Z );
		}
		if ( OutBrng )
		{
			double pitch = brng.P, yaw = brng.Y;
			if ( pitch > 180 ) pitch -= 360;
			if ( yaw > 180 ) yaw -= 360;
			WireLib.TriggerOutput( this, "Bearing", -yaw );
			WireLib.TriggerOutput( this, "Elevation", -pitch );
		}
		if ( DirectionVector )
		{
			WireLib.TriggerOutput( this, "Direction_X", dirvec.X );
			WireLib.TriggerOutput( this, "Direction_Y", dirvec.Y );
			WireLib.TriggerOutput( this, "Direction_Z", dirvec.Z );
		}
		if ( TargetVelocity )
		{
			WireLib.TriggerOutput( this, "Velocity_X", velo.X );
			WireLib.TriggerOutput( this, "Velocity_Y", velo.Y );
			WireLib.TriggerOutput( this, "Velocity_Z", velo.Z );
		}
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname != "Target" ) return;
		var src = Inputs!["Target"].Src as IBeacon;
		if ( !ReferenceEquals( ToSense, src ) ) LinkEnt( src );
	}

	/// <summary>ENT:LinkEnt(beacon): only things with GetBeaconPos; the marks (WireLib.SendMarks) are the host's.</summary>
	public (bool Ok, string? Error) LinkEnt( IBeacon? beacon )
	{
		if ( beacon is { IsValid: true } )
		{
			ToSense = beacon;
			Active = true;
			return (true, null);
		}
		UnlinkEnt();
		return (false, "Must link to ent that outputs BeaconPos");
	}

	public bool UnlinkEnt()
	{
		ToSense = null;
		Active = false;
		return true;
	}
}

/// <summary>gmod_wire_waypoint: a beacon that hands the sensor on to the next waypoint once it is within range.</summary>
public class WireWaypoint : WireDevice, IBeacon
{
	public override string ClassName => "gmod_wire_waypoint";
	public override string PrintName => "Wire Waypoint Beacon";
	public override string WireDebugName => "Waypoint";

	public double Range;
	/// <summary>The "NextWaypoint" network entity.</summary>
	public WireWaypoint? NextWaypoint { get; private set; }
	/// <summary>self.waypoints: the chain this waypoint belongs to (entity references), shared by all of its members.</summary>
	List<object> waypoints;

	public IReadOnlyList<object> Waypoints => waypoints;

	public WireWaypoint( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Waypoints [ARRAY]" } );
		waypoints = new List<object> { WireEntityRef.Of( this ) };
		WireLib.TriggerOutput( this, "Waypoints", waypoints );
	}

	public void Setup( double range ) => Range = range;
	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Num( s, "range", 0 ) );
	public override Dictionary<string, object> Settings => new() { ["range"] = Range };

	public Vec3 GetBeaconPos( WireSensor sensor )
	{
		var mine = GameEntity?.GetPos() ?? default;
		if ( sensor.GameEntity is { } se && SourceMath.Length( SourceMath.Sub( se.GetPos(), mine ) ) < Range )
			sensor.LinkEnt( NextWaypoint );
		return mine;
	}

	public Vec3 GetBeaconVelocity( WireSensor sensor ) => GameEntity?.GetVelocity() ?? default;

	static WireWaypoint? Node( object o ) => (o as WireEntityRef)?.Target as WireWaypoint;

	public void SetNextWaypoint( WireWaypoint? wp )
	{
		var saved = NextWaypoint;
		if ( saved is { IsValid: true } && !ReferenceEquals( saved, wp ) )
		{
			NextWaypoint = wp;
			var chain = waypoints;
			foreach ( var o in chain ) if ( Node( o ) is { } e ) e.waypoints = new List<object> { WireEntityRef.Of( e ) };
			foreach ( var o in chain ) if ( Node( o ) is { } e ) e.SetNextWaypoint( e.NextWaypoint );
			return;
		}

		NextWaypoint = wp;
		var me = waypoints;
		if ( wp != null && me.Contains( WireEntityRef.Of( wp ) ) ) return;

		// table.Add( self.waypoints, wp.waypoints ): nothing is added for NULL
		if ( wp != null ) me.AddRange( wp.waypoints.ToArray() );
		foreach ( var o in me.ToArray() )
		{
			if ( Node( o ) is not { } ent ) continue;
			ent.waypoints = me;
			WireLib.TriggerOutput( ent, "Waypoints", ent.waypoints );
		}
	}

	protected override void OnRemove()
	{
		var chain = waypoints;
		foreach ( var o in chain ) if ( Node( o ) is { } e ) e.waypoints = new List<object> { WireEntityRef.Of( e ) };
		foreach ( var o in chain )
		{
			if ( Node( o ) is not { } ent ) continue;
			if ( ReferenceEquals( ent, this ) || ReferenceEquals( ent.NextWaypoint, this ) ) ent.SetNextWaypoint( null );
			else if ( ent.IsValid ) ent.SetNextWaypoint( ent.NextWaypoint );
		}
	}
}
