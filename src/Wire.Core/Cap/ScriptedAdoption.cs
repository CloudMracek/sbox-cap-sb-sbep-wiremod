using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap;

/// <summary>
/// A scripted entity a script made with ents.Create (the gatespawner: rings, ramps, transporters ...) has no engine entity. The engine layer
/// stands one with a device of the class at the entity's pose and model (<see cref="WireWorld.SpawnDeviceModel"/>); the scripted entity stays the
/// one the Lua made, with its children and timers, and answers through the new engine entity from then on. Each host books the pairs it gets.
/// GAP: without the hook (no engine) the entity stays in the shim, not drawn.
/// </summary>
public static class ScriptedAdoption
{
	/// <summary>Stands a device on each spawned, rootless entity of <paramref name="classes"/> that <paramref name="owned"/> does not know yet.</summary>
	public static List<(Entity E, CapEntityDevice D)> Stand( WireWorld world, GmodWorld gw, ICollection<string> classes, Func<Entity, bool> owned )
	{
		var made = new List<(Entity, CapEntityDevice)>();
		if ( world.SpawnDeviceModel == null && world.SpawnDevice == null ) return made;
		foreach ( var e in gw.All.ToList() )
		{
			if ( e.Backing != null || !e.Spawned || !e.IsValid() || e.GetParent() != null || owned( e ) || !classes.Contains( e.ClassName ) ) continue;
			var d = world.SpawnDeviceModel != null ? world.SpawnDeviceModel( e.ClassName, e.GetPos(), e.GetAngles(), e.GetModel() ?? "" ) : world.SpawnDevice!( e.ClassName, e.GetPos(), e.GetAngles() );
			if ( d is not CapEntityDevice cd || cd.GameEntity is not { IsValid: true } ge ) continue;
			gw.Adopt( e, ge );
			made.Add( (e, cd) );
		}
		return made;
	}
}
