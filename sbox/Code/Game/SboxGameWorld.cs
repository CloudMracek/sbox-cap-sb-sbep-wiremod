using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// The wire game world over an S&amp;box scene and the Sandbox gamemode (host only).
///
/// What counts as an "entity": a GameObject is mapped to the player that contains it, else to the
/// nearest object up its hierarchy with a Rigidbody, else to its root, so a collider child of a prop
/// is the prop. The map itself is not handed out (GMod's world entity is never IsValid either).
///
/// Approximations, as S&amp;box has no exact equivalent:
/// - FindInSphere / FindInBox use physics overlap queries, so only objects with colliders are found
///   (GMod's ents.FindIn* test every entity's bounds, including non-solid ones).
/// - HitWorld means a hit on something without a Rigidbody (static map geometry); HitSky, HitNoDraw,
///   HitTexture, MatType, PhysicsBone and the hitbox fields have no source and stay empty/0.
/// - CanTool / CanPhysgun: the Sandbox gamemode has no prop protection, so like GMod's sandbox without a
///   prop protection addon everything is allowed, except physgunning players, which follows the
///   gamemode's own "physgun players" permission.
/// - IsInWorld: S&amp;box has no world bounds test; every position is in the world.
/// - PointContents: no brush contents in S&amp;box; every point is CONTENTS_EMPTY (0).
/// - Teams: none in S&amp;box; everyone is TEAM_UNASSIGNED ("Unassigned").
/// - MaxVelocity: S&amp;box has no physics speed cap setting; GMod's default 4000 is used for clampForce.
/// - GetIPAddress: the host connection's address as reported by S&amp;box (not necessarily "ip:port").
/// - Weapon classes: the gamemode's weapons are scripted entities (.sent) in the "Weapon" spawn menu category;
///   each is named "weapon_" + its lowercase resource name (weapon_crowbar, weapon_mp5, ...), except the tool gun
///   ("gmod_tool") and the camera ("gmod_camera"). list.Get("Weapon") is that set.
/// - PlayerGiveSWEP: the Sandbox gamemode has no such hook; every listed weapon may be given.
/// - Ammo types: the BaseAmmoResource assets, named by resource name (e.g. "rifle", "shotgun"), not GMod's
///   "Pistol" / "SMG1" / ... names.
/// </summary>
public sealed partial class SboxGameWorld : IGameWorld
{
	public const int TeamUnassigned = 1001;

	readonly Scene scene;
	readonly Dictionary<GameObject, SboxEntity> byObject = new();
	readonly Dictionary<int, SboxEntity> byIndex = new();
	int nextIndex = 1;
	int pruneAt = 256;

	public SboxGameWorld( Scene scene ) => this.scene = scene;

	/// <summary>The wire clock (CurTime), for entity creation times. Set by WireSystem.</summary>
	internal Func<double> Clock = () => Time.Now;

	/// <summary>The GameObject that stands for the entity containing <paramref name="go"/>.</summary>
	static GameObject Canonical( GameObject go )
	{
		// A carried weapon is its own entity (GMod's weapon_* entities), not part of the player / NPC holding it
		var weapon = go.GetComponentInParent<BaseCombatWeapon>( true );
		if ( weapon != null ) return weapon.GameObject;
		var player = go.GetComponentInParent<Player>( true );
		if ( player != null ) return player.GameObject;
		var body = go.GetComponentInParent<Rigidbody>( true );
		return body != null ? body.GameObject : go.Root;
	}

	/// <summary>The entity for a GameObject (one instance per object), or null for none / destroyed.</summary>
	internal IGameEntity Wrap( GameObject go )
	{
		if ( !go.IsValid() ) return null;
		go = Canonical( go );
		// a static prop of a loaded map is not an entity in Source either (MapLoader)
		if ( !go.IsValid() || go.Components.Get<MapInstance>() != null || go.Components.Get<MapStaticProp>() != null ) return null;
		if ( byObject.TryGetValue( go, out var e ) ) return e;
		if ( byObject.Count >= pruneAt ) Prune();
		int index = nextIndex++;
		e = go.Components.Get<Player>() != null ? new SboxPlayer( this, go, index ) : new SboxEntity( this, go, index );
		byObject[go] = e;
		byIndex[index] = e;
		return e;
	}

	void Prune()
	{
		reaped.AddRange( Reap() );
		pruneAt = Math.Max( 256, byObject.Count * 2 );
	}

	readonly List<IGameEntity> reaped = new();

	/// <summary>
	/// The entities whose GameObjects have been destroyed since the last call, forgotten as they are returned.
	/// S&amp;box has no scene-wide "object destroyed" signal, so WireSystem polls this every tick; only objects
	/// wire has already seen are reported (an object no chip has referenced is never wrapped).
	/// </summary>
	internal List<IGameEntity> Reap()
	{
		var list = new List<IGameEntity>( reaped );
		reaped.Clear();
		foreach ( var dead in byObject.Where( kv => !kv.Key.IsValid() ).ToList() )
		{
			byObject.Remove( dead.Key );
			byIndex.Remove( dead.Value.EntIndex );
			list.Add( dead.Value );
		}
		return list;
	}

	static GameObject Of( IGameEntity e ) => (e as SboxEntity)?.Go;
	/// <summary>The connection that owns the player (null for a bot or a player of no machine).</summary>
	internal static Connection ConnectionOf( IGameEntity e ) => Of( e )?.Network.Owner;

	internal bool IsHeld( GameObject go )
		=> scene.GetAll<Physgun>().Any( p => p._state.Active && p._state.GameObject.IsValid() && Canonical( p._state.GameObject ) == go );

	// ---- entities ----

	/// <summary>Entity(index): only entities wire has already seen have an index (see SboxEntity.EntIndex).</summary>
	public IGameEntity GetEntity( int index ) => byIndex.TryGetValue( index, out var e ) && e.IsValid ? e : null;

	public IGameEntity EntityOf( WireNode node ) => Wrap( WireEntity.Of( node )?.GameObject );

	public IReadOnlyList<IGamePlayer> GetAllPlayers()
		=> scene.GetAll<Player>().Select( p => Wrap( p.GameObject ) as IGamePlayer ).Where( p => p != null ).ToList();

	public IReadOnlyList<IGameEntity> FindInSphere( Vec3 center, double radius )
		=> Distinct( scene.FindInPhysics( new Sphere( ToS( center ), (float)radius ) ) );

	public IReadOnlyList<IGameEntity> FindInBox( Vec3 mins, Vec3 maxs )
		=> Distinct( scene.FindInPhysics( new BBox( ToS( mins ), ToS( maxs ) ) ) );

	List<IGameEntity> Distinct( IEnumerable<GameObject> objects )
	{
		var list = new List<IGameEntity>();
		var seen = new HashSet<IGameEntity>();
		foreach ( var go in objects )
			if ( Wrap( go ) is { } e && seen.Add( e ) ) list.Add( e );
		return list;
	}

	/// <summary>The wire node of a gate/device object, so it comes back to E2 as that node.</summary>
	public WireNode NodeOf( IGameEntity entity ) => Of( entity ) is { } go && go.IsValid() ? go.GetComponent<WireEntity>()?.Node : null;

	/// <summary>ents.GetAll(): every object in the scene, as entities (so a prop's collider children are the prop).</summary>
	public IReadOnlyList<IGameEntity> GetAll() => Distinct( scene.GetAllObjects( true ) );

	// ---- traces ----

	public TraceResult TraceLine( TraceData data ) => Run( scene.Trace.Ray( ToS( data.Start ), ToS( data.EndPos ) ), data );

	public TraceResult TraceHull( TraceData data )
		=> Run( scene.Trace.Box( new BBox( ToS( data.Mins ), ToS( data.Maxs ) ), ToS( data.Start ), ToS( data.EndPos ) ), data );

	/// <summary>
	/// TraceEntity: the entity's collision box swept like a hull. GMod sweeps the physics shape and also checks the
	/// entity's own rotation; this is axis aligned in the world.
	/// </summary>
	public TraceResult TraceEntity( TraceData data, IGameEntity ent )
		=> TraceHull( new TraceData
		{
			Start = data.Start, EndPos = data.EndPos, Mins = ent.OBBMins(), Maxs = ent.OBBMaxs(), Filter = data.Filter,
			Whitelist = data.Whitelist, IgnoreWorld = data.IgnoreWorld, Mask = data.Mask,
		} );

	/// <summary>
	/// Runs the trace. S&amp;box has no CONTENTS masks: Mask 0 hits nothing, any other mask is the default solid trace
	/// (water is not a trace target). IgnoreWorld and Whitelist are done by re-running the trace behind each unwanted hit
	/// (up to 32 times), since the scene trace can only ignore objects, not keep a list.
	/// </summary>
	TraceResult Run( SceneTrace trace, TraceData data )
	{
		if ( data.Mask == 0 ) return TraceResult.Miss( data );
		var allowed = data.Whitelist ? new HashSet<IGameEntity>( data.Filter ?? new IGameEntity[0] ) : null;
		if ( data.Filter != null && !data.Whitelist )
			foreach ( var f in data.Filter )
				if ( Of( f ) is { } go && go.IsValid() ) trace = trace.IgnoreGameObjectHierarchy( go );
		SceneTraceResult r = default;
		bool unwanted = false;
		for ( int i = 0; i < 32; i++ )
		{
			r = trace.Run();
			if ( !r.Hit ) break;
			var hit = Wrap( r.GameObject );
			bool isWorld = hit == null || (hit as SboxEntity)!.Go.GetComponent<Rigidbody>() == null;
			unwanted = (data.IgnoreWorld && isWorld) || (allowed != null && (hit == null || !allowed.Contains( hit )));
			if ( !unwanted ) break;
			if ( !r.GameObject.IsValid() ) return TraceResult.Miss( data );
			trace = trace.IgnoreGameObjectHierarchy( r.GameObject );
		}
		if ( r.Hit && unwanted ) return TraceResult.Miss( data );
		var ent = r.Hit ? Wrap( r.GameObject ) : null;
		bool world = r.Hit && (ent == null || (ent as SboxEntity)!.Go.GetComponent<Rigidbody>() == null);
		var dir = data.EndPos - data.Start;
		double len = dir.Length;
		return new TraceResult
		{
			Entity = world ? null : ent,
			Fraction = r.Fraction,
			// S&box reports no exit fraction for a trace that starts solid.
			FractionLeftSolid = 0,
			Hit = r.Hit,
			HitNonWorld = r.Hit && !world,
			HitWorld = world,
			HitNormal = ToW( r.Normal ),
			HitPos = ToW( r.EndPosition ),
			Normal = len == 0 ? Vec3.Zero : dir / len,
			StartPos = data.Start,
			StartSolid = r.StartedSolid,
			AllSolid = r.StartedSolid && r.Fraction == 0,
			HitTexture = r.Hit ? "" : "**empty**",
		};
	}

	public bool IsInWorld( Vec3 pos ) => true;
	public int PointContents( Vec3 pos ) => 0;

	// ---- permissions ----

	public bool CanTool( IGamePlayer player, IGameEntity ent, string toolname ) => true;

	public bool CanPhysgun( IGamePlayer player, IGameEntity ent )
	{
		if ( !ent.IsPlayer() ) return true;
		var conn = Of( player )?.Network.Owner;
		return conn != null && Player.CanPhysgunPlayers( conn );
	}

	/// <summary>No CanProperty / CanEditVariable / WireCanName hooks in the Sandbox gamemode: allowed.</summary>
	public bool CanProperty( IGamePlayer player, IGameEntity ent, string property ) => true;
	public bool CanEditVariable( IGameEntity ent, IGamePlayer player, string key, string value, string editType ) => true;
	public bool WireCanName( string name, IGameEntity ent, IGamePlayer player ) => true;
	/// <summary>No GravGunPickupAllowed / GravGunPunt / PlayerUse / PlayerShouldTakeDamage / CanDrive hooks: allowed.</summary>
	public bool CanPickup( IGamePlayer player, IGameEntity ent ) => true;
	public bool CanPunt( IGamePlayer player, IGameEntity ent ) => true;
	public bool CanUse( IGamePlayer player, IGameEntity ent ) => true;
	public bool CanDamage( IGamePlayer player, IGameEntity ent ) => true;
	public bool CanDrive( IGamePlayer player, IGameEntity ent ) => true;

	// ---- weapon.lua ----

	static string ClassOfSent( ScriptedEntity sent )
	{
		var name = (sent.ResourceName ?? "").ToLowerInvariant();
		return name switch { "toolgun" => "gmod_tool", "camera" => "gmod_camera", _ => "weapon_" + name };
	}

	/// <summary>Weapon class to prefab path, for every weapon scripted entity (see the class remarks).</summary>
	internal static Dictionary<string, string> WeaponPrefabs()
	{
		var map = new Dictionary<string, string>();
		foreach ( var sent in ResourceLibrary.GetAll<ScriptedEntity>() )
		{
			if ( sent?.Prefab?.ResourcePath is not { Length: > 0 } path ) continue;
			if ( !SpawnMenuCategory.Matches( sent.Category, "Weapon" ) ) continue;
			map.TryAdd( ClassOfSent( sent ), path );
		}
		return map;
	}

	/// <summary>The weapon class of a weapon GameObject: its prefab's class, else from the tool gun / its name.</summary>
	internal static string WeaponClass( GameObject go )
	{
		var source = go.PrefabInstanceSource;
		if ( !string.IsNullOrEmpty( source ) )
		{
			foreach ( var (cls, path) in WeaponPrefabs() )
				if ( string.Equals( path, source, StringComparison.OrdinalIgnoreCase ) ) return cls;
		}
		if ( go.Components.Get<Toolgun>() != null ) return "gmod_tool";
		return "weapon_" + go.Name.ToLowerInvariant();
	}

	/// <summary>The ammo resource named <paramref name="name"/> (its resource name), null for none.</summary>
	internal static BaseAmmoResource AmmoType( string name )
		=> ResourceLibrary.GetAll<BaseAmmoResource>().FirstOrDefault( a => a != null && a.ResourceName == name );

	/// <summary>Only the "Weapon" list exists (the weapon scripted entities); every other list is empty.</summary>
	public bool ListHasEntry( string list, string key ) => list == "Weapon" && WeaponPrefabs().ContainsKey( key );
	/// <summary>No PlayerGiveSWEP hook in the Sandbox gamemode: allowed.</summary>
	public bool PlayerGiveSWEP( IGamePlayer player, string classname ) => true;
	public IReadOnlyList<string> GetAmmoTypes()
		=> ResourceLibrary.GetAll<BaseAmmoResource>().Where( a => a != null ).Select( a => a.ResourceName ).ToList();

	// ---- server ----

	public string GetHostName() => Networking.ServerName ?? "";
	public string GetIPAddress() => Connection.Host?.Address ?? "loopback";
	/// <summary>The map MapLoader stood in this scene, else S&amp;box's map name.</summary>
	public string GetMap() => LoadedMap ?? Networking.MapName ?? "";
	/// <summary>The GMod map whose entities <see cref="MapLoader"/> loaded into this scene (game.GetMap() is the BSP's name).</summary>
	public string LoadedMap;
	public int MaxPlayers() => Networking.MaxPlayers;
	public bool IsDedicated() => Application.IsDedicatedServer;
	public string ActiveGamemode() => "sandbox";
	/// <summary>No teams in S&amp;box: GMod's three default teams (TEAM_CONNECTING, TEAM_UNASSIGNED, TEAM_SPECTATOR).</summary>
	public string TeamGetName( int index ) => index switch { 0 => "Joining/Connecting", TeamUnassigned => "Unassigned", 1002 => "Spectator", _ => "" };
	public double TeamGetScore( int index ) => 0;
	/// <summary>team.GetColor: the default teams and unknown ones are all team.lua's DefaultColor.</summary>
	public WireColor TeamGetColor( int index ) => new( 255, 255, 100, 255 );
	public IReadOnlyList<int> TeamGetAllTeams() => new[] { 0, TeamUnassigned, 1002 };

	readonly Dictionary<Guid, int> userIds = new();
	int nextUserId = 1;

	/// <summary>Player:UserID(): handed out in order per connection, like GMod's per-server user ids; -1 for none.</summary>
	internal int UserIdOf( Connection conn )
	{
		if ( conn == null ) return -1;
		if ( !userIds.TryGetValue( conn.Id, out var id ) ) userIds[conn.Id] = id = nextUserId++;
		return id;
	}

	public IGamePlayer GetPlayerByUserID( int id ) => GetAllPlayers().FirstOrDefault( p => p.UserID() == id );

	public double GetAirDensity() => scene.PhysicsWorld.AirDensity;
	public Vec3 GetGravity() => ToW( scene.PhysicsWorld.Gravity );
	public double GetMaxVelocity() => 4000;

	// ---- serverinfo.lua ----

	/// <summary>The gamemode's display name: "Sandbox".</summary>
	public string GetGamemodeName() => "Sandbox";
	/// <summary>Approximate: S&amp;box has no persisted server UUID; the host's Steam id (or "" off a host) identifies the server.</summary>
	public string GetServerUUID() => Connection.Host?.SteamId.ToString() ?? "";
	/// <summary>S&amp;box has no sv_lan: never a LAN-only server.</summary>
	public bool IsLan() => false;
	/// <summary>Approximate sv_gravity: GMod's gravity is the magnitude of the physics gravity vector (800 in S&amp;box).</summary>
	public double GetSvGravity() => scene.PhysicsWorld.Gravity.Length;
	/// <summary>The fixed-update step (S&amp;box has a 60 Hz default rather than GMod's 66.666 tick).</summary>
	public double GetTickInterval() => scene.FixedDelta;
	public double GetAbsoluteFrameTime() => Time.Delta;
	/// <summary>No friction-mass settings in S&amp;box: GMod's defaults.</summary>
	public double GetMaxFrictionMass() => 2500;
	public double GetMinFrictionMass() => 5;
	/// <summary>No angular velocity cap setting in S&amp;box: GMod's default.</summary>
	public double GetMaxAngularVelocity() => 3636;

	/// <summary>
	/// Approximate constraint.Weld: a FixedJoint on the first entity's object bound to the second's. The force limit
	/// and bones are ignored (one body per entity); the joint breaking is not reported back.
	/// </summary>
	public IGameConstraint CreateWeld( IGameEntity e1, IGameEntity e2, int bone1, int bone2, double forceLimit )
	{
		var a = Of( e1 );
		var b = Of( e2 );
		if ( a == null || b == null || !a.IsValid() || !b.IsValid() || a == b ) return null;
		var joint = a.Components.Create<FixedJoint>();
		joint.Body = b;
		return new SboxJointHandle( joint );
	}

	/// <summary>constraint.NoCollide has no S&amp;box counterpart here: no constraint is made.</summary>
	public IGameConstraint CreateNoCollide( IGameEntity e1, IGameEntity e2, int bone1, int bone2 ) => null;

	/// <summary>
	/// Approximate constraint.GetAllConstrainedEntities: S&amp;box has no constraint table, so every Joint component
	/// in the scene links the entity of its own object to the entity of its Body; the result is everything reachable
	/// from <paramref name="ent"/> that way, itself included.
	/// </summary>
	public IReadOnlyList<IGameEntity> GetAllConstrainedEntities( IGameEntity ent )
	{
		var start = Of( ent );
		if ( !ent.IsValid || start == null || !start.IsValid() ) return null;
		var links = new Dictionary<GameObject, List<GameObject>>();
		void Link( GameObject a, GameObject b )
		{
			if ( !links.TryGetValue( a, out var l ) ) links[a] = l = new();
			l.Add( b );
		}
		foreach ( var joint in scene.GetAll<Joint>() )
		{
			if ( !joint.IsValid() || !joint.Body.IsValid() ) continue;
			var a = Canonical( joint.GameObject );
			var b = Canonical( joint.Body );
			Link( a, b );
			Link( b, a );
		}
		var seen = new HashSet<GameObject> { start };
		var queue = new Queue<GameObject>();
		queue.Enqueue( start );
		var result = new List<IGameEntity>();
		while ( queue.Count > 0 )
		{
			var go = queue.Dequeue();
			if ( Wrap( go ) is { } e ) result.Add( e );
			if ( !links.TryGetValue( go, out var next ) ) continue;
			foreach ( var n in next ) if ( seen.Add( n ) ) queue.Enqueue( n );
		}
		return result;
	}

	/// <summary>
	/// ent.Constraints: S&amp;box has no constraint entities, so each Joint component whose own entity or Body is
	/// <paramref name="go"/> stands for one, typed by its Joint class (Fixed = Weld, Ball = Ballsocket, Hinge = Axis,
	/// Slider = Slider, Spring = Elastic; anything else "Constraint"). Ent1 is the joint's own entity, Ent2 its Body.
	/// </summary>
	internal IReadOnlyList<GameConstraint> ConstraintsOf( GameObject go )
	{
		var list = new List<GameConstraint>();
		foreach ( var joint in scene.GetAll<Joint>() )
		{
			if ( !joint.IsValid() || !joint.Body.IsValid() ) continue;
			var a = Canonical( joint.GameObject );
			var b = Canonical( joint.Body );
			if ( a != go && b != go ) continue;
			string type = joint switch
			{
				FixedJoint => "Weld",
				BallJoint => "Ballsocket",
				HingeJoint => "Axis",
				SliderJoint => "Slider",
				SpringJoint => "Elastic",
				_ => "Constraint",
			};
			list.Add( new GameConstraint( type, Wrap( a ), Wrap( b ) ) );
		}
		return list;
	}

	/// <summary>
	/// Approximate util.BlastDamage: every IDamageable whose object lies inside the sphere gets the damage, falling off
	/// linearly to zero at the radius (Source's falloff); no line-of-sight check and no physics force.
	/// </summary>
	public void BlastDamage( IGameEntity inflictor, IGamePlayer attacker, Vec3 origin, double radius, double damage )
	{
		var center = new Vector3( (float)origin.X, (float)origin.Y, (float)origin.Z );
		var attackerGo = (attacker as SboxEntity)?.Go;
		var weaponGo = (inflictor as SboxEntity)?.Go;
		foreach ( var d in scene.GetAllComponents<Component.IDamageable>().ToList() )
		{
			if ( d is not Component c || !c.IsValid() ) continue;
			double dist = (c.WorldPosition - center).Length;
			if ( dist > radius || radius <= 0 ) continue;
			d.OnDamage( new DamageInfo { Damage = (float)(damage * (1 - dist / radius)), Attacker = attackerGo, Weapon = weaponGo, Position = center, Origin = center } );
		}
	}

	/// <summary>
	/// cvars.Number: the S&amp;box console variable of the same name, the default when there is none. GMod's sbox_max*
	/// limits do not exist here, so they read as the default.
	/// </summary>
	public double GetCvarNumber( string name, double def )
		=> double.TryParse( ConsoleSystem.GetValue( name, "" ), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v ) ? v : def;

	public bool GetCvarBool( string name ) => GetCvarNumber( name, 0 ) != 0;

	// ---- sound.lua ----

	public IGameSound CreateSound( IGameEntity entity, string path ) => Of( entity ) is { } go && go.IsValid() ? new SboxSound( go, path ) : null;

	/// <summary>
	/// Approximate: the path is stripped of quote characters and cut to 260 characters like GMod's, but S&amp;box has no
	/// sound scripts, file listing or per-player unique-path limit to check against, so every path is allowed.
	/// </summary>
	public string SoundExists( string path, IGamePlayer ply )
	{
		path = path.Length > 260 ? path.Substring( 0, 260 ) : path;
		return path.Replace( "\"", "" ).Replace( "?", "" ).Replace( "'", "" );
	}

	/// <summary>Approximate: S&amp;box cannot read a sound's length without loading it, so it is unknown (0).</summary>
	public double? SoundDuration( string path ) => null;

	// ---- http.lua ----

	/// <summary>
	/// http.Fetch over Http.RequestStringAsync; the continuation runs on the main thread. S&amp;box only allows its
	/// own allow-listed hosts for some contexts, a refused request reports as an error. The size is the body's length.
	/// </summary>
	public void HttpFetch( string url, Action<string, double> onSuccess, Action<string> onError ) => _ = FetchAsync( url, onSuccess, onError );

	static async System.Threading.Tasks.Task FetchAsync( string url, Action<string, double> onSuccess, Action<string> onError )
	{
		string body = null, error = null;
		try { body = await Http.RequestStringAsync( url ); }
		catch ( Exception e ) { error = e.Message; }
		if ( error != null ) onError( error );
		else onSuccess( body ?? "", (body ?? "").Length );
	}

	// ---- files.lua ----

	/// <summary>
	/// Approximate: S&amp;box has no client-to-server file transfer, so the "player's data directory" is the server's data
	/// directory under e2files/. Paths with ".." or a leading slash are refused (reported as a missing file).
	/// </summary>
	static string FilePath( string name )
	{
		name = name.Replace( '\\', '/' );
		if ( name.StartsWith( "/" ) || name.Contains( ".." ) ) return null;
		return "e2files/" + name;
	}

	/// <summary>S&amp;box has no single-player mode switch; a listen server host is treated as multiplayer (the stricter drive limits).</summary>
	public bool SinglePlayer() => false;
	static string SafePath( string path ) => "wire/" + path.Replace( "..", "_" );
	public bool FileExists( string path ) => FileSystem.Data.FileExists( SafePath( path ) );
	public string FileRead( string path ) => FileExists( path ) ? FileSystem.Data.ReadAllText( SafePath( path ) ) : null;
	public void FileWrite( string path, string data )
	{
		var p = SafePath( path );
		var dir = System.IO.Path.GetDirectoryName( p )?.Replace( '\\', '/' );
		if ( !string.IsNullOrEmpty( dir ) ) FileSystem.Data.CreateDirectory( dir );
		FileSystem.Data.WriteAllText( p, data );
	}

	public void RequestFile( IGamePlayer ply, string filename, Action<string> onData )
	{
		var path = FilePath( filename );
		onData( path != null && FileSystem.Data.FileExists( path ) ? FileSystem.Data.ReadAllText( path ) : null );
	}

	public void SendFile( IGamePlayer ply, string name, string data, bool append, Action onFinished )
	{
		var path = FilePath( name );
		if ( path != null )
		{
			var dir = System.IO.Path.GetDirectoryName( path )?.Replace( '\\', '/' );
			if ( !string.IsNullOrEmpty( dir ) ) FileSystem.Data.CreateDirectory( dir );
			FileSystem.Data.WriteAllText( path, append && FileSystem.Data.FileExists( path ) ? FileSystem.Data.ReadAllText( path ) + data : data );
		}
		onFinished();
	}

	public void RequestList( IGamePlayer ply, string dir, Action<IReadOnlyList<string>> onList )
	{
		var path = FilePath( dir == "" ? "." : dir );
		var found = new List<string>();
		if ( path != null && FileSystem.Data.DirectoryExists( path ) )
		{
			found.AddRange( FileSystem.Data.FindFile( path, "*" ) );
			found.AddRange( FileSystem.Data.FindDirectory( path, "*" ) );
		}
		onList( found );
	}
}

/// <summary>An IGameConstraint over a joint component; Remove destroys it and runs the CallOnRemove callbacks.</summary>
sealed class SboxJointHandle : IGameConstraint
{
	readonly Joint joint;
	readonly List<System.Action> callbacks = new();
	public SboxJointHandle( Joint joint ) { this.joint = joint; }
	public bool IsValid => joint.IsValid();
	public void CallOnRemove( System.Action callback ) => callbacks.Add( callback );
	public void Remove()
	{
		if ( !IsValid ) return;
		joint.Destroy();
		foreach ( var c in callbacks.ToArray() ) c();
	}
}
