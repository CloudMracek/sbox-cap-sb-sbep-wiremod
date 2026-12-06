using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

public static partial class util
{
	static readonly Random sharedRandom = new( 0 );
	/// <summary>util.SharedRandom(name, min, max): GAP, GMod seeds it by name and the prediction frame; the shim draws from one stream.</summary>
	public static double SharedRandom( string name, double min, double max ) => min + sharedRandom.NextDouble() * (max - min);
}

/// <summary>The entities that have a SplodePos field (gate_nuke), which StarGate.LOS traces from.</summary>
public interface IHasSplodePos { Vec3 SplodePos { get; } }

/// <summary>lua/stargate/shared/cap.lua: a global library with bunch of usefull functions often used in entities on both sides. Copyright (C) 2011 Madman07</summary>
public static partial class StarGate
{
	public static List<T> TableRemove<T>( IEnumerable<T> reftable, T value )
	{
		var new_t = new List<T>();
		foreach ( var v in reftable )
		{
			if ( !Equals( v, value ) )
			{
				new_t.Add( v );
			}
		}
		return new_t;
	}

	public static (double, double) WorldToScreen( Vec3 vWorldPos, Vec3 vPos, double vScale, Ang aRot )
	{
		vWorldPos = vWorldPos - vPos;
		vWorldPos = vWorldPos.Rotate( new Ang( 0, -aRot.Y, 0 ) );
		vWorldPos = vWorldPos.Rotate( new Ang( -aRot.P, 0, 0 ) );
		vWorldPos = vWorldPos.Rotate( new Ang( 0, 0, -aRot.R ) );
		return (vWorldPos.X / vScale, (-vWorldPos.Y) / vScale);
	}

	public static bool IsInScreenBox( double boxx, double boxy, double sizex, double sizey, double x, double y )
	{
		if ( ( x > boxx && x < boxx + sizex ) && ( y > boxy && y < boxy + sizey ) )
		{
			return true;
		}
		else
		{
			return false;
		}
	}

	// local function InitPostEntity(): physenv.GetPerformanceSettings().MaxVelocity = 20000; physenv.SetPerformanceSettings( settings ).
	// GAP: the physics engine of S&box has no performance settings table; the hook "InitPostEntity" / "LoadPhysicsModule" is registered in RegisterServerCapHooks and the body stays the Lua as comments.
	public static void InitPostEntity()
	{
		// local settings = physenv.GetPerformanceSettings();
		// change velocity for bullets
		// settings.MaxVelocity = 20000;
		// physenv.SetPerformanceSettings( settings );
	}

	public static bool IsEntityValid( Entity? entity ) => Gmod.IsValid( entity );

	public static Vec3? GetEntityCentre2( Entity? entity ) // Get the centre of the gate
	{
		if ( entity == null )
		{
			Gmod.Msg( "Entity passed to GetEntityCentre(entity) cannot be nil.\n" );
			return null;
		}

		var (min, max) = entity.WorldSpaceAABB();
		var offset = ( min + max ) / 2;

		return offset;
	}

	/// <summary>StarGate.IsStargateOutbound(gate) (shared/cap.lua): IsStargateOpen(gate) == true and (gate.outbound == true or gate.Outbound == true).</summary>
	public static bool IsStargateOutbound( Entity gate ) => IsStargateOpen( gate ) == true && ( gate["outbound"] is true || gate["Outbound"] is true );

	/// <summary>StarGate.IsStargateDialling(gate) (shared/cap.lua): gate.inuse == true or gate.Dialling == true.</summary>
	public static bool IsStargateDialling( Entity gate ) => gate["inuse"] is true || gate["Dialling"] is true;

	/// <summary>StarGate.IsProtectedByGateSpawner(entity) (shared/cap.lua).</summary>
	public static bool IsProtectedByGateSpawner( Entity entity ) => entity.GetNetworkedBool( "GateSpawnerProtected", false ) || entity["GateSpawnerProtected"] is true;

	public static Entity? GetMultipleOwnerClientSide( Entity ent ) // Ugly, no validation, but works :p
	{
		var own = ent;
		if ( Gmod.IsValid( own ) )
		{
			if ( own.IsPlayer() ) return own;

			own = ent.GetOwner()!;
			if ( Gmod.IsValid( own ) )
			{
				if ( own.IsPlayer() ) return own;

				own = ent.GetOwner()!;
				if ( Gmod.IsValid( own ) )
				{
					if ( own.IsPlayer() ) return own;
				}
			}
		}
		return null;
	}

	public static bool IsInEllipsoid( Vec3 pos, Entity ent, Vec3 dimension )
	{
		var pos2 = ent.WorldToLocal( pos );

		var d = Math.Pow( pos2.X, 2 ) / Math.Pow( dimension.X, 2 );
		var e = Math.Pow( pos2.Y, 2 ) / Math.Pow( dimension.Y, 2 );
		var f = Math.Pow( pos2.Z, 2 ) / Math.Pow( dimension.Z, 2 );

		return d + e + f < 1;
	}

	public static bool IsInCuboid( Vec3 pos, Entity ent, Vec3 dimension )
	{
		var pos2 = ent.WorldToLocal( pos );

		var d = Math.Abs( pos2.X / dimension.X );
		var e = Math.Abs( pos2.Y / dimension.Y );
		var f = Math.Abs( pos2.Z / dimension.Z );

		return !(d < 1 && e < 1 && f < 1);
	}

	/// <summary>
	/// GAP: the Lua does <c>dimension.z = dimension.z/2</c> on the caller's vector (the core's TraceSize is mutated by every call
	/// below 2/5 c); Vec3 is a value in C#, so only this call sees the halved dimension.
	/// </summary>
	public static bool IsInAltantisoid( Vec3 pos, Entity ent, Vec3 dimension )
	{
		var pos2 = ent.WorldToLocal( pos );
		bool is_in;

		// if its higher than 2/5 c
		if ( pos2.Z > (2 * dimension.Z / 5) )
		{
			is_in = IsInEllipsoid( pos, ent, dimension );
		}
		else
		{
			dimension = new Vec3( dimension.X, dimension.Y, dimension.Z / 2 );
			is_in = IsInEllipsoid( pos, ent, dimension ); // lower than 2/5c its flatened
		}

		return is_in;
	}

	public static bool? IsInShieldCore( Entity ent, Vec3 v )
	{
		if ( ent is not IShieldCoreShape c ) return null;
		if ( c.ShShap == 1 ) return IsInEllipsoid( v, ent, c.GetTraceSize() );
		else if ( c.ShShap == 2 ) return IsInCuboid( v, ent, c.GetTraceSize() );
		else if ( c.ShShap == 3 ) return IsInAltantisoid( v, ent, c.GetTraceSize() );
		return null;
	}

	public static Trace.Hit? RayPhysicsPluckerIntersect( TraceRes trace, Vec3 dir, Entity ent, bool in_shape )
	{
		bool hitted = false; Vec3 hitpos = default, hitnorm = default; double fraction = 0;
		Vec3 TA, TB, TC;
		double a0, a1, a2, a3, a4, a5;
		double b0, b1, b2, b3, b4, b5;
		double c0, c1, c3;
		double A, B;

		var LA = ent.WorldToLocal( trace.StartPos );
		var LB = ent.WorldToLocal( trace.HitPos );

		// Plucker ray coefs.
		var r0 = LA.X * LB.Y - LB.X * LA.Y;
		var r1 = LA.X * LB.Z - LB.X * LA.Z;
		var r2 = LA.X - LB.X;
		var r3 = LA.Y * LB.Z - LB.Y * LA.Z;
		var r4 = LA.Z - LB.Z;
		var r5 = LB.Y - LA.Y;

		var RayModel = ((IShieldCoreShape)ent).RayModel;

		// ran over every triangle in physics
		for ( int i = 0; i < RayModel.Count; i += 3 )
		{
			if ( in_shape ) // if in shield then counter clock wise order
			{
				TA = RayModel[i];
				TB = RayModel[i + 1];
				TC = RayModel[i + 2];
			}
			else
			{
				TA = RayModel[i + 2];
				TB = RayModel[i + 1];
				TC = RayModel[i];
			}

			// Plucker triangle coefs.
			a0 = TA.X * TB.Y - TB.X * TA.Y;
			a1 = TA.X * TB.Z - TB.X * TA.Z;
			a2 = TA.X - TB.X;
			a3 = TA.Y * TB.Z - TB.Y * TA.Z;
			a4 = TA.Z - TB.Z;
			a5 = TB.Y - TA.Y;

			b0 = TB.X * TC.Y - TC.X * TB.Y;
			b1 = TB.X * TC.Z - TC.X * TB.Z;
			b2 = TB.X - TC.X;
			b3 = TB.Y * TC.Z - TC.Y * TB.Z;
			b4 = TB.Z - TC.Z;
			b5 = TC.Y - TB.Y;

			c0 = TC.X * TA.Y - TA.X * TC.Y;
			c1 = TC.X * TA.Z - TA.X * TC.Z;
			c3 = TC.Y * TA.Z - TA.Y * TC.Z;

			// helper coefs.
			A = r0 * a4 + r1 * a5 + r3 * a2;
			B = r0 * b4 + r1 * b5 + r3 * b2;

			// calculate intersection (only true, false)
			if ( A + r2 * a3 + r4 * a0 + r5 * a1 < 0 ) { }
			else if ( B + r2 * b3 + r4 * b0 + r5 * b1 < 0 ) { }
			else if ( r2 * c3 + r4 * c0 + r5 * c1 - A - B < 0 ) { }
			else
			{
				var aa = ent.LocalToWorld( TA );
				var bb = ent.LocalToWorld( TB );
				var cc = ent.LocalToWorld( TC );

				// calculate intersection point for our triangle, there will be just one triangle so dont worry
				(hitted, hitpos, hitnorm, fraction) = RayTriangleIntersect( trace.StartPos, dir, aa, bb, cc );
				break;
			}
		}

		//return data or nil
		if ( hitted ) return new Trace.Hit { HitPos = hitpos, Fraction = fraction, HitNormal = hitnorm };
		else return null;
	}

	public static (bool, Vec3, Vec3, double) RayTriangleIntersect( Vec3 start, Vec3 dir, Vec3 v1, Vec3 v2, Vec3 v3 )
	{
		var norm = SourceMath.Normalized( (v2 - v1).Cross( v3 - v2 ) ); // get normal of the triangle
		var dot = norm.Dot( v2 - v1 ); // get dot product for further use

		// Now find plane (defined by DISTANCE, NORMAL) from three points
		var dist = -1 * (v1.Dot( norm ));

		// Find line/plane intersection
		var den = norm.Dot( dir );

		// If den is 0 line is parallel to plane
		if ( den == 0 ) return (false, default, default, 0);

		// trace fraction
		var t = (-1 * (norm.Dot( start ) + dist)) / den;

		// and our point
		var p = start + dir * t;

		debugoverlay.Line( v1, v2, 2, new WireColor( 255, 255, 255, 255 ) );
		debugoverlay.Line( v2, v3, 2, new WireColor( 255, 255, 255, 255 ) );
		debugoverlay.Line( v1, v3, 2, new WireColor( 255, 255, 255, 255 ) );

		//is it really intersecting?
		if ( PointInTriangle( p, v1, v2, v3 ) )
		{
			norm = SourceMath.Normalized( (v2 - v1).Cross( v3 - v2 ) ); // do one more time jsut to be sure
			return (true, p, norm, t);
		}
		else return (false, default, default, 0);
	}

	public static bool SameSide( Vec3 p1, Vec3 p2, Vec3 a, Vec3 b )
	{
		var cp1 = (b - a).Cross( p1 - a );
		var cp2 = (b - a).Cross( p2 - a );
		if ( cp1.Dot( cp2 ) >= 0 ) return true;
		else return false;
	}

	public static bool PointInTriangle( Vec3 p, Vec3 a, Vec3 b, Vec3 c )
	{
		if ( SameSide( p, a, b, c ) && SameSide( p, b, a, c ) && SameSide( p, c, a, b ) ) return true;
		else return false;
	}

	public static bool IsRayBoxIntersect( Vec3 start, Vec3 hit, Entity ent )
	{
		var box_size = ((IShieldCoreShape)ent).GetTraceSize();

		// Put line in box space
		var new_start = ent.WorldToLocal( start );
		var new_end = ent.WorldToLocal( hit );

		// Get line midpoint and extent
		var LMid = (new_start + new_end) / 2;
		var L = (new_start - LMid);
		var LExt = new Vec3( Math.Abs( L.X ), Math.Abs( L.Y ), Math.Abs( L.Z ) );

		// Use Separating Axis Test
		// Separation vector from box center to line center is LMid, since the line is in box space
		if ( Math.Abs( LMid.X ) > (box_size.X + LExt.X) ) return false;
		if ( Math.Abs( LMid.Y ) > (box_size.Y + LExt.Y) ) return false;
		if ( Math.Abs( LMid.Z ) > (box_size.Z + LExt.Z) ) return false;

		// Crossproducts of line and each axis
		if ( Math.Abs( LMid.Y * L.Z - LMid.Z * L.Y ) > (box_size.Y * LExt.Z + box_size.Z * LExt.Y) ) return false;
		if ( Math.Abs( LMid.X * L.Z - LMid.Z * L.X ) > (box_size.X * LExt.Z + box_size.Z * LExt.X) ) return false;
		if ( Math.Abs( LMid.X * L.Y - LMid.Y * L.X ) > (box_size.X * LExt.Y + box_size.Y * LExt.X) ) return false;

		// No separating axis, the line intersects
		return true;
	}

	//################# Instead of overwriting the FireBullets function twice (shield/eventhorizon) to recognize bullets, we create a customhook here @aVoN
	//################# I know that hooks are good way of doing that, but some gmod update broke then and i had nbo idea how to fix them, so i turend it ent side into a function @Mad
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, object?> Bullets = new();

	/// <summary>StarGate.FindInsideRotatedBox(centre, min, max, ang) (shared/cap.lua): THANK YOU aVoN. The entities inside the box rotated by ang (the Lua table with its nil holes is the list of the kept ones, in pairs order).</summary>
	public static List<Entity> FindInsideRotatedBox( Vec3 centre, Vec3 min, Vec3 max, Ang ang )
	{
		var entities = ents.FindInSphere( centre, (min - max).Length / 2 );
		var directions = new Dictionary<Entity, Vec3>();
		var RotationMatrix = MMatrix.EulerRotationMatrix( ang.P, ang.Y, ang.R );
		foreach ( var v in entities )
		{
			directions[v] = RotationMatrix * (v.GetPos() - centre);
		}
		var ret = new List<Entity>();
		foreach ( var v in entities )
		{
			var pos = directions[v];
			// Snipplet taken from aVoN's tracelin-class of the stargatepack
			if ( !(
				(pos.X >= min.X && pos.X <= max.X) &&
				(pos.Y >= min.Y && pos.Y <= max.Y) &&
				(pos.Z >= min.Z && pos.Z <= max.Z)
			) ) continue; // entities[k] = nil;
			ret.Add( v );
		}
		return ret;
	}

	/// <summary>hook.Add("EntityFireBullets","StarGate.EntityFireBullets", ...) and the other load-time hooks of this file (called by Trace.EnsureHooks).</summary>
	public static void EnsureCapHooks()
	{
		hook.Add( "EntityFireBullets", "StarGate.EntityFireBullets", a =>
		{
			var self = (Entity)a[0]!;
			var bullet = a[1] as GameBullet;
			if ( bullet == null ) return null;
			var original_bullet = bullet; // table.Copy(bullet) (unused in the Lua too)
			var over = false; // If set to true, we will shoot the bullets instead of letting the engine decide
			// The modified part now, to determine if we hit a shield!
			var spread = bullet.Spread;
			var direction = bullet.Dir;
			var pos = bullet.Src;
			if ( pos == Vec3.Zero ) pos = self.GetPos();
			double[] rnd = { util.SharedRandom( "StarGate.Bullet.FirstRun", -1, 1 ), util.SharedRandom( "StarGate.Bullet.SecondRun", -1, 1 ) };
			//################# If we hit anything, run the hook
			var dir = new Vec3( direction.X, direction.Y, direction.Z ); // We need a "new fresh" vector
			//Calculate Bullet-Spread!
			if ( spread != Vec3.Zero )
			{
				// Two perpendicular vectors to the direction vector (to calculate the spread-cone)
				var v1 = SourceMath.Normalized( dir.Cross( new Vec3( 1, 1, 1 ) ) );
				var v2 = SourceMath.Normalized( dir.Cross( v1 ) );
				dir = dir + v1 * spread.X * rnd[0] + v2 * spread.Y * rnd[1];
				// Instead letting the engine decide to add randomness, we are doing it (Just for the trace)
				bullet.Dir = dir;
			}

			var trace = Trace.New( pos, dir * 16 * 1024, new List<Entity?> { self, self.GetParent() } );
			if ( hook.Call( "StarGate.Bullet", self, bullet, trace ) != null ) return false;
			return null;
		} );
	}

	//################ DrFattyJr's Functions

	public static Entity[] FindEntInsideSphere( Vec3 pos, double rad, string cls ) // Made my own because the other one can't be called client side :(
	{
		var ent = new List<Entity>();
		foreach ( var v in ents.FindByClass( cls ) )
		{
			var dis = SourceMath.Distance( v.GetPos(), pos );
			if ( dis < rad ) ent.Add( v );
		}
		return ent.ToArray();
	}

	public static TraceRes ShieldTrace( Vec3 pos, Vec3 dir, Entity? filter ) => ShieldTrace( pos, dir, filter == null ? new List<Entity?>() : new List<Entity?> { filter } );

	public static TraceRes ShieldTrace( Vec3 pos, Vec3 dir, IEnumerable<Entity?> filter )
	{
		var tr = Trace.New( pos, dir, filter );
		var aim = SourceMath.Normalized( dir - pos );
		tr.HitShield = false;

		if ( Gmod.IsValid( tr.Entity ) ) // special execption for when hitting avon's shield
		{
			var cls = tr.Entity!.GetClass();
			if ( cls == "shield" ) // This is a  ridiculously complex way of actually finding where the spherical shield is and not the cubic bounding box if anybody knows of a better way PLEASE tell me
			{
				var pos2 = tr.Entity.GetPos();
				var rad = tr.Entity.GetNetworkedInt( "size", 0 );
				var relpos = tr.HitPos - pos2;
				var a = Math.Pow( aim.X, 2 ) + Math.Pow( aim.Y, 2 ) + Math.Pow( aim.Z, 2 );
				var b = 2 * (relpos.X * aim.X + relpos.Y * aim.Y + relpos.Z * aim.Z);
				var c = Math.Pow( relpos.X, 2 ) + Math.Pow( relpos.Y, 2 ) + Math.Pow( relpos.Z, 2 ) - Math.Pow( rad, 2 );
				var dist = (-1 * b - Math.Pow( Math.Pow( b, 2 ) - 4 * a * c, 0.5 )) / (2 * a); // Thank god for Brahmagupta

				if ( double.IsNaN( dist ) ) // Sometimes the trace will hit the bounding box but end up not actually hitting the round shield and this should mean that dist is a non-real number ("-1.#IND")
					tr = ShieldTrace( tr.HitPos, dir, tr.Entity );
				else if ( dist < 0 ) // If the trace starts in the sphere the dist will be negative.
				{
					dist = (-1 * b + Math.Pow( Math.Pow( b, 2 ) - 4 * a * c, 0.5 )) / (2 * a);
					tr.HitPos = tr.HitPos + aim * dist;
					tr.HitNormal = SourceMath.Normalized( tr.HitPos - pos2 );
					tr.HitShield = true;
				}
				else
				{
					tr.HitPos = tr.HitPos + aim * dist;
					tr.HitNormal = SourceMath.Normalized( tr.HitPos - pos2 );
					tr.HitShield = true;
				}
			}
		}

		return tr;
	}

	/// <summary>function StarGate.GetTeleportedVector2(ent1, ent2, pos, aim) (shared/cap.lua): the position and direction of something that entered ent1 at pos, coming out of ent2 (note: pos2 reads the OBBCenter of ent1, as the Lua does).</summary>
	public static (Vec3 pos, Vec3 dir) GetTeleportedVector2( Entity ent1, Entity ent2, Vec3 pos, Vec3 aim )
	{
		var pos1 = ent1.LocalToWorld( ent1.OBBCenter() );
		var pos2 = ent2.LocalToWorld( ent1.OBBCenter() );
		var dir1 = pos - pos1;
		var ang1 = ent1.GetAngles();
		var ang2 = ent2.GetAngles();
		var rpos = pos2 + ( dir1.Angle() - ang1 + ang2 ).Forward() * dir1.Length;
		var v = ( ( -1 * aim ).Angle() - ang1 + ang2 ).Forward();
		var rdir = ang2.Forward() * ( 2 * ang2.Forward().Dot( v ) ) - v;

		return (rpos, rdir);
	}

	/// <summary>
	/// StarGate.LOS(ent1, enttab, postab) (shared/cap.lua): the entities (and their positions) ent1 (its SplodePos) has line of sight to, minus those inside a shield.
	/// The ones inside a shield are nil holes in the Lua tables (hitent[i] = nil), kept as null here so that the index of an entity and of its position stay the same.
	/// </summary>
	public static (List<Entity?> hitent, List<Vec3?> hitentpos) LOS( Entity ent1, List<Entity> enttab, List<Vec3> postab )
	{
		var num = enttab.Count;
		var hitent = new List<Entity?>();
		var hitentpos = new List<Vec3?>();
		var trace = new Wire.Gmod.Trace
		{
			start = ( (IHasSplodePos)ent1 ).SplodePos, // ent1.SplodePos
			filter = new List<Entity> { ent1 },
			mask = GmodConst.MASK_NPCWORLDSTATIC
		};

		for ( int i = 0; i < num; i++ )
		{
			trace.endpos = postab[i];
			var tr = util.TraceLine( trace );
			if ( tr.Fraction > 0.99 )
			{
				hitent.Add( enttab[i] );
				hitentpos.Add( postab[i] );
			}
		}

		var size = hitent.Count;
		var inshield = ArePointsInsideAShield( hitentpos.Select( p => p!.Value ).ToArray() );

		for ( int i = 0; i < size; i++ )
		{
			if ( inshield[i] )
			{
				hitent[i] = null;
				hitentpos[i] = null;
			}
		}

		return (hitent, hitentpos);
	}

	public static bool[] ArePointsInsideAShield( Vec3[] points ) // Thanks PyroSpirit for the help :})<<<(P.S. It has a moustache).
	{
		var IsInShield = new bool[points.Length];
		var num = points.Length;
		for ( int i = 0; i < num; i++ ) IsInShield[i] = false;

		foreach ( var v in ents.FindByClass( "shield" ) )
		{
			var Pos = v.GetPos();
			var rad = v.GetNWInt( "size" ) + 200;
			if ( (!v.GetNWBool( "depleted", false )) && (!v.GetNWBool( "containment", false )) )
			{
				for ( int i = 0; i < num; i++ )
				{
					var dis = SourceMath.Distance( points[i], Pos );
					if ( dis <= rad ) IsInShield[i] = true;
				}
			}
		}

		foreach ( var v in ents.FindByClass( "shield_core_buble" ) )
		{
			var Pos = v.GetPos();
			var rad = v.GetNWInt( "SGESize" ) + 200;
			if ( !v.GetNWBool( "depleted", false ) )
			{
				for ( int i = 0; i < num; i++ )
				{
					var dis = SourceMath.Distance( points[i], Pos );
					if ( dis <= rad ) IsInShield[i] = true;
				}
			}
		}

		return IsInShield;
	}

	public static bool IsEntityShielded( Entity entity )
	{
		var isInShield = ArePointsInsideAShield( new[] { entity.GetPos() } );
		return isInShield[0];
	}
}
