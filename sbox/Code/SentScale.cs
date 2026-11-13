using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Fixes up a spawn menu prefab (.sent entity) when it is created, before the physics body is made:
/// - the uniform scale it is authored with (the spawner places the clone with the surface scale of 1, which would drop the scale of
///   the dev shapes that stand in for models that are not converted, as WireSpawn.Device scales them);
/// - the orientation: the stock entity spawner adds a 90 degree yaw when the model is longer along X than Y, which GMod does not do.
///   It is taken back, and the entity is turned to face the player like GMod's spawn (yaw + 180) unless Face is off;
/// - a collider: a model collider whose model has no physics would let the entity fall through the floor, a box of its bounds replaces it.
/// Listed first in the prefab so it runs before the physics body is made.
/// </summary>
public sealed class SentScale : Component
{
	[Property] public float Scale { get; set; } = 1f;
	/// <summary>Turn the entity to face the player (GMod spawns entities with yaw + 180).</summary>
	[Property] public bool Face { get; set; } = true;

	protected override void OnAwake()
	{
		if ( Scale > 0 && System.MathF.Abs( Scale - 1 ) > 1e-4f ) WorldScale = Scale;

		var mr = GetComponent<ModelRenderer>();
		var b = mr?.Model?.Bounds ?? default;
		float yaw = (Face ? 180f : 0f) - (b.Size.x > b.Size.y ? 90f : 0f);
		if ( yaw != 0 ) WorldRotation *= Rotation.FromYaw( yaw );

		var mc = GetComponent<ModelCollider>();
		if ( mc.IsValid() && (mc.Model == null || mc.Model.IsError || (mc.Model.Physics?.Parts?.Count ?? 0) == 0) )
		{
			mc.Enabled = false;
			var mb = mc.Model != null && !mc.Model.IsError ? mc.Model.Bounds : b;
			var box = GameObject.AddComponent<BoxCollider>();
			box.Scale = Vector3.Max( mb.Size, new Vector3( 2 ) );
			box.Center = mb.Center;
		}
	}
}
