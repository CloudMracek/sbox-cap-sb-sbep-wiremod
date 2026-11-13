using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Wire.Gmod;

/// <summary>lua/stargate/shared/tracelines.lua: Traclines - To stop them on lua drawn physboxes.</summary>
public static partial class StarGate
{
	/// <summary>StarGate.InBox = function(a,b,c) return StarGate.Trace:InBox(a,b,c) end;</summary>
	public static bool InBox( Vec3 a, Vec3 b, Vec3 c ) => Trace.InBox( a, b, c );

	/// <summary>
	/// GAP hooks of the shield branches of StarGate.Trace:New. The Lua calls StarGate.IsInShieldCore / StarGate.IsRayBoxIntersect /
	/// StarGate.RayPhysicsPluckerIntersect of the shield_core_buble (triangle mesh test). They belong to the shield port; until it
	/// installs them here, the "shield_core_buble" and "tokra_shield" classes find no hit by mesh.
	/// </summary>
	public static Func<Entity, Vec3, bool>? IsInShieldCore;
	public static Func<Vec3, Vec3, Entity, bool>? IsRayBoxIntersect;
	public static Func<TraceRes, Vec3, Entity, bool, TraceHit?>? RayPhysicsPluckerIntersect;

	/// <summary>The {HitPos, Fraction, HitNormal} table of StarGate.Trace:HitWall.</summary>
	public sealed record TraceHit( Vec3 HitPos, double Fraction, Vec3 HitNormal );

	/// <summary>StarGate.Trace (one state per GmodWorld, as the Lua table lives in one Lua state).</summary>
	public sealed class TraceLib
	{
		/// <summary>{Min, Max, Last} of StarGate.Trace.Entities[e].</summary>
		public sealed class EntityData { public Vec3 Min, Max; public double Last; }
		/// <summary>The condition function: (e, {start, dir, ignore}, trace, in_box).</summary>
		public delegate bool ConditionFn( Entity e, (Vec3 start, Vec3 dir, IEnumerable<Entity?>? ignore) args, TraceRes trace, bool in_box );

		public readonly Dictionary<string, ConditionFn?> Classes = new();
		public readonly Dictionary<Entity, EntityData> Entities = new();
		readonly GmodWorld world;
		internal TraceLib( GmodWorld w ) { world = w; }

		//################# Add a class to check to the tracesline calculation @aVoN
		public void Add( string c, ConditionFn? condition = null )
		{
			Classes[c] = condition;
			foreach ( var v in ents.FindByClass( c ) )
				GetEntityData( v );
		}

		//################# Adds a condition-function to the specific entity. This function decides if the trace goes through the BoundingBox or not @aVoN
		public void AddCondition( string c, ConditionFn? condition )
		{
			if ( Classes.ContainsKey( c ) )
				Classes[c] = condition;
		}

		//################# Remoces such a class @aVoN
		public void Remove( string c )
		{
			Classes.Remove( c );
			foreach ( var k in Entities.Keys.ToArray() )
			{
				if ( k.IsValid() )
				{
					if ( k.GetClass() == c )
						Entities.Remove( k );
				}
				else
					Entities.Remove( k );
			}
		}

		//################# Is the vector given inside the box or outside of it? @aVoN
		public static bool InBox( Vec3 pos, Vec3 Min, Vec3 Max )
		{
			if (
				(pos.X >= Min.X && pos.X <= Max.X) &&
				(pos.Y >= Min.Y && pos.Y <= Max.Y) &&
				(pos.Z >= Min.Z && pos.Z <= Max.Z)
			)
			{
				return true;
			}
			return false;
		}

		//################# Updates the entities OBB Datas @aVoN
		public bool GetEntityData( Entity e )
		{
			if ( e != null && e.IsValid() )
			{
				var time = world.CurTime;
				if ( !Entities.TryGetValue( e, out var d ) || d.Last + 1 < time )
				{
					var offset = e.OBBCenter(); // We need the OBB's relatively to the Entiti's position, not to the OBBCenter
					Entities[e] = new EntityData
					{
						Min = e.OBBMins() + offset,
						Max = e.OBBMaxs() + offset,
						//Radius = e:BoudingRadius(),
						Last = time,
					};
				}
				return true;
			}
			else
			{
				if ( e != null ) Entities.Remove( e );
				return false;
			}
		}

		static double C( Vec3 v, char c ) => c == 'x' ? v.X : c == 'y' ? v.Y : v.Z;
		static Vec3 Unit( char c ) => c == 'x' ? new Vec3( 1, 0, 0 ) : c == 'y' ? new Vec3( 0, 1, 0 ) : new Vec3( 0, 0, 1 );

		//################# Helper Function: Makes the direction vector longer and checks if the hitpos is within a specific range (== hit wall) @aVoN
		public TraceHit? HitWall( char coordinate, Vec3 pos, Vec3 norm, double mul, Vec3 Min, Vec3 Max, double len, Vec3 hit_normal )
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
				)
				{
					return new TraceHit( hit, length / len, hit_normal ); // The hitpos and fraction!
				}
			}
			return null;
		}

		//################# This checks one coordinate of the trace's normal @aVoN
		public TraceHit? CheckCoordinate( char coordinate, Vec3 pos, Vec3 norm, Vec3 Min, Vec3 Max, double len, bool in_box )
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
				else
				{
					mul = Math.Abs( (C( pos, coordinate ) - C( Min, coordinate )) / C( norm, coordinate ) );
				}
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

		/// <summary>StarGate.Trace:New(start, dir, ignore) with an entity as the ignore.</summary>
		public TraceRes New( Vec3 start, Vec3 dir, Entity? ignore ) => New( start, dir, ignore == null ? null : new[] { ignore } );

		//################# Start a traceline which can hit Lua Drawn BoundingBoxes @aVoN
		public TraceRes New( Vec3 start, Vec3 dir, IEnumerable<Entity?>? ignore = null )
		{
			// Clients need to add new entities inside this function (Server uses "HookBased" with ents.Create which uses less reouces!)
			// (the shim has one side: the server one, see OnEntityCreated)
			var trace = util.QuickTrace( start, dir, ignore );
			//This is better and faster than using table.HasValue(ignore,e) (nested for loops)
			var quick_ignore = new HashSet<Entity>();
			if ( ignore != null )
			{
				foreach ( var v in ignore )
					if ( v != null ) quick_ignore.Add( v );
			}
			var len = dir.Length * trace.Fraction; // First of all: The length of the trace.
			var norm_world = dir.Length > 0 ? dir / dir.Length : Vec3.Zero; // Get Normal of the dir vector (world coordinates!)
			// We need to sort all entities first according to their distance to the trace-start, or we hit a prop behind a prop instead of the one infront
			// Problem noticed by Lynix here: http://img140.imageshack.us/img140/7589/gmflatgrass0017bj9.jpg
			var traced_entities = new List<TraceRes>(); // Lynix modification

			foreach ( var e in Entities.Keys.ToArray() )
			{
				if ( !quick_ignore.Contains( e ) )
				{
					if ( GetEntityData( e ) ) // Update dimension data and check, if the ent is valid!
					{
						var @class = e.GetClass();
						var v = Entities[e]; // The real values now, update by the if above!
						var pos = e.WorldToLocal( start );
						var in_box = false;

						if ( @class == "shield_core_buble" )
						{
							in_box = IsInShieldCore?.Invoke( e, start ) ?? false;
						}
						else if ( @class == "shield" )
						{
							in_box = (e.GetPos() - start).Length < v.Max.X; // in sphere! Not box!!! @ AlexALX
						}
						else
						{
							in_box = InBox( pos, v.Min, v.Max );
						}

						if ( Classes.TryGetValue( @class, out var cond ) && (cond == null || cond( e, (start, dir, ignore), trace, in_box )) )
						{
							var e_pos = e.GetPos();
							var norm = e.WorldToLocal( e_pos + norm_world ); // Get the normal (local coordinates!)
							TraceHit? hit = null;
							TraceHit? hit2 = null;
							// We need to check to what side the start pos is the nearest and if the normal (to that side where we checking it) isn't zero
							if ( @class == "shield_core_buble" ) // go ahead with my method @Mad
							{
								if ( IsRayBoxIntersect?.Invoke( start, trace.HitPos, e ) == true ) // check, if we intersecting bounding box - save cpu if we are not
								{
									var a = !in_box;
									var dir2 = dir;
									if ( in_box ) dir2 = -1 * dir; // fix shoting if we are inside, and not shape - to get hitpos on right side (not opposite)
									if ( e["ShShap"] is double shap && shap == 2 ) a = in_box; // small fix for box shape, i fucked triangles directions
									hit2 = RayPhysicsPluckerIntersect?.Invoke( trace, dir2, e, a );
								}
							}
							else if ( @class == "tokra_shield" ) // go ahead with my method @Mad
							{
								hit2 = RayPhysicsPluckerIntersect?.Invoke( trace, dir, e, true );
								// this code not working, need something to do @ AlexALX
							}
							else
							{
								if ( norm.X != 0 )
								{
									hit = CheckCoordinate( 'x', pos, norm, v.Min, v.Max, len, in_box );
								}
								if ( hit == null && norm.Y != 0 )
								{
									hit = CheckCoordinate( 'y', pos, norm, v.Min, v.Max, len, in_box );
								}
								if ( hit == null && norm.Z != 0 )
								{
									hit = CheckCoordinate( 'z', pos, norm, v.Min, v.Max, len, in_box );
								}

								// very ugly, but atleast works, with bugs...
								// I have no idea how make function "CheckCoordinate" works with sphere @ AlexALX
								if ( hit == null && @class == "shield" && !in_box && InBox( pos, v.Min, v.Max ) )
								{
									hit = new TraceHit( pos, 0.8, norm );
								}
							}

							if ( hit != null )
							{
								// Update the trace data with new and correct values
								trace.Hit = true;
								trace.HitPos = e.LocalToWorld( hit.HitPos );
								trace.HitNonWorld = true;
								trace.HitWorld = false;
								trace.Fraction = hit.Fraction;
								trace.HitNormal = e.LocalToWorld( hit.HitNormal ) - e_pos;
								trace.Entity = e;
								traced_entities.Add( trace.Copy() ); // Lynix modification
							}
							if ( hit2 != null )
							{
								// Update the trace data with new and correct values, my values are already scaled so i made another if condition @Mad
								trace.Hit = true;
								trace.HitPos = hit2.HitPos;
								trace.HitNonWorld = true;
								trace.HitWorld = false;
								trace.Fraction = hit2.Fraction;
								trace.HitNormal = hit2.HitNormal;
								trace.Entity = e;
								traced_entities.Add( trace.Copy() ); // Lynix modification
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
					var dist = (trace.StartPos - v.HitPos).Length;
					if ( dist < min )
					{
						min = dist;
						trace = v;
					}
				}
			}
			// END OF Lynix modification
			return trace;
		}

		/// <summary>hook.Add("OnEntityCreated","StarGate.OnEntityCreated", ...) of the SERVER part.</summary>
		internal void EntityCreated( Entity e )
		{
			if ( e == null || !e.IsValid() ) return;
			if ( Classes.ContainsKey( e.GetClass() ) )
				GetEntityData( e );
		}
	}

	static readonly ConditionalWeakTable<GmodWorld, TraceLib> traceLibs = new();

	/// <summary>StarGate.Trace of the current world.</summary>
	public static class Trace
	{
		public static TraceLib Lib => traceLibs.GetValue( GmodWorld.Current, w => new TraceLib( w ) );
		public static void Add( string c, TraceLib.ConditionFn? condition = null ) => Lib.Add( c, condition );
		public static void AddCondition( string c, TraceLib.ConditionFn? condition ) => Lib.AddCondition( c, condition );
		public static void Remove( string c ) => Lib.Remove( c );
		public static bool InBox( Vec3 pos, Vec3 Min, Vec3 Max ) => TraceLib.InBox( pos, Min, Max );
		public static bool GetEntityData( Entity e ) => Lib.GetEntityData( e );
		public static TraceRes New( Vec3 start, Vec3 dir, Entity? ignore ) => Lib.New( start, dir, ignore );
		public static TraceRes New( Vec3 start, Vec3 dir, IEnumerable<Entity?>? ignore = null ) => Lib.New( start, dir, ignore );
		public static IReadOnlyDictionary<string, TraceLib.ConditionFn?> Classes => Lib.Classes;
		internal static void OnEntityCreated( Entity e ) => Lib.EntityCreated( e );
	}
}
