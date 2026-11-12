using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Owns the scene's <see cref="WireWorld"/> and drives its clock from the fixed update, host only.
/// Gates and devices live in the world; their GameObjects only carry a <see cref="WireEntity"/>.
/// </summary>
public sealed class WireSystem : GameObjectSystem<WireSystem>
{
	public WireWorld World { get; } = new();

	public WireSystem( Scene scene ) : base( scene )
	{
		World.Log = m => Log.Info( $"[wire] {m}" );
		World.OnError = ( n, m ) => Log.Warning( $"[wire] {n}: {m}" );
		// Entity, ranger, find and server gates see the scene through this (host only, like the gates).
		World.Game = new SboxGameWorld( scene );
		Listen( Stage.StartFixedUpdate, 20, Tick, "WireTick" );
	}

	void Tick()
	{
		if ( !Networking.IsHost ) return;
		World.TickInterval = Time.Delta;
		World.Tick();
	}
}
