using System.Collections.Generic;
using Wire.Space.Caf;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>includes/modules ArrayList, HashMap, Json, CustomArmor, CustomAttack and caf/core/server/module_loader.lua.</summary>
public class CafModulesTests
{
	[Fact]
	public void ArrayListChecksTypesAndInserts()
	{
		var a = ArrayList.Create( "number" );
		Assert.True( (bool)a.Add( 1.0 )! );
		Assert.False( (bool)a.Add( "x" )! );
		a.Add( 2.0, 1 );
		Assert.Equal( new object?[] { 2.0, 1.0 }, a.ToTable() );
		Assert.Equal( 2, a.IndexOf( 1.0 ) );
		Assert.Equal( -1, a.IndexOf( 9.0 ) );
	}

	[Fact]
	public void ArrayListRemoveSkipsTheShiftedEntryLikePairs()
	{
		var a = ArrayList.Create();
		a.Add( 5.0 ); a.Add( 5.0 ); a.Add( 6.0 );
		a.Remove( 5.0 );
		Assert.Equal( new object?[] { 5.0, 6.0 }, a.ToTable() );
	}

	[Fact]
	public void HashMapPutAndCustomKeyCheckAlwaysFails()
	{
		var h = HashMap.Create( "string", false, "number", false );
		Assert.True( h.Put( "a", 1.0 ) );
		Assert.False( h.Put( "b", "x" ) );
		Assert.Equal( 1.0, h.Get( "a" ) );
		// SetCheckType stores a custom key check in self.func but CheckKeyType calls self.keyfunc (nil): every Put fails
		var c = HashMap.Create( (System.Func<object?, object?>)( k => true ), true );
		Assert.False( c.Put( "a", 1.0 ) );
	}

	[Fact]
	public void JsonRoundTrips()
	{
		var t = new Dictionary<string, object?> { ["name1"] = "value1", ["name2"] = new List<object?> { 1.0, false, true, 23.54, "a \u0015 string" }, ["name3"] = Json.Null() };
		Assert.Equal( "{\"name1\":\"value1\",\"name2\":[1,false,true,23.54,\"a \\u0015 string\"],\"name3\":null}", Json.Encode( t ) );
		var d = (Dictionary<string, object?>)Json.Decode( Json.Encode( t ) )!;
		Assert.Equal( 23.54, ((List<object?>)d["name2"]!)[3] );
		Assert.False( d.ContainsKey( "name3" ) );
	}

	[Fact]
	public void CustomArmorAndAttack()
	{
		var ar = CustomArmor.Create();
		ar.setArmorMultiplier( "kinetic", 0.5 );
		Assert.Equal( 0.5, ar.GetArmormultiplier( "kinetic" ) );
		Assert.Equal( 0, ar.GetArmormultiplier( "heat" ) );
		var at = CustomAttack.Create( null, null, null );
		at.SetAttack( "heat", 3 );
		Assert.Equal( 3, at.GetAttack( "heat" ) );
	}

	[Fact]
	public void ModuleLoaderIsIncludedBeforeTheAddons()
	{
		var keys = new List<string>( CAF2.Includes.Keys );
		Assert.True( keys.IndexOf( "caf/core/server/module_loader.lua" ) < keys.IndexOf( "caf/addons/server/resourcedistribution.lua" ) );
	}
}

public class LanguageVarsTests
{
	[Fact]
	public void DefaultsFillCafLanguage()
	{
		var caf = CAF2.Of( Sp.W() );
		Assert.Equal( 4, caf.LANGUAGE!.Count );
		Assert.Equal( "Custom Addon Framework Menu", caf.LANGUAGE["en"]["caf_menu_title"] );
		Assert.Equal( "Esse Stool não está ativo", caf.LANGUAGE["pt-BR"]["caf_stool_disabled"] );
	}
}

/// <summary>autorun/inputs.lua and autorun/resources_api.lua.</summary>
public class AutorunInputsTests
{
	[Fact]
	public void InputsRegisterRoutesTriggerInputToTheSetter()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		var gw = Wire.Gmod.GmodWorld.For( w ).Enter();
		var ent = new Wire.Gmod.Entity();
		object? got = null;
		ent["setFoo"] = (System.Action<object?>)( v => got = v );
		inputs.register( ent, new List<object?> { "foo" }, new List<object?>(), new List<object?>() );
		Assert.True( (bool)ent["inputenabled"]! );
		ent.Call( "TriggerInput", ent, "foo", "7" );
		Assert.Equal( "7", got ); // the data of a sequential table is of the STRING type
		inputs.register( ent, new Dictionary<string, object?> { ["foo"] = new Dictionary<string, object?> { ["name"] = "foo", ["type"] = inputs.types.NUMBER } }, new Dictionary<string, object?>(), new Dictionary<string, object?>() );
		ent.Call( "TriggerInput", ent, "foo", "7" );
		Assert.Equal( 7.0, got );
	}

	[Fact]
	public void ResourcesApiKeepsTheNilGlobalsOfTheLua()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		Wire.Gmod.GmodWorld.For( w ).Enter();
		var ex = Assert.Throws<System.InvalidOperationException>( () => RESOURCES.ToolRegister( "n", "d", null ) );
		Assert.Contains( "Tools", ex.Message );
	}
}
