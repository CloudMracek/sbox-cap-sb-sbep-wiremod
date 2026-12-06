using Wire.Gmod;

namespace Wire.Cap.Effects;

/// <summary>The registrations of the lua/effects files (effects.Register), made once per world from WeaponClasses.Register.</summary>
public static class EffectClasses
{
	public static void Load( GmodWorld w )
	{
		EffectHitFnp90.Load( w );
		HdPush.Load( w );
		HdKill.Load( w );
		ComDeviceLight.Load( w );
		TokraShield.Load( w );
		Pshield.Load( w );
		PshieldHit.Load( w );
		ShieldCoreHitAtl.Load( w );
		AvonEnergyMuzzle.Load( w );
		JumpIn.Load( w );
		JumpOut.Load( w );
		ThrusterRing.Load( w );
		ShieldHit.Load( w );
		UnstableZapExplosion.Load( w );
		StargateKawoosh.Load( w );
		RedTracer.Load( w );
		TacSmoke.Load( w );
		EnergyLaser2p.Load( w );
		IrisBuble.Load( w );
		ShieldCoreFlashAtl.Load( w );
		ShieldCoreFlash.Load( w );
		ShieldEngage.Load( w );
		ArthurCloakLight.Load( w );
		ConstShield.Load( w );
		ShieldCoreHit.Load( w );
		Wraithbeam.Load( w );
		ShieldCorePreview.Load( w );
		DakaraWave.Load( w );
		GateEnter.Load( w );
		GateEnterSuper.Load( w );
		GateEnterKawoosh.Load( w );
		ArthurCloak.Load( w );
		SodanCloakEffect.Load( w );
		Hyperspace.Load( w );
		McdSpawn.Load( w );
		Oneillbeam.Load( w );
		DirectionalNuke.Load( w );
		EventhorizonStabilize.Load( w );
		DestinyLaunch.Load( w );
		EnergyGlow.Load( w );
		TamperedZpmNuke.Load( w );
		EventhorizonRefract.Load( w );
		EventhorizonOpen.Load( w );
		EventhorizonCollapse.Load( w );
		EnergyExplosion.Load( w );
		EnergyImpact.Load( w );
		DakaraCharging.Load( w );
		EnergyMuzzleAsuran.Load( w );
		GateweaponOut.Load( w );
		Ag3Beams.Load( w );
		UnstableZap.Load( w );
		WraithEffect.Load( w );
		Unstable.Load( w );
		GateweaponBeams.Load( w );
		Dirtyxplo.Load( w );
		EnergyBeamEffect.Load( w );
		StargateKawooshMovie.Load( w );
		OldPropspawn.Load( w );
		ShipShieldEngage.Load( w );
		TeleportEffect.Load( w );
		Inbeam.Load( w );
	}
}
