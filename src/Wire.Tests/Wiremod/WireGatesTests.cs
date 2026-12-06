using System.Linq;
using Wire.Gates;
using Wire.Gmod;
using Wire.Tests.Space;
using Xunit;

namespace Wire.Tests.Wiremod;

/// <summary>wire/wiregates.lua: WireGatesSorted and the wire_banned_gate_categories convar.</summary>
[Collection( "WireGlobals" )]
public class WireGatesTests
{
	[Fact]
	public void GroupsEveryGateAndBansByConvar()
	{
		GmodWorld.For( Sp.W() ).Enter();
		WireLib.LoadWiregates();
		var total = 0;
		foreach ( var g in WireLib.WireGatesSorted.Values ) total += g.Count;
		Assert.Equal( GateActions.All.Count, total );
		var cat = GateActions.All.Values.First().Group;
		Gmod.Gmod.CreateConVar( "wire_banned_gate_categories", "" ).SetString( "nope," + cat );
		Assert.All( WireLib.WireGatesSorted[cat].Values, g => Assert.True( g.IsBanned ) );
		Gmod.Gmod.CreateConVar( "wire_banned_gate_categories", "" ).SetString( "" );
		Assert.All( WireLib.WireGatesSorted[cat].Values, g => Assert.False( g.IsBanned ) );
	}
}
