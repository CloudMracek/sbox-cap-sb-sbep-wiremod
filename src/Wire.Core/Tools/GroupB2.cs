using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>
/// wire_friendslist (lua/wire/stools/friendslist.lua). The "wire_friendslist" net message is modelled by <see cref="ReceiveFriends"/> (client to server)
/// and <see cref="SendToClient"/> (server to client); the per player table lives in the world's globals (WireLib.RegisterPlayerTable).
/// </summary>
public sealed class FriendsListTool : WireTool
{
	public override string ToolName => "friendslist";
	public override string DisplayName => "Friends List";
	public override string WireClass => "gmod_wire_friendslist";
	public override string PluralName => "Friends Lists";
	public override string Category => "Input, Output";
	public override int MaxDefault => 8;
	public override string? RightHelp => "Copy settings";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/kobilica/value.mdl", ["save_on_entity"] = "0", ["sync_with_steam"] = "0", ["sync_with_cppi"] = "0",
	};

	/// <summary>net.Start("wire_friendslist") + netWriteValues + net.Send(owner): the steam ids (each cut to 32 characters).</summary>
	public event Action<IReadOnlyList<string>>? SendToClient;

	const string GlobalKey = "wire_friendslist_players";
	Dictionary<int, IReadOnlyList<string>> Friends
	{
		get
		{
			if ( !Env.World.Globals.TryGetValue( GlobalKey, out var t ) ) Env.World.Globals[GlobalKey] = t = new Dictionary<int, IReadOnlyList<string>>();
			return (Dictionary<int, IReadOnlyList<string>>)t;
		}
	}

	/// <summary>friends[ply] or {}.</summary>
	public IReadOnlyList<string> FriendsOf( IGamePlayer ply ) => Friends.TryGetValue( ply.EntIndex, out var f ) ? f : Array.Empty<string>();

	/// <summary>netReadValues: each string cut to 32 characters, reading stops once more than 32 * 2^11 bytes came in.</summary>
	public static List<string> ReadValues( IEnumerable<string> raw )
	{
		var t = new List<string>();
		double bytes = 0;
		foreach ( var s in raw )
		{
			bytes += s.Length;
			t.Add( s.Length > 32 ? s.Substring( 0, 32 ) : s );
			if ( bytes > 32 * 2048.0 ) return t;
		}
		return t;
	}

	/// <summary>net.Receive("wire_friendslist") on the server: stores the player's list and updates their friends list entities.</summary>
	public void ReceiveFriends( IGamePlayer ply, IEnumerable<string> raw )
	{
		var list = ReadValues( raw );
		Friends[ply.EntIndex] = list;
		foreach ( var node in Env.World.Nodes.ToList() )
			if ( node is WireFriendsList fl && fl.GetPlayer() is { } p && p.EntIndex == ply.EntIndex ) fl.UpdateFriendslist( list );
	}

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["save_on_entity"] = Num( "save_on_entity" ) != 0, ["steamids"] = string.Join( "\n", FriendsOf( Owner ) ),
		["sync_with_steam"] = Num( "sync_with_steam" ) != 0, ["sync_with_cppi"] = Num( "sync_with_cppi" ) != 0,
	};

	/// <summary>The OnEntityCreated hook ("wait for wire to set the GetPlayer variable") for the entities this tool makes.</summary>
	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var ent = base.MakeEnt( model, ang, trace );
		if ( ent != null )
		{
			var world = Env.World;
			world.Timers.Simple( 0, () =>
			{
				if ( ent.IsValid && world.Game?.NodeOf( ent ) is WireFriendsList fl )
					fl.UpdateFriendslist( fl.GetPlayer() is { } p && Friends.TryGetValue( p.EntIndex, out var f ) ? f : Array.Empty<string>() );
			} );
		}
		return ent;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( !CheckHitOwnClass( trace ) ) return false;
		var fl = GB.Dev<WireFriendsList>( Env, trace.Entity );
		var ids = fl?.SteamIds ?? Array.Empty<string>();
		Friends[Owner.EntIndex] = ids;
		SendToClient?.Invoke( ids.Select( s => s.Length > 32 ? s.Substring( 0, 32 ) : s ).ToList() );
		// the server half returns nothing, the predicted client half returns true: the click counts as handled
		return true;
	}
}

/// <summary>wire_fx_emitter (lua/wire/stools/fx_emitter.lua)</summary>
public sealed class FxEmitterTool : WireTool
{
	public override string ToolName => "fx_emitter";
	public override string DisplayName => "FX Emitter";
	public override string WireClass => "gmod_wire_fx_emitter";
	public override string PluralName => "FX Emitters";
	public override string Category => "Visuals";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/props_lab/tpplug.mdl", ["Effect"] = "sparks", ["Delay"] = "0.07", ["weld"] = "1", ["createflat"] = "1",
	};
	public override char? GhostMin => 'y';

	/// <summary>ComboBox_Wire_FX_Emitter_Options: the effects of wire/fx_emitter_default.lua in registration order (index 1..11).</summary>
	public static readonly string[] Effects =
	{
		"small_sparks", "sparks", "muzzle", "muzzlebig", "bloodimpact", "striderblood", "shotgun shell", "rifle shell", "pistol shell", "metalsparks", "glassimpact",
	};

	public override IReadOnlyDictionary<string, object> GetConVars()
	{
		var r = new Dictionary<string, object> { ["delay"] = Math.Clamp( Num( "Delay" ), 0.05, 20 ) };
		int i = Array.IndexOf( Effects, Info( "Effect" ) );
		if ( i >= 0 ) r["effect"] = (double)(i + 1); // an unknown name is nil in the Lua
		return r;
	}
}









