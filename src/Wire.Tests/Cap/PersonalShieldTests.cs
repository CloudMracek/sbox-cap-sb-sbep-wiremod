using Wire.Cap.Weapons;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>personal_shield (Cap/Weapons/PersonalShield.cs) on the shim against the fake game world.</summary>
public class PersonalShieldTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public FakePlayer P = new( 1, "p" ) { HealthValue = 100 };
		public Entity Ply;
		public PersonalShield Swep;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Game.Players.Add( P ); Game.All.Add( P );
			P.Phys = new FakePhysics();
			P.Weapons.Add( new FakeEntity( 50, "personal_shield" ) );
			Gw = WeaponClasses.Register( W );
			Ply = Gw.Wrap( P );
			Swep = (PersonalShield)Gw.Create( "personal_shield" );
			Swep.Owner = Ply;
		}
		public void Run( double s ) { for ( var i = 0; i < s / W.TickInterval; i++ ) W.Tick(); }
		public double Hit( double dmg )
		{
			var d = new Wire.Gmod.DamageInfo { Damage = dmg };
			hook.Call( "EntityTakeDamage", Ply, null, null, dmg, d );
			return d.Damage;
		}
	}

	[Fact]
	public void PrimaryEngagesAndSecondaryDisengages()
	{
		var r = new Rig();
		r.Swep.PrimaryAttack();
		Assert.True( r.Ply["pShielded"] is true );
		r.Swep.SecondaryAttack();
		Assert.True( r.Ply["pShielded"] is false );
	}

	[Fact]
	public void TheTimerChargesTheStrengthWhileUnshielded()
	{
		var r = new Rig();
		r.Run( 1 );
		Assert.True( r.Ply.GetNWBool( "Has.A.pShield", false ) );
		Assert.True( r.Ply.GetNWFloat( "pShieldStrength", 0 ) > 0 );
	}

	[Fact]
	public void ShieldAbsorbsDamageAndLosesAtenthOfItInStrength()
	{
		var r = new Rig();
		r.Run( 30 ); // charge to 100
		r.Swep.PrimaryAttack();
		var before = r.Ply.GetNWFloat( "pShieldStrength", 0 );
		Assert.Equal( 100, before, 0 );
		Assert.Equal( 0, r.Hit( 50 ) );
		Assert.Equal( before - 5, r.Ply.GetNWFloat( "pShieldStrength", 0 ), 3 );
	}

	[Fact]
	public void WithoutAShieldTheDamageGoesThrough()
	{
		var r = new Rig();
		r.Run( 30 );
		Assert.Equal( 50, r.Hit( 50 ) );
	}
}
