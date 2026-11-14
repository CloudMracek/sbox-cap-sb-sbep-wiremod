using System;

namespace Wire.Gmod;

public sealed partial class PhysObj
{
	Vec3 shadowSpeed;

	/// <summary>
	/// PhysObj:ComputeShadowControl(params): the Source shadow controller (vphysics ComputeShadowControl / ComputeController). It is the
	/// engine's own routine; here the controller is rebuilt from what it is documented to do:
	///   fraction = dt / secondstoarrive (1 when secondstoarrive is 0 or below), the wanted speed is delta * fraction / dt, limited to
	///   maxspeed; the body's current speed moves toward it by dampfactor, the change limited by maxspeeddamp; the angle follows the
	///   shortest way by the same fraction, limited by maxangular * dt; beyond teleportdistance the body is placed on the target.
	/// GAP: the exact numerics of vphysics are not in the repo (the source of ComputeController is not public here), so the arrival
	/// curve is the model, not a recording of the engine.
	/// </summary>
	public void ComputeShadowControl( ShadowParams pr )
	{
		var dt = pr.DeltaTime > 0 ? pr.DeltaTime : 1.0 / 66.6666;
		if ( pr.MaxSpeed > 0 || pr.MaxSpeedDamp > 0 || pr.TeleportDistance > 0 ) ShadowPosition( pr, dt );
		ShadowAngle( pr, dt );
	}

	/// <summary>
	/// The position half of the controller. GAP: a table without maxspeed / maxspeeddamp / teleportdistance (the railgun cannon sets only
	/// the angle) leaves the position alone; in vphysics the position target is zero-limited then, so the body is not pulled to pr.Pos.
	/// </summary>
	void ShadowPosition( ShadowParams pr, double dt )
	{
		var p = GetPos();
		var delta = pr.Pos - p;
		if ( pr.TeleportDistance > 0 && delta.Length > pr.TeleportDistance )
		{
			SetPos( pr.Pos ); shadowSpeed = Vec3.Zero; ent.SetAngles( pr.Angle );
			return;
		}
		var fraction = pr.SecondsToArrive > 0 ? Math.Clamp( dt / pr.SecondsToArrive, 0, 1 ) : 1;
		var want = delta * (fraction / dt);
		if ( pr.MaxSpeed > 0 && want.Length > pr.MaxSpeed ) want = want * (pr.MaxSpeed / want.Length);
		var change = (want - shadowSpeed) * Math.Clamp( pr.DampFactor, 0, 1 );
		if ( pr.MaxSpeedDamp > 0 && change.Length > pr.MaxSpeedDamp ) change = change * (pr.MaxSpeedDamp / change.Length);
		shadowSpeed += change;
		// a body that gets closer than the step it would make lands on the target (no overshoot)
		var step = shadowSpeed * dt;
		SetPos( step.Length >= delta.Length ? pr.Pos : p + step );
	}

	void ShadowAngle( ShadowParams pr, double dt )
	{
		var fraction = pr.SecondsToArrive > 0 ? Math.Clamp( dt / pr.SecondsToArrive, 0, 1 ) : 1;
		var a = ent.GetAngles();
		var maxStep = pr.MaxAngular > 0 ? pr.MaxAngular * dt : double.MaxValue;
		ent.SetAngles( new Ang( Turn( a.P, pr.Angle.P, fraction, maxStep ), Turn( a.Y, pr.Angle.Y, fraction, maxStep ), Turn( a.R, pr.Angle.R, fraction, maxStep ) ) );
	}

	static double Turn( double from, double to, double fraction, double maxStep )
	{
		var d = ((to - from) % 360 + 540) % 360 - 180;
		var s = Math.Clamp( d * fraction, -maxStep, maxStep );
		return Math.Abs( s ) >= Math.Abs( d ) ? to : from + s;
	}
}
