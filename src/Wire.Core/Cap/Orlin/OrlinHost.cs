using Wire.Gmod;

namespace Wire.Cap.Orlin;

/// <summary>
/// Glue of the translated Orlin gate: makes the gate on demand (the same ents.Create and SpawnFunction tail the Lua runs) and holds no gate logic.
/// </summary>
public sealed class OrlinHost
{
	const string Key = "cap.orlin.host";
	readonly GmodWorld gw;

	OrlinHost( WireWorld w ) { gw = OrlinClasses.Register( w ); }

	public static OrlinHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (OrlinHost)h;
		var host = new OrlinHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>The SpawnFunction of stargate_orlin from the trace on: the ramp, the gate on it, welded.</summary>
	public StargateOrlin Create( Vec3 pos, Ang ang, IGameEntity? backing = null )
	{
		gw.Enter();
		return StargateOrlin.SpawnFunctionAt( pos, ang, backing );
	}
}
