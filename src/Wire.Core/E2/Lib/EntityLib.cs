using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.E2.Lib;

/// <summary>
/// core/entity.lua, plus the entity helpers of e2lib.lua / wirelib.lua the other libraries share (getOwner,
/// isOwner, isFriend, canModifyPlayer, validPhysics, setMaterial, clampForce, CanProperty, triggerEvent).
/// <para>
/// ENTITY values are <see cref="WireEntityRef"/>s whose target is an <see cref="IGameEntity"/> or a
/// <see cref="WireNode"/> (a chip or gate, resolved through the world's <see cref="IGameWorld.EntityOf"/>); one
/// that does not resolve to an engine entity is NULL. Entities handed back to E2 go through <see cref="Ref(IGameWorld, IGameEntity?)"/>,
/// so an entity carrying a wire node compares equal to a reference to the node.
/// </para>
/// <para>
/// The server-global file locals (trailedEntsAmount, enttbls, the CallOnRemove tables, the sun) are kept per
/// world in <see cref="WireWorld.Globals"/>. The engine hooks are the public static entry points below; the
/// engine layer calls them where it has the signal.
/// </para>
/// </summary>
public static class EntityLib
{
	const string File = "entities/gmod_wire_expression2/core/entity.lua:";

	// ---- convars (their defaults) ----

	/// <summary>wire_expression2_entity_trails_max: trails a player can have (shared between their E2s), 0 disables.</summary>
	public static int TrailsMax = 30;
	/// <summary>wire_expression2_entity_ignite_enabled.</summary>
	public static bool IgniteEnabled = true;
	/// <summary>wire_expression2_entity_ignite_length_max: seconds (60 * 60 * 100).</summary>
	public static double IgniteLengthMax = 360000;
	/// <summary>wire_expression2_entity_ignite_radius_max.</summary>
	public static double IgniteRadiusMax = 500;

	// ---- per-world state ----

	sealed class Store
	{
		/// <summary>Entity.OnDieFunctions: CallOnRemove callbacks by entity, then by name.</summary>
		public readonly Dictionary<IGameEntity, Dictionary<string, Action<IGameEntity>>> OnRemove = new();
		/// <summary>trailedEntsAmount[SteamID][ent] = true (insertion ordered).</summary>
		public readonly Dictionary<string, List<IGameEntity>> Trailed = new();
		/// <summary>ent._lastTrailSet.</summary>
		public readonly Dictionary<IGameEntity, double> LastTrailSet = new();
		/// <summary>enttbls[uid][ent][key] = value.</summary>
		public Dictionary<string, Dictionary<IGameEntity, Dictionary<string, object>>> EntTbls = new();
		public bool SunLooked;
		public IGameEntity? Sun;
	}

	static readonly WireWorld FallbackWorld = new();

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "entity", out var st ) ) w.Globals["entity"] = st = new Store();
		return (Store)st;
	}

	// ---- shared helpers ----

	/// <summary>The chip's world (a chipless context gets a private one).</summary>
	public static WireWorld World( E2Context s ) => s.Entity?.World ?? FallbackWorld;

	/// <summary>The chip's game world, or the empty one.</summary>
	public static IGameWorld Game( E2Context s ) => s.Entity?.World.GameOrEmpty ?? EmptyGameWorld.Instance;

	/// <summary>An ENTITY value (or a bare entity) as the engine entity: null for NULL or a wire node without one.</summary>
	public static IGameEntity? Resolve( object? v )
	{
		var target = v switch
		{
			WireEntityRef r => r.Target,
			IWireEntity e => e,
			_ => null,
		};
		return target switch
		{
			IGameEntity g => g,
			WireNode n => n.World.Game?.EntityOf( n ),
			_ => null,
		};
	}

	/// <summary>IsValid(ent).</summary>
	public static bool Valid( IGameEntity? e ) => e != null && e.IsValid;

	/// <summary>
	/// An engine entity as an ENTITY value: the reference to its wire node when it carries one, so it equals the
	/// references gates and chips pass around; NULL for null.
	/// </summary>
	public static WireEntityRef Ref( IGameWorld game, IGameEntity? e )
	{
		if ( e == null ) return WireEntityRef.Null;
		return game.NodeOf( e ) is { } n ? WireEntityRef.Of( n ) : WireEntityRef.Of( e );
	}

	/// <summary><see cref="Ref(IGameWorld, IGameEntity?)"/> in the chip's game world.</summary>
	public static WireEntityRef Ref( E2Context s, IGameEntity? e ) => Ref( Game( s ), e );

	/// <summary>game.GetWorld(): the engine's entity 0, or the <see cref="GameWorldEntity"/> sentinel.</summary>
	public static IGameEntity WorldEntity( IGameWorld game ) => game.GetEntity( 0 ) ?? GameWorldEntity.Instance;

	/// <summary>self.entity as an engine entity (null for a chipless context).</summary>
	public static IGameEntity? ChipEntity( E2Context s ) => s.Entity == null ? null : Game( s ).EntityOf( s.Entity );

	/// <summary>self.player when it is a player (null otherwise).</summary>
	public static IGamePlayer? Player( E2Context s ) => s.Player as IGamePlayer;

	/// <summary>checkOwner(self): IsValid(self.player).</summary>
	public static bool CheckOwner( E2Context s ) => s.Player is IGamePlayer p && p.IsValid;

	/// <summary>
	/// E2Lib.getOwner(self, entity): self.player for the chip and the player themselves, else the entity's valid
	/// owner (<see cref="IGameEntity.GetPlayer"/> stands for GetPlayer, the undo tables, GetOwner and CPPI), else null.
	/// </summary>
	public static object? GetOwner( E2Context s, IGameEntity? e )
	{
		if ( e == null ) return null;
		if ( ReferenceEquals( e, s.Player ) ) return s.Player;
		if ( s.Entity != null && ReferenceEquals( e, ChipEntity( s ) ) ) return s.Player;
		var ply = e.GetPlayer();
		return ply != null && ply.IsValid ? ply : null;
	}

	/// <summary>E2Lib.isFriend(owner, player): owner == player (no CPPI friends).</summary>
	public static bool IsFriend( object? owner, object? player ) => ReferenceEquals( owner, player );

	/// <summary>E2Lib.isOwner(self, entity): always true in single player (game.SinglePlayer(), maxplayers 1).</summary>
	public static bool IsOwner( E2Context s, IGameEntity? e )
	{
		if ( Game( s ).MaxPlayers() == 1 ) return true;
		var owner = GetOwner( s, e );
		if ( owner is not IWireEntity w || !w.IsValid ) return false;
		return IsFriend( owner, s.Player );
	}

	/// <summary>E2Lib.canModifyPlayer(self, ply): the chip's owner, or a player in a seat the chip's owner owns.</summary>
	public static bool CanModifyPlayer( E2Context s, IGameEntity? ply )
	{
		if ( ReferenceEquals( ply, s.Player ) ) return true;
		if ( !Valid( ply ) ) return false;
		if ( !ply!.IsPlayer() || ply is not IGamePlayer p ) return false;
		var vehicle = p.GetVehicle();
		if ( !Valid( vehicle ) ) return false;
		return IsOwner( s, vehicle );
	}

	/// <summary>E2Lib.validPhysics(entity): valid, not the world, MOVETYPE_VPHYSICS and a valid physics object.</summary>
	public static bool ValidPhysics( IGameEntity? e )
	{
		if ( !Valid( e ) ) return false;
		if ( e!.IsWorld() ) return false;
		if ( e.GetMoveType() != 6 ) return false;
		return e.GetPhysicsObject() is { IsValid: true };
	}

	static readonly HashSet<string> MaterialBlacklist = new() { "pp/copy", "engine/writez", "debug/debugluxels", "effects/ar2_altfire1" };

	/// <summary>WireLib.IsValidMaterial(material): the first 260 characters, or "" for a blacklisted material.</summary>
	public static string IsValidMaterial( string material )
	{
		material = Lua.Sub( material, 1, 260 );
		var path = StripExtension( NormalizedFilepath( Lua.Lower( material ) ) );
		return MaterialBlacklist.Contains( path ) ? "" : material;
	}

	/// <summary>string.GetNormalizedFilepath (wireshared.lua): cut at NUL, split on / and \, drop "." and "", resolve "..".</summary>
	public static string NormalizedFilepath( string path )
	{
		int nul = path.IndexOf( '\0' );
		if ( nul >= 0 ) path = path.Substring( 0, nul );
		var parts = new List<string>( path.Split( '/', '\\' ) );
		int i = 0;
		while ( i < parts.Count )
		{
			if ( parts[i] == "." || parts[i] == "" ) parts.RemoveAt( i );
			else if ( parts[i] == ".." )
			{
				parts.RemoveAt( i );
				if ( i > 0 ) { i--; parts.RemoveAt( i ); }
			}
			else i++;
		}
		return string.Join( "/", parts );
	}

	/// <summary>string.StripExtension: path:match(".+()%.%w+$") (an ASCII alphanumeric extension after a non-leading dot).</summary>
	public static string StripExtension( string path )
	{
		int dot = path.LastIndexOf( '.' );
		if ( dot < 1 || dot == path.Length - 1 ) return path;
		for ( int k = dot + 1; k < path.Length; k++ )
		{
			char c = path[k];
			if ( !((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) ) return path;
		}
		return path.Substring( 0, dot );
	}

	/// <summary>E2Lib.setMaterial(ent, material) (no duplicator modifier).</summary>
	public static void SetMaterial( IGameEntity ent, string material ) => ent.SetMaterial( IsValidMaterial( material ) );

	/// <summary>E2Lib.setSubMaterial(ent, index, material): index clamped to 0..255 (no duplicator modifier).</summary>
	public static void SetSubMaterial( IGameEntity ent, double index, string material )
	{
		index = G.Clamp( index, 0, 255 );
		ent.SetSubMaterial( Lua.ToInt( index ), IsValidMaterial( material ) );
	}

	/// <summary>WireLib.clampForce(v): each component clamped to +-100000 * MaxVelocity (NaN becomes the lower limit).</summary>
	public static Vec3 ClampForce( IGameWorld game, Vec3 v )
	{
		double max = 100000 * game.GetMaxVelocity(), min = -max;
		return new Vec3( G.Clamp( v.X, min, max ), G.Clamp( v.Y, min, max ), G.Clamp( v.Z, min, max ) );
	}

	/// <summary>WireLib.CanProperty(self.player, ent, property).</summary>
	public static bool CanProperty( E2Context s, IGameEntity ent, string property ) => Game( s ).CanProperty( Player( s ), ent, property );

	/// <summary>
	/// ent:CallOnRemove(name, fn): runs <paramref name="fn"/> when <see cref="EntityRemoved"/> reports the entity;
	/// a second registration under the same name replaces the first.
	/// </summary>
	public static void CallOnRemove( WireWorld w, IGameEntity ent, string name, Action<IGameEntity> fn )
	{
		var st = StoreOf( w );
		if ( !st.OnRemove.TryGetValue( ent, out var fns ) ) st.OnRemove[ent] = fns = new();
		fns[name] = fn;
	}

	/// <summary>ent:RemoveCallOnRemove(name).</summary>
	public static void RemoveCallOnRemove( WireWorld w, IGameEntity ent, string name )
	{
		if ( StoreOf( w ).OnRemove.TryGetValue( ent, out var fns ) ) fns.Remove( name );
	}

	/// <summary>
	/// E2Lib.triggerEvent(name, args) for one world: every listening chip of that world, from the last to start
	/// listening to the first. Entity arguments may be given as <see cref="IGameEntity"/> (made into references here).
	/// </summary>
	public static void TriggerEvent( WireWorld w, string name, object?[] args, E2Chip? omit = null )
	{
		for ( int k = 0; k < args.Length; k++ )
			if ( args[k] is IGameEntity e ) args[k] = Ref( w.GameOrEmpty, e );
		var registries = new List<E2Registry>();
		foreach ( var n in w.Nodes )
			if ( n is E2Chip c && !registries.Contains( c.Registry ) ) registries.Add( c.Registry );
		foreach ( var r in registries )
		{
			if ( !r.Events.TryGetValue( name, out var evt ) ) continue;
			var listening = evt.Listening;
			for ( int i = listening.Count - 1; i >= 0; i-- )
			{
				if ( i >= listening.Count ) continue;
				var chip = listening[i];
				if ( chip == omit ) continue;
				if ( chip.World == w ) chip.ExecuteEvent( name, (object?[])args.AsSpan().ToArray() );
			}
		}
	}

	// ---- engine hooks ----

	/// <summary>
	/// hook "EntityRemoved": the entity's CallOnRemove functions (GMod's own EntityRemoved handler), then the
	/// "entityRemoved" event.
	/// </summary>
	public static void EntityRemoved( WireWorld w, IGameEntity ent )
	{
		FindLib.EntityRemoved( w, ent );
		BoneLib.EntityRemoved( w, ent );
		ChatLib.EntityRemoved( w, ent );
		var st = StoreOf( w );
		if ( st.OnRemove.TryGetValue( ent, out var fns ) )
		{
			st.OnRemove.Remove( ent );
			foreach ( var fn in new List<Action<IGameEntity>>( fns.Values ) ) fn( ent );
		}
		st.LastTrailSet.Remove( ent );
		TriggerEvent( w, "entityRemoved", new object?[] { ent } );
	}

	/// <summary>hook "OnEntityCreated": the "entityCreated" event a tick later (timer.Simple(0)), valid entities only.</summary>
	public static void EntityCreated( WireWorld w, IGameEntity ent )
	{
		if ( !Valid( ent ) ) return;
		w.Timers.Simple( 0, () => TriggerEvent( w, "entityCreated", new object?[] { ent } ) );
	}

	/// <summary>hook "PlayerLeaveVehicle": the "playerLeftVehicle" event.</summary>
	public static void PlayerLeaveVehicle( WireWorld w, IGamePlayer ply, IGameEntity vehicle )
		=> TriggerEvent( w, "playerLeftVehicle", new object?[] { ply, vehicle } );

	/// <summary>hook "PlayerEnteredVehicle": the "playerEnteredVehicle" event.</summary>
	public static void PlayerEnteredVehicle( WireWorld w, IGamePlayer ply, IGameEntity vehicle )
		=> TriggerEvent( w, "playerEnteredVehicle", new object?[] { ply, vehicle } );

	/// <summary>hook "PhysgunPickup": the "playerPhysgunPickup" event.</summary>
	public static void PhysgunPickup( WireWorld w, IGamePlayer ply, IGameEntity ent )
		=> TriggerEvent( w, "playerPhysgunPickup", new object?[] { ply, ent } );

	/// <summary>hook "PhysgunDrop": the "playerPhysgunDrop" event.</summary>
	public static void PhysgunDrop( WireWorld w, IGamePlayer ply, IGameEntity ent )
		=> TriggerEvent( w, "playerPhysgunDrop", new object?[] { ply, ent } );

	/// <summary>hook "GravGunOnPickedUp": the "playerGravGunPickup" event.</summary>
	public static void GravGunOnPickedUp( WireWorld w, IGamePlayer ply, IGameEntity ent )
		=> TriggerEvent( w, "playerGravGunPickup", new object?[] { ply, ent } );

	/// <summary>hook "GravGunOnDropped": the "playerGravGunDrop" event.</summary>
	public static void GravGunOnDropped( WireWorld w, IGamePlayer ply, IGameEntity ent )
		=> TriggerEvent( w, "playerGravGunDrop", new object?[] { ply, ent } );

	/// <summary>hook "OnPlayerPhysicsPickup": the "playerPhysicsPickup" event.</summary>
	public static void OnPlayerPhysicsPickup( WireWorld w, IGamePlayer ply, IGameEntity ent )
		=> TriggerEvent( w, "playerPhysicsPickup", new object?[] { ply, ent } );

	/// <summary>hook "OnPlayerPhysicsDrop": the "playerPhysicsDrop" event (Thrown 1 or 0).</summary>
	public static void OnPlayerPhysicsDrop( WireWorld w, IGamePlayer ply, IGameEntity ent, bool thrown )
		=> TriggerEvent( w, "playerPhysicsDrop", new object?[] { ply, ent, thrown ? 1.0 : 0.0 } );

	/// <summary>hook "Wire_EmergencyRamClear": enttbls = {}.</summary>
	public static void EmergencyRamClear( WireWorld w ) => StoreOf( w ).EntTbls = new();

	// ---- e2functions ----

	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;
	static Vec3 V( object? v ) => (Vec3)v!;
	static double B( bool b ) => b ? 1.0 : 0.0;
	static int I( object? v ) => Lua.ToInt( (double)v! );
	static Exception LuaErr( int line, string msg ) => new E2InternalException( File + line + ": " + msg );

	/// <summary>Angle values as entity.lua builds them, Angle(ang.p, ang.y, ang.r).</summary>
	static Ang A( Ang a ) => new( a.P, a.Y, a.R );

	static WireColor Color( double r, double g, double b, double a ) => new( Lua.Min( r, 255 ), Lua.Min( g, 255 ), Lua.Min( b, 255 ), Lua.Min( a, 255 ) );

	/// <summary>An e2function on `this` that throws "Invalid entity!" (returning <paramref name="def"/>) unless it is valid.</summary>
	static E2Fn GetF( object? def, Func<E2Context, IGameEntity, object?[], object?> body )
		=> ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", def );
			return body( s, e!, a );
		};

	/// <summary>An e2function needing validPhysics(this) (else <paramref name="msg"/>).</summary>
	static E2Fn PhysF( string msg, object? def, Func<E2Context, IGameEntity, IGamePhysics, object?[], object?> body )
		=> ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !ValidPhysics( e ) ) return s.Throw( msg, def );
			return body( s, e!, e!.GetPhysicsObject()!, a );
		};

	/// <summary>An e2function on a valid entity the chip's owner owns (else "You do not own this entity!").</summary>
	static E2Fn OwnedF( Action<E2Context, IGameEntity, object?[]> body )
		=> GetF( null, ( s, e, a ) =>
		{
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
			body( s, e, a );
			return null;
		} );

	/// <summary>An e2function on a valid vehicle the owner owns.</summary>
	static E2Fn PodF( Action<E2Context, IGameEntity, object?[]> body )
		=> ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsVehicle() ) return s.Throw<object?>( "Invalid vehicle!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
			body( s, e, a );
			return null;
		};

	static readonly (string Key, string Type)[] FrictionIds =
	{
		("EnergyAbsorbed", "n"), ("FrictionCoefficient", "n"), ("NormalForce", "n"), ("Normal", "v"), ("ContactPoint", "v"),
	};

	static object FrictionValue( FrictionContact c, string key ) => key switch
	{
		"EnergyAbsorbed" => c.EnergyAbsorbed,
		"FrictionCoefficient" => c.FrictionCoefficient,
		"NormalForce" => c.NormalForce,
		"Normal" => c.Normal,
		_ => c.ContactPoint,
	};

	/// <summary>string.lower(type(v)[1]) for a keyvalue, and the value as E2 holds it.</summary>
	static (string Type, object Value) KeyValue( E2Context s, object v ) => v switch
	{
		double => ("n", v),
		string => ("s", v),
		bool => ("b", v),
		Vec3 => ("v", v),
		Ang => ("a", v),
		IGamePlayer p => ("p", Ref( s, p )),
		IGameEntity e => (Lua.Lower( e.LuaTypeName.Substring( 0, 1 ) ), Ref( s, e )),
		_ => ("t", v),
	};

	// ---- trails ----

	static bool ValidateCanTrail( E2Context s, IGameEntity? ent )
	{
		if ( !CheckOwner( s ) ) return false;
		if ( !Valid( ent ) ) return s.Throw( "Invalid entity!", false );
		if ( !IsOwner( s, ent ) ) return s.Throw( "You do not own this entity!", false );
		var st = StoreOf( World( s ) );
		double time = World( s ).CurTime;
		if ( st.LastTrailSet.TryGetValue( ent!, out var last ) && last == time ) return s.Throw( "Can't modify trail more than once per frame!", false );
		st.LastTrailSet[ent!] = time;
		return true;
	}

	static TrailData? ComposeData( double startSize, double endSize, double length, string material, double r, double g, double b, double alpha )
	{
		if ( material.Contains( '"' ) ) return null;
		endSize = G.Clamp( endSize, 0, 128 );
		startSize = G.Clamp( startSize, 0, 128 );
		return new TrailData( Color( r, g, b, alpha ), length, startSize, endSize, material );
	}

	static void RemoveTrail( E2Context s, IGameEntity ent )
	{
		var ply = Player( s )!;
		var st = StoreOf( World( s ) );
		if ( !st.Trailed.TryGetValue( ply.SteamID(), out var ents ) ) return;
		if ( !ents.Contains( ent ) ) return;
		ents.Remove( ent );
		ent.SetTrails( ply, null );
	}

	static void SetTrail( E2Context s, IGameEntity ent, TrailData? data )
	{
		var ply = Player( s )!;
		var sid = ply.SteamID();
		var w = World( s );
		var st = StoreOf( w );
		if ( !st.Trailed.ContainsKey( sid ) ) st.Trailed[sid] = new();

		if ( data == null )
		{
			RemoveTrail( s, ent );
			return;
		}

		var ents = st.Trailed[sid];
		if ( TrailsMax < ents.Count + 1 ) { s.Throw<object?>( "Trails limit reached!", null ); return; }
		if ( !ents.Contains( ent ) ) ents.Add( ent );
		CallOnRemove( w, ent, "wire_expression2_trail_remove", e => st.Trailed[sid].Remove( e ) );
		ent.SetTrails( ply, data );
	}

	static IGamePlayer TrailsPlayer( E2Context s, int line ) => Player( s ) ?? throw LuaErr( line, "attempt to index field 'player' (a nil value)" );

	static int TrailsCount( E2Context s, int line )
	{
		var sid = TrailsPlayer( s, line ).SteamID();
		return StoreOf( World( s ) ).Trailed.TryGetValue( sid, out var ents ) ? ents.Count : 0;
	}

	// ---- flexes and bones ----

	/// <summary>
	/// ret[i] = name for i = 0 .. count - 1: index 0 has no place in an E2 array, so the array holds names 1 .. count - 1
	/// (up to the first nil), and #ret is its length.
	/// </summary>
	static List<object?> ZeroBased( int count, Func<int, string?> name, E2Context s )
	{
		var ret = new List<object?>();
		for ( int i = 1; i < count; i++ )
		{
			var v = name( i );
			if ( v == null ) break;
			ret.Add( v );
		}
		s.Prf += (ret.Count + 1) * 5;
		return ret;
	}

	public static void Register( E2Registry r )
	{
		r.SetCost( 5 );

		r.Def( "number operator_is(entity this)", ( s, a, t ) => B( Valid( Resolve( a[0] ) ) ) );

		r.Def( "entity entity(id)", ( s, a, t ) =>
		{
			var g = Game( s );
			int id = I( a[0] );
			return Ref( g, id == 0 ? WorldEntity( g ) : g.GetEntity( id ) );
		} );

		r.Def( "number entity:id()", GetF( 0.0, ( s, e, a ) => (double)e.EntIndex ) );
		r.Def( "number entity:mapCreationID()", GetF( 0.0, ( s, e, a ) => (double)e.MapCreationID() ) );
		r.Def( "number entity:creationID()", GetF( 0.0, ( s, e, a ) => (double)e.GetCreationID() ) );
		r.Def( "number entity:creationTime()", GetF( 0.0, ( s, e, a ) => e.GetCreationTime() ) );

		r.RegisterConstant( "NO_ENTITY", WireEntityRef.Null );

		r.Def( "entity noentity()", ( s, a, t ) => WireEntityRef.Null, "[deprecated = \"Use the constant NO_ENTITY instead\"]" );
		r.Def( "entity world()", ( s, a, t ) => Ref( s, WorldEntity( Game( s ) ) ) );

		r.Def( "string entity:name()", GetF( "", ( s, e, a ) => e.GetName() ?? "" ) );
		r.Def( "string entity:getClass()", GetF( "", ( s, e, a ) => e.ClassName ), "[nodiscard]" );
		r.Def( "string entity:type() = e2function string entity:getClass()", GetF( "", ( s, e, a ) => e.ClassName ), "[deprecated = \"Use getClass\"]" );
		r.Def( "string entity:model()", GetF( "", ( s, e, a ) => e.GetModel() ?? "" ) );
		r.Def( "entity entity:owner()", GetF( WireEntityRef.Null, ( s, e, a ) => Ref( s, GetOwner( s, e ) as IGameEntity ) ) );

		r.SetCost( 100 );

		r.Def( "array entities()", ( s, a, t ) =>
		{
			var all = Game( s ).GetAll();
			s.Prf += all.Count / 2.0;
			var ret = new List<object?>( all.Count );
			foreach ( var e in all ) ret.Add( Ref( s, e ) );
			return ret;
		} );

		r.SetCost( 20 );

		r.Def( "table entity:keyvalues()", ( s, a, t ) =>
		{
			var ret = new E2Table();
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", ret );
			int size = 0;
			foreach ( var kv in e!.GetKeyValues() )
			{
				size++;
				var (ty, v) = KeyValue( s, kv.Value );
				ret.S[kv.Key] = v;
				ret.STypes[kv.Key] = ty;
			}
			ret.Size = size;
			return ret;
		} );

		r.Def( "number entity:setEditProperty(string key, string value)", GetF( 0.0, ( s, e, a ) =>
		{
			if ( !IsOwner( s, e ) ) return s.Throw( "You do not own this entity!", 0.0 );
			if ( !e.IsEditable() ) return s.Throw( "Tried to edit non-editable entity!", 0.0 );
			string key = S( a[1] ), value = S( a[2] );
			string? edit = null;
			foreach ( var kv in e.GetEditingData() ) if ( kv.Key == key ) { edit = kv.Value; break; }
			if ( edit == null ) return s.Throw( "Property '" + key + "' does not exist on entity!", 0.0 );
			if ( !Game( s ).CanEditVariable( e, Player( s ), key, value, edit ) ) return s.Throw( "Server disallowed editing this property!", 0.0 );
			return B( e.SetNetworkKeyValue( key, value ) );
		} ) );

		r.Def( "string entity:getEditProperty(string key)", GetF( "", ( s, e, a ) =>
		{
			if ( !e.IsEditable() ) return s.Throw( "Tried to access non-editable entity!", "" );
			return e.GetNetworkKeyValue( S( a[1] ) ) ?? "";
		} ) );

		r.SetCost( 30 );

		r.Def( "table entity:getEditData()", ( s, a, t ) =>
		{
			var ret = new E2Table();
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", ret );
			if ( !e!.IsEditable() ) return s.Throw( "Tried to access non-editable entity!", ret );
			int i = 0;
			foreach ( var kv in e.GetEditingData() )
			{
				ret.S[kv.Key] = kv.Value; // the DProperty row type, not an E2 type
				ret.STypes[kv.Key] = "s";
				i++;
			}
			ret.Size = i;
			return ret;
		} );

		r.SetCost( 1 );

		// (IsValid(this) or self:throw("Invalid entity!")) and this.Editable and 1 or 0
		r.Def( "number entity:isEditable()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) { s.Throw<object?>( "Invalid entity!", null ); return 0.0; }
			return B( e!.IsEditable() );
		} );

		r.SetCost( 5 );

		r.Def( "vector entity:pos()", GetF( Vec3.Zero, ( s, e, a ) => e.GetPos() ) );
		r.Def( "vector entity:forward()", GetF( Vec3.Zero, ( s, e, a ) => e.GetForward() ) );
		r.Def( "vector entity:right()", GetF( Vec3.Zero, ( s, e, a ) => e.GetRight() ) );
		r.Def( "vector entity:up()", GetF( Vec3.Zero, ( s, e, a ) => e.GetUp() ) );
		r.Def( "vector entity:vel()", GetF( Vec3.Zero, ( s, e, a ) => e.GetVelocity() ) );
		r.Def( "vector entity:velL()", GetF( Vec3.Zero, ( s, e, a ) => e.WorldToLocal( e.GetVelocity() + e.GetPos() ) ) );
		r.Def( "vector entity:velGroundSpeed()", GetF( Vec3.Zero, ( s, e, a ) => e.GetGroundSpeedVelocity() ) );

		r.Def( "vector entity:velAtPoint(vector worldPosition)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			// this:GetPhysicsObject() before the IsValid test: a method call on NULL
			if ( e == null ) throw LuaErr( 244, "Tried to use a NULL entity!" );
			var physobj = e.GetPhysicsObject();
			if ( !e.IsValid || physobj is not { IsValid: true } ) return s.Throw( "Invalid entity!", Vec3.Zero );
			return physobj.GetVelocityAtPoint( V( a[1] ) );
		}, "[nodiscard]" );

		r.Def( "angle entity:angVel()", PhysF( "Invalid entity!", Ang.Zero, ( s, e, p, a ) =>
		{
			var vec = p.GetAngleVelocity();
			return new Ang( vec.Y, vec.Z, vec.X );
		} ) );

		r.Def( "vector entity:angVelVector()", PhysF( "Invalid entity!", Vec3.Zero, ( s, e, p, a ) => p.GetAngleVelocity() ) );

		r.Def( "vector sunDirection()", ( s, a, t ) =>
		{
			// `sun` is looked up once, when the map has loaded
			var st = StoreOf( World( s ) );
			if ( !st.SunLooked )
			{
				st.SunLooked = true;
				foreach ( var e in Game( s ).GetAll() )
					if ( e.ClassName == "env_sun" ) { st.Sun = e; break; }
			}
			if ( !Valid( st.Sun ) ) return Vec3.Zero;
			foreach ( var kv in st.Sun!.GetKeyValues() )
				if ( kv.Key == "sun_dir" && kv.Value is Vec3 dir ) return dir;
			return Vec3.Zero;
		} );

		r.SetCost( 15 );

		r.Def( "vector entity:toWorld(vector localPosition)", GetF( Vec3.Zero, ( s, e, a ) => e.LocalToWorld( V( a[1] ) ) ) );
		r.Def( "vector entity:toLocal(vector worldPosition)", GetF( Vec3.Zero, ( s, e, a ) => e.WorldToLocal( V( a[1] ) ) ) );
		r.Def( "vector entity:toWorldAxis(vector localAxis)", GetF( Vec3.Zero, ( s, e, a ) => e.LocalToWorld( V( a[1] ) ) - e.GetPos() ) );
		r.Def( "vector entity:toLocalAxis(vector worldAxis)", GetF( Vec3.Zero, ( s, e, a ) => e.WorldToLocal( V( a[1] ) + e.GetPos() ) ) );
		r.Def( "angle entity:toWorld(angle localAngle)", GetF( Ang.Zero, ( s, e, a ) => e.LocalToWorldAngles( (Ang)a[1]! ) ) );
		r.Def( "angle entity:toLocal(angle worldAngle)", GetF( Ang.Zero, ( s, e, a ) => e.WorldToLocalAngles( (Ang)a[1]! ) ) );

		r.SetCost( 5 );

		r.Def( "number entity:health()", GetF( 0.0, ( s, e, a ) => e.Health() ) );
		r.Def( "number entity:maxHealth()", GetF( 0.0, ( s, e, a ) => e.GetMaxHealth() ) );
		r.Def( "number entity:radius()", GetF( 0.0, ( s, e, a ) => e.BoundingRadius() ) );

		r.SetCost( 15 );

		const double rad2deg = 180 / Math.PI;

		r.Def( "number entity:bearing(vector pos)", GetF( 0.0, ( s, e, a ) =>
		{
			var pos = e.WorldToLocal( V( a[1] ) );
			return rad2deg * -Math.Atan2( pos.Y, pos.X );
		} ) );

		r.Def( "number entity:elevation(vector pos)", GetF( 0.0, ( s, e, a ) =>
		{
			var pos = e.WorldToLocal( V( a[1] ) );
			double len = pos.Length;
			if ( len < 0 ) return 0.0;
			return rad2deg * Math.Asin( pos.Z / len );
		} ) );

		r.Def( "angle entity:heading(vector pos)", GetF( Ang.Zero, ( s, e, a ) =>
		{
			var pos = e.WorldToLocal( V( a[1] ) );
			double bearing = rad2deg * -Math.Atan2( pos.Y, pos.X );
			double len = pos.Length;
			if ( len < 0 ) return new Ang( 0, bearing, 0 );
			double elevation = rad2deg * Math.Asin( pos.Z / len );
			return new Ang( elevation, bearing, 0 );
		} ) );

		r.SetCost( 10 );

		r.Def( "number entity:mass()", GetF( 0.0, ( s, e, a ) =>
		{
			var phys = e.GetPhysicsObject();
			if ( phys is not { IsValid: true } ) return s.Throw( "Invalid physics object!", 0.0 );
			return phys.GetMass();
		} ) );

		r.Def( "vector entity:massCenter()", GetF( Vec3.Zero, ( s, e, a ) =>
		{
			var phys = e.GetPhysicsObject();
			if ( phys is not { IsValid: true } ) return s.Throw( "Invalid physics object!", Vec3.Zero );
			return e.LocalToWorld( phys.GetMassCenter() );
		} ) );

		r.Def( "vector entity:massCenterL()", GetF( Vec3.Zero, ( s, e, a ) =>
		{
			var phys = e.GetPhysicsObject();
			if ( phys is not { IsValid: true } ) return s.Throw( "Invalid physics object!", Vec3.Zero );
			return phys.GetMassCenter();
		} ) );

		r.Def( "void setMass(mass)", ( s, a, t ) =>
		{
			var ent = ChipEntity( s );
			if ( !ValidPhysics( ent ) ) return s.Throw<object?>( "Invalid entity!", null );
			double mass = N( a[0] );
			if ( double.IsNaN( mass ) ) mass = 50000;
			mass = G.Clamp( mass, 0.001, 50000 );
			ent!.GetPhysicsObject()!.SetMass( mass );
			// duplicator.StoreEntityModifier(self.entity, "mass", ...): no duplicator.
			return null;
		} );

		r.Def( "void entity:setMass(mass)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !ValidPhysics( e ) ) return s.Throw<object?>( "Invalid physics object!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this prop!", null );
			if ( e!.IsPlayer() ) return s.Throw<object?>( "You cannot set the mass of a player", null );
			double mass = N( a[1] );
			if ( double.IsNaN( mass ) ) mass = 50000;
			mass = G.Clamp( mass, 0.001, 50000 );
			e.GetPhysicsObject()!.SetMass( mass );
			return null;
		} );

		r.Def( "number entity:volume()", PhysF( "Invalid physics object!", 0.0, ( s, e, p, a ) => p.GetVolume() ?? 0 ) );
		r.Def( "number entity:surfaceArea()", PhysF( "Invalid physics object!", 0.0, ( s, e, p, a ) => p.GetSurfaceArea() ?? 0 ) );
		r.Def( "number entity:stress()", PhysF( "Invalid physics object!", 0.0, ( s, e, p, a ) => p.GetStress() ) );

		r.Def( "table entity:frictionSnapshot()", ( s, a, t ) =>
		{
			var ret = new E2Table();
			var e = Resolve( a[0] );
			if ( !ValidPhysics( e ) ) return s.Throw( "Invalid physics object!", ret );
			var events = e!.GetPhysicsObject()!.GetFrictionSnapshot();
			for ( int i = 0; i < events.Count; i++ )
			{
				var data = new E2Table();
				foreach ( var (k, ty) in FrictionIds )
				{
					data.S[k] = FrictionValue( events[i], k );
					data.STypes[k] = ty;
				}
				data.Size = FrictionIds.Length;
				ret.N[i + 1] = data;
				ret.NTypes[i + 1] = "t";
			}
			ret.Size = events.Count;
			s.Prf += ret.Size * 50;
			return ret;
		} );

		r.Def( "number entity:isPlayer()", GetF( 0.0, ( s, e, a ) => B( e.IsPlayer() ) ) );
		r.Def( "number entity:isNPC()", GetF( 0.0, ( s, e, a ) => B( e.IsNPC() ) ) );
		r.Def( "number entity:isNextBot()", GetF( 0.0, ( s, e, a ) => B( e.IsNextBot() ) ) );
		r.Def( "number entity:isRagdoll()", GetF( 0.0, ( s, e, a ) => B( e.IsRagdoll() ) ) );
		r.Def( "number entity:isVehicle()", GetF( 0.0, ( s, e, a ) => B( e.IsVehicle() ) ) );

		// isentity(this) holds for NULL too, whose IsWorld() is false; the world entity is the one invalid entity that is the world.
		r.Def( "number entity:isWorld()", ( s, a, t ) => B( Resolve( a[0] )?.IsWorld() == true ) );

		r.Def( "number entity:isOnGround()", GetF( 0.0, ( s, e, a ) => B( e.IsOnGround() ) ) );
		r.Def( "number entity:isUnderWater()", GetF( 0.0, ( s, e, a ) => B( e.WaterLevel() > 0 ) ) );
		r.Def( "number entity:isAlive()", GetF( 0.0, ( s, e, a ) =>
			e is IGamePlayer p ? B( p.Alive() ) : throw LuaErr( 508, "attempt to call method 'Alive' (a nil value)" ) ) );
		r.Def( "number entity:isValid()", ( s, a, t ) => B( Valid( Resolve( a[0] ) ) ) );
		r.Def( "number entity:isValidPhysics()", ( s, a, t ) => B( ValidPhysics( Resolve( a[0] ) ) ) );

		r.Def( "angle entity:angles()", GetF( Ang.Zero, ( s, e, a ) => A( e.GetAngles() ) ) );

		r.Def( "string entity:getMaterial()", GetF( "", ( s, e, a ) => e.GetMaterial() ?? "" ) );
		r.Def( "number entity:getMaterialType()", GetF( -1.0, ( s, e, a ) => (double)e.GetMaterialType() ) );
		r.Def( "string entity:getSubMaterial(index)", GetF( "", ( s, e, a ) => e.GetSubMaterial( Lua.ToInt( N( a[1] ) - 1 ) ) ?? "" ) );
		r.Def( "number entity:getModelRadius()", GetF( 0.0, ( s, e, a ) => e.GetModelRadius() ?? 0 ) );
		r.Def( "number entity:getModelScale()", GetF( 0.0, ( s, e, a ) => e.GetModelScale() ) );
		r.Def( "number entity:getMoveType()", GetF( -1.0, ( s, e, a ) => (double)e.GetMoveType() ) );

		r.SetCost( 20 );

		r.Def( "array entity:getMaterials()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			var ret = new List<object?>();
			foreach ( var m in e!.GetMaterials() ) ret.Add( m );
			return ret;
		} );

		r.SetCost( 10 );

		r.Def( "void entity:setMaterial(string material)", OwnedF( ( s, e, a ) => SetMaterial( e, S( a[1] ) ) ) );
		r.Def( "void entity:setSubMaterial(index, string material)", OwnedF( ( s, e, a ) => SetSubMaterial( e, N( a[1] ) - 1, S( a[2] ) ) ) );

		r.Def( "number entity:getSkin()", GetF( 0.0, ( s, e, a ) => e.GetSkin() ) );
		r.Def( "void entity:setSkin(skinIndex)", OwnedF( ( s, e, a ) => e.SetSkin( I( a[1] ) ) ) );
		r.Def( "number entity:getSkinCount()", GetF( 0.0, ( s, e, a ) => (double)e.SkinCount() ) );
		r.Def( "void entity:setBodygroup(bgrp_id, bgrp_subid)", OwnedF( ( s, e, a ) => e.SetBodygroup( I( a[1] ), I( a[2] ) ) ) );
		r.Def( "number entity:getBodygroup(bgrp_id)", GetF( 0.0, ( s, e, a ) => (double)e.GetBodygroup( I( a[1] ) ) ) );
		r.Def( "string entity:getBodygroupName(bgrp_id)", GetF( "", ( s, e, a ) => e.GetBodygroupName( I( a[1] ) ) ) );
		r.Def( "number entity:getBodygroups(bgrp_id)", GetF( 0.0, ( s, e, a ) => (double)e.GetBodygroupCount( I( a[1] ) ) ) );

		foreach ( var (name, value) in new[]
		{
			("BLOOD_DONT_BLEED", -1.0), ("BLOOD_COLOR_RED", 0.0), ("BLOOD_COLOR_YELLOW", 1.0), ("BLOOD_COLOR_GREEN", 2.0),
			("BLOOD_COLOR_MECH", 3.0), ("BLOOD_COLOR_ANTLION", 4.0), ("BLOOD_COLOR_ZOMBIE", 5.0), ("BLOOD_COLOR_ANTLION_WORKER", 6.0),
		} )
			r.RegisterConstant( name, value );

		r.Def( "void entity:setBloodColor(number bloodcolor)", OwnedF( ( s, e, a ) => e.SetBloodColor( Lua.ToInt( G.Clamp( N( a[1] ), -1, 6 ) ) ) ) );
		r.Def( "number entity:getBloodColor()", GetF( -1.0, ( s, e, a ) => (double)(e.GetBloodColor() ?? -1) ) );

		r.Def( "number entity:isPlayerHolding()", GetF( 0.0, ( s, e, a ) => B( e.IsPlayerHolding() ) ) );
		r.Def( "number entity:isOnFire()", GetF( 0.0, ( s, e, a ) => B( e.IsOnFire() ) ) );
		r.Def( "number entity:isWeapon()", GetF( 0.0, ( s, e, a ) => B( e.IsWeapon() ) ) );

		r.Def( "number entity:isFrozen()", PhysF( "Invalid entity!", 0.0, ( s, e, p, a ) => p.IsMoveable() ? 0.0 : 1.0 ) );
		r.Def( "number entity:isAsleep()", PhysF( "Invalid entity!", 0.0, ( s, e, p, a ) => B( p.IsAsleep() ) ) );
		r.Def( "number entity:isGravityEnabled()", PhysF( "Invalid entity!", 0.0, ( s, e, p, a ) => B( p.IsGravityEnabled() ) ) );
		r.Def( "number entity:isPenetrating()", PhysF( "Invalid entity!", 0.0, ( s, e, p, a ) => B( p.IsPenetrating() ) ) );

		foreach ( var (name, value) in new[]
		{
			("EF_BONEMERGE", 1.0), ("EF_BONEMERGE_FASTCULL", 128.0), ("EF_BRIGHTLIGHT", 2.0), ("EF_DIMLIGHT", 4.0),
			("EF_NOINTERP", 8.0), ("EF_NOSHADOW", 16.0), ("EF_NODRAW", 32.0), ("EF_NORECEIVESHADOW", 64.0),
			("EF_ITEM_BLINK", 256.0), ("EF_PARENT_ANIMATES", 512.0), ("EF_FOLLOWBONE", 1024.0), ("EF_NOFLASHLIGHT", 8192.0),
		} )
			r.RegisterConstant( name, value );

		r.Def( "number entity:getEffects()", GetF( -1.0, ( s, e, a ) => (double)e.GetEffects() ) );
		r.Def( "number entity:getNoDraw()", GetF( 0.0, ( s, e, a ) => B( e.GetNoDraw() ) ) );
		r.Def( "number entity:isEffectActive(effect)", GetF( 0.0, ( s, e, a ) => B( e.IsEffectActive( I( a[1] ) ) ) ) );

		r.SetCost( 30 );

		E2Fn ForceF( Action<E2Context, IGameEntity, IGamePhysics, object?[]> body )
			=> PhysF( "Invalid physics object!", null, ( s, e, p, a ) =>
			{
				if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
				body( s, e, p, a );
				return null;
			} );

		r.Def( "void entity:applyForce(vector force)", ForceF( ( s, e, p, a ) => p.ApplyForceCenter( ClampForce( Game( s ), V( a[1] ) ) ) ) );

		r.Def( "void entity:applyOffsetForce(vector force, vector position)", ForceF( ( s, e, p, a ) =>
		{
			var force = ClampForce( Game( s ), V( a[1] ) );
			var position = ClampForce( Game( s ), V( a[2] ) );
			p.ApplyForceOffset( force, position );
		} ) );

		r.Def( "void entity:applyAngForce(angle angForce)", ForceF( ( s, e, p, a ) =>
		{
			var ang = (Ang)a[1]!;
			if ( ang.P == 0 && ang.Y == 0 && ang.R == 0 ) return;
			var angForce = ClampForce( Game( s ), new Vec3( ang.P, ang.Y, ang.R ) );

			var up = e.GetUp();
			var left = e.GetRight() * -1;
			var forward = e.GetForward();

			if ( angForce.X != 0 )
			{
				var pitch = up * (angForce.X * 0.5);
				p.ApplyForceOffset( forward, pitch );
				p.ApplyForceOffset( forward * -1, pitch * -1 );
			}
			if ( angForce.Y != 0 )
			{
				var yaw = forward * (angForce.Y * 0.5);
				p.ApplyForceOffset( left, yaw );
				p.ApplyForceOffset( left * -1, yaw * -1 );
			}
			if ( angForce.Z != 0 )
			{
				var roll = left * (angForce.Z * 0.5);
				p.ApplyForceOffset( up, roll );
				p.ApplyForceOffset( up * -1, roll * -1 );
			}
		} ) );

		r.Def( "void entity:applyTorque(vector torque)", ForceF( ( s, e, p, a ) =>
		{
			var torque = V( a[1] );
			if ( torque.X == 0 && torque.Y == 0 && torque.Z == 0 ) return;
			torque = ClampForce( Game( s ), torque );
			// Convert rad*in^2 to deg*m^2 and torque to velocity
			var v = torque * (180 / Math.PI / (39.3701 * 39.3701));
			var inv = p.GetInvInertia();
			p.AddAngleVelocity( new Vec3( v.X * inv.X, v.Y * inv.Y, v.Z * inv.Z ) );
		} ) );

		r.Def( "vector entity:inertia()", PhysF( "Invalid physics object!", Vec3.Zero, ( s, e, p, a ) => p.GetInertia() ) );

		r.SetCost( 10 );

		r.Def( "void entity:lockPod(lock)", PodF( ( s, e, a ) => e.Fire( N( a[1] ) != 0 ? "Lock" : "Unlock", "", 0 ) ) );

		r.Def( "void entity:killPod()", PodF( ( s, e, a ) =>
		{
			var ply = e.GetDriver();
			if ( Valid( ply ) && ply!.IsPlayer() && ply is IGamePlayer p && p.Alive() ) p.Kill();
		} ) );

		r.Def( "void entity:ejectPod()", PodF( ( s, e, a ) =>
		{
			var ply = e.GetDriver();
			if ( !Valid( ply ) ) return;
			if ( ply is not IGamePlayer p ) throw LuaErr( 822, "attempt to call method 'ExitVehicle' (a nil value)" );
			p.ExitVehicle();
		} ) );

		r.Def( "void entity:podStripWeapons()", PodF( ( s, e, a ) =>
		{
			var ply = e.GetDriver();
			if ( !Valid( ply ) ) return;
			if ( ply is not IGamePlayer p ) throw LuaErr( 829, "attempt to call method 'GetWeapons' (a nil value)" );
			if ( p.GetWeapons().Count == 0 ) return;
			p.StripWeapons();
			p.ChatPrint( "Your weapons have been stripped!" );
		} ) );

		r.Def( "void entity:podSetName(string name)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsVehicle() || e.GetVehicleName() == null ) return s.Throw<object?>( "Invalid vehicle!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
			var name = S( a[1] );
			if ( !Game( s ).WireCanName( name, e, Player( s ) ) ) return s.Throw<object?>( "A hook prevented this function from running", null );
			e.SetVehicleName( Lua.Sub( name, 1, 200 ) );
			return null;
		} );

		r.SetCost( 10 );

		r.Def( "vector entity:boxSize()", GetF( Vec3.Zero, ( s, e, a ) => e.OBBMaxs() - e.OBBMins() ) );
		r.Def( "vector entity:boxCenter()", GetF( Vec3.Zero, ( s, e, a ) => e.OBBCenter() ) );
		r.Def( "vector entity:boxCenterW()", GetF( Vec3.Zero, ( s, e, a ) => e.LocalToWorld( e.OBBCenter() ) ) );
		r.Def( "vector entity:boxMax()", GetF( Vec3.Zero, ( s, e, a ) => e.OBBMaxs() ) );
		r.Def( "vector entity:boxMin()", GetF( Vec3.Zero, ( s, e, a ) => e.OBBMins() ) );

		E2Fn AabbF( Func<(Vec3 Min, Vec3 Max)?, Vec3> pick )
			=> ( s, a, t ) =>
			{
				var e = Resolve( a[0] );
				if ( !Valid( e ) || e!.GetPhysicsObject() is not { IsValid: true } p ) return s.Throw( "Invalid physics object!", Vec3.Zero );
				return pick( p.GetAABB() );
			};

		r.Def( "vector entity:aabbMin()", AabbF( b => b?.Min ?? Vec3.Zero ) );
		r.Def( "vector entity:aabbMax()", AabbF( b => b?.Max ?? Vec3.Zero ) );
		r.Def( "vector entity:aabbSize()", AabbF( b => (b?.Max ?? Vec3.Zero) - (b?.Min ?? Vec3.Zero) ) );

		r.Def( "vector entity:aabbWorldMin()", GetF( Vec3.Zero, ( s, e, a ) => e.WorldSpaceAABB().Min ) );
		r.Def( "vector entity:aabbWorldMax()", GetF( Vec3.Zero, ( s, e, a ) => e.WorldSpaceAABB().Max ) );
		r.Def( "vector entity:aabbWorldSize()", GetF( Vec3.Zero, ( s, e, a ) =>
		{
			var (min, max) = e.WorldSpaceAABB();
			return max - min;
		} ) );

		r.SetCost( 5 );

		r.Def( "entity entity:driver()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsVehicle() ) return s.Throw( "Invalid vehicle!", WireEntityRef.Null );
			return Ref( s, e.GetDriver() );
		} );

		r.Def( "entity entity:passenger()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !e!.IsVehicle() ) return s.Throw( "Invalid vehicle!", WireEntityRef.Null );
			return Ref( s, e.GetPassenger( 0 ) );
		} );

		static object? ToString( E2Context s, object?[] a, string[] t )
		{
			var e = Resolve( a[0] );
			if ( e != null )
			{
				if ( e.IsValid ) return e.ToString();
				if ( e.IsWorld() ) return "(world)";
			}
			return "(null)";
		}

		r.Def( "string toString(entity ent)", ToString );
		r.Def( "string entity:toString() = e2function string toString(entity ent)", ToString );

		r.RegisterEvent( "playerLeftVehicle", new[] { ("Player", "e"), ("Vehicle", "e") } );
		r.RegisterEvent( "playerEnteredVehicle", new[] { ("Player", "e"), ("Vehicle", "e") } );
		r.RegisterEvent( "playerPhysgunPickup", new[] { ("Player", "e"), ("Entity", "e") } );
		r.RegisterEvent( "playerPhysgunDrop", new[] { ("Player", "e"), ("Entity", "e") } );
		r.RegisterEvent( "playerGravGunPickup", new[] { ("Player", "e"), ("Entity", "e") } );
		r.RegisterEvent( "playerGravGunDrop", new[] { ("Player", "e"), ("Entity", "e") } );
		r.RegisterEvent( "playerPhysicsPickup", new[] { ("Player", "e"), ("Entity", "e") } );
		r.RegisterEvent( "playerPhysicsDrop", new[] { ("Player", "e"), ("Entity", "e"), ("Thrown", "n") } );

		r.SetCost( 50 );

		r.Def( "void entity:removeTrails()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !ValidateCanTrail( s, e ) ) return null;
			RemoveTrail( s, e! );
			return null;
		} );

		r.SetCost( 75 );

		E2Fn TrailsF( Func<object?[], TrailData?> compose )
			=> ( s, a, t ) =>
			{
				var e = Resolve( a[0] );
				if ( !ValidateCanTrail( s, e ) ) return null;
				var data = compose( a );
				if ( data == null ) return null;
				SetTrail( s, e!, data );
				return null;
			};

		r.Def( "void entity:setTrails(startSize, endSize, length, string material, vector color, alpha)", TrailsF( a =>
		{
			var c = V( a[5] );
			return ComposeData( N( a[1] ), N( a[2] ), N( a[3] ), S( a[4] ), c.X, c.Y, c.Z, N( a[6] ) );
		} ) );

		r.Def( "void entity:setTrails(startSize, endSize, length, string material, vector4 color)", TrailsF( a =>
		{
			var c = (double[])a[5]!;
			return ComposeData( N( a[1] ), N( a[2] ), N( a[3] ), S( a[4] ), c[0], c[1], c[2], c[3] );
		} ) );

		r.Def( "void entity:setTrails(startSize, endSize, length, string material)", TrailsF( a =>
			ComposeData( N( a[1] ), N( a[2] ), N( a[3] ), S( a[4] ), 255, 255, 255, 255 ) ) );

		// + Attachments
		r.Def( "void entity:setTrails(startSize, endSize, length, string material, vector color, alpha, attachmentID, additive)", TrailsF( a =>
		{
			var c = V( a[5] );
			var data = ComposeData( N( a[1] ), N( a[2] ), N( a[3] ), S( a[4] ), c.X, c.Y, c.Z, N( a[6] ) );
			return data == null ? null : data with { AttachmentID = N( a[7] ), Additive = N( a[8] ) != 0 };
		} ) );

		r.SetCost( 2 );

		r.Def( "number trailsLeft()", ( s, a, t ) => (double)(TrailsMax - TrailsCount( s, 1140 )), "[nodiscard]" );
		r.Def( "number trailsCount()", ( s, a, t ) => (double)TrailsCount( s, 1145 ), "[nodiscard]" );

		r.SetCost( 1 );

		r.Def( "number trailsMax()", ( s, a, t ) => (double)TrailsMax, "[nodiscard]" );

		r.SetCost( 15 );

		r.Def( "number entity:lookupAttachment(string attachmentName)", GetF( 0.0, ( s, e, a ) => (double)e.LookupAttachment( S( a[1] ) ) ) );
		r.Def( "vector entity:attachmentPos(attachmentID)", GetF( Vec3.Zero, ( s, e, a ) => e.GetAttachment( I( a[1] ) )?.Pos ?? Vec3.Zero ) );
		r.Def( "angle entity:attachmentAng(attachmentID)", GetF( Ang.Zero, ( s, e, a ) =>
			e.GetAttachment( I( a[1] ) ) is { } at ? A( at.Ang ) : Ang.Zero ) );
		r.Def( "vector entity:attachmentPos(string attachmentName)", GetF( Vec3.Zero, ( s, e, a ) =>
			e.GetAttachment( e.LookupAttachment( S( a[1] ) ) )?.Pos ?? Vec3.Zero ) );
		r.Def( "angle entity:attachmentAng(string attachmentName)", GetF( Ang.Zero, ( s, e, a ) =>
			e.GetAttachment( e.LookupAttachment( S( a[1] ) ) ) is { } at ? A( at.Ang ) : Ang.Zero ) );

		r.SetCost( 20 );

		r.Def( "array entity:attachments()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			var atc = e!.GetAttachments() ?? throw LuaErr( 1206, "attempt to get length of local 'atc' (a nil value)" );
			var tmp = new List<object?>( atc.Count );
			foreach ( var x in atc ) tmp.Add( x.Name );
			return tmp;
		} );

		r.SetCost( 15 );

		r.Def( "vector entity:nearestPoint( vector point )", GetF( Vec3.Zero, ( s, e, a ) => e.NearestPoint( V( a[1] ) ) ) );

		E2Fn IgniteF( Func<object?[], (double Length, double Radius)> args )
			=> GetF( null, ( s, e, a ) =>
			{
				if ( !IgniteEnabled ) return s.Throw<object?>( "Igniting entities is disabled via wire_expression2_entity_ignite_enabled", null );
				if ( !CanProperty( s, e, "ignite" ) ) return s.Throw<object?>( "You cannot ignite this entity!", null );
				var (length, radius) = args( a );
				e.Ignite( length, radius );
				return null;
			} );

		r.Def( "void entity:ignite()", IgniteF( a => (360, 0) ) );
		r.Def( "void entity:ignite(number length)", IgniteF( a => (Lua.Min( N( a[1] ), IgniteLengthMax ), 0) ) );
		r.Def( "void entity:ignite(number length, number radius)", IgniteF( a => (Lua.Min( N( a[1] ), IgniteLengthMax ), G.Clamp( N( a[2] ), 0, IgniteRadiusMax )) ) );

		r.Def( "void entity:extinguish()", GetF( null, ( s, e, a ) =>
		{
			if ( !CanProperty( s, e, "extinguish" ) ) return s.Throw<object?>( "You cannot extinguish this entity!", null );
			e.Extinguish();
			return null;
		} ) );

		string[] collisionGroups =
		{
			"NONE", "DEBRIS", "DEBRIS_TRIGGER", "INTERACTIVE_DEBRIS", "INTERACTIVE", "PLAYER", "BREAKABLE_GLASS", "VEHICLE",
			"PLAYER_MOVEMENT", "NPC", "IN_VEHICLE", "WEAPON", "VEHICLE_CLIP", "PROJECTILE", "DOOR_BLOCKER", "PASSABLE_DOOR",
			"DISSOLVING", "PUSHAWAY", "NPC_ACTOR", "NPC_SCRIPTED", "WORLD",
		};
		for ( int i = 0; i < collisionGroups.Length; i++ ) r.RegisterConstant( "COLLISION_GROUP_" + collisionGroups[i], (double)i );

		r.Def( "number entity:getCollisionGroup()", GetF( -1.0, ( s, e, a ) => (double)e.GetCollisionGroup() ), "[nodiscard]" );

		r.Def( "void entity:setCollisionGroup(number group)", GetF( null, ( s, e, a ) =>
		{
			double group = N( a[1] );
			if ( group < 0 || group > 20 ) return s.Throw<object?>( "Invalid collision group", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
			if ( e.IsPlayer() ) return s.Throw<object?>( "You cannot set the collision group of a player!", null );
			e.SetCollisionGroup( Lua.ToInt( group ) );
			return null;
		} ) );

		r.Def( "void entity:noCollideAll(number state)", GetF( null, ( s, e, a ) =>
		{
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this prop!", null );
			e.SetCollisionGroup( N( a[1] ) == 0 ? 0 : 20 );
			return null;
		} ) );

		r.SetCost( 5 );

		string[] solids = { "NONE", "BSP", "BBOX", "OBB", "OBB_YAW", "CUSTOM", "VPHYSICS" };
		for ( int i = 0; i < solids.Length; i++ ) r.RegisterConstant( "SOLID_" + solids[i], (double)i );

		r.Def( "number entity:getSolid()", GetF( -1.0, ( s, e, a ) => (double)e.GetSolid() ) );
		r.Def( "number entity:isSolid()", GetF( 0.0, ( s, e, a ) => B( e.IsSolid() ) ) );
		r.Def( "number entity:getGravity()", GetF( -1.0, ( s, e, a ) => e.GetGravity() ) );
		r.Def( "entity entity:getGroundEntity()", GetF( WireEntityRef.Null, ( s, e, a ) => Ref( s, e.GetGroundEntity() ) ) );

		static List<object?> Bounds( (double Min, double Max) b ) => new() { b.Min, b.Max };

		r.Def( "array entity:getFlexBounds(number flex)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			return Bounds( e!.GetFlexBounds( I( a[1] ) ) );
		} );

		r.Def( "number entity:getFlexCount()", GetF( 0.0, ( s, e, a ) => (double)e.GetFlexNum() ) );
		r.Def( "number entity:getFlexID(string flex)", GetF( 0.0, ( s, e, a ) => (double)(e.GetFlexIDByName( S( a[1] ) ) ?? -1) ) );
		r.Def( "number entity:getFlexScale()", GetF( 0.0, ( s, e, a ) => e.GetFlexScale() ) );
		r.Def( "string entity:getFlexName(number id)", GetF( "", ( s, e, a ) => e.GetFlexName( I( a[1] ) ) ?? "" ) );
		r.Def( "number entity:getFlexWeight(number flex)", GetF( 0.0, ( s, e, a ) => e.GetFlexWeight( I( a[1] ) ) ) );
		r.Def( "number entity:hasFlexes()", GetF( 0.0, ( s, e, a ) => B( e.HasFlexManipulator() ) ) );

		r.SetCost( 15 );

		r.Def( "array entity:getFlexBounds(string flex)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			var flex = e!.GetFlexIDByName( S( a[1] ) );
			return flex is { } id ? Bounds( e.GetFlexBounds( id ) ) : new List<object?>();
		} );

		r.Def( "number entity:getFlexWeight(string flex)", GetF( 0.0, ( s, e, a ) =>
			e.GetFlexIDByName( S( a[1] ) ) is { } id ? e.GetFlexWeight( id ) : 0.0 ) );

		r.SetCost( 50 );

		r.Def( "array entity:getFlexes()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			return ZeroBased( e!.GetFlexNum(), e.GetFlexName, s );
		} );

		r.SetCost( 5 );

		r.Def( "number entity:getModelBoneCount()", GetF( 0.0, ( s, e, a ) => (double)e.GetBoneCount() ) );
		r.Def( "number entity:getModelBoneIndex(string bone_name)", GetF( 0.0, ( s, e, a ) => (double)(e.LookupBone( S( a[1] ) ) ?? -1) ) );
		r.Def( "string entity:getModelBoneName(bone_index)", GetF( "", ( s, e, a ) => e.GetBoneName( I( a[1] ) ) ?? "" ) );

		r.SetCost( 50 );

		r.Def( "array entity:getModelBones()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			return ZeroBased( e!.GetBoneCount(), i => e.GetBoneName( i ), s );
		} );

		r.RegisterEvent( "entityCreated", new[] { ("Entity", "e") } );
		r.RegisterEvent( "entityRemoved", new[] { ("Entity", "e") } );
	}

	static string Upperfirst( string word ) => Lua.Upper( Lua.Sub( word, 1, 1 ) ) + Lua.Lower( Lua.Sub( word, 2 ) );

	/// <summary>The "postinit" callback: E[key, type] get/set for every type but gtable, kept per owner (self.uid).</summary>
	public static void PostInit( E2Registry r )
	{
		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			if ( id == "xgt" ) continue;
			r.SetCost( 5 );

			r.RegisterOperator( "indexget", "es" + id, id, ( s, a, t ) =>
			{
				var ent = Resolve( a[0] );
				var tbls = StoreOf( World( s ) ).EntTbls;
				if ( Valid( ent ) && tbls.TryGetValue( GlobalVarsLib.Uid( s ), out var user ) && user.TryGetValue( ent!, out var vals )
					&& vals.TryGetValue( S( a[1] ), out var v ) )
					return v; // the value stored under this key, whatever type it was set as
				return r.DefaultFor( id );
			} );

			r.RegisterOperator( "indexset", "es" + id, id, ( s, a, t ) =>
			{
				var ent = Resolve( a[0] );
				if ( Valid( ent ) && a[2] != null )
				{
					var w = World( s );
					CallOnRemove( w, ent!, "E2_ClearEntTbls", CleanEntsTbls( w ) );
					var tbls = StoreOf( w ).EntTbls;
					var uid = GlobalVarsLib.Uid( s );
					if ( !tbls.TryGetValue( uid, out var user ) ) tbls[uid] = user = new();
					if ( !user.TryGetValue( ent!, out var vals ) ) user[ent!] = vals = new();
					vals[S( a[1] )] = a[2]!;
				}
				return null;
			} );
		}
	}

	static Action<IGameEntity> CleanEntsTbls( WireWorld w ) => ent =>
	{
		var tbls = StoreOf( w ).EntTbls;
		foreach ( var k in new List<string>( tbls.Keys ) )
		{
			tbls[k].Remove( ent );
			if ( tbls[k].Count == 0 ) tbls.Remove( k );
		}
	};
}
