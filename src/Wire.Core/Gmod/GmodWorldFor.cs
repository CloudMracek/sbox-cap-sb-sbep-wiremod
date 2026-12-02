namespace Wire.Gmod;

public sealed partial class GmodWorld
{
	const string InstanceKey = "gmod.world.instance";

	/// <summary>The one GmodWorld of a wire world (created on first use): every engine layer host that runs translated Lua shares it.</summary>
	public static GmodWorld For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( InstanceKey, out var o ) ) return ((GmodWorld)o).Enter();
		var g = new GmodWorld( w );
		g.Register( "func_rotating", () => new FuncRotating() ); // the engine's func_rotating (ShimFuncRotating.cs)
		w.Globals[InstanceKey] = g;
		// autorun/wire_load.lua of the wiremod addon (the files translated so far): an autorun file, so it runs in every world, the CAP-only ones too
		lock ( WireLoadFileLevel ) WireLoad.Load(); // the constructor entered g
		return g;
	}
	static readonly object WireLoadFileLevel = new();
}
