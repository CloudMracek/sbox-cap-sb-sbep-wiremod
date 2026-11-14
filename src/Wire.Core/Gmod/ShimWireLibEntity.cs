using Wire.Gmod;

namespace Wire;

public static partial class WireLib
{
	/// <summary>WireLib.TriggerOutput(ent, name, value) on a scripted entity: its output, sent on when the value changed (Entity.SetWire).</summary>
	public static void TriggerOutput( Entity ent, string name, object? value ) => ent.SetWire( name, value );
	/// <summary>WireLib.CreateOutputs(ent, names) on a scripted entity: the outputs of wire_rd (Wire_CreateOutputs); the table is the one the entity keeps as self.Outputs.</summary>
	public static System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object?>> CreateOutputs( Entity ent, string[] names ) => Wire.Gmod.Gmod.Wire_CreateOutputs( ent, names );
}
