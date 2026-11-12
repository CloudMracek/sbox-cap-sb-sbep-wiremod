using Xunit;

namespace Wire.Tests.E2;

/// <summary>core/serverinfo.lua on the shared <see cref="GameScene"/> (8 slots, 2 players, dedicated gm_construct, gamemode "Sandbox").</summary>
public class ServerInfoLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "string map()", "S = map()", "gm_construct" },
		{ "string hostname()", "S = hostname()", "Wire Test Server" },
		{ "string hostip()", "S = hostip()", "10.0.0.5:27015" },
		{ "number isLan()", "S = \"\" + isLan()", "1" },
		{ "string gamemode()", "S = gamemode()", "Sandbox" },
		{ "string serverUUID()", "S = serverUUID()", "uuid-1234" },
		{ "number isSinglePlayer()", "S = \"\" + isSinglePlayer()", "0" },
		{ "number isDedicated()", "S = \"\" + isDedicated()", "1" },
		{ "number numPlayers()", "S = \"\" + numPlayers()", "2" },
		{ "number maxPlayers()", "S = \"\" + maxPlayers()", "8" },
		{ "number gravity()", "S = \"\" + gravity()", "500" },
		{ "vector propGravity()", "S = \"\" + propGravity():z()", "-600" },
		{ "number airDensity()", "S = \"\" + airDensity()", "2" },
		{ "number maxFrictionMass()", "S = \"\" + maxFrictionMass()", "2600" },
		{ "number minFrictionMass()", "S = \"\" + minFrictionMass()", "6" },
		{ "number speedLimit()", "S = \"\" + speedLimit()", "4000" },
		{ "number angSpeedLimit()", "S = \"\" + angSpeedLimit()", "3700" },
		{ "number tickInterval()", "S = \"\" + tickInterval()", "0.015" },
		{ "number tickRealInterval()", "S = \"\" + tickRealInterval()", "0.02" },
	};

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, new GameScene().Run( code ) );
	}

	[Fact]
	public void ConstantsComeFromTheGame()
	{
		Assert.Equal( "1,Sandbox,gm_construct,8,uuid-1234,0,0.015",
			new GameScene().Run( "S = _DEDICATED + \",\" + _GAMEMODE + \",\" + _MAP + \",\" + _MAXPLAYERS + \",\" + _SERVERUUID + \",\" + _SINGLEPLAYER + \",\" + _TICKINTERVAL" ) );
		Assert.Equal( "1", new GameScene( 1 ).Run( "S = \"\" + _SINGLEPLAYER" ) );
	}
}
