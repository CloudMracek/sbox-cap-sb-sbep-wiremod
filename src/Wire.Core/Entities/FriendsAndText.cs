using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>gmod_wire_friendslist: checks players against a list of SteamIDs (and optionally Steam / CPPI friends).</summary>
public class WireFriendsList : WireDevice
{
	public override string ClassName => "gmod_wire_friendslist";
	public override string PrintName => "Wire Friends List";
	public override string WireDebugName => "Friends List";

	public bool SaveOnEntity, SyncWithSteam, SyncWithCppi;
	public IReadOnlyList<string> SteamIds { get; private set; } = Array.Empty<string>();
	HashSet<string> steamidsLookup = new();
	readonly List<IGamePlayer> friendsLookup = new();

	public WireFriendsList( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[]
		{
			"CheckEntity (Check if this player is in this friends list.\nIf they are, the 'Checked' output becomes 1 for a short time.) [ENTITY]",
			"CheckSteamID (Check if this SteamID is in this friends list.) [STRING]",
			"CheckEntityID (Check if this player is in this friends list.)",
			"Any (Check if any of the players in this array are in this friends list.) [ARRAY]",
			"All (Check if all of the players in this array are in this friends list.) [ARRAY]",
		} );
		WireLib.CreateOutputs( this, new[]
		{
			"Checked (Outputs 1 for a short time if a check was passed.)",
			"Friends (Outputs all currently connected players who would pass checks in this friends list.) [ARRAY]",
			"AmountConnected (Outputs the size of the 'Friends' array)",
			"AmountTotal (Outputs the size of the list as provided by the friendslist user interface. Does not take Steam or CPPI sync into account.)",
		} );
		UpdateOutputs();
		World.Hooks.OnPlayerPresence( this, ( ply, joined ) => { if ( joined ) Connected( ply ); else Disconnected( ply ); } );
	}

	protected override void OnRemove() => World.Hooks.RemovePresence( this );

	IEnumerable<IGamePlayer> Humans => World.Game?.GetAllPlayers().Where( p => !p.IsBot() ) ?? Enumerable.Empty<IGamePlayer>();

	public void Setup( bool saveOnEntity, IReadOnlyList<string> friendsSteamIds, bool syncWithSteam, bool syncWithCppi )
	{
		SaveOnEntity = false;
		SyncWithSteam = syncWithSteam;
		SyncWithCppi = syncWithCppi;
		UpdateFriendslist( friendsSteamIds );
		SaveOnEntity = saveOnEntity;
		UpdateOutputs();
	}

	public void UpdateFriendslist( IReadOnlyList<string> friendsSteamIds )
	{
		if ( SaveOnEntity ) return;

		friendsLookup.Clear();
		SteamIds = friendsSteamIds.ToList();
		steamidsLookup = new HashSet<string>( friendsSteamIds );

		foreach ( var ply in Humans )
			if ( !friendsLookup.Contains( ply ) && steamidsLookup.Contains( ply.SteamID() ) ) friendsLookup.Add( ply );

		UpdateOutputs();
	}

	public void Connected( IGamePlayer ply )
	{
		if ( friendsLookup.Contains( ply ) ) return;
		if ( steamidsLookup.Contains( ply.SteamID() ) )
		{
			friendsLookup.Add( ply );
			UpdateOutputs();
		}
	}

	public void Disconnected( IGamePlayer ply )
	{
		if ( steamidsLookup.Contains( ply.SteamID() ) && friendsLookup.Contains( ply ) ) UpdateOutputs();
		friendsLookup.Remove( ply );
	}

	bool CheckSingle( IGamePlayer ply )
	{
		if ( friendsLookup.Contains( ply ) ) return true;

		var owner = GetPlayer();
		if ( SyncWithSteam && owner != null )
		{
			var friends = owner.GetSteamFriends();
			if ( friends != null && friends.Contains( ply ) ) return true;
		}

		if ( SyncWithCppi && owner != null && owner.CPPIGetFriends() is { } cppi )
			if ( cppi.Any( e => e is { IsValid: true } && e == ply ) ) return true;

		return false;
	}

	static IGamePlayer? PlayerOf( object? o )
		=> o is WireEntityRef { Target: IGamePlayer { IsValid: true } p } ? p : null;

	bool? CheckEntity( IGameEntity? ply ) => ply is IGamePlayer { IsValid: true } p && p.IsPlayer() ? CheckSingle( p ) : null;

	bool? CheckArray( List<object> r, bool all )
	{
		if ( all )
		{
			int checkedN = 0, passed = 0;
			foreach ( var o in r )
			{
				if ( PlayerOf( o ) is { } p )
				{
					checkedN++;
					if ( CheckSingle( p ) ) passed++; else return false;
				}
			}
			if ( checkedN == 0 ) return null;
			return checkedN == passed;
		}
		bool? atLeastOne = null;
		foreach ( var o in r )
		{
			if ( PlayerOf( o ) is { } p )
			{
				atLeastOne = false; // might seem strange but this is supposed to be false
				if ( CheckSingle( p ) ) return true;
			}
		}
		return atLeastOne;
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		bool? check = name switch
		{
			"CheckEntity" => CheckEntity( (value as WireEntityRef)?.Target as IGameEntity ),
			"CheckSteamID" => CheckEntity( World.Game?.GetPlayerBySteamID( (string)value ) ),
			"CheckEntityID" => CheckEntity( World.Game?.GetEntity( (int)Math.Floor( (double)value ) ) ),
			"All" => CheckArray( (List<object>)value, true ),
			"Any" => CheckArray( (List<object>)value, false ),
			_ => null,
		};

		if ( check == true ) Out( "Checked", 1.0 );
		else if ( check == false ) Out( "Checked", -1.0 );
		else return;

		var timer = "wire_friendslist_" + (GameEntity?.EntIndex ?? 0);
		World.Timers.Remove( timer );
		World.Timers.Create( timer, 0.1, 1, () => { if ( IsValid ) Out( "Checked", 0.0 ); } );
	}

	void UpdateOutputs()
	{
		var str = new List<string>
		{
			"Saved on entity: " + (SaveOnEntity ? "Yes" : "No"),
			"Syncing with Steam Friends: " + (SyncWithSteam ? "Yes" : "No"),
			"Syncing with CPPI: " + (SyncWithCppi ? "Yes" : "No") + "\n",
			"", // reserved slot for nr of connected
			SteamIds.Count + " total friends",
			"\nConnected:",
		};

		var notConnected = new List<string>();
		var connected = new List<object>();
		var connectedPlayers = new List<IGamePlayer>();

		foreach ( var ply in Humans )
		{
			if ( CheckSingle( ply ) )
			{
				str.Add( ply.Nick() + " (" + ply.SteamID() + ")" );
				connectedPlayers.Add( ply );
				connected.Add( WireEntityRef.Of( ply ) );
			}
		}

		foreach ( var steamid in SteamIds )
			if ( World.Game?.GetPlayerBySteamID( steamid ) is not { IsValid: true } ) notConnected.Add( steamid );

		str[3] = connected.Count + " connected friends";

		Out( "Friends", connected );
		Out( "AmountConnected", (double)connected.Count );
		Out( "AmountTotal", (double)SteamIds.Count );

		var text = string.Join( "\n", str );
		if ( notConnected.Count > 0 ) text += "\n\nNot connected:\n" + string.Join( "\n", notConnected );
		SetOverlayText( text );
	}

	public override Dictionary<string, object> Settings => new()
	{
		["save_on_entity"] = SaveOnEntity, ["steamids"] = string.Join( "\n", SteamIds ), ["sync_with_steam"] = SyncWithSteam, ["sync_with_cppi"] = SyncWithCppi,
	};
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		var ids = Str( s, "steamids", "" );
		Setup( Flag( s, "save_on_entity", false ), ids.Length == 0 ? Array.Empty<string>() : ids.Split( '\n' ),
			Flag( s, "sync_with_steam", false ), Flag( s, "sync_with_cppi", false ) );
	}
}

/// <summary>What a text screen sends its viewers: the text (<c>IsConfig</c> false) or the look settings.</summary>
public sealed record TextScreenMessage( bool IsConfig, string Text, int CharsPerLine, int TextJust, int VAlign, WireColor Fg, WireColor Bg, string Font );

/// <summary>gmod_wire_textscreen: shows text; the server keeps the text and look and queues them for the clients.</summary>
public class WireTextScreen : WireDevice
{
	public override string ClassName => "gmod_wire_textscreen";
	public override string PrintName => "Wire Text Screen";
	public override string WireDebugName => "Text Screen";
	public override bool WantsThink => true;

	public string Text = "", Font = "Arial";
	public int CharsPerLine = 5, TextJust, VAlign;
	public WireColor Fg = new( 255, 255, 255 ), Bg = new( 0, 0, 0 );
	bool doSendText, doSendConfig;
	/// <summary>Messages for the host to deliver to the clients (net message of WireLib.netStart).</summary>
	public readonly List<TextScreenMessage> Sent = new();

	public WireTextScreen( WireWorld w ) : base( w )
		=> WireLib.CreateInputs( this, new[] { "String", "Font", "FGColor", "BGColor" }, new[] { "STRING", "STRING", "VECTOR", "VECTOR" } );

	static WireColor ColorOf( Vec3 v )
	{
		double C( double x ) => Math.Floor( Lua.Min( Lua.Max( x, 0 ), 255 ) );
		return new WireColor( C( v.X ), C( v.Y ), C( v.Z ) );
	}

	public void Setup( string defaultText, double chrPerLine, int textJust, int valign, string font, WireColor? fg, WireColor? bg )
	{
		Fg = fg ?? new WireColor( 255, 255, 255 );
		Bg = bg ?? new WireColor( 0, 0, 0 );
		CharsPerLine = (int)Lua.Min( Lua.Max( Math.Ceiling( chrPerLine ), 1 ), 15 );
		TextJust = textJust;
		VAlign = valign;
		Font = font.Length > 32 ? font.Substring( 0, 32 ) : font;
		TriggerInput( "String", defaultText, null );
		SendConfig();
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "String" )
		{
			var s = (string)value;
			Text = s.Length > 1024 ? s.Substring( 0, 1024 ) : s;
			doSendText = true;
		}
		else if ( name == "Font" )
		{
			var s = (string)value;
			Font = s.Length > 32 ? s.Substring( 0, 32 ) : s;
			doSendConfig = true;
		}
		else if ( name == "FGColor" ) { Fg = ColorOf( (Vec3)value ); doSendConfig = true; }
		else if ( name == "BGColor" ) { Bg = ColorOf( (Vec3)value ); doSendConfig = true; }
	}

	void SendText()
	{
		doSendText = false;
		Sent.Add( new( false, Text.Replace( "<br>", "\n" ), 0, 0, 0, Fg, Bg, Font ) );
	}

	void SendConfig()
	{
		var ply = GetPlayer();
		if ( ply is not { IsValid: true } ) return;

		doSendConfig = false;
		// WireLib.CheckFont asks the player's client whether the font exists; every font is assumed available here.
		Sent.Add( new( true, "", CharsPerLine, TextJust, VAlign, Fg, Bg, Font ) );
	}

	public override bool Think()
	{
		if ( doSendConfig ) SendConfig();
		if ( doSendText ) SendText();
		return false;
	}

	/// <summary>ENT:Retransmit(ply): sends text and config again, e.g. to a newly arrived player.</summary>
	public void Retransmit()
	{
		SendText();
		SendConfig();
	}

	public override Dictionary<string, object> Settings => new()
	{
		["text"] = Text, ["chrPerLine"] = (double)CharsPerLine, ["textJust"] = (double)TextJust, ["valign"] = (double)VAlign, ["tfont"] = Font,
		["fgr"] = Fg.R, ["fgg"] = Fg.G, ["fgb"] = Fg.B, ["bgr"] = Bg.R, ["bgg"] = Bg.G, ["bgb"] = Bg.B,
	};
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Str( s, "text", "" ), Num( s, "chrPerLine", 10 ), (int)Num( s, "textJust", 1 ), (int)Num( s, "valign", 0 ), Str( s, "tfont", "Arial" ),
			new WireColor( Num( s, "fgr", 255 ), Num( s, "fgg", 255 ), Num( s, "fgb", 255 ) ),
			new WireColor( Num( s, "bgr", 0 ), Num( s, "bgg", 0 ), Num( s, "bgb", 0 ) ) );
}
