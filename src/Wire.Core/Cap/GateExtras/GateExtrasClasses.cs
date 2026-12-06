using Wire.Gmod;

namespace Wire.Cap.GateExtras;

/// <summary>
/// The file level registrations of floorchevron, brazier, kino_dispenser, mobile_dhd, gravitycontroller and destiny_console, made once per world.
/// GAP: the <c>StarGate.CheckModule("extra"/"base")</c> returns of those files are not ported (the modules are always on).
/// </summary>
public static class GateExtrasClasses
{
	const string Key = "cap.gateextras.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = GmodWorld.For( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		// lua/stargate/server/convars.lua: CreateConVar("CAP_"..val[2].."_max", val[3]) for {"KINO Dispenser", "dispenser", 1} and {"Destiny Console", "destcon", 5}
		Gmod.Gmod.CreateConVar( "CAP_dispenser_max", "1" );
		Gmod.Gmod.CreateConVar( "CAP_destcon_max", "5" );
		Wire.Cap.Protection.Load( w ); // lua/stargate/shared/protection.lua
		w.Register( "gmod_light", () => new GmodLight() );
		w.Register( "floorchevron", () => new FloorchevronEntity() );
		BrazierEntity.Register( w );
		KinoDispenserEntity.Register( w );
		MobileDhdEntity.Register( w );
		GravitycontrollerEntity.Register( w );
		DestinyConsoleEntity.Register( w );
		DestinyConsoleCl.Load( w ); // lua/entities/destiny_console/cl_init.lua
		// lua/entities of Cap/Ents
		Gmod.Gmod.CreateConVar( "CAP_minidrone_max", "2" ); // convars.lua {"MiniDrone Platform", "minidrone", 2}
		Wire.Cap.Ents.SgAdrenalineThrownEntity.Register( w );
		Wire.Cap.Ents.CallForwardingDeviceEntity.Register( w );
		Wire.Cap.Ents.ComstonesStoneEntity.Register( w );
		Wire.Cap.Ents.ComstonesTabletEntity.Register( w );
		Wire.Cap.Ents.VirusEntity.Register( w );
		Wire.Cap.Ents.MinidronePlatformEntity.Register( w );
		Wire.Cap.Ents.NaquadahBottleEntity.Register( w );
		Wire.Cap.Ents.DestinyTimerEntity.Register( w );
		Wire.Cap.Weapons.AsuranGateWeapon.Register( w );
		Wire.Cap.Molecular.MolecularConstructionDeviceEntity.Register( w );
		Wire.Cap.Ents.OriSatelliteEntity.Register( w );
		Wire.Cap.Ents.HorizonEntity.Register( w );
		Wire.Cap.ArthurMantle.ArthurMantleEntity.Register( w );
		Wire.Cap.Ents.ShipHangarEntity.Register( w );
		Wire.Cap.Ents.SodanObeliskEntity.Register( w );
		Wire.Cap.Ents.StaffStationaryPartEntity.Register( w );
		Wire.Cap.Ents.StaffStationaryEntity.Register( w );
		Wire.Cap.Ents.WraithBombEntity.Register( w );
		Wire.Cap.Ents.TelchakEntity.Register( w );
		Wire.Cap.Ents.KinoBallEntity.Register( w );
		Wire.Cap.Ents.DakaraBuildingEntity.Register( w );
		Wire.Cap.Ents.ControlPanel.Register( w );
		Wire.Cap.Ents.AncientControlPanel.Register( w );
		Wire.Cap.Ents.CapConsole.Register( w );
		Wire.Cap.Ents.CapDoors.Register( w );
		Wire.Cap.Ents.CapDoorsFrame.Register( w );
		Wire.Cap.Ents.TollanDisabler.Register( w );
		Wire.Cap.Ents.JammingDevice.Register( w );
		Wire.Cap.Ents.CloakingGenerator.Register( w );
		Wire.Cap.Ents.DakaraButton.Register( w );
		Wire.Cap.Ents.DakaraDoor.Register( w );
		Wire.Cap.Ents.ControlChairEntity.Register( w );
		Wire.Cap.Ents.AppleCoreEntity.Register( w );
		Wire.Cap.Ents.Ag3Entity.Register( w );
		Wire.Cap.Ents.LucianDoorOpenerEntity.Register( w );
		Wire.Cap.Ents.AncientObeliskEntity.Register( w );
		Wire.Cap.Ents.LauncherDronesEntity.Register( w );
		Wire.Cap.Ents.DroneLauncherEntity.Register( w );
		Wire.Cap.Ents.SgTurretTollanEntity.Register( w );
		Wire.Cap.Ents.SgTurretShiprailEntity.Register( w );
		Wire.Cap.Ents.SgTurretDestmainEntity.Register( w );
		Wire.Cap.Ents.SgTurretDestmedEntity.Register( w );
		Wire.Cap.Ents.SgTurretDestsmallEntity.Register( w );
		Wire.Cap.Ents.SgTurretPartEntity.Register( w );
		Wire.Cap.Ents.SgTurretBaseEntity.Register( w );
		Wire.Cap.Ents.LanteanHoloEntity.Register( w );
		Wire.Cap.Ents.DirectionalNukeEntity.Register( w );
		Wire.Cap.Ents.OriBeamCannonEntity.Register( w );
		Wire.Cap.Ents.BlackHolePowerEntity.Register( w );
		Wire.Cap.Ents.AshenDefenceEntity.Register( w );
		Wire.Cap.Ents.AsgardBeamEntity.Register( w );
		Wire.Cap.Ents.AntiPriorEntity.Register( w );
		Wire.Cap.Ents.SgcZpmHubEntity.Register( w );
		Wire.Cap.Ents.AsuranZpmHubEntity.Register( w );
		Wire.Cap.Ents.ZpmHubEntity.Register( w );
		Wire.Cap.Ents.TamperedZpmEntity.Register( w );
		Wire.Cap.Ents.NaqGenMk2Entity.Register( w );
		Wire.Cap.Ents.NaquadahGeneratorEntity.Register( w );
		Wire.Cap.Ents.ZpmMk3Entity.Register( w );
		return w;
	}
}
