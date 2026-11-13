using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Cap.Weapons;

/// <summary>
/// Runs the sg_turret_* entities of a world and the energy pulses they fire. S&amp;box has no generic entity spawn here, so the
/// pulses are simulated as points swept through the world with trace lines: they blast what they hit (linear falloff), stop at
/// shields (which take the hit), and play the impact effect. Power drain is skipped (no Resource Distribution).
/// </summary>
public sealed class WeaponHost
{
	const string Key = "cap.weapon.host";
	readonly WireWorld world;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, TurretSim> turrets = new();
	public readonly List<Bolt> Bolts = new();
	public int BoltsFired, BulletsFired, ShieldBlocked;
	readonly Random rng = new( 7 );

	WeaponHost( WireWorld w ) { world = w; w.AddThinkHook( Key, Tick ); }

	public static WeaponHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (WeaponHost)h;
		var host = new WeaponHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => TurretSim.ParamsOf( d.ClassName ) != null;
	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d ) { devices.Remove( d ); turrets.Remove( d ); }

	public TurretSim? Of( CapEntityDevice d )
	{
		if ( turrets.TryGetValue( d, out var t ) ) return t;
		if ( TurretSim.ParamsOf( d.ClassName ) is not { } p ) return null;
		t = new TurretSim( p ) { Yaw = d.GameEntity is { IsValid: true } e ? e.GetAngles().Y : 0 };
		turrets[d] = t;
		return t;
	}

	public bool Input( CapEntityDevice d, string name, object value )
	{
		var t = Of( d );
		if ( t == null ) return false;
		double v = value is double x ? x : 0;
		switch ( name )
		{
			case "Fire": t.Fire = v >= 1; return true;
			case "Active": t.Active = v >= 1; return true;
			case "Vector": if ( value is Vec3 vec ) t.TargetVector = vec; return true;
			case "Entity": t.TargetEntity = value is WireEntityRef { Target: IGameEntity ge } ? ge : (value is IGameEntity g2 ? g2 : null); return true;
		}
		return false;
	}

	/// <summary>Launch a pulse as PrepareBullet does: Speed 12000 along the direction with a little random scatter.</summary>
	public Bolt SpawnBolt( Vec3 pos, Vec3 dir, double size, bool stun, IGameEntity? owner, IGameEntity? source, double scatter = 10, double speed = 12000, object? device = null )
	{
		var rv = new Vec3( rng.NextDouble() * 2 - 1, rng.NextDouble() * 2 - 1, rng.NextDouble() * 2 - 1 ) * scatter;
		var b = new Bolt { Pos = pos, Velocity = dir * speed + rv, Size = size, Stun = stun, Owner = owner, Source = source, Born = world.CurTime, Device = device, Id = CapFxBus.For( world ).NewId() };
		Bolts.Add( b );
		if ( device != null ) CapFxBus.For( world ).Raise( device, "bolt", pos, b.Velocity, size, b.Id );
		BoltsFired++;
		return b;
	}

	void Tick()
	{
		if ( !Live ) return;
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in new List<CapEntityDevice>( turrets.Keys ) ) if ( !d.IsValid ) turrets.Remove( d );
		foreach ( var d in devices )
			if ( d.GameEntity is { IsValid: true } e && Of( d ) is { } t ) Think( d, e, t );
		StepBolts();
	}

	void Think( CapEntityDevice d, IGameEntity e, TurretSim t )
	{
		if ( !t.Active ) return;
		var pos = e.GetPos();
		Vec3? target = t.TargetEntity is IGameEntity { IsValid: true } te ? te.LocalToWorld( te.OBBCenter() ) : t.TargetVector;
		if ( target is { } tv ) t.Track( pos, tv );
		if ( !t.Ready( world.CurTime ) ) return;
		var dir = t.Forward();
		var muzzle = pos + dir * 40;
		if ( t.P.Shot == TurretShot.Bolt ) SpawnBolt( muzzle, dir, t.P.BoltSize, false, d.Ply as IGameEntity, e, device: d );
		else Bullet( muzzle, dir, t.P.Damage, d, e );
		t.Fired( world.CurTime, rng.NextDouble() );
	}

	void Bullet( Vec3 muzzle, Vec3 dir, double damage, CapEntityDevice d, IGameEntity src )
	{
		BulletsFired++;
		var spread = new Vec3( rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5 ) * 0.02;
		var tr = world.GameOrEmpty.TraceLine( new TraceData { Start = muzzle, EndPos = muzzle + (dir + spread) * 56756, Filter = new[] { src } } );
		if ( tr.Hit && tr.Entity is { IsValid: true } hit && !hit.IsWorld() ) hit.TakeDamage( damage, d.Ply as IGameEntity, src );
		if ( tr.Hit ) world.GameOrEmpty.Effect( "Impact", tr.HitPos );
		CapFxBus.For( world ).Raise( d, "tracer", muzzle, tr.Hit ? tr.HitPos : muzzle + dir * 20000 );
	}

	void StepBolts()
	{
		var dt = world.TickInterval;
		var game = world.GameOrEmpty;
		for ( var i = Bolts.Count - 1; i >= 0; i-- )
		{
			var b = Bolts[i];
			var from = b.Pos; var to = from + b.Velocity * dt;
			if ( world.CurTime - b.Born > b.Life ) { End( b, b.Pos, false ); Bolts.RemoveAt( i ); continue; }
			var shield = Wire.Cap.Shield.ShieldHost.For( world ).Intercept( from, to, b.Damage, b.FireFrequency, out var at );
			var filter = new List<IGameEntity>(); if ( b.Owner != null ) filter.Add( b.Owner ); if ( b.Source != null ) filter.Add( b.Source );
			var tr = game.TraceLine( new TraceData { Start = from, EndPos = to, Filter = filter } );
			if ( shield )
			{
				ShieldBlocked++;
				Blast( b, at );
				End( b, at, true );
				Bolts.RemoveAt( i );
			}
			else if ( tr.Hit )
			{
				Blast( b, tr.HitPos );
				End( b, tr.HitPos, false );
				Bolts.RemoveAt( i );
			}
			else b.Pos = to;
		}
	}

	void End( Bolt b, Vec3 at, bool shield ) { if ( b.Device != null ) CapFxBus.For( world ).Raise( b.Device, shield ? "bolt_shield" : "bolt_end", at, default, b.Size, b.Id ); }

	void Blast( Bolt b, Vec3 pos )
	{
		var game = world.GameOrEmpty;
		game.Effect( "energy_impact", pos );
		foreach ( var e in game.FindInSphere( pos, b.Radius ) )
		{
			if ( !e.IsValid || e.IsWorld() || ReferenceEquals( e, b.Source ) ) continue;
			if ( b.Stun ) { e.SetVelocity( Vec3.Zero ); continue; }
			var dmg = b.DamageAt( (e.GetPos() - pos).Length );
			if ( dmg > 0 ) e.TakeDamage( dmg, b.Owner, b.Source );
		}
	}
}
