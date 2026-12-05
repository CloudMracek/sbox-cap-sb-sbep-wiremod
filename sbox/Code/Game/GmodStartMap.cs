using System.Linq;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// The map a GMod server starts on (srcds +map, the map picked in the start game menu, which the menu remembers): Play in the editor always
/// starts facepunch.sandbox's scenes/sandbox.scene with its DefaultMap and ignores the addon's scene, so once that scene runs this switches it
/// to the GMod map in <see cref="StartMap"/> with <see cref="GmodMap.ChangeLevel"/>, as typing gmod_map &lt;map&gt; would. Empty = stay on the
/// s&amp;box map. Host only, once per scene, only in a scene with a launch MapInstance (sandbox.scene) and no GmodMap of its own.
/// </summary>
public sealed class GmodStartMap : GameObjectSystem<GmodStartMap>
{
	/// <summary>gmod_startmap: the GMod map Play starts on (maps/&lt;map&gt;.ents), saved between sessions; "" keeps the s&amp;box map.</summary>
	[ConVar( "gmod_startmap", ConVarFlags.Saved | ConVarFlags.Server, Help = "GMod map Play starts on (maps/<map>.ents); empty keeps the s&box map" )]
	public static string StartMap { get; set; } = "sb_caexian";

	bool done;

	public GmodStartMap( Scene scene ) : base( scene ) { Listen( Stage.StartUpdate, 0, Check, "GmodStartMap" ); }

	void Check()
	{
		if ( done || !Game.IsPlaying || !Networking.IsHost || Scene.IsEditor ) return;
		done = true;
		if ( string.IsNullOrWhiteSpace( StartMap ) ) return;
		if ( !Scene.GetAllComponents<MapInstance>().Any( m => m.UseMapFromLaunch ) || Scene.GetAllComponents<GmodMap>().Any() ) return;
		Log.Info( $"gmod_startmap {StartMap}: changelevel" );
		GmodMap.ChangeLevel( StartMap.Trim() );
	}
}
