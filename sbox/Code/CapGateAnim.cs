using System;
using System.Linq;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Ring roll sound of the dialling gate. The chevrons, the ring and their lights are the translated Lua entities (GateClient, drawn by GateClientSystem,
/// which also plays the chevron sequences of Fire("SetAnimation") on the skinned chevron.mdl).
/// </summary>
public sealed partial class CapVisual
{

	SoundHandle ringSnd;

	void RingSound( float pitch )
	{
		RingSoundStop();
		// Sounds.Slow = AlexALX/stargate/gate_roll_long.wav, level 94, started with the pitch of the ring speed (97 at 30 deg/s)
		ringSnd = CapSound.Play( "alexalx/stargate/gate_roll_long.wav", WorldPosition, 1f, pitch / 100f );
		if ( ringSnd.IsValid() ) { ringSnd.Parent = GameObject; ringSnd.FollowParent = true; }
	}

	/// <summary>Ring Speed Mode while the ring turns: SoundPlayer:ChangePitch.</summary>
	void RingSoundPitch( float pitch ) { if ( ringSnd.IsValid() ) ringSnd.Pitch = pitch / 100f; }

	void RingSoundStop()
	{
		if ( ringSnd.IsValid() ) ringSnd.Stop( 0.1f );
		ringSnd = default;
	}
}
