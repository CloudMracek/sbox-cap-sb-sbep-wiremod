using System;
using Sandbox;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// GMod's PhysObj over a <see cref="Rigidbody"/>. Approximations, as S&amp;box has no exact equivalent:
/// - GMod's ApplyForceCenter/ApplyForceOffset add an instant impulse (mass * velocity change), so they map
///   to ApplyImpulse/ApplyImpulseAt rather than to ApplyForce, which acts over the physics step.
/// - Mass is overridden through MassOverride (GMod's SetMass sets the body's mass directly).
/// - GetAngleVelocity is local degrees/s as in GMod; the rigidbody's world radians/s is converted.
/// </summary>
sealed class SboxPhysics : IGamePhysics
{
	readonly Rigidbody body;

	public SboxPhysics( Rigidbody body ) => this.body = body;

	public bool IsValid => body.IsValid();

	public Vec3 GetPos() => ToW( body.WorldPosition );
	public Ang GetAngles() => ToW( body.WorldRotation );
	public Vec3 GetVelocity() => ToW( body.Velocity );
	public void SetVelocity( Vec3 v ) => body.Velocity = ToS( v );

	const double RadToDeg = 180 / Math.PI;

	public Vec3 GetAngleVelocity()
		=> ToW( body.WorldRotation.Inverse * body.AngularVelocity ) * RadToDeg;

	public void SetAngleVelocity( Vec3 v )
		=> body.AngularVelocity = body.WorldRotation * ToS( v * (1 / RadToDeg) );

	public void ApplyForceCenter( Vec3 f ) => body.ApplyImpulse( ToS( f ) );
	public void ApplyForceOffset( Vec3 f, Vec3 position ) => body.ApplyImpulseAt( ToS( position ), ToS( f ) );

	public double GetMass() => body.Mass;
	public void SetMass( double mass ) => body.MassOverride = (float)mass;
	public Vec3 GetMassCenter() => ToW( body.MassCenter );
	public Vec3 GetInertia() => body.PhysicsBody is { } b && b.IsValid() ? ToW( b.Inertia ) : Vec3.Zero;
	public bool IsMoveable() => body.MotionEnabled;

	public Vec3 LocalToWorld( Vec3 local ) => ToW( Unscaled( body.GameObject ).PointToWorld( ToS( local ) ) );
	public Vec3 WorldToLocal( Vec3 world ) => ToW( Unscaled( body.GameObject ).PointToLocal( ToS( world ) ) );
}
