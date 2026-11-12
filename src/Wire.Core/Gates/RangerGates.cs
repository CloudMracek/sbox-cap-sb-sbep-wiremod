using System.Collections.Generic;
using System.Linq;
using static Wire.Gates.G;
using static Wire.Gates.Ents;

namespace Wire.Gates;

/// <summary>
/// lua/wire/gates/rangerdata.lua. RANGER values are <see cref="TraceResult"/>s; an unwired RANGER input
/// is nil (E2 registers the type with a nil zero). The hull gates' vec0 / vec1 fallbacks are undefined
/// globals upstream, but only replace non-vectors, which typed inputs never carry.
/// </summary>
static class RangerGates
{
	static readonly string[] RangerIn = { "RANGER" };
	static readonly string[] RangerOut = { "RANGER" };
	static readonly string[] AIn = { "A" };

	static TraceResult? R( object? v ) => v as TraceResult;

	/// <summary>The hull gates' filter: the valid entries of Filter, then the parent; nil when empty.</summary>
	static IReadOnlyList<IGameEntity>? HullFilter( WireGate gate, object? filterArray, IGameEntity? parent )
	{
		var filter = new List<IGameEntity>();
		foreach ( var e in ValidEntities( filterArray ) )
			if ( E( gate, e ) is { } ge ) filter.Add( ge );
		if ( Valid( parent ) ) filter.Add( parent! );
		return filter.Count > 0 ? filter : null;
	}

	public static void Register( GateGroup g )
	{
		g.Category( "Ranger" );

		g.Add( new GateAction
		{
			Key = "rd_trace", Name = "Trace", Description = "Traces a line between two positions and outputs a ranger data.",
			Inputs = new[] { "Startpos", "Endpos" }, InputTypes = new[] { "VECTOR", "VECTOR" }, OutputTypes = RangerOut, Timed = true,
			Output = ( gate, a ) => Game( gate ).TraceLine( new TraceData { Start = V( a[0] ), EndPos = V( a[1] ) } ),
			Label = ( o, a ) => Fmt( "trace(%s , %s)", a[0], a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "rd_hitpos", Name = "Hit Position", Description = "Outputs the hit position of the ranger.",
			Inputs = AIn, InputTypes = RangerIn, OutputTypes = new[] { "VECTOR" }, Timed = true,
			Output = ( gate, a ) =>
			{
				if ( R( a[0] ) is not { } r ) return Vec3.Zero;
				return r.StartSolid ? r.StartPos : r.HitPos;
			},
			Label = ( o, a ) => { var v = V( o ); return Fmt( "hitpos(%s) = (%d,%d,%d)", a[0], v.X, v.Y, v.Z ); },
		} );

		g.Add( new GateAction
		{
			Key = "rd_hitnorm", Name = "Hit Normal", Description = "Outputs the direction of the hit surface.",
			Inputs = AIn, InputTypes = RangerIn, OutputTypes = new[] { "VECTOR" }, Timed = true,
			Output = ( gate, a ) => R( a[0] ) is { } r ? r.HitNormal : Vec3.Zero,
			Label = ( o, a ) => { var v = V( o ); return Fmt( "hitnormal(%s) = (%d,%d,%d)", a[0], v.X, v.Y, v.Z ); },
		} );

		g.Add( new GateAction
		{
			Key = "rd_entity", Name = "Entity", Description = "Outputs the entity that the ranger hit, if it did.",
			Inputs = AIn, InputTypes = RangerIn, OutputTypes = new[] { "ENTITY" }, Timed = true,
			Output = ( gate, a ) => R( a[0] ) is { } r ? Ref( r.Entity ) : WireEntityRef.Null,
			Label = ( o, a ) => Fmt( "hitentity(%s) = %s", a[0], Tostr( o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "rd_hitworld", Name = "Hit World", Description = "Outputs 1 if the ranger hit the world.",
			Inputs = AIn, InputTypes = RangerIn, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) => R( a[0] ) is { } r ? B( r.HitWorld ) : 0.0,
			// `Out and 1 or 0`: Out is a number, always truthy.
			Label = ( o, a ) => Fmt( "hitworld(%s) = %d", a[0], T( o ) ? 1.0 : 0.0 ),
		} );

		g.Add( new GateAction
		{
			Key = "rd_hit", Name = "Hit", Description = "Outputs 1 if the ranger hit anything.",
			Inputs = AIn, InputTypes = RangerIn, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) => R( a[0] ) is { } r ? B( r.Hit ) : 0.0,
			Label = ( o, a ) => Fmt( "hit(%s) = %d", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "rd_distance", Name = "Distance", Description = "Outputs the distance of the ranger hit.",
			Inputs = AIn, InputTypes = RangerIn, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				if ( R( a[0] ) is not { } r ) return 0.0;
				double d = (r.HitPos - r.StartPos).Length;
				if ( r.StartSolid ) return d * (1 / (1 - r.FractionLeftSolid) - 1);
				return d;
			},
			Label = ( o, a ) => Fmt( "distance(%s) = %d", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "rd_hull_pos", Name = "Hull Trace (By Position)",
			Description = "Performs a box-shaped (hull) trace between two positions and outputs ranger data. If Parent is provided, StartPos and EndPos are treated as local offsets relative to that entity.",
			Inputs = new[] { "StartPos", "EndPos", "Size", "Filter", "Parent" },
			InputTypes = new[] { "VECTOR", "VECTOR", "VECTOR", "ARRAY", "ENTITY" },
			OutputTypes = RangerOut, Timed = true,
			Output = ( gate, a ) =>
			{
				Vec3 start = V( a[0] ), end = V( a[1] ), size = V( a[2] );
				var parent = E( gate, a[4] );
				if ( Valid( parent ) )
				{
					start = parent!.LocalToWorld( start );
					end = parent.LocalToWorld( end );
				}
				var half = size * 0.5;
				return Game( gate ).TraceHull( new TraceData { Start = start, EndPos = end, Mins = -half, Maxs = half, Filter = HullFilter( gate, a[3], parent ) } );
			},
			Label = ( o, a ) => Fmt( "hullTrace(%s → %s)", Tostr( a[0] ), Tostr( a[1] ) ),
		} );

		g.Add( new GateAction
		{
			Key = "rd_hull_ang", Name = "Hull Trace (By Angle)",
			Description = "Performs a box-shaped (hull) trace from a start position along an angle for a set distance, and outputs ranger data. If Parent is provided, StartPos and Angle are treated as local offset and local angle relative to that entity.",
			Inputs = new[] { "StartPos", "Angle", "Distance", "Size", "Filter", "Parent" },
			InputTypes = new[] { "VECTOR", "ANGLE", "NORMAL", "VECTOR", "ARRAY", "ENTITY" },
			OutputTypes = RangerOut, Timed = true,
			Output = ( gate, a ) =>
			{
				Vec3 start = V( a[0] ), size = V( a[3] );
				Ang ang = A( a[1] );
				double distance = N( a[2] );
				if ( distance == 0 ) distance = 4096;
				var parent = E( gate, a[5] );
				if ( Valid( parent ) )
				{
					start = parent!.LocalToWorld( start );
					ang = parent.LocalToWorldAngles( ang );
				}
				var end = start + AngleVectors( ang ).Forward * distance;
				var half = size * 0.5;
				return Game( gate ).TraceHull( new TraceData { Start = start, EndPos = end, Mins = -half, Maxs = half, Filter = HullFilter( gate, a[4], parent ) } );
			},
			Label = ( o, a ) => Fmt( "hullTrace(%s, %s, dist=%s)", Tostr( a[0] ), Tostr( a[1] ), Tostr( a[2] ) ),
		} );

		g.Category();
	}
}
