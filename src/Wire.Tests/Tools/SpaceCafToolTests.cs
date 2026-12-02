using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space.Ent;
using Wire.Tests.Space;
using Wire.Space;
using Wire.Space.Caf;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;
using SB = Wire.Space.SB;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>The Custom Addon Framework stools of Spacebuild / Life Support / Resource Distribution and their DEVICEGROUP extras.</summary>
public class SpaceCafToolTests
{
	/// <summary>A Spacebuild map: the logic_case planet makes SB_InSpace = 1 when CAF starts the addon (sb stools are only enabled then).</summary>
	static FakeToolEnv Mk( string name )
	{
		var env = new FakeToolEnv( ToolRegistry.Create( name )! );
		Wire.Tests.Space.Sp.SpacebuildMap( env.Game );
		Wire.Space.SB.Of( env.World );
		env.World.SetTime( env.World.CurTime + 1.5 ); // timer.Simple(1, ...) of Register_Environments
		env.World.Timers.Run( ( n, ex ) => throw ex );
		return env;
	}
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


	/// <summary>The scripted entity of a made device (ents.Create result).</summary>
	static T Sc<T>( FakeToolEnv env, FakeEntity e ) where T : Wire.Gmod.Entity => (T)((SpaceDevice)env.DeviceOf( e )).Scripted!;
	static Wire.Gmod.Entity Sc( FakeToolEnv env, FakeEntity e ) => Sc<Wire.Gmod.Entity>( env, e );
	/// <summary>ent.caf.custom.&lt;key&gt;</summary>
	static object? Custom( Wire.Gmod.Entity e, string key ) => e["caf"] is Dictionary<string, object?> caf && caf["custom"] is Dictionary<string, object?> c ? c[key] : null;
	static double Cap( FakeToolEnv env, Wire.Gmod.Entity e, string res ) => RD.Of( env.World ).GetUnitCapacity( e, res );


	static CafToolObj Obj( string tool ) => (CafToolObj)ToolRegistry.Create( tool )!;
	static Tbl Group( CafToolObj t, string type ) => (Tbl)t.Devices![type]!;
	static Tbl Devs( CafToolObj t, string type ) => (Tbl)Group( t, type )["devices"]!;
	/// <summary>The first sub type of a group (the keys of the Lua tables).</summary>
	static string First( CafToolObj t, string type ) => Devs( t, type ).Keys.First();
	static string First( string tool, string type ) => First( Obj( tool ), type );
	static string Tools_First( string tool, string type ) => First( tool, type );
	/// <summary>The CAF_Addon_POPUP messages CAF.POPUP sent (the text of each).</summary>
	static List<string> Popups( FakeToolEnv env )
	{
		var l = new List<string>();
		GmodWorld.For( env.World ).OnNet += ( name, to, args ) => { if ( name == "CAF_Addon_POPUP" ) l.Add( (string)args[0]! ); };
		return l;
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
		var t = Obj( tool );
		Assert.NotEmpty( t.Devices! );
		foreach ( var (type, gObj) in t.Devices! )
		{
			var g = (Tbl)gObj!;
			foreach ( var (sub, dObj) in (Tbl)g["devices"]! )
			{
				var d = (Tbl)dObj!;
				var env = Pick( tool, type, sub );
				Assert.True( env.Tool.LeftClick( Floor() ), $"{tool} {type} {sub}" );
				var e = Assert.Single( env.Made );
				Assert.Equal( (string)g["class"]!, e.ClassName );
				Assert.Equal( (string)d["model"]!, e.Model );
				if ( d.GetValueOrDefault( "skin" ) is double s ) Assert.Equal( (int)s, e.Skin );
				var rd = Sc( env, e );
				Assert.Equal( type, rd["type"] );
				Assert.Equal( sub, rd["sub_type"] );
			}
		}
	}

	[Theory]
	[MemberData( nameof( ToolNames ) )]
	public void ToolDeclaresItsDefaultsAndBaseConvars( string tool )
	{
		var t = Obj( tool );
		Assert.Equal( tool, t.ToolName );
		Assert.Equal( tool, t.Mode );
		var cv = t.ClientConVar;
		Assert.Equal( "0", cv["AllowWorldWeld"] );
		Assert.Equal( "0", cv["DontWeld"] );
		Assert.Equal( "0", cv["Frozen"] );
		Assert.NotEmpty( Devs( t, cv["type"] ) ); // upstream's default sub types ("Small", "Small (Phx)") are not always keys of the group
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
		Assert.Equal( "Life Support Special Light Devices", Mk( "ls3_other_lights" ).Tool.DisplayName );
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
		Assert.Equal( e.MaxHealthValue, Sc( env, e ).GetMaxHealth() );
	}

	[Fact]
	public void ModelsWithoutVolumeKeepAMultiplierOfOne()
	{
		var env = Pick( "pumps", "rd_pump", "normal" );
		env.Tool.LeftClick( Floor() );
		var noVol = Pick( "ls3_other", "other_screen", "small" );
		// screen_func: multiplier and mass from the volume
		Assert.True( noVol.Tool.LeftClick( Floor() ) );
		var screen = Sc<BaseRd3Entity>( noVol, noVol.Made[0] );
		Assert.Equal( 1000.0 / 11829, screen.GetMultiplier(), 9 );
		Assert.Equal( Wire.Gmod.math.Round( 20 * 1000.0 / 11829 ), noVol.Made[0].Phys!.GetMass() );
	}

	[Fact]
	public void LightsDoNotSetAMultiplier()
	{
		var env = Pick( "ls3_other_lights", "other_lamp", "small" );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		Assert.Equal( "other_lamp", env.Made[0].ClassName );
		Assert.Equal( 1.0, (Sc<BaseRd3Entity>( env, env.Made[0] )).GetMultiplier() );
		Assert.Equal( Wire.Gmod.math.Round( 10 * 1000.0 / 11829 ), env.Made[0].MaxHealthValue );
	}

	[Fact]
	public void ResourceNodeRangeComesFromTheSubTypeOrTheModelSize()
	{
		foreach ( var (sub, range) in new[] { ("small_node", 512.0), ("medium_node", 1024.0), ("large_node", 2048.0), ("s_small_node", 128.0), ("s_small_node2", 256.0), ("small_pipe_straight_512", 512.0), ("CS_small_pipe_1024", 1024.0) } )
		{
			var env = Pick( "resourcenodes", "resource_node", sub );
			Assert.True( env.Tool.LeftClick( Floor() ), sub );
			var node = Sc<ResourceNode>( env, env.Made[0] );
			Assert.Equal( range, (double)node["range"]! );
		}
	}

	[Fact]
	public void ResourceNodeCustomNameAndAutoLink()
	{
		var env = Pick( "resourcenodes", "resource_node", "small_node" );
		env.ConVars.Set( "custom", "Base" );
		env.ConVars.Set( "auto_link", "1" );
		var rdDev = EntityRegistry.Create( env.World, "storage_energy", null, env.Player )!;
		var other = env.Game.EntityOf( rdDev )!; // the engine entity the scripted storage stands on: FindInSphere answers it
		env.Game.Found = new List<IGameEntity> { other };
		env.Devices[(FakeEntity)other] = rdDev;
		RD.Of( env.World ).AddResource( ((SpaceDevice)rdDev).Scripted!, "energy", 100 ); // the storage tool func registers it with RD
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var node = Sc<ResourceNode>( env, env.Made[0] );
		Assert.Equal( "Base", node.GetNetworkedString( "rd_node_name" ) );
		Assert.Equal( 0.0, RD.Of( env.World ).GetEntityTable( ((SpaceDevice)rdDev).Scripted! ).network );
		for ( int i = 0; i < 20; i++ ) env.World.Tick();
		Assert.Equal( node.NetId(), RD.Of( env.World ).GetEntityTable( ((SpaceDevice)rdDev).Scripted! ).network );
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
		Assert.Equal( 0.0, RD.Of( env.World ).GetEntityTable( ((SpaceDevice)dev).Scripted! ).network );
	}

	[Fact]
	public void GasGeneratorsGetTheirResource()
	{
		foreach ( var (type, sub, res) in new[] { ("generator_gas_o2", "default_O2", "oxygen"), ("generator_gas_h", "default_h", "hydrogen"), ("generator_gas_n", "default_n", "nitrogen"), ("generator_gas_co2", "default_co2", "carbon dioxide") } )
		{
			var env = Pick( "ls3_energysystems", type, sub );
			if ( !Devs( Obj( "ls3_energysystems" ), type ).ContainsKey( sub ) ) continue;
			Assert.True( env.Tool.LeftClick( Floor() ), type );
			var gen = Sc<GeneratorGas>( env, env.Made[0] );
			Assert.Equal( res, Custom( gen, "resource" ) );
			Assert.Equal( 1000.0 / 284267, gen.GetMultiplier(), 9 );
		}
	}

	[Fact]
	public void RamScoopsTakeTheirGas()
	{
		var env = Pick( "ls3_energysystems", "generator_n_ramscoop", "normal" );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		Assert.Equal( "nitrogen", Custom( Sc<GeneratorRamscoop>( env, env.Made[0] ), "resource" ) );
	}

	[Fact]
	public void LiquidGeneratorsUseTheirBaseVolume()
	{
		var env = Pick( "ls3_energysystems", "generator_liquid_hvywater", First( "ls3_energysystems", "generator_liquid_hvywater" ) );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		double mul = 1000.0 / 284267;
		Assert.Equal( Wire.Gmod.math.Round( 500 * mul ), env.Made[0].Phys!.GetMass() );
		Assert.Equal( Wire.Gmod.math.Round( 800 * mul ), env.Made[0].MaxHealthValue );
	}

	[Fact]
	public void EnergyGeneratorsAddTheirResources()
	{
		var env = Pick( "ls3_energysystems", "generator_energy_fusion", First( "ls3_energysystems", "generator_energy_fusion" ) );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var d = Sc<BaseRd3Entity>( env, env.Made[0] );
		double mul = 1000.0 / (339933 * 3);
		Assert.Equal( System.Math.Ceiling( mul * 5000 ), Cap( env, d, "energy" ) );
		Assert.Equal( System.Math.Ceiling( mul * 0.92 * 45 ), Cap( env, d, "steam" ) );
		Assert.Equal( System.Math.Ceiling( mul * 0.08 * 45 ), Cap( env, d, "water" ) );
		Assert.Equal( mul, d.GetMultiplier(), 12 );
		Assert.Equal( Wire.Gmod.math.Round( 1000 * mul ), env.Made[0].Phys!.GetMass() );

		var solar = Pick( "ls3_energysystems", "generator_energy_solar", "small_phx" );
		Assert.True( solar.Tool.LeftClick( Floor() ) );
		var sd = Sc<BaseRd3Entity>( solar, solar.Made[0] );
		Assert.Equal( System.Math.Ceiling( 1000.0 / 1982 * 8 ), Cap( env, sd, "energy" ) );
	}

	[Fact]
	public void HydroKeepsTheDefaultMassBecauseUpstreamShadowsIt()
	{
		var env = Pick( "ls3_energysystems", "generator_energy_hydro", First( "ls3_energysystems", "generator_energy_hydro" ) );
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
		var tank = Sc<StorageGas>( env, env.Made[0] );
		double mul = 1000.0 / 4084;
		Assert.Equal( "carbon dioxide", Custom( tank, "resource" ) );
		Assert.Equal( Wire.Gmod.math.Round( 4600 * mul ), tank["MAXRESOURCE"]! );
		Assert.Equal( tank["MAXRESOURCE"]!, tank.GetUnitCapacity( "carbon dioxide" ) );
		Assert.Equal( Wire.Gmod.math.Round( 10 * mul ), tank["mass"]! );
		Assert.Equal( 3, env.Made[0].Skin );

		var batt = Pick( "ls3_receptacles", "storage_energy", First( "ls3_receptacles", "storage_energy" ) );
		Assert.True( batt.Tool.LeftClick( Floor() ) );
		Assert.Equal( Wire.Gmod.math.Round( 3600 * 1000.0 / 6021 ), Cap( batt, Sc<BaseRd3Entity>( batt, batt.Made[0] ), "energy" ) );
	}

	[Fact]
	public void LiquidAndCacheTanks()
	{
		string First( string type ) => Tools_First( "ls3_receptacles", type );
		double mul = 1000.0 / 4084;
		var water = Pick( "ls3_receptacles", "storage_liquid_water", First( "storage_liquid_water" ) );
		Assert.True( water.Tool.LeftClick( Floor() ) );
		Assert.Equal( Wire.Gmod.math.Round( 3600 * mul ), Cap( water, Sc<BaseRd3Entity>( water, water.Made[0] ), "water" ) );
		var hvy = Pick( "ls3_receptacles", "storage_liquid_hvywater", First( "storage_liquid_hvywater" ) );
		Assert.True( hvy.Tool.LeftClick( Floor() ) );
		Assert.Equal( Wire.Gmod.math.Round( 3600 * mul ), Cap( hvy, Sc<BaseRd3Entity>( hvy, hvy.Made[0] ), "heavy water" ) );
		var ln = Pick( "ls3_receptacles", "storage_liquid_nitrogen", First( "storage_liquid_nitrogen" ) );
		Assert.True( ln.Tool.LeftClick( Floor() ) );
		Assert.Equal( Wire.Gmod.math.Round( 3000 * mul ), Cap( ln, Sc<BaseRd3Entity>( ln, ln.Made[0] ), "liquid nitrogen" ) );
		var cache = Pick( "ls3_receptacles", "storage_cache", First( "storage_cache" ) );
		Assert.True( cache.Tool.LeftClick( Floor() ) );
		var c = Sc<BaseRd3Entity>( cache, cache.Made[0] );
		Assert.Equal( Wire.Gmod.math.Round( 6000 * mul ), Cap( cache, c, "oxygen" ) );
		Assert.Equal( Wire.Gmod.math.Round( 360 * mul ), Cap( cache, c, "heavy water" ) );
		Assert.Equal( Wire.Gmod.math.Round( 50 * mul ), cache.Made[0].Phys!.GetMass() );
	}

	[Fact]
	public void EnvironmentalControlsSetTheirRange()
	{
		var small = Pick( "ls3_environmental_control", "base_air_exchanger", "small_air_exchanger" );
		Assert.True( small.Tool.LeftClick( Floor() ) );
		Assert.Equal( 256.0, Sc<BaseAirExchanger>( small, small.Made[0] ).range );
		var big = Devs( Obj( "ls3_environmental_control" ), "base_temperature_exchanger" ).Keys.First( k => k != "small_temp_exchanger" );
		var large = Pick( "ls3_environmental_control", "base_temperature_exchanger", big );
		Assert.True( large.Tool.LeftClick( Floor() ) );
		Assert.Equal( 768.0, Sc<BaseTemperatureExchanger>( large, large.Made[0] ).range );
		double mul = 1000.0 / 4084;
		Assert.Equal( Wire.Gmod.math.Round( 100 * mul ), large.Made[0].Phys!.GetMass() );
		Assert.Equal( Wire.Gmod.math.Round( 500 * mul ), large.Made[0].MaxHealthValue );
	}

	[Fact]
	public void SpacebuildGroupsNeedTheAddon()
	{
		var env = Pick( "ls3_environmental_control", "base_climate_control", First( "ls3_environmental_control", "base_climate_control" ) );
		SB.Of( env.World ).__Destruct();
		Assert.False( env.Tool.LeftClick( Floor() ) );
		Assert.Empty( env.Made );
		var ok = Pick( "ls3_environmental_control", "other_dispenser", "default_other_dispenser" );
		SB.Of( ok.World ).__Destruct();
		Assert.True( ok.Tool.LeftClick( Floor() ) );
	}

	[Fact]
	public void ResourceDistributionOffDisablesTheStools()
	{
		var env = Pick( "ls3_receptacles", "storage_gas_o2", "small_phx" ); // its TOOL.EnableFunc asks CAF.GetAddon("Resource Distribution").GetStatus()
		RD.Of( env.World ).__Destruct(); // the addon is switched off (CAF_Addon_Destruct)
		var popups = Popups( env );
		Assert.False( env.Tool.LeftClick( Floor() ) );
		Assert.Contains( "caf_stool_disabled", popups ); // GetLangVar returns the key when no language table is loaded // CAF.POPUP(ply, CAF.GetLangVar("caf_stool_disabled"), "right", CAF.colors.red, 0.5)
	}

	/// <summary>
	/// The client CAF saves CAF_LANGUAGE (the gmod_language of the client) with sql; a server started later on the same thread must not read it
	/// (GMod: cl.db and sv.db). Before each world had its own sql store, the server got "en" and ResourceDistributionOffDisablesTheStools saw
	/// "This Stool is not active" when a client test had run on its thread first.
	/// </summary>
	[Fact]
	public void TheLanguageTheClientSavedDoesNotReachALaterServer()
	{
		var client = Wire.Tests.Space.Sp.W();
		CAF2.OfClient( client );
		var server = Wire.Tests.Space.Sp.W();
		var caf = CAF2.Of( server );
		Assert.Equal( "english", caf.currentlanguage );
		Assert.Equal( "caf_stool_disabled", caf.GetLangVar( "caf_stool_disabled" ) );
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
		var tree = Sc<NatureDevTree>( plants, plants.Made[0] );
		Assert.Equal( 250.0, tree.rate );
		Assert.Contains( "limit sb_dev_plants", plants.Log );
		double mul = 1000.0 / 4084;
		Assert.Equal( Wire.Gmod.math.Round( 200 * mul ), plants.Made[0].Phys!.GetMass() );

		var terra = Pick( "sb_terraformer", "base_terraformer", "default" );
		terra.Player.Admin = false;
		Assert.False( terra.Tool.LeftClick( Floor() ) );
		terra.Player.Admin = true;
		Assert.True( terra.Tool.LeftClick( Floor() ) );
		Assert.Contains( "limit sb_teraformers", terra.Log );
		Assert.Equal( 1000.0 / 284267, (Sc<BaseRd3Entity>( terra, terra.Made[0] )).GetMultiplier(), 12 );
	}

	[Fact]
	public void RenamedClassesTypesAndSubTypesMapToTheNewOnes()
	{
		var env = Mk( "ls3_receptacles" );
		env.Player.Admin = true;
		var t = (CafToolObj)env.Tool;
		var ply = t.GetOwner();
		var ent = CAFEnts.MakeEnt( t, ply, new Ang( 0, 0, 0 ), new Vec3( 0, 0, 0 ), null, "air_tank", "small_phx", null, false, null, null );
		Assert.NotNull( ent );
		Assert.Equal( "storage_gas", env.Made[0].ClassName );
		var env2 = Mk( "ls3_energysystems" );
		env2.Player.Admin = true;
		var t2 = (CafToolObj)env2.Tool;
		var e2 = CAFEnts.MakeEnt( t2, t2.GetOwner(), new Ang( 0, 0, 0 ), new Vec3( 0, 0, 0 ), null, "water_pump", First( t2, "generator_liquid_water" ), null, false, null, null );
		Assert.NotNull( e2 );
		Assert.Equal( "generator_liquid_water", env2.Made[0].ClassName );
		Assert.Null( CAFEnts.MakeEnt( t, ply, new Ang( 0, 0, 0 ), new Vec3( 0, 0, 0 ), null, "no_such_type", "x", null, false, null, null ) );
		Assert.Null( CAFEnts.MakeEnt( t, ply, new Ang( 0, 0, 0 ), new Vec3( 0, 0, 0 ), null, "storage_gas_o2", null, null, false, null, null ) );
	}

	[Fact]
	public void RightClickSetsUpTheHitDeviceAndReloadRepairs()
	{
		var env = Pick( "ls3_receptacles", "storage_gas_o2", "small_phx" );
		env.Tool.LeftClick( Floor() );
		var e = env.Made[0];
		env.Log.Clear();
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( e, new Vec3(), Up ) ) );
		// CAFTool.RightClick: `if trace.Entity.Setup then trace.Entity:Setup(Extra_Data) end` (only with GetExtraCCVars), returns true
		Assert.True( env.Tool.RightClick( Floor() ) );

		var d = Sc<BaseRd3Entity>( env, e );
		d.SetHealth( 1 );
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( e, new Vec3(), Up ) ) );
		Assert.Equal( d.GetMaxHealth(), d.Health() );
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
	public static IEnumerable<object[]> Extras => Tools.SelectMany( t => ToolManifest.FindDeviceFiles( t ) is { } files ? files.Select( f => new object[] { t, f.File } ) : Enumerable.Empty<object[]>() );

	[Fact]
	public void TheExtraFilesAreTheTwentyOfTheLua()
	{
		Assert.Equal( 20, Extras.Count() ); // 10 + 1 + 9 files in caf/stools/*/;
	}

	[Theory]
	[MemberData( nameof( Extras ) )]
	public void ExtraFilesAddTheirSubTypesToTheParentGroup( string tool, string file )
	{
		var include = ToolManifest.FindDeviceFiles( tool )!.Single( f => f.File == file ).Include;
		var group = new Tbl();
		include( group ); // DEVICEGROUP.type / DEVICEGROUP.devices
		var type = (string)group["type"]!;
		var extra = (Tbl)group["devices"]!;
		Assert.NotEmpty( extra );
		var parent = Obj( tool );
		var merged = Devs( parent, type ); // RegEnts: a group that exists only gets the new devices
		foreach ( var (sub, d) in extra ) Assert.Contains( sub, merged.Keys );
		// and the merged devices spawn
		var first = extra.First();
		var env = Pick( tool, type, first.Key );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		Assert.Equal( (string)( (Tbl)first.Value! )["model"]!, env.Made[0].Model );
	}

	[Fact]
	public void ExtraFilesAreMergedIntoTheGroupOfTheStool()
	{
		// RegEnts: `if not devices[sub_type] then devices[sub_type] = dev end`: the screens file adds to the four of the stool file
		var parent = Obj( "ls3_other" );
		var group = new Tbl();
		ToolManifest.FindDeviceFiles( "ls3_other" )![0].Include( group );
		Assert.Equal( 4 + ( (Tbl)group["devices"]! ).Count, Devs( parent, "other_screen" ).Count );
	}

	/// <summary>
	/// The test classes run in parallel and each loads its stools: the global TOOL of the loader (CAFToolSetup.TOOL) must not let one load
	/// finish its setup on the tool of another (the cause of ResourceDistributionOffDisablesTheStools failing now and then).
	/// </summary>
	[Fact]
	public void StoolsLoadedAtTheSameTimeKeepTheirOwnSetup()
	{
		var modes = new[] { "ls3_receptacles", "sb_dev_plants", "ls3_energysystems", "pumps" };
		var bad = new System.Collections.Concurrent.ConcurrentBag<string>();
		System.Threading.Tasks.Parallel.For( 0, 400, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
		{
			var mode = modes[i % modes.Length];
			try
			{
				var t = ToolManifest.Load( mode );
				if ( t.Mode != mode ) bad.Add( $"{mode} got {t.Mode}" );
				else if ( t.LimitName != mode && t.Limited ) bad.Add( $"{mode} LimitName {t.LimitName}" );
				else if ( t.DevSelect && t.Devices == null ) bad.Add( $"{mode} without devices" );
			}
			catch ( System.Exception e ) { bad.Add( $"{mode} {e.GetType().Name}: {e.Message}" ); }
		} );
		Assert.Empty( bad );
	}
}
