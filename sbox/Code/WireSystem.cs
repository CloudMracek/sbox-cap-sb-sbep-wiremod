using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.E2.Lib;

namespace Wire.Sbox;

/// <summary>
/// Owns the scene's <see cref="WireWorld"/> and drives its clock from the fixed update, host only.
/// Gates and devices live in the world; their GameObjects only carry a <see cref="WireEntity"/>.
///
/// It also feeds the GMod hooks E2's entity.lua listens to (<see cref="EntityLib"/>'s entry points):
/// - OnEntityCreated: the gamemode's ISpawnEvents.OnPostSpawn (objects spawned by players).
/// - EntityRemoved: polled; destroyed objects wire has seen (see <see cref="SboxGameWorld.Reap"/>).
/// - PlayerEnteredVehicle / PlayerLeaveVehicle: IControlEvents (seats, and props driven with the drive tool).
/// - PhysgunPickup / PhysgunDrop: polled from each Physgun's grab state.
/// - OnPlayerPhysicsPickup / OnPlayerPhysicsDrop: polled from PlayerCarry.Held. S&amp;box gives no
///   "thrown" flag, so drops always report not thrown.
/// - GravGunOnPickedUp / GravGunOnDropped: there is no gravity gun in the Sandbox gamemode, so never called.
///
/// And the ones player.lua listens to (<see cref="PlayerLib"/>'s entry points):
/// - PlayerInitialSpawn: a connection's first IPlayerEvents.OnPlayerSpawned (IConnectionEvents.OnPlayerJoined comes
///   before the player object exists). The client's "wire_expression2_friend_status" is sent then too, empty: S&amp;box
///   does not tell the server who a client's Steam friends are.
/// - PlayerSpawn: every OnPlayerSpawned. Players are new objects each life, so per-player records follow the object.
/// - PlayerDeath: OnPlayerDied; S&amp;box gives only the attacker, which is also passed as the inflictor.
/// - PlayerDisconnected: IConnectionEvents.OnPlayerLeft, with the connection's last player object.
/// - PlayerBindDown / PlayerBindUp: polled from each connection's input actions, mapped to the GMod bind and button
///   code of the default key for it. S&amp;box sends actions, not raw keys, so unbound keys never fire.
/// - SetupMove: every tick per player, from the controller's wish velocity, eye angles and run speed; the mouse
///   deltas are not sent to the server, so they read 0.
/// - PlayerUse: S&amp;box's IPressable presses are not broadcast, so this only runs from E2's own canUse.
/// - PlayerChangedTeam: S&amp;box has no teams, so never called.
/// - A chip's Use (runOnUse / chipUsed): PlayerLib.ChipUse; the addon has no pressable E2 chip entity yet.
///
/// And weapon.lua's (<see cref="WeaponLib"/>'s entry points), both polled every tick: the gamemode's
/// IPlayerEvents pickup / switch events are cancellable "about to" events, so they cannot tell a done equip
/// or switch from a vetoed one.
/// - WeaponEquip: a weapon newly seen in a player's inventory or in a CombatNpc's hands (or with a new owner).
/// - PlayerSwitchWeapon: a player's active weapon changed since the last tick (NULL for none), including the
///   first weapon drawn after spawning.
/// </summary>
public sealed class WireSystem : GameObjectSystem<WireSystem>, Global.ISpawnEvents, Global.IControlEvents,
	Global.IPlayerEvents, Global.IConnectionEvents, Component.IDamageable.IEvents, IChatEvent
{
	public WireWorld World { get; } = new();
	readonly SboxGameWorld game;
	/// <summary>The scene as the game interfaces see it (host only).</summary>
	public SboxGameWorld Game => game;

	public WireSystem( Scene scene ) : base( scene )
	{
		World.Log = m => Log.Info( $"[wire] {m}" );
		World.OnError = ( n, m ) => Log.Warning( $"[wire] {n}: {m}" );
		// Entity, ranger, find and server gates see the scene through this (host only, like the gates).
		game = new SboxGameWorld( scene ) { Clock = () => World.CurTime };
		World.Game = game;
		World.SpawnDevice = ( c, p, a ) => ScriptedDevices.Stand( c, p, a );
		World.SpawnDeviceModel = ScriptedDevices.Stand;
		Listen( Stage.StartFixedUpdate, 20, Tick, "WireTick" );
	}

	bool gateSpawnerLoaded;

	void Tick()
	{
		if ( !Networking.IsHost ) return;
		if ( !gateSpawnerLoaded )
		{
			// lua/stargate/server/spawner.lua is loaded with the map: the gates of the map file spawn two seconds later
			gateSpawnerLoaded = true;
			Wire.Cap.Stargate.GateHost.For( World );
			Wire.Gmod.GmodWorld.For( World ).Enter();
			Wire.Gmod.StarGate.GateSpawner.Register();
		}
		PollHolds();
		PollPlayers();
		PollWeapons();
		foreach ( var dead in game.Reap() ) { World.Hooks.EntityRemoved( dead ); EntityLib.EntityRemoved( World, dead ); }
		// A GMod server runs every tick of interval engine.TickInterval() and catches up the ones a slow frame delayed, so CurTime keeps
		// pace with real time. S&box drops fixed updates when a frame is slow: one World.Tick per fixed update ran the server clock at 0.81x
		// of Time.Now (measured in a play session: 3.18 s over 3.94 s, 1710 s behind after the session), which stretched every server timer
		// (dial sequence, Close's 2.7 s, the event horizon's 4 s removal) against the client effects on Time.Now. The ticks a dropped fixed
		// update owed run here, at the fixed interval.
		var step = Time.Delta;
		var now = Time.Now;
		owed += lastNow < 0 ? step : System.Math.Max( step, now - lastNow );
		lastNow = now;
		owed = System.Math.Min( owed, MaxOwed );
		for ( int n = 0; owed >= step * 0.999 && n < MaxTicksPerUpdate; n++ )
		{
			World.TickInterval = step;
			World.Tick();
			owed -= step;
		}
	}

	double lastNow = -1, owed;
	const double MaxOwed = 1.0; // a frame stalled for longer than this loses the rest, like a server that cannot keep up
	const int MaxTicksPerUpdate = 10;

	// ---- polled holds ----

	readonly Dictionary<Component, (IGamePlayer Player, IGameEntity Ent)> physgunHolds = new();
	readonly Dictionary<Component, (IGamePlayer Player, IGameEntity Ent)> carryHolds = new();

	void PollHolds()
	{
		var guns = Scene.GetAll<Physgun>().Select( g => (Component)g ).ToList();
		Poll( physgunHolds, guns, c =>
		{
			var g = (Physgun)c;
			return (g.Owner?.GameObject, g._state.Active ? g._state.GameObject : null);
		}, EntityLib.PhysgunPickup, EntityLib.PhysgunDrop );

		var carries = Scene.GetAll<PlayerCarry>().Select( c => (Component)c ).ToList();
		Poll( carryHolds, carries, c =>
		{
			var pc = (PlayerCarry)c;
			return (pc.Player?.GameObject, pc.Held);
		}, EntityLib.OnPlayerPhysicsPickup, ( w, p, e ) => EntityLib.OnPlayerPhysicsDrop( w, p, e, false ) );
	}

	void Poll( Dictionary<Component, (IGamePlayer Player, IGameEntity Ent)> holds, List<Component> holders,
		System.Func<Component, (GameObject Player, GameObject Held)> read,
		System.Action<WireWorld, IGamePlayer, IGameEntity> pickup, System.Action<WireWorld, IGamePlayer, IGameEntity> drop )
	{
		var now = new Dictionary<Component, (IGamePlayer Player, IGameEntity Ent)>();
		foreach ( var h in holders )
		{
			if ( !h.IsValid() ) continue;
			var (pgo, held) = read( h );
			if ( game.Wrap( pgo ) is IGamePlayer ply && game.Wrap( held ) is { } ent ) now[h] = (ply, ent);
		}
		foreach ( var (h, old) in holds )
			if ( !now.TryGetValue( h, out var cur ) || cur.Ent != old.Ent ) drop( World, old.Player, old.Ent );
		foreach ( var (h, cur) in now )
			if ( !holds.TryGetValue( h, out var old ) || old.Ent != cur.Ent ) pickup( World, cur.Player, cur.Ent );
		holds.Clear();
		foreach ( var kv in now ) holds[kv.Key] = kv.Value;
	}

	// ---- players ----

	/// <summary>Input action to the GMod bind and the button code of its default key.</summary>
	static readonly (string Action, string Bind, int Button)[] Binds =
	{
		("Forward", "forward", 33), ("Backward", "back", 29), ("Left", "moveleft", 11), ("Right", "moveright", 14),
		("Jump", "jump", 65), ("Run", "speed", 79), ("Walk", "walk", 81), ("Duck", "duck", 83),
		("attack1", "attack", 107), ("attack2", "attack2", 108), ("Reload", "reload", 28), ("Use", "use", 15),
		("Flashlight", "impulse 100", 16), ("Noclip", "noclip", 32), ("Score", "showscores", 67),
		("SlotPrev", "invprev", 112), ("SlotNext", "invnext", 113),
	};

	/// <summary>The action to the IN_* bit of the usercmd (hook.Run("KeyPress", ply, key) of GMod passes the bit).</summary>
	static int InBit( string action ) => action switch
	{
		"attack1" => 1, "Jump" => 2, "Duck" => 4, "Forward" => 8, "Backward" => 16, "Use" => 32, "Left" => 512, "Right" => 1024,
		"attack2" => 2048, "Reload" => 8192, "Score" => 65536, "Run" => 131072, "Walk" => 262144, _ => 0,
	};

	readonly Dictionary<System.Guid, HashSet<string>> downActions = new();
	readonly Dictionary<System.Guid, IGamePlayer> lastPlayer = new();

	void PollPlayers()
	{
		foreach ( var p in Scene.GetAll<Player>() )
		{
			if ( !p.IsValid() || game.Wrap( p.GameObject ) is not IGamePlayer ply ) continue;
			var conn = p.Network.Owner;
			if ( conn != null )
			{
				if ( !downActions.TryGetValue( conn.Id, out var down ) ) downActions[conn.Id] = down = new();
				foreach ( var (action, bind, button) in Binds )
				{
					bool now = conn.Down( action );
					if ( InBit( action ) is var inBit and not 0 && now != down.Contains( action ) ) World.Hooks.Key( ply, inBit, now ); // KeyPress / KeyRelease
					if ( now && down.Add( action ) ) { PlayerLib.PlayerBindDown( World, ply, bind, button ); if ( bind != null ) World.Hooks.PlayerBind( ply, bind, true ); }
					else if ( !now && down.Remove( action ) ) { PlayerLib.PlayerBindUp( World, ply, bind, button ); if ( bind != null ) World.Hooks.PlayerBind( ply, bind, false ); }
				}
			}
			if ( p.Controller is { } c ) { var cmd = new GameUserCmd(); PlayerLib.SetupMove( World, ply, MoveData( c ), cmd ); World.Hooks.SetupMove( ply, cmd ); }
		}
	}

	// ---- weapons ----

	readonly Dictionary<GameObject, GameObject> weaponOwners = new();
	readonly Dictionary<GameObject, IGameEntity> activeWeapons = new();

	void PollWeapons()
	{
		var owners = new Dictionary<GameObject, GameObject>();
		var active = new Dictionary<GameObject, IGameEntity>();
		foreach ( var p in Scene.GetAll<Player>() )
		{
			if ( !p.IsValid() || game.Wrap( p.GameObject ) is not IGamePlayer ply ) continue;
			var inv = p.GameObject.GetComponentInChildren<PlayerInventory>( true );
			if ( inv == null ) continue;
			foreach ( var w in inv.Weapons )
				if ( w.IsValid() ) owners[w.GameObject] = p.GameObject;
			active[p.GameObject] = ply.GetActiveWeapon();
		}
		foreach ( var npc in Scene.GetAll<Sandbox.Npcs.CombatNpc.CombatNpc>() )
			if ( npc.IsValid() && npc.Weapon.IsValid() ) owners[npc.Weapon.GameObject] = npc.GameObject;

		foreach ( var (wgo, ogo) in owners )
		{
			if ( weaponOwners.TryGetValue( wgo, out var was ) && was == ogo ) continue;
			if ( game.Wrap( wgo ) is { } weapon ) WeaponLib.WeaponEquip( World, weapon, game.Wrap( ogo ) );
		}
		weaponOwners.Clear();
		foreach ( var kv in owners ) weaponOwners[kv.Key] = kv.Value;

		foreach ( var (pgo, cur) in active )
		{
			activeWeapons.TryGetValue( pgo, out var old );
			if ( old == cur ) continue;
			if ( game.Wrap( pgo ) is IGamePlayer ply ) WeaponLib.PlayerSwitchWeapon( World, ply, old, cur );
		}
		activeWeapons.Clear();
		foreach ( var kv in active ) activeWeapons[kv.Key] = kv.Value;
	}

	static GameMoveData MoveData( PlayerController c )
	{
		var rot = c.EyeAngles.WithPitch( 0 ).ToRotation();
		var wish = c.WishVelocity;
		return new GameMoveData
		{
			ForwardSpeed = Vector3.Dot( wish, rot.Forward ),
			SideSpeed = Vector3.Dot( wish, rot.Right ),
			UpSpeed = wish.z,
			MaxSpeed = c.RunSpeed,
			MoveAngles = SboxConvert.ToW( c.EyeAngles ),
		};
	}

	void Global.IPlayerEvents.OnPlayerSpawned( Player player )
	{
		if ( !Networking.IsHost || game.Wrap( player?.GameObject ) is not IGamePlayer ply ) return;
		var conn = player.Network.Owner;
		bool first = conn != null && !lastPlayer.ContainsKey( conn.Id );
		if ( conn != null ) lastPlayer[conn.Id] = ply;
		if ( first )
		{
			PlayerLib.FriendStatus( World, ply, "" );
			World.Hooks.PlayerInitialSpawn( ply );
			PlayerLib.PlayerInitialSpawn( World, ply );
		}
		PlayerLib.PlayerSpawn( World, ply );
	}

	void Global.IPlayerEvents.OnPlayerDied( Player player, PlayerDiedParams args )
	{
		if ( !Networking.IsHost || game.Wrap( player?.GameObject ) is not IGamePlayer ply ) return;
		var attacker = game.Wrap( args.Instigator );
		PlayerLib.PlayerDeath( World, ply, attacker, attacker );
	}

	void Global.IConnectionEvents.OnPlayerLeft( PlayerData playerData )
	{
		var conn = playerData?.Network.Owner;
		if ( !Networking.IsHost || conn == null ) return;
		downActions.Remove( conn.Id );
		var ply = game.Wrap( Player.FindForConnection( conn )?.GameObject ) as IGamePlayer;
		if ( lastPlayer.Remove( conn.Id, out var last ) ) ply ??= last;
		if ( ply != null ) { World.Hooks.PlayerDisconnected( ply ); PlayerLib.PlayerDisconnected( World, ply ); }
	}

	/// <summary>
	/// The platform chat is not interceptable: this only reports a message to the "chat" event and the runOnChat chips,
	/// so hideChat / modifyChat have no effect in S&amp;box (the returned replacement is dropped).
	/// </summary>
	void IChatEvent.OnChatMessage( ChatMessageEvent e )
	{
		if ( !Networking.IsHost || e.Sender is not { } sender ) return;
		if ( game.Wrap( Player.FindForConnection( sender )?.GameObject ) is IGamePlayer ply )
			{ World.Hooks.PlayerSay( ply, e.Message ?? "" ); ChatLib.PlayerSay( World, ply, e.Message ?? "", false ); }
	}

	/// <summary>PostEntityTakeDamage: the "entityDamage" event for players and NPCs that lost health.</summary>
	void Component.IDamageable.IEvents.OnDamaged( Component.IDamageable.DamageEvent e )
	{
		if ( !Networking.IsHost || game.Wrap( e.Victim ) is not { } victim ) return;
		var info = e.DamageInfo;
		var dmg = new GameDamage
		{
			Damage = info.Damage,
			MaxDamage = info.Damage,
			Position = SboxConvert.ToW( info.Position ),
			Attacker = game.Wrap( e.Instigator ),
			Inflictor = game.Wrap( info.Attacker ),
			Weapon = game.Wrap( info.Weapon ),
		};
		World.Hooks.PostEntityTakeDamage( victim, dmg );
		DamageLib.PostEntityTakeDamage( World, victim, dmg );
	}

	// ---- gamemode events ----

	void Global.ISpawnEvents.OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		if ( !Networking.IsHost || e.Objects == null ) return;
		// GMod turns a spawned prop 180 degrees so its front faces the player (ang.yaw + 180); the stock spawner places the front pointing away.
		if ( e.Spawner is PropSpawner ps && ps.Path != null && ps.Path.StartsWith( "gmod/" ) )
			foreach ( var go in e.Objects )
				if ( go.IsValid() ) go.WorldRotation = go.WorldRotation * Rotation.FromYaw( 180 );
		var seen = new HashSet<IGameEntity>();
		foreach ( var go in e.Objects )
			if ( game.Wrap( go ) is { } ent && seen.Add( ent ) ) EntityLib.EntityCreated( World, ent );
	}

	void Global.IControlEvents.OnControlStarted( ControlEvent e )
	{
		if ( Networking.IsHost && game.Wrap( e.Player?.GameObject ) is IGamePlayer ply && game.Wrap( e.Target ) is { } veh )
			{ World.Hooks.PlayerEnteredVehicle( ply, veh ); EntityLib.PlayerEnteredVehicle( World, ply, veh ); }
	}

	void Global.IControlEvents.OnControlStopped( ControlEvent e )
	{
		if ( Networking.IsHost && game.Wrap( e.Player?.GameObject ) is IGamePlayer ply && game.Wrap( e.Target ) is { } veh )
			{ World.Hooks.PlayerLeaveVehicle( ply, veh ); EntityLib.PlayerLeaveVehicle( World, ply, veh ); }
	}
}
