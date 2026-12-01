using System;
using Wire.Cap.Weapons;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>energy_beam (Cap/Weapons/EnergyBeam.cs) on the GMod shim, no engine.</summary>
public class EnergyBeamTests
{
	static (GmodWorld, EnergyBeam, Entity) Make( bool firing = true )
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		var gw = WeaponClasses.Register( w );
		gw.Enter();
		var src = (Entity)gw.Create( "energy_beam" );
		src["IsFiring"] = (Func<bool>)( () => firing );
		var beam = (EnergyBeam)gw.Create( "energy_beam" );
		return (gw, beam, src);
	}

	[Fact]
	public void SetupTakesSourceStartSpeedAndColour()
	{
		var (_, beam, src) = Make();
		beam.Setup( src, new EnergyBeamStart(), new EnergyBeamDamage(), 800, "255 0 0", null );
		Assert.Same( src, beam.Source.Entity );
		Assert.Same( src, beam.Start.Entity );
		Assert.Equal( 800, beam.speed );
		Assert.Equal( "255 0 0", beam.colour );
		Assert.Equal( 5, beam.radius );
		Assert.Same( src, beam.GetStartEntity() );
	}

	[Fact]
	public void SetupWithoutSourceIsAnError()
	{
		var (_, beam, _) = Make();
		Assert.Throws<LuaError>( () => beam.Setup( null, new EnergyBeamStart(), new EnergyBeamDamage(), 800, "255 0 0", null ) );
	}

	[Fact]
	public void SourceThatIsNotFiringIsNotValid()
	{
		var (_, beam, src) = Make( firing: false );
		beam.Setup( src, new EnergyBeamStart(), new EnergyBeamDamage(), 800, "255 0 0", null );
		Assert.False( beam.IsSourceValid() );
	}

	[Fact]
	public void BeamStartingOnAnEventHorizonIsNeverValid()
	{
		// energy_beam.lua: StarGate:IsIrisClosed(gate) with the colon shifts the arguments, the answer is nil and nil == false is false
		var eh = new EnergyBeamStart();
		Assert.False( eh.IsValid() );
	}

	[Fact]
	public void EndWithoutEntityHasNoPosition()
		=> Assert.Null( new EnergyBeamEnd().GetPos() );

	[Fact]
	public void OnTakeDamageZeroesTheDamage()
	{
		var (_, beam, _) = Make();
		var d = new DamageInfo();
		d.SetDamage( 50 );
		beam.OnTakeDamage( d );
		Assert.Equal( 0, d.GetDamage() );
	}
}
