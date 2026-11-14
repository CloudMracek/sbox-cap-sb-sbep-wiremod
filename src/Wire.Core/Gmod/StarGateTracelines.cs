using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Wire.Gmod;

/// <summary>lua/stargate/shared/tracelines.lua: Tracelines - to stop them on lua drawn physboxes.</summary>
public static partial class StarGate
{
	/// <summary>StarGate.Trace (one table per world, like the Lua global).</summary>
	public static class Trace
	{
		public sealed class ClassData { public Func<Entity, object?[], TraceRes, bool, bool>? Condition; }
		public sealed class EntityData { public Vec3 Min, Max; public double Last; }
		public sealed class Hit { public Vec3 HitPos, HitNormal; public double Fraction; }
		sealed class State { public Dictionary<Entity, EntityData> Entities = new(); public Dictionary<string, ClassData> Classes = new(); }
		static readonly ConditionalWeakTable<GmodWorld, State> states = new();
		static State S => states.GetValue( GmodWorld.Current, _ => new State() );
		/// <summary>StarGate.Trace.Entities.</summary>
		public static Dictionary<Entity, EntityData> Entities => S.Entities;
		/// <summary>StarGate.Trace.Classes.</summary>
		public static Dictionary<string, ClassData> Classes => S.Classes;

		/// <summary>
		/// hook.Add("OnEntityCreated","StarGate.OnEntityCreated", ...) (SERVER). The Lua file registers it once at load; the shim has no load
		/// step, so every entry point calls this (hook.Add replaces by id). GAP: GmodWorld.Announce fires the hook after Initialize, GMod fires it at ents.Create.
		/// </summary>
		public static void EnsureHooks()
		{
			hook.Add( "OnEntityCreated", "StarGate.OnEntityCreated", a =>
			{
				var e = a[0] as Entity;
				if ( !Gmod.IsValid( e ) ) return null;
				if ( Classes.ContainsKey( e!.GetClass() ) ) GetEntityData( e );
				return null;
			} );
			EnsureCapHooks();
		}

		//################# Add a class to check to the tracesline calculation @aVoN
		public static void Add( string c, Func<Entity, object?[], TraceRes, bool, bool>? condition = null )
		{
			EnsureHooks();
			Classes[c] = new ClassData { Condition = condition };
			foreach ( var v in ents.FindByClass( c ) ) GetEntityData( v );
		}

		//################# Adds a condition-function to the specific entity. This function decides if the trace goes through the BoundingBox or not @aVoN
		public static void AddCondition( string c, Func<Entity, object?[], TraceRes, bool, bool>? condition )
		{
			if ( Classes.ContainsKey( c ) ) Classes[c] = new ClassData { Condition = condition };
		}

		//################# Remoces such a class @aVoN
		public static void Remove( string c )
		{
			Classes.Remove( c );
			foreach ( var k in Entities.Keys.ToArray() )
			{
				if ( k.IsValid() ) { if ( k.GetClass() == c ) Entities.Remove( k ); }
				else Entities.Remove( k );
			}
		}

		//################# Is the vector given inside the box or outside of it? @aVoN
		public static bool InBox( Vec3 pos, Vec3 Min, Vec3 Max )
		{
			if (
				(pos.X >= Min.X && pos.X <= Max.X) &&
				(pos.Y >= Min.Y && pos.Y <= Max.Y) &&
				(pos.Z >= Min.Z && pos.Z <= Max.Z)
			) return true;
			return false;
		}

		//################# Updates the entities OBB Datas @aVoN
		public static bool GetEntityData( Entity e )
		{
			if ( Gmod.IsValid( e ) )
			{
				var time = Gmod.CurTime();
				if ( !Entities.TryGetValue( e, out var d ) || d.Last + 1 < time )
				{
					var offset = e.OBBCenter(); // We need the OBB's relatively to the Entiti's position, not to the OBBCenter
					Entities[e] = new EntityData { Min = e.OBBMins() + offset, Max = e.OBBMaxs() + offset, Last = time };
				}
				return true;
			}
			else
			{
				Entities.Remove( e );
				return false;
			}
		}

		static double C( Vec3 v, char c ) => c == 'x' ? v.X : c == 'y' ? v.Y : v.Z;
		static Vec3 Unit( char c ) => c == 'x' ? new Vec3( 1, 0, 0 ) : c == 'y' ? new Vec3( 0, 1, 0 ) : new Vec3( 0, 0, 1 );

		//################# Helper Function: Makes the direction vector longer and checks if the hitpos is within a specific range (== hit wall) @aVoN
		public static Hit? HitWall( char coordinate, Vec3 pos, Vec3 norm, double mul, Vec3 Min, Vec3 Max, double len, Vec3 hit_normal )
		{
			var old = norm;
			norm = norm * mul; // Make the normal hit the wall
			var length = norm.Length; // The new normal's length!
			if ( length <= len ) // The necessary normal length is shorter than the trace's length (we haven't hit anything before we hit the actual object!)
			{
				// Check, if the remaining two coordinates are within the Min/Max range!
				var hit = pos + norm;
				if (
					// The coordinate == "x,y,z" is because of rounding issues. The checked variable has to get skipped - It is on the wall! Sometimes we have 1.999999999 ~= 2
					(coordinate == 'x' || hit.X >= Min.X && hit.X <= Max.X) &&
					(coordinate == 'y' || hit.Y >= Min.Y && hit.Y <= Max.Y) &&
					(coordinate == 'z' || hit.Z >= Min.Z && hit.Z <= Max.Z)
				) return new Hit { HitPos = hit, Fraction = length / len, HitNormal = hit_normal }; // The hitpos and fraction!
			}
			return null;
		}

		//################# This checks one coordinate of the trace's normal @aVoN
		public static Hit? CheckCoordinate( char coordinate, Vec3 pos, Vec3 norm, Vec3 Min, Vec3 Max, double len, bool in_box )
		{
			// I will not check if the trace start position is exactly on a wall, neither I will check, if the start pos is exactly in the center of this entity.
			// Doing this would need me to add some more special exeptions where the probability for these cases are < 0.1% (except you are forcing it)
			var hit_normal = Unit( coordinate );
			//################# We are inside the bounding box - Trace to one wall!
			if ( in_box )
			{
				double mul;
				if ( C( norm, coordinate ) > 0 ) // Norm == 0 has been avoided in StarGate.Trace:New
				{
					// The multiplier so the coordinate we're checking is exact on the wall's surface
					mul = Math.Abs( (C( pos, coordinate ) - C( Max, coordinate )) / C( norm, coordinate ) );
					hit_normal = -1 * hit_normal;
				}
				else mul = Math.Abs( (C( pos, coordinate ) - C( Min, coordinate )) / C( norm, coordinate ) );
				return HitWall( coordinate, pos, norm, mul, Min, Max, len, hit_normal );
			}
			else
			{
				//################# We are outside the bounding box.
				if ( C( pos, coordinate ) < C( Min, coordinate ) && C( norm, coordinate ) > 0 ) // We are below the Minimum and the normal goes up => We can hit
				{
					var mul = Math.Abs( (C( pos, coordinate ) - C( Min, coordinate )) / C( norm, coordinate ) ); // The multiplier so the coordinate we're checking is exact on the wall's surface
					return HitWall( coordinate, pos, norm, mul, Min, Max, len, -1 * hit_normal );
				}
				else if ( C( pos, coordinate ) > C( Max, coordinate ) && C( norm, coordinate ) < 0 ) //Above Max, norm down
				{
					var mul = Math.Abs( (C( pos, coordinate ) - C( Max, coordinate )) / C( norm, coordinate ) );
					return HitWall( coordinate, pos, norm, mul, Min, Max, len, hit_normal );
				}
			}
			return null;
		}

		public static TraceRes New( Vec3 start, Vec3 dir, Entity? ignore ) => New( start, dir, ignore == null ? new List<Entity?>() : new List<Entity?> { ignore }, ignore );
		public static TraceRes New( Vec3 start, Vec3 dir, IEnumerable<Entity?> ignore ) => New( start, dir, ignore, ignore );

		//################# Start a traceline which can hit Lua Drawn BoundingBoxes @aVoN
		static TraceRes New( Vec3 start, Vec3 dir, IEnumerable<Entity?> ignoreList, object? ignoreRaw )
		{
			EnsureHooks();
			// (CLIENT only: Clients need to add new entities inside this function)
			var trace = util.QuickTrace( start, dir, ignoreList.Where( e => e != null ).Select( e => e! ).ToList() );
			//This is better and faster than using table.HasValue(ignore,e) (nested for loops)
			var quick_ignore = new HashSet<Entity>();
			foreach ( var v in ignoreList ) if ( v != null ) quick_ignore.Add( v );
			var len = dir.Length * trace.Fraction; // First of all: The length of the trace.
			var norm_world = SourceMath.Normalized( dir ); // Get Normal of the dir vector (world coordinates!)
			// We need to sort all entities first according to their distance to the trace-start, or we hit a prop behind a prop instead of the one infront
			// Problem noticed by Lynix here: http://img140.imageshack.us/img140/7589/gmflatgrass0017bj9.jpg
			var traced_entities = new List<TraceRes>(); // Lynix modification

			foreach ( var e in Entities.Keys.ToArray() )
			{
				if ( !quick_ignore.Contains( e ) )
				{
					if ( GetEntityData( e ) ) // Update dimension data and check, if the ent is valid!
					{
						var cls = e.GetClass();
						var v = Entities[e]; // The real values now, update by the if above!
						var pos = e.WorldToLocal( start );
						var in_box = false;

						if ( cls == "shield_core_buble" ) in_box = IsInShieldCore( e, start ) ?? false;
						else if ( cls == "shield" ) in_box = SourceMath.Distance( e.GetPos(), start ) < v.Max.X; // in sphere! Not box!!! @ AlexALX
						else in_box = InBox( pos, v.Min, v.Max );

						if ( Classes.TryGetValue( cls, out var cd ) && (cd.Condition == null || cd.Condition( e, new object?[] { start, dir, ignoreRaw }, trace, in_box )) )
						{
							var e_pos = e.GetPos();
							var norm = e.WorldToLocal( e_pos + norm_world ); // Get the normal (local coordinates!)
							Hit? hit = null;
							Hit? hit2 = null;
							// We need to check to what side the start pos is the nearest and if the normal (to that side where we checking it) isn't zero
							if ( cls == "shield_core_buble" ) // go ahead with my method @Mad
							{
								if ( IsRayBoxIntersect( start, trace.HitPos, e ) ) // check, if we intersecting bounding box - save cpu if we are not
								{
									var a = !in_box;
									var dir2 = dir;
									if ( in_box ) dir2 = -1 * dir; // fix shoting if we are inside, and not shape - to get hitpos on right side (not opposite)
									if ( (e as IShieldCoreShape)?.ShShap == 2 ) a = in_box; // small fix for box shape, i fucked triangles directions
									hit2 = RayPhysicsPluckerIntersect( trace, dir2, e, a );
								}
							}
							else if ( cls == "tokra_shield" ) // go ahead with my method @Mad
							{
								//if StarGate.IsRayBoxIntersect(start, trace.HitPos, e) then // check, if we intersecting bounding box - save cpu if we are not
								//local a = not in_box;
								////local dir2 = dir;
								//if in_box then dir2 = -1*dir end // fix shoting if we are inside, and not shape - to get hitpos on right side (not opposite)
								//if (e.ShShap == 2) then a = in_box end // small fix for box shape, i fucked triangles directions
								hit2 = RayPhysicsPluckerIntersect( trace, dir, e, true );
								// this code not working, need something to do @ AlexALX
								//end
							}
							else
							{
								if ( norm.X != 0 ) hit = CheckCoordinate( 'x', pos, norm, v.Min, v.Max, len, in_box );
								if ( hit == null && norm.Y != 0 ) hit = CheckCoordinate( 'y', pos, norm, v.Min, v.Max, len, in_box );
								if ( hit == null && norm.Z != 0 ) hit = CheckCoordinate( 'z', pos, norm, v.Min, v.Max, len, in_box );

								// very ugly, but atleast works, with bugs...
								// I have no idea how make function "CheckCoordinate" works with sphere @ AlexALX
								if ( hit == null && cls == "shield" && !in_box && InBox( pos, v.Min, v.Max ) )
									hit = new Hit { HitPos = pos, Fraction = 0.8, HitNormal = norm };
							}

							if ( hit != null )
							{
								// Update the trace data with new and correct values
								trace.Hit = true;
								trace.HitPos = e.LocalToWorld( hit.HitPos );
								trace.HitNonWorld = true;
								trace.HitNoDraw = false;
								trace.HitBox = 0;
								trace.Hit = true;
								trace.HitGroup = 0;
								trace.MatType = 0;
								trace.PhysicsBone = 0;
								trace.HitSky = false;
								trace.HitWorld = false;
								trace.Fraction = hit.Fraction;
								trace.HitNormal = e.LocalToWorld( hit.HitNormal ) - e_pos;
								trace.Entity = e;
								traced_entities.Add( trace.Copy() ); // Lynix modification
								//break;
							}
							if ( hit2 != null )
							{
								// Update the trace data with new and correct values, my values are already scaled so i made another if condition @Mad
								trace.Hit = true;
								trace.HitPos = hit2.HitPos;
								trace.HitNonWorld = true;
								trace.HitNoDraw = false;
								trace.HitBox = 0;
								trace.Hit = true;
								trace.HitGroup = 0;
								trace.MatType = 0;
								trace.PhysicsBone = 0;
								trace.HitSky = false;
								trace.HitWorld = false;
								trace.Fraction = hit2.Fraction;
								trace.HitNormal = hit2.HitNormal;
								trace.Entity = e;
								traced_entities.Add( trace.Copy() ); // Lynix modification
								//break;
							}
						}
					}
				}
			}
			// START OF Lynix modification
			if ( traced_entities.Count > 0 )
			{
				var min = 10000000000.0; // Random startvalue
				foreach ( var v in traced_entities )
				{
					var dist = SourceMath.Distance( trace.StartPos, v.HitPos );
					if ( dist < min ) { min = dist; trace = v; }
				}
			}
			// END OF Lynix modification
			return trace;
		}
	}

	/// <summary>StarGate.InBox(a,b,c).</summary>
	public static bool InBox( Vec3 a, Vec3 b, Vec3 c ) => Trace.InBox( a, b, c );
}
