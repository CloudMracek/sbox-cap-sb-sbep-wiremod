using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Xunit;
using SB = Wire.Space.SB;

namespace Wire.Tests.Space;

/// <summary>The map's entity lump (sbox/Assets/maps/sb_caexian.ents, written by tools/maps/ents.py) read the way the engine reads it.</summary>
public class MapEntitiesTests
{
	static string Asset( string name )
	{
		var dir = new System.IO.DirectoryInfo( System.AppContext.BaseDirectory );
		while ( dir != null && !System.IO.Directory.Exists( System.IO.Path.Combine( dir.FullName, "sources" ) ) ) dir = dir.Parent;
		return System.IO.File.ReadAllText( System.IO.Path.Combine( dir!.FullName, "sbox", "Assets", "maps", name ), System.Text.Encoding.Latin1 );
	}

	static List<MapEntityData> Caexian() => MapEntities.Parse( Asset( "sb_caexian.ents" ) );

	[Fact]
	public void TokenizerTakesQuotesBracesCommentsAndWords()
	{
		var e = MapEntities.Parse( "// c\n{ \"classname\" \"logic_case\" key word\n\"Case01\" \"a b\" \"Case01\" \"planet2\" }{\"x\" \"\"}" );
		Assert.Equal( 2, e.Count );
		Assert.Equal( new[] { "classname", "key", "Case01", "Case01" }, e[0].Pairs.Select( p => p.Key ) );
		Assert.Equal( "word", e[0].Pairs[1].Value );
		Assert.Equal( "planet2", e[0].Get( "Case01" ) ); // the later pair wins, as KeyValue runs per pair
		Assert.Equal( "", e[1].Get( "x" ) );
	}

	[Fact]
	public void CaexianLumpHasThe655EntitiesOfThePlan()
	{
		var all = Caexian();
		Assert.Equal( 655, all.Count );
		Assert.Equal( 4, all.Count( e => e.ClassName == "logic_case" ) );
		Assert.Equal( 290, all.Count( e => e.ClassName == "light" ) );
		Assert.Equal( "worldspawn", all[0].ClassName );
		Assert.True( MapEntities.RemovedOnSpawn( all[0] ) );
		// CLight::Spawn removes the lights without a targetname
		Assert.All( all.Where( e => e.ClassName == "light" && !MapEntities.RemovedOnSpawn( e ) ), e => Assert.NotEqual( "", e.TargetName ) );
	}

	[Fact]
	public void LogicCaseKeyValuesAreTheSixteenCaseStringsUnsetOnesEmpty()
	{
		var amoria = Caexian().Single( e => e.TargetName == "amoria_env" );
		var kv = MapEntities.GetKeyValues( amoria );
		Assert.Equal( "planet2", kv.Single( p => p.Key == "Case01" ).Value );
		Assert.Equal( "4096", kv.Single( p => p.Key == "Case02" ).Value );
		Assert.Equal( "Amoria", kv.Single( p => p.Key == "Case13" ).Value );
		Assert.Equal( "", kv.Single( p => p.Key == "Case14" ).Value ); // FIELD_STRING NULL_STRING, never nil: len(case15) needs a string
		Assert.Equal( "", kv.Single( p => p.Key == "Case15" ).Value );
		Assert.Equal( "logic_case", kv.Single( p => p.Key == "classname" ).Value );
		Assert.DoesNotContain( kv, p => p.Key == "targetname" || p.Key == "origin" ); // CBaseEntity::KeyValue takes them before the datadesc
		Assert.Equal( new Vec3( -9785, -10816, -11266.2 ), amoria.Origin );
	}

	[Fact]
	public void EnvSunAngleIsTheEntitysAnglesAndRendercolorKeepsRenderamt()
	{
		var sun = Caexian().Single( e => e.ClassName == "env_sun" );
		Assert.Equal( "caexian_sun", sun.TargetName );
		Assert.Equal( new Ang( 0, 315, 0 ), sun.Angles );
		var kv = MapEntities.GetKeyValues( sun );
		Assert.Equal( -35.0, kv.Single( p => p.Key == "pitch" ).Value );
		Assert.Equal( "sprites/light_glow02_add_noz", kv.Single( p => p.Key == "material" ).Value );
		Assert.Equal( new WireColor( 100, 80, 80, 255 ), kv.Single( p => p.Key == "rendercolor" ).Value );
		Assert.Equal( "", kv.Single( p => p.Key == "target" ).Value );
		Assert.Equal( 1.0, kv.Single( p => p.Key == "friction" ).Value );
		var prop = Caexian().First( e => e.ClassName == "prop_dynamic_override" );
		Assert.Equal( "prop_dynamic", MapEntities.GetKeyValues( prop ).Single( p => p.Key == "classname" ).Value ); // CDynamicProp::Spawn
		var single = MapEntities.Parse( "{ \"classname\" \"info_target\" \"angle\" \"-1\" }" )[0];
		Assert.Equal( new Ang( -90, 0, 0 ), single.Angles );
	}

	[Fact]
	public void StaticPropsAreThe576OfTheSprpLump()
	{
		var props = MapEntities.ParseStaticProps( Asset( "sb_caexian.props" ) );
		Assert.Equal( 576, props.Count );
		Assert.Equal( "models/props_c17/handrail04_corner.mdl", props[0].Model );
		Assert.Equal( new Vec3( 11291, 2791.09, -12165.9 ), props[0].Origin );
		Assert.Equal( 6, props[0].Solid );
	}

	/// <summary>The engine entities the loader stands, as the fake world's entities (sbox: MapEntity on a GameObject); the fake has a yaw only.</summary>
	static WireWorld Loaded()
	{
		var w = new WireWorld();
		var game = new FakeWorld();
		w.Game = game;
		var index = 1;
		foreach ( var e in Caexian().Where( e => !MapEntities.RemovedOnSpawn( e ) ) )
		{
			var f = new FakeEntity( index++, e.ClassName ) { Pos = e.Origin, Yaw = e.Angles.Y, Name = e.TargetName };
			f.KeyValues.AddRange( MapEntities.GetKeyValues( e ) );
			game.All.Add( f );
		}
		return w;
	}

	[Fact]
	public void SpacebuildRegistersTheFourCaexianPlanetsAndTheSun()
	{
		var w = Loaded();
		var sb = SB.Of( w );
		w.SetTime( w.CurTime + 1.5 ); w.Timers.Run( ( name, ex ) => throw ex ); // timer.Simple(1, ...) of Register_Environments
		var names = sb.GetEnvironments().Select( e => SB.Call( e, "GetEnvironmentName" ) as string ).OrderBy( n => n ).ToArray();
		// each planet is in Planets twice, as in GMod: base_sb_environment ENT:Initialize runs SB.AddEnvironment(self) (IsPlanet is true),
		// then Register_Environments does table.insert(Planets, planet) again
		Assert.Equal( new[] { "Amoria", "Amoria", "Domito", "Domito", "Gion 6", "Gion 6", "Izone", "Izone" }, names );
		// Register_Sun: no "target" value, so ang = angles - (180, 180, 0) normalized, SunAngle = ang:Forward()
		var f = SourceMath.AngleVectors( new Ang( -180, 135, 0 ) ).Forward;
		Assert.NotNull( sb.SunAngle );
		Assert.Equal( f.X, sb.SunAngle!.Value.X, 6 );
		Assert.Equal( f.Y, sb.SunAngle!.Value.Y, 6 );
		Assert.Equal( f.Z, sb.SunAngle!.Value.Z, 6 );
	}
}
