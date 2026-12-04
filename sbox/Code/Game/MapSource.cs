using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sandbox;
using Wire.Gmod;
using Wire.Source;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// The Source engine side of a loaded GMod map (host only): the entity classes of the SDK (Wire.Source, LINK_ENTITY_TO_CLASS) stand on the
/// <see cref="MapEntity"/> objects of <see cref="MapLoader"/>, and the BSP's world and brush models come from S&amp;box's gmod mount.
/// </summary>
/// <remarks>
/// <see cref="SpawnEntities"/> is mapentities.cpp's MapEntity_ParseAllEntities over the lump: the factory makes each linked class, KeyValue sets
/// its datadesc fields, Spawn and Activate run in hierarchy order, and the entity is adopted onto its MapEntity object, so its pose moves the
/// object and ents.FindByClass returns the one entity. It runs before CAF starts, as the engine spawns the map before InitPostEntity.
/// <see cref="LoadGeometry"/> loads mount://gmod/maps/&lt;map&gt;.bsp.scene additively: the world model (brushes, displacements, water) with its
/// collision and materials, the brush entity models "*N", the BSP's baked lights (light, light_spot, light_environment as the mount reads them),
/// decals, the 2D sky and the ladders. Each brush model is put under the MapEntity object of its entity, so CBaseEntity::SetAbsOrigin moves it,
/// and <see cref="MapSourceSync"/> shows / hides it and makes it solid / a trigger from m_fEffects and the solid type each frame.
/// GAP: the mount builds its own game components for the map's entities (BrushDoor, ToggleBrush, LinearMover, RotatingBrush, Button,
/// PlayerTrigger, HurtTrigger, TeleportTrigger, MapRelay, MapSpawn, Prop...); they are removed, the translated SDK classes run instead.
/// Its prop_* copies are removed too (MapLoader stands them from the lump), and so is the game HUD and camera it adds.
/// GAP: CLight / CEnvLight / CSun are not linked: the lights are the mount's baked PointLight / DirectionalLight, so the "TurnOn" / "TurnOff"
/// inputs of a named light do nothing (Source switches its lightstyle). GAP: the brush geometry is loaded on the host only (no networking).
/// GAP: the mount needs the NaN displacement patch of tools/maps/bsppatch.py in the map's GMA (Source1.BspFile.ValidateGeometry refuses it).
/// </remarks>
public static class MapSource
{
	/// <summary>The mount components that stand for map entity classes: replaced by the Wire.Source classes.</summary>
	static readonly HashSet<string> Replaced = new()
	{
		"BrushDoor", "ToggleBrush", "LinearMover", "RotatingBrush", "Button", "PlayerTrigger", "HurtTrigger", "TeleportTrigger",
		"MapRelay", "MapSpawn", "Prop", "PropDamage", "PropAirDrag", "PropAnimation",
	};

	/// <summary>
	/// The IMapEntityFilter of the map load: it walks the lump in step with MapEntity_ParseAllEntities (one ShouldCreateEntity per block) and
	/// makes each entity with the factory, then adopts it onto the object MapLoader stood for that block.
	/// </summary>
	sealed class MapLoadFilter : IMapEntityFilter
	{
		readonly GmodWorld world;
		readonly SboxGameWorld game;
		readonly GameObject[] objects;
		int cursor = -1;
		public int Adopted;

		public MapLoadFilter( GmodWorld world, SboxGameWorld game, GameObject[] objects ) { this.world = world; this.game = game; this.objects = objects; }

		public bool ShouldCreateEntity( string pClassname )
		{
			cursor++;
			return CEntityFactoryDictionary.CanCreateEntityClass( pClassname );
		}

		public CBaseEntity CreateNextEntity( string pClassname )
		{
			var pEntity = MapEntitiesSrc.CreateEntityByName( pClassname );
			var go = cursor < objects.Length ? objects[cursor] : null;
			if ( pEntity != null && go.IsValid() && game.Wrap( go ) is { } backing )
			{
				world.Adopt( pEntity, backing );
				go.AddComponent<MapSourceSync>().Entity = pEntity;
				Adopted++;
			}
			return pEntity;
		}
	}

	/// <summary>
	/// MapEntity_ParseAllEntities over the lump: <paramref name="objects"/>[i] is the MapEntity object of lump block i (null when the engine
	/// removed it on spawn). -> a one line summary for the log.
	/// </summary>
	public static string SpawnEntities( Scene scene, string map, List<MapEntityData> lump, GameObject[] objects )
	{
		var system = scene.GetSystem<WireSystem>();
		var game = (SboxGameWorld)system.World.Game;
		var g = GmodWorld.For( system.World );
		g.Enter();
		var q = CEventQueue.For( g );
		q.gEntList.BrushModels.Clear();
		var modelsPath = $"maps/{map}.models";
		if ( FileSystem.Mounted.FileExists( modelsPath ) )
			q.gEntList.BrushModels.AddRange( MapEntities.ParseBrushModels( FileSystem.Mounted.ReadAllText( modelsPath ) ) );
		// the client's collision for point contents and brush model traces (c_effects.cpp enginetrace calls): tools/maps/ents.py
		var collisionPath = $"maps/{map}.collision";
		if ( FileSystem.Mounted.FileExists( collisionPath ) ) ClientEngineTrace.Load( FileSystem.Mounted.ReadAllBytes( collisionPath ).ToArray() );
		Hook( g, q, game );
		var filter = new MapLoadFilter( g, game, objects );
		var ents = MapEntitiesSrc.MapEntity_ParseAllEntities( lump, filter, true );
		return $"MapSource {map}: {ents.Count} entities of the SDK classes ({filter.Adopted} on their map objects), {q.gEntList.BrushModels.Count} brush models";
	}

	/// <summary>The engine calls of the translated classes: touch links, sounds.</summary>
	static void Hook( GmodWorld g, CEventQueue q, SboxGameWorld game )
	{
		// The engine's touchlinks of a SOLID_BSP trigger: what overlaps its brush model's collision (the trigger colliders under its object)
		var previous = g.TouchProbe;
		g.TouchProbe = e => e is CBaseEntity ? Touching( g, game, e ) : previous?.Invoke( e ) ?? Enumerable.Empty<Entity>();
		q.OnSound += ( e, ep ) => MapSourceSound.Emit( e, ep );
		q.SoundDuration = MapSourceSound.Duration;
	}

	static IEnumerable<Entity> Touching( GmodWorld g, SboxGameWorld game, Entity e )
	{
		if ( e.Backing is not SboxEntity se || !se.Go.IsValid() ) yield break;
		var seen = new HashSet<IGameEntity>();
		foreach ( var c in se.Go.GetComponentsInChildren<Collider>() )
		{
			if ( !c.IsTrigger ) continue;
			foreach ( var other in c.Touching )
			{
				if ( !other.IsValid() || other.GameObject.IsDescendant( se.Go ) || other.GameObject == se.Go ) continue;
				if ( game.Wrap( other.GameObject ) is { } o && seen.Add( o ) ) yield return g.Wrap( o );
			}
		}
	}

	/// <summary>
	/// Loads the BSP's geometry and lights from the gmod mount into the scene and puts each brush model under its entity's object.
	/// -> a one line summary for the log.
	/// </summary>
	public static async Task<string> LoadGeometry( Scene scene, string map )
	{
		await Sandbox.Mounting.Directory.Mount( "gmod" );
		var path = $"mount://gmod/maps/{map}.bsp.scene";
		// Get answers null for a mount scene nothing has loaded yet in this session (a fresh editor or game)
		var file = await ResourceLibrary.LoadAsync<SceneFile>( path );
		if ( file == null ) return $"MapSource {map}: {path} not found (is GMod mounted and the map's GMA patched with tools/maps/bsppatch.py?)";
		var before = scene.Children.ToHashSet();
		var options = new SceneLoadOptions();
		options.SetScene( file );
		options.IsAdditive = true;
		options.ShowLoadingScreen = false;
		if ( !scene.Load( options ) ) return $"MapSource {map}: loading {path} failed";
		var added = scene.Children.Where( c => !before.Contains( c ) ).ToList();

		// The mount's game HUD / camera and its copies of the props go; its entity components are replaced
		int removed = 0, stripped = 0;
		foreach ( var root in added.ToList() )
		{
			if ( root.Components.Get<ScreenPanel>( FindMode.EverythingInSelf ) != null || root.Components.Get<CameraComponent>( FindMode.EverythingInSelf ) != null || root.Components.Get<Prop>( FindMode.EverythingInSelf ) != null )
			{
				root.Destroy(); added.Remove( root ); removed++;
				continue;
			}
			var props = root.Children.FirstOrDefault( c => c.Name == "props" );
			if ( props != null ) { props.Destroy(); removed++; }
		}
		foreach ( var root in added )
		{
			root.Tags.Add( MapLoader.Tag );
			foreach ( var c in root.GetComponentsInChildren<Component>( true ).ToList() )
				if ( Replaced.Contains( c.GetType().Name ) ) { c.Destroy(); stripped++; }
		}

		// Brush model "*N" of each lump entity: the mount's object whose own renderer is .../brush_N.vmdl or whose collider is .../model_N.vphys
		// (it names objects by targetname and nests a child entity's model under its parent's, so the index is the key)
		var byModel = new Dictionary<int, GameObject>();
		foreach ( var root in added )
			foreach ( var go in Tree( root ) )
				if ( ModelIndex( go ) is int n && !byModel.ContainsKey( n ) ) byModel[n] = go;
		var mountWorld = byModel.ToDictionary( kv => kv.Key, kv => kv.Value.WorldTransform ); // before any is moved under its entity
		var models = CEventQueue.For( GmodWorld.For( scene.GetSystem<WireSystem>().World ) ).gEntList.BrushModels;
		int paired = 0, boxes = 0, unpaired = 0;
		foreach ( var me in scene.GetAllComponents<MapEntity>().ToList() )
		{
			var d = me.Data;
			var model = d?.Get( "model" ) ?? "";
			if ( !model.StartsWith( '*' ) || !int.TryParse( model.AsSpan( 1 ), out var index ) || index <= 0 ) continue;
			// placed relative to the entity as the lump spawned it, wherever the entity has moved since
			var spawn = new Transform( ToS( d.Origin ), Rot( d.Angles ) );
			if ( byModel.TryGetValue( index, out var brush ) )
			{
				brush.SetParent( me.GameObject, false );
				brush.LocalTransform = spawn.ToLocal( mountWorld[index] );
				paired++;
			}
			else if ( d.ClassName.StartsWith( "trigger_" ) && index < models.Count )
			{
				// GAP: the mount makes no model for a brush entity class it does not know (trigger_physics_trap). Its touch volume is built
				// from the model lump's bounds: exact for sb_caexian, whose *83, *87, *88, *89 are each one 6-sided axial brush equal to those
				// bounds (measured in the BSP); a brush of another shape would need its planes exported by tools/maps.
				var bm = models[index];
				var go = new GameObject( me.GameObject, true, "brush " + model );
				go.LocalTransform = Transform.Zero;
				var box = go.AddComponent<BoxCollider>();
				box.Static = true;
				box.IsTrigger = true;
				box.Center = ToS( SourceMath.Mul( SourceMath.Add( bm.Mins, bm.Maxs ), 0.5 ) );
				box.Scale = ToS( SourceMath.Sub( bm.Maxs, bm.Mins ) );
				boxes++;
			}
			else unpaired++;
		}
		foreach ( var sync in scene.GetAllComponents<MapSourceSync>() ) sync.Refresh();
		return $"MapSource {map}: {added.Count} objects from {path} ({removed} removed, {stripped} entity components replaced), "
			+ $"{paired} brush models on their entities, {boxes} trigger boxes from the model lump, {unpaired} brush entities without a model";
	}

	static IEnumerable<GameObject> Tree( GameObject go )
	{
		yield return go;
		foreach ( var c in go.Children )
			foreach ( var x in Tree( c ) ) yield return x;
	}

	/// <summary>N of the mount's brush_N.vmdl / model_N.vphys on the object itself, or null.</summary>
	static int? ModelIndex( GameObject go )
	{
		// a brush that starts off (a ToggleBrush with StartDisabled) has its renderer disabled: the default lookup skips it
		var r = go.Components.Get<ModelRenderer>( FindMode.EverythingInSelf )?.Model?.ResourcePath;
		if ( Index( r, "/brush_", ".vmdl" ) is int a ) return a;
		return Index( go.Components.Get<PhysicsCollider>( FindMode.EverythingInSelf )?.Physics?.ResourcePath, "/model_", ".vphys" );
	}

	static int? Index( string path, string prefix, string suffix )
	{
		if ( path == null || !path.EndsWith( suffix ) ) return null;
		var i = path.LastIndexOf( prefix );
		return i >= 0 && int.TryParse( path.AsSpan( i + prefix.Length, path.Length - suffix.Length - i - prefix.Length ), out var n ) ? n : null;
	}
}

/// <summary>
/// The engine's view of a Wire.Source entity on its map object: EF_NODRAW hides its brush model, the solid type and solid flags make its
/// collision solid, a trigger (FSOLID_TRIGGER) or nothing, as CCollisionProperty and the renderer read them every frame. Render color / amount
/// tint the brush (m_clrRender, kRenderNormal is opaque).
/// </summary>
public sealed class MapSourceSync : Component
{
	public CBaseEntity Entity { get; set; }

	List<ModelRenderer> renderers = new();
	List<Collider> colliders = new();
	int lastEffects = -1, lastSolid = -1, lastFlags = -1, lastMode = -1, lastSkin = -1;
	color32 lastColor;

	/// <summary>Picks up the renderers and colliders under the object (after the brush model was put under it).</summary>
	public void Refresh()
	{
		renderers = GameObject.GetComponentsInChildren<ModelRenderer>( true ).ToList();
		colliders = GameObject.GetComponentsInChildren<Collider>( true ).ToList();
		lastEffects = lastSolid = lastFlags = lastMode = lastSkin = -1;
	}

	protected override void OnUpdate()
	{
		var e = Entity;
		if ( e == null || !e.IsValid() ) return;
		if ( e.m_fEffects != lastEffects || e.m_nRenderMode != lastMode || !e.m_clrRender.Equals( lastColor ) )
		{
			lastEffects = e.m_fEffects; lastMode = e.m_nRenderMode; lastColor = e.m_clrRender;
			bool draw = !e.IsEffectActive( CBaseEntity.EF_NODRAW );
			var c = e.m_clrRender;
			var tint = new Color( c.r / 255f, c.g / 255f, c.b / 255f, e.m_nRenderMode == 0 ? 1f : c.a / 255f );
			foreach ( var r in renderers )
			{
				if ( !r.IsValid() ) continue;
				r.Enabled = draw;
				r.Tint = tint;
			}
		}
		// m_nSkin of a CBaseAnimating (the Skin input): the model's material group of that index, as MapLoader.Stand sets it at spawn
		if ( e is CBaseAnimating anim && anim.m_nSkin != lastSkin )
		{
			lastSkin = anim.m_nSkin;
			foreach ( var r in renderers )
			{
				var mdl = r.IsValid() ? r.Model : null;
				if ( mdl == null || mdl.IsError || mdl.MaterialGroupCount == 0 ) continue;
				if ( lastSkin >= 0 && lastSkin < mdl.MaterialGroupCount ) r.MaterialGroup = mdl.GetMaterialGroupName( lastSkin );
			}
		}
		if ( e.GetSolid() != lastSolid || e.m_usSolidFlags != lastFlags )
		{
			lastSolid = e.GetSolid(); lastFlags = e.m_usSolidFlags;
			bool trigger = e.IsSolidFlagSet( CBaseEntity.FSOLID_TRIGGER );
			bool on = e.GetSolid() != CBaseEntity.SOLID_NONE && (trigger || !e.IsSolidFlagSet( CBaseEntity.FSOLID_NOT_SOLID ));
			foreach ( var col in colliders )
			{
				if ( !col.IsValid() ) continue;
				col.IsTrigger = trigger;
				col.Enabled = on;
			}
		}
	}
}
