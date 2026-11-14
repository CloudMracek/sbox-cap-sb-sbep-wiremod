using System.Linq;
using Wire.Gmod;

namespace Wire;

public static partial class WireLib
{
	/// <summary>WireLib.TriggerOutput(ent, name, value) on a scripted entity: its output, sent on when the value changed (Entity.SetWire).</summary>
	public static void TriggerOutput( Entity ent, string name, object? value ) => ent.SetWire( name, value );
	/// <summary>WireLib.CreateOutputs(ent, names) on a scripted entity: the outputs of wire_rd (Wire_CreateOutputs); the table is the one the entity keeps as self.Outputs.</summary>
	public static System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object?>> CreateOutputs( Entity ent, string[] names ) => Wire.Gmod.Gmod.Wire_CreateOutputs( ent, names );
}

public static partial class WireLib
{
	/// <summary>WireLib.CreateSpecialInputs(ent, names, types): the inputs of the entity with their wire types (the port name carries them as "Name [TYPE]", as Wire_CreateInputs takes it); the table is the one the entity keeps as self.Inputs.</summary>
	public static System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object?>> CreateSpecialInputs( Entity ent, string[] names, string[] types )
		=> Wire.Gmod.Gmod.Wire_CreateInputs( ent, names.Select( ( n, i ) => i < types.Length && types[i] != "NORMAL" ? n + " [" + types[i] + "]" : n ).ToArray() );
	/// <summary>WireLib.CreateSpecialOutputs(ent, names, types).</summary>
	public static System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object?>> CreateSpecialOutputs( Entity ent, string[] names, string[] types )
		=> Wire.Gmod.Gmod.Wire_CreateOutputs( ent, names.Select( ( n, i ) => i < types.Length && types[i] != "NORMAL" ? n + " [" + types[i] + "]" : n ).ToArray() );
}
