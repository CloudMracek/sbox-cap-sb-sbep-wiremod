using System;
using Sandbox;
using Wire.Cap.Stargate;

namespace Wire.Sbox;

/// <summary>
/// GMod's network channel between the server world and the client worlds of the machines: net.Send / net.Broadcast and the usermessages of the
/// server (<see cref="GateHost.ToClients"/>) reach the <see cref="GateClient"/> of the player's machine (every machine for a broadcast); Player:ConCommand
/// and net.SendToServer of a client run on the host as that player. util.Effect of the server (<see cref="GateHost.EffectToClients"/>) runs the EFFECT
/// table on every machine. The values travel as <see cref="Wire.Gmod.NetWire"/> text.
/// </summary>
public static class CapNet
{
	static bool hooked;

	/// <summary>Hooks the server's channel once (the host's world raises it; the event is static).</summary>
	public static void Install()
	{
		if ( hooked ) return;
		hooked = true;
		GateHost.ToClients += ToClients;
		GateHost.EffectToClients += EffectToClients;
	}

	/// <summary>util.Effect of the server: every machine runs the EFFECT table (GAP: GMod sends it to the clients whose PVS holds the origin).</summary>
	static void EffectToClients( WireWorld world, string name, string payload )
	{
		if ( Game.ActiveScene?.GetSystem<WireSystem>() is not { } sys || sys.World != world ) return;
		DeliverEffect( name, payload );
	}

	[Rpc.Broadcast]
	static void DeliverEffect( string name, string payload )
	{
		if ( Game.ActiveScene?.GetSystem<GateClientSystem>() is not { } sys ) return;
		sys.Client.ReceiveEffect( name, payload );
	}

	static void ToClients( WireWorld world, string name, IGamePlayer ply, bool umsg, string payload )
	{
		if ( Game.ActiveScene?.GetSystem<WireSystem>() is not { } sys || sys.World != world ) return;
		if ( ply == null ) { Deliver( name, umsg, payload ); return; }
		// a player of no machine (a bot) hears nothing
		if ( SboxGameWorld.ConnectionOf( ply ) is not { } conn ) return;
		using ( Rpc.FilterInclude( conn ) ) Deliver( name, umsg, payload );
	}

	[Rpc.Broadcast]
	static void Deliver( string name, bool umsg, string payload )
	{
		if ( Game.ActiveScene?.GetSystem<GateClientSystem>() is not { } sys ) return;
		if ( umsg ) sys.Client.ReceiveUmsg( name, payload ); else sys.Client.ReceiveNet( name, payload );
	}

	internal static void ConCommandToServer( string cmd, string[] args ) => RunCommand( cmd, string.Join( '\u001f', args ), args.Length );

	internal static void NetToServer( string name, string payload ) => ServerNet( name, payload );

	static IGamePlayer Caller( WireSystem sys ) => sys.Game.Wrap( Player.FindForConnection( Rpc.Caller )?.GameObject ) as IGamePlayer;

	[Rpc.Host]
	static void RunCommand( string cmd, string args, int count )
	{
		if ( Game.ActiveScene?.GetSystem<WireSystem>() is not { } sys || Caller( sys ) is not { } ply ) return;
		GateHost.For( sys.World ).ClientConCommand( ply, cmd, count == 0 ? Array.Empty<string>() : args.Split( '\u001f' ) );
	}

	[Rpc.Host]
	static void ServerNet( string name, string payload )
	{
		if ( Game.ActiveScene?.GetSystem<WireSystem>() is not { } sys || Caller( sys ) is not { } ply ) return;
		GateHost.For( sys.World ).ClientNet( ply, name, payload );
	}
}
