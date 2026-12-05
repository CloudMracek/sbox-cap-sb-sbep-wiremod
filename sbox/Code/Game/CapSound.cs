using System.Collections.Generic;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// CAP sound paths ("stargate/chevron.mp3", as the Lua gives them). tools/assets/cap-sounds.sh copies the files to
/// Assets/capsounds/&lt;same path&gt;. The editor's asset compiler does not build raw wav / mp3 of the project (no vsnd_c is produced),
/// so the files are read from the mounted file system and decoded at run time (SoundFile.FromMp3 / FromWav), then played with
/// Sound.PlayFile. Paths without a copy go to Sound.Play as they are (an engine sound event).
/// </summary>
public static class CapSound
{
	static readonly Dictionary<string, SoundFile> cache = new();

	static string Rel( string source )
	{
		var rel = source.Replace( '\\', '/' ).TrimStart( '/' );
		if ( rel.StartsWith( "sound/" ) ) rel = rel.Substring( 6 );
		return rel;
	}

	/// <summary>The decoded file of a CAP sound, or null when no copy of it exists (or it does not decode).</summary>
	public static SoundFile Load( string source )
	{
		if ( string.IsNullOrEmpty( source ) ) return null;
		if ( cache.TryGetValue( source, out var hit ) ) return hit;
		SoundFile file = null;
		var rel = Rel( source );
		var path = "capsounds/" + rel;
		try
		{
			if ( FileSystem.Mounted.FileExists( path ) )
			{
				var data = FileSystem.Mounted.ReadAllBytes( path );
				var lower = rel.ToLowerInvariant();
				file = lower.EndsWith( ".mp3" ) ? SoundFile.FromMp3( path, data, false )
					: lower.EndsWith( ".ogg" ) ? SoundFile.FromOgg( path, data, null )
					: SoundFile.FromWav( path, data, false );
			}
		}
		catch ( System.Exception e ) { Log.Warning( $"CAP sound {source}: {e.Message}" ); }
		// only hits are kept: a file copied in while the game runs (tools/assets/cap-sounds.sh) is found on its next play
		if ( file is not null ) cache[source] = file;
		return file;
	}

	/// <summary>Starts a sound (a CAP file, else the engine path) at a position; null when it cannot be played.</summary>
	public static SoundHandle Start( string source, Vector3 pos )
	{
		if ( string.IsNullOrEmpty( source ) ) return null;
		SoundHandle h;
		if ( Load( source ) is { } f ) h = Sound.PlayFile( f, 1f, 1f, 0f, 0f );
		else h = Sound.Play( source, pos );
		if ( h is null || !h.IsValid() ) return null;
		h.Position = pos;
		return h;
	}

	/// <summary>Plays a CAP sound at a position; null when it is missing.</summary>
	public static SoundHandle Play( string source, Vector3 pos, float volume = 1f, float pitch = 1f )
	{
		var h = Start( source, pos );
		if ( h is null ) return null;
		h.Volume = volume;
		h.Pitch = pitch;
		return h;
	}
}
