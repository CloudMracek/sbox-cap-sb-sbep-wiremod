using Wire.Gmod;
using Wire.Tests.Space;
using Xunit;

namespace Wire.Tests.Wiremod;

/// <summary>wire/server/wire_map_interface.lua: WireLib.WireMapInterfaceValidateId and the WireMapInterfaceLookup table.</summary>
[Collection( "WireGlobals" )]
public class WireMapInterfaceTests
{
	[Fact]
	public void ValidateIdTakesNumbersAndNumericStringsInRange()
	{
		Assert.True( WireLib.WireMapInterfaceValidateId( -1.0 ) );
		Assert.True( WireLib.WireMapInterfaceValidateId( "65535" ) );
		Assert.False( WireLib.WireMapInterfaceValidateId( 65536.0 ) );
		Assert.False( WireLib.WireMapInterfaceValidateId( "x" ) );
		Assert.False( WireLib.WireMapInterfaceValidateId( null ) );
	}

	[Fact]
	public void AddFillsTheThreeListsAndRemovingTheEntityKeepsTheSpawnIdEntryAsTheLuaDoes()
	{
		GmodWorld.For( Sp.W() ).Enter();
		var lookup = WireLib.WireMapInterfaceLookup!;
		var e = ents.Create( "prop_physics" )!;
		e.Spawn();
		lookup.add( "s1", "d1", 5.0, e );
		Assert.Same( e, lookup.getBySpawnID( "s1" ) );
		Assert.Same( e, lookup.getBySpawnIDDuped( "d1" ) );
		Assert.Same( e, lookup.getByMapID( 5.0 ) );

		e.Remove();
		Assert.Null( lookup.getBySpawnIDDuped( "d1" ) );
		Assert.Null( lookup.getByMapID( 5.0 ) );
		Assert.Same( e, lookup.getBySpawnID( "s1" ) ); // remove() clears entsBySpawnID only when the spawn id is missing ("if not wireEntSpawnId")
	}

	[Fact]
	public void EntitiesWithoutSpawnIdAreNotAdded()
	{
		GmodWorld.For( Sp.W() ).Enter();
		var lookup = WireLib.WireMapInterfaceLookup!;
		var e = ents.Create( "prop_physics" )!;
		lookup.add( null, "d2", 6.0, e );
		Assert.Null( lookup.getBySpawnIDDuped( "d2" ) );
		Assert.Null( lookup.getByMapID( 6.0 ) );
	}
}
