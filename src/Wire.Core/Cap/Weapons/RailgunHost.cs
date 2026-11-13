using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Cap.Weapons;

/// <summary>State of one stationary_railgun (wire mode of stationary_railgun.lua).</summary>
public sealed class RailgunState
{
	public double Pitch = 15, Yaw, NextShot;
	public int Bullets = 1000;
	public bool Active, Fire, Reload, Reloading, CanFire = true;
	public Vec3? TargetVector;
	public IGameEntity? TargetEntity;
}

/// <summary>Wire-driven stationary railgun: aims the barrel 0.5 deg per think inside pitch 15..85, fires hitscan bullets (damage 10, spread 0.01) while Fire is held and ammo remains.</summary>
public sealed class RailgunHost
{
	const string Key = "cap.railgun.host";
	const double Damage = 10;
	readonly WireWorld world;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, RailgunState> states = new();
	readonly Random rng = new( 17 );
	public int Shots;

	RailgunHost( WireWorld w ) { world = w; w.AddThinkHook( Key, Tick ); }

	public static RailgunHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (RailgunHost)h;
		var host = new RailgunHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.ClassName == "stationary_railgun";
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d ) { devices.Remove( d ); states.Remove( d ); }
	public RailgunState Of( CapEntityDevice d ) => states.TryGetValue( d, out var s ) ? s : states[d] = new RailgunState();

	public bool Input( CapEntityDevice d, string name, object value )
	{
		var s = Of( d );
		double v = value is double x ? x : 0;
		switch ( name )
		{
			case "Fire": s.Fire = v == 1; return true;
			case "Active": s.Active = v == 1; return true;
			case "Reload": s.Reload = v == 1; return true;
			case "Vector": s.TargetVector = value as Vec3?; return true;
			case "Entity": s.TargetEntity = value is WireEntityRef { Target: IGameEntity ge } ? ge : value as IGameEntity; return true;
		}
		return false;
	}

	/// <summary>The barrel direction (the negated cannon forward) for the current pitch and yaw, relative to the stand.</summary>
	public static Vec3 Barrel( IGameEntity stand, RailgunState s )
	{
		var p = s.Pitch * Math.PI / 180; var y = (s.Yaw - 180) * Math.PI / 180;
		var f = stand.GetForward(); var left = stand.GetRight() * -1; var u = stand.GetUp();
		return f * (Math.Cos( p ) * Math.Cos( y )) + left * (Math.Cos( p ) * Math.Sin( y )) + u * Math.Sin( p );
	}

	static double Approach( double cur, double target, double step ) => Math.Abs( target - cur ) <= step ? target : cur + Math.Sign( target - cur ) * step;
	static double NormAngle( double a ) { a %= 360; if ( a > 180 ) a -= 360; else if ( a < -180 ) a += 360; return a; }
	static double ApproachAngle( double cur, double target, double step ) => cur + Math.Clamp( NormAngle( target - cur ), -step, step );

	void Tick()
	{
		if ( world.Game == null ) return;
		devices.RemoveAll( x => !x.IsValid );
		foreach ( var d in devices )
		{
			if ( d.GameEntity is not { IsValid: true } e ) continue;
			var s = Of( d );
			Think( d, e, s );
		}
	}

	void Think( CapEntityDevice d, IGameEntity e, RailgunState s )
	{
		if ( s.Active )
		{
			if ( s.Reload && s.Bullets == 0 ) s.Reloading = true;
			s.Reload = false;
		}
		if ( s.Reloading )
		{
			s.Bullets += 25;
			if ( s.Bullets > 1000 ) { s.Bullets = 1000; s.Reloading = false; s.CanFire = true; }
			WireLib.TriggerOutput( d, "Ammo", (double)s.Bullets );
		}
		if ( !s.CanFire && world.CurTime >= s.NextShot && !s.Reloading ) s.CanFire = true;
		if ( !s.Active ) return;
		var pos = e.GetPos() + e.GetUp() * 60;
		if ( s.Fire && s.CanFire && s.Bullets > 0 ) Shoot( d, e, s, pos );
		Vec3? target = s.TargetEntity is { IsValid: true } te ? te.LocalToWorld( te.OBBCenter() ) : s.TargetVector;
		if ( target is { } tv )
		{
			var rel = tv - pos;
			var f = e.GetForward(); var left = e.GetRight() * -1; var u = e.GetUp();
			var fx = rel.Dot( f ); var lx = rel.Dot( left ); var ux = rel.Dot( u );
			var down = -Math.Atan2( ux, Math.Sqrt( fx * fx + lx * lx ) ) * 180 / Math.PI; // Source pitch, positive looking down
			var yaw = Math.Atan2( lx, fx ) * 180 / Math.PI;
			var a = -NormAngle( down );
			var b = NormAngle( yaw + 180 );
			s.Pitch = Math.Clamp( ApproachAngle( s.Pitch, a, 0.5 ), 15, 85 );
			// stationary_railgun.lua clamps the wire yaw with math.Clamp(d, 160, -160), which always evaluates to -160; kept as is
			s.Yaw = Math.Min( Math.Max( ApproachAngle( s.Yaw, b, 0.5 ), 160 ), -160 );
		}
	}

	void Shoot( CapEntityDevice d, IGameEntity e, RailgunState s, Vec3 muzzle )
	{
		s.CanFire = false;
		var dir = Barrel( e, s );
		var spread = new Vec3( rng.NextDouble() * 0.02 - 0.01, rng.NextDouble() * 0.02 - 0.01, 0 );
		var tr = world.GameOrEmpty.TraceLine( new TraceData { Start = muzzle, EndPos = muzzle + (dir + spread) * 56756, Filter = new[] { e } } );
		if ( tr.Hit && tr.Entity is { IsValid: true } hit && !hit.IsWorld() ) hit.TakeDamage( Damage, d.Ply as IGameEntity, e );
		CapFxBus.For( world ).Raise( d, "tracer", muzzle, tr.Hit ? tr.HitPos : muzzle + dir * 20000 );
		s.Bullets--;
		Shots++;
		s.NextShot = world.CurTime + (4 + rng.Next( 7 )) / 100.0;
		WireLib.TriggerOutput( d, "Ammo", (double)s.Bullets );
	}
}
