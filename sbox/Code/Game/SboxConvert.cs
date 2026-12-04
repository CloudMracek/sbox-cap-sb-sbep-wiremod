using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Value conversions between wire (doubles, GMod naming) and S&amp;box (floats). Both use inches with
/// x forward, y left, z up, and pitch-down-positive angles, so no axis or unit change is needed.
/// </summary>
static class SboxConvert
{
	public static Vector3 ToS( Vec3 v ) => new( (float)v.X, (float)v.Y, (float)v.Z );
	public static Vec3 ToW( Vector3 v ) => new( v.x, v.y, v.z );
	public static Angles ToS( Ang a ) => new( (float)a.P, (float)a.Y, (float)a.R );
	public static Ang ToW( Angles a ) => new( a.pitch, a.yaw, a.roll );
	public static Rotation Rot( Ang a ) => Rotation.From( ToS( a ) );
	public static Ang ToW( Rotation r ) => ToW( r.Angles() );

	/// <summary>An object's world transform without its scale: GMod's LocalToWorld ignores model scale.</summary>
	public static Transform Unscaled( GameObject go ) => go.WorldTransform.WithScale( 1 );

	/// <summary>
	/// The pose GetPos/GetAngles report. Source copies a vphysics object's pose into the entity origin right after every
	/// simulation step (CBaseEntity::VPhysicsUpdate), so Lua reads the body where it is now. The GameObject transform of a
	/// Rigidbody shows the body one step late (measured: transform at step n = body at step n-1 while falling), so an object
	/// with a physics body reports the body's transform; anything else its unscaled world transform.
	/// </summary>
	public static Transform Pose( GameObject go )
		=> go.GetComponent<Rigidbody>()?.PhysicsBody is { } b && b.IsValid() ? new Transform( b.Position, b.Rotation ) : Unscaled( go );
}
