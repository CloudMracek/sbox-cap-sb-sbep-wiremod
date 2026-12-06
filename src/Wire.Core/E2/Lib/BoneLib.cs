using System;
using System.Collections.Generic;
using Wire.Gates;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/bone.lua: the bone type (a PhysObj, <see cref="IGamePhysics"/>) and its functions, plus <c>ranger:bone()</c> of
/// ranger.lua. A bone is valid when its PhysObj is and the entity it belongs to is. The bones of an entity are cached
/// on first use (E2Lib.getBone) and forgotten when the entity is removed.
/// <para>
/// <c>entity:bones()</c> returns Lua's table with the index-0 bone at key 0; an E2 array here is a list, so that first
/// bone is not reachable and the list holds bones 1... (upstream, R[1] is bone 1 too, and R:count() is the same).
/// </para>
/// </summary>
public static class BoneLib
{
	sealed class Store
	{
		public readonly Dictionary<IGameEntity, SortedDictionary<double, IGamePhysics>> Bones = new();
	}

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "bone", out var st ) ) w.Globals["bone"] = st = new Store();
		return (Store)st;
	}

	/// <summary>hook "EntityRemoved" (wire_expression2_bone).</summary>
	public static void EntityRemoved( WireWorld w, IGameEntity ent ) => StoreOf( w ).Bones.Remove( ent );

	/// <summary>E2Lib.getBone(entity, index): the cached PhysObj, nil if there is none or it is invalid.</summary>
	public static IGamePhysics? GetBone( E2Context s, IGameEntity entity, double index )
	{
		var bones = StoreOf( s.Entity!.World ).Bones;
		if ( !bones.TryGetValue( entity, out var map ) ) bones[entity] = map = new();
		if ( !map.TryGetValue( index, out var bone ) )
		{
			var got = entity.GetPhysicsObjectNum( Lua.ToInt( index ) );
			if ( got == null ) return null;
			map[index] = bone = got;
		}
		return bone.IsValid ? bone : null;
	}

	/// <summary>isValidBone(bone): the bone's entity, or null.</summary>
	public static IGameEntity? ValidBone( object? bone )
		=> bone is IGamePhysics { IsValid: true } p && p.GetEntity() is { IsValid: true } e ? e : null;

	/// <summary>The type check of the bone type: invalid bones are not bones.</summary>
	public static bool NotABone( object? v ) => ValidBone( v ) == null;

	static string Tostring( object? b )
	{
		var ent = ValidBone( b );
		if ( ent == null ) return "(null bone)";
		int idx = ((IGamePhysics)b!).GetIndex();
		return $"bone {idx} [{ent.GetBoneName( ent.TranslatePhysBoneToBone( idx ) )}][Entity {ent.EntIndex}]";
	}

	static Vec3 V( object? v ) => (Vec3)v!;
	static double N( object? v ) => (double)v!;

	static Vec3 Normal( Vec3 v ) { double l = v.Length; return l == 0 ? Vec3.Zero : v / l; }

	const double Rad2Deg = 180 / Math.PI;

	/// <summary>Defines a bone method: bad bone throws "Invalid bone!" with <paramref name="bad"/>.</summary>
	static E2Fn BoneF( object? bad, Func<E2Context, IGamePhysics, object?[], object?> body )
		=> ( s, a, t ) => ValidBone( a[0] ) == null ? s.Throw( "Invalid bone!", bad ) : body( s, (IGamePhysics)a[0]!, a );

	/// <summary>A bone method that also needs the owner of its entity.</summary>
	static E2Fn OwnedF( Func<E2Context, IGamePhysics, object?[], object?> body )
		=> ( s, a, t ) =>
		{
			var ent = ValidBone( a[0] );
			if ( ent == null ) return s.Throw<object?>( "Invalid bone!", null );
			if ( !IsOwner( s, ent ) ) return s.Throw<object?>( "You do not own this entity!", null );
			return body( s, (IGamePhysics)a[0]!, a );
		};

	public static void Register( E2Registry r )
	{
		r.SetCost( 1 );
		r.Def( "number operator_is(bone this)", ( s, a, t ) => ValidBone( a[0] ) != null ? 1.0 : 0.0 );

		r.SetCost( 3 );
		r.Def( "bone entity:bone(index)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			double index = N( a[1] );
			if ( index < 0 ) return s.Throw<object?>( "Invalid bone index " + Lua.Num( index ), null );
			if ( index >= e!.GetPhysicsObjectCount() ) return null;
			return GetBone( s, e, index );
		} );

		r.Def( "array entity:bones()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			int count = e!.GetPhysicsObjectCount();
			for ( int i = 0; i < count; i++ ) GetBone( s, e, i );
			var ret = new List<object?>();
			if ( StoreOf( s.Entity!.World ).Bones.TryGetValue( e, out var map ) )
				for ( double i = 1; map.TryGetValue( i, out var b ); i++ ) ret.Add( b );
			return ret;
		} );

		r.Def( "number entity:boneCount()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			return (double)e!.GetPhysicsObjectCount();
		} );

		r.SetCost( 1 );
		r.Def( "bone nobone()", ( s, a, t ) => null );
		r.Def( "entity bone:entity()", ( s, a, t ) => Ref( s, ValidBone( a[0] ) ) );
		r.Def( "number bone:index()", ( s, a, t ) => ValidBone( a[0] ) != null ? (double)((IGamePhysics)a[0]!).GetIndex() : -1.0 );

		r.Def( "vector bone:pos()", BoneF( Vec3.Zero, ( s, p, a ) => p.GetPos() ) );
		r.Def( "vector bone:forward()", BoneF( Vec3.Zero, ( s, p, a ) => p.LocalToWorld( new Vec3( 1, 0, 0 ) ) - p.GetPos() ) );
		r.Def( "vector bone:right()", BoneF( Vec3.Zero, ( s, p, a ) => p.LocalToWorld( new Vec3( 0, -1, 0 ) ) - p.GetPos() ) );
		r.Def( "vector bone:up()", BoneF( Vec3.Zero, ( s, p, a ) => p.LocalToWorld( new Vec3( 0, 0, 1 ) ) - p.GetPos() ) );
		r.Def( "vector bone:vel()", BoneF( Vec3.Zero, ( s, p, a ) => p.GetVelocity() ) );
		r.Def( "vector bone:velL()", BoneF( Vec3.Zero, ( s, p, a ) => p.WorldToLocal( p.GetVelocity() + p.GetPos() ) ) );
		r.Def( "vector bone:toWorld(vector pos)", BoneF( Vec3.Zero, ( s, p, a ) => p.LocalToWorld( V( a[1] ) ) ) );
		r.Def( "vector bone:toLocal(vector pos)", BoneF( Vec3.Zero, ( s, p, a ) => p.WorldToLocal( V( a[1] ) ) ) );
		r.Def( "angle bone:angVel()", BoneF( Ang.Zero, ( s, p, a ) => { var v = p.GetAngleVelocity(); return new Ang( v.Y, v.Z, v.X ); } ) );
		r.Def( "vector bone:angVelVector()", BoneF( Vec3.Zero, ( s, p, a ) => p.GetAngleVelocity() ) );
		r.Def( "angle bone:angles()", BoneF( Ang.Zero, ( s, p, a ) => { var g = p.GetAngles(); return new Ang( g.P, g.Y, g.R ); } ) );

		r.Def( "number bone:bearing(vector pos)", BoneF( 0.0, ( s, p, a ) =>
		{
			var pos = p.WorldToLocal( V( a[1] ) );
			return Rad2Deg * -Math.Atan2( pos.Y, pos.X );
		} ) );

		r.Def( "number bone:elevation(vector pos)", BoneF( 0.0, ( s, p, a ) =>
		{
			var pos = p.WorldToLocal( V( a[1] ) );
			double len = pos.Length;
			if ( len < 0 ) return 0.0;
			return Rad2Deg * Math.Asin( pos.Z / len );
		} ) );

		r.Def( "angle bone:heading(vector pos)", BoneF( Ang.Zero, ( s, p, a ) =>
		{
			var pos = p.WorldToLocal( V( a[1] ) );
			double bearing = Rad2Deg * -Math.Atan2( pos.Y, pos.X );
			double len = pos.Length;
			if ( len < 0 ) return new Ang( 0, bearing, 0 );
			return new Ang( Rad2Deg * Math.Asin( pos.Z / len ), bearing, 0 );
		} ) );

		r.Def( "number bone:mass()", BoneF( 0.0, ( s, p, a ) => p.GetMass() ) );
		r.Def( "vector bone:massCenter()", BoneF( Vec3.Zero, ( s, p, a ) => p.LocalToWorld( p.GetMassCenter() ) ) );
		r.Def( "vector bone:massCenterL()", BoneF( Vec3.Zero, ( s, p, a ) => p.GetMassCenter() ) );
		r.Def( "void bone:setMass(mass)", OwnedF( ( s, p, a ) => { p.SetMass( G.Clamp( N( a[1] ), 0.001, 50000 ) ); return null; } ) );
		r.Def( "vector bone:inertia()", BoneF( Vec3.Zero, ( s, p, a ) => p.GetInertia() ) );

		// ---- forces ----
		r.SetCost( 30 );
		r.Def( "void bone:applyForce(vector force)", OwnedF( ( s, p, a ) =>
		{
			p.ApplyForceCenter( ClampForce( Game( s ), V( a[1] ) ) );
			return null;
		} ) );

		r.Def( "void bone:applyOffsetForce(vector force, vector pos)", OwnedF( ( s, p, a ) =>
		{
			var g = Game( s );
			p.ApplyForceOffset( ClampForce( g, V( a[1] ) ), ClampForce( g, V( a[2] ) ) );
			return null;
		} ) );

		r.Def( "void bone:applyAngForce(angle angForce)", OwnedF( ( s, p, a ) =>
		{
			var af = (Ang)a[1]!;
			if ( af.P == 0 && af.Y == 0 && af.R == 0 ) return null;
			var c = ClampForce( Game( s ), new Vec3( af.P, af.Y, af.R ) );

			var pos = p.GetPos();
			var forward = p.LocalToWorld( new Vec3( 1, 0, 0 ) ) - pos;
			var left = p.LocalToWorld( new Vec3( 0, 1, 0 ) ) - pos;
			var up = p.LocalToWorld( new Vec3( 0, 0, 1 ) ) - pos;

			if ( c.X != 0 )
			{
				var pitch = up * (c.X * 0.5);
				p.ApplyForceOffset( forward, pitch );
				p.ApplyForceOffset( forward * -1, pitch * -1 );
			}
			if ( c.Y != 0 )
			{
				var yaw = forward * (c.Y * 0.5);
				p.ApplyForceOffset( left, yaw );
				p.ApplyForceOffset( left * -1, yaw * -1 );
			}
			if ( c.Z != 0 )
			{
				var roll = left * (c.Z * 0.5);
				p.ApplyForceOffset( up, roll );
				p.ApplyForceOffset( up * -1, roll * -1 );
			}
			return null;
		} ) );

		r.Def( "void bone:applyTorque(vector torque)", OwnedF( ( s, p, a ) =>
		{
			var torque = V( a[1] );
			if ( torque.X == 0 && torque.Y == 0 && torque.Z == 0 ) return null;
			var g = Game( s );
			var tq = ClampForce( g, torque );
			double amount = tq.Length;

			// local to world axis
			tq = p.LocalToWorld( tq ) - p.GetPos();

			Vec3 off;
			if ( Math.Abs( tq.X ) > amount * 0.1 || Math.Abs( tq.Z ) > amount * 0.1 ) off = new Vec3( -tq.Z, 0, tq.X );
			else off = new Vec3( -tq.Y, tq.X, 0 );
			off = Normal( off ) * amount * 0.5;

			var dir = Normal( tq.Cross( off ) );
			dir = ClampForce( g, dir );
			off = ClampForce( g, off );

			p.ApplyForceOffset( dir, off );
			p.ApplyForceOffset( dir * -1, off * -1 );
			return null;
		} ) );

		r.SetCost( 2 );
		r.Def( "number bone:isFrozen()", BoneF( 0.0, ( s, p, a ) => p.IsMoveable() ? 0.0 : 1.0 ) );

		r.SetCost( 10 );
		r.Def( "void bone:boneGravity(gravity)", OwnedF( ( s, p, a ) => { p.EnableGravity( N( a[1] ) != 0 ); return null; } ) );

		r.Def( "string bone:getBoneName()", ( s, a, t ) =>
		{
			var ent = ValidBone( a[0] );
			if ( ent == null ) return s.Throw( "Invalid bone!", "" );
			return ent.GetBoneName( ent.TranslatePhysBoneToBone( ((IGamePhysics)a[0]!).GetIndex() ) );
		} );

		r.Def( "number bone:toModelBone()", ( s, a, t ) =>
		{
			var ent = ValidBone( a[0] );
			if ( ent == null ) return s.Throw( "Invalid bone!", -1.0 );
			return (double)ent.TranslatePhysBoneToBone( ((IGamePhysics)a[0]!).GetIndex() );
		} );

		r.Def( "bone entity:fromModelBone(index)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			return GetBone( s, e!, e!.TranslateBoneToPhysBone( Lua.ToInt( N( a[1] ) ) ) );
		} );

		r.Def( "string toString(bone b)", ( s, a, t ) => Tostring( a[0] ) );

		// ranger.lua: needs the bone cache
		r.CurrentExtension = "ranger";
		r.SetCost( 2 );
		r.Def( "bone ranger:bone()", ( s, a, t ) =>
		{
			if ( a[0] is not TraceResult tr ) return s.Throw<object?>( "Invalid ranger!", null );
			var ent = tr.Entity;
			if ( !Valid( ent ) ) return null;
			return GetBone( s, ent!, tr.PhysicsBone );
		} );
	}
}
