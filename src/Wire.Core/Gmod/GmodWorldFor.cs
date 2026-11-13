namespace Wire.Gmod;

public sealed partial class GmodWorld
{
	const string InstanceKey = "gmod.world.instance";

	/// <summary>The one GmodWorld of a wire world (created on first use): every engine layer host that runs translated Lua shares it.</summary>
	public static GmodWorld For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( InstanceKey, out var o ) ) return ((GmodWorld)o).Enter();
		var g = new GmodWorld( w );
		w.Globals[InstanceKey] = g;
		return g;
	}
}
