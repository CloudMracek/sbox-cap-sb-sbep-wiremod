using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>Base of the Carter Addon Pack stools (lua/weapons/gmod_tool/stools + stargate_base_tool.lua): spawn one entity class, weld or freeze it.</summary>
public abstract class CapTool : WireTool
{
	public override string Mode => ToolName;
	public override string Category => "CAP " + CapCategory;
	public virtual string CapCategory => "Tech";
	public override string? LeftHelp => null;
	/// <summary>TOOL.Entity.Class: the entity class made, its sbox_max name and cleanup type.</summary>
	protected abstract string EntityClass { get; }
	public override string? WireClass => EntityClass;
	public override string MaxLimitName => EntityClass;
	public override string DisplayName => ToolName;
	protected static readonly IReadOnlyDictionary<string, object> NoSettings2 = new Dictionary<string, object>();
	/// <summary>The convars that are tool behaviour, not entity data.</summary>
	protected static readonly string[] NotData = { "model", "autoweld", "autolink" };

	/// <summary>The entity class made for this model (ramps and generators choose by model).</summary>
	protected virtual string ClassFor( string model ) => EntityClass;
	/// <summary>An offset added to the placement (the ramps' height).</summary>
	protected virtual Vec3 OffsetFor( string model ) => Vec3.Zero;
	/// <summary>Classes a left click on refuses (the tool's own class by default).</summary>
	protected virtual bool Refuses( IGameEntity e ) => e.ClassName == EntityClass;
	/// <summary>TOOL.CustomSpawnCode ramps face the player instead of the surface.</summary>
	protected virtual bool FacePlayer => false;
	protected virtual string UndoName => EntityClass;

	public override IReadOnlyDictionary<string, object> GetConVars()
	{
		var d = new Dictionary<string, object>();
		foreach ( var k in ClientConVar.Keys )
			if ( Array.IndexOf( NotData, k ) < 0 && Lua.ToNumber( ClientConVar[k] ) != null ) d[k] = Num( k );
		return d;
	}

	protected Ang PlaceAngle( TraceResult trace )
	{
		var aim = SourceMath.VectorAngles( Owner.GetAimVector() );
		if ( FacePlayer ) return new Ang( 0, (aim.Y + 180) % 360, 0 );
		var a = SourceMath.VectorAngles( trace.HitNormal );
		var ang = new Ang( (a.P + 90) % 360, a.Y, a.R );
		// on ground (the surface is within 45 degrees of flat) the prop is turned to face the player
		if ( Math.Abs( trace.HitNormal.Z ) >= 1 / Math.Sqrt( 2 ) ) ang = ang with { Y = (ang.Y + aim.Y + 180) % 360 };
		return ang;
	}

	protected IGameEntity? SpawnAt( TraceResult trace, string cls, string model )
	{
		var ent = Env.MakeWireEnt( cls, trace.HitPos, PlaceAngle( trace ), model, GetConVars() );
		if ( ent == null ) return null;
		var pos = FacePlayer ? trace.HitPos : trace.HitPos - trace.HitNormal * Env.ObbMins( ent ).Z;
		Env.SetPos( ent, pos + OffsetFor( model ) );
		return ent;
	}

	/// <summary>TOOL:Weld(e, e2, weld): a weld to the hit entity, else the new entity is frozen.</summary>
	protected IGameConstraint? WeldOrFreeze( IGameEntity ent, IGameEntity? target, bool weld )
	{
		if ( weld && target is { IsValid: true } ) return Env.Weld( ent, target, 0, false );
		ent.GetPhysicsObject()?.EnableMotion( false );
		return null;
	}

	/// <summary>The common check before any spawn: not a player and not the tool's own class.</summary>
	protected bool Blocked( TraceResult trace ) => trace.Entity is { IsValid: true } e && (e.IsPlayer() || Refuses( e ));

	public override bool LeftClick( TraceResult trace )
	{
		if ( Blocked( trace ) ) return false;
		if ( !Env.CheckLimit( EntityClass ) ) return false;
		var model = Info( "model" );
		var ent = SpawnAt( trace, ClassFor( model ), model );
		if ( ent == null ) return false;
		var c = WeldOrFreeze( ent, trace.Entity, Flag( "autoweld" ) );
		var list = new List<object> { ent };
		if ( c != null ) list.Add( c );
		Env.Undo( UndoName, list );
		Env.AddCleanup( EntityClass, ent );
		return true;
	}
}
