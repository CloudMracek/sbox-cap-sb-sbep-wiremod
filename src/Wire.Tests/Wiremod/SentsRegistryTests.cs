using System.Collections.Generic;
using Wire.Gmod;
using Wire.Tests.Space;
using Xunit;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Tests.Wiremod;

/// <summary>wire/server/sents_registry.lua: the registered sent classes and their _preFactory / _postFactory.</summary>
[Collection( "WireGlobals" )]
public class SentsRegistryTests
{
	static Tbl Entry( string cls )
	{
		GmodWorld.For( Sp.W() ).Enter();
		return (Tbl)list.Get( "wire_spawnable_ents_registry" )[cls]!;
	}

	[Fact]
	public void RegistersEveryClassOfTheLuaFile()
	{
		GmodWorld.For( Sp.W() ).Enter();
		// 108 register calls, gmod_wire_socket twice (the second replaces the first, as in the Lua)
		Assert.Equal( 107, list.Get( "wire_spawnable_ents_registry" ).Count );
		var button = Entry( "gmod_button" );
		var model = (List<object?>)button["Model"]!;
		Assert.Equal( (double)Wire.Gmod.Gmod.TYPE_STRING, model[0] );
		Assert.Equal( "models/maxofs2d/button_05.mdl", model[1] );
		Assert.Equal( "Path to model", model[2] );
		Assert.Equal( 0.0, ((List<object?>)button["key"]!)[1] ); // KEY_NONE
	}

	[Fact]
	public void PlugPreFactoryOnlyTakesPlugModels()
	{
		var pre = (SentPreFactory)Entry( "gmod_wire_plug" )["_preFactory"]!;
		Assert.Contains( "Invalid plug model", (string)pre( null!, new Tbl { ["Model"] = "models/props_c17/oildrum001.mdl" } )! );
		Assert.Null( pre( null!, new Tbl { ["Model"] = "models/props_lab/tpplug.mdl" } ) );
	}

	[Fact]
	public void LeverAndRtCameraRewriteTheirData()
	{
		var t = new Tbl { ["Model"] = "x" };
		Assert.Null( ((SentPreFactory)Entry( "gmod_wire_lever" )["_preFactory"]!)( null!, t ) );
		Assert.Equal( "models/props_wasteland/tram_leverbase01.mdl", t["Model"] );
		var c = new Tbl { ["CamFOV"] = 500.0 };
		((SentPreFactory)Entry( "gmod_wire_rt_camera" )["_preFactory"]!)( null!, c );
		Assert.Equal( 120.0, c["CamFOV"] );
	}

	[Fact]
	public void ValuePreFactoryCastsDirectValuesAndRejectsBadOnes()
	{
		var pre = (SentPreFactory)Entry( "gmod_wire_value" )["_preFactory"]!;
		var t = new Tbl { ["value"] = new List<object?> { 5.0, "hi", new List<object?> { "v", "1, 2 ,3" } } };
		Assert.Null( pre( null!, t ) );
		var v = (List<object?>)t["value"]!;
		Assert.Equal( 3, v.Count );
		Assert.Equal( "NORMAL", ((Tbl)v[0]!)["DataType"] );
		Assert.Equal( "5", ((Tbl)v[0]!)["Value"] );
		Assert.Equal( "STRING", ((Tbl)v[1]!)["DataType"] );
		Assert.Equal( "VECTOR", ((Tbl)v[2]!)["DataType"] );
		Assert.Equal( "1, 2, 3", ((Tbl)v[2]!)["Value"] );
		Assert.Equal( "Incorrect value[1] value! Expected 'NORMAL/VECTOR/VECTOR2/VECTOR4/ANGLE/STRING'. Got 'Q'",
			pre( null!, new Tbl { ["value"] = new List<object?> { new List<object?> { "q", 1.0 } } } ) );
		var empty = new Tbl { ["value"] = new List<object?>() };
		Assert.Null( pre( null!, empty ) );
		Assert.Equal( "0", ((Tbl)((List<object?>)empty["value"]!)[0]!)["Value"] );
	}

	[Fact]
	public void UnregisterRemovesTheClass()
	{
		GmodWorld.For( Sp.W() ).Enter();
		WireLib.SentSpawn.Register( "kq_test_sent", new Tbl() );
		Assert.True( list.HasEntry( "wire_spawnable_ents_registry", "kq_test_sent" ) );
		WireLib.SentSpawn.Unregister( "kq_test_sent" );
		Assert.False( list.HasEntry( "wire_spawnable_ents_registry", "kq_test_sent" ) );
	}
}
