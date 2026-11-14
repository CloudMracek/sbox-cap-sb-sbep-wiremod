using System;

namespace Wire.Gmod;

// What lua/entities/stargate_asuran.lua calls that the shim did not have yet (names of the GMod metatables).

public static partial class GmodConst
{
	/// <summary>IN_SPEED (the sprint key).</summary>
	public const int IN_SPEED = 131072;
}

public partial class Entity
{
	/// <summary>Vehicle:GetPassenger(role): the player on that seat, null when none (and for entities that are not vehicles).</summary>
	public Entity? GetPassenger( int role ) => World.WrapOrNull( Backing?.GetPassenger( role ) );

	/// <summary>
	/// Entity:SetGravity(multiplier). GAP: the engine layer has no per entity gravity multiplier (IGameEntity has GetGravity only); the value is kept.
	/// The body of the Asuran satellite is held by PhysObj:EnableGravity(false) as well, which the engine does answer.
	/// </summary>
	public double GravityScale = 1;
	public void SetGravity( double g ) => GravityScale = g;

	/// <summary>Player:CrosshairEnable().</summary>
	public void CrosshairEnable() => AsPlayer?.SetCrosshair( true );
	/// <summary>Player:CrosshairDisable().</summary>
	public void CrosshairDisable() => AsPlayer?.SetCrosshair( false );
}

public sealed partial class PhysObj
{
	/// <summary>PhysObj:AddVelocity(v): the velocity of the body grows by v.</summary>
	public void AddVelocity( Vec3 v ) => SetVelocity( GetVelocity() + v );
}

/// <summary>
/// info_particle_system as ents.Create makes it (keyvalues effect_name and start_active, inputs Start / Stop / Kill). GAP: the Source particle systems
/// (citadel_shockwave_06 ...) are not in S&amp;box; the entity keeps what it was told (<see cref="Effect"/>, <see cref="Active"/>) and the engine
/// layer shows what it can of it.
/// </summary>
public sealed class InfoParticleSystem : Entity
{
	public string Effect = "";
	public bool Active;

	public override void KeyValue( string key, string value )
	{
		switch ( key.ToLowerInvariant() )
		{
			case "effect_name": Effect = value; break;
			case "start_active": Active = value == "1"; break;
		}
	}

	protected override void AcceptInput( string input, string param )
	{
		switch ( input.ToLowerInvariant() )
		{
			case "start": Active = true; break;
			case "stop": Active = false; break;
			case "kill": Remove(); break;
		}
	}
}
