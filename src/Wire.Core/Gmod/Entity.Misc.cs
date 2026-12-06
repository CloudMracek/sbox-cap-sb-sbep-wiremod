using System;
using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>The Entity methods the ring and laser scripts use that the base shim file does not have (names of the GMod Entity metatable).</summary>
public partial class Entity
{
	/// <summary>Entity:SetModelScale(scale, deltaTime) / GetModelScale(). GAP: an engine entity is not scaled yet (IGameEntity has a getter only); the scale is recorded here.</summary>
	double modelScale = 1;
	public void SetModelScale( double scale, double deltaTime = 0 ) { modelScale = scale; }
	public double GetModelScale() => Backing != null && modelScale == 1 ? Backing.GetModelScale() : modelScale;
	/// <summary>Entity:IsConstrained(): the entity has constraints (constraint.HasConstraints).</summary>
	public bool IsConstrained() => constraint.HasConstraints( this );
	string entName = "";
	readonly Dictionary<string, object?> vars = new();
	/// <summary>Local collision box of a scripted entity (Entity:OBBMins / OBBMaxs); an engine entity answers from its model.</summary>
	public Vec3 ObbMins, ObbMaxs;

	/// <summary>The keys SetKeyValue was given (what a client mirror of the entity is told: rendermode, solid ...).</summary>
	public readonly Dictionary<string, string> KeyValues = new();

	/// <summary>ENT:KeyValue(key, value): called by Entity:SetKeyValue on a scripted entity (and by the map for its keys).</summary>
	public virtual void KeyValue( string key, string value ) { }

	/// <summary>ENT:AcceptInput(name, param) as the engine runs a Hammer input (Entity:Fire) on the entity.</summary>
	protected virtual void AcceptInput( string input, string param ) { }

	/// <summary>Entity:SetKeyValue(key, value): numbers are sent as their string, as GMod does.</summary>
	public void SetKeyValue( string key, object? value )
	{
		var v = value is double d ? Lua.Num( d ) : value is int i ? i.ToString() : value?.ToString() ?? "";
		KeyValues[key] = v;
		Backing?.SetKeyValue( key, v );
		KeyValue( key, v );
	}

	/// <summary>Entity:GetName(): the mapper's name; Player:GetName() is Player:Nick().</summary>
	public string GetName() => Backing is IGamePlayer ply ? ply.Nick() : Backing != null ? Backing.GetName() : entName;
	public void SetName( string name ) => entName = name;

	/// <summary>Entity:SetVar(key, value) / Entity:GetVar(key, default) (the entity's table that survives duplication).</summary>
	public void SetVar( string key, object? value ) => vars[key] = value;
	public object? GetVar( string key, object? def = null ) => vars.TryGetValue( key, out var v ) ? v : def;

	public void SetCollisionGroup( int group ) { CollisionGroup = group; Backing?.SetCollisionGroup( group ); }
	public int GetCollisionGroup() => Backing?.GetCollisionGroup() ?? CollisionGroup;
	/// <summary>Entity:DrawShadow(bool): the shadow is drawn by the engine layer; a scripted entity without a model has none.</summary>
	public void DrawShadow( bool draw ) { ShadowDrawn = draw; Backing?.DrawShadow( draw ); }

	public Vec3 OBBMins() => Backing != null ? Backing.OBBMins() : ObbMins;
	public Vec3 OBBMaxs() => Backing != null ? Backing.OBBMaxs() : ObbMaxs;
	public Vec3 OBBCenter() => Backing != null ? Backing.OBBCenter() : (ObbMins + ObbMaxs) * 0.5;
	public Entity? GetOwner() => Owner;
	/// <summary>
	/// GAP: Entity:SelectWeightedSequence(act): the sequence of the model for the activity. The engine layer has no activity table, so it
	/// answers like GMod does for a model without the activity: -1 (ACT_INVALID).
	/// </summary>
	public int SelectWeightedSequence( int act ) => -1;
}
