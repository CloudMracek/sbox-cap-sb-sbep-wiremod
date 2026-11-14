using Wire.Gmod;

namespace Wire.Cap.Supergate;

/// <summary>
/// Glue of the translated Supergate: makes the gate on demand (the same ents.Create and SpawnFunction tail the Lua runs) and holds no gate logic.
/// </summary>
public sealed class SupergateHost
{
	const string Key = "cap.supergate.host";
	readonly GmodWorld gw;

	SupergateHost( WireWorld w ) { gw = SupergateClasses.Register( w ); }

	public static SupergateHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (SupergateHost)h;
		var host = new SupergateHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>The SpawnFunction of stargate_supergate with the position and the angles of the player (p:GetPos(), p:GetAngles()).</summary>
	public StargateSupergate Create( Vec3 pos, Ang ang, IGameEntity? backing = null )
	{
		gw.Enter();
		return StargateSupergate.SpawnFunctionAt( pos, ang, backing );
	}
}
