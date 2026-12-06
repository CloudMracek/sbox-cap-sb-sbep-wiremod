using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire;

/// <summary>
/// The stool files of lua/wire/stools translated whole (one WireStool*.cs per Lua file, in the table order of docs/wiremod-parity.md; tools/stooldiff/gen_registry.py
/// rewrites this list). Each Load() is the file level of its Lua file: it runs WireToolSetup.open ... close and returns the TOOL. The toolgun host calls it
/// once per toolgun (every toolgun owns its TOOL, as GMod builds one per SWEP). ToolRegistry takes these before the typed WireTool classes
/// of Tools/*.cs, which are deleted as their file lands here.
/// </summary>
public static class WireStools
{
	/// <summary>The file run on the server for the TOOL, and in the CLIENT realm for its Information and language strings (the typed host shows the help of the toolgun).</summary>
	static Func<WireToolObj> Both( Func<WireToolObj> load ) => () =>
	{
		var tool = load();
		WireToolSetup.ForceClient = true;
		try
		{
			var client = load();
			tool.Information = client.Information;
			foreach ( var kv in client.Lang ) tool.Lang[kv.Key] = kv.Value;
			tool.Wire_ToolMenuIcon = client.Wire_ToolMenuIcon;
		}
		finally { WireToolSetup.ForceClient = false; }
		ToolLinkAdapters.Apply( tool );
		return tool;
	};

	public static Func<WireToolObj>[] All => Raw.Select( Both ).ToArray();

	static readonly Func<WireToolObj>[] Raw =
	{
		WireStool7seg.Load,
		WireStoolAddressbus.Load,
		WireStoolAdvEmarker.Load,
		WireStoolAdvInput.Load,
		WireStoolBalloondeployer.Load,
		WireStoolBuoyancy.Load,
		WireStoolButton.Load,
		WireStoolCam.Load,
		WireStoolCdRay.Load,
		WireStoolCharacterlcd.Load,
		WireStoolColorer.Load,
		WireStoolConsolescreen.Load,
		WireStoolDamageDetector.Load,
		WireStoolDataSatellitedish.Load,
		WireStoolDataStore.Load,
		WireStoolDataTransferer.Load,
		WireStoolDataport.Load,
		WireStoolDatarate.Load,
		WireStoolDetonator.Load,
		WireStoolDhdd.Load,
		WireStoolDigitalscreen.Load,
		WireStoolDualInput.Load,
		WireStoolDynamicButton.Load,
		WireStoolEmarker.Load,
		WireStoolExitPoint.Load,
		WireStoolExplosive.Load,
		WireStoolExtbus.Load,
		WireStoolEyepod.Load,
		WireStoolForcer.Load,
		WireStoolFreezer.Load,
		WireStoolGimbal.Load,
		WireStoolGps.Load,
		WireStoolGpulibSwitcher.Load,
		WireStoolGrabber.Load,
		WireStoolGraphicsTablet.Load,
		WireStoolGyroscope.Load,
		WireStoolHoloemitter.Load,
		WireStoolHologrid.Load,
		WireStoolHoverball.Load,
		WireStoolIgniter.Load,
		WireStoolIndicator.Load,
		WireStoolInput.Load,
		WireStoolInteractiveprop.Load,
		WireStoolKeypad.Load,
		WireStoolLasReceiver.Load,
		WireStoolLatch.Load,
		WireStoolLever.Load,
		WireStoolLight.Load,
		WireStoolLocator.Load,
		WireStoolMaterializer.Load,
		WireStoolNailer.Load,
		WireStoolNumpad.Load,
		WireStoolOscilloscope.Load,
		WireStoolOutput.Load,
		WireStoolPainter.Load,
		WireStoolPixel.Load,
		WireStoolPod.Load,
		WireStoolRadio.Load,
		WireStoolRanger.Load,
		WireStoolRelay.Load,
		WireStoolRom.Load,
		WireStoolRtCamera.Load,
		WireStoolRtScreen.Load,
		WireStoolScreen.Load,
		WireStoolSensor.Load,
		WireStoolSimpleExplosive.Load,
		WireStoolSoundemitter.Load,
		WireStoolSpawner.Load,
		WireStoolSpeedometer.Load,
		WireStoolTargetFinder.Load,
		WireStoolTeleporter.Load,
		WireStoolTextentry.Load,
		WireStoolTextreceiver.Load,
		WireStoolThruster.Load,
		WireStoolTurret.Load,
		WireStoolTwowayRadio.Load,
		WireStoolUser.Load,
		WireStoolVehicle.Load,
		WireStoolWatersensor.Load,
		WireStoolWaypoint.Load,
		WireStoolWeight.Load,
	};
}
