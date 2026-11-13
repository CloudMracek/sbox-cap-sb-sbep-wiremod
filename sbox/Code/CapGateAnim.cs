using System;
using System.Linq;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Ring and chevron animation of the dialling gate (stargate_sg1 ActivateRing / Chevron7Animation): the ring turns at 15 degrees per second
/// while a symbol is dialled, flips direction with every locked chevron and pauses while it locks; chevrons light in order, chevron 7 sinks
/// and rises (LockUnlock, 0.4 s). The ring stops on the angle of the dialled symbol.
/// </summary>
public sealed partial class CapVisual
{
	const float RingDegPerSec = 15f;
	const string SymbolOrder = "?0JKNTR3MBZX*H69IGPL#@QFS1E4AU85OCW72YVD";
	int animChevron;
	int ringDir = 1;
	float pauseUntil, chev7Start = -10;
	SoundHandle ringSnd;
	readonly GameObject[] chevGlow = new GameObject[9];

	void RingChevronAnim()
	{
		int total = Dialling.EndsWith( '#' ) ? Dialling.Length : Dialling.Length + 1;
		if ( total < 7 ) total = 7;
		bool locked = Open || (Active && Chevron >= total);
		if ( Chevron != animChevron )
		{
			if ( Chevron > animChevron )
			{
				ringDir = -ringDir;
				pauseUntil = Time.Now + 0.8f;
				if ( Chevron >= total ) chev7Start = Time.Now;
			}
			animChevron = Chevron;
		}
		if ( !Active && !Open ) { animChevron = 0; }

		// ring: turns while dialling by hand (no fast DHD dial: the DHD sets Busy off and Dialling grows at once), pauses on a lock
		bool spin = ringPart.IsValid() && Active && !Open && !Inbound && Time.Now >= pauseUntil && Chevron < total;
		if ( spin )
		{
			// the original stops the ring on the angle of the symbol being dialled (SymbolsLockGroup, 9 degrees per symbol)
			char next = Chevron < Dialling.Length ? Dialling[Chevron] : '#';
			int idx = SymbolOrder.IndexOf( char.ToUpperInvariant( next ) );
			float step = RingDegPerSec * Time.Delta;
			if ( idx >= 0 )
			{
				float delta = (((idx * 9f - ringAngle) * ringDir) % 360f + 360f) % 360f;
				step = Math.Min( step, delta );
			}
			ringAngle += ringDir * step;
		}
		if ( ringPart.IsValid() ) ringPart.LocalRotation = Rotation.FromAxis( ringAxis, ringAngle );
		if ( spin && !ringSnd.IsValid() )
		{
			ringSnd = CapSound.Play( "stargate/stargate/ring_usual_start.wav", WorldPosition, 0.6f, 0.95f );
			if ( ringSnd.IsValid() ) { ringSnd.Parent = GameObject; ringSnd.FollowParent = true; }
		}
		else if ( !spin && ringSnd.IsValid() ) { ringSnd.Stop( 0.1f ); ringSnd = default; }

		var inRef = ringAxis.z > 0.9f ? Vector3.Forward : Vector3.Up;
		float inv = 1f / Math.Max( 0.0001f, WorldScale.x );
		for ( int i = 1; i <= 9; i++ )
		{
			var part = chevParts[i - 1];
			if ( !part.IsValid() ) continue;
			bool lit = locked ? i <= Math.Max( 7, total ) && (i <= 7 || i <= total) : Active && i < 7 && i <= Chevron;
			if ( !locked && Active && i == 7 && Chevron >= total ) lit = true;
			var mr = part.GetComponent<ModelRenderer>();
			if ( mr.IsValid() ) mr.Tint = lit ? new Color( 1f, 0.65f, 0.3f ) : Color.White;
			// chevron 7 locks: sinks into the ring and comes back
			float t = Time.Now - chev7Start;
			float dip = i == 7 && t >= 0 && t < 0.8f ? MathF.Sin( t / 0.8f * MathF.PI ) : 0;
			part.LocalPosition = -(Rotation.FromAxis( ringAxis, -i * 40 ) * inRef) * (dip * 8f * inv);
			var g = chevGlow[i - 1];
			if ( lit && !g.IsValid() )
			{
				var sp = MakeSprite( ref g, "chevron light " + i, new Color( 1f, 0.55f, 0.2f, 0.9f ), true, true );
				sp.Size = new Vector2( Radius * 0.12f );
				g.LocalPosition = (Rotation.FromAxis( ringAxis, -i * 40 ) * inRef) * (Radius * 0.93f * inv);
				chevGlow[i - 1] = g;
			}
			if ( g.IsValid() ) g.Enabled = lit;
		}
	}
}
