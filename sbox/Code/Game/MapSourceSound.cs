using System.Collections.Generic;
using Sandbox;
using Wire.Gmod;
using Wire.Source;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// The engine sound calls of the Wire.Source classes (CBaseEntity::EmitSound, UTIL_EmitAmbientSound, StopSound): one channel per entity and
/// CHAN_*, as the engine's channel list keys them. A wave name is read from the gmod mount (sound/&lt;name&gt;).
/// GAP: a soundscript name ("Doors.FullOpen1") is not resolved: S&amp;box has no game_sounds manifest of GMod, so it goes to Sound.Play as it is.
/// GAP: S&amp;box has no dB SPL attenuation: the sound level goes to SoundHandle.Decibels as SboxSound does.
/// </summary>
public static class MapSourceSound
{
	static readonly Dictionary<(Entity, int), SoundHandle> channels = new();
	static readonly Dictionary<string, SoundFile> files = new();

	/// <summary>The wave of a sound name on the gmod mount, or null (a soundscript name, or a file the mount does not have).</summary>
	public static SoundFile File( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return null;
		if ( files.TryGetValue( name, out var hit ) ) return hit;
		var rel = name.Replace( '\\', '/' ).TrimStart( '*', '#', '@', '<', '>', '^', ')', '(', '}', '$', '!', '?', '&', '~', '`', '+', '%' ).TrimStart( '/' );
		SoundFile f = null;
		if ( rel.Contains( '.' ) && (rel.EndsWith( ".wav" ) || rel.EndsWith( ".mp3" )) )
		{
			f = SoundFile.Load( $"mount://gmod/sound/{rel}.vsnd" );
			if ( f == null || !f.IsValid() ) f = CapSound.Load( rel );
		}
		files[name] = f;
		return f;
	}

	/// <summary>CBaseEntity::GetSoundDuration: the wave's length, 0 when it cannot be read.</summary>
	public static float Duration( string name )
	{
		// a mount wave that has not loaded yet throws ("VSound_t was null when calling Duration")
		try { return File( name ) is { } f && f.IsValid() ? f.Duration : 0f; }
		catch ( System.NullReferenceException ) { return 0f; }
	}

	public static void Emit( CBaseEntity e, EmitSound_t ep )
	{
		var key = ((Entity)e, ep.m_nChannel);
		channels.TryGetValue( key, out var h );
		if ( (ep.m_nFlags & EmitSound_t.SND_STOP) != 0 )
		{
			if ( h.IsValid() ) h.Stop( 0 );
			channels.Remove( key );
			return;
		}
		if ( (ep.m_nFlags & (EmitSound_t.SND_CHANGE_VOL | EmitSound_t.SND_CHANGE_PITCH)) != 0 )
		{
			if ( !h.IsValid() ) return;
			if ( (ep.m_nFlags & EmitSound_t.SND_CHANGE_VOL) != 0 ) h.Volume = ep.m_flVolume;
			if ( (ep.m_nFlags & EmitSound_t.SND_CHANGE_PITCH) != 0 ) h.Pitch = ep.m_nPitch / 100f;
			return;
		}
		// a new sound on a channel replaces the one playing on it (CHAN_AUTO picks a free channel)
		if ( ep.m_nChannel != EmitSound_t.CHAN_AUTO && h.IsValid() ) h.Stop( 0 );
		var pos = ToS( ep.m_pOrigin ?? e.GetAbsOrigin() );
		var file = File( ep.m_pSoundName );
		var n = file != null ? Sound.PlayFile( file, 1f, 1f, 0f, 0f ) : Sound.Play( ep.m_pSoundName, pos );
		if ( n is null || !n.IsValid() ) return;
		n.Position = pos;
		n.Volume = ep.m_flVolume;
		n.Pitch = ep.m_nPitch / 100f;
		if ( ep.m_SoundLevel > 0 ) n.Decibels = ep.m_SoundLevel;
		if ( ep.m_pOrigin == null && e.Backing is SboxEntity se && se.Go.IsValid() ) { n.Parent = se.Go; n.FollowParent = true; }
		if ( ep.m_nChannel != EmitSound_t.CHAN_AUTO ) channels[key] = n;
	}
}
