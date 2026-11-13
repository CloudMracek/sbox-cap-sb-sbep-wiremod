using System;
using Wire.Gates;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/compat.lua: functions kept for backwards compatibility. The force functions act on the chip's own physics
/// object without an ownership check; a missing PhysObj is Lua's "Tried to use a NULL physics object!" error.
/// </summary>
public static class CompatLib
{
	static Vec3 V( object? v ) => (Vec3)v!;
	static double N( object? v ) => (double)v!;

	/// <summary>self.entity:GetPhysicsObject(), erroring like a method call on a NULL PhysObj.</summary>
	static IGamePhysics Phys( E2Context s )
	{
		var p = ChipEntity( s )?.GetPhysicsObject();
		if ( p == null || !p.IsValid ) throw new E2InternalException( "Tried to use a NULL physics object!" );
		return p;
	}

	public static void Register( E2Registry r )
	{
		// the cost is inherited from the last __e2setcost of the file loaded before (color.lua)
		r.SetCost( 2 );

		r.Def( "string number:teamName()", ( s, a, t ) => PlayerLib.TeamIndex( N( a[0] ), out int i ) ? Game( s ).TeamGetName( i ) : "" );
		r.Def( "number number:teamScore()", ( s, a, t ) => PlayerLib.TeamIndex( N( a[0] ), out int i ) ? Game( s ).TeamGetScore( i ) : 0.0 );
		r.Def( "number number:teamPlayers()", ( s, a, t ) => (double)PlayerLib.TeamPlayers( s, N( a[0] ) ).Count );
		r.Def( "number number:teamDeaths()", ( s, a, t ) =>
		{
			double score = 0;
			foreach ( var p in PlayerLib.TeamPlayers( s, N( a[0] ) ) ) score += p.Deaths();
			return score;
		} );
		r.Def( "number number:teamFrags()", ( s, a, t ) =>
		{
			double score = 0;
			foreach ( var p in PlayerLib.TeamPlayers( s, N( a[0] ) ) ) score += p.Frags();
			return score;
		} );

		r.Def( "void setColor(r, g, b)", ( s, a, t ) =>
		{
			ChipEntity( s )?.SetColor( new WireColor( G.Clamp( N( a[0] ), 0, 255 ), G.Clamp( N( a[1] ), 0, 255 ), G.Clamp( N( a[2] ), 0, 255 ), 255 ) );
			return null;
		} );

		r.SetCost( 30 ); // temporary

		r.Def( "void applyForce(vector force)", ( s, a, t ) =>
		{
			var force = ClampForce( Game( s ), V( a[0] ) );
			Phys( s ).ApplyForceCenter( force );
			return null;
		} );

		r.Def( "void applyOffsetForce(vector force, vector position)", ( s, a, t ) =>
		{
			var g = Game( s );
			var force = ClampForce( g, V( a[0] ) );
			var position = ClampForce( g, V( a[1] ) );
			Phys( s ).ApplyForceOffset( force, position );
			return null;
		} );

		r.Def( "void applyAngForce(angle angForce)", ( s, a, t ) =>
		{
			var af = (Ang)a[0]!;
			if ( af.P == 0 && af.Y == 0 && af.R == 0 ) return null;
			var c = ClampForce( Game( s ), new Vec3( af.P, af.Y, af.R ) );

			var ent = ChipEntity( s );
			var phys = Phys( s );

			// assign vectors
			var up = ent!.GetUp();
			var left = ent.GetRight() * -1;
			var forward = ent.GetForward();

			// apply pitch force
			if ( c.X != 0 )
			{
				var pitch = up * (c.X * 0.5);
				phys.ApplyForceOffset( forward, pitch );
				phys.ApplyForceOffset( forward * -1, pitch * -1 );
			}

			// apply yaw force
			if ( c.Y != 0 )
			{
				var yaw = forward * (c.Y * 0.5);
				phys.ApplyForceOffset( left, yaw );
				phys.ApplyForceOffset( left * -1, yaw * -1 );
			}

			// apply roll force
			if ( c.Z != 0 )
			{
				var roll = left * (c.Z * 0.5);
				phys.ApplyForceOffset( up, roll );
				phys.ApplyForceOffset( up * -1, roll * -1 );
			}
			return null;
		} );

		r.Def( "void applyTorque(vector torque)", ( s, a, t ) =>
		{
			var torque = V( a[0] );
			if ( torque.X == 0 && torque.Y == 0 && torque.Z == 0 ) return null;
			var g = Game( s );
			torque = ClampForce( g, torque );

			var phys = Phys( s );

			double amount = torque.Length;

			// Convert torque from local to world axis
			var tq = phys.LocalToWorld( torque ) - phys.GetPos();

			// Find two vectors perpendicular to the torque axis
			Vec3 off;
			if ( Math.Abs( tq.X ) > amount * 0.1 || Math.Abs( tq.Z ) > amount * 0.1 ) off = new Vec3( -tq.Z, 0, tq.X );
			else off = new Vec3( -tq.Y, tq.X, 0 );
			off = G.Normalized( off ) * amount * 0.5;

			var dir = G.Normalized( tq.Cross( off ) );

			dir = ClampForce( g, dir );
			off = ClampForce( g, off );

			phys.ApplyForceOffset( dir, off );
			phys.ApplyForceOffset( dir * -1, off * -1 );
			return null;
		} );

		r.SetCost( 10 );

		r.Def( "number entity:height()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			return (e!.OBBMaxs() - e.OBBMins()).Z;
		} );
	}
}
