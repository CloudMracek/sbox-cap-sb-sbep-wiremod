using static Wire.Gates.G;
using static Wire.Gates.Ents;

namespace Wire.Gates;

/// <summary>
/// lua/wire/gates/serverinfo.lua. The Lua reads game.GetMap() and game.MaxPlayers() once when the file
/// loads; both are fixed for a server's lifetime, so asking the game world each time is the same.
/// Gates that are not timed compute once, at Setup, as in GMod.
/// </summary>
static class ServerInfoGates
{
	static readonly string[] None = { };

	public static void Register( GateGroup g )
	{
		g.Category( "Server" );

		g.Add( new GateAction
		{
			Key = "sv_hostname", Name = "Hostname", Description = "Returns the server's hostname.",
			Inputs = None, OutputTypes = new[] { "STRING" },
			Output = ( gate, a ) => Game( gate ).GetHostName(),
			Label = ( o, a ) => Fmt( "hostname = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "sv_hostip", Name = "Host IP", Description = "Returns the server's IP address.",
			Inputs = None, OutputTypes = new[] { "STRING" },
			Output = ( gate, a ) => Game( gate ).GetIPAddress(),
			Label = ( o, a ) => Fmt( "hostip = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "sv_map", Name = "Map", Description = "Returns the current map name.",
			Inputs = None, OutputTypes = new[] { "STRING" },
			Output = ( gate, a ) => Game( gate ).GetMap(),
			Label = ( o, a ) => Fmt( "map = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "sv_maxplayers", Name = "Max Players", Description = "Returns the maximum number of players allowed on the server.",
			Inputs = None, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => (double)Game( gate ).MaxPlayers(),
			Label = ( o, a ) => Fmt( "maxPlayers = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "sv_numplayers", Name = "Num Players", Description = "Returns the current number of players on the server.",
			Inputs = None, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) => (double)Game( gate ).GetAllPlayers().Count,
			Label = ( o, a ) => Fmt( "numPlayers = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "sv_airdensity", Name = "Air Density", Description = "Returns the air density of the physics environment.",
			Inputs = None, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => Game( gate ).GetAirDensity(),
			Label = ( o, a ) => Fmt( "airDensity = %f", o ),
		} );

		g.Add( new GateAction
		{
			Key = "sv_propgravity", Name = "Prop Gravity", Description = "Returns the gravity vector of the physics environment.",
			Inputs = None, OutputTypes = new[] { "VECTOR" },
			Output = ( gate, a ) => Game( gate ).GetGravity(),
			Label = ( o, a ) => { var v = V( o ); return Fmt( "propGravity = (%d,%d,%d)", v.X, v.Y, v.Z ); },
		} );

		g.Add( new GateAction
		{
			Key = "sv_tickinterval", Name = "Tick Interval", Description = "Returns the server's tick interval in seconds.",
			Inputs = None, OutputTypes = new[] { "NORMAL" }, Timed = true,
			// engine.TickInterval(): the wire clock's tick.
			Output = ( gate, a ) => gate.World.TickInterval,
			Label = ( o, a ) => Fmt( "tickInterval = %f", o ),
		} );

		g.Category();
	}
}
