using System;

namespace Wire.Cap.Weapons;

/// <summary>An energy_pulse in flight (energy_pulse.lua): Radius = 20 + 30 Size, Damage = 30 + 40 Size.</summary>
public sealed class Bolt
{
	public Vec3 Pos, Velocity;
	public double Size, Born, Life = 10;
	public bool Stun, Dead;
	public IGameEntity? Owner;
	public IGameEntity? Source;
	public double FireFrequency = 325;
	public int Passes = 1;
	public int Id;
	public object? Device;
	public double Radius => 20 + 30 * Size;
	public double Damage => 30 + 40 * Size;

	/// <summary>Falloff of the blast: full damage in the middle, nothing at the radius, divided by the square root of the passes as in Blast().</summary>
	public double DamageAt( double distance )
	{
		if ( Stun || distance >= Radius ) return 0;
		return Damage / Math.Sqrt( Passes ) * (1 - distance / Radius);
	}
}
