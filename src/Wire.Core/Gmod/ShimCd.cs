using System;
using System.Linq;

namespace Wire.Gmod;

// What gmod_wire_cd_lock needs of constraint.NoCollide: GMod returns the constraint entity (the lock calls :Remove() and :DeleteOnRemove on it),
// constraint.NoCollide of the shim answers a bool.
public static partial class constraint
{
	/// <summary>Lua: local c = constraint.NoCollide(e1, e2, bone1, bone2): the constraint entity, null when it was not made (GMod returns false).</summary>
	public static Constraint? NoCollideConstraint( Entity a, Entity b, int bone1, int bone2 )
	{
		if ( !NoCollide( a, b, bone1, bone2 ) ) return null;
		var w = GmodWorld.Current;
		var rel = w.Relations.Last( r => r.Type == "NoCollide" && r.A == a && r.B == b );
		var c = new Constraint();
		rel.Obj = c;
		c.OnRemoved = () => { rel.Engine?.Remove(); w.RemoveRelation( rel ); };
		rel.Engine?.CallOnRemove( c.Remove );
		return c;
	}
}

public static class ConstraintExt
{
	/// <summary>Lua: constraint:DeleteOnRemove(other): the other constraint entity goes when this one does.</summary>
	public static void DeleteOnRemove( this Constraint c, Constraint other ) => c.CallOnRemove( "DeleteOnRemove" + other.GetHashCode(), other.Remove );
}
