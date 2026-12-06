using System;
using System.Collections.Generic;

namespace Wire;

/// <summary>
/// The lua/entities/gmod_wire_*.lua files translated so far (Wiremod/Entities, one C# file per Lua file, on <see cref="BaseWireEntity"/>): GMod
/// registers the entity folder after the autorun files, so <see cref="WireLoad"/> runs their file level (scripted_ents registration and
/// duplicator.RegisterEntityClass) after base_wire_entity.lua. The engine layer spawns these classes as <see cref="WireEntDevice"/>.
/// </summary>
public static class WireEntities
{
	/// <summary>Class name to the file level of its Lua file, in the order GMod finds the entity files (alphabetical).</summary>
	public static readonly SortedDictionary<string, Action> Classes = new( StringComparer.Ordinal )
	{
		["gmod_wire_addressbus"] = GmodWireAddressbus.Load,
		["gmod_wire_adv_emarker"] = GmodWireAdvEmarker.Load,
		["gmod_wire_adv_input"] = GmodWireAdvInput.Load,
		["gmod_wire_button"] = GmodWireButton.Load,
		["gmod_wire_dynamic_button"] = GmodWireDynamicButton.Load,
		["gmod_wire_dual_input"] = GmodWireDualInput.Load,
		["gmod_wire_emarker"] = GmodWireEmarker.Load,
		["gmod_wire_gps"] = GmodWireGps.Load,
		["gmod_wire_hologrid"] = GmodWireHologrid.Load,
		["gmod_wire_gyroscope"] = GmodWireGyroscope.Load,
		["gmod_wire_numpad"] = GmodWireNumpad.Load,
		["gmod_wire_lamp"] = GmodWireLamp.Load,
		["gmod_wire_input"] = GmodWireInput.Load,
		["gmod_wire_light"] = GmodWireLight.Load,
		["gmod_wire_output"] = GmodWireOutput.Load,
		["gmod_wire_relay"] = GmodWireRelay.Load,
		["gmod_wire_speedometer"] = GmodWireSpeedometer.Load,
		["gmod_wire_value"] = GmodWireValue.Load,
		["gmod_wire_data_satellitedish"] = GmodWireDataSatellitedish.Load,
		["gmod_wire_data_store"] = GmodWireDataStore.Load,
		["gmod_wire_data_transferer"] = GmodWireDataTransferer.Load,
		["gmod_wire_dataplug"] = GmodWireDataplug.Load,
		["gmod_wire_dataport"] = GmodWireDataport.Load,
		["gmod_wire_hdd"] = GmodWireHdd.Load,
		["gmod_wire_locator"] = GmodWireLocator.Load,
		["gmod_wire_sensor"] = GmodWireSensor.Load,
		["gmod_wire_waypoint"] = GmodWireWaypoint.Load,
		["gmod_wire_radio"] = GmodWireRadio.Load,
		["gmod_wire_twoway_radio"] = GmodWireTwowayRadio.Load,
		["gmod_wire_target_finder"] = GmodWireTargetFinder.Load,
		["gmod_wire_buoyancy"] = GmodWireBuoyancy.Load,
		["gmod_wire_clutch"] = GmodWireClutch.Load,
		["gmod_wire_balloondeployer"] = GmodWireBalloondeployer.Load,
		["gmod_wire_cameracontroller"] = GmodWireCameracontroller.Load,
		["gmod_wire_cd_disk"] = GmodWireCdDisk.Load,
		["gmod_wire_cd_lock"] = GmodWireCdLock.Load,
		["gmod_wire_cd_ray"] = GmodWireCdRay.Load,
		["gmod_wire_dhdd"] = GmodWireDhdd.Load,
		["gmod_wire_datarate"] = GmodWireDatarate.Load,
		["gmod_wire_datasocket"] = GmodWireDatasocket.Load,
		["gmod_wire_extbus"] = GmodWireExtbus.Load,
		["gmod_wire_plug"] = GmodWirePlug.Load,
		["gmod_wire_socket"] = GmodWireSocket.Load,
	};

	public static void Load()
	{
		foreach ( var load in Classes.Values ) load();
	}
}
