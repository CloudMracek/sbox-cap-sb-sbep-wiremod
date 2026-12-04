using Wire.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// The file level registrations of the staff, zat and GDO Lua files (weapon_staff, ori_staff_weapon, weapon_zat, weapon_gdo, energy_pulse,
/// the energy_muzzle / zat_* effects and iris_computer), made once per world.
/// </summary>
public static class WeaponClasses
{
	const string Key = "cap.weapons.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = GmodWorld.For( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		// weapons (the scripted SWEP classes are what ents.Create / Give instantiate)
		w.Register( "weapon_staff", () => new WeaponStaff() );
		w.Register( "ori_staff_weapon", () => new OriStaffWeapon() );
		w.Register( "weapon_zat", () => new WeaponZat() );
		w.Register( "weapon_gdo", () => new WeaponGdo() );
		w.Register( "weapon_malp_remote", () => new WeaponMalpRemote() );
		w.Register( "personal_shield", () => new PersonalShield() );
		w.Register( "weapon_jumper_remote", () => new Wire.Cap.Ships.WeaponJumperRemote() );
		WeaponStaff.Load( w, () => new WeaponStaff() );
		OriStaffWeapon.Load( w, () => new OriStaffWeapon() );
		WeaponZat.Load( w, () => new WeaponZat() );
		WeaponGdo.Load( w, () => new WeaponGdo() );
		WeaponMalpRemote.Load( w, () => new WeaponMalpRemote() );
		PersonalShield.Load( w, () => new PersonalShield() );
		Wire.Cap.Ships.WeaponJumperRemote.Load( w, () => new Wire.Cap.Ships.WeaponJumperRemote() );
		Malp.Register( w );
		MalpCl.Load( w );
		// projectile and effects
		EnergyPulse.Load( w );
		EnergyBeam.Load( w );
		GateOverloader.Register( w );
		Wire.Cap.Ships.PuddleJumper.Register( w );
		Wire.Cap.Ships.PuddleJumperCl.Load( w );
		Wire.Cap.Ships.SgVehicleBase.Register( w );
		Wire.Cap.Ships.SgVehicleDart.Register( w );
		Wire.Cap.Ships.SgVehicleGlider.Register( w );
		Wire.Cap.Ships.SgVehicleGateGlider.Register( w ); Wire.Cap.Ships.SgVehicleShuttle.Register( w ); Wire.Cap.Ships.SgVehicleTeltac.Register( w ); Wire.Cap.Ships.SgVehicleF302.Register( w ); Wire.Cap.Ships.StaffWeaponGlider.Register( w ); Wire.Cap.Ships.ShuttleTurret.Register( w ); Wire.Cap.Ents.WraithsGrenade.Register( w ); Wire.Cap.Ents.MinidroneKeyEnt.Register( w ); Wire.Cap.Weapons.KullDisruptor.Register( w ); Wire.Cap.Ships.ChairDrone.Register( w ); Wire.Cap.Ents.GateNukeRings.Register( w ); Wire.Cap.Ents.GoauldDhdProp.Register( w ); Wire.Cap.Ents.SupergateDhd.Register( w ); Wire.Cap.Ents.AtlantisLight.Register( w ); Wire.Cap.Ents.SgTurretDaedalus.Register( w ); Wire.Cap.Ents.SatBlastWave.Register( w ); Wire.Cap.Ents.HorizonMissileEnt.Register( w ); Wire.Cap.Ents.TacBomb.Register( w ); Wire.Cap.Ents.NaquadahBomb.Register( w ); Wire.Cap.Weapons.EnergyPulseStun.Register( w ); Wire.Cap.Ents.WraithHarvester.Register( w ); Wire.Cap.Ships.SgVehicleDaedalus.Register( w ); Wire.Cap.Ents.GateNuke.Register( w ); GateNukeExplosion.Load( w ); GateNukeExplosionBits.Load( w ); WeaponSgTac.Register( w ); Wire.Cap.Ents.EnergyBeam2.Register( w );
		Wire.Cap.Ships.Drone.Register( w ); Wire.Cap.Ships.MiniDrone.Register( w ); Wire.Cap.Weapons.SodanCloak.Register( w ); Wire.Cap.Weapons.NoxHands.Register( w ); Wire.Cap.Weapons.WeaponAsura.Register( w ); Wire.Cap.Weapons.MinidroneKey.Register( w ); Wire.Cap.Weapons.AtanikArmband.Register( w ); Wire.Cap.Weapons.Dagger.Register( w ); Wire.Cap.Weapons.WeaponRingcaller.Register( w ); Wire.Cap.Weapons.WeaponDexgun.Register( w ); Wire.Cap.Weapons.WeaponWraith.Register( w ); Wire.Cap.Weapons.WraithBlaster.Register( w ); Wire.Cap.Weapons.WraithGrenade.Register( w ); Wire.Cap.Weapons.LucianDoorOpenerWep.Register( w ); Wire.Cap.Weapons.SgMedkit.Register( w ); Wire.Cap.Weapons.KinoRemote.Register( w ); Wire.Cap.Weapons.WeaponHandDevice.Register( w ); Wire.Cap.Weapons.GoauldDhd.Register( w ); Wire.Cap.Weapons.Lsd.Register( w ); Wire.Cap.Weapons.SgAdrenaline.Register( w ); Wire.Cap.Weapons.VVirus.Register( w ); Wire.Cap.Weapons.Fnp90.Register( w );
		Wire.Cap.Ships.Cloaking.Register( w );
		Wire.Cap.Ships.JumperButton.Register( w );
		EnergyPulseCl.Load( w );
		EnergyMuzzle.Load( w );
		ZatImpact.Load( w );
		ZatDisintegrate.Load( w );
		ZatTracer.Load( w );
		// stationary_railgun and its effects
		StationaryRailgun.Register( w );
		BulletTracer.Load( w );
		EnergyHit.Load( w );
		Wire.Cap.Effects.EffectClasses.Load( w );
		// iris_computer
		IrisComputer.Register( w );
		return w;
	}
}
