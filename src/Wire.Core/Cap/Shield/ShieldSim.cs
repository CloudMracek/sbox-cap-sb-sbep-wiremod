using System;
using System.Collections.Generic;

namespace Wire.Cap.Shield;

public enum ShieldShape { Sphere, Box }

/// <summary>What the shield sees of an entity near it.</summary>
public sealed class ShieldBody
{
	public object Handle;
	public string Class = "prop_physics";
	public Vec3 Pos, Velocity;
	public double Mass = 50;
	public bool IsPlayer, IsNpc, HasPhysics = true, Held, Parented;
	public object? Owner;
	/// <summary>The frequency of a shield_identifier constrained to it (null: none, or switched off).</summary>
	public int? IdentifierFrequency;
	public double FireFrequency;
	public ShieldBody( object handle, Vec3 pos ) { Handle = handle; Pos = pos; }
}

/// <summary>What the host must do to a body the shield turned back.</summary>
public readonly record struct ShieldReflection( object Handle, Vec3 Velocity, bool Zero, double Strength, bool Drained );

/// <summary>
/// shield_generator (lua/entities/shield_generator.lua + shield/init.lua) and shield_core (shield_core/init.lua + shield_core_buble):
/// strength, depletion, regeneration, engaging, and what happens to an entity that touches the field. Without the Resource Distribution
/// addon (S&amp;box has none) the energy bookkeeping the Lua guards with HasResourceDistribution is skipped, exactly as the Lua does then.
/// </summary>
public sealed class ShieldDevice
{
	public bool IsCore;
	public double Strength = 100;
	public bool Enabled, Depleted;
	public readonly double[] StrengthMultiplier = { 1, 1, 1 };
	public double EngageEnergy = 500, RestoreMultiplier = 1, StrengthConfigMultiplier = 1, RestoreThreshold = 15, StationaryMultiplier = 10, MaxSize = 2048;
	public double Energy = double.MaxValue;
	public bool HasEnergyGrid;
	public double Size = 80;
	public Vec3 Extent = new( 80, 80, 80 );
	public ShieldShape Shape = ShieldShape.Sphere;
	public Vec3 Pos;
	public Ang Angles;
	public Vec3 Velocity;
	public bool Containment, ImmuneOwner;
	public object? Owner;
	public double Frequency, FireFrequency;
	public readonly HashSet<object> NoCollide = new(), Allowed = new(), Contained = new();
	readonly HashSet<object> hasHit = new(), passed = new();
	public double Now, RegTime, PressedUntil, NextThink;
	public readonly List<string> Events = new();

	public void SetSize( double size ) { Size = Math.Clamp( size, 1, MaxSize ); Extent = new Vec3( Size, Size, Size ); }
	public void SetFrequency( double f ) => Frequency = Math.Clamp( f, 0, 1500 );
	public void SetFireFrequency( double f ) => FireFrequency = Math.Clamp( f, 0, 1000 );

	/// <summary>ENT:SetMultiplier(n): -5 .. 5; keeps the absolute strength fair.</summary>
	public void SetMultiplier( double n )
	{
		n = Math.Clamp( n, -5, 5 );
		if ( n > 0 ) { n = 1 + n; StrengthMultiplier[0] = n; StrengthMultiplier[1] = Math.Pow( n, 1.5 ); }
		else { n = 1 / (1 - n); StrengthMultiplier[0] = Math.Pow( n, 1.5 ); StrengthMultiplier[1] = n; }
		Strength = Math.Clamp( StrengthMultiplier[2] / n * Strength, 0, 100 );
		StrengthMultiplier[2] = n;
	}

	/// <summary>Is the point inside the field (sphere: the radius; a box: the extent in the shield's own frame).</summary>
	public bool Inside( Vec3 p, double margin = 0 )
	{
		var l = SourceMath.WorldToLocal( p, new Ang( 0, 0, 0 ), Pos, Angles ).Pos;
		var ex = new Vec3( Extent.X + margin, Extent.Y + margin, Extent.Z + margin );
		if ( Shape == ShieldShape.Box ) return Math.Abs( l.X ) <= ex.X && Math.Abs( l.Y ) <= ex.Y && Math.Abs( l.Z ) <= ex.Z;
		return l.X * l.X / (ex.X * ex.X) + l.Y * l.Y / (ex.Y * ex.Y) + l.Z * l.Z / (ex.Z * ex.Z) <= 1;
	}

	/// <summary>The Status(b) of both entities. <paramref name="inside"/> are the bodies in the volume when it engages (they may pass).</summary>
	public bool Status( bool on, IEnumerable<object>? inside = null )
	{
		if ( IsCore )
		{
			if ( Now < PressedUntil ) return false;
			PressedUntil = Now + 7;
			if ( Depleted && on ) { Depleted = false; Events.Add( "close" ); return false; }
		}
		if ( on && !Enabled )
		{
			if ( (!Depleted || Strength >= RestoreThreshold) && Strength > 0 && Energy >= EngageEnergy )
			{
				if ( HasEnergyGrid ) Energy -= EngageEnergy;
				Enabled = true;
				Snapshot( inside );
				Events.Add( "engage" );
				return true;
			}
		}
		else if ( !on && Enabled )
		{
			if ( HasEnergyGrid ) Energy += EngageEnergy;
			Enabled = false; NoCollide.Clear(); Contained.Clear(); hasHit.Clear(); passed.Clear();
			Events.Add( "disengage" );
			return true;
		}
		if ( on ) Events.Add( "fail" );
		return false;
	}

	/// <summary>Everything already inside when the field comes up is let through (or, for a containment field, held in).</summary>
	void Snapshot( IEnumerable<object>? inside )
	{
		NoCollide.Clear(); Contained.Clear(); passed.Clear(); hasHit.Clear();
		if ( inside != null ) foreach ( var h in inside ) { if ( Containment ) Contained.Add( h ); NoCollide.Add( h ); }
		if ( ImmuneOwner && Owner != null ) NoCollide.Add( Owner );
		foreach ( var a in Allowed ) if ( Containment ) NoCollide.Remove( a ); else NoCollide.Add( a );
	}

	public void ReSnapshot( IEnumerable<object>? inside ) { if ( Enabled ) Snapshot( inside ); }

	/// <summary>The 0.5 s Think of the generator (core: only Regenerate gated by <see cref="RegTime"/>).</summary>
	public void Think( IEnumerable<object>? inside = null )
	{
		if ( IsCore )
		{
			if ( Now >= RegTime ) Regenerate();
			if ( Strength < 1 && !Depleted ) { Depleted = true; Enabled = false; NoCollide.Clear(); Events.Add( "depleted" ); }
			if ( Depleted && Strength >= Math.Clamp( RestoreThreshold / StrengthMultiplier[1], 3, 40 ) )
			{
				Depleted = false; Enabled = true; Snapshot( inside ); Events.Add( "engage" );
			}
			return;
		}
		Regenerate();
		if ( Depleted && Strength >= Math.Clamp( RestoreThreshold / StrengthMultiplier[1], 3, 40 ) )
		{
			Depleted = false;
			if ( Enabled ) { Snapshot( inside ); Events.Add( "engage" ); }
		}
	}

	/// <summary>ENT:Regenerate: a disabled shield recovers 2.5 times faster; without a grid twice as fast.</summary>
	public void Regenerate()
	{
		if ( Strength >= 100 ) return;
		double m = 1;
		if ( !(Enabled || Depleted) ) m *= 2.5;
		if ( HasEnergyGrid )
		{
			var speed = Math.Clamp( Energy / 5000, 1, 4 );
			m = Math.Floor( m * speed );
			var take = m * 20;
			if ( take > Energy ) return;
			Energy -= take;
		}
		else m *= 2;
		m *= RestoreMultiplier / StrengthMultiplier[1];
		Strength = Math.Clamp( Strength + m, 0, 100 );
	}

	/// <summary>ENT:Hit(strength, normal, pos, fireFrequency): a stationary shield is ten times as strong; matching fire frequency hurts less.</summary>
	public void Hit( double strength, double fireFrequency = -1 )
	{
		double divisor = Velocity.Length < 5 ? StationaryMultiplier : 1;
		if ( fireFrequency >= 0 )
		{
			var d = FireFrequency - fireFrequency;
			divisor = d < 50 && d > -50 ? 5 : 0.25;
		}
		Strength = Math.Clamp( Strength - 2 * Math.Clamp( strength, 1, 20 ) / (StrengthMultiplier[0] * StrengthConfigMultiplier * divisor), 0, 100 );
		RegTime = Now + 2.5;
	}

	/// <summary>
	/// One body in the volume's neighbourhood. Null when it passes; otherwise how to push it back. Containment fields turn back bodies that
	/// were inside and now are not, ordinary ones turn back whatever comes in.
	/// </summary>
	public ShieldReflection? Touch( ShieldBody b )
	{
		if ( !Enabled || Depleted ) return null;
		var inside = Inside( b.Pos );
		if ( b.IdentifierFrequency is { } f && f == Frequency ) NoCollide.Add( b.Handle );
		if ( Containment )
		{
			if ( inside ) { if ( Contained.Contains( b.Handle ) || NoCollide.Contains( b.Handle ) ) hasHit.Remove( b.Handle ); return null; }
			if ( !Contained.Contains( b.Handle ) ) return null;
		}
		else
		{
			if ( !inside ) { hasHit.Remove( b.Handle ); if ( !Inside( b.Pos, 20 ) ) passed.Remove( b.Handle ); return null; }
			if ( NoCollide.Contains( b.Handle ) || (b.Owner != null && NoCollide.Contains( b.Owner )) ) return null;
			if ( passed.Add( b.Handle ) )
			{
				var deep = Shape == ShieldShape.Sphere ? (b.Pos - Pos).Length <= Size / 2 : Inside( b.Pos, -Size / 2 );
				if ( deep || b.Parented ) { NoCollide.Add( b.Handle ); return null; }
			}
		}
		if ( b.Parented ) return null;
		if ( Strength <= 0 )
		{
			if ( !Depleted ) { Depleted = true; Events.Add( "depleted" ); }
			return null;
		}
		return Reflect( b );
	}

	ShieldReflection? Reflect( ShieldBody b )
	{
		if ( !b.IsNpc && b.Velocity.Length < 1e-9 ) return null;
		if ( b.Held ) return null;
		var n = (b.Pos - Pos);
		n = n.Length > 1e-9 ? n * (1 / n.Length) : new Vec3( 0, 0, 1 );
		if ( Containment ) n = n * -1;
		double speed = b.Class == "crossbow_bolt" ? 1000 : 600;
		bool prop = b.HasPhysics && !b.IsNpc && !b.IsPlayer;
		if ( prop ) speed = 1000;
		bool drained = false; double strength = 0;
		if ( hasHit.Add( b.Handle ) )
		{
			strength = b.HasPhysics ? Math.Ceiling( b.Mass * b.Velocity.Length / 20000 ) : 5;
			if ( !(b.IsNpc || b.IsPlayer || b.Class == "rpg_missile") ) { Hit( strength, b.FireFrequency ); drained = true; }
		}
		return new ShieldReflection( b.Handle, n * speed, prop, strength, drained );
	}

	/// <summary>shield_core_buble PhysicsCollide: damage proportional to momentum, a core is hit with a tenth of the generator's divisor.</summary>
	public void CoreHit( double strength )
	{
		if ( Strength > 2 ) Hit( strength );
		else if ( !Depleted ) { Depleted = true; Enabled = false; Events.Add( "depleted" ); }
	}
}
