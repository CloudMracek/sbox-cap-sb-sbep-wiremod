using System;
using System.Linq;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Ring and chevron animation of the dialling gate. The chevrons, the ring and their lights are the translated Lua entities (GateClient, drawn by GateClientSystem). What stays here is the ring roll sound
/// and the bone curve of the chevron sequences LockUnlock (1.03 s) / LockUnlockLong (1.43 s) for Fire("SetAnimation") (GateClientSystem plays it).
/// </summary>
public sealed partial class CapVisual
{

	SoundHandle ringSnd;

	// chevron.mdl sequences @LockUnlock (31 frames) and @LockUnlockLong (43 frames), 30 fps: the Z travel of bone ChevLight04 normalised to its 2.4962 unit maximum
	static readonly float[] CurveShort = { 0.000f, 0.100f, 0.202f, 0.305f, 0.408f, 0.512f, 0.613f, 0.714f, 0.812f, 0.908f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 0.908f, 0.812f, 0.714f, 0.613f, 0.512f, 0.408f, 0.305f, 0.202f, 0.100f, 0.000f };
	static readonly float[] CurveLong = { 0.000f, 0.000f, 0.083f, 0.167f, 0.254f, 0.338f, 0.424f, 0.510f, 0.595f, 0.678f, 0.761f, 0.843f, 0.923f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 1.000f, 0.915f, 0.829f, 0.740f, 0.649f, 0.557f, 0.463f, 0.371f, 0.277f, 0.183f, 0.091f, 0.000f, 0.000f, 0.000f, 0.000f, 0.000f, 0.000f, 0.000f };

	internal static float Chev7Curve( float t, bool longAnim )
	{
		var c = longAnim ? CurveLong : CurveShort;
		float f = Math.Clamp( t * 30f, 0, c.Length - 1 );
		int i = (int)f;
		return i >= c.Length - 1 ? c[^1] : MathX.Lerp( c[i], c[i + 1], f - i );
	}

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
