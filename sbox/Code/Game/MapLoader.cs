using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Gmod;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// An entity of a GMod map's entity lump: <see cref="SboxEntity"/> answers GetClass, GetName and GetKeyValues from it, so the translated Lua
/// that reads the map (Spacebuild's Register_Sun / Register_Environments, CAP's FindGates) finds it with ents.FindByClass / FindByName.
/// </summary>
public sealed class MapEntity : Component
{
	public MapEntityData Data { get; set; }
	/// <summary>GetClass() after the engine's Spawn (<see cref="MapEntities.SpawnedClassName"/>).</summary>
	public string ClassName => Data == null ? "" : MapEntities.SpawnedClassName( Data );
}

/// <summary>A prop_static of a loaded map: drawn and solid, but no entity (ents.* never returns it, as in Source).</summary>
public sealed class MapStaticProp : Component
{
	[Property] public string Model { get; set; }
}

/// <summary>Stands a GMod map's entities in an S&amp;box scene (host only), as the engine's MapEntity_ParseAllEntities and the class Spawns do.</summary>
/// <remarks>
/// Reads maps/&lt;map&gt;.ents (the BSP's entity lump) and maps/&lt;map&gt;.props (its static props), both written by tools/maps/ents.py.
/// Every lump entity the engine keeps after Spawn becomes a root GameObject with a <see cref="MapEntity"/>, at its origin and angles.
/// prop_dynamic(_override) and prop_physics(_multiplayer) get their model, skin, color, scale, shadows and collision as props.cpp sets them.
/// Then CAF starts (sv_caf_autostart: hook InitPostEntity), which runs Spacebuild's Register_Sun and Register_Environments over them, like a
/// GMod server starting on the map.
/// The engine classes the SDK links (func_door, func_button, triggers, logic_relay, ambient_generic...) are made, spawned and adopted onto these
/// objects by <see cref="MapSource.SpawnEntities"/>, with their I/O; the BSP's brush geometry and lights come from <see cref="MapSource.LoadGeometry"/>.
/// GAP: prop_dynamic DefaultAnim / RandomAnimation are not played (CDynamicProp::PropSetAnim). GAP: static prop lighting flags (0x40, 0x80)
/// and fade distances have no S&amp;box counterpart. GAP: a model missing from AssetManifest stands without a renderer (GMod draws its ERROR
/// model), and a model without a .phy hull is not solid.
/// </remarks>
public static class MapLoader
{
	public const string Tag = "gmod_map";

	// props_shared.h
	const int SF_PHYSPROP_START_ASLEEP = 0x1, SF_PHYSPROP_MOTIONDISABLED = 0x8;
	// props.h
	const int SF_DYNAMICPROP_DISABLE_COLLISION = 256;
	// gamebspfile.h
	const int STATIC_PROP_NO_DRAW = 0x4, STATIC_PROP_NO_SHADOW = 0x10;
	// const.h SolidType_t
	const int SOLID_NONE = 0, SOLID_BBOX = 2, SOLID_VPHYSICS = 6;

	/// <summary>Loads the map's entities into the scene. -> a one line summary for the log.</summary>
	public static string Load( Scene scene, string map )
	{
		var entsPath = $"maps/{map}.ents";
		if ( !FileSystem.Mounted.FileExists( entsPath ) ) return $"MapLoader: {entsPath} not found";
		var system = scene.GetSystem<WireSystem>();
		var world = system.World;
		system.Game.LoadedMap = map;

		int ents = 0, removed = 0, props = 0, noModel = 0, noHull = 0;
		var lump = MapEntities.Parse( FileSystem.Mounted.ReadAllText( entsPath ) );
		var objects = new GameObject[lump.Count];
		for ( int i = 0; i < lump.Count; i++ )
		{
			var e = lump[i];
			if ( MapEntities.RemovedOnSpawn( e ) ) { removed++; continue; }
			var cls = MapEntities.SpawnedClassName( e );
			var go = new GameObject( true, e.TargetName.Length > 0 ? $"{cls} {e.TargetName}" : cls );
			go.Tags.Add( Tag );
			go.WorldPosition = ToS( e.Origin );
			go.WorldRotation = Rot( e.Angles );
			go.AddComponent<MapEntity>().Data = e;
			objects[i] = go;
			ents++;
			// GM:PlayerSelectSpawn (base/gamemode/player.lua) picks among ents.FindByClass( "info_player_start" ), "info_player_deathmatch"...,
			// and returns one with spawnflag 1 (master) first. The player here is the Sandbox gamemode's, which spawns at SpawnPoint components
			// (GameManager.FindSpawnLocation), so these get one; master = higher Priority. GAP: base/gamemode/player.lua is not in sources/, only the
			// two classes above are bridged, and IsSpawnpointSuitable is Sandbox's SpawnPlacement clearance check.
			if ( e.ClassName is "info_player_start" or "info_player_deathmatch" )
				go.AddComponent<SpawnPoint>().Priority = (MapEntities.Atoi( e.Get( "spawnflags" ) ) & 1) != 0 ? 1 : 0;
			if ( e.ClassName is "prop_dynamic" or "prop_dynamic_override" or "prop_physics" or "prop_physics_override" or "prop_physics_multiplayer" )
			{
				props++;
				var r = Stand( go, e.Get( "model" ), MapEntities.Atoi( e.Get( "skin" ) ) );
				if ( r == null ) { noModel++; continue; }
				var c = MapEntities.StringToColor32( e.Has( "rendercolor" ) ? e.Get( "rendercolor" ) : "255 255 255" );
				r.Tint = new Color( c[0] / 255f, c[1] / 255f, c[2] / 255f, (e.Has( "renderamt" ) ? (byte)MapEntities.Atoi( e.Get( "renderamt" ) ) : 255) / 255f );
				if ( MapEntities.Atoi( e.Get( "disableshadows" ) ) != 0 ) r.RenderType = ModelRenderer.ShadowRenderType.Off; // EF_NOSHADOW
				if ( e.Has( "modelscale" ) ) go.WorldScale = (float)MapEntities.Atof( e.Get( "modelscale" ) );
				var flags = MapEntities.Atoi( e.Get( "spawnflags" ) );
				if ( e.ClassName.StartsWith( "prop_dynamic" ) )
				{
					// CDynamicProp: MOVETYPE_PUSH, no physics simulation; "solid" 0 is not solid (SOLID_OBB + FSOLID_NOT_SOLID)
					var solid = e.Has( "solid" ) ? MapEntities.Atoi( e.Get( "solid" ) ) : SOLID_NONE;
					if ( (flags & SF_DYNAMICPROP_DISABLE_COLLISION) == 0 && !Collide( go, r.Model, solid ) ) noHull++;
					if ( MapEntities.Atoi( e.Get( "StartDisabled" ) ) != 0 ) r.Enabled = false; // EF_NODRAW
				}
				else
				{
					// CPhysicsProp::CreateVPhysics: asleep with SF_PHYSPROP_START_ASLEEP; EnableMotion(false) with SF_PHYSPROP_MOTIONDISABLED,
					// or while it waits for damagetoenablemotion / forcetoenablemotion
					if ( !Collide( go, r.Model, SOLID_VPHYSICS ) ) { noHull++; }
					else
					{
						var body = go.AddComponent<Rigidbody>();
						body.MotionEnabled = !((flags & SF_PHYSPROP_MOTIONDISABLED) != 0 || MapEntities.Atoi( e.Get( "damagetoenablemotion" ) ) > 0
							|| MapEntities.Atof( e.Get( "forcetoenablemotion" ) ) > 0);
						if ( (flags & SF_PHYSPROP_START_ASLEEP) != 0 ) body.Sleeping = true;
					}
				}
				go.NetworkSpawn( true, null );
			}
		}

		int statics = 0, staticNoModel = 0;
		var propsPath = $"maps/{map}.props";
		if ( FileSystem.Mounted.FileExists( propsPath ) )
		{
			foreach ( var p in MapEntities.ParseStaticProps( FileSystem.Mounted.ReadAllText( propsPath ) ) )
			{
				var go = new GameObject( true, "prop_static " + p.Model );
				go.Tags.Add( Tag );
				go.WorldPosition = ToS( p.Origin );
				go.WorldRotation = Rot( p.Angles );
				go.AddComponent<MapStaticProp>().Model = p.Model;
				statics++;
				var r = Stand( go, p.Model, p.Skin );
				if ( r == null ) { staticNoModel++; continue; }
				if ( (p.Flags & STATIC_PROP_NO_SHADOW) != 0 ) r.RenderType = ModelRenderer.ShadowRenderType.Off;
				if ( (p.Flags & STATIC_PROP_NO_DRAW) != 0 ) r.Enabled = false;
				if ( !Collide( go, r.Model, p.Solid ) ) noHull++;
				go.NetworkSpawn( true, null );
			}
		}

		// the engine classes of the lump (func_*, trigger_*, logic_*, ambient_generic...) spawn with the map, before InitPostEntity
		var source = MapSource.SpawnEntities( scene, map, lump, objects );

		// sv_caf_autostart.lua runs when the server starts, after the map's entities: CAF.Start, Spacebuild __AutoStart (Register_Sun, Register_Environments)
		string caf;
		if ( world.Globals.ContainsKey( Wire.Space.Caf.CAF2.GlobalKey ) )
			caf = "CAF had already started in this scene: Register_Environments ran before the map's entities and did not see them";
		else
		{
			GmodWorld.For( world ).Enter();
			Wire.Space.Caf.CAF2.Of( world );
			caf = "CAF started";
		}
		return $"MapLoader {map}: {ents} entities ({removed} removed on spawn), {props} props ({noModel} without a converted model), "
			+ $"{statics} static props ({staticNoModel} without a converted model), {noHull} solid without a hull; {caf}. {source}";
	}

	/// <summary>Destroys what <see cref="Load"/> stood (tag <see cref="Tag"/>). -> the number of objects.</summary>
	public static int Unload( Scene scene )
	{
		// UTIL_Remove of the engine classes MapSource stood on the objects, so they leave the entity list with them
		foreach ( var sync in scene.GetAllComponents<MapSourceSync>().ToList() ) sync.Entity?.Remove();
		var gone = scene.GetAllObjects( false ).Where( g => g.Parent == scene && g.Tags.Has( Tag ) ).ToList();
		foreach ( var g in gone ) g.Destroy();
		scene.GetSystem<WireSystem>().Game.LoadedMap = null;
		return gone.Count;
	}

	/// <summary>The model renderer of a prop (skin = the material group of that index), or null when the model has no converted copy.</summary>
	static ModelRenderer Stand( GameObject go, string original, int skin )
	{
		var path = Wire.Menu.AssetManifest.Resolve( original );
		var mdl = path != null ? Model.Load( path ) : null;
		if ( mdl == null || mdl.IsError ) return null;
		var r = go.AddComponent<ModelRenderer>();
		r.Model = mdl;
		if ( skin > 0 && skin < mdl.MaterialGroupCount ) r.MaterialGroup = mdl.GetMaterialGroupName( skin );
		return r;
	}

	/// <summary>The collision of a SolidType_t. -> false when SOLID_VPHYSICS has no hull in the model.</summary>
	static bool Collide( GameObject go, Model mdl, int solid )
	{
		if ( solid == SOLID_VPHYSICS )
		{
			if ( !(mdl.Physics?.Parts.Count > 0) ) return false;
			go.AddComponent<ModelCollider>().Model = mdl;
		}
		else if ( solid == SOLID_BBOX )
		{
			var box = go.AddComponent<BoxCollider>();
			box.Scale = mdl.Bounds.Size;
			box.Center = mdl.Bounds.Center;
		}
		return true;
	}
}

/// <summary>Put in a scene to load a GMod map's entities into it when it starts (host only).</summary>
public sealed class GmodMap : Component
{
	/// <summary>The map name: Assets/maps/&lt;Map&gt;.ents and .props.</summary>
	[Property] public string Map { get; set; } = "sb_caexian";

	/// <summary>Whether to load the BSP's world, brush models and lights from the gmod mount (<see cref="MapSource.LoadGeometry"/>).</summary>
	[Property] public bool Geometry { get; set; } = true;

	/// <summary>Whether to respawn every connected player once the map stands (changelevel: players spawn into the new map).</summary>
	[Property] public bool RespawnPlayers { get; set; }

	protected override async void OnStart()
	{
		if ( !Networking.IsHost ) return;
		Log.Info( MapLoader.Load( Scene, Map ) );
		if ( Geometry ) Log.Info( await MapSource.LoadGeometry( Scene, Map ) );
		if ( !RespawnPlayers ) return;
		// the scene's own system (with GameManager.Current after the await no player was respawned, measured)
		var gm = Scene.GetSystem<GameManager>();
		// GameManager.Respawn destroys the old player and spawns at once, but Destroy is deferred and SpawnPlayer still finds that Player for the
		// owner and returns null (measured: "respawned at nowhere" with the player gone). Destroy first, let the frame end, then respawn.
		foreach ( var c in Connection.All ) { var old = Player.FindForConnection( c ); if ( old.IsValid() ) old.GameObject.Destroy(); }
		await Task.Frame();
		foreach ( var c in Connection.All ) Log.Info( $"gmod_map: respawned {c.DisplayName} at {gm?.Respawn( c )?.WorldPosition.ToString() ?? "nowhere"}" );
	}

	/// <summary>
	/// changelevel for a GMod map inside the running game: Play always starts facepunch.sandbox's scenes/sandbox.scene with its DefaultMap and
	/// ignores the addon's scene, so this switches the running scene over. Disables the s&amp;box map (MapInstance), removes a GMod map loaded
	/// before, loads &lt;map&gt; with its geometry and respawns the players at its spawn points.
	/// </summary>
	[ConCmd( "gmod_map", ConVarFlags.Server )]
	public static void ChangeLevel( string map )
	{
		var scene = Game.ActiveScene;
		if ( scene == null || !Networking.IsHost ) return;
		if ( !FileSystem.Mounted.FileExists( $"maps/{map}.ents" ) ) { Log.Warning( $"gmod_map: maps/{map}.ents not found" ); return; }
		foreach ( var m in scene.GetAllComponents<MapInstance>().ToList() ) m.GameObject.Enabled = false;
		foreach ( var old in scene.GetAllComponents<GmodMap>().ToList() ) old.GameObject.Destroy();
		// a player standing on the map ends up parented under it (measured: under sb_caexian.bsp), and Unload would destroy it with the map
		foreach ( var p in scene.GetAll<Player>().ToList() ) if ( p.GameObject.Parent != scene ) p.GameObject.SetParent( null, true );
		Log.Info( $"gmod_map: removed {MapLoader.Unload( scene )} objects of the previous GMod map" );
		var go = new GameObject( true, $"GmodMap {map}" ) { NetworkMode = NetworkMode.Never };
		var gm = go.Components.Create<GmodMap>( false );
		gm.Map = map;
		gm.RespawnPlayers = true;
		gm.Enabled = true;
	}
}
