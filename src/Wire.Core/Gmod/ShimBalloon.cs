using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What entities/gmod_wire_balloondeployer.lua needs on top of the shim: ents.Create("gmod_balloon"), constraint.CanConstrain / Rope,
// Entity:DeleteOnRemove(constraint), ColorRand and scripted_ents.Alias.

/// <summary>
/// gmod_balloon as ents.Create makes it (garrysmod/entities/gmod_balloon.lua: SetForce, Indestructible, the model, the owner). The engine layer has
/// no balloon class of its own: Spawn asks IGameWorld.CreateBalloon for the body with the model SetModel gave, and SetPos / SetColor then go to it.
/// GAP: CreateBalloon takes the owner, position, colour and force at once, so the owner (SetPlayer) is not handed to the engine body, and a host
/// whose CreateBalloon answers null leaves a bare scripted entity that never floats.
/// </summary>
public sealed class GmodBalloon : Entity
{
	public double Force;
	/// <summary>self.Indestructible of the balloon: a pop-able balloon is not indestructible.</summary>
	public bool Indestructible;

	public GmodBalloon() { ClassName = "gmod_balloon"; }

	public override void Initialize()
	{
		var game = World.Game;
		var made = game?.CreateBalloon( GetModel(), null, GetPos(), GetColor(), Force, Indestructible );
		if ( made != null ) Backing = made;
	}

	/// <summary>balloon:SetForce(force).</summary>
	public void SetForce( double force )
	{
		Force = force;
		if ( Backing != null ) World.Game?.SetBalloonForce( Backing, force );
	}
}

public static partial class constraint
{
	/// <summary>constraint.CanConstrain(ent, bone): the entity is valid, has a physics object for the bone and is not a player (the world counts as valid).</summary>
	public static bool CanConstrain( Entity? ent, double bone )
	{
		if ( ent == null || !(ent.IsValid() || ent.IsWorld()) ) return false;
		if ( ent.IsPlayer() ) return false;
		var phys = ent.GetPhysicsObjectNum( (int)bone );
		return phys != null && phys.IsValid();
	}

	/// <summary>constraint.Weld(e1, e2, bone1, bone2, forcelimit) with no nocollide (nil).</summary>
	public static Constraint? Weld( Entity a, Entity b, int bone1, int bone2, double forcelimit ) => Weld( a, b, bone1, bone2, forcelimit, false );

	/// <summary>
	/// constraint.Rope(Ent1, Ent2, Bone1, Bone2, LPos1, LPos2, length, addlength, forcelimit, width, material, rigid): the constraint and the rope
	/// entity, both null when it was not made (GMod returns false). The engine layer builds both through IGameWorld.CreateRope.
	/// </summary>
	public static (Constraint? Constraint, Entity? Rope) Rope( Entity Ent1, Entity Ent2, int Bone1, int Bone2, Vec3 LPos1, Vec3 LPos2, double length, double addlength, double forcelimit, double width, string material )
	{
		var w = GmodWorld.Current;
		if ( Ent1 == null || Ent2 == null || Ent1 == Ent2 ) return (null, null);
		if ( !(Ent1.IsValid() || Ent1.IsWorld()) || !(Ent2.IsValid() || Ent2.IsWorld()) ) return (null, null);
		IGameConstraint? engine = null;
		Entity? rope = null;
		if ( Ent1.Backing != null && Ent2.Backing != null )
		{
			var r = w.Game.CreateRope( Ent1.Backing, Ent2.Backing, Bone2, LPos1, LPos2, length, addlength, forcelimit, width, material );
			if ( r == null ) return (null, null);
			engine = r.Value.Constraint;
			if ( r.Value.Rope != null ) rope = w.Wrap( r.Value.Rope );
		}
		var rel = w.AddRelation( "Rope", Ent1, Ent2, engine );
		var c = new Constraint();
		rel.Obj = c;
		c.OnRemoved = () => { engine?.Remove(); w.RemoveRelation( rel ); };
		engine?.CallOnRemove( c.Remove );
		return (c, rope);
	}
}

public partial class Entity
{
	/// <summary>Entity:DeleteOnRemove(constraint): the constraint entity goes with this one.</summary>
	public void DeleteOnRemove( Constraint c ) => CallOnRemove( "DeleteOnRemove" + c.GetHashCode(), _ => c.Remove() );
}

public static partial class Gmod
{
	static readonly Random colorRandom = new();
	/// <summary>ColorRand(): a colour with random r, g, b (0..255) and alpha 255.</summary>
	public static WireColor ColorRand() => new( colorRandom.Next( 0, 256 ), colorRandom.Next( 0, 256 ), colorRandom.Next( 0, 256 ), 255 );
}

public static partial class scripted_ents
{
	/// <summary>scripted_ents.Alias(alias, class): ents.Create(alias) makes the class. GAP: the alias is a second registration of the factory; GetClass() of the made entity is the class.</summary>
	public static void Alias( string alias, string @class )
	{
		var w = GmodWorld.Current;
		if ( w.Factory( @class ) is { } f ) w.Register( alias, f );
	}
}
