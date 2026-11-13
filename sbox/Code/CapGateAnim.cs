using System;
using System.Linq;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Ring and chevron animation of the dialling gate. The simulation (StargateSim, the port of stargate_sg1 dialling.lua / ActivateRing /
/// RingTickSG1) owns the func_rotating motor and the chevron states and syncs the ring roll and the lit chevron mask; this shows them:
/// ActivateChevron is Fire("skin",1) on the chevron prop (the lit light texture, a material group) plus the NWBool chevron sprite and light.
/// Chevron 7 plays LockUnlock (1.03 s) / LockUnlockLong (1.43 s) when the simulation raises "sg_c7".
/// </summary>
public sealed partial class CapVisual
{
	/// <summary>ChevronColor of the SG1 gate (stargate_base ENT.ChevronColor = Color(200,65,0)); alpha 100 for the sprite.</summary>
	static readonly Color ChevronColor = new Color( 200 / 255f, 65 / 255f, 0f, 100 / 255f );
	[Sync] public int ChevMask { get; set; }
	[Sync] public int ChevTotal { get; set; } = 7;
	[Sync] public float RingAng { get; set; }
	[Sync] public float RingSpd { get; set; }

	float chev7Start = -10, chev7Len = 1.033f;
	SoundHandle ringSnd;
	readonly GameObject[] chevGlow = new GameObject[9];
	readonly bool[] chevSkin = new bool[9];

	void Chev7Anim( float delay, bool longAnim )
	{
		chev7Start = Time.Now + delay;
		chev7Len = longAnim ? 1.433f : 1.033f;
	}

	void RingSound( float pitch )
	{
		RingSoundStop();
		// Sounds.Slow = AlexALX/stargate/gate_roll_long.wav, level 94, started with the pitch of the ring speed (97 at 30 deg/s)
		ringSnd = CapSound.Play( "alexalx/stargate/gate_roll_long.wav", WorldPosition, 1f, pitch / 100f );
		if ( ringSnd.IsValid() ) { ringSnd.Parent = GameObject; ringSnd.FollowParent = true; }
	}

	void RingSoundStop()
	{
		if ( ringSnd.IsValid() ) ringSnd.Stop( 0.1f );
		ringSnd = default;
	}

	void RingChevronAnim()
	{
		if ( ringPart.IsValid() )
		{
			// the host syncs the roll of the ring motor; turn toward it by the shortest way
			ringAngle = MathX.LerpDegrees( ringAngle, RingAng, Math.Min( 1f, Time.Delta * 30f ) );
			ringPart.LocalRotation = Rotation.FromAxis( ringAxis, ringAngle );
		}

		var inRef = ringAxis.z > 0.9f ? Vector3.Forward : Vector3.Up;
		float inv = 1f / Math.Max( 0.0001f, WorldScale.x );
		float t = Time.Now - chev7Start;
		float dip = t >= 0 && t < chev7Len ? MathF.Sin( t / chev7Len * MathF.PI ) : 0;
		for ( int i = 1; i <= 9; i++ )
		{
			var part = chevParts[i - 1];
			if ( !part.IsValid() ) continue;
			bool lit = (ChevMask & (1 << (i - 1))) != 0;
			// Fire("skin",1): only the light texture changes (material group "skin1" of the chevron model)
			if ( lit != chevSkin[i - 1] )
			{
				chevSkin[i - 1] = lit;
				var mr = part.GetComponent<ModelRenderer>();
				if ( mr.IsValid() ) mr.MaterialGroup = lit ? "skin1" : "default";
			}
			// chevron 7 locks: sinks into the ring and comes back
			part.LocalPosition = -(Rotation.FromAxis( ringAxis, -i * 40 ) * inRef) * ((i == 7 ? dip : 0) * 8f * inv);
			var g = chevGlow[i - 1];
			if ( lit && !g.IsValid() )
			{
				// draw: render.DrawSprite(pos, 24, 24, Color(200,65,0,100)) with effects/multi_purpose_noz
				var sp = MakeSprite( ref g, "chevron light " + i, ChevronColor, true, true );
				sp.Size = new Vector2( Radius * 0.16f );
				g.LocalPosition = (Rotation.FromAxis( ringAxis, -i * 40 ) * inRef) * (Radius * 0.93f * inv);
				chevGlow[i - 1] = g;
				// dynamic light: DynamicLight(Color(200,65,0), Brightness 0.5, Size 150)
				var pl = g.AddComponent<PointLight>();
				pl.LightColor = new Color( 200 / 255f, 65 / 255f, 0f );
				pl.Radius = 150f * inv;
				pl.Attenuation = 1f;
			}
			if ( g.IsValid() ) g.Enabled = lit;
		}
	}
}
