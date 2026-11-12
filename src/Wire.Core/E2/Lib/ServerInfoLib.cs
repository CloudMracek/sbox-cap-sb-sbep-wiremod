namespace Wire.E2.Lib;

/// <summary>
/// core/serverinfo.lua. GMod reads the server values once when the file loads; the constants here are resolved from
/// the compiling chip's game, and the functions read the game when called (the same values while a server runs).
/// </summary>
public static class ServerInfoLib
{
	static IGameWorld G( E2Context s ) => EntityLib.Game( s );

	public static void Register( E2Registry r )
	{
		r.RegisterConstant( "DEDICATED", 0.0, g => g.IsDedicated() ? 1.0 : 0.0 );
		r.RegisterConstant( "GAMEMODE", "", g => g.GetGamemodeName() );
		r.RegisterConstant( "MAP", "", g => g.GetMap() );
		r.RegisterConstant( "MAXPLAYERS", 0.0, g => (double)g.MaxPlayers() );
		r.RegisterConstant( "SERVERUUID", "", g => g.GetServerUUID() );
		r.RegisterConstant( "SINGLEPLAYER", 0.0, g => g.MaxPlayers() == 1 ? 1.0 : 0.0 );
		r.RegisterConstant( "TICKINTERVAL", 0.0, g => g.GetTickInterval() );

		r.SetCost( 1 );

		r.Def( "string map()", ( s, a, t ) => G( s ).GetMap(), "[deprecated = \"Use the constant MAP instead\"]" );
		r.Def( "string hostname()", ( s, a, t ) => G( s ).GetHostName() );
		r.Def( "string hostip()", ( s, a, t ) => G( s ).GetIPAddress() );
		r.Def( "number isLan()", ( s, a, t ) => G( s ).IsLan() ? 1.0 : 0.0 );
		r.Def( "string gamemode()", ( s, a, t ) => G( s ).GetGamemodeName(), "[deprecated = \"Use the constant GAMEMODE instead\"]" );
		r.Def( "string serverUUID()", ( s, a, t ) => G( s ).GetServerUUID(), "[deprecated = \"Use the constant SERVERUUID instead\"]" );
		r.Def( "number isSinglePlayer()", ( s, a, t ) => G( s ).MaxPlayers() == 1 ? 1.0 : 0.0, "[deprecated = \"Use the constant SINGLEPLAYER instead\"]" );
		r.Def( "number isDedicated()", ( s, a, t ) => G( s ).IsDedicated() ? 1.0 : 0.0, "[deprecated = \"Use the constant DEDICATED instead\"]" );
		r.Def( "number numPlayers()", ( s, a, t ) => (double)G( s ).GetAllPlayers().Count );
		r.Def( "number maxPlayers()", ( s, a, t ) => (double)G( s ).MaxPlayers(), "[deprecated = \"Use the constant MAXPLAYERS instead\"]" );
		r.Def( "number gravity()", ( s, a, t ) => G( s ).GetSvGravity() );
		r.Def( "vector propGravity()", ( s, a, t ) => G( s ).GetGravity() );
		r.Def( "number airDensity()", ( s, a, t ) => G( s ).GetAirDensity() );
		r.Def( "number maxFrictionMass()", ( s, a, t ) => G( s ).GetMaxFrictionMass() );
		r.Def( "number minFrictionMass()", ( s, a, t ) => G( s ).GetMinFrictionMass() );
		r.Def( "number speedLimit()", ( s, a, t ) => G( s ).GetMaxVelocity() );
		r.Def( "number angSpeedLimit()", ( s, a, t ) => G( s ).GetMaxAngularVelocity() );
		r.Def( "number tickInterval()", ( s, a, t ) => G( s ).GetTickInterval(), "[deprecated = \"Use the constant TICKINTERVAL instead\"]" );
		r.Def( "number tickRealInterval()", ( s, a, t ) => G( s ).GetAbsoluteFrameTime() );
	}
}
