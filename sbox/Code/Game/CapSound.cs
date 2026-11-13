using System.Collections.Generic;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// CAP sound paths ("stargate/chevron.mp3", as the Lua gives them) to the S&amp;box asset: tools/assets/cap-sounds.sh copies the files
/// to Assets/capsounds/&lt;same path&gt;, which the asset system compiles to .vsnd. Paths without a copy resolve to themselves.
/// </summary>
public static class CapSound
{
	static readonly Dictionary<string, string> cache = new();

	public static string Resolve( string source )
	{
		if ( string.IsNullOrEmpty( source ) ) return source;
		if ( cache.TryGetValue( source, out var hit ) ) return hit;
		var rel = source.Replace( '\\', '/' ).TrimStart( '/' );
		if ( rel.StartsWith( "sound/" ) ) rel = rel.Substring( 6 );
		var dot = rel.LastIndexOf( '.' );
		var stem = dot > 0 ? rel.Substring( 0, dot ) : rel;
		string found = source;
		foreach ( var cand in new[] { "capsounds/" + stem + ".vsnd", "capsounds/" + rel, "capsounds/" + stem + ".wav", "capsounds/" + stem + ".mp3" } )
			if ( SoundFile.Load( cand ) is { IsValidForPlayback: true } ) { found = cand; break; }
		// Not found yet (assets still compiling): do not cache, ask again next time.
		if ( found != source ) cache[source] = found;
		return found;
	}

	/// <summary>Plays a CAP sound at a position; null when the asset is missing.</summary>
	public static SoundHandle Play( string source, Vector3 pos, float volume = 1f, float pitch = 1f )
	{
		var path = Resolve( source );
		if ( path == source ) return null;
		var h = Sound.Play( path, pos );
		if ( h is null || !h.IsValid() ) return null;
		h.Volume = volume;
		h.Pitch = pitch;
		return h;
	}
}
