using System;
using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Source;

// mapentities.cpp (Source SDK 2013 server): creating and spawning the entities of the BSP's entity lump. The lump text is parsed by
// Gmod/MapEntities.cs (MapEntity_ParseToken); here each block becomes an entity through the LINK_ENTITY_TO_CLASS factory (Util.cs), gets its
// keyvalues (ParseMapData), and the list is spawned and activated in hierarchy order.
// GAP: point_template, templates (IsTemplate / Templates_Add), CNodeEnt and edit mode (RememberInitialEntityPositions) are not translated;
// sb_caexian has none of them. CWorld and CLight are not linked, so worldspawn and light take the "Can't init" path (the engine layer stands
// the world geometry and the baked lights from the BSP). GAP: SetParent with an attachment ("parent,attachment") has no LookupAttachment on a
// brush entity; the attachment is dropped.

/// <summary>IMapEntityFilter: lets the caller decide which entities are created and supply them.</summary>
public interface IMapEntityFilter
{
	bool ShouldCreateEntity( string pClassname );
	CBaseEntity? CreateNextEntity( string pClassname );
}

public static class MapEntitiesSrc
{
	public struct HierarchicalSpawn_t
	{
		public CBaseEntity? m_hEntity;
		public int m_nDepth;
		public CBaseEntity? m_pDeferredParent;          // attachment parents can't be set until the parents are spawned
		public string? m_pDeferredParentAttachment;     // so defer setting them up until the second pass
	}

	/// <summary>creates an entity by string name, but does not spawn it</summary>
	public static CBaseEntity? CreateEntityByName( string className )
	{
		var pNetwork = CEntityFactoryDictionary.EntityFactoryDictionary().Create( className );

		if ( pNetwork == null )
			return null;

		return pNetwork;
	}

	// parent name may have a , in it to include an attachment point
	static string? ExtractParentName( string? parentName )
	{
		if ( parentName == null || parentName.IndexOf( ',' ) < 0 )
			return parentName;

		return parentName[..parentName.IndexOf( ',' )];
	}

	/// <summary>Callback function for qsort, used to sort entities by their depth in the movement hierarchy.</summary>
	static int CompareSpawnOrder( HierarchicalSpawn_t pEnt1, HierarchicalSpawn_t pEnt2, Dictionary<string, int> g_pClassnameSpawnPriority )
	{
		if ( pEnt1.m_nDepth == pEnt2.m_nDepth )
		{
			int o1 = pEnt1.m_hEntity != null && g_pClassnameSpawnPriority.TryGetValue( pEnt1.m_hEntity.GetClassname(), out var a ) ? a : -1;
			int o2 = pEnt2.m_hEntity != null && g_pClassnameSpawnPriority.TryGetValue( pEnt2.m_hEntity.GetClassname(), out var b ) ? b : -1;
			if ( o1 < o2 )
				return 1;
			if ( o2 < o1 )
				return -1;
			return 0;
		}

		if ( pEnt1.m_nDepth > pEnt2.m_nDepth )
			return 1;

		return -1;
	}

	/// <summary>Computes the hierarchical depth of the entities to spawn..</summary>
	static int ComputeSpawnHierarchyDepth_r( CBaseEntity? pEntity )
	{
		if ( pEntity == null )
			return 1;

		if ( pEntity.m_iParent == null )
			return 1;

		var pParent = gEntList.FindEntityByName( null, ExtractParentName( pEntity.m_iParent ) );
		if ( pParent == null )
			return 1;

		if ( pParent == pEntity )
		{
			GmodWorld.Current.Wire.Log?.Invoke( $"LEVEL DESIGN ERROR: Entity {pEntity.GetDebugName()} is parented to itself!" );
			return 1;
		}

		return 1 + ComputeSpawnHierarchyDepth_r( pParent );
	}

	static CGlobalEntityList gEntList => CEventQueue.For( GmodWorld.Current ).gEntList;

	static void ComputeSpawnHierarchyDepth( int nEntities, HierarchicalSpawn_t[] pSpawnList )
	{
		// NOTE: This isn't particularly efficient, but so what? It's at the beginning of time
		// I did it this way because it simplified the parent setting in hierarchy (basically
		// eliminated questions about whether you should transform origin from global to local or not)
		for ( int nEntity = 0; nEntity < nEntities; nEntity++ )
		{
			var pEntity = pSpawnList[nEntity].m_hEntity;
			if ( pEntity != null ) // && !pEntity->IsDormant()
			{
				pSpawnList[nEntity].m_nDepth = ComputeSpawnHierarchyDepth_r( pEntity );
			}
			else
			{
				pSpawnList[nEntity].m_nDepth = 1;
			}
		}
	}

	/// <summary>
	/// The classname spawn priority (CStringRegistry: highest string ID spawns first, anything not in the list -1), then the depth sort.
	/// GAP: qsort is not stable; the order of equal entries is implementation defined. A stable sort keeps the lump order for them.
	/// </summary>
	static void SortSpawnListByHierarchy( int nEntities, HierarchicalSpawn_t[] pSpawnList )
	{
		var g_pClassnameSpawnPriority = new Dictionary<string, int>( StringComparer.OrdinalIgnoreCase );
		// this will cause the entities to be spawned in the indicated order
		// Highest string ID spawns first.  String ID is spawn priority.
		// by default, anything not in this list has priority -1
		g_pClassnameSpawnPriority["func_wall"] = 10;
		g_pClassnameSpawnPriority["scripted_sequence"] = 9;
		g_pClassnameSpawnPriority["phys_hinge"] = 8;
		g_pClassnameSpawnPriority["phys_ballsocket"] = 8;
		g_pClassnameSpawnPriority["phys_slideconstraint"] = 8;
		g_pClassnameSpawnPriority["phys_constraint"] = 8;
		g_pClassnameSpawnPriority["phys_pulleyconstraint"] = 8;
		g_pClassnameSpawnPriority["phys_lengthconstraint"] = 8;
		g_pClassnameSpawnPriority["phys_ragdollconstraint"] = 8;
		g_pClassnameSpawnPriority["info_mass_center"] = 8; // spawn these before physbox/prop_physics
		g_pClassnameSpawnPriority["trigger_vphysics_motion"] = 8; // spawn these before physbox/prop_physics

		g_pClassnameSpawnPriority["prop_physics"] = 7;
		g_pClassnameSpawnPriority["prop_ragdoll"] = 7;
		// Sort the entities (other than the world) by hierarchy depth, in order to spawn them in
		// that order. This insures that each entity's parent spawns before it does so that
		// it can properly set up anything that relies on hierarchy.
		var sorted = new List<HierarchicalSpawn_t>( pSpawnList[..nEntities] );
		var order = new List<int>();
		for ( int i = 0; i < nEntities; i++ ) order.Add( i );
		order.Sort( ( a, b ) =>
		{
			int c = CompareSpawnOrder( sorted[a], sorted[b], g_pClassnameSpawnPriority );
			return c != 0 ? c : a.CompareTo( b );
		} );
		for ( int i = 0; i < nEntities; i++ ) pSpawnList[i] = sorted[order[i]];
	}

	static void SetupParentsForSpawnList( int nEntities, HierarchicalSpawn_t[] pSpawnList )
	{
		for ( int nEntity = nEntities - 1; nEntity >= 0; nEntity-- )
		{
			var pEntity = pSpawnList[nEntity].m_hEntity;
			if ( pEntity != null )
			{
				if ( pEntity.m_iParent != null && pEntity.m_iParent.IndexOf( ',' ) >= 0 )
				{
					var comma = pEntity.m_iParent.IndexOf( ',' );
					string pAttachmentName = pEntity.m_iParent[(comma + 1)..];
					pEntity.m_iParent = pEntity.m_iParent[..comma];
					var pParent = gEntList.FindEntityByName( null, pEntity.m_iParent );

					// setparent in the spawn pass instead - so the model will have been set & loaded
					pSpawnList[nEntity].m_pDeferredParent = pParent;
					pSpawnList[nEntity].m_pDeferredParentAttachment = pAttachmentName;
				}
				else
				{
					var pParent = gEntList.FindEntityByName( null, pEntity.m_iParent );

					if ( pParent != null )
					{
						pEntity.SetParent( pParent );
					}
				}
			}
		}
	}

	static void SpawnAllEntities( int nEntities, HierarchicalSpawn_t[] pSpawnList, bool bActivateEntities )
	{
		int nEntity;
		for ( nEntity = 0; nEntity < nEntities; nEntity++ )
		{
			var pEntity = pSpawnList[nEntity].m_hEntity;

			if ( pSpawnList[nEntity].m_pDeferredParent != null && pEntity != null )
			{
				// GAP: iAttachment = pAnim->LookupAttachment( m_pDeferredParentAttachment ); the shim parents to the entity itself
				var pParent = pSpawnList[nEntity].m_pDeferredParent;
				pEntity.SetParent( pParent );
			}
			if ( pEntity != null )
			{
				if ( pEntity.DispatchSpawn() < 0 )
				{
					for ( int i = nEntity + 1; i < nEntities; i++ )
					{
						// this is a child object that will be deleted now
						if ( pSpawnList[i].m_hEntity != null && !pSpawnList[i].m_hEntity!.IsValid() )
						{
							pSpawnList[i].m_hEntity = null;
						}
					}
					// Remove the entity from the spawn list
					pSpawnList[nEntity].m_hEntity = null;
				}
			}
		}

		if ( bActivateEntities )
		{
			for ( nEntity = 0; nEntity < nEntities; nEntity++ )
			{
				var pEntity = pSpawnList[nEntity].m_hEntity;

				if ( pEntity != null )
				{
					pEntity.ActivateSrc();
				}
			}
		}
	}

	/// <summary>
	/// Only called on BSP load. Parses and spawns all the entities in the BSP. -> the entities created, in lump order (the spawn list).
	/// </summary>
	public static List<CBaseEntity> MapEntity_ParseAllEntities( IEnumerable<MapEntityData> pMapData, IMapEntityFilter? pFilter, bool bActivateEntities )
	{
		var pSpawnList = new List<HierarchicalSpawn_t>();
		var created = new List<CBaseEntity>();

		//  Loop through all entities in the map data, creating each.
		foreach ( var entData in pMapData )
		{
			//
			// Parse the entity and add it to the spawn list.
			//
			var pEntity = MapEntity_ParseEntity( entData, pFilter );
			if ( pEntity == null )
				continue;

			created.Add( pEntity );

			// Queue up this entity for spawning
			pSpawnList.Add( new HierarchicalSpawn_t { m_hEntity = pEntity, m_nDepth = 0, m_pDeferredParentAttachment = null, m_pDeferredParent = null } );
		}

		var arr = pSpawnList.ToArray();
		SpawnHierarchicalList( arr.Length, arr, bActivateEntities );
		return created;
	}

	public static void SpawnHierarchicalList( int nEntities, HierarchicalSpawn_t[] pSpawnList, bool bActivateEntities )
	{
		// Compute the hierarchical depth of all entities hierarchically attached
		ComputeSpawnHierarchyDepth( nEntities, pSpawnList );

		// Sort the entities (other than the world) by hierarchy depth, in order to spawn them in
		// that order. This insures that each entity's parent spawns before it does so that
		// it can properly set up anything that relies on hierarchy.
		SortSpawnListByHierarchy( nEntities, pSpawnList );

		// Set up entity movement hierarchy in reverse hierarchy depth order. This allows each entity
		// to use its parent's world spawn origin to calculate its local origin.
		SetupParentsForSpawnList( nEntities, pSpawnList );

		// Spawn all the entities in hierarchy depth order so that parents spawn before their children.
		SpawnAllEntities( nEntities, pSpawnList, bActivateEntities );
	}

	/// <summary>Takes a block of character data as the input. -> the newly constructed entity, NULL on failure.</summary>
	public static CBaseEntity? MapEntity_ParseEntity( MapEntityData entData, IMapEntityFilter? pFilter )
	{
		string className = entData.ClassName;
		if ( !entData.Has( "classname" ) )
		{
			throw new FormatException( "classname missing from entity!" );
		}

		CBaseEntity? pEntity = null;
		if ( pFilter == null || pFilter.ShouldCreateEntity( className ) )
		{
			//
			// Construct via the LINK_ENTITY_TO_CLASS factory.
			//
			if ( pFilter != null )
				pEntity = pFilter.CreateNextEntity( className );
			else
				pEntity = CreateEntityByName( className );

			//
			// Set up keyvalues.
			//
			if ( pEntity != null )
			{
				pEntity.ParseMapData( entData );
			}
			else
			{
				GmodWorld.Current.Wire.Log?.Invoke( $"Can't init {className}" );
			}
		}

		return pEntity;
	}
}
