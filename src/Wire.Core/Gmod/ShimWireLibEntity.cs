using Wire.Gmod;

namespace Wire;

public static partial class WireLib
{
	/// <summary>WireLib.TriggerOutput(ent, name, value) on a scripted entity: its output, sent on when the value changed (Entity.SetWire).</summary>
	public static void TriggerOutput( Entity ent, string name, object? value ) => ent.SetWire( name, value );
}
