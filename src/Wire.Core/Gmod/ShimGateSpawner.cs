using System;

namespace Wire.Gmod;

/// <summary>
/// StarGate_Group of lua/stargate/shared/capcheck.lua: the gatespawner and the stools spawn nothing unless <c>StarGate_Group.Error == false</c>.
/// GAP: capcheck's install checks (fonts, workshop subscriptions, cap_ver.lua, the old group system addon) are not ported; their passing
/// state stands, <c>StarGate_Group.Error = false;</c> (capcheck.lua:44) with no error appended, so the table always exists here.
/// </summary>
public static partial class StarGate_Group
{
	public static bool? Error => false;
	/// <summary>StarGate_Group.ShowError(ply) of capcheck.lua: sends the install errors (CAP_ERROR) to the player. GAP: Error is never true here, see <see cref="Error"/>.</summary>
	public static void ShowError( Entity? ply ) { }
}

public sealed partial class GmodWorld
{
	/// <summary>
	/// GAP: <c>ent:Method(args)</c> on a class the gatespawner touches that has no scripted class in the shim (gravitycontroller:ActivateIt,
	/// atlantis_light:SetBrightness / SetLightSize / SetLightColour, cap_doors_frame:SoundType). The engine layer answers it; unset, the call is skipped.
	/// </summary>
	public Func<Entity, string, object?[], object?>? EntityCall;

	/// <summary>
	/// GAP: <c>ent.Field</c> of those classes (gravitycontroller.ConTable, atlantis_light.Brightness / LightSize / LightColour, cap_doors_frame.DoorModel
	/// and .Door): the entity's own table first, then the engine layer's answer when one is set.
	/// </summary>
	public Func<Entity, string, object?>? EntityField;
}
