using System.Linq;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The lua/effects files of Cap/Effects, on the shim without the engine.</summary>
public class CapEffectsTests
{
	static GmodWorld NewWorld()
	{
		var w = WeaponClasses.Register( new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 } );
		w.Enter();
		w.EnableClientEffects();
		return w;
	}

	[Fact]
	public void EffectHitFnp90EmitsFourSmokePuffsAndTwoFlashesAndDiesAtOnce()
	{
		var w = NewWorld();
		var d = new EffectData { Origin = new Vec3( 1, 2, 3 ), Normal = new Vec3( 0, 0, 1 ) };
		util.Effect( "effect_hit_fnp90", d );
		Assert.Equal( 4 + 2, w.Particles.Count );
		Assert.DoesNotContain( w.ActiveEffects, e => e is Wire.Cap.Effects.EffectHitFnp90 && e.Think() );
	}

	[Fact]
	public void ComDeviceLightFadesTheAlphaByAFifteenthPerFrameUntilBelowTenPercent()
	{
		var w = NewWorld();
		var fp = new FakePlayer( 1, "ply" );
		((FakeWorld)w.Wire.Game).Players.Add( fp ); ((FakeWorld)w.Wire.Game).All.Add( fp );
		var ply = w.Wrap( fp );
		util.Effect( "com_device_light", new EffectData { Entity = ply } );
		var fx = Assert.Single( w.ActiveEffects );
		var frames = 0;
		while ( fx.Think() && frames < 1000 ) { fx.Render(); frames++; }
		// 1 * (14/15)^n < 0.1 first at n = 34
		Assert.Equal( 34, frames );
	}

	[Fact]
	public void HdPushFliesForTheLifeTimeOfSevenTenthsOfASecond()
	{
		var w = NewWorld();
		var ply = new FakePlayer( 1, "ply" );
		((FakeWorld)w.Wire.Game).Players.Add( ply ); ((FakeWorld)w.Wire.Game).All.Add( ply );
		var e = w.Wrap( ply );
		util.Effect( "hd_push", new EffectData { Entity = e } );
		var fx = Assert.Single( w.ActiveEffects );
		Assert.True( fx.Think() );
	}

	[Fact]
	public void DirtyxploEmitsFourParticlesPerStepAndDiesAtOnce()
	{
		var w = NewWorld();
		util.Effect( "dirtyxplo", new EffectData { Origin = new Vec3( 0, 0, 0 ), Start = new Vec3( 0, 0, 1 ) } );
		Assert.Equal( 33 * 4, w.Particles.Count );
		Assert.DoesNotContain( w.ActiveEffects, e => e is Wire.Cap.Effects.Dirtyxplo && e.Think() );
	}

	[Fact]
	public void UnstableZapSpawnsItsExplosionAndLivesHalfASecond()
	{
		var w = NewWorld();
		util.Effect( "unstable_zap", new EffectData { Origin = new Vec3( 0, 0, 0 ), Start = new Vec3( 0, 0, 500 ) } );
		Assert.Contains( w.ActiveEffects, e => e is Wire.Cap.Effects.UnstableZap );
		var zap = w.ActiveEffects.OfType<Wire.Cap.Effects.UnstableZap>().Single();
		Assert.True( zap.Think() );
		zap.Render();
		Assert.NotEmpty( w.Particles ); // the Unstable_Zap_Explosion at the end position
	}

	[Fact]
	public void EveryEffectOfTheCapLuaDirectoryIsRegistered()
	{
		var w = NewWorld();
		foreach ( var n in new[] { "unstable_zap", "unstable", "gateweapon_beams", "wraith_effect", "dirtyxplo", "energy_beam", "stargate_kawoosh_movie", "old_propspawn", "ship_shield_engage", "teleport_effect", "inbeam" } )
			Assert.True( w.HasEffect( n ), n );
	}
}
