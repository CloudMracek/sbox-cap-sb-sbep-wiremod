using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Ent;
using Wire.Tests.Space;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Wiremod;

/// <summary>wire/server/wirelib.lua on the shim, Lua-shaped port tables.</summary>
[Collection( "WireGlobals" )]
public class WireLibTests
{
	static Dictionary<string, object?> P( Entity e, string k, string n ) => (Dictionary<string, object?>)((Dictionary<string, object?>)e[k]!)[n]!;

	[Fact]
	public void ParsePortNameTakesTheDescriptionAndTheTypeFromTheName()
	{
		Assert.Equal( ("A", (string?)"the a", "VECTOR"), WireLib.ParsePortName( "A (the a) [VECTOR]", "NORMAL", null ) );
		Assert.Equal( ("A", (string?)"fb", "NORMAL"), WireLib.ParsePortName( "A", "NORMAL", "fb" ) );
		Assert.Equal( ("A", (string?)"x", "STRING"), WireLib.ParsePortName( "A (x) [STRING]", "NORMAL", null ) );
	}

	[Fact]
	public void AdjustSpecialInputsKeepsSurvivorsClearsTheRestAndRetypesWithALink()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		var ports = WireLib.AdjustSpecialInputs( a, new List<string> { "A", "B (b) [VECTOR]" } );
		Assert.Equal( new[] { "A", "B" }, ports.Keys );
		Assert.Equal( "b", P( a, "Inputs", "B" )["Desc"] );
		Assert.Equal( 2.0, P( a, "Inputs", "B" )["Num"] );
		Assert.True( WireLib.HasPorts( a ) );
		var again = WireLib.AdjustSpecialInputs( a, new List<string> { "B [STRING]", "C" } );
		Assert.Same( ports, again );
		Assert.Equal( new[] { "B", "C" }, again.Keys.OrderBy( k => k ) );
		Assert.Equal( "STRING", P( a, "Inputs", "B" )["Type"] );
		Assert.Equal( 1.0, P( a, "Inputs", "B" )["Num"] );
		Assert.Equal( "", P( a, "Inputs", "B" )["Value"] );
		Assert.False( again.ContainsKey( "A" ) );
		Assert.Null( P( a, "Inputs", "C" ).GetValueOrDefault( "Keep" ) );
	}

	[Fact]
	public void AdjustSpecialOutputsAddsTheEntityModOutputsAndDisconnectsRemovedOnes()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var b = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AdjustSpecialInputs( b, new List<string> { "I" } );
		var outs = WireLib.AdjustSpecialOutputs( a, new List<string> { "O", "P" } );
		var inp = P( b, "Inputs", "I" );
		inp["Src"] = a; inp["SrcId"] = "O";
		((List<object?>)P( a, "Outputs", "O" )["Connected"]!).Add( new Dictionary<string, object?> { ["Entity"] = b, ["Name"] = "I" } );
		a["EntityMods"] = new Dictionary<string, object?> { ["CreateEntityOutput"] = true, ["CreateWirelinkOutput"] = true };
		var names = new List<string> { "P" };
		// WIRELINK is added to WireLib.DT by the wirelink entity file (not translated yet); the original would error on it too
		WireLib.DT["WIRELINK"] = new WireLib.DataType { Zero = () => null, Validator = v => true };
		try { WireLib.AdjustSpecialOutputs( a, names ); } finally { WireLib.DT.Remove( "WIRELINK" ); }
		Assert.Equal( new[] { "P", "entity", "wirelink" }, names );
		Assert.Equal( new[] { "P", "entity", "wirelink" }, outs.Keys.OrderBy( k => k == "P" ? 0 : k == "entity" ? 1 : 2 ) );
		Assert.Equal( "WIRELINK", P( a, "Outputs", "wirelink" )["Type"] );
		Assert.Null( inp["SrcId"] ); // O was removed: its links went
	}

	[Fact]
	public void RetypeInputsClearsTheLinkAndResetsTheValue()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AdjustSpecialInputs( a, new List<string> { "I" } );
		var inp = P( a, "Inputs", "I" );
		inp["Src"] = a; inp["SrcId"] = "O";
		a["Outputs"] = new Dictionary<string, object?> { ["O"] = new Dictionary<string, object?> { ["Type"] = "NORMAL", ["Connected"] = new List<object?>() } };
		WireLib.RetypeInputs( a, "I", "STRING", "d" );
		Assert.Equal( "STRING", inp["Type"] );
		Assert.Equal( "d", inp["Desc"] );
		Assert.Equal( "", inp["Value"] );
		Assert.Null( inp["SrcId"] );
	}

	[Fact]
	public void RestoredFillsInTheMissingPortFields()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var s = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AdjustSpecialInputs( a, new List<string> { "I" } );
		var inp = P( a, "Inputs", "I" );
		inp["Material"] = null; inp["Src"] = s; inp["Width"] = null;
		WireLib.Restored( a );
		Assert.Equal( "cable/blue_elec", inp["Material"] );
		Assert.Equal( 2.0, inp["Width"] );
		Assert.Equal( "I", inp["Name"] );
		Assert.Same( s, ((Dictionary<string, object?>)((List<object?>)inp["Path"]!)[0]!)["Entity"] );
	}
}
