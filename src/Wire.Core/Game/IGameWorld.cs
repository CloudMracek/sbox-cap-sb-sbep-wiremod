using System;
using System.Collections.Generic;

namespace Wire;

/// <summary>
/// The game around wire: GMod's global libraries (ents.*, player.*, util.*, game.*, physenv.*, team.*)
/// and the prop-protection hooks, as one interface the engine layer implements. Units as in
/// <see cref="IGameEntity"/>. Hooked into <see cref="WireWorld.Game"/>; without one,
/// <see cref="EmptyGameWorld"/> answers.
/// </summary>
public interface IGameWorld
{
	/// <summary>Entity(index): null for no entity. Index 0 is the world entity (IsValid() false, as in GMod).</summary>
	IGameEntity? GetEntity( int index );
	/// <summary>The engine entity carrying a wire node (a gate's own entity, "self" in Lua), or null.</summary>
	IGameEntity? EntityOf( WireNode node );
	/// <summary>The wire node an engine entity carries (the reverse of <see cref="EntityOf"/>), or null.</summary>
	WireNode? NodeOf( IGameEntity entity );
	/// <summary>ents.GetAll(): every entity, in index order.</summary>
	IReadOnlyList<IGameEntity> GetAll();
	/// <summary>player.GetAll(); player.GetCount() is its Count.</summary>
	IReadOnlyList<IGamePlayer> GetAllPlayers();
	/// <summary>ents.FindInSphere(center, radius).</summary>
	IReadOnlyList<IGameEntity> FindInSphere( Vec3 center, double radius );
	/// <summary>ents.FindInBox(mins, maxs), mins/maxs already ordered.</summary>
	IReadOnlyList<IGameEntity> FindInBox( Vec3 mins, Vec3 maxs );

	/// <summary>util.TraceLine(tracedata).</summary>
	TraceResult TraceLine( TraceData data );
	/// <summary>util.TraceHull(tracedata): a box from Mins to Maxs swept from Start to EndPos.</summary>
	TraceResult TraceHull( TraceData data );
	/// <summary>util.TraceEntity(tracedata, ent): sweeps the collision box of <paramref name="ent"/> from Start to EndPos.</summary>
	TraceResult TraceEntity( TraceData data, IGameEntity ent ) => TraceLine( data );
	/// <summary>util.IsInWorld(pos).</summary>
	bool IsInWorld( Vec3 pos );
	/// <summary>util.PointContents(pos): the CONTENTS_* bit flags at a point (0 = CONTENTS_EMPTY).</summary>
	int PointContents( Vec3 pos );

	/// <summary>WireLib.CanTool(player, ent, toolname): the CanTool hook / CPPI.</summary>
	bool CanTool( IGamePlayer player, IGameEntity ent, string toolname );
	/// <summary>WireLib.CanPhysgun(player, ent): the PhysgunPickup hook / CPPI.</summary>
	bool CanPhysgun( IGamePlayer player, IGameEntity ent );
	/// <summary>WireLib.CanProperty(player, ent, property): hook.Run("CanProperty", ...) ~= false / CPPI. The player may be null (nil).</summary>
	bool CanProperty( IGamePlayer? player, IGameEntity ent, string property );
	/// <summary>WireLib.CanEditVariable(ent, player, key, value, editor): hook.Run("CanEditVariable", ...) ~= false / CPPI.</summary>
	bool CanEditVariable( IGameEntity ent, IGamePlayer? player, string key, string value, string editType );
	/// <summary>hook.Run("Wire_CanName", name, ent, player) ~= false.</summary>
	bool WireCanName( string name, IGameEntity ent, IGamePlayer? player );

	/// <summary>GetHostName().</summary>
	string GetHostName();
	/// <summary>game.GetIPAddress(): "ip:port".</summary>
	string GetIPAddress();
	/// <summary>game.GetMap().</summary>
	string GetMap();
	/// <summary>game.MaxPlayers().</summary>
	int MaxPlayers();
	/// <summary>game.IsDedicated().</summary>
	bool IsDedicated();
	/// <summary>engine.ActiveGamemode().</summary>
	string ActiveGamemode();
	/// <summary>team.GetName(index).</summary>
	string TeamGetName( int index );

	/// <summary>physenv.GetAirDensity().</summary>
	double GetAirDensity();
	/// <summary>physenv.GetGravity() in inches/s^2 (GMod default 0, 0, -600).</summary>
	Vec3 GetGravity();
	/// <summary>physenv.GetPerformanceSettings().MaxVelocity (GMod default 4000); WireLib.clampForce derives its limit from it.</summary>
	double GetMaxVelocity();

	/// <summary>
	/// constraint.GetAllConstrainedEntities(ent): the entity and everything joined to it through constraints,
	/// directly or not; null (no value) for an invalid entity.
	/// </summary>
	IReadOnlyList<IGameEntity>? GetAllConstrainedEntities( IGameEntity ent );

	/// <summary>
	/// constraint.Weld(e1, e2, bone1, bone2, forcelimit) after constraint.CanConstrain on both; null when it cannot
	/// be made. Hosts without constraints keep this default.
	/// </summary>
	IGameConstraint? CreateWeld( IGameEntity e1, IGameEntity e2, int bone1, int bone2, double forceLimit ) => null;
	/// <summary>constraint.Axis(e1, e2, bone1, bone2, localPos1, localPos2, forcelimit); null when it cannot be made.</summary>
	IGameConstraint? CreateAxis( IGameEntity e1, IGameEntity e2, int bone1, int bone2, Vec3 localPos1, Vec3 localPos2, double forceLimit ) => null;
	/// <summary>constraint.Ballsocket(e1, e2, bone1, bone2, localPos (in e2), forcelimit); null when it cannot be made.</summary>
	IGameConstraint? CreateBallsocket( IGameEntity e1, IGameEntity e2, int bone1, int bone2, Vec3 localPos, double forceLimit ) => null;
	/// <summary>
	/// The clutch's constraint.AdvBallsocket(e1, e2, 0, 0, origin, origin, 0, 0, -180, -180, -180, 180, 180, 180, f, f, f, 1, 0): a free
	/// ball socket whose rotational friction is <paramref name="friction"/> on every axis; null when it cannot be made.
	/// </summary>
	IGameConstraint? CreateClutchSocket( IGameEntity e1, IGameEntity e2, double friction ) => null;
	/// <summary>
	/// constraint.Rope(e1, e2, 0, bone2, localPos1, localPos2, length, addlength, forcelimit, width, "cable/rope"): the constraint and its
	/// visible rope entity (null when none); null when it cannot be made.
	/// </summary>
	(IGameConstraint Constraint, IGameEntity? Rope)? CreateRope( IGameEntity e1, IGameEntity e2, int bone2, Vec3 localPos1, Vec3 localPos2, double length, double addLength, double forceLimit, double width, string material ) => null;
	/// <summary>constraint.CanConstrain(ent, bone): the entity is valid, has a physics object and is not a player.</summary>
	bool CanConstrain( IGameEntity ent, int bone ) => ent.IsValid && ent.GetPhysicsObject() is { IsValid: true };
	/// <summary>
	/// The "wire_camera_controller_toggle" net message: shows (state non-null) or hides the camera of <paramref name="camera"/> to the
	/// players. Hosts without client camera control keep this no-op.
	/// </summary>
	void CameraSettings( IReadOnlyList<IGamePlayer> players, IGameEntity camera, bool active, GameCameraState? state ) { }
	/// <summary>The "wire_camera_controller_sync" net message: the new camera position, angle and distance.</summary>
	void CameraPositions( IReadOnlyList<IGamePlayer> players, IGameEntity camera, GameCameraState state ) { }
	/// <summary>FLIR.start(ply) / FLIR.stop(ply): infrared view.</summary>
	void SetFlir( IGamePlayer player, bool enabled ) { }
	/// <summary>util.Decal(name, start, end, ignore): paints a decal on whatever the line hits.</summary>
	void Decal( string name, Vec3 start, Vec3 end, IGameEntity ignore ) { }
	/// <summary>ents.Create("gmod_balloon") with the model, owner, position, colour and force; null when the host has no balloons.</summary>
	IGameEntity? CreateBalloon( string model, IGamePlayer? owner, Vec3 pos, WireColor color, double force, bool indestructible ) => null;
	/// <summary>balloon:SetForce(force).</summary>
	void SetBalloonForce( IGameEntity balloon, double force ) { }
	/// <summary>balloon.Indestructible = value.</summary>
	void SetBalloonIndestructible( IGameEntity balloon, bool indestructible ) { }
	/// <summary>constraint.NoCollide(e1, e2, bone1, bone2); null when it cannot be made.</summary>
	IGameConstraint? CreateNoCollide( IGameEntity e1, IGameEntity e2, int bone1, int bone2 ) => null;

	// ---- player.lua (E2) ----

	/// <summary>Player(userID): the player with that <see cref="IGamePlayer.UserID"/>, null (NULL) for none.</summary>
	IGamePlayer? GetPlayerByUserID( int userID );
	/// <summary>team.GetScore(index): the team's score (GetGlobalInt("Team.&lt;index&gt;.Score", 0)).</summary>
	double TeamGetScore( int index );
	/// <summary>team.GetColor(index): the team's colour, GMod's default (255, 255, 100, 255) for an unknown team.</summary>
	WireColor TeamGetColor( int index );
	/// <summary>team.GetAllTeams(): the indexes of the set-up teams (GMod sets up TEAM_CONNECTING 0, TEAM_UNASSIGNED 1001 and TEAM_SPECTATOR 1002).</summary>
	IReadOnlyList<int> TeamGetAllTeams();
	/// <summary>WireLib.CanPickup(player, target): hook.Run("GravGunPickupAllowed", ...) ~= false / CPPI.</summary>
	bool CanPickup( IGamePlayer player, IGameEntity target );
	/// <summary>WireLib.CanPunt(player, target): hook.Run("GravGunPunt", ...) ~= false / CPPI.</summary>
	bool CanPunt( IGamePlayer player, IGameEntity target );
	/// <summary>util.Effect(name, effectdata with only the origin set): plays a visual effect such as "Explosion".</summary>
	void Effect( string name, Vec3 origin ) { }
	/// <summary>util.Effect(name, effectdata with an entity and an origin): the effect that follows <paramref name="entity"/> ("jump_out" / "jump_in"); hosts without the entity form play it at the origin.</summary>
	void Effect( string name, IGameEntity entity, Vec3 origin ) => Effect( name, origin );
	/// <summary>DoPropSpawnedEffect(ent): the spawn flash on a prop.</summary>
	void PropSpawnedEffect( IGameEntity entity ) { }
	/// <summary>MakeProp(ply, pos, ang, model, {}, {}) (the spawn effect only when <paramref name="effect"/>): a physics prop; null when the host cannot spawn one.</summary>
	IGameEntity? SpawnProp( IGamePlayer? owner, Vec3 pos, Ang ang, string model, bool effect ) => null;
	/// <summary>hook.Run("WireUse", ply, ent, user) ~= false: the gmod_wire_user's veto hook.</summary>
	bool WireUseAllowed( IGamePlayer player, IGameEntity target, IGameEntity user ) => true;
	/// <summary>
	/// ents.Create("gmod_wire_trigger_entity") as a non-solid touch volume parented to <paramref name="parent"/>: a box of
	/// mins..maxs centred on the parent's local offset that reports the entities entering and leaving. Null: the host cannot make one.
	/// </summary>
	IGameTrigger? CreateTrigger( IGameEntity parent, Vec3 localOffset, Vec3 mins, Vec3 maxs ) => null;
	/// <summary>WireLib.CanUse(player, target): hook.Run("PlayerUse", ...) ~= false / CPPI (E2's own PlayerUse hook is run by the caller).</summary>
	bool CanUse( IGamePlayer player, IGameEntity target );
	/// <summary>
	/// WireLib.CanDamage(player, target): hook.Run("PlayerShouldTakeDamage", target, player) ~= false for a player target,
	/// WireLib.CanTool(player, target, "") otherwise / CPPI.
	/// </summary>
	bool CanDamage( IGamePlayer player, IGameEntity target );
	/// <summary>util.BlastDamage(inflictor, attacker, origin, radius, damage): radius damage to everything around the point.</summary>
	/// <summary>IsConCommandBlocked(cmd): GMod's built-in blocked console commands.</summary>
	bool IsConCommandBlocked( string command ) => false;
	/// <summary>hook.Run("Expression2_CanConCmd", ply, cmd) ~= false.</summary>
	bool CanConCmd( IGamePlayer player, string command ) => true;
	/// <summary>hook.Run("Expression2_CanConVar", ply, cvar) ~= false.</summary>
	bool CanConVar( IGamePlayer player, string cvar ) => true;
	/// <summary>cvars.Number(name, default).</summary>
	double GetCvarNumber( string name, double def ) => def;
	/// <summary>cvars.Bool(name).</summary>
	bool GetCvarBool( string name ) => false;
	void BlastDamage( IGameEntity? inflictor, IGamePlayer? attacker, Vec3 origin, double radius, double damage ) { }
	/// <summary>WireLib.CanDrive(player, target): hook.Run("CanDrive", ...) ~= false / CPPI.</summary>
	bool CanDrive( IGamePlayer player, IGameEntity target );

	// ---- weapon.lua (E2) ----

	/// <summary>list.HasEntry(list, key): e.g. the "Weapon" list holds the spawnable weapon classes.</summary>
	bool ListHasEntry( string list, string key );
	/// <summary>hook.Run("PlayerGiveSWEP", ply, classname, list.Get("Weapon")[classname]) ~= false: may the player be given the weapon.</summary>
	bool PlayerGiveSWEP( IGamePlayer player, string classname );
	/// <summary>game.GetAmmoTypes(): the name of every ammo type.</summary>
	IReadOnlyList<string> GetAmmoTypes();

	// ---- npc.lua / find.lua (E2) ----

	/// <summary>ents.FindByClass(pattern): classes equal to the pattern, a trailing or leading "*" is a wildcard.</summary>
	IReadOnlyList<IGameEntity> FindByClass( string pattern ) => WireGlob.FilterClass( GetAll(), pattern );
	/// <summary>ents.FindByName(name): entities whose <see cref="IGameEntity.GetName"/> matches the wildcard pattern.</summary>
	IReadOnlyList<IGameEntity> FindByName( string name )
	{
		var ret = new List<IGameEntity>();
		foreach ( var e in GetAll() ) if ( e.IsValid && e.GetName() != "" && WireGlob.Match( e.GetName(), name ) ) ret.Add( e );
		return ret;
	}
	/// <summary>ents.FindByModel(model): entities whose model matches the wildcard pattern.</summary>
	IReadOnlyList<IGameEntity> FindByModel( string model )
	{
		var ret = new List<IGameEntity>();
		foreach ( var e in GetAll() ) if ( e.IsValid && e.GetModel() != "" && WireGlob.Match( e.GetModel(), model ) ) ret.Add( e );
		return ret;
	}
	/// <summary>player.GetBySteamID(id): the id is upper-cased first; null (false) for none.</summary>
	IGamePlayer? GetPlayerBySteamID( string id )
	{
		id = id.ToUpperInvariant();
		foreach ( var p in GetAllPlayers() ) if ( p.SteamID() == id ) return p;
		return null;
	}
	/// <summary>player.GetBySteamID64(id).</summary>
	IGamePlayer? GetPlayerBySteamID64( string id )
	{
		foreach ( var p in GetAllPlayers() ) if ( p.SteamID64() == id ) return p;
		return null;
	}

	// ---- serverinfo.lua (E2) ----

	/// <summary>gmod.GetGamemode().Name: the gamemode's display name (defaults to <see cref="ActiveGamemode"/>).</summary>
	string GetGamemodeName() => ActiveGamemode();
	/// <summary>WireLib.GetServerUUID(): the server's unique id (a random one persisted in data/wire_server_uuid.txt in GMod).</summary>
	string GetServerUUID() => "";
	/// <summary>GetConVar("sv_lan"):GetBool().</summary>
	bool IsLan() => false;
	/// <summary>The Carter Addon Pack view of an engine entity (stargate, DHD, rings ...), or null for any other entity.</summary>
	ICapDevice? CapDeviceOf( IGameEntity entity ) => null;
	/// <summary>GetConVar("stargate_group_system"):GetBool().</summary>
	bool CapGroupSystem() => false;
	/// <summary>GetConVar("sv_gravity"):GetFloat() (GMod default 600).</summary>
	double GetSvGravity() => 600;
	/// <summary>engine.TickInterval() in seconds (GMod default 66.666 tick).</summary>
	double GetTickInterval() => 1.0 / 66.6666;
	/// <summary>engine.AbsoluteFrameTime().</summary>
	double GetAbsoluteFrameTime() => 1.0 / 66.6666;
	/// <summary>physenv.GetPerformanceSettings().MaxFrictionMass (default 2500).</summary>
	double GetMaxFrictionMass() => 2500;
	/// <summary>physenv.GetPerformanceSettings().MinFrictionMass (default 5).</summary>
	double GetMinFrictionMass() => 5;
	/// <summary>physenv.GetPerformanceSettings().MaxAngularVelocity (default 3636).</summary>
	double GetMaxAngularVelocity() => 3636;

	// ---- sound.lua (E2) ----

	/// <summary>CreateSound(entity, path, allPlayersFilter): null when the engine cannot make sounds.</summary>
	IGameSound? CreateSound( IGameEntity entity, string path ) => null;
	/// <summary>WireLib.SoundExists(path, ply): the sanitised path to use, null (nil) when not allowed (ply nil: the sound must exist).</summary>
	string? SoundExists( string path, IGamePlayer? ply ) => path;
	/// <summary>WireLib.ClampSoundLevel(level) with wire_sound_max_level 255.</summary>
	double ClampSoundLevel( double level ) => level <= 0 ? 255 : System.Math.Min( level, 255 );
	/// <summary>SoundDuration(path): seconds, null (nil) when unknown.</summary>
	double? SoundDuration( string path ) => null;

	/// <summary>gamemode.Call("OnPhysgunFreeze", freezer, phys, ent, ply): sandbox freezes the body.</summary>
	void PhysgunFreeze( IGameEntity freezer, IGamePhysics phys, IGameEntity ent, IGamePlayer ply ) => phys.EnableMotion( false );
	/// <summary>gamemode.Call("CanPlayerUnfreeze", ply, ent, phys): sandbox allows it.</summary>
	bool CanPlayerUnfreeze( IGamePlayer ply, IGameEntity ent, IGamePhysics phys ) => true;

	// ---- GPULib ----

	/// <summary>screen.GPUEntity: the entity a screen currently shows, null (nil) when none.</summary>
	IGameEntity? GpuEntity( IGameEntity screen ) => null;
	/// <summary>GPULib.switchscreen(screen, target).</summary>
	void GpuSwitchScreen( IGameEntity screen, IGameEntity target ) { }
	/// <summary>GPULib.GPU.GetInfo({Entity = target}): the monitor description, null when the model has none.</summary>
	GameMonitorInfo? GpuMonitorInfo( IGameEntity target ) => null;

	/// <summary>sound.GetProperties(name): the sound script's key/value pairs, null (nil) when the name is not a sound script.</summary>
	IReadOnlyDictionary<string, object>? SoundProperties( string name ) => null;
	/// <summary>The extra wire inputs ("Name [TYPE]") declared by materials/improvedrt_screen/monitor_&lt;mtl&gt;.vmt; null when the file is unavailable (the host's file read).</summary>
	IReadOnlyList<string>? RtScreenMaterialInputs( string material ) => null;

	/// <summary>net.Start(message) ... net.Broadcast(): a wire client message to every player; hosts without a client for it ignore it.</summary>
	void BroadcastNet( string message, params object?[] args ) { }

	/// <summary>Gives <paramref name="entity"/> the wire node as its wire identity, so EntityOf(node) answers it (the map interface's port holders).</summary>
	void AttachWireNode( WireNode node, IGameEntity entity ) { }

	// ---- gmod_wire_customprop ----

	/// <summary>
	/// ents.Create("gmod_wire_customprop") with the (validated) convex hulls, the wire mesh stream, position and angles: PhysicsInitMultiConvex,
	/// Spawn, collisions on, wake, PlayerSpawnedSENT. Null when the engine cannot build the physics ("Custom prop has invalid physics!").
	/// </summary>
	IGameEntity? CreateCustomProp( IGamePlayer ply, IReadOnlyList<IReadOnlyList<Vec3>> convexes, byte[] meshStream, Vec3 pos, Ang ang ) => null;

	// ---- custom/constraintcore.lua ----

	/// <summary>ply:CheckLimit(name) ("constraints", "ropeconstraints"); the limit message goes to the player.</summary>
	bool CheckLimit( IGamePlayer? ply, string limit ) => true;
	/// <summary>constraint.Axis(e1, e2, b1, b2, lp1, lp2, forcelimit, torquelimit, friction, nocollide [, localaxis]); null (false) when it cannot be made.</summary>
	IGameConstraint? CreateAxisEx( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double forceLimit, double torqueLimit, double friction, double noCollide, Vec3? localAxis ) => null;
	/// <summary>constraint.AdvBallsocket(e1, e2, b1, b2, lp1, lp2, forcelimit, torquelimit, mins, maxs, frictions, onlyRotation, nocollide).</summary>
	IGameConstraint? CreateAdvBallsocket( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double forceLimit, double torqueLimit, Vec3 mins, Vec3 maxs, Vec3 frictions, double onlyRotation, double noCollide ) => null;
	/// <summary>constraint.Elastic(e1, e2, b1, b2, lp1, lp2, constant, damping, rdamping, material, width, stretchOnly, color): the constraint and its rope entity.</summary>
	(IGameConstraint Constraint, IGameEntity? Rope)? CreateElastic( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double constant, double damping, double rdamping, string material, double width, bool stretchOnly, WireColor? color ) => null;
	/// <summary>constraint.Rope(e1, e2, b1, b2, lp1, lp2, length, addlength, forcelimit, width, material, rigid, color).</summary>
	(IGameConstraint Constraint, IGameEntity? Rope)? CreateRopeEx( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double length, double addLength, double forceLimit, double width, string material, bool rigid, WireColor? color ) => null;
	/// <summary>constraint.Slider(e1, e2, b1, b2, lp1, lp2, width, material, color).</summary>
	(IGameConstraint Constraint, IGameEntity? Rope)? CreateSlider( IGameEntity e1, IGameEntity e2, int b1, int b2, Vec3 lp1, Vec3 lp2, double width, string material, WireColor? color ) => null;
	/// <summary>constraint.Weld(e1, e2, b1, b2, forcelimit, nocollide).</summary>
	IGameConstraint? CreateWeldEx( IGameEntity e1, IGameEntity e2, int b1, int b2, double forceLimit, bool noCollide ) => CreateWeld( e1, e2, b1, b2, forceLimit );
	/// <summary>The bookkeeping of the constraint core's addUndo: AddCount / AddCleanup of the constraint (and rope) and, when asked, an "E2 &lt;type&gt;" undo.</summary>
	void RegisterConstraint( IGamePlayer ply, string type, IGameConstraint constraint, IGameEntity? rope, bool isRope, bool undo ) { }
	/// <summary>constraint.RemoveAll(ent).</summary>
	void RemoveAllConstraints( IGameEntity ent ) { }
	/// <summary>constraint.RemoveConstraints(ent, type).</summary>
	void RemoveConstraintsOfType( IGameEntity ent, string type ) { }

	// ---- custom/prop.lua (PropCore): sents and seats ----

	/// <summary>list.Get("wire_spawnable_ents_registry"): the registered sents in pairs order.</summary>
	IReadOnlyList<GameSentClass> SentRegistry() => System.Array.Empty<GameSentClass>();
	/// <summary>list.Get("SpawnableEntities")[class] ~= nil: a sent of the entity tab.</summary>
	bool IsSpawnableEntity( string className ) => false;
	/// <summary>util.IsValidProp(model).</summary>
	bool IsValidProp( string model ) => true;
	/// <summary>duplicator.IsAllowed(class).</summary>
	bool DuplicatorIsAllowed( string className ) => true;
	/// <summary>scripted_ents.GetMember(class, "AdminOnly").</summary>
	bool SentAdminOnly( string className ) => false;
	/// <summary>hook.Run("Expression2_CanSpawnSent", class, chip) ~= false.</summary>
	bool CanSpawnSentHook( string className, object? chip ) => true;
	/// <summary>gamemode.Call("PlayerSpawnSENT", ply, class) ~= false (the LimitHit message is muted).</summary>
	bool CanSpawnSent( IGamePlayer? ply, string className ) => true;
	/// <summary>
	/// The registered sent path of PropCore.CreateSent: _preFactory, duplicator.CreateEntityFromTable with <paramref name="data"/> (every parameter already
	/// cast to its Lua type), _postFactory, PreEntityCopy / PostEntityCopy / PostEntityPaste; the entity is removed again on failure.
	/// </summary>
	GameSentResult SpawnRegisteredSent( IGamePlayer? ply, GameSentClass sent, Vec3 pos, Ang ang, IReadOnlyDictionary<string, object?> data ) => new( null, null, "not supported" );
	/// <summary>A sent of the entity tab: its SpawnFunction (with the mock trace at pos) or ents.Create + Spawn + Activate, then PlayerSpawnedSENT; null when it did not appear.</summary>
	IGameEntity? SpawnEntityTabSent( IGamePlayer? ply, string className, Vec3 pos, Ang ang ) => null;
	/// <summary>gamemode.Call("PlayerSpawnVehicle", ply, model, vehicleType, list.Get("Vehicles")[vehicleType]) ~= false.</summary>
	bool CanSpawnVehicle( IGamePlayer? ply, string model, string vehicleType ) => true;
	/// <summary>list.Get("Vehicles")[vehicleType].Class == "prop_vehicle_prisoner_pod".</summary>
	bool IsSeatVehicleType( string vehicleType ) => false;
	/// <summary>The seat branch of PropCore.CreateProp: a prop_vehicle_prisoner_pod of that vehicle class (limitview 0), PlayerSpawnedVehicle; null if it did not appear.</summary>
	IGameEntity? SpawnVehicle( IGamePlayer? owner, Vec3 pos, Ang ang, string model, string vehicleType, bool effect ) => null;

	// ---- hologram.lua (E2) ----

	/// <summary>ents.Create("gmod_wire_hologram") with position, angles, model and owner set and spawned (non-solid); null when it cannot be made.</summary>
	IGameEntity? CreateHologram( IGamePlayer owner, Vec3 pos, Ang ang, string model ) => null;
	/// <summary>WireLib.CanModel(ply, model, skin): util.IsValidModel and the PlayerSpawnObject hook.</summary>
	bool CanModel( IGamePlayer? ply, string model, double skin ) => true;

	// ---- http.lua (E2) ----

	/// <summary>
	/// http.Fetch(url, success(body, size), failure(error)): one of the callbacks is called later, from the engine's main
	/// thread. The default never answers (a request stays in progress until the timeout).
	/// </summary>
	void HttpFetch( string url, System.Action<string, double> onSuccess, System.Action<string> onError ) { }

	// ---- game.SinglePlayer() / file.* of the wire storage devices (hdd): the player-independent data directory ----
	bool SinglePlayer() => false;
	bool FileExists( string path ) => false;
	string? FileRead( string path ) => null;
	void FileWrite( string path, string data ) { }
	// ---- files.lua (E2): transfers to and from the player's own data directory. No IO happens in wire. ----

	/// <summary>
	/// net "wire_expression2_request_file": asks the player's client for a file. <paramref name="onData"/> is called later
	/// with the contents, or null when the client has no such file.
	/// </summary>
	void RequestFile( IGamePlayer ply, string filename, System.Action<string?> onData ) { }
	/// <summary>
	/// net "wire_expression2_file_download": writes (or appends) <paramref name="data"/> to the player's file. The default
	/// never finishes; an implementation calls <paramref name="onFinished"/> once the player has the data.
	/// </summary>
	void SendFile( IGamePlayer ply, string name, string data, bool append, System.Action onFinished ) { }
	/// <summary>net "wire_expression2_request_list": asks the player's client for the entries of a directory; <paramref name="onList"/> is called later.</summary>
	void RequestList( IGamePlayer ply, string dir, System.Action<IReadOnlyList<string>> onList ) { }

	// ---- custom/remoteupload.lua ----

	/// <summary>umsg "e2_remoteupload_request" to the player: the client opens <paramref name="filepath"/> and uploads it to <paramref name="chip"/>.</summary>
	void RemoteUploadRequest( IGamePlayer? player, IGameEntity chip, string filepath ) { }

	// ---- custom/effects.lua ----

	/// <summary>hook.Run("Expression2_CanEffect", name, chip, isPlay) ~= false.</summary>
	bool CanEffect( string name, bool isPlay ) => true;
	/// <summary>util.Effect(name, data, true, true): plays the effect for everyone.</summary>
	void PlayEffect( string name, GameEffect data ) { }
}

/// <summary>ents.FindByClass's wildcard match (a "*" matches any run of characters), case-insensitive as the engine's.</summary>
public static class WireGlob
{
	public static bool Match( string text, string pattern )
	{
		text = text.ToLowerInvariant();
		pattern = pattern.ToLowerInvariant();
		int t = 0, p = 0, star = -1, mark = 0;
		while ( t < text.Length )
		{
			if ( p < pattern.Length && pattern[p] == '*' ) { star = p++; mark = t; }
			else if ( p < pattern.Length && pattern[p] == text[t] ) { p++; t++; }
			else if ( star >= 0 ) { p = star + 1; t = ++mark; }
			else return false;
		}
		while ( p < pattern.Length && pattern[p] == '*' ) p++;
		return p == pattern.Length;
	}

	public static IReadOnlyList<IGameEntity> FilterClass( IReadOnlyList<IGameEntity> all, string pattern )
	{
		var ret = new List<IGameEntity>();
		foreach ( var e in all ) if ( e.IsValid && Match( e.ClassName, pattern ) ) ret.Add( e );
		return ret;
	}
}

/// <summary>A touch volume (SetTrigger(true) entity): Entity:StartTouch / EndTouch go to the callbacks.</summary>
public interface IGameTrigger
{
	bool IsValid { get; }
	Action<IGameEntity>? StartTouch { get; set; }
	Action<IGameEntity>? EndTouch { get; set; }
	/// <summary>SetCollisionBounds(mins, maxs) and SetPos(parent:LocalToWorld(offset)).</summary>
	void SetBounds( Vec3 mins, Vec3 maxs, Vec3 localOffset );
	void Remove();
}

/// <summary>The util.TraceLine / util.TraceHull argument table.</summary>
public sealed class TraceData
{
	public Vec3 Start { get; init; }
	public Vec3 EndPos { get; init; }
	/// <summary>Hull traces only.</summary>
	public Vec3 Mins { get; init; }
	public Vec3 Maxs { get; init; }
	/// <summary>Entities the trace ignores; null for none.</summary>
	public IReadOnlyList<IGameEntity>? Filter { get; init; }
	/// <summary>True: Filter is a whitelist, only those entities can be hit (the Wiremod trace extension).</summary>
	public bool Whitelist { get; init; }
	/// <summary>ignoreworld: the trace passes through the world.</summary>
	public bool IgnoreWorld { get; init; }
	/// <summary>The CONTENTS mask (MASK_*); null is the default MASK_SOLID.</summary>
	public int? Mask { get; init; }
}

/// <summary>
/// GMod's TraceResult table, as RANGER values carry it. A class (not a record) on purpose: like a Lua
/// table it compares by reference.
/// </summary>
public sealed class TraceResult
{
	/// <summary>The entity hit; null is NULL.</summary>
	public IGameEntity? Entity { get; init; }
	public double Fraction { get; set; }
	public double FractionLeftSolid { get; init; }
	public bool Hit { get; init; }
	public double HitBox { get; init; }
	public double HitGroup { get; init; }
	public bool HitNoDraw { get; init; }
	public bool HitNonWorld { get; init; }
	public Vec3 HitNormal { get; init; }
	public Vec3 HitPos { get; set; }
	/// <summary>Set by the ranger extension: the start of the trace before any "left solid" adjustment.</summary>
	public Vec3? RealStartPos { get; set; }
	public bool HitSky { get; init; }
	public string HitTexture { get; init; } = "";
	public bool HitWorld { get; init; }
	public double MatType { get; init; }
	/// <summary>Unit direction of the trace.</summary>
	public Vec3 Normal { get; init; }
	public double PhysicsBone { get; init; }
	public Vec3 StartPos { get; init; }
	public double SurfaceProps { get; init; }
	public bool StartSolid { get; init; }
	public bool AllSolid { get; init; }
	public double SurfaceFlags { get; init; }
	public double DispFlags { get; init; }
	public double Contents { get; init; }

	/// <summary>A trace that hit nothing: Fraction 1, HitPos at the end, "**empty**" texture.</summary>
	public static TraceResult Miss( TraceData data )
	{
		var d = data.EndPos - data.Start;
		double l = d.Length;
		return new TraceResult
		{
			Fraction = 1,
			HitPos = data.EndPos,
			StartPos = data.Start,
			Normal = l == 0 ? Vec3.Zero : d / l,
			HitTexture = "**empty**",
		};
	}
}

/// <summary>
/// The world without an engine: no entities or players, traces hit nothing, everything is allowed,
/// GMod's defaults for the physics environment.
/// </summary>
public sealed class EmptyGameWorld : IGameWorld
{
	public static readonly EmptyGameWorld Instance = new();

	public IGameEntity? GetEntity( int index ) => null;
	public IGameEntity? EntityOf( WireNode node ) => null;
	public WireNode? NodeOf( IGameEntity entity ) => null;
	public IReadOnlyList<IGameEntity> GetAll() => Array.Empty<IGameEntity>();
	public IReadOnlyList<IGamePlayer> GetAllPlayers() => Array.Empty<IGamePlayer>();
	public IReadOnlyList<IGameEntity> FindInSphere( Vec3 center, double radius ) => Array.Empty<IGameEntity>();
	public IReadOnlyList<IGameEntity> FindInBox( Vec3 mins, Vec3 maxs ) => Array.Empty<IGameEntity>();
	public TraceResult TraceLine( TraceData data ) => TraceResult.Miss( data );
	public TraceResult TraceHull( TraceData data ) => TraceResult.Miss( data );
	public bool IsInWorld( Vec3 pos ) => true;
	public int PointContents( Vec3 pos ) => 0;
	public bool CanTool( IGamePlayer player, IGameEntity ent, string toolname ) => true;
	public bool CanPhysgun( IGamePlayer player, IGameEntity ent ) => true;
	public bool CanProperty( IGamePlayer? player, IGameEntity ent, string property ) => true;
	public bool CanEditVariable( IGameEntity ent, IGamePlayer? player, string key, string value, string editType ) => true;
	public bool WireCanName( string name, IGameEntity ent, IGamePlayer? player ) => true;
	public string GetHostName() => "";
	public string GetIPAddress() => "loopback";
	public string GetMap() => "";
	public int MaxPlayers() => 1;
	public bool IsDedicated() => false;
	public string ActiveGamemode() => "";
	public string TeamGetName( int index ) => "";
	public double GetAirDensity() => 2;
	public Vec3 GetGravity() => new( 0, 0, -600 );
	public double GetMaxVelocity() => 4000;
	public IReadOnlyList<IGameEntity>? GetAllConstrainedEntities( IGameEntity ent ) => ent.IsValid ? new[] { ent } : null;
	public IGamePlayer? GetPlayerByUserID( int userID ) => null;
	public double TeamGetScore( int index ) => 0;
	public WireColor TeamGetColor( int index ) => new( 255, 255, 100, 255 );
	public IReadOnlyList<int> TeamGetAllTeams() => new[] { 0, 1001, 1002 };
	public bool CanPickup( IGamePlayer player, IGameEntity target ) => true;
	public bool CanPunt( IGamePlayer player, IGameEntity target ) => true;
	public bool CanUse( IGamePlayer player, IGameEntity target ) => true;
	public bool CanDamage( IGamePlayer player, IGameEntity target ) => true;
	public bool CanDrive( IGamePlayer player, IGameEntity target ) => true;
	/// <summary>No lists without a game (no weapons to give).</summary>
	public bool ListHasEntry( string list, string key ) => false;
	public bool PlayerGiveSWEP( IGamePlayer player, string classname ) => true;
	public IReadOnlyList<string> GetAmmoTypes() => Array.Empty<string>();
}
