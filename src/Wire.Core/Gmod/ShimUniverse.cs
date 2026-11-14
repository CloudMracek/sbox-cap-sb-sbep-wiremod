using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What stargate_universe, dhd_universe and the StargateBase subset need on top of the shim: networked vars that hold a number or a bool under
// SetNetworkedEntity (the Lua of the Universe gate does that), the event horizon registry, StarGate.ReloadSystem / StopUpdateGateTemperatures,
// the Entity:FloorChev call on a floorchevron and the two argument Vector().

public partial class Entity
{
	/// <summary>
	/// Entity:SetNetworkedEntity(key, number): stargate_universe stores a number under it (FixSpin: SpinNumber). The old SetNetworkedVar family of
	/// GMod takes any value, the shim's SetNetworkedEntity takes an entity only; this is the same networked var with a number.
	/// </summary>
	public void SetNetworkedEntity( string k, double v ) => SetNW( k, v );
	/// <summary>Entity:SetNetworkedEntity(key, bool) (FixSpinOnChevron: ChevronBool).</summary>
	public void SetNetworkedEntity( string k, bool v ) => SetNW( k, v );
	/// <summary>Entity:GetNetworkedEntity(key, default) with an entity (or nil) default.</summary>
	public Entity? GetNetworkedEntity( string k, Entity? def ) => GetNW<Entity?>( k, def );
	/// <summary>Entity:GetNetworkedEntity(key, default) with a number default.</summary>
	public double GetNetworkedEntity( string k, double def ) => GetNW( k, def );
	/// <summary>Entity:GetNetworkedEntity(key, default) with a bool default.</summary>
	public bool GetNetworkedEntity( string k, bool def ) => GetNW( k, def );

	/// <summary>
	/// ENT:FloorChev(light) of the floorchevron entity, called on whatever entity the gate finds constrained to it. GAP: the floorchevron entity
	/// (lua/entities/floorchevron.lua) is not translated, so nothing is lit; the call is kept where the Universe Lua makes it.
	/// </summary>
	public virtual void FloorChev( bool light ) { }
}

public static partial class Gmod
{
	/// <summary>Vector(x, y): z is 0.</summary>
	public static Vec3 Vector( double x, double y ) => new( x, y, 0 );
}

/// <summary>One StarGate.RegisterEventHorizon(name, table) entry.</summary>
public sealed class EventHorizonType
{
	public string Name = "";
	public int ID;
	public string Material = "", UnstableMaterial = "";
	public EventHorizonLightColor? LightColor;
	public WireColor Color;
}

/// <summary>EventHorizonType.LightColor: the r (and g, b) range and the sync flag.</summary>
public sealed class EventHorizonLightColor
{
	public Vec3? r, g, b;
	public bool sync;
}

public static partial class StarGate
{
	/// <summary>StarGate.EventHorizonTypes (lua/stargate/shared): name -> the registered table.</summary>
	public static readonly Dictionary<string, EventHorizonType> EventHorizonTypes = new();

	/// <summary>StarGate.RegisterEventHorizon(name, tbl).</summary>
	public static void RegisterEventHorizon( string name, EventHorizonType tbl ) => EventHorizonTypes[name] = tbl;

	/// <summary>
	/// StarGate.ReloadSystem(groupsystem) (lua/stargate/server/gate_list.lua): rebuilds the gate list for the new group system and tells the
	/// clients. GAP: the gate list is not translated; nothing happens.
	/// </summary>
	public static void ReloadSystem( bool groupsystem ) { }

	/// <summary>
	/// StarGate.StopUpdateGateTemperatures(ent) / StarGate.UpdateGateTemperatures(ent) (lua/stargate/server/temperature.lua). GAP: the gate
	/// temperature is not translated.
	/// </summary>
	public static void StopUpdateGateTemperatures( Entity ent ) { }
}
