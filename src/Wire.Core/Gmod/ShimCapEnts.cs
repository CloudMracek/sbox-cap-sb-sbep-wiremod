using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// The calls the translated lua/entities files of the CAP classes (Cap/Ents) make on top of the shim.

public static partial class Gmod
{
	/// <summary>tostring(v): numbers as "%.14g", true/false, "nil", an entity as "Entity [index][class]".</summary>
	public static string tostring( object? v ) => v switch
	{
		int i => Lua.Num( i ),
		long l => Lua.Num( l ),
		float f => Lua.Num( f ),
		_ => Lua.ToStr( v ),
	};
}

public partial class Entity
{
	/// <summary>Entity:FollowBone(parent, bone). GAP: S&amp;box has no bone merge of a scripted entity; the entity is parented to the whole parent at its current pose, the bone is only kept.</summary>
	public void FollowBone( Entity? parent, int? bone ) { FollowedBone = bone; SetParent( parent ); }
	public int? FollowedBone;
	/// <summary>Entity:SetupBones() (client): the engine layer builds the bones when it draws.</summary>
	public void SetupBones() { }

	/// <summary>ent.Use = function(...) end on an entity instance (zpmhub sets one on each ZPM that slots in): it replaces ENT:Use of the class for that entity.</summary>
	public Action<Entity?>? UseFn;
	/// <summary>The engine's call of ent:Use(activator): the instance's own function when a script set one, ENT:Use otherwise.</summary>
	public void CallUse( Entity? activator ) { if ( UseFn != null ) UseFn( activator ); else Use( activator ); }

	/// <summary>Player:ExitVehicle(). GAP: the engine layer's seat; the player's vehicle is cleared.</summary>
	public void ExitVehicle() { Vehicle_ = null; }
	/// <summary>Player:GiveAmmo(amount, type, hidePopUp). GAP: S&amp;box has no ammo types, the engine entity of the player answers when there is one.</summary>
	public int GiveAmmo( int amount, string ammoType, bool hidePopUp = false ) => AsPlayer?.GiveAmmo( amount, ammoType, hidePopUp ) ?? 0;
}

public partial class Panel
{
	/// <summary>DNumberWang:SetFloatValue(v): the value as it is, without the rounding to the decimals.</summary>
	public void SetFloatValue( double v ) { Value = v; }
	/// <summary>DNumberWang:SetMinMax(min, max).</summary>
	public void SetMinMax( double min, double max ) { Min = min; Max = max; }
}

public static partial class StarGate
{
	public static partial class WireRD
	{
		/// <summary>StarGate.WireRD.GetEntListTable(ent) (wire_rd.lua): the entities of the resource network of <paramref name="ent"/>. GAP: Resource Distribution is not part of S&amp;box, the Lua of it starts with "if(self.HasRD)" and returns nil without.</summary>
		public static List<Entity>? GetEntListTable( Entity? ent ) => null;
	}
}

public static partial class constraint
{
	/// <summary>constraint.FindConstraint(ent, type): the first constraint of the type on the entity, null (nil) when there is none; Ent1 / Ent2 are constr.Entity[1].Entity / constr.Entity[2].Entity.</summary>
	public static ConstraintInfo? FindConstraint( Entity e, string type )
	{
		if ( e == null || !e.IsValid() ) return null;
		var l = FindConstraints( e, type );
		return l.Count > 0 ? l[0] : null;
	}
}

public partial class Entity
{
	/// <summary>
	/// ent:Setup(start, dir, length, duration, type) of energy_beam2 (energy_beam2.lua, ENT:Setup). GAP: energy_beam2 has no scripted class yet (only the
	/// spec shell of CapEntities), so the call is kept and does nothing; the entity that asgard_beam spawns is created, owned and positioned as in the Lua.
	/// </summary>
	public void SetupEnergyBeam2( Vec3 start, Vec3 dir, double length, double duration, string type ) { }
}

public static partial class GmodConst
{
	public const int NPC_STATE_DEAD = 7;
}

public partial class Entity
{
	/// <summary>Entity:PhysicsInitSphere(radius, material): GAP, the surface material ("metal_bouncy") is the engine physics' and is not kept; the radius is (see PhysicsInitSphere(radius)).</summary>
	public bool PhysicsInitSphere( double r, string material ) => PhysicsInitSphere( r );
}

public partial class Entity
{
	/// <summary>Entity:EnableMatrix("RenderMultiply", matrix) with matrix:Scale(size). GAP: the engine layer's client applies the scale of the model.</summary>
	public Vec3? RenderMultiply;
	public void EnableMatrix( string name, Matrix matrix ) { RenderMultiply = matrix.ScaleVector; }
}

public static partial class Gmod
{
	/// <summary>
	/// string.FormattedTime(seconds, Format): minutes, seconds and hundredths of the time through the format ("%02i:%02i"); without a format
	/// GMod answers a table (h, m, s, ms), which the shim does not need yet.
	/// </summary>
	public static string FormattedTime( double? seconds, string Format )
	{
		var secs = seconds ?? 0;
		var minutes = Math.Floor( ( secs / 60 ) % 60 );
		var millisecs = ( secs - Math.Floor( secs ) ) * 100;
		secs = Math.Floor( secs % 60 );
		var args = new[] { minutes, secs, millisecs };
		var n = 0;
		return System.Text.RegularExpressions.Regex.Replace( Format, @"%(0?)(\d*)[id]", m =>
		{
			var v = n < args.Length ? Math.Truncate( args[n++] ) : 0;
			var width = m.Groups[2].Value == "" ? 0 : int.Parse( m.Groups[2].Value );
			return m.Groups[1].Value == "0" ? ( (long)v ).ToString().PadLeft( width, '0' ) : ( (long)v ).ToString().PadLeft( width );
		} );
	}
}

public partial class Entity
{
	/// <summary>Entity:WorldToLocalAngles(ang): the angle relative to the frame of the entity.</summary>
	public Ang WorldToLocalAngles( Ang a ) => SourceMath.WorldToLocal( Vec3.Zero, a, GetPos(), GetAngles() ).Ang;
}

public static partial class constraint
{
	/// <summary>
	/// constraint.Axis(e1, e2, bone1, bone2, localpos1, localpos2, forcelimit, torquelimit, friction, nocollide). GAP: the engine layer has no
	/// hinge constraint (IGameWorld makes welds and nocollides only); the constraint is kept as a relation (ent.Constraints) like the Ballsocket.
	/// </summary>
	public static Constraint? Axis( Entity a, Entity b, int bone1, int bone2, Vec3 localpos1, Vec3 localpos2, double forcelimit, double torquelimit, double friction, double nocollide )
	{
		var w = GmodWorld.Current;
		if ( a == null || b == null || a == b ) return null;
		if ( !(a.IsValid() || a.IsWorld()) || !(b.IsValid() || b.IsWorld()) ) return null;
		var rel = w.AddRelation( "Axis", a, b, null );
		if ( nocollide == 1 ) NoCollide( a, b, bone1, bone2 );
		var c = new Constraint();
		c.OnRemoved = () => w.RemoveRelation( rel );
		return c;
	}
}

public static class construct
{
	/// <summary>construct.SetPhysProp(ply, ent, bone, phys, {GravityToggle = ...}): the gravity of the physics object of the entity.</summary>
	public static void SetPhysProp( Entity? ply, Entity ent, int bone, PhysObj? phys, bool? GravityToggle = null )
	{
		var po = phys ?? ent.GetPhysicsObject();
		if ( po == null || !po.IsValid() ) return;
		if ( GravityToggle != null ) po.EnableGravity( GravityToggle.Value );
	}
}

public static partial class table
{
	/// <summary>table.Random(t): a random value of the table; GMod's math.random(1, table.Count(t)) is a Lua error on an empty table.</summary>
	public static T Random<T>( IList<T> t )
	{
		if ( t.Count == 0 ) throw new LuaError( "bad argument #2 to 'random' (interval is empty)" );
		return t[(int)math.random( 1, t.Count ) - 1];
	}
}
