using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Cap.Weapons;

/// <summary>One drone in flight (drone.lua): speeds up to MaxVelocity over TrackStart seconds, then follows the launcher's target while it has fuel.</summary>
public sealed class DroneShot
{
	public int Id;
	public Vec3 Pos, Heading, Velocity;
	public double Born, Fuel = 20000, CurrentVelocity = 500, MaxVelocity = 6000, TrackStart, Randomness, NextUpdate, Radius = 200, Damage = 150, NextSend;
	public bool CanTrack, Dead;
	public DroneLauncher Launcher = null!;
	public Vec3 Last;
}

/// <summary>drone_launcher / launcher_drones state (the launcher half of the two Lua entities).</summary>
public sealed class DroneLauncher
{
	public bool Launched, Track, Open, PositionSet, Atlantis;
	public Vec3 Target;
	public IGameEntity? TargetEnt;
	public double TrackTime = 1000000, LastShot, NextThink, ReloadTime = 0.2, EnergyPerShot = 200, MaxSpeed = 6000;
	public int MaxDrones = 8;
	public readonly List<DroneShot> Drones = new();
	public int Count => Drones.Count;
	public int Left => Math.Clamp( MaxDrones - Count, 0, MaxDrones );
	public bool UseDisabled;
	public bool IsMadman;
}

/// <summary>
/// Runs the drone launchers of a world and their drones: launching on Launch, tracking the target, flying with a trace per step and the
/// blast on impact (radius 200, damage 150, linear falloff). Visuals follow through <see cref="CapFxBus"/> ("drone", "drone_upd", "drone_end").
/// </summary>
public sealed class DroneHost
{
	const string Key = "cap.drone.host";
	readonly WireWorld world;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, DroneLauncher> launchers = new();
	readonly Random rng = new( 11 );
	public int Launched, Exploded;

	DroneHost( WireWorld w ) { world = w; w.AddThinkHook( Key, Tick ); }

	public static DroneHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (DroneHost)h;
		var host = new DroneHost( w );
		w.Globals[Key] = host;
		return host;
	}

	// drone_launcher and launcher_drones are the translated entities now (Cap/Ents/DroneLauncher.cs, LauncherDrones.cs); this stand-in no longer tracks any class
	public static bool Handles( CapEntityDevice d ) => false;
	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d ) { devices.Remove( d ); if ( launchers.Remove( d, out var l ) ) Kill( d, l ); }
	public DroneLauncher? Of( CapEntityDevice d )
	{
		if ( launchers.TryGetValue( d, out var l ) ) return l;
		if ( !Handles( d ) ) return null;
		return launchers[d] = new DroneLauncher { IsMadman = d.ClassName == "launcher_drones" };
	}

	static Vec3 Norm( Vec3 v ) { var l = v.Length; return l < 1e-9 ? new Vec3( 0, 0, 1 ) : v / l; }
	double Rand( double a, double b ) => a + (b - a) * rng.NextDouble();

	/// <summary>The wire inputs of both launchers; true when the name was one of theirs.</summary>
	public bool Input( CapEntityDevice d, string name, object value )
	{
		var l = Of( d );
		if ( l == null ) return false;
		double v = value is double x ? x : 0;
		switch ( name )
		{
			case "X": if ( !l.IsMadman ) { l.PositionSet = true; l.Target = l.Target with { X = v }; } return !l.IsMadman;
			case "Y": if ( !l.IsMadman ) { l.PositionSet = true; l.Target = l.Target with { Y = v }; } return !l.IsMadman;
			case "Z": if ( !l.IsMadman ) { l.PositionSet = true; l.Target = l.Target with { Z = v }; } return !l.IsMadman;
			case "Vector": if ( l.IsMadman && value is Vec3 t ) { l.PositionSet = true; l.Target = t; } return l.IsMadman;
			case "Entity": if ( l.IsMadman ) { l.PositionSet = true; l.TargetEnt = value is WireEntityRef { Target: IGameEntity ge } ? ge : (value as IGameEntity); } return l.IsMadman;
			case "Launch":
				if ( v > 0 )
				{
					if ( !l.Launched && (!l.IsMadman || l.Open) ) { l.Launched = true; if ( l.LastShot + l.ReloadTime < world.CurTime ) l.NextThink = world.CurTime; }
				}
				else l.Launched = false;
				Publish( d, l );
				return true;
			case "Lock": l.Track = v > 0; return true;
			case "LockTime": if ( !l.IsMadman ) l.TrackTime = v > 0 ? v : 1000000; return !l.IsMadman;
			case "Kill": Kill( d, l ); return true;
			case "Open": if ( l.IsMadman ) { l.Open = v == 1 ? true : v == 0 ? false : l.Open; } return l.IsMadman;
			case "Disable Use": l.UseDisabled = v > 0; return true;
		}
		return false;
	}

	/// <summary>ENT:Use of drone_launcher: Launch on, and off again 0.1 s later (one drone).</summary>
	public void Use( CapEntityDevice d )
	{
		var l = Of( d );
		if ( l == null || l.UseDisabled || l.IsMadman ) return;
		Input( d, "Launch", 1.0 );
		useOff[d] = world.CurTime + 0.1;
	}
	readonly Dictionary<CapEntityDevice, double> useOff = new();

	void Kill( CapEntityDevice d, DroneLauncher l )
	{
		foreach ( var s in l.Drones ) { s.Fuel = 0; End( d, s, s.Pos, false ); }
		l.Drones.Clear();
	}

	void Tick()
	{
		if ( !Live ) return;
		devices.RemoveAll( x => !x.IsValid );
		foreach ( var d in new List<CapEntityDevice>( launchers.Keys ) ) if ( !d.IsValid ) Untrack( d );
		var now = world.CurTime;
		foreach ( var d in devices )
		{
			if ( d.GameEntity is not { IsValid: true } e || Of( d ) is not { } l ) continue;
			if ( useOff.TryGetValue( d, out var off ) && now >= off ) { useOff.Remove( d ); Input( d, "Launch", 0.0 ); }
			if ( now >= l.NextThink ) Think( d, e, l, now );
			foreach ( var s in l.Drones.ToArray() ) Step( d, e, l, s, now );
		}
	}

	void Think( CapEntityDevice d, IGameEntity e, DroneLauncher l, double now )
	{
		var next = 1.0;
		var pos = e.GetPos();
		if ( l.IsMadman )
		{
			if ( l.TargetEnt is { IsValid: true } te ) l.Target = te.GetPos();
		}
		else if ( l.Track && l.Count > 0 && (l.Target == Vec3.Zero || !l.PositionSet) )
		{
			// AllowAutoTrack: nearest living player that is not the owner
			double? dist = null;
			foreach ( var p in world.GameOrEmpty.GetAllPlayers() )
			{
				if ( ReferenceEquals( p, d.Ply ) || !p.Alive() ) continue;
				var len = (p.GetPos() - pos).Length;
				if ( dist == null || len < dist ) { l.Target = p.GetPos(); dist = len; }
			}
			next = 0.2; l.PositionSet = false;
		}
		if ( l.Launched )
		{
			if ( l.Count >= l.MaxDrones ) { l.NextThink = now + next; return; }
			var vel = e.GetVelocity();
			var up = e.GetUp();
			var off = l.IsMadman ? new Vec3( Rand( -1, 1 ) * 30, Rand( -1, 1 ) * 30, 0 ) : Vec3.Zero;
			var heading = Norm( up + new Vec3( Rand( -2, 2 ), Rand( -2, 2 ), Rand( -2, 2 ) ) * (Math.PI / 180) );
			var s = new DroneShot
			{
				Id = CapFxBus.For( world ).NewId(), Pos = pos + up * 30 + off, Heading = heading, Born = now, Launcher = l,
				TrackStart = Rand( 5, 15 ) / 10, Randomness = Rand( 3, 9 ) / 10, MaxVelocity = l.MaxSpeed,
				CurrentVelocity = Math.Clamp( vel.Length, 0, l.MaxSpeed - 500 ) + 500,
			};
			s.Last = s.Pos; s.Velocity = heading * s.CurrentVelocity;
			l.Drones.Add( s );
			l.LastShot = now;
			Launched++;
			CapFxBus.For( world ).Raise( d, "drone", s.Pos, s.Velocity, 0, s.Id );
			next = l.ReloadTime;
		}
		Publish( d, l );
		l.NextThink = now + next;
	}

	/// <summary>One physics step of a drone, following PhysicsUpdate (every 0.07 s the heading is recomputed, between those the drone coasts).</summary>
	void Step( CapEntityDevice d, IGameEntity launcher, DroneLauncher l, DroneShot s, double now )
	{
		var dt = world.TickInterval;
		if ( now >= s.NextUpdate )
		{
			s.NextUpdate = now + 0.07;
			if ( s.Fuel > 0 )
			{
				var dir = s.Velocity;
				if ( s.CurrentVelocity < s.MaxVelocity )
				{
					s.CurrentVelocity = Math.Clamp( s.MaxVelocity * (now - s.Born) / s.TrackStart, s.CurrentVelocity, s.MaxVelocity );
					dir = s.Heading * s.CurrentVelocity;
					if ( !s.CanTrack && s.Born + s.TrackStart * 0.7 <= now ) s.CanTrack = true;
				}
				s.Fuel -= (s.Pos - s.Last).Length;
				s.Last = s.Pos;
				if ( s.CanTrack && l.Track && now < s.Born + l.TrackTime )
				{
					var to = l.Target - s.Pos; var len = to.Length; to = Norm( to );
					if ( len > 250 ) dir = (to * s.Randomness + Norm( s.Velocity ) * (1 - s.Randomness)) * s.CurrentVelocity;
					else
					{
						dir = to * s.CurrentVelocity;
						if ( len < 100 ) { Explode( d, l, s, s.Pos ); return; }
					}
				}
				s.Velocity = dir;
				if ( dir.Length > 1e-6 ) s.Heading = Norm( dir );
			}
			else { End( d, s, s.Pos, false ); l.Drones.Remove( s ); return; }
		}
		var from = s.Pos; var end = from + s.Velocity * dt;
		var tr = world.GameOrEmpty.TraceLine( new TraceData { Start = from, EndPos = end, Filter = LauncherFilter( launcher ) } );
		var shield = Wire.Cap.Shield.ShieldHost.For( world ).Intercept( from, end, s.Damage / 7, -1, out var at );
		if ( shield ) { Explode( d, l, s, at, false ); return; }
		if ( tr.Hit )
		{
			if ( tr.HitSky ) { End( d, s, tr.HitPos, false ); l.Drones.Remove( s ); return; }
			Explode( d, l, s, tr.HitPos );
			return;
		}
		s.Pos = end;
		if ( now >= s.NextSend ) { s.NextSend = now + 0.15; CapFxBus.For( world ).Raise( d, "drone_upd", s.Pos, s.Velocity, 0, s.Id ); }
	}

	IReadOnlyList<IGameEntity> LauncherFilter( IGameEntity e ) => new[] { e };

	void Explode( CapEntityDevice d, DroneLauncher l, DroneShot s, Vec3 pos, bool blast = true )
	{
		l.Drones.Remove( s );
		Exploded++;
		End( d, s, pos, true );
		if ( !blast ) return;
		var game = world.GameOrEmpty;
		game.Effect( "Explosion", pos );
		foreach ( var e in game.FindInSphere( pos, s.Radius ) )
		{
			if ( !e.IsValid || e.IsWorld() ) continue;
			var dist = (e.GetPos() - pos).Length;
			if ( dist >= s.Radius ) continue;
			e.TakeDamage( s.Damage * (1 - dist / s.Radius), d.Ply as IGameEntity, d.GameEntity! );
		}
	}

	void End( CapEntityDevice d, DroneShot s, Vec3 at, bool boom ) { s.Dead = true; CapFxBus.For( world ).Raise( d, "drone_end", at, default, boom ? 1 : 0, s.Id ); }

	void Publish( CapEntityDevice d, DroneLauncher l )
	{
		d.ActiveFlag = l.Launched;
		if ( d.HasPort( "Active", true ) ) WireLib.TriggerOutput( d, "Active", l.Launched ? 1.0 : 0.0 );
		if ( d.HasPort( "Drones In Air", true ) ) WireLib.TriggerOutput( d, "Drones In Air", (double)l.Count );
		if ( d.HasPort( "Drones Remaining", true ) ) WireLib.TriggerOutput( d, "Drones Remaining", (double)l.Left );
	}
}
