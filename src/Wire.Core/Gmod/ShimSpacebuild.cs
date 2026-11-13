using System;

namespace Wire.Gmod;

/// <summary>
/// The global functions of Spacebuild 2 the shields call (SB_Add_Environment, SB_Update_Environment, SB_Remove_Environment):
/// nil in a game without it, which is what null stands for here; the engine layer may assign them.
/// </summary>
public static class SB
{
	/// <summary>SB_Add_Environment(ent, size, gravity, atmosphere, pressure, temperature): returns the environment table.</summary>
	public static Func<Entity, double, double, double, double, double, object?>? SB_Add_Environment;
	/// <summary>SB_Update_Environment(environment, size, gravity, atmosphere, pressure, temperature).</summary>
	public static Action<object, double, double, double, double, double>? SB_Update_Environment;
	/// <summary>SB_Remove_Environment(environment).</summary>
	public static Action<object>? SB_Remove_Environment;
}
