using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

/// <summary>
/// A constraint the shim tracks (GMod makes an entity for it and lists it in ent.Constraints of both ends): its type ("Weld",
/// "NoCollide") and the two entities. The world entity (game.GetWorld()) may be one end; it never dies.
/// </summary>
public sealed class ConstraintRel
{
	public string Type = "";
	public Entity A = null!, B = null!;
	public IGameConstraint? Engine;
	/// <summary>The constraint entity the script got from constraint.Weld.</summary>
	public Constraint? Obj;
	public bool IsValid() => (A.IsWorld() || A.IsValid()) && (B.IsWorld() || B.IsValid());
}

/// <summary>A row of constraint.FindConstraints: { Type, Ent1, Ent2, Constraint }.</summary>
public sealed class ConstraintInfo
{
	public string Type = "";
	public Entity Ent1 = null!, Ent2 = null!;
	public Constraint Constraint = null!;
}

public sealed partial class GmodWorld
{
	readonly List<ConstraintRel> relations = new();
	/// <summary>Every constraint of scripted entities (and the ones scripts made on engine entities) that is still alive.</summary>
	public IReadOnlyList<ConstraintRel> Relations { get { relations.RemoveAll( r => !r.IsValid() ); return relations; } }
	internal void RemoveRelation( ConstraintRel r ) => relations.Remove( r );
	internal ConstraintRel AddRelation( string type, Entity a, Entity b, IGameConstraint? engine )
	{
		var r = new ConstraintRel { Type = type, A = a, B = b, Engine = engine };
		relations.Add( r );
		return r;
	}
	/// <summary>Do the two entities have a NoCollide constraint (the physics of the engine layer asks this for entities without a backing)?</summary>
	public bool IsNoCollide( Entity a, Entity b ) => Relations.Any( r => r.Type == "NoCollide" && ((r.A == a && r.B == b) || (r.A == b && r.B == a)) );
}

/// <summary>constraint.* of GMod. NoCollide and Weld are kept as relations (ent.Constraints) the shim reads back; two engine entities also get the real constraint.</summary>
public static partial class constraint
{
	/// <summary>constraint.NoCollide(e1, e2, bone1, bone2): true when it was made (GMod returns the constraint or false).</summary>
	public static bool NoCollide( Entity a, Entity b, int bone1, int bone2 )
	{
		var w = GmodWorld.Current;
		if ( a == null || b == null || a == b ) return false;
		if ( !(a.IsValid() || a.IsWorld()) || !(b.IsValid() || b.IsWorld()) ) return false;
		if ( w.IsNoCollide( a, b ) ) return false;
		IGameConstraint? engine = null;
		if ( a.Backing != null && b.Backing != null ) engine = w.Game.CreateNoCollide( a.Backing, b.Backing, bone1, bone2 );
		w.AddRelation( "NoCollide", a, b, engine );
		return true;
	}

	/// <summary>constraint.NoCollide(e1, e2, bone1, bone2, 0, true) as the doors call it (extra arguments are ignored by GMod).</summary>
	public static bool NoCollide( Entity a, Entity b, int bone1, int bone2, double a5, bool a6 ) => NoCollide( a, b, bone1, bone2 );

	/// <summary>constraint.Weld(e1, e2, bone1, bone2, forcelimit, nocollide): the constraint entity (IsValid / Remove), null when it was not made (GMod returns false).</summary>
	public static Constraint? Weld( Entity a, Entity b, int bone1, int bone2, double forcelimit, bool nocollide )
	{
		var w = GmodWorld.Current;
		if ( a == null || b == null || a == b ) return null;
		if ( !(a.IsValid() || a.IsWorld()) || !(b.IsValid() || b.IsWorld()) ) return null;
		IGameConstraint? engine = null;
		if ( a.Backing != null && b.Backing != null ) engine = w.Game.CreateWeld( a.Backing, b.Backing, bone1, bone2, forcelimit );
		var rel = w.AddRelation( "Weld", a, b, engine );
		if ( nocollide ) NoCollide( a, b, bone1, bone2 );
		var c = new Constraint();
		rel.Obj = c;
		c.OnRemoved = () => { engine?.Remove(); w.RemoveRelation( rel ); };
		engine?.CallOnRemove( c.Remove ); // the engine breaking the weld runs the constraint entity's CallOnRemove callbacks too
		return c;
	}

	/// <summary>constraint.Weld(e1, e2, bone1, bone2, forcelimit, nocollide, deleteOnBreak): GAP, the shim welds never break, so deleteOnBreak has nothing to act on.</summary>
	public static Constraint? Weld( Entity a, Entity b, int bone1, int bone2, double forcelimit, bool nocollide, bool deleteOnBreak )
		=> Weld( a, b, bone1, bone2, forcelimit, nocollide );

	/// <summary>constraint.FindConstraints(ent, type): the constraints of the type on the entity (Ent1, Ent2, Constraint of the Lua table).</summary>
	public static List<ConstraintInfo> FindConstraints( Entity e, string type )
	{
		var ret = new List<ConstraintInfo>();
		foreach ( var r in e.World.Relations )
			if ( r.Type == type && (r.A == e || r.B == e) && r.Obj != null ) ret.Add( new ConstraintInfo { Type = type, Ent1 = r.A, Ent2 = r.B, Constraint = r.Obj } );
		return ret;
	}

	/// <summary>The constraints of an entity: the relations of the shim and the ones the engine lists (ent.Constraints).</summary>
	internal static List<(string Type, Entity A, Entity B)> Constraints( Entity e )
	{
		var w = e.World;
		var l = new List<(string, Entity, Entity)>();
		foreach ( var r in w.Relations ) if ( r.A == e || r.B == e ) l.Add( (r.Type, r.A, r.B) );
		if ( e.Backing != null )
			foreach ( var c in e.Backing.GetConstraints() )
			{
				if ( !c.IsValid ) continue;
				if ( c.Ents[0] is not { } x || c.Ents[1] is not { } y ) continue;
				var ex = w.Wrap( x ); var ey = w.Wrap( y );
				// a weld the shim made on two engine entities is listed by both sides: once is enough
				if ( l.Any( t => (t.Item2 == ex && t.Item3 == ey) || (t.Item2 == ey && t.Item3 == ex) ) ) continue;
				l.Add( (c.Type, ex, ey) );
			}
		return l;
	}

	/// <summary>constraint.HasConstraints(ent): ent.Constraints is not empty.</summary>
	public static bool HasConstraints( Entity e ) => (e.IsValid() || e.IsWorld()) && Constraints( e ).Count > 0;

	/// <summary>constraint.GetAllConstrainedEntities(ent): the entity and everything joined to it by any constraint, the world excluded (it is not valid).</summary>
	public static List<Entity> GetAllConstrainedEntities( Entity e )
	{
		var ret = new List<Entity>();
		if ( !e.IsValid() ) return ret;
		var todo = new Queue<Entity>();
		todo.Enqueue( e );
		while ( todo.Count > 0 )
		{
			var x = todo.Dequeue();
			if ( !x.IsValid() || ret.Contains( x ) ) continue;
			ret.Add( x );
			foreach ( var (_, a, b) in Constraints( x ) ) { todo.Enqueue( a ); todo.Enqueue( b ); }
		}
		return ret;
	}
}

public static partial class StarGate
{
	/// <summary>
	/// StarGate.GetConstrainedEnts(ent, max_passes) (lua/stargate/server/entity.lua): the entities within max_passes constraint hops of
	/// ent, the world included when a constraint reaches it; empty when ent has no constraints, null when it ran out of passes.
	/// </summary>
	public static List<Entity>? GetConstrainedEnts( Entity ent, int? max_passes = null, int? passes = null, Dictionary<Entity, Entity>? entities = null, HashSet<ConstraintKey>? cons = null )
	{
		if ( !ent.IsValid() ) return new List<Entity>();
		entities ??= new(); cons ??= new();
		var pass = (passes ?? 0) + 1;
		if ( max_passes != null && pass > max_passes ) return null;
		if ( !entities.ContainsKey( ent ) )
		{
			if ( !constraint.HasConstraints( ent ) ) return new List<Entity>();
			entities[ent] = ent;
			foreach ( var (type, a, b) in constraint.Constraints( ent ) )
			{
				var key = new ConstraintKey( type, a, b );
				if ( !cons.Add( key ) ) continue;
				foreach ( var e in new[] { a, b } )
				{
					if ( e.IsValid() ) GetConstrainedEnts( e, max_passes, pass, entities, cons );
					else if ( !entities.ContainsKey( e ) && e.IsWorld() ) entities[e] = e;
				}
			}
		}
		return entities.Keys.ToList();
	}

	/// <summary>Identity of one constraint in GetConstrainedEnts (the cons table of the Lua).</summary>
	public readonly record struct ConstraintKey( string Type, Entity A, Entity B );
}
