using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_gps: outputs its position and a ring of stored positions to recall.</summary>
public class WireGps : WireDevice
{
	public override string ClassName => "gmod_wire_gps";
	public override string PrintName => "Wire GPS";
	public override string WireDebugName => "GPS";

	readonly List<Vec3> stored = new();
	int index;

	public WireGps( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Store/Save Pos", "Next", "Remove Save Position" } );
		WireLib.CreateOutputs( this, new[] { "X", "Y", "Z", "Vector [VECTOR]", "Recall X", "Recall Y", "Recall Z", "Recall Vector [VECTOR]", "Current Memory" } );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		foreach ( var n in new[] { "X", "Y", "Z", "Recall X", "Recall Y", "Recall Z", "Current Memory" } ) WireLib.TriggerOutput( this, n, 0.0 );
		WireLib.TriggerOutput( this, "Vector", default( Vec3 ) );
		WireLib.TriggerOutput( this, "Recall Vector", default( Vec3 ) );
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( (double)value == 0 ) return;
		if ( iname == "Store/Save Pos" )
		{
			stored.Add( GameEntity?.GetPos() ?? default );
			index++;
		}
		else if ( iname == "Next" )
		{
			if ( stored.Count > 0 ) index = index < stored.Count ? index + 1 : 1;
		}
		else if ( iname == "Remove Save Position" )
		{
			if ( index != 0 && index <= stored.Count ) stored.RemoveAt( index - 1 );
			if ( index == 1 && stored.Count == 0 ) index = 0;
			if ( index == stored.Count + 1 ) index--;
		}
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		var pos = GameEntity?.GetPos() ?? default;
		WireLib.TriggerOutput( this, "X", pos.X );
		WireLib.TriggerOutput( this, "Y", pos.Y );
		WireLib.TriggerOutput( this, "Z", pos.Z );
		WireLib.TriggerOutput( this, "Vector", pos );
		WireLib.TriggerOutput( this, "Current Memory", (double)index );
		var recall = index > 0 && index <= stored.Count ? stored[index - 1] : default;
		WireLib.TriggerOutput( this, "Recall X", recall.X );
		WireLib.TriggerOutput( this, "Recall Y", recall.Y );
		WireLib.TriggerOutput( this, "Recall Z", recall.Z );
		WireLib.TriggerOutput( this, "Recall Vector", recall );
		// The client Think of the Lua entity shows this overlay; here both sides are one process.
		SetOverlayText( G.Fmt( "Position = %0.3f, %0.3f, %0.3f", G.Round( pos.X, 3 ), G.Round( pos.Y, 3 ), G.Round( pos.Z, 3 ) ) );
		NextThink( World.CurTime + 0.04 );
		return true;
	}
}

/// <summary>gmod_wire_speedometer: speed (Out/MPH/KPH) or local velocity (X/Y/Z), optionally angular velocity.</summary>
public class WireSpeedometer : WireDevice
{
	public override string ClassName => "gmod_wire_speedometer";
	public override string PrintName => "Wire Speedometer";
	public override string WireDebugName => "Speedo";

	bool xyzMode, angVel;

	public WireSpeedometer( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Out", "MPH", "KPH" } );
		GameEntity?.SetModel( "models/jaanus/wiretool/wiretool_speed.mdl" );
	}

	public void Setup( bool xyz, bool ang )
	{
		xyzMode = xyz;
		angVel = ang;
		var outs = xyz ? new List<string> { "X", "Y", "Z" } : new List<string> { "Out", "MPH", "KPH" };
		if ( ang ) outs.AddRange( new[] { "AngVel_P", "AngVel_Y", "AngVel_R" } );
		WireLib.AdjustOutputs( this, outs );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "xyz_mode", Flag( s, "z_only", false ) ), Flag( s, "ang_vel", Flag( s, "AngVel", false ) ) );
	public override Dictionary<string, object> Settings => new() { ["xyz_mode"] = xyzMode, ["ang_vel"] = angVel };

	Vec3 LocalVelocity()
	{
		var e = GameEntity!;
		return e.WorldToLocal( SourceMath.Add( e.GetVelocity(), e.GetPos() ) );
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		var e = GameEntity;
		if ( e != null )
		{
			if ( xyzMode )
			{
				var l = LocalVelocity();
				WireLib.TriggerOutput( this, "X", -l.Y );
				WireLib.TriggerOutput( this, "Y", l.X );
				WireLib.TriggerOutput( this, "Z", l.Z );
				SetOverlayText( G.Fmt( "Velocity = %.3f,%.3f,%.3f", -l.Y, l.X, l.Z ) );
			}
			else
			{
				double v = SourceMath.Length( e.GetVelocity() );
				WireLib.TriggerOutput( this, "Out", v );
				WireLib.TriggerOutput( this, "MPH", v * 3600 / 63360 * 0.75 );
				WireLib.TriggerOutput( this, "KPH", v * 3600 * 0.0000254 * 0.75 );
				SetOverlayText( "Speed = " + Lua.Num( G.Round( v, 3 ) ) );
			}
			if ( angVel && e.GetPhysicsObject() is { } phys )
			{
				var a = phys.GetAngleVelocity();
				// the Lua comment admits these are mismatched; kept as is
				WireLib.TriggerOutput( this, "AngVel_P", a.Y );
				WireLib.TriggerOutput( this, "AngVel_Y", a.Z );
				WireLib.TriggerOutput( this, "AngVel_R", a.X );
			}
		}
		NextThink( World.CurTime + 0.04 );
		return true;
	}
}

/// <summary>gmod_wire_gyroscope: outputs its angles, 0..360 or -180..180.</summary>
public class WireGyroscope : WireDevice
{
	public override string ClassName => "gmod_wire_gyroscope";
	public override string PrintName => "Wire Gyroscope";
	public override string WireDebugName => "Gyroscope";

	public bool Out180;

	public WireGyroscope( WireWorld w ) : base( w )
		=> WireLib.CreateOutputs( this, new[] { "Pitch", "Yaw", "Roll", "Angle [ANGLE]" } );

	public void Setup( bool? out180 )
	{
		if ( out180 != null ) Out180 = out180.Value;
		WireLib.TriggerOutput( this, "Pitch", 0.0 );
		WireLib.TriggerOutput( this, "Yaw", 0.0 );
		WireLib.TriggerOutput( this, "Roll", 0.0 );
		WireLib.TriggerOutput( this, "Angle", new Ang( 0, 0, 0 ) );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.ContainsKey( "out180" ) ? Flag( s, "out180", false ) : null );
	public override Dictionary<string, object> Settings => new() { ["out180"] = Out180 };

	public override bool WantsThink => true;
	public override bool Think()
	{
		var ang = GameEntity?.GetAngles() ?? default;
		double p = ang.P, y = ang.Y, r = ang.R;
		if ( p < 0 && !Out180 ) p += 360;
		if ( y < 0 && !Out180 ) y += 360;
		if ( r < 0 && !Out180 ) r += 360;
		else if ( r > 180 && Out180 ) r -= 360;
		WireLib.TriggerOutput( this, "Pitch", p );
		WireLib.TriggerOutput( this, "Yaw", y );
		WireLib.TriggerOutput( this, "Roll", r );
		WireLib.TriggerOutput( this, "Angle", new Ang( p, y, r ) );
		// the Lua client Think writes this overlay
		SetOverlayText( G.Fmt( "Angles = %.3f, %.3f, %.3f", p, y, r ) );
		NextThink( World.CurTime + 0.04 );
		return true;
	}
}
