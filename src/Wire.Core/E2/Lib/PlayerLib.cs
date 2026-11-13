using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/player.lua: player information, keys, use, friends, prop protection checks, aim, join / leave / death /
/// spawn alerts and the player events, and the usercmd / movedata types.
/// <para>
/// The file locals (KeyAlert, spawnAlert / leaveAlert, DeathAlert / RespawnAlert, DeathList / RespawnList,
/// lastJoined / lastLeft, steamfriends) are server-global, kept per world in <see cref="WireWorld.Globals"/>; Lua's
/// pairs() over them runs in insertion order here. The GMod hooks are the public static entry points below
/// (PlayerBindDown / PlayerBindUp, PlayerInitialSpawn, PlayerDisconnected, PlayerDeath, PlayerSpawn, PlayerUse,
/// PlayerChangedTeam, SetupMove, the "wire_expression2_friend_status" command and a chip's Use), which the engine
/// layer calls where it has the signal. Client data (keys held, aim, the friend list a client reports) comes
/// through <see cref="IGamePlayer"/> and those entry points.
/// </para>
/// </summary>
public static class PlayerLib
{
	const string File = "entities/gmod_wire_expression2/core/player.lua:";

	/// <summary>
	/// player.lua picks its friends() / trusts() at load time: the CPPI versions when a prop protection with
	/// Player:CPPIGetFriends is installed, else friends() is always empty and trusts() only trusts oneself. Read by
	/// <see cref="E2Registry.CreateStandard()"/>; false as S&amp;box has no CPPI.
	/// </summary>
	public static bool CppiFriends = false;

	// ---- GMod enums ----

	public const int IN_ATTACK = 1, IN_JUMP = 2, IN_DUCK = 4, IN_FORWARD = 8, IN_BACK = 16, IN_USE = 32, IN_CANCEL = 64,
		IN_LEFT = 128, IN_RIGHT = 256, IN_MOVELEFT = 512, IN_MOVERIGHT = 1024, IN_ATTACK2 = 2048, IN_RUN = 4096,
		IN_RELOAD = 8192, IN_ALT1 = 16384, IN_ALT2 = 32768, IN_SCORE = 65536, IN_SPEED = 131072, IN_WALK = 262144,
		IN_ZOOM = 524288, IN_WEAPON1 = 1048576, IN_WEAPON2 = 2097152, IN_BULLRUSH = 4194304, IN_GRENADE1 = 8388608,
		IN_GRENADE2 = 16777216;
	const int InEnumCount = 25;

	/// <summary>The KEY_* globals (BUTTON_CODE): name without the prefix to value.</summary>
	static readonly Dictionary<string, int> KeyEnums = BuildKeyEnums();
	/// <summary>The MOUSE_* globals.</summary>
	static readonly Dictionary<string, int> MouseEnums = new()
	{
		["MOUSE_FIRST"] = 107, ["MOUSE_LEFT"] = 107, ["MOUSE_RIGHT"] = 108, ["MOUSE_MIDDLE"] = 109, ["MOUSE_4"] = 110,
		["MOUSE_5"] = 111, ["MOUSE_WHEEL_UP"] = 112, ["MOUSE_WHEEL_DOWN"] = 113, ["MOUSE_LAST"] = 113, ["MOUSE_COUNT"] = 7,
	};

	static Dictionary<string, int> BuildKeyEnums()
	{
		var d = new Dictionary<string, int>();
		var names = new List<string> { "NONE" };
		for ( char c = '0'; c <= '9'; c++ ) names.Add( c.ToString() );
		for ( char c = 'A'; c <= 'Z'; c++ ) names.Add( c.ToString() );
		for ( int i = 0; i <= 9; i++ ) names.Add( "PAD_" + i );
		names.AddRange( new[] { "PAD_DIVIDE", "PAD_MULTIPLY", "PAD_MINUS", "PAD_PLUS", "PAD_ENTER", "PAD_DECIMAL", "LBRACKET",
			"RBRACKET", "SEMICOLON", "APOSTROPHE", "BACKQUOTE", "COMMA", "PERIOD", "SLASH", "BACKSLASH", "MINUS", "EQUAL",
			"ENTER", "SPACE", "BACKSPACE", "TAB", "CAPSLOCK", "NUMLOCK", "ESCAPE", "SCROLLLOCK", "INSERT", "DELETE", "HOME",
			"END", "PAGEUP", "PAGEDOWN", "BREAK", "LSHIFT", "RSHIFT", "LALT", "RALT", "LCONTROL", "RCONTROL", "LWIN", "RWIN",
			"APP", "UP", "LEFT", "DOWN", "RIGHT" } );
		for ( int i = 1; i <= 12; i++ ) names.Add( "F" + i );
		names.AddRange( new[] { "CAPSLOCKTOGGLE", "NUMLOCKTOGGLE", "SCROLLLOCKTOGGLE" } );
		for ( int i = 0; i < names.Count; i++ ) d["KEY_" + names[i]] = i; // KEY_NONE 0 .. KEY_SCROLLLOCKTOGGLE 106
		d["KEY_FIRST"] = 0;
		d["KEY_LAST"] = 106;
		d["KEY_COUNT"] = 107;
		// the joystick / Xbox buttons (JOYSTICK_FIRST 114)
		string[] xbuttons = { "A", "B", "X", "Y", "LEFT_SHOULDER", "RIGHT_SHOULDER", "BACK", "START", "STICK1", "STICK2" };
		for ( int i = 0; i < xbuttons.Length; i++ ) d["KEY_XBUTTON_" + xbuttons[i]] = 114 + i;
		d["KEY_XBUTTON_UP"] = 146; d["KEY_XBUTTON_RIGHT"] = 147; d["KEY_XBUTTON_DOWN"] = 148; d["KEY_XBUTTON_LEFT"] = 149;
		d["KEY_XSTICK1_RIGHT"] = 150; d["KEY_XSTICK1_LEFT"] = 151; d["KEY_XSTICK1_DOWN"] = 152; d["KEY_XSTICK1_UP"] = 153;
		d["KEY_XBUTTON_LTRIGGER"] = 154; d["KEY_XBUTTON_RTRIGGER"] = 155;
		d["KEY_XSTICK2_RIGHT"] = 156; d["KEY_XSTICK2_LEFT"] = 157; d["KEY_XSTICK2_DOWN"] = 158; d["KEY_XSTICK2_UP"] = 159;
		return d;
	}

	/// <summary>
	/// keys_lookup: button code to the lowercased KEY_ name, then the mouse buttons. Where two KEY_ globals share a value
	/// (KEY_NONE / KEY_FIRST, KEY_SCROLLLOCKTOGGLE / KEY_LAST) GMod's pairs order decides; the named key is kept here.
	/// </summary>
	static readonly Dictionary<int, string> KeysLookup = BuildKeysLookup();

	static Dictionary<int, string> BuildKeysLookup()
	{
		var d = new Dictionary<int, string>();
		foreach ( var (name, v) in KeyEnums )
		{
			if ( name is "KEY_FIRST" or "KEY_LAST" ) continue;
			d[v] = Lua.Lower( name.Substring( 4 ) );
		}
		d[107] = "mouse_left"; d[108] = "mouse_right"; d[109] = "mouse_middle"; d[110] = "mouse_4"; d[111] = "mouse_5";
		d[112] = "mouse_wheel_up"; d[113] = "mouse_wheel_down";
		return d;
	}

	/// <summary>number_of_keys: the KEY_ and IN_ globals, the 7 mouse buttons and 3 more for flashlight / weapon binds.</summary>
	public static readonly int NumberOfKeys = KeyEnums.Count + InEnumCount + 7 + 3;

	/// <summary>The lowercased name of a button code (keys_lookup[button]); null (nil) for an unknown code.</summary>
	public static string? KeyName( int button ) => KeysLookup.TryGetValue( button, out var n ) ? n : null;

	// ---- per-world state ----

	sealed class KeyEvent
	{
		public IGamePlayer RunByKey = null!;
		public bool KeyWasReleased;
		public string PressedKey = "", PressedBind = "";
	}

	sealed class DeathEntry
	{
		public double Timestamp;
		public IGameEntity? Victim, Inflictor, Attacker;
	}

	sealed class SpawnEntry
	{
		public double Timestamp;
		public IGameEntity? Ply;
	}

	sealed class Store
	{
		/// <summary>KeyAlert[chip][SteamID] = true (null here) or the set of keys / binds.</summary>
		public readonly List<E2Chip> KeyChips = new();
		public readonly Dictionary<E2Chip, Dictionary<string, HashSet<string>?>> KeyAlert = new();
		public readonly List<E2Chip> SpawnAlert = new(), LeaveAlert = new(), DeathAlert = new(), RespawnAlert = new();
		public IGameEntity? LastJoined, LastLeft;
		public readonly Dictionary<IGameEntity, DeathEntry> DeathList = new();
		public DeathEntry DeathLast = new();
		public readonly Dictionary<IGameEntity, SpawnEntry> RespawnList = new();
		public SpawnEntry RespawnLast = new();
		/// <summary>steamfriends[ply] = { [Entity(n)] = true } (NULL a possible key).</summary>
		public readonly Dictionary<IGameEntity, List<IGameEntity?>> SteamFriends = new();
	}

	static readonly WireWorld FallbackWorld = new();

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "player", out var st ) ) w.Globals["player"] = st = new Store();
		return (Store)st;
	}

	static void Add( List<E2Chip> set, E2Chip chip ) { if ( !set.Contains( chip ) ) set.Add( chip ); }

	const string RunOnKeys = "runOnKeys", RunByUse = "runByUse", RunBySpawn = "runBySpawn", RunByLeave = "runByLeave",
		RunByDeath = "runByDeath", RunByRespawned = "runByRespawned";

	static WireEntityRef E( WireWorld w, IGameEntity? e ) => Ref( w.GameOrEmpty, e );

	/// <summary>`for e in pairs(alert)`: runs each valid chip with the flag set, dropping the invalid ones.</summary>
	static void RunAlert( List<E2Chip> alert, string flag )
	{
		foreach ( var chip in alert.ToArray() )
		{
			if ( !alert.Contains( chip ) ) continue;
			if ( !chip.IsValid ) { alert.Remove( chip ); continue; }
			if ( chip.Context == null ) continue;
			var data = chip.Context.Data;
			data[flag] = true;
			chip.Execute();
			data.Remove( flag );
		}
	}

	// ---- engine hooks ----

	/// <summary>
	/// hook "PlayerBindDown" (wireshared.lua runs it from PlayerButtonDown with the bind synced from the client, nil for a
	/// button without an interesting bind): the runOnKeys chips a tick later, then the "keyPressed" event.
	/// </summary>
	public static void PlayerBindDown( WireWorld w, IGamePlayer ply, string? binding, int button )
	{
		TriggerKey( w, ply, binding, button, true );
		TriggerEvent( w, "keyPressed", new object?[] { E( w, ply ), KeyName( button ), 1.0, binding ?? "" } );
	}

	/// <summary>hook "PlayerBindUp": as <see cref="PlayerBindDown"/>, Down 0.</summary>
	public static void PlayerBindUp( WireWorld w, IGamePlayer ply, string? binding, int button )
	{
		TriggerKey( w, ply, binding, button, false );
		TriggerEvent( w, "keyPressed", new object?[] { E( w, ply ), KeyName( button ), 0.0, binding ?? "" } );
	}

	static void TriggerKey( WireWorld w, IGamePlayer ply, string? bind, int key, bool state )
	{
		// delayed a tick so ply:keyPressed(str) sees the key in old E2s
		w.Timers.Simple( 0, () =>
		{
			if ( !ply.IsValid ) return;
			UpdateKeys( w, ply, bind, key, state );
		} );
	}

	static void UpdateKeys( WireWorld w, IGamePlayer ply, string? bind, int key, bool state )
	{
		var uid = ply.SteamID();
		var st = StoreOf( w );
		if ( st.KeyChips.Count == 0 ) return;

		var keystate = new KeyEvent { RunByKey = ply, KeyWasReleased = !state, PressedKey = KeyName( key ) ?? "", PressedBind = bind ?? "" };
		foreach ( var chip in st.KeyChips.ToArray() )
		{
			if ( !st.KeyAlert.TryGetValue( chip, out var plys ) ) continue;
			if ( chip.IsValid )
			{
				if ( !plys.TryGetValue( uid, out var filter ) ) continue;
				if ( filter == null || filter.Contains( keystate.PressedKey ) || filter.Contains( keystate.PressedBind ) )
				{
					if ( chip.Context == null ) continue;
					chip.Context.Data[RunOnKeys] = keystate;
					chip.Execute();
					chip.Context?.Data.Remove( RunOnKeys );
				}
			}
			else
			{
				st.KeyAlert.Remove( chip );
				st.KeyChips.Remove( chip );
			}
		}
	}

	/// <summary>A player used the chip (GMod calls ENT:Use with SIMPLE_USE once per press): the chip's Use function, if any.</summary>
	public static void ChipUse( E2Chip chip, IGameEntity? activator ) => chip.Use?.Invoke( activator );

	/// <summary>
	/// The "wire_expression2_friend_status" console command a client runs when a player entity is created: the
	/// comma-separated entity indexes of its Steam friends on the server. A part that is not a number drops the
	/// whole command.
	/// </summary>
	public static void FriendStatus( WireWorld w, IGamePlayer ply, string? arg )
	{
		if ( arg == null ) return; // args[1]:gmatch on nil: the command errors out
		var game = w.GameOrEmpty;
		var friends = new List<IGameEntity?>();
		foreach ( var part in arg.Split( ',' ) )
		{
			if ( part.Length == 0 ) continue;
			var n = Lua.ToNumber( part );
			if ( n == null ) return;
			int idx = Lua.ToInt( n.Value );
			var ent = idx == 0 ? WorldEntity( game ) : game.GetEntity( idx );
			if ( !friends.Contains( ent ) ) friends.Add( ent );
		}
		StoreOf( w ).SteamFriends[ply] = friends;
	}

	/// <summary>
	/// hook "PlayerInitialSpawn": lastJoined, the "playerConnected" event, then the runOnPlayerConnect chips.
	/// </summary>
	public static void PlayerInitialSpawn( WireWorld w, IGamePlayer ply )
	{
		var st = StoreOf( w );
		st.LastJoined = ply;
		TriggerEvent( w, "playerConnected", new object?[] { E( w, ply ) } );
		RunAlert( st.SpawnAlert, RunBySpawn );
	}

	/// <summary>
	/// hook "PlayerDisconnected": lastLeft, the "playerDisconnected" event and the runOnPlayerDisconnect chips; then the
	/// player's Steam friend entries and death / respawn records (WireLib.RegisterPlayerTable) are dropped.
	/// </summary>
	public static void PlayerDisconnected( WireWorld w, IGamePlayer ply )
	{
		var st = StoreOf( w );
		st.LastLeft = ply;
		TriggerEvent( w, "playerDisconnected", new object?[] { E( w, ply ) } );
		RunAlert( st.LeaveAlert, RunByLeave );

		foreach ( var friends in st.SteamFriends.Values ) friends.Remove( ply );
		st.SteamFriends.Remove( ply );
		st.DeathList.Remove( ply );
		st.RespawnList.Remove( ply );
	}

	/// <summary>hook "PlayerDeath": records the death, the "playerDeath" event, then the runOnDeath chips.</summary>
	public static void PlayerDeath( WireWorld w, IGamePlayer victim, IGameEntity? inflictor, IGameEntity? attacker )
	{
		var st = StoreOf( w );
		var entry = new DeathEntry { Inflictor = inflictor, Timestamp = w.CurTime, Attacker = attacker, Victim = victim };
		st.DeathList[victim] = entry;
		st.DeathLast = entry;
		TriggerEvent( w, "playerDeath", new object?[] { E( w, victim ), E( w, inflictor ), E( w, attacker ) } );
		RunAlert( st.DeathAlert, RunByDeath );
	}

	/// <summary>hook "PlayerSpawn": records the spawn, the "playerSpawn" event, then the runOnSpawn chips.</summary>
	public static void PlayerSpawn( WireWorld w, IGamePlayer ply )
	{
		var st = StoreOf( w );
		var entry = new SpawnEntry { Timestamp = w.CurTime, Ply = ply };
		st.RespawnList[ply] = entry;
		st.RespawnLast = entry;
		TriggerEvent( w, "playerSpawn", new object?[] { E( w, ply ) } );
		RunAlert( st.RespawnAlert, RunByRespawned );
	}

	/// <summary>hook "PlayerUse": the "playerUse" event, unless use was already held in the previous command.</summary>
	public static void PlayerUse( WireWorld w, IGamePlayer ply, IGameEntity? ent )
	{
		if ( !ply.KeyDownLast( IN_USE ) )
			TriggerEvent( w, "playerUse", new object?[] { E( w, ply ), E( w, ent ) } );
	}

	/// <summary>hook "PlayerChangedTeam": the "playerChangedTeam" event.</summary>
	public static void PlayerChangedTeam( WireWorld w, IGamePlayer ply, int oldTeam, int newTeam )
		=> TriggerEvent( w, "playerChangedTeam", new object?[] { E( w, ply ), (double)oldTeam, (double)newTeam } );

	/// <summary>hook "SetupMove": the "playerMove" event.</summary>
	public static void SetupMove( WireWorld w, IGamePlayer ply, GameMoveData mv, GameUserCmd cmd )
		=> TriggerEvent( w, "playerMove", new object?[] { E( w, ply ), mv, cmd } );

	// ---- bones (bone.lua's E2Lib.getBone) ----

	static readonly ConditionalWeakTable<IGameEntity, Dictionary<int, IGamePhysics>> EntityToBone = new();

	/// <summary>E2Lib.getBone(entity, index): the entity's index-th physics object, one value per bone; null (nil) for none / invalid.</summary>
	public static IGamePhysics? GetBone( IGameEntity entity, int index )
	{
		var bones = EntityToBone.GetValue( entity, _ => new() );
		if ( !bones.TryGetValue( index, out var bone ) )
		{
			bone = entity.GetPhysicsObjectNum( index );
			if ( bone == null ) return null;
			bones[index] = bone;
		}
		return bone.IsValid ? bone : null;
	}

	// ---- e2functions ----

	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;
	static double B( bool b ) => b ? 1.0 : 0.0;
	static Exception LuaErr( int line, string msg ) => new E2InternalException( File + line + ": " + msg );
	static IGamePlayer Pl( IGameEntity e ) => e as IGamePlayer ?? throw new E2InternalException( File + " the entity says it is a player but has no player methods" );

	/// <summary>`if not IsValid(this) then throw "Invalid entity!"; if not this:IsPlayer() then throw wrong; return fn(this)`.</summary>
	static E2Fn PF<T>( T def, string wrong, Func<E2Context, IGamePlayer, object?[], T> fn )
		=> ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", def );
			if ( !e!.IsPlayer() ) return s.Throw( wrong, def );
			return fn( s, Pl( e ), a );
		};

	/// <summary>`(IsValid(this) and this:IsPlayer() and this:KeyDown(key)) and 1 or 0`.</summary>
	static E2Fn KeyF( int key )
		=> ( s, a, t ) => B( Resolve( a[0] ) is IGamePlayer p && Valid( p ) && p.IsPlayer() && p.KeyDown( key ) );

	/// <summary>A team index as GMod's tables see it: only an integral number names a team.</summary>
	internal static bool TeamIndex( double n, out int index )
	{
		index = Lua.ToInt( n );
		return index != int.MinValue && index == n;
	}

	internal static List<IGamePlayer> TeamPlayers( E2Context s, double n )
	{
		var ret = new List<IGamePlayer>();
		if ( !TeamIndex( n, out int index ) ) return ret;
		foreach ( var p in Game( s ).GetAllPlayers() ) if ( p.Team() == index ) ret.Add( p );
		return ret;
	}

	static List<object?> Refs( E2Context s, IEnumerable<IGameEntity?> ents )
	{
		var ret = new List<object?>();
		foreach ( var e in ents ) ret.Add( Ref( s, e ) );
		return ret;
	}

	static E2Chip Chip( E2Context s, int line, string msg ) => s.Entity ?? throw LuaErr( line, msg );

	static void ToggleRunOnKeys( E2Context s, object? plyv, double on, List<object?>? filter )
	{
		var ply = plyv is WireEntityRef ? Resolve( plyv ) : null;
		if ( !Valid( ply ) || !ply!.IsPlayer() ) { s.Throw<object?>( "Invalid player for runOnKeys!", null ); return; }

		var st = StoreOf( World( s ) );
		var ent = s.Entity;
		var uid = Pl( ply ).SteamID();

		if ( on != 0 )
		{
			if ( ent == null ) throw LuaErr( 384, "table index is nil" );
			if ( !st.KeyAlert.ContainsKey( ent ) ) { st.KeyAlert[ent] = new(); st.KeyChips.Add( ent ); }

			HashSet<string>? set = null; // true: every key
			if ( filter != null && filter.Count > 0 )
			{
				// invert the filter (only strings can ever match a key or bind)
				set = new HashSet<string>();
				int n = Math.Min( NumberOfKeys, filter.Count );
				for ( int i = 0; i < n; i++ ) if ( filter[i] is string str ) set.Add( str );
			}
			st.KeyAlert[ent][uid] = set;
		}
		else if ( ent != null && st.KeyAlert.TryGetValue( ent, out var plys ) )
		{
			plys.Remove( uid );
			if ( plys.Count == 0 ) { st.KeyAlert.Remove( ent ); st.KeyChips.Remove( ent ); }
		}
	}

	static T? DeathEntryOf<T>( E2Context s, object? plyv, Func<DeathEntry, T> key ) where T : class
	{
		var ply = Resolve( plyv );
		if ( !Valid( ply ) ) return s.Throw<T?>( "Invalid player!", null );
		if ( !ply!.IsPlayer() ) return s.Throw<T?>( "Expected a Player, got Entity", null );
		return StoreOf( World( s ) ).DeathList.TryGetValue( ply, out var entry ) ? key( entry ) : null;
	}

	/// <summary>`if not IsValid(this) ...; if not IsValid(target) and target ~= game.GetWorld() then throw`: the target, or null after a throw.</summary>
	static bool CanCheck( E2Context s, object?[] a, out IGamePlayer ply, out IGameEntity target )
	{
		ply = null!; target = null!;
		var e = Resolve( a[0] );
		if ( !Valid( e ) ) { s.Throw( "Invalid entity!", 0.0 ); return false; }
		if ( !e!.IsPlayer() ) { s.Throw( "Expected a Player but got Entity", 0.0 ); return false; }
		var t = Resolve( a[1] );
		if ( !Valid( t ) && !(t != null && t.IsWorld()) ) { s.Throw( "Invalid target entity!", 0.0 ); return false; }
		ply = Pl( e );
		target = t!;
		return true;
	}

	static E2Fn CanF( Func<E2Context, IGamePlayer, IGameEntity, object?[], bool> fn )
		=> ( s, a, t ) => CanCheck( s, a, out var ply, out var target ) ? B( fn( s, ply, target, a ) ) : 0.0;

	static object? UserCmd( object? v, int line ) => v as GameUserCmd ?? throw LuaErr( line, "attempt to index local 'this' (a nil value)" );
	static GameMoveData MoveData( object? v, int line ) => v as GameMoveData ?? throw LuaErr( line, "attempt to index local 'this' (a nil value)" );

	public static void Register( E2Registry r ) => Register( r, CppiFriends );

	/// <param name="cppiFriends">Register the CPPI friends() / trusts() (see <see cref="CppiFriends"/>).</param>
	public static void Register( E2Registry r, bool cppiFriends )
	{
		r.RegisterType( "usercmd", "xuc", () => null, typeCheck: v => v is not GameUserCmd );
		r.RegisterType( "movedata", "xmv", () => null, typeCheck: v => v is not GameMoveData );

		r.RegisterCallback( "destruct", s =>
		{
			if ( s.Entity == null ) return null;
			var st = StoreOf( World( s ) );
			st.KeyAlert.Remove( s.Entity );
			st.KeyChips.Remove( s.Entity );
			st.SpawnAlert.Remove( s.Entity );
			st.LeaveAlert.Remove( s.Entity );
			st.DeathAlert.Remove( s.Entity );
			st.RespawnAlert.Remove( s.Entity );
			return null;
		} );

		const string NotPlayer = "Expected a Player but got an Entity!", NotPlayerE = "Expected a Player but got Entity",
			NotPlayerC = "Expected a Player, got Entity!", NotPlayerCE = "Expected a Player, got Entity";

		r.SetCost( 5 ); // temporary

		r.Def( "string entity:getUserGroup()", PF( "", NotPlayer, ( s, p, a ) => p.GetUserGroup() ) );
		r.Def( "number entity:isAdmin()", PF( 0.0, NotPlayer, ( s, p, a ) => B( p.IsAdmin() ) ) );
		r.Def( "number entity:isSuperAdmin()", PF( 0.0, NotPlayer, ( s, p, a ) => B( p.IsSuperAdmin() ) ) );

		r.SetCost( 8 );

		r.Def( "vector entity:shootPos()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", Vec3.Zero );
			if ( !e!.IsPlayer() && !e.IsNPC() ) return s.Throw( "Expected a Player or NPC in shootPos", Vec3.Zero );
			return e.GetShootPos();
		} );
		r.Def( "vector entity:eye()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", Vec3.Zero );
			return e!.IsPlayer() ? Pl( e ).GetAimVector() : e.GetForward();
		} );
		r.Def( "angle entity:eyeAngles()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", Ang.Zero );
			return e!.EyeAngles();
		} );
		r.Def( "angle entity:eyeAnglesVehicle()", PF( Ang.Zero, NotPlayer, ( s, p, a ) => p.LocalEyeAngles() ) );

		r.SetCost( 5 );

		r.Def( "string entity:steamID()", PF( "", NotPlayer, ( s, p, a ) => p.SteamID() ) );
		r.Def( "string entity:steamID64()", PF( "", NotPlayer, ( s, p, a ) => p.SteamID64() ) );
		r.Def( "number entity:accountID()", PF( -1.0, NotPlayer, ( s, p, a ) => p.AccountID() ) );
		r.Def( "number entity:userID()", PF( -1.0, NotPlayer, ( s, p, a ) => (double)p.UserID() ) );
		r.Def( "entity player(userID)", ( s, a, t ) => Ref( s, Game( s ).GetPlayerByUserID( Lua.ToInt( N( a[0] ) ) ) ) );
		r.Def( "number entity:armor()", PF( 0.0, "Expected a Player but got an entity!", ( s, p, a ) => p.Armor() ) );

		r.SetCost( 5 );

		r.Def( "number entity:isCrouch()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			return B( e!.IsPlayer() && Pl( e ).Crouching() );
		} );
		r.Def( "number entity:isFlashlightOn()", PF( 0.0, NotPlayerE, ( s, p, a ) => B( p.FlashlightIsOn() ) ) );
		r.Def( "number entity:isSpeaking()", PF( 0.0, NotPlayerE, ( s, p, a ) => B( p.IsSpeaking() ) ) );
		r.Def( "number entity:isBot()", PF( 0.0, NotPlayerE, ( s, p, a ) => B( p.IsBot() ) ) );

		r.Def( "number entity:frags()", PF( 0.0, NotPlayerE, ( s, p, a ) => p.Frags() ) );
		r.Def( "number entity:deaths()", PF( 0.0, NotPlayerE, ( s, p, a ) => p.Deaths() ) );

		r.Def( "number entity:team()", PF( 0.0, NotPlayerE, ( s, p, a ) => (double)p.Team() ) );
		r.Def( "string teamName(teamNum)", ( s, a, t ) => TeamIndex( N( a[0] ), out int i ) ? Game( s ).TeamGetName( i ) : "" );
		r.Def( "number teamScore(teamNum)", ( s, a, t ) => TeamIndex( N( a[0] ), out int i ) ? Game( s ).TeamGetScore( i ) : 0.0 );
		r.Def( "array teamMembers(teamNum)", ( s, a, t ) => Refs( s, TeamPlayers( s, N( a[0] ) ) ) );
		r.Def( "number teamMemberCount(teamNum)", ( s, a, t ) => (double)TeamPlayers( s, N( a[0] ) ).Count );
		r.Def( "number teamPlayers(teamNum) = e2function number teamMemberCount(teamNum)", ( s, a, t ) => (double)TeamPlayers( s, N( a[0] ) ).Count,
			"[deprecated = \"Use function teamMemberCount instead\"]" );
		r.Def( "number teamDeaths(teamNum)", ( s, a, t ) =>
		{
			double score = 0;
			foreach ( var p in TeamPlayers( s, N( a[0] ) ) ) score += p.Deaths();
			return score;
		} );
		r.Def( "number teamFrags(teamNum)", ( s, a, t ) =>
		{
			double score = 0;
			foreach ( var p in TeamPlayers( s, N( a[0] ) ) ) score += p.Frags();
			return score;
		} );
		r.Def( "vector teamColor(index)", ( s, a, t ) =>
		{
			var col = TeamIndex( N( a[0] ), out int i ) ? Game( s ).TeamGetColor( i ) : new WireColor( 255, 255, 100, 255 );
			return new Vec3( col.R, col.G, col.B );
		} );

		r.SetCost( 10 );

		r.Def( "array teams()", ( s, a, t ) =>
		{
			var idx = new List<int>( Game( s ).TeamGetAllTeams() );
			idx.Sort();
			var ret = new List<object?>();
			foreach ( var i in idx ) ret.Add( (double)i );
			return ret;
		} );

		r.SetCost( 2 );

		r.Def( "number entity:keyForward()", KeyF( IN_FORWARD ) );
		r.Def( "number entity:keyLeft()", KeyF( IN_MOVELEFT ) );
		r.Def( "number entity:keyBack()", KeyF( IN_BACK ) );
		r.Def( "number entity:keyRight()", KeyF( IN_MOVERIGHT ) );
		r.Def( "number entity:keyJump()", KeyF( IN_JUMP ) );
		r.Def( "number entity:keyAttack1()", KeyF( IN_ATTACK ) );
		r.Def( "number entity:keyAttack2()", KeyF( IN_ATTACK2 ) );
		r.Def( "number entity:keyUse()", KeyF( IN_USE ) );
		r.Def( "number entity:keyReload()", KeyF( IN_RELOAD ) );
		r.Def( "number entity:keyZoom()", KeyF( IN_ZOOM ) );
		r.Def( "number entity:keyWalk()", KeyF( IN_WALK ) );
		r.Def( "number entity:keySprint()", KeyF( IN_SPEED ) );
		r.Def( "number entity:keyDuck()", ( s, a, t ) =>
		{
			if ( Resolve( a[0] ) is not IGamePlayer p || !Valid( p ) || !p.IsPlayer() ) return 0.0;
			return p.KeyDown( IN_DUCK ) ? 1.0 : p.GetInfoNum( "gmod_vehicle_viewmode", 0 );
		} );
		r.Def( "number entity:keyLeftTurn()", KeyF( IN_LEFT ) );
		r.Def( "number entity:keyRightTurn()", KeyF( IN_RIGHT ) );

		r.Def( "number entity:keyPressed(string char)", ( s, a, t ) =>
		{
			if ( Resolve( a[0] ) is not IGamePlayer p || !Valid( p ) || !p.IsPlayer() ) return 0.0;
			var keystate = p.GetKeyState();
			if ( keystate != null )
			{
				var upper = Lua.Upper( S( a[1] ) );
				if ( KeyEnums.TryGetValue( "KEY_" + upper, out var key ) && keystate.Contains( key ) ) return 1.0;
				// string.match(upper, "^(MOUSE_.+)$")
				if ( upper.Length > 6 && upper.StartsWith( "MOUSE_", StringComparison.Ordinal ) && MouseEnums.TryGetValue( upper, out var mouse ) && keystate.Contains( mouse ) ) return 1.0;
			}
			return 0.0;
		} );

		r.SetCost( 20 );

		r.Def( "void runOnKeys(entity ply, on)", ( s, a, t ) => { ToggleRunOnKeys( s, a[0], N( a[1] ), null ); return null; } );
		r.Def( "void runOnKeys(entity ply, on, array filter)", ( s, a, t ) => { ToggleRunOnKeys( s, a[0], N( a[1] ), (List<object?>)a[2]! ); return null; } );
		r.Def( "void runOnKeys(array plys, on)", ( s, a, t ) =>
		{
			var plys = (List<object?>)a[0]!;
			for ( int i = 0; i < plys.Count; i++ ) ToggleRunOnKeys( s, plys[i], N( a[1] ), null );
			return null;
		} );
		r.Def( "void runOnKeys(array plys, on, array filter)", ( s, a, t ) =>
		{
			var plys = (List<object?>)a[0]!;
			for ( int i = 0; i < plys.Count; i++ ) ToggleRunOnKeys( s, plys[i], N( a[1] ), (List<object?>)a[2]! );
			return null;
		} );

		r.SetCost( 1 );

		const string KeyDep = "[nodiscard, deprecated = \"Use the keyPressed event instead\"]";
		r.Def( "entity keyClk()", ( s, a, t ) =>
			s.Data.TryGetValue( RunOnKeys, out var k ) && k is KeyEvent ke ? Ref( s, ke.RunByKey ) : WireEntityRef.Null, KeyDep );
		r.Def( "number keyClk(entity ply)", ( s, a, t ) =>
		{
			if ( !s.Data.TryGetValue( RunOnKeys, out var k ) || k is not KeyEvent ke ) return 0.0;
			var ply = Resolve( a[0] );
			if ( !Valid( ply ) ) return 0.0;
			if ( !ReferenceEquals( ply, ke.RunByKey ) ) return 0.0;
			return ke.KeyWasReleased ? -1.0 : 1.0;
		}, KeyDep );
		r.Def( "string keyClkPressed()", ( s, a, t ) => s.Data.TryGetValue( RunOnKeys, out var k ) && k is KeyEvent ke ? ke.PressedKey : "", KeyDep );
		r.Def( "string keyClkPressedBind()", ( s, a, t ) => s.Data.TryGetValue( RunOnKeys, out var k ) && k is KeyEvent ke ? ke.PressedBind : "", KeyDep );

		// Player, Key, UporDown, KeyBind
		r.RegisterEvent( "keyPressed", new[] { ("Player", "e"), ("Key", "s"), ("Down", "n"), ("KeyBind", "s") } );

		// Use Support --

		r.SetCost( 50 );
		r.Def( "void runOnUse(value)", ( s, a, t ) =>
		{
			if ( N( a[0] ) != 0 )
			{
				var chip = Chip( s, 478, "attempt to index field 'entity' (a nil value)" );
				chip.UseType = 3; // SIMPLE_USE
				chip.Use = activator =>
				{
					s.Data[RunByUse] = activator;
					chip.Execute();
					s.Data[RunByUse] = null; // NULL
				};
			}
			else Chip( s, 485, "attempt to index field 'entity' (a nil value)" ).Use = null;
			return null;
		}, "[nodiscard, deprecated = \"Use the chipUsed event instead\"]" );

		r.SetCost( 1 );
		r.Def( "entity useClk()", ( s, a, t ) => s.Data.TryGetValue( RunByUse, out var u ) ? Ref( s, u as IGameEntity ) : WireEntityRef.Null,
			"[nodiscard, deprecated = \"Use the chipUsed event instead\"]" );

		r.RegisterEvent( "chipUsed", new[] { ("Player", "e") }, s =>
		{
			var chip = Chip( s, 496, "attempt to index field 'entity' (a nil value)" );
			chip.UseType = 3; // SIMPLE_USE
			chip.Use = activator => chip.ExecuteEvent( "chipUsed", new object?[] { Ref( chip.World.GameOrEmpty, activator ) } );
		}, s => Chip( s, 501, "attempt to index field 'entity' (a nil value)" ).Use = null );

		r.Def( "number entity:isTyping()", PF( 0.0, NotPlayerE, ( s, p, a ) => B( p.IsTyping() ) ) );

		r.SetCost( 2 );

		if ( cppiFriends )
		{
			static bool Trusts( IGamePlayer ply, object? whom )
			{
				if ( ReferenceEquals( ply, whom ) ) return true;
				var friends = ply.CPPIGetFriends();
				if ( friends == null ) return false;
				foreach ( var friend in friends ) if ( ReferenceEquals( whom, friend ) ) return true;
				return false;
			}

			r.Def( "array entity:friends()", ( s, a, t ) =>
			{
				var e = Resolve( a[0] );
				if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
				if ( !e!.IsPlayer() ) return s.Throw( "Expected a Player but got Entity", new List<object?>() );
				var p = Pl( e );
				if ( !Trusts( p, s.Player ) ) return new List<object?>();
				var ret = p.CPPIGetFriends();
				if ( ret == null ) return new List<object?>();
				return Refs( s, ret );
			} );
			r.Def( "number entity:trusts(entity whom)", ( s, a, t ) =>
			{
				var e = Resolve( a[0] );
				if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
				if ( !e!.IsPlayer() ) return s.Throw( "Expected a Player but got Entity", 0.0 );
				var p = Pl( e );
				if ( !Trusts( p, s.Player ) ) return 0.0;
				return B( Trusts( p, Resolve( a[1] ) ) );
			} );
		}
		else
		{
			r.Def( "array entity:friends()", ( s, a, t ) => new List<object?>() );
			r.Def( "number entity:trusts(entity whom)", ( s, a, t ) => B( ReferenceEquals( Resolve( a[1] ), Resolve( a[0] ) ) ) );
		}

		r.Def( "number entity:canTool(entity target, string toolname)", CanF( ( s, p, e, a ) => Game( s ).CanTool( p, e, S( a[2] ) ) ) );
		r.Def( "number entity:canPhysgun(entity target)", CanF( ( s, p, e, a ) =>
		{
			// hook.Run("PhysgunPickup") also runs entity.lua's Exp2RunOnPhysgunPickup hook
			EntityLib.PhysgunPickup( World( s ), p, e );
			return Game( s ).CanPhysgun( p, e );
		} ) );
		r.Def( "number entity:canPickup(entity target)", CanF( ( s, p, e, a ) => Game( s ).CanPickup( p, e ) ) );
		r.Def( "number entity:canPunt(entity target)", CanF( ( s, p, e, a ) => Game( s ).CanPunt( p, e ) ) );
		r.Def( "number entity:canUse(entity target)", CanF( ( s, p, e, a ) =>
		{
			// hook.Run("PlayerUse") also runs this file's Exp2PlayerUse hook
			PlayerUse( World( s ), p, e );
			return Game( s ).CanUse( p, e );
		} ) );
		r.Def( "number entity:canDamage(entity target)", CanF( ( s, p, e, a ) => Game( s ).CanDamage( p, e ) ) );
		r.Def( "number entity:canDrive(entity target)", CanF( ( s, p, e, a ) => Game( s ).CanDrive( p, e ) ) );
		r.Def( "number entity:canProperty(entity target, string property)", CanF( ( s, p, e, a ) => Game( s ).CanProperty( p, e, S( a[2] ) ) ) );
		r.Def( "number entity:canEditVariable(entity target, string key, string val)", ( s, a, t ) =>
		{
			if ( !CanCheck( s, a, out var p, out var target ) ) return 0.0;
			var key = Lua.Lower( S( a[2] ) );
			string? edit = null;
			foreach ( var kv in target.GetEditingData() ) if ( kv.Key == key ) { edit = kv.Value; break; }
			if ( edit == null ) return s.Throw( "Property '" + key + "' does not exist on entity!", 0.0 );
			return B( Game( s ).CanEditVariable( target, p, key, S( a[3] ), edit ) );
		} );

		r.SetCost( 15 );

		r.Def( "array entity:steamFriends()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			if ( !e!.IsPlayer() ) return s.Throw( "Expected a Player but got Entity", new List<object?>() );
			if ( !ReferenceEquals( e, s.Player ) ) return new List<object?>();
			if ( !StoreOf( World( s ) ).SteamFriends.TryGetValue( e, out var friends ) )
				throw LuaErr( 668, "bad argument #1 to 'pairs' (table expected, got nil)" );
			return Refs( s, friends );
		} );
		r.Def( "number entity:isSteamFriend(entity friend)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			if ( !e!.IsPlayer() ) return s.Throw( "Expected a Player but got Entity", 0.0 );
			if ( !ReferenceEquals( e, s.Player ) ) return 0.0;
			if ( !StoreOf( World( s ) ).SteamFriends.TryGetValue( e, out var friends ) ) return 0.0;
			return B( friends.Contains( Resolve( a[1] ) ) );
		} );

		r.SetCost( 5 );

		r.Def( "number entity:ping()", PF( 0.0, NotPlayerC, ( s, p, a ) => p.Ping() ) );
		r.Def( "number entity:timeConnected()", PF( 0.0, NotPlayerC, ( s, p, a ) => p.TimeConnected() ) );
		r.Def( "entity entity:vehicle()", PF( WireEntityRef.Null, NotPlayerC, ( s, p, a ) => Ref( s, p.GetVehicle() ) ) );
		r.Def( "number entity:inVehicle()", PF( 0.0, NotPlayerC, ( s, p, a ) => B( p.InVehicle() ) ) );
		r.Def( "number entity:inNoclip()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			return B( e!.GetMoveType() == 8 ); // MOVETYPE_NOCLIP
		} );
		r.Def( "number entity:inGodMode()", PF( 0.0, NotPlayerC, ( s, p, a ) => B( p.HasGodMode() ) ) );

		r.SetCost( 10 );

		r.Def( "array players()", ( s, a, t ) => Refs( s, Game( s ).GetAllPlayers() ) );
		r.Def( "array playersAdmins()", ( s, a, t ) =>
		{
			var ret = new List<IGameEntity>();
			foreach ( var p in Game( s ).GetAllPlayers() ) if ( p.IsAdmin() ) ret.Add( p );
			return Refs( s, ret );
		} );
		r.Def( "array playersSuperAdmins()", ( s, a, t ) =>
		{
			var ret = new List<IGameEntity>();
			foreach ( var p in Game( s ).GetAllPlayers() ) if ( p.IsSuperAdmin() ) ret.Add( p );
			return Refs( s, ret );
		} );

		r.Def( "entity entity:aimEntity()", PF( WireEntityRef.Null, NotPlayerCE, ( s, p, a ) => Ref( s, p.GetEyeTraceNoCursor().Entity ) ) );
		r.Def( "vector entity:aimPos()", PF( Vec3.Zero, NotPlayerCE, ( s, p, a ) => p.GetEyeTraceNoCursor().HitPos ) );
		r.Def( "vector entity:aimNormal()", PF( Vec3.Zero, NotPlayerCE, ( s, p, a ) => p.GetEyeTraceNoCursor().HitNormal ) );
		r.Def( "bone entity:aimBone()", PF<object?>( null, NotPlayerCE, ( s, p, a ) =>
		{
			var trace = p.GetEyeTraceNoCursor();
			var ent = trace.Entity;
			if ( !Valid( ent ) ) return null;
			return GetBone( ent!, Lua.ToInt( trace.PhysicsBone ) );
		} ) );

		r.SetCost( 3 );

		const string ConnDep = "deprecated = \"Use the playerConnected event instead\"", LeaveDep = "deprecated = \"Use the playerDisconnected event instead\"";
		r.Def( "void runOnPlayerConnect(activate)", ( s, a, t ) =>
		{
			bool on = N( a[0] ) != 0;
			var chip = Chip( s, on ? 835 : 837, "table index is nil" );
			var alert = StoreOf( World( s ) ).SpawnAlert;
			if ( on ) Add( alert, chip ); else alert.Remove( chip );
			return null;
		}, "[" + ConnDep + "]" );
		r.Def( "number playerConnectClk()", ( s, a, t ) => B( s.Data.ContainsKey( RunBySpawn ) ), "[nodiscard, " + ConnDep + "]" );
		r.Def( "entity lastConnectedPlayer()", ( s, a, t ) => Ref( s, StoreOf( World( s ) ).LastJoined ), "[nodiscard, " + ConnDep + "]" );
		r.Def( "void runOnPlayerDisconnect(activate)", ( s, a, t ) =>
		{
			bool on = N( a[0] ) != 0;
			var chip = Chip( s, on ? 854 : 856, "table index is nil" );
			var alert = StoreOf( World( s ) ).LeaveAlert;
			if ( on ) Add( alert, chip ); else alert.Remove( chip );
			return null;
		}, "[" + LeaveDep + "]" );
		r.Def( "number playerDisconnectClk()", ( s, a, t ) => B( s.Data.ContainsKey( RunByLeave ) ), "[nodiscard, " + LeaveDep + "]" );
		r.Def( "entity lastDisconnectedPlayer()", ( s, a, t ) => Ref( s, StoreOf( World( s ) ).LastLeft ), "[nodiscard, " + LeaveDep + "]" );

		r.RegisterEvent( "playerConnected", new[] { ("Player", "e") } );
		r.RegisterEvent( "playerDisconnected", new[] { ("Player", "e") } );

		// Death+Respawns by Vurv

		r.SetCost( 5 );

		const string DeathDep = "deprecated = \"Use the playerDeath event instead\"", SpawnDep = "deprecated = \"Use the playerSpawn event instead\"";
		r.Def( "void runOnDeath(number active)", ( s, a, t ) =>
		{
			var chip = Chip( s, 940, "table index is nil" );
			var alert = StoreOf( World( s ) ).DeathAlert;
			if ( N( a[0] ) != 0 ) Add( alert, chip ); else alert.Remove( chip );
			return null;
		}, "[" + DeathDep + "]" );
		r.Def( "number deathClk()", ( s, a, t ) => B( s.Data.ContainsKey( RunByDeath ) ), "[nodiscard, " + DeathDep + "]" );
		r.Def( "number lastDeathTime()", ( s, a, t ) => StoreOf( World( s ) ).DeathLast.Timestamp, "[nodiscard, " + DeathDep + "]" );
		r.Def( "number lastDeathTime(entity ply) -- When the player provided last died.", ( s, a, t ) =>
			DeathEntryOf<object>( s, a[0], e => e.Timestamp ) is double d ? d : 0.0, "[nodiscard, " + DeathDep + "]" );
		r.Def( "entity lastDeathVictim()", ( s, a, t ) => Ref( s, StoreOf( World( s ) ).DeathLast.Victim ), "[nodiscard, " + DeathDep + "]" );
		r.Def( "entity lastDeathInflictor()", ( s, a, t ) => Ref( s, StoreOf( World( s ) ).DeathLast.Inflictor ), "[nodiscard, " + DeathDep + "]" );
		r.Def( "entity lastDeathInflictor(entity ply)", ( s, a, t ) => Ref( s, DeathEntryOf( s, a[0], e => e.Inflictor ) ), "[nodiscard, " + DeathDep + "]" );
		r.Def( "entity lastDeathAttacker()", ( s, a, t ) => Ref( s, StoreOf( World( s ) ).DeathLast.Attacker ), "[nodiscard, " + DeathDep + "]" );
		r.Def( "entity lastDeathAttacker(entity ply)", ( s, a, t ) => Ref( s, DeathEntryOf( s, a[0], e => e.Attacker ) ), "[nodiscard, " + DeathDep + "]" );

		// Respawn Functions
		r.Def( "number spawnClk()", ( s, a, t ) => B( s.Data.ContainsKey( RunByRespawned ) ), "[nodiscard, " + SpawnDep + "]" );
		r.Def( "void runOnSpawn(number activate) -- If 1, make the chip run on a player respawning. Not joining.", ( s, a, t ) =>
		{
			var chip = Chip( s, 1008, "table index is nil" );
			var alert = StoreOf( World( s ) ).RespawnAlert;
			if ( N( a[0] ) != 0 ) Add( alert, chip ); else alert.Remove( chip );
			return null;
		}, "[" + SpawnDep + "]" );
		r.Def( "number lastSpawnTime()", ( s, a, t ) => StoreOf( World( s ) ).RespawnLast.Timestamp, "[nodiscard, " + SpawnDep + "]" );
		r.Def( "number lastSpawnTime(entity ply)", ( s, a, t ) =>
		{
			var ply = Resolve( a[0] );
			if ( !Valid( ply ) ) return s.Throw<object?>( "Invalid player!", null ) ?? 0.0;
			if ( !ply!.IsPlayer() ) return s.Throw<object?>( "Expected a Player, got Entity", null ) ?? 0.0;
			return StoreOf( World( s ) ).RespawnList.TryGetValue( ply, out var entry ) ? entry.Timestamp : 0.0;
		}, "[nodiscard, " + SpawnDep + "]" );
		r.Def( "entity lastSpawnedPlayer()", ( s, a, t ) => Ref( s, StoreOf( World( s ) ).RespawnLast.Ply ), "[nodiscard, " + SpawnDep + "]" );

		r.RegisterEvent( "playerSpawn", new[] { ("Player", "e") } );
		r.RegisterEvent( "playerDeath", new[] { ("Victim", "e"), ("Inflictor", "e"), ("Attacker", "e") } );
		r.RegisterEvent( "playerUse", new[] { ("Player", "e"), ("Entity", "e") } );
		r.RegisterEvent( "playerChangedTeam", new[] { ("Player", "e"), ("OldTeam", "n"), ("NewTeam", "n") } );

		r.SetCost( 1 );

		r.Def( "number usercmd:getMouseDeltaX()", ( s, a, t ) => ((GameUserCmd)UserCmd( a[0], 1063 )!).MouseX );
		r.Def( "number usercmd:getMouseDeltaY()", ( s, a, t ) => ((GameUserCmd)UserCmd( a[0], 1067 )!).MouseY );
		r.Def( "number usercmd:getForwardMove()", ( s, a, t ) => ((GameUserCmd)UserCmd( a[0], 1071 )!).ForwardMove );
		r.Def( "number usercmd:getSideMove()", ( s, a, t ) => ((GameUserCmd)UserCmd( a[0], 1075 )!).SideMove );
		r.Def( "number usercmd:getUpMove()", ( s, a, t ) => ((GameUserCmd)UserCmd( a[0], 1079 )!).UpMove );
		r.Def( "number movedata:getForwardSpeed()", ( s, a, t ) => MoveData( a[0], 1083 ).ForwardSpeed );
		r.Def( "number movedata:getSideSpeed()", ( s, a, t ) => MoveData( a[0], 1087 ).SideSpeed );
		r.Def( "number movedata:getUpSpeed()", ( s, a, t ) => MoveData( a[0], 1091 ).UpSpeed );
		r.Def( "number movedata:getMaxSpeed()", ( s, a, t ) => MoveData( a[0], 1095 ).MaxSpeed );
		r.Def( "angle movedata:getMoveAngles()", ( s, a, t ) => MoveData( a[0], 1099 ).MoveAngles );

		r.RegisterEvent( "playerMove", new[] { ("Player", "e"), ("MoveData", "xmv"), ("Command", "xuc") } );
	}
}
