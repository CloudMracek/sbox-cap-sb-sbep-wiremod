namespace Wire;

/// <summary>A GMod CSoundPatch (CreateSound(ent, path, filter)): a sound attached to an entity, heard by everyone.</summary>
public interface IGameSound
{
	/// <summary>CSoundPatch:Play().</summary>
	void Play();
	/// <summary>CSoundPatch:Stop().</summary>
	void Stop();
	/// <summary>CSoundPatch:FadeOut(seconds).</summary>
	void FadeOut( double seconds );
	/// <summary>CSoundPatch:ChangeVolume(volume 0..1, fadeSeconds).</summary>
	void ChangeVolume( double volume, double fade );
	/// <summary>CSoundPatch:ChangePitch(pitch 0..255, fadeSeconds).</summary>
	void ChangePitch( double pitch, double fade );
	/// <summary>CSoundPatch:SetDSP(dsp).</summary>
	void SetDSP( double dsp );
	/// <summary>CSoundPatch:GetDSP().</summary>
	double GetDSP();
	/// <summary>CSoundPatch:SetSoundLevel(level).</summary>
	void SetSoundLevel( double level );
	/// <summary>CSoundPatch:GetSoundLevel().</summary>
	double GetSoundLevel();
	/// <summary>CSoundPatch:GetPitch().</summary>
	double GetPitch();
	/// <summary>CSoundPatch:GetVolume().</summary>
	double GetVolume();
	/// <summary>CSoundPatch:IsPlaying().</summary>
	bool IsPlaying();
}
