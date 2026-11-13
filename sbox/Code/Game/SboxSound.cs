using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// A CSoundPatch over a SoundHandle following the entity. S&amp;box has no DSP presets or sound levels in dB-SPL terms:
/// the DSP index is only remembered, and the sound level maps to the handle's Decibels. Stop and Play create a new
/// handle (a stopped handle cannot restart).
/// </summary>
class SboxSound : IGameSound
{
	readonly GameObject go;
	readonly string path;
	SoundHandle handle;
	double volume = 1, pitch = 100, dsp, level = 75;

	public SboxSound( GameObject go, string path )
	{
		this.go = go;
		this.path = path;
	}

	public void Play()
	{
		if ( handle.IsValid() && handle.IsPlaying ) return;
		if ( !go.IsValid() ) return;
		handle = Sound.Play( CapSound.Resolve( path ), go.WorldPosition );
		if ( !handle.IsValid() ) return;
		handle.Parent = go;
		handle.FollowParent = true;
		handle.Volume = (float)volume;
		handle.Pitch = (float)(pitch / 100);
		handle.Decibels = (float)level;
	}

	public void Stop()
	{
		if ( handle.IsValid() ) handle.Stop( 0 );
		handle = null;
	}

	public void FadeOut( double seconds )
	{
		if ( handle.IsValid() ) handle.Stop( (float)seconds );
	}

	/// <summary>Approximate: the change is immediate, the fade time is ignored.</summary>
	public void ChangeVolume( double v, double fade )
	{
		volume = v;
		if ( handle.IsValid() ) handle.Volume = (float)v;
	}

	/// <summary>Approximate: GMod's pitch is a percentage (100 = normal); the change is immediate.</summary>
	public void ChangePitch( double p, double fade )
	{
		pitch = p;
		if ( handle.IsValid() ) handle.Pitch = (float)(p / 100);
	}

	public void SetDSP( double d ) => dsp = d;
	public double GetDSP() => dsp;
	public void SetSoundLevel( double l ) => level = l;
	public double GetSoundLevel() => level;
	public double GetPitch() => pitch;
	public double GetVolume() => volume;
	public bool IsPlaying() => handle.IsValid() && handle.IsPlaying;
}
