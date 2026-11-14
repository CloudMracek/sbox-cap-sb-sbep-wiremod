using System;

namespace Wire.Gmod;

/// <summary>CSoundPatch of CreateSound(ent, path): a sound that follows an entity, played in a loop until stopped.</summary>
public sealed class CSoundPatch
{
	public readonly Entity Ent;
	public readonly string Path;
	public bool Playing { get; private set; }
	public double Pitch = 100, Volume = 1;
	internal CSoundPatch( Entity e, string path ) { Ent = e; Path = path; }
	public void Play() { Playing = true; Ent.World.RaiseSoundPatch( this, "play" ); }
	public void Stop() { Playing = false; Ent.World.RaiseSoundPatch( this, "stop" ); }
	/// <summary>CSoundPatch:PlayEx(volume, pitch).</summary>
	public void PlayEx( double volume, double pitch ) { Volume = volume; Pitch = pitch; Play(); }
	/// <summary>CSoundPatch:SetSoundLevel(level).</summary>
	public double SoundLevel = 75;
	public void SetSoundLevel( double level ) { SoundLevel = level; Ent.World.RaiseSoundPatch( this, "level" ); }
	public void ChangePitch( double pitch, double delta = 0 ) { Pitch = pitch; Ent.World.RaiseSoundPatch( this, "pitch" ); }
	public void ChangeVolume( double volume, double delta = 0 ) { Volume = volume; Ent.World.RaiseSoundPatch( this, "volume" ); }
	/// <summary>CSoundPatch:FadeOut(seconds): the sound fades out and stops. GAP: the patch reports the action "fadeout"; the engine layer fades the loop.</summary>
	public void FadeOut( double seconds ) { Playing = false; Ent.World.RaiseSoundPatch( this, "fadeout" ); }
	public bool IsPlaying() => Playing;
}

public sealed partial class GmodWorld
{
	/// <summary>CSoundPatch:Play / Stop / ChangePitch / ChangeVolume: (patch, action). The engine layer plays the looping sound on the entity.</summary>
	public event Action<CSoundPatch, string>? OnSoundPatch;
	internal void RaiseSoundPatch( CSoundPatch p, string action ) => OnSoundPatch?.Invoke( p, action );
}

public static partial class Gmod
{
	/// <summary>CreateSound(ent, path): the patch; GMod answers nil for an invalid entity.</summary>
	public static CSoundPatch? CreateSound( Entity ent, string path ) => ent != null && ent.IsValid() ? new CSoundPatch( ent, path ) : null;
	/// <summary>Sound(path): precaches the sound and answers its path.</summary>
	public static string Sound( string path ) => path;
}
