using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What entities/gmod_wire_clutch.lua needs on top of the shim: constraint.AdvBallsocket and the fields of the constraint entity (Ent1, Ent2, Type).

/// <summary>The entity constraint.AdvBallsocket returns: Ent1 / Ent2 / Type as a constraint entity of GMod has them.</summary>
public sealed class AdvBallsocketConstraint : Constraint
{
	public Entity Ent1 = null!, Ent2 = null!;
	/// <summary>constraint.Type: "AdvBallsocket" until the clutch blanks it ("Prevent ball socket from being affected by dupe/remove functions").</summary>
	public string Type = "AdvBallsocket";
}

public static partial class constraint
{
	/// <summary>
	/// constraint.AdvBallsocket(Ent1, Ent2, Bone1, Bone2, LPos1, LPos2, forcelimit, torquelimit, xmin, ymin, zmin, xmax, ymax, zmax, xfric, yfric, zfric, onlyrotation, nocollide).
	/// The engine layer makes it through IGameWorld.CreateClutchSocket (a free ball socket with the rotational friction on every axis), so only the
	/// clutch's call is modelled: the angle limits are -180..180 and the three frictions are equal. null when it was not made (GMod returns false).
	/// </summary>
	public static AdvBallsocketConstraint? AdvBallsocket( Entity Ent1, Entity Ent2, int Bone1, int Bone2, Vec3 LPos1, Vec3 LPos2, double forcelimit, double torquelimit,
		double xmin, double ymin, double zmin, double xmax, double ymax, double zmax, double xfric, double yfric, double zfric, double onlyrotation, double nocollide )
	{
		var w = GmodWorld.Current;
		if ( Ent1 == null || Ent2 == null || Ent1 == Ent2 ) return null;
		if ( !(Ent1.IsValid() || Ent1.IsWorld()) || !(Ent2.IsValid() || Ent2.IsWorld()) ) return null;
		IGameConstraint? engine = null;
		if ( Ent1.Backing != null && Ent2.Backing != null ) engine = w.Game.CreateClutchSocket( Ent1.Backing, Ent2.Backing, xfric );
		var rel = w.AddRelation( "AdvBallsocket", Ent1, Ent2, engine );
		var c = new AdvBallsocketConstraint { Ent1 = Ent1, Ent2 = Ent2 };
		rel.Obj = c;
		c.OnRemoved = () => { engine?.Remove(); w.RemoveRelation( rel ); };
		engine?.CallOnRemove( c.Remove ); // the engine breaking the socket runs the constraint entity's CallOnRemove callbacks too
		// GMod removes a constraint with either of its entities
		var name = "AdvBallsocket" + c.GetHashCode();
		if ( !Ent1.IsWorld() ) Ent1.CallOnRemove( name, _ => c.Remove() );
		if ( !Ent2.IsWorld() ) Ent2.CallOnRemove( name, _ => c.Remove() );
		return c;
	}
}
