using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Cap.Shield;

/// <summary>Runs <see cref="ShieldDevice"/> for shield_generator and shield_core entities of a world: scans what is near the field, pushes it back, drives outputs.</summary>
public sealed class ShieldHost
{
	const string Key = "cap.shield.host";
	readonly WireWorld world;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, ShieldDevice> shields = new();
	public int Hits;

	ShieldHost( WireWorld w ) { world = w; w.AddThinkHook( Key, Tick ); }

	public static ShieldHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (ShieldHost)h;
		var host = new ShieldHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.ClassName is "shield_generator" or "shield_core" or "shield_identifier";
	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d ) { devices.Remove( d ); shields.Remove( d ); }

	public ShieldDevice? Of( CapEntityDevice d )
	{
		Sync();
		return shields.TryGetValue( d, out var s ) ? s : null;
	}

	void Sync()
	{
		if ( !Live ) return;
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in new List<CapEntityDevice>( shields.Keys ) ) if ( !d.IsValid ) shields.Remove( d );
		foreach ( var d in devices )
		{
			if ( d.ClassName == "shield_identifier" || d.GameEntity is not { IsValid: true } e ) continue;
			if ( !shields.TryGetValue( d, out var s ) )
			{
				s = new ShieldDevice { IsCore = d.ClassName == "shield_core" };
				s.Owner = d.Ply as IGameEntity;
				shields[d] = s;
			}
			s.Now = world.CurTime; s.Pos = e.GetPos(); s.Angles = e.GetAngles(); s.Velocity = e.GetVelocity();
			s.Containment = d.ShieldContainment; s.ImmuneOwner = d.ShieldImmuneOwner;
			if ( s.IsCore )
			{
				var ex = d.ShieldSize > 0 ? d.ShieldSize : 50;
				s.Extent = new Vec3( ex, ex, ex ); s.Size = ex;
				s.Shape = d.ShieldBox ? ShieldShape.Box : ShieldShape.Sphere;
			}
			else { s.SetSize( d.ShieldSize > 0 ? d.ShieldSize : 80 ); s.Shape = ShieldShape.Sphere; }
		}
	}

	/// <summary>The wire inputs of the shield entities; true when handled.</summary>
	public bool Input( CapEntityDevice d, string name, object value )
	{
		double v = value is double x ? x : 0;
		if ( d.ClassName == "shield_identifier" )
		{
			if ( name == "Activate" ) { d.ActiveFlag = v >= 1; d.Refresh(); WireLib.TriggerOutput( d, "Activated", d.ActiveFlag ? 1.0 : 0.0 ); WireLib.TriggerOutput( d, "ActiveFrequency", d.ActiveFlag ? d.FrequencyValue : 0.0 ); return true; }
			if ( name == "Frequency" ) { d.FrequencyValue = Math.Clamp( v, 0, 1500 ); if ( d.ActiveFlag ) WireLib.TriggerOutput( d, "ActiveFrequency", d.FrequencyValue ); return true; }
			return false;
		}
		var s = Of( d );
		if ( s == null ) return false;
		switch ( name )
		{
			case "Activate": SetStatus( d, s, v >= 1 ); return true;
			case "Strength": s.SetMultiplier( v ); return true;
			case "Frequency": s.SetFrequency( v ); d.FrequencyValue = s.Frequency; return true;
			case "Fire Frequency": s.SetFireFrequency( v ); return true;
		}
		return false;
	}

	public void Toggle( CapEntityDevice d )
	{
		var s = Of( d );
		if ( s != null ) SetStatus( d, s, !s.Enabled );
	}

	void SetStatus( CapEntityDevice d, ShieldDevice s, bool on )
	{
		s.Now = world.CurTime;
		s.Status( on, on ? Inside( s ) : null );
		Flush( d, s );
		Publish();
	}

	List<object> Inside( ShieldDevice s )
	{
		var l = new List<object>();
		foreach ( var e in world.GameOrEmpty.FindInSphere( s.Pos, Math.Max( s.Extent.X, Math.Max( s.Extent.Y, s.Extent.Z ) ) + 1 ) )
			if ( e.IsValid && !e.IsWorld() && s.Inside( e.GetPos() ) ) l.Add( e );
		return l;
	}

	void Tick()
	{
		if ( !Live ) return;
		Sync();
		foreach (var (d, s) in shields)
		{
			s.Now = world.CurTime;
			if ( s.Enabled && !s.Depleted ) Scan( d, s );
			if ( world.CurTime >= s.NextThink ) { s.NextThink = world.CurTime + 0.5; s.Think( Inside( s ) ); }
			Flush( d, s );
		}
		Publish();
	}

	/// <summary>Hands the events the sim collected (engage, disengage, fail, depleted) to the fx bus and clears them.</summary>
	void Flush( CapEntityDevice d, ShieldDevice s )
	{
		foreach ( var ev in s.Events ) CapFxBus.For( world ).Raise( d, "shield_" + ev, s.Pos, s.Extent, s.Size );
		s.Events.Clear();
	}

	void Scan( CapEntityDevice d, ShieldDevice s )
	{
		var game = world.GameOrEmpty;
		var reach = Math.Max( s.Extent.X, Math.Max( s.Extent.Y, s.Extent.Z ) ) + 150;
		foreach ( var e in game.FindInSphere( s.Pos, reach ) )
		{
			if ( !e.IsValid || e.IsWorld() || ReferenceEquals( e, d.GameEntity ) ) continue;
			if ( e.GetParent() is { } par && ReferenceEquals( par, d.GameEntity ) ) continue;
			var ph = e.GetPhysicsObject();
			var b = new ShieldBody( e, e.GetPos() )
			{
				Class = e.ClassName, Velocity = ph is { IsValid: true } ? ph.GetVelocity() : e.GetVelocity(),
				Mass = ph is { IsValid: true } ? ph.GetMass() : 0, IsPlayer = e.IsPlayer(), IsNpc = e.IsNPC(),
				HasPhysics = ph is { IsValid: true }, Held = e.IsPlayerHolding(), Parented = e.GetParent() != null,
				Owner = e.GetPlayer(), IdentifierFrequency = IdentifierOf( e ),
			};
			if ( s.Touch( b ) is not { } r ) continue;
			Hits++;
			if ( r.Drained || r.Strength > 0 ) CapFxBus.For( world ).Raise( d, "shield_hit", b.Pos, s.Pos, r.Strength );
			if ( r.Zero && ph is { IsValid: true } ) { ph.SetVelocity( r.Velocity ); ph.Wake(); }
			else if ( b.IsPlayer ) e.SetVelocity( r.Velocity - b.Velocity );
			else e.SetVelocity( r.Velocity );
		}
	}

	int? IdentifierOf( IGameEntity e )
	{
		var game = world.GameOrEmpty;
		if ( game.GetAllConstrainedEntities( e ) is not { } con ) return null;
		foreach ( var c in con )
			if ( c.ClassName == "shield_identifier" && game.NodeOf( c ) is CapEntityDevice { ActiveFlag: true } id ) return (int)id.FrequencyValue;
		return null;
	}

	/// <summary>Does the segment a-b cross into a live shield? Then the shield takes the hit and <paramref name="at"/> is where it entered.</summary>
	public bool Intercept( Vec3 a, Vec3 b, double strength, double fireFrequency, out Vec3 at )
	{
		at = b;
		if ( !Live ) return false;
		Sync();
		foreach ( var (sd, s) in shields )
		{
			if ( !s.Enabled || s.Depleted || s.Inside( a ) ) continue;
			const int steps = 16;
			for ( var i = 1; i <= steps; i++ )
			{
				var p = a + (b - a) * (i / (double)steps);
				if ( !s.Inside( p ) ) continue;
				s.Now = world.CurTime;
				s.Hit( strength, fireFrequency );
				Hits++;
				at = p;
				CapFxBus.For( world ).Raise( sd, "shield_hit", p, s.Pos, strength );
				return true;
			}
		}
		return false;
	}

	void Publish()
	{
		foreach ( var (d, s) in shields )
		{
			d.ActiveFlag = s.Enabled; d.Energy = s.Energy == double.MaxValue ? 0 : s.Energy;
			if ( d.HasPort( "Active", true ) ) WireLib.TriggerOutput( d, "Active", s.Enabled ? 1.0 : 0.0 );
			if ( d.HasPort( "Strength", true ) ) WireLib.TriggerOutput( d, "Strength", Math.Floor( s.Strength ) );
		}
	}
}
