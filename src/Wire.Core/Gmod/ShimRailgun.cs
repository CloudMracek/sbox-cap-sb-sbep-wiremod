using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// What stationary_railgun.lua and the bullet_tracer / energy_hit effects need on top of the shim: the player's key state and spectator calls,
// prop_physics, constraint.Ballsocket, the attachments of the original models, math.NormalizeAngle / Approach / ApproachAngle,
// Wire_TriggerOutput, util.Decal and render.GetSurfaceColor.

public static partial class GmodConst
{
	// IN_* (wiki "Enums/IN"), OBS_MODE_*, MOVETYPE_OBSERVER
	public const int IN_ATTACK = 1, IN_JUMP = 2, IN_DUCK = 4, IN_FORWARD = 8, IN_BACK = 16, IN_USE = 32, IN_MOVELEFT = 512, IN_MOVERIGHT = 1024, IN_ATTACK2 = 2048, IN_RELOAD = 8192;
	public const int OBS_MODE_NONE = 0, OBS_MODE_CHASE = 5;
	public const int MOVETYPE_OBSERVER = 10;
}

public static partial class math
{
	/// <summary>math.NormalizeAngle(a): (a + 180) % 360 - 180 with the floored % of Lua.</summary>
	public static double NormalizeAngle( double a ) => ((a + 180) % 360 + 360) % 360 - 180;
	/// <summary>math.Approach(cur, target, inc).</summary>
	public static double Approach( double cur, double target, double inc )
	{
		inc = Math.Abs( inc );
		if ( cur < target ) return Math.Min( cur + inc, target );
		if ( cur > target ) return Math.Max( cur - inc, target );
		return target;
	}
	/// <summary>math.AngleDifference(a, b).</summary>
	public static double AngleDifference( double a, double b )
	{
		var diff = NormalizeAngle( a - b );
		if ( diff < 180 ) return diff;
		return diff - 360;
	}
	/// <summary>math.ApproachAngle(cur, target, inc).</summary>
	public static double ApproachAngle( double cur, double target, double inc )
	{
		var diff = AngleDifference( target, cur );
		return Approach( cur, cur + diff, inc );
	}
}

/// <summary>
/// The attachments of the models of the original addon. GAP: the S&amp;box models carry none, so Entity:LookupAttachment / GetAttachment of an entity
/// the engine does not own answer from the table read out of the original .mdl files (ShimModelAttachments.cs, made by tools/cap/mdl-attachments.py).
/// </summary>
public static partial class ModelAttachments
{
	public static (string Name, Vec3 Pos, Ang Ang)[]? For( string model ) => Table.TryGetValue( model, out var t ) ? t : null;
}

public partial class Entity
{
	/// <summary>Entity:LookupAttachment(name): the 1 based id, 0 when the model has none (names are case insensitive).</summary>
	public int LookupAttachment( string name )
	{
		if ( Backing != null )
		{
			var id = Backing.LookupAttachment( name );
			if ( id > 0 ) return id;
		}
		var t = ModelAttachments.For( GetModel() );
		if ( t == null ) return 0;
		for ( var i = 0; i < t.Length; i++ ) if ( string.Equals( t[i].Name, name, StringComparison.OrdinalIgnoreCase ) ) return i + 1;
		return 0;
	}

	AttachmentPose? ScriptedAttachment( int id )
	{
		var t = ModelAttachments.For( GetModel() );
		if ( t == null || id < 1 || id > t.Length ) return null;
		var (_, lpos, lang) = t[id - 1];
		var w = SourceMath.LocalToWorld( lpos, lang, GetPos(), GetAngles() );
		return new AttachmentPose( w.Pos, w.Ang );
	}

	// ---- the player calls ----
	/// <summary>Player:KeyDown(IN_*).</summary>
	public bool KeyDown( int key ) => AsPlayer?.KeyDown( key ) ?? false;
	/// <summary>Player:Spectate(OBS_MODE_*) / UnSpectate().</summary>
	public void Spectate( int mode ) => AsPlayer?.Spectate( mode );
	public void UnSpectate() => AsPlayer?.UnSpectate();
	/// <summary>Player:DrawViewModel(b) / DrawWorldModel(b).</summary>
	public void DrawViewModel( bool b ) => AsPlayer?.DrawViewModel( b );
	public void DrawWorldModel( bool b ) => AsPlayer?.DrawWorldModel( b );
	/// <summary>Player:GetWeapons().</summary>
	public List<Entity> GetWeapons() => AsPlayer == null ? new List<Entity>() : AsPlayer.GetWeapons().Select( World.Wrap ).ToList();
	/// <summary>Player:StripWeapons().</summary>
	public void StripWeapons() => AsPlayer?.StripWeapons();
	/// <summary>Player:Give(class).</summary>
	public Entity? Give( string cls ) => World.WrapOrNull( AsPlayer?.Give( cls, false ) );
}

/// <summary>
/// prop_physics as ents.Create makes it. GAP: scripted entities have no engine body; PhysicsInit gives the kinematic body of the shim, so
/// the model, position, angle and PhysObj:ComputeShadowControl of the entity work, the engine layer shows nothing for it.
/// </summary>
public sealed class PropPhysics : Entity
{
	/// <summary>Hammer input "Kill" (Entity:Fire("Kill", "", 10)).</summary>
	protected override void AcceptInput( string input, string param ) { if ( input.ToLowerInvariant() == "kill" ) Remove(); }

	public override void Initialize()
	{
		PhysicsInit( GmodConst.SOLID_VPHYSICS );
		SetMoveType( GmodConst.MOVETYPE_VPHYSICS );
	}
}

public static partial class constraint
{
	/// <summary>
	/// constraint.Ballsocket(e1, e2, bone1, bone2, localpos, forcelimit, torquelimit, nocollide). GAP: the engine layer has no ball and socket
	/// constraint (IGameWorld makes welds and nocollides only); the constraint is kept as a relation (ent.Constraints) like the NoCollide.
	/// </summary>
	public static Constraint? Ballsocket( Entity a, Entity b, int bone1, int bone2, Vec3 localpos, double forcelimit, double torquelimit, double nocollide )
	{
		var w = GmodWorld.Current;
		if ( a == null || b == null || a == b ) return null;
		if ( !(a.IsValid() || a.IsWorld()) || !(b.IsValid() || b.IsWorld()) ) return null;
		var rel = w.AddRelation( "Ballsocket", a, b, null );
		if ( nocollide == 1 ) NoCollide( a, b, bone1, bone2 );
		var c = new Constraint();
		c.OnRemoved = () => w.RemoveRelation( rel );
		return c;
	}
}

public static partial class Gmod
{
	/// <summary>Wire_TriggerOutput(ent, name, value) of wire_rd: the output of the entity (a bool is 1 / 0).</summary>
	public static void Wire_TriggerOutput( Entity e, string name, object? value ) => e.SetWire( name, value );
}

public sealed partial class GmodWorld
{
	/// <summary>util.Decal(name, start, end): (name, start, end).</summary>
	public event Action<string, Vec3, Vec3>? OnDecal;
	internal void RaiseDecal( string name, Vec3 start, Vec3 end ) => OnDecal?.Invoke( name, start, end );
	/// <summary>render.GetSurfaceColor(start, end): the engine layer answers with the colour (0..1) of the surface the line hits.</summary>
	public Func<Vec3, Vec3, Vec3?>? SurfaceColor;
}

public static partial class util
{
	/// <summary>util.Decal(material, start, end): GAP, the decal is made by the engine layer.</summary>
	public static void Decal( string name, Vec3 start, Vec3 end ) => GmodWorld.Current.RaiseDecal( name, start, end );
}

public static partial class render
{
	/// <summary>
	/// render.GetSurfaceColor(start, end): the colour (0..1) of the surface hit. GAP: without an engine answer the surface is mid grey
	/// (the Lua only tints smoke with it).
	/// </summary>
	public static Vec3 GetSurfaceColor( Vec3 start, Vec3 end ) => GmodWorld.Current.SurfaceColor?.Invoke( start, end ) ?? new Vec3( 0.5, 0.5, 0.5 );
}

public static partial class surface
{
	/// <summary>surface.DrawLine(x1, y1, x2, y2).</summary>
	public static void DrawLine( double x1, double y1, double x2, double y2 ) => ClientDraw.Log( $"surface.DrawLine({x1},{y1},{x2},{y2})" );
}

public static partial class GmodConst
{
	public const int TEXT_ALIGN_LEFT = 0, TEXT_ALIGN_CENTER = 1, TEXT_ALIGN_RIGHT = 2;
}

public static partial class Gmod
{
	/// <summary>ScreenScale(size): size * ScrW() / 640.</summary>
	public static double ScreenScale( double size ) => size * ScrW() / 640.0;
}
