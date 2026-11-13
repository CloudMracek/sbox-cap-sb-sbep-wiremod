using System;

namespace Wire.Gmod;

/// <summary>lua/stargate/shared/cap.lua and server/cap.lua helpers.</summary>
public static partial class StarGate
{
	/// <summary>StarGate.GetEntityCentre(entity): entity:LocalToWorld(entity:OBBCenter()).</summary>
	public static Vec3? GetEntityCentre( Entity? entity )
	{
		if ( entity == null || !entity.IsValid() ) return null; // Msg("Entity passed to GetEntityCentre(entity) cannot be nil.\n")
		return entity.LocalToWorld( entity.OBBCenter() );
	}

	/// <summary>StarGate.IsStargateOpen(gate): gate.open == true or gate.IsOpen == true.</summary>
	public static bool IsStargateOpen( Entity gate ) => gate["open"] is true || gate["IsOpen"] is true;

	/// <summary>
	/// StarGate.IsIrisClosed(gate) (server/cap.lua): <c>gate.irisclosed == true || (gate.IsBlocked &amp;&amp; gate:IsBlocked(true) == true)</c>.
	/// gate.irisclosed is the entity's table field; gate:IsBlocked is asked of the engine layer through <see cref="GmodWorld.IsBlocked"/>.
	/// </summary>
	public static bool IsIrisClosed( Entity gate ) => gate["irisclosed"] is true || gate.World.IsBlocked?.Invoke( gate ) == true;
}
