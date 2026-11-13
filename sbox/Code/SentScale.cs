using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Sets the uniform scale of a spawn menu prefab (.sent entity) when it is created: the spawner places the clone with the
/// scale of the surface transform (1), which would drop the scale the prefab is authored with (the dev shapes that stand in
/// for models that are not converted, as WireSpawn.Device scales them). Listed first so it runs before the physics body is made.
/// </summary>
public sealed class SentScale : Component
{
	[Property] public float Scale { get; set; } = 1f;

	protected override void OnAwake()
	{
		if ( Scale > 0 ) WorldScale = Scale;
	}
}
