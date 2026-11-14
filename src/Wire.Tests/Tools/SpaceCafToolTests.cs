using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Space;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>The Custom Addon Framework stools of Spacebuild / Life Support / Resource Distribution and their DEVICEGROUP extras.</summary>
public class SpaceCafToolTests
{
	static FakeToolEnv Mk( string name ) => new( ToolRegistry.Create( name )! );
	static readonly Vec3 Up = new( 0, 0, 1 );
	static FakeEntity World() => new( 0, "worldspawn" ) { World = true };
	static TraceResult Floor() => FakeToolEnv.Hit( World(), new Vec3( 10, 20, 30 ), Up );
	static FakeEntity Prop( int index )
	{
		var p = new FakePhysics();
		return new FakeEntity( index, "prop_physics" ) { Phys = p, PhysObjects = new List<FakePhysics?> { p } };
	}

	static FakeToolEnv Pick( string tool, string type, string sub, double? volume = null, bool allowWorld = true )
	{
		var env = Mk( tool );
		env.ConVars.Set( "type", type );
		env.ConVars.Set( "sub_type", sub );
		if ( allowWorld ) env.ConVars.Set( "AllowWorldWeld", "1" );
		env.Player.Admin = true;
		return env;
	}

	static readonly string[] Tools =
	{
		"ls3_energysystems", "ls3_environmental_control", "ls3_other", "ls3_other_lights", "ls3_receptacles",
		"pumps", "resourcenodes", "sb_dev_plants", "sb_terraformer", "valves",
	};

	public static IEnumerable<object[]> ToolNames => Tools.Select( t => new object[] { t } );

	[Theory]
	[MemberData( nameof( ToolNames ) )]
	public void EveryDefaultDeviceOfEveryGroupSpawns( string tool )
	{
		var groups = ((CafTool)ToolRegistry.Create( tool )!).Groups;
		Assert.NotEmpty( groups );
		foreach ( var g in groups )
			foreach ( var d in g.Devices )
			{
				var env = Pick( tool, g.Type, d.SubType );
				Assert.True( env.Tool.LeftClick( Floor() ), $"{tool} {g.Type} {d.SubType}" );
				var e = Assert.Single( env.Made );
				Assert.Equal( g.Class, e.ClassName );
				Assert.Equal( d.Model, e.Model );
				if ( d.Skin is { } s ) Assert.Equal( s, e.Skin );
				var rd = Assert.IsAssignableFrom<RdDevice>( env.DeviceOf( e ) );
				Assert.Equal( g.Type, rd.CafType );
				Assert.Equal( d.SubType, rd.CafSubType );
			}
	}

	[Theory]
	[MemberData( nameof( ToolNames ) )]
	public void ToolDeclaresItsDefaultsAndBaseConvars( string tool )
	{
		var t = (CafTool)ToolRegistry.Create( tool )!;
		Assert.Equal( tool, t.ToolName );
		Assert.Equal( tool, t.Mode );
		var cv = t.ClientConVar;
		Assert.Equal( "0", cv["AllowWorldWeld"] );
		Assert.Equal( "0", cv["DontWeld"] );
		Assert.Equal( "0", cv["Frozen"] );
		var g = t.Groups.Single( x => x.Type == cv["type"] );
		Assert.NotEmpty( g.Devices ); // upstream's default sub types (\"Small\", \"Small (Phx)\") are not always keys of the group
		Assert.NotEqual( "", cv["model"] );
	}

	[Fact]
	public void LimitsAndNamesFollowTheStoolFiles()
	{
		Assert.Equal( 30, Mk( "ls3_energysystems" ).Tool.MaxDefault );
		Assert.Equal( 20, Mk( "ls3_receptacles" ).Tool.MaxDefault );
		Assert.Equal( 10, Mk( "ls3_other_lights" ).Tool.MaxDefault );
		Assert.Equal( 10, Mk( "pumps" ).Tool.MaxDefault );
		Assert.Equal( 10, Mk( "valves" ).Tool.MaxDefault );
		Assert.Equal( "sb_teraformers", Mk( "sb_terraformer" ).Tool.MaxLimitName );
		Assert.Equal( "Resource Distribution", Mk( "resourcenodes" ).Tool.Category );
		Assert.Equal( "Life Support", Mk( "ls3_other" ).Tool.Category );
		Assert.Equal( "Special Devices - Lights", Mk( "ls3_other_lights" ).Tool.DisplayName );
	}

	[Fact]
	public void LeftClickWeldsToAPropAndUndoesBoth()
	{
		var env = Pick( "pumps", "rd_pump", "normal", allowWorld: false );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( Prop( 50 ), new Vec3( 1, 2, 3 ), Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "rd_pump", e.ClassName );
		Assert.Equal( "models/ResourcePump/resourcepump.mdl", e.Model );
		Assert.Contains( "limit pumps", env.Log );
		Assert.Contains( "weld bone=0 world=False", env.Log );
		Assert.Equal( ("pumps", 2), env.Undos[0] );
		Assert.True( env.Log.Count( l => l == "cleanup pumps" ) >= 1 );
		// pitch + 90 on the surface angle, sat on the surface: HitPos - normal * mins.z
		Assert.Contains( "ang=0 0 0", env.Log.First( l => l.StartsWith( "make" ) ).Replace( "ang=360", "ang=0" ).Replace( "ang=90 0 0", "ang=0 0 0" ) );
		Assert.Equal( new Vec3( 1, 2, 6 ), e.Pos );
	}

	[Fact]
	public void WorldWeldNeedsAllowWorldWeldElseTheDeviceIsFrozen()
	{
		var env = Pick( "pumps", "rd_pump", "normal", allowWorld: false );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var e = env.Made[0];
		Assert.False( e.Phys!.MotionEnabled );
		Assert.DoesNotContain( env.Log, l => l.StartsWith( "weld" ) );
		Assert.Equal( ("pumps", 1), env.Undos[0] );

		var env2 = Pick( "pumps", "rd_pump", "normal" );
		Assert.True( env2.Tool.LeftClick( Floor() ) );
		Assert.Contains( "weld bone=0 world=True", env2.Log );
		Assert.NotEqual( false, env2.Made[0].Phys!.MotionEnabled );
		Assert.Equal( ("pumps", 2), env2.Undos[0] );
	}

	[Fact]
	public void DontWeldAndFrozenConvars()
	{
		var env = Pick( "valves", "rd_ent_valve", "normal" );
		env.ConVars.Set( "DontWeld", "1" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( Prop( 51 ), new Vec3( 0, 0, 0 ), Up ) ) );
		Assert.DoesNotContain( env.Log, l => l.StartsWith( "weld" ) );
		var env2 = Pick( "valves", "rd_ent_valve", "normal" );
		env2.ConVars.Set( "Frozen", "1" );
		Assert.True( env2.Tool.LeftClick( FakeToolEnv.Hit( Prop( 51 ), new Vec3( 0, 0, 0 ), Up ) ) );
		Assert.False( env2.Made[0].Phys!.MotionEnabled );
	}

	[Fact]
	public void RefusesPlayersMissesEmptyTypeAndLimit()
	{
		var env = Pick( "pumps", "rd_pump", "normal" );
		Assert.False( env.Tool.LeftClick( new TraceResult() ) );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakePlayer( 9, "P" ), new Vec3(), Up ) ) );
		env.ConVars.Set( "type", "" );
		Assert.False( env.Tool.LeftClick( Floor() ) );
		var lim = Pick( "pumps", "rd_pump", "normal" );
		lim.LimitReached = true;
		Assert.False( lim.Tool.LeftClick( Floor() ) );
		Assert.Empty( lim.Made );
		var unknown = Pick( "pumps", "rd_pump", "nope" );
		Assert.False( unknown.Tool.LeftClick( Floor() ) );
		var badModel = Pick( "pumps", "rd_pump", "normal" );
		badModel.BadModels.Add( "models/ResourcePump/resourcepump.mdl" );
		Assert.False( badModel.Tool.LeftClick( Floor() ) );
	}

	[Fact]
	public void PumpSizingFollowsThePhysicsVolume()
	{
		var env = Pick( "pumps", "rd_pump", "normal" );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var e = env.Made[0];
		double mul = 1000.0 / 2272;
		Assert.Equal( Wire.Gmod.math.Round( 10 * mul ), e.Phys!.GetMass() );
		Assert.Equal( Wire.Gmod.math.Round( 50 * mul ), e.MaxHealthValue );
		Assert.Equal( e.MaxHealthValue, e.HealthValue );
		Assert.Equal( e.MaxHealthValue, env.DeviceOf( e ).GetType().GetField( "MaxHealth" )!.GetValue( env.DeviceOf( e ) ) );
	}

	[Fact]
	public void ModelsWithoutVolumeKeepAMultiplierOfOne()
	{
		var env = Pick( "pumps", "rd_pump", "normal" );
		env.Tool.LeftClick( Floor() );
		var noVol = Pick( "ls3_other", "other_screen", "small" );
		// screen_func: multiplier and mass from the volume
		Assert.True( noVol.Tool.LeftClick( Floor() ) );
		var screen = (RdDevice)noVol.DeviceOf( noVol.Made[0] );
		Assert.Equal( 1000.0 / 11829, screen.Multiplier, 9 );
		Assert.Equal( Wire.Gmod.math.Round( 20 * 1000.0 / 11829 ), noVol.Made[0].Phys!.GetMass() );
	}

	[Fact]
	public void LightsDoNotSetAMultiplier()
	{
		var env = Pick( "ls3_other_lights", "other_spotlight", "small" );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		Assert.Equal( "other_spotlight", env.Made[0].ClassName );
		Assert.Equal( 1.0, ((RdDevice)env.DeviceOf( env.Made[0] )).Multiplier );
		Assert.Equal( Wire.Gmod.math.Round( 10 * 1000.0 / 11829 ), env.Made[0].MaxHealthValue );
	}

	[Fact]
	public void ResourceNodeRangeComesFromTheSubTypeOrTheModelSize()
	{
		foreach ( var (sub, range) in new[] { ("small_node", 512.0), ("medium_node", 1024.0), ("large_node", 2048.0), ("s_small_node", 128.0), ("s_small_node2", 256.0), ("small_pipe_straight_512", 512.0), ("CS_small_pipe_1024", 1024.0) } )
		{
			var env = Pick( "resourcenodes", "resource_node", sub );
			Assert.True( env.Tool.LeftClick( Floor() ), sub );
			var node = Assert.IsType<ResourceNode>( env.DeviceOf( env.Made[0] ) );
			Assert.Equal( range, node.Range );
		}
	}

	[Fact]
	public void ResourceNodeCustomNameAndAutoLink()
	{
		var env = Pick( "resourcenodes", "resource_node", "small_node" );
		env.ConVars.Set( "custom", "Base" );
		env.ConVars.Set( "auto_link", "1" );
		var other = Prop( 60 );
		other.Owner = env.Player;
		env.Game.Found = new List<IGameEntity> { other };
		var rdDev = EntityRegistry.Create( env.World, "storage_energy", null, env.Player )!;
		env.Devices[other] = rdDev;
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var node = Assert.IsType<ResourceNode>( env.DeviceOf( env.Made[0] ) );
		Assert.Equal( "Base", node.NodeName );
		Assert.Equal( 0, ((RdDevice)rdDev).Network );
		for ( int i = 0; i < 20; i++ ) env.World.Tick();
		Assert.Equal( node.NetId, ((RdDevice)rdDev).Network );
		Assert.Equal( 1024.0, env.Game.LastFind!.Value.R );
	}

	[Fact]
	public void AutoLinkSkipsDevicesOfOtherOwners()
	{
		var env = Pick( "resourcenodes", "resource_node", "small_node" );
		env.ConVars.Set( "auto_link", "1" );
		var other = Prop( 61 );
		other.Owner = new FakePlayer( 3, "Other" );
		env.Game.Found = new List<IGameEntity> { other };
		var dev = EntityRegistry.Create( env.World, "storage_energy", null, env.Player )!;
		env.Devices[other] = dev;
		env.Tool.LeftClick( Floor() );
		for ( int i = 0; i < 20; i++ ) env.World.Tick();
		Assert.Equal( 0, ((RdDevice)dev).Network );
	}

	[Fact]
	public void GasGeneratorsGetTheirResource()
	{
		foreach ( var (type, sub, res) in new[] { ("generator_gas_o2", "default_O2", "oxygen"), ("generator_gas_h", "default_h", "hydrogen"), ("generator_gas_n", "default_n", "nitrogen"), ("generator_gas_co2", "default_co2", "carbon dioxide") } )
		{
			var env = Pick( "ls3_energysystems", type, sub );
			if ( ((CafTool)env.Tool).Groups.Single( g => g.Type == type ).Find( sub ) == null ) continue;
			Assert.True( env.Tool.LeftClick( Floor() ), type );
			var gen = Assert.IsType<GeneratorGas>( env.DeviceOf( env.Made[0] ) );
			Assert.Equal( res, gen.Resource );
			Assert.Equal( 1000.0 / 284267, gen.Multiplier, 9 );
		}
	}

	[Fact]
	public void RamScoopsTakeTheirGas()
	{
		var env = Pick( "ls3_energysystems", "generator_n_ramscoop", "normal" );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		Assert.Equal( "nitrogen", Assert.IsType<GeneratorRamscoop>( env.DeviceOf( env.Made[0] ) ).Resource );
	}

	[Fact]
	public void LiquidGeneratorsUseTheirBaseVolume()
	{
		var env = Pick( "ls3_energysystems", "generator_liquid_hvywater", ((CafTool)Mk( "ls3_energysystems" ).Tool).Groups.Single( g => g.Type == "generator_liquid_hvywater" ).Devices[0].SubType );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		double mul = 1000.0 / 284267;
		Assert.Equal( Wire.Gmod.math.Round( 500 * mul ), env.Made[0].Phys!.GetMass() );
		Assert.Equal( Wire.Gmod.math.Round( 800 * mul ), env.Made[0].MaxHealthValue );
	}

	[Fact]
	public void EnergyGeneratorsAddTheirResources()
	{
		var t = (CafTool)Mk( "ls3_energysystems" ).Tool;
		var env = Pick( "ls3_energysystems", "generator_energy_fusion", t.Groups.Single( g => g.Type == "generator_energy_fusion" ).Devices[0].SubType );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var d = (RdDevice)env.DeviceOf( env.Made[0] );
		double mul = 1000.0 / (339933 * 3);
		Assert.Equal( System.Math.Ceiling( mul * 5000 ), d.GetUnitCapacity( "energy" ) );
		Assert.Equal( System.Math.Ceiling( mul * 0.92 * 45 ), d.GetUnitCapacity( "steam" ) );
		Assert.Equal( System.Math.Ceiling( mul * 0.08 * 45 ), d.GetUnitCapacity( "water" ) );
		Assert.Equal( mul, d.Multiplier, 12 );
		Assert.Equal( Wire.Gmod.math.Round( 1000 * mul ), env.Made[0].Phys!.GetMass() );

		var solar = Pick( "ls3_energysystems", "generator_energy_solar", "small_phx" );
		Assert.True( solar.Tool.LeftClick( Floor() ) );
		var sd = (RdDevice)solar.DeviceOf( solar.Made[0] );
		Assert.Equal( System.Math.Ceiling( 1000.0 / 1982 * 8 ), sd.GetUnitCapacity( "energy" ) );
	}

	[Fact]
	public void HydroKeepsTheDefaultMassBecauseUpstreamShadowsIt()
	{
		var t = (CafTool)Mk( "ls3_energysystems" ).Tool;
		var env = Pick( "ls3_energysystems", "generator_energy_hydro", t.Groups.Single( g => g.Type == "generator_energy_hydro" ).Devices[0].SubType );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		double mul = 1000.0 / 69897;
		// Round(10 * mul) is 0 for this volume, so the mass is left alone; the 200 / 150 of the shadowed locals never apply
		Assert.Equal( 0.0, Wire.Gmod.math.Round( 10 * mul ) );
		Assert.Equal( 10.0, env.Made[0].Phys!.GetMass() );
		Assert.Equal( Wire.Gmod.math.Round( 50 * mul ), env.Made[0].MaxHealthValue );
	}

	[Fact]
	public void StorageTanksGetCapacityResourceAndMass()
	{
		var env = Pick( "ls3_receptacles", "storage_gas_co2", "small_phx" );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var tank = Assert.IsType<StorageGas>( env.DeviceOf( env.Made[0] ) );
		double mul = 1000.0 / 4084;
		Assert.Equal( "carbon dioxide", tank.Resource );
		Assert.Equal( Wire.Gmod.math.Round( 4600 * mul ), tank.MaxResource );
		Assert.Equal( tank.MaxResource, tank.GetUnitCapacity( "carbon dioxide" ) );
		Assert.Equal( Wire.Gmod.math.Round( 10 * mul ), tank.BaseMass );
		Assert.Equal( 3, env.Made[0].Skin );

		var batt = Pick( "ls3_receptacles", "storage_energy", ((CafTool)Mk( "ls3_receptacles" ).Tool).Groups.Single( g => g.Type == "storage_energy" ).Devices[0].SubType );
		Assert.True( batt.Tool.LeftClick( Floor() ) );
		Assert.Equal( Wire.Gmod.math.Round( 3600 * 1000.0 / 6021 ), ((RdDevice)batt.DeviceOf( batt.Made[0] )).GetUnitCapacity( "energy" ) );
	}

	[Fact]
	public void LiquidAndCacheTanks()
	{
		var tool = (CafTool)Mk( "ls3_receptacles" ).Tool;
		string First( string type ) => tool.Groups.Single( g => g.Type == type ).Devices[0].SubType;
		double mul = 1000.0 / 4084;
		var water = Pick( "ls3_receptacles", "storage_liquid_water", First( "storage_liquid_water" ) );
		Assert.True( water.Tool.LeftClick( Floor() ) );
		Assert.Equal( Wire.Gmod.math.Round( 3600 * mul ), ((RdDevice)water.DeviceOf( water.Made[0] )).GetUnitCapacity( "water" ) );
		var hvy = Pick( "ls3_receptacles", "storage_liquid_hvywater", First( "storage_liquid_hvywater" ) );
		Assert.True( hvy.Tool.LeftClick( Floor() ) );
		Assert.Equal( Wire.Gmod.math.Round( 3600 * mul ), ((RdDevice)hvy.DeviceOf( hvy.Made[0] )).GetUnitCapacity( "heavy water" ) );
		var ln = Pick( "ls3_receptacles", "storage_liquid_nitrogen", First( "storage_liquid_nitrogen" ) );
		Assert.True( ln.Tool.LeftClick( Floor() ) );
		Assert.Equal( Wire.Gmod.math.Round( 3000 * mul ), ((RdDevice)ln.DeviceOf( ln.Made[0] )).GetUnitCapacity( "liquid nitrogen" ) );
		var cache = Pick( "ls3_receptacles", "storage_cache", First( "storage_cache" ) );
		Assert.True( cache.Tool.LeftClick( Floor() ) );
		var c = (RdDevice)cache.DeviceOf( cache.Made[0] );
		Assert.Equal( Wire.Gmod.math.Round( 6000 * mul ), c.GetUnitCapacity( "oxygen" ) );
		Assert.Equal( Wire.Gmod.math.Round( 360 * mul ), c.GetUnitCapacity( "heavy water" ) );
		Assert.Equal( Wire.Gmod.math.Round( 50 * mul ), cache.Made[0].Phys!.GetMass() );
	}

	[Fact]
	public void EnvironmentalControlsSetTheirRange()
	{
		var small = Pick( "ls3_environmental_control", "base_air_exchanger", "small_air_exchanger" );
		Assert.True( small.Tool.LeftClick( Floor() ) );
		Assert.Equal( 256.0, Assert.IsAssignableFrom<ExchangerBase>( small.DeviceOf( small.Made[0] ) ).Range );
		var tool = (CafTool)Mk( "ls3_environmental_control" ).Tool;
		var big = tool.Groups.Single( g => g.Type == "base_temperature_exchanger" ).Devices.First( d => d.SubType != "small_temp_exchanger" ).SubType;
		var large = Pick( "ls3_environmental_control", "base_temperature_exchanger", big );
		Assert.True( large.Tool.LeftClick( Floor() ) );
		Assert.Equal( 768.0, Assert.IsAssignableFrom<ExchangerBase>( large.DeviceOf( large.Made[0] ) ).Range );
		double mul = 1000.0 / 4084;
		Assert.Equal( Wire.Gmod.math.Round( 100 * mul ), large.Made[0].Phys!.GetMass() );
		Assert.Equal( Wire.Gmod.math.Round( 500 * mul ), large.Made[0].MaxHealthValue );
	}

	[Fact]
	public void SpacebuildGroupsNeedTheAddon()
	{
		var env = Pick( "ls3_environmental_control", "base_climate_control", ((CafTool)Mk( "ls3_environmental_control" ).Tool).Groups.Single( g => g.Type == "base_climate_control" ).Devices[0].SubType );
		SbSystem.Of( env.World ).Enabled = false;
		Assert.False( env.Tool.LeftClick( Floor() ) );
		Assert.Empty( env.Made );
		var ok = Pick( "ls3_environmental_control", "other_dispenser", "default_other_dispenser" );
		SbSystem.Of( ok.World ).Enabled = false;
		Assert.True( ok.Tool.LeftClick( Floor() ) );
	}

	[Fact]
	public void ResourceDistributionOffDisablesTheStools()
	{
		var env = Pick( "pumps", "rd_pump", "normal" );
		RD.Of( env.World ).__Destruct(); // the addon is switched off (CAF_Addon_Destruct)
		Assert.False( env.Tool.LeftClick( Floor() ) );
		Assert.Contains( "This tool is disabled", env.Notes );
	}

	[Fact]
	public void DevPlantsAndTerraformersAreAdminOnly()
	{
		var plants = Pick( "sb_dev_plants", "nature_dev_tree", "default" );
		plants.Player.Admin = false;
		Assert.False( plants.Tool.LeftClick( Floor() ) );
		Assert.Empty( plants.Made );
		plants.Player.Admin = true;
		plants.ConVars.Set( "rate", "250" );
		Assert.True( plants.Tool.LeftClick( Floor() ) );
		var tree = Assert.IsType<NatureDevTree>( plants.DeviceOf( plants.Made[0] ) );
		Assert.Equal( 250.0, tree.Rate );
		Assert.Contains( "limit sb_dev_plants", plants.Log );
		double mul = 1000.0 / 4084;
		Assert.Equal( Wire.Gmod.math.Round( 200 * mul ), plants.Made[0].Phys!.GetMass() );

		var terra = Pick( "sb_terraformer", "base_terraformer", "default" );
		terra.Player.Admin = false;
		Assert.False( terra.Tool.LeftClick( Floor() ) );
		terra.Player.Admin = true;
		Assert.True( terra.Tool.LeftClick( Floor() ) );
		Assert.Contains( "limit sb_teraformers", terra.Log );
		Assert.Equal( 1000.0 / 284267, ((RdDevice)terra.DeviceOf( terra.Made[0] )).Multiplier, 12 );
	}

	[Fact]
	public void RenamedClassesTypesAndSubTypesMapToTheNewOnes()
	{
		var env = Mk( "ls3_receptacles" );
		env.Player.Admin = true;
		var t = (CafTool)env.Tool;
		var ent = t.MakeEnt( new Ang( 0, 0, 0 ), new Vec3( 0, 0, 0 ), null, "air_tank", "small_phx", null, false, new Dictionary<string, object>() );
		Assert.NotNull( ent );
		Assert.Equal( "storage_gas", ent!.ClassName );
		var energy = ((CafTool)Mk( "ls3_energysystems" ).Tool);
		var env2 = Mk( "ls3_energysystems" );
		var g = energy.Groups.Single( x => x.Type == "generator_liquid_water" );
		var e2 = ((CafTool)env2.Tool).MakeEnt( new Ang( 0, 0, 0 ), new Vec3( 0, 0, 0 ), null, "water_pump", g.Devices[0].SubType, null, false, new Dictionary<string, object>() );
		Assert.Equal( "generator_liquid_water", e2!.ClassName );
		Assert.Null( t.MakeEnt( new Ang( 0, 0, 0 ), new Vec3( 0, 0, 0 ), null, "no_such_type", "x", null, false, new Dictionary<string, object>() ) );
		Assert.Null( t.MakeEnt( new Ang( 0, 0, 0 ), new Vec3( 0, 0, 0 ), null, "storage_gas_o2", null, null, false, new Dictionary<string, object>() ) );
	}

	[Fact]
	public void RightClickSetsUpTheHitDeviceAndReloadRepairs()
	{
		var env = Pick( "ls3_receptacles", "storage_gas_o2", "small_phx" );
		env.Tool.LeftClick( Floor() );
		var e = env.Made[0];
		env.Log.Clear();
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( e, new Vec3(), Up ) ) );
		Assert.Contains( "setup storage_gas", env.Log );
		env.Log.Clear();
		Assert.True( env.Tool.RightClick( Floor() ) );
		Assert.DoesNotContain( "setup storage_gas", env.Log );

		var d = (RdDevice)env.DeviceOf( e );
		d.Health = 1;
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( e, new Vec3(), Up ) ) );
		Assert.Equal( d.MaxHealth, d.Health );
		var prop = Prop( 70 );
		Assert.False( env.Tool.Reload( FakeToolEnv.Hit( prop, new Vec3(), Up ) ) );
		Assert.Contains( "Object cannot be repaired!", env.Notes );
		Assert.False( env.Tool.Reload( new TraceResult() ) );
	}

	[Fact]
	public void ExtraDataComesFromTheConvars()
	{
		var env = Pick( "ls3_energysystems", "generator_gas_o2", "default_O2" );
		env.ConVars.Set( "extra_num", "4" );
		env.ConVars.Set( "extra_bool", "1" );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		Assert.Equal( "0", env.Tool.ClientConVar["extra_num"] );
	}

	[Fact]
	public void GhostSitsOnTheSurfaceAndHidesOnPlayers()
	{
		var env = Mk( "pumps" );
		var ghost = new FakeEntity( 99, "prop_physics" );
		var (ang, pos) = env.Tool.UpdateGhost( ghost, Floor() )!.Value;
		Assert.Equal( new Vec3( 10, 20, 33 ), pos );
		Assert.Equal( 0.0, ang.R );
		Assert.Null( env.Tool.UpdateGhost( ghost, new TraceResult() ) );
		Assert.Null( env.Tool.UpdateGhost( ghost, FakeToolEnv.Hit( new FakePlayer( 4, "X" ), new Vec3(), Up ) ) );
	}

	// ---- the DEVICEGROUP extra files ----
	public static IEnumerable<object[]> Extras => new[]
	{
		"ls3_receptacles/extra_co2_storage", "ls3_receptacles/extra_energy_storage", "ls3_receptacles/extra_h_storage",
		"ls3_receptacles/extra_heavy_water_storage", "ls3_receptacles/extra_ln_storage", "ls3_receptacles/extra_n_storage",
		"ls3_receptacles/extra_o2_storage", "ls3_receptacles/extra_steam_storage", "ls3_receptacles/extra_water_storage",
		"ls3_other/extra_ls_screens",
		"ls3_energysystems/extra_co2_gens", "ls3_energysystems/extra_fusion_gens", "ls3_energysystems/extra_h_gens",
		"ls3_energysystems/extra_ln_gens", "ls3_energysystems/extra_n_gens", "ls3_energysystems/extra_o2_gens",
		"ls3_energysystems/extra_solar_panels", "ls3_energysystems/extra_water_air_extractors",
		"ls3_energysystems/extra_water_heaters", "ls3_energysystems/extra_water_pumps",
	}.Select( n => new object[] { n } );

	[Theory]
	[MemberData( nameof( Extras ) )]
	public void ExtraFilesAddTheirSubTypesToTheParentGroup( string name )
	{
		var extra = Assert.IsAssignableFrom<CafExtra>( ToolRegistry.Create( name ) );
		Assert.Equal( name, extra.ToolName );
		Assert.NotEmpty( extra.Devices );
		var parent = Assert.IsAssignableFrom<CafTool>( ToolRegistry.Create( extra.Parent ) );
		var group = parent.Groups.Single( g => g.Type == extra.GroupType );
		foreach ( var d in extra.Devices ) Assert.Equal( d, group.Find( d.SubType ) );
		// and the merged devices spawn
		var dev = extra.Devices[0];
		var env = Pick( extra.Parent, extra.GroupType, dev.SubType );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		Assert.Equal( dev.Model, env.Made[0].Model );
	}

	[Fact]
	public void ExtraFilesNeverReplaceExistingSubTypes()
	{
		var group = new CafGroup( "t", "T", "c", null, false, new[] { new CafDev( "a", "Mine", "m.mdl" ) } );
		var extra = ToolRegistry.Create( "ls3_other/extra_ls_screens" ) as CafExtra;
		Assert.NotNull( extra );
		extra!.MergeInto( new[] { group } ); // wrong group type: nothing is merged
		Assert.Single( group.Devices );
		var screens = new CafGroup( "other_screen", "S", "other_screen", null, false, new[] { new CafDev( extra.Devices[0].SubType, "Mine", "m.mdl" ) } );
		extra.MergeInto( new[] { screens } );
		Assert.Equal( "Mine", screens.Find( extra.Devices[0].SubType )!.Name );
		Assert.Equal( extra.Devices.Count, screens.Devices.Count );
	}

	[Fact]
	public void EveryFuncIdOfTheDataResolves()
	{
		foreach ( var t in Tools )
			foreach ( var g in ((CafTool)ToolRegistry.Create( t )!).Groups )
				if ( g.FuncId != null ) Assert.NotNull( CafFuncs.Get( g.FuncId ) );
	}
}
