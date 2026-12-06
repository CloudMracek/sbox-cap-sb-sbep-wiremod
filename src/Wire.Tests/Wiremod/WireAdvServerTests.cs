using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Ent;
using Wire.Tests.Space;
using Xunit;

namespace Wire.Tests.Wiremod;

/// <summary>wire_adv.lua SERVER block: the wirelink / entity output modifiers.</summary>
[Collection( "WireGlobals" )]
public class WireAdvServerTests
{
	/// <summary>WireLib.DT.WIRELINK is made by E2's registerType (core/init.lua), not by wirelib.lua: the test adds it as that does.</summary>
	static void WirelinkType() => WireLib.DT.TryAdd( "WIRELINK", new WireLib.DataType { Zero = () => null, Validator = _ => true } );

	[Fact]
	public void CreateWirelinkOutputAddsTheOutputOnceAndStoresTheModifier()
	{
		var w = Sp.W();
		var e = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.LoadWireAdvServer();
		WirelinkType();
		Assert.True( WireLib.DT.ContainsKey( "WIRELINK" ) );
		WireLib.CreateSpecialOutputs( e, new List<string> { "O" }, new List<string?> { null } );
		WireLib.CreateWirelinkOutput!( null, e, new List<object?> { true } );
		Assert.Contains( "wirelink", e.Outputs!.Keys );
		Assert.Equal( 2.0, ((Dictionary<string, object?>)e.Outputs["wirelink"]!)["Num"] );
		Assert.True( (bool)e["extended"]! );
		Assert.Contains( "CreateWirelinkOutput", e.EntityMods.Keys );
		WireLib.CreateWirelinkOutput( null, e, new List<object?> { true } ); // already there: aborts
		Assert.Equal( 2, e.Outputs.Count );
	}

	[Fact]
	public void CreateEntityOutputOnAnEntityWithoutOutputsMakesTheOutput()
	{
		var w = Sp.W();
		var e = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.LoadWireAdvServer();
		WirelinkType();
		e.Outputs = null;
		WireLib.CreateEntityOutput!( null, e, new List<object?> { true } );
		Assert.Contains( "entity", e.Outputs!.Keys );
	}
}
