using System;
using System.Collections.Generic;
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
	readonly IGameEntity owner;

	public SboxPhysics( Rigidbody body, IGameEntity owner = null ) { this.body = body; this.owner = owner; }

	public void EnableGravity( bool enable ) => body.Gravity = enable;
	public IGameEntity GetEntity() => owner;
	/// <summary>One body per entity (see SboxEntity.GetPhysicsObjectNum): always index 0.</summary>
	public int GetIndex() => 0;

	public bool IsValid => body.IsValid();

	public Vec3 GetPos() => ToW( Pose( body.GameObject ).Position ); // PhysObj:GetPos is the body itself (see SboxConvert.Pose)
	public Ang GetAngles() => ToW( Pose( body.GameObject ).Rotation );
	public Vec3 GetVelocity() => ToW( body.Velocity );
	public void SetVelocity( Vec3 v ) => body.Velocity = ToS( v );
	public void SetPos( Vec3 pos ) => body.WorldPosition = ToS( pos );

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
	/// <summary>PhysObj:EnableMotion(enable): false freezes the body where it is (the interface default did nothing, so a Lua freeze such as CartersRampsDHD's ramp was lost).</summary>
	public void EnableMotion( bool enable ) => body.MotionEnabled = enable;

	public Vec3 LocalToWorld( Vec3 local ) => ToW( Unscaled( body.GameObject ).PointToWorld( ToS( local ) ) );
	public Vec3 WorldToLocal( Vec3 world ) => ToW( Unscaled( body.GameObject ).PointToLocal( ToS( world ) ) );

	// ---- entity.lua (E2) ----

	public Vec3 GetVelocityAtPoint( Vec3 world ) => ToW( body.GetVelocityAtPoint( ToS( world ) ) );
	/// <summary>S&amp;box exposes no collision volume or surface area: nil, as GMod for a body without a mesh.</summary>
	public double? GetVolume() => null;
	public double? GetSurfaceArea() => null;
	/// <summary>No contact stress in S&amp;box: 0.</summary>
	public double GetStress() => 0;
	/// <summary>No friction contact list in S&amp;box: empty.</summary>
	public IReadOnlyList<FrictionContact> GetFrictionSnapshot() => Array.Empty<FrictionContact>();
	public bool IsAsleep() => body.Sleeping;
	public void Wake() => body.Sleeping = false;
	public bool IsGravityEnabled() => body.Gravity;
	/// <summary>No penetration test in S&amp;box: never penetrating.</summary>
	public bool IsPenetrating() => false;
	/// <summary>Approximate: the body's world-aligned bounds, made relative to its position (GMod's are local).</summary>
	public (Vec3 Min, Vec3 Max)? GetAABB()
	{
		if ( body.PhysicsBody is not { } b || !b.IsValid() ) return null;
		var bounds = b.GetBounds();
		var origin = body.WorldPosition;
		return (ToW( bounds.Mins - origin ), ToW( bounds.Maxs - origin ));
	}
	public Vec3 GetInvInertia()
	{
		var i = GetInertia();
		static double Inv( double v ) => v == 0 ? 0 : 1 / v;
		return new Vec3( Inv( i.X ), Inv( i.Y ), Inv( i.Z ) );
	}
	/// <summary>Adds local degrees/s, as GMod, to the body's world radians/s.</summary>
	public void AddAngleVelocity( Vec3 v )
		=> body.AngularVelocity += body.WorldRotation * ToS( v * (1 / RadToDeg) );
}
