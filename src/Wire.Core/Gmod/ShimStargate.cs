using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// The stargate entities (stargate_*, stargate_iris) as the scripts of weapon_gdo and iris_computer see them.
// GAP: the irises (stargate_iris, goauld_iris) are engine entities, not scripted classes of the shim, so the members of ENT the Lua reads off them
// come through <see cref="GmodWorld.StargateOf"/>, which the engine layer (SwepHost) answers; for the scripted gates it adapts StargateBase.
// Fields the scripts put on those entities (gate.LockedIrisComp) live in the Tbl of the entity, as in GMod.

/// <summary>stargate_base / stargate_iris members the GDO and the iris computer read.</summary>
public interface IStargateApi
{
	/// <summary>ent.IsStargate.</summary>
	bool IsStargate { get; }
	/// <summary>gate.IsOpen.</summary>
	bool IsOpen { get; }
	/// <summary>gate.NewActive.</summary>
	bool NewActive { get; }
	/// <summary>gate.Outbound.</summary>
	bool Outbound { get; }
	/// <summary>gate.Active.</summary>
	bool Active { get; }
	/// <summary>gate:GetWire(name, default, out): the value of the output (out) or input of the gate.</summary>
	double GetWire( string name, double def, bool output );
	/// <summary>gate.NoxDialingType.</summary>
	bool NoxDialingType { get; }
	/// <summary>gate.Target: the gate at the other end, null when none.</summary>
	Entity? Target { get; }
	/// <summary>gate:GetIris() / StarGate.GetIris(gate): the iris that guards the gate, null when there is none.</summary>
	Entity? GetIris();
	/// <summary>gate:IsBlocked(a, b): the iris is up.</summary>
	bool IsBlocked( int a, int b );
	/// <summary>gate:TriggerInput(name, value).</summary>
	void TriggerInput( string name, object? value );
	/// <summary>iris.IsActivated.</summary>
	bool IsActivated { get; }
	/// <summary>iris:Toggle().</summary>
	void Toggle();
	/// <summary>iris:IsBusy().</summary>
	bool IsBusy();
	/// <summary>iris:HitIris(e, pos, dir).</summary>
	void HitIris( Entity e, Vec3 pos, Vec3 dir );
}

public sealed partial class GmodWorld
{
	/// <summary>The stargate API of an engine entity that is a gate or an iris, null for anything else.</summary>
	public Func<Entity, IStargateApi?>? StargateOf;
}

public partial class Entity
{
	/// <summary>The stargate members of this entity (null when it is no gate or iris, or the engine layer does not answer).</summary>
	public IStargateApi? Stargate => World.StargateOf?.Invoke( this );

	// The members of the iris entity the gate Lua reads (the iris is an engine entity, stargate_iris, not a scripted one here).
	/// <summary>ent.IsIris</summary>
	public bool IsIris => this["IsIris"] is true || Stargate is { IsStargate: false };
	/// <summary>iris.IsActivated</summary>
	public bool IsActivated => this["IsActivated"] is true || Stargate?.IsActivated == true;
	/// <summary>iris:Toggle()</summary>
	public virtual void Toggle() => Stargate?.Toggle();
	/// <summary>iris:HitIris(e, pos, dir)</summary>
	public virtual void HitIris( Entity e, Vec3 pos, Vec3 dir ) => Stargate?.HitIris( e, pos, dir );
	/// <summary>Entity:Ignite(length, radius)</summary>
	public void Ignite( double length, double radius ) => Backing?.Ignite( length, radius );
}

public static partial class StarGate
{
	/// <summary>StarGate.GetIris(gate) (lua/stargate/server/entity.lua): the iris of the gate, null when there is none.</summary>
	public static Entity? GetIris( Entity gate ) => gate.Stargate?.GetIris();
}
