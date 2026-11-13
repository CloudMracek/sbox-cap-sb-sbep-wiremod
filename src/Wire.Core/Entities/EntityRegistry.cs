using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>Class name -> factory for the wire devices (WireLib.MakeWireEnt by class name); the engine layer spawns through it.</summary>
public static class EntityRegistry
{
	static readonly SortedDictionary<string, Func<WireWorld, WireDevice>> factories = new( StringComparer.Ordinal );

	static EntityRegistry()
	{
		Add( w => new WireButton( w ) );
		Add( w => new GyropodAdvanced( w ) );
		Add( w => new WirelessGyropod( w ) );
		Add( w => new LivableModule( w ) );
		Add( w => new SbepSprite( w ) );
		Add( w => new SbepDoor( w ) );
		Add( w => new SbepDoorController( w ) );
		Add( w => new SbepDockingClamp( w ) );
		Add( w => new SbepElevHousing( w ) );
		Add( w => new SbepElevSystem( w ) );
		Add( w => new WireEgp( w ) );
		Add( w => new WireEgpEmitter( w ) );
		Add( w => new WireEgpHud( w ) );
		Add( w => new WireDynamicButton( w ) );
		Add( w => new WireValue( w ) );
		Add( w => new WireInputKey( w ) );
		Add( w => new WireOutputKey( w ) );
		Add( w => new WireDualInput( w ) );
		Add( w => new WireAdvInput( w ) );
		Add( w => new WireIndicator( w ) );
		Add( w => new WireRelay( w ) );
		Add( w => new WireNumpadDevice( w ) );
		Add( w => new WireLatch( w ) );
		Add( w => new WireLever( w ) );
		Add( w => new WireHudIndicator( w ) );
		Add( w => new WireKeypad( w ) );
		Add( w => new WireTextReceiver( w ) );
		Add( w => new WireTextEntry( w ) );
		Add( w => new WireFriendsList( w ) );
		Add( w => new WireTextScreen( w ) );
		Add( w => new WireKeyboard( w ) );
		Add( w => new WireAddressBus( w ) );
		Add( w => new WireDataPort( w ) );
		Add( w => new WireDataRate( w ) );
		Add( w => new WirePlug( w ) );
		Add( w => new WireSocket( w ) );
		Add( w => new WireDataPlug( w ) );
		Add( w => new WireDataSocket( w ) );
		Add( w => new WireDataStore( w ) );
		Add( w => new WireDataTransferer( w ) );
		Add( w => new WireDataSatelliteDish( w ) );
		Add( w => new WireExtBus( w ) );
		Add( w => new WireHdd( w ) );
		Add( w => new WireDhdd( w ) );
		Add( w => new WirePixel( w ) );
		Add( w => new WireScreen( w ) );
		Add( w => new WireOscilloscope( w ) );
		Add( w => new WireGraphicsTablet( w ) );
		Add( w => new WireUser( w ) );
		Add( w => new WireTrigger( w ) );
		Add( w => new WireLocator( w ) );
		Add( w => new WireSensor( w ) );
		Add( w => new WireWaypoint( w ) );
		Add( w => new WireRadio( w ) );
		Add( w => new WireTwoWayRadio( w ) );
		Add( w => new WireWeight( w ) );
		Add( w => new WireGps( w ) );
		Add( w => new WireSpeedometer( w ) );
		Add( w => new WireGyroscope( w ) );
		Add( w => new WireSpawner( w ) );
		Add( w => new WireRanger( w ) );
		Add( w => new WireCdDisk( w ) );
		Add( w => new WireCdLock( w ) );
		Add( w => new WireCdRay( w ) );
		Add( w => new WireTargetFinder( w ) );
		Add( w => new WireWaterSensor( w ) );
		Add( w => new WireVehicle( w ) );
		Add( w => new WireEyePod( w ) );
		Add( w => new WirePod( w ) );
		Add( w => new WireTeleporter( w ) );
		Add( w => new WireAdvEmarker( w ) );
		Add( w => new WireEmarker( w ) );
		Add( w => new WireHoloGrid( w ) );
		Add( w => new WireHoloEmitter( w ) );
		Add( w => new WireLasReceiver( w ) );
		Add( w => new WireDetonator( w ) );
		Add( w => new WireDamageDetector( w ) );
		Add( w => new WireExitPoint( w ) );
		Add( w => new WireInteractiveProp( w ) );
		Add( w => new WireDigitalScreen( w ) );
		Add( w => new WireConsoleScreen( w ) );
		Add( w => new WireCharacterLcd( w ) );
		Add( w => new WireLamp( w ) );
		Add( w => new WireLight( w ) );
		Add( w => new WireThruster( w ) );
		Add( w => new WireHoverball( w ) );
		Add( w => new WireHydraulic( w ) );
		Add( w => new WireMotor( w ) );
		Add( w => new WireWheel( w ) );
		Add( w => new WireTurret( w ) );
		Add( w => new WireExplosive( w ) );
		Add( w => new WireSimpleExplosive( w ) );
		Add( w => new WireIgniter( w ) );
		Add( w => new WireForcer( w ) );
		Add( w => new WireGrabber( w ) );
		Add( w => new WireNailer( w ) );
		Add( w => new WireColorer( w ) );
		Add( w => new WirePainter( w ) );
		Add( w => new WireMaterializer( w ) );
		Add( w => new WireClutch( w ) );
		Add( w => new WireBuoyancy( w ) );
		Add( w => new WireBalloonDeployer( w ) );
		Add( w => new WireCameraController( w ) );
		Add( w => new WireRtCamera( w ) );
		Add( w => new WireRtScreen( w ) );
		Add( w => new WireTrail( w ) );
		Add( w => new WireSoundEmitter( w ) );
		Add( w => new WireFxEmitter( w ) );
		Add( w => new WireFreezer( w ) );
		Add( w => new WireGimbal( w ) );
		Add( w => new WireGpuLibController( w ) );
		Add( w => new WireVectorThruster( w ) );
		Add( w => new GeneratorEnergyFusion( w ) );
		Add( w => new GeneratorEnergyHydro( w ) );
		Add( w => new GeneratorEnergySolar( w ) );
		Add( w => new GeneratorEnergyWind( w ) );
		Add( w => new GeneratorRamscoop( w ) );
		Add( w => new BaseTerraformer( w ) );
		Add( w => new GeneratorGas( w ) );
		Add( w => new GeneratorGasO2hWater( w ) );
		Add( w => new GeneratorGasSteam( w ) );
		Add( w => new GeneratorLiquidHvywater( w ) );
		Add( w => new GeneratorLiquidNitrogen( w ) );
		Add( w => new GeneratorLiquidWater( w ) );
		Add( w => new GeneratorLiquidWater2( w ) );
		Add( w => new GeneratorRecyclerLiqNitrogen( w ) );
		Add( w => new GeneratorRecyclerNitrogen( w ) );
		Add( w => new GeneratorEnergySteamTurbine( w ) );
		Add( w => new Rd3Entity( w ) );
		Add( w => new RdPump( w ) );
		Add( w => new RdEntValve( w ) );
		Add( w => new RdNodeValve( w ) );
		Add( w => new RdOneWayValve( w ) );
		Add( w => new ResourceNode( w ) );
		Add( w => new StorageEnergy( w ) );
		Add( w => new StorageGas( w ) );
		Add( w => new StorageLiquidWater( w ) );
		Add( w => new StorageLiquidHvywater( w ) );
		Add( w => new StorageLiquidNitrogen( w ) );
		Add( w => new StorageHotLiquidNitrogen( w ) );
		Add( w => new StorageGasSteam( w ) );
		Add( w => new StorageCache( w ) );
		Add( w => new SbEnvironmentEntity( w ) );
		Add( w => new SbPlanet1( w ) );
		Add( w => new SbPlanet2( w ) );
		Add( w => new SbCubeEnvironment( w ) );
		Add( w => new SbStar1( w ) );
		Add( w => new SbStar2( w ) );
		Add( w => new GravityControl( w ) );
		Add( w => new ClimateControl( w ) );
		Add( w => new AirExchanger( w ) );
		Add( w => new TemperatureExchanger( w ) );
		Add( w => new OtherDispenser( w ) );
		Add( w => new OtherLamp( w ) );
		Add( w => new OtherSpotlight( w ) );
		Add( w => new OtherProbe( w ) );
		Add( w => new OtherScreen( w ) );
		Add( w => new NaturePlant( w ) );
		Add( w => new NatureDevTree( w ) );
	}

	static void Add( Func<WireWorld, WireDevice> f )
	{
		// A probe instance would join the world, so the class name is read from a throwaway world.
		var probe = f( new WireWorld() );
		factories[probe.ClassName] = f;
		probe.Remove();
	}

	public static IReadOnlyList<string> Names => factories.Keys.ToList();

	public static bool Has( string className ) => factories.ContainsKey( className );

	/// <summary>Creates a device and applies its duplicator settings; null for an unknown class.</summary>
	public static WireDevice? Create( WireWorld world, string className, IReadOnlyDictionary<string, object>? settings = null, IGamePlayer? owner = null )
	{
		if ( !factories.TryGetValue( className, out var f ) ) return null;
		var d = f( world );
		d.PlayerOverride = owner;
		d.ApplySettings( settings ?? new Dictionary<string, object>() );
		return d;
	}
}
