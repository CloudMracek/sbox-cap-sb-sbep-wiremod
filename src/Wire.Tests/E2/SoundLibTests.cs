using System.Collections.Generic;
using System.Linq;
using Wire.E2;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/sound.lua. Bob owns the chip and prop P (21); F (22) is Eve's. The chip's entity is index 100; fake sounds record
/// every call. The chip code runs on Q (1 first, then 2 after the optional time step); the result is S.
/// </summary>
public class SoundLibTests
{
	const string Play = "soundPlay(1, 0, \"a.wav\") ";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "void soundPlay( index, duration, string path )", "soundPlay(1, 0, \"a.wav\") S = \"\" + soundPlaying(1)", "1" },
		{ "void soundPlay( index, duration, string path )", "soundPlay(1.9, 0, \"a.wav\") S = \"\" + soundPlaying(1)", "1" },
		{ "void entity:soundPlay( index, duration, string path)", "P:soundPlay(2, 0, \"a.wav\") S = \"\" + soundPlaying(2)", "1" },
		{ "void entity:soundPlay( index, duration, string path)", "!F:soundPlay(2, 0, \"a.wav\")", "error: You do not own this entity!" },
		{ "void entity:soundPlay( index, duration, string path)", "!noentity():soundPlay(2, 0, \"a.wav\")", "error: Invalid entity!" },
		{ "void soundPlay( index, duration, string path, fade )", "soundPlay(1, 0, \"a.wav\", 0) S = \"\" + soundPlaying(1)", "1" },
		{ "void entity:soundPlay( index, duration, string path, fade )", "P:soundPlay(3, 0, \"a.wav\", 0) S = \"\" + soundPlaying(3)", "1" },
		{ "void entity:soundPlay( index, duration, string path, fade )", "!F:soundPlay(3, 0, \"a.wav\", 0)", "error: You do not own this entity!" },
		{ "void soundPlay( string index, duration, string path ) = e2function void soundPlay( index, duration, string path )", "soundPlay(\"k\", 0, \"a.wav\") S = \"\" + soundPlaying(\"k\") + soundPlaying(1)", "10" },
		{ "void entity:soundPlay( string index, duration, string path ) = e2function void entity:soundPlay( index, duration, string path )", "P:soundPlay(\"k\", 0, \"a.wav\") S = \"\" + soundPlaying(\"k\")", "1" },
		{ "void soundPlay( string index, duration, string path, fade ) = e2function void soundPlay( index, duration, string path, fade )", "soundPlay(\"k\", 0, \"a.wav\", 0) S = \"\" + soundPlaying(\"k\")", "1" },
		{ "void entity:soundPlay( string index, duration, string path, fade ) = e2function void entity:soundPlay( index, duration, string path, fade )", "P:soundPlay(\"k\", 0, \"a.wav\", 0) S = \"\" + soundPlaying(\"k\")", "1" },
		{ "void soundStop( index )", Play + "soundStop(1) S = \"\" + soundPlaying(1)", "0" },
		{ "void soundStop( index )", "soundStop(7) S = \"ok\"", "ok" },
		{ "void soundStop( index, fadetime )", Play + "soundStop(1, 2) S = \"\" + soundPlaying(1)", "1" },
		{ "void soundStop( index, fadetime )", Play + "soundStop(1, 0) S = \"\" + soundPlaying(1)", "0" },
		{ "void soundStop( string index ) = e2function void soundStop( index )", "soundPlay(\"k\", 0, \"a.wav\") soundStop(\"k\") S = \"\" + soundPlaying(\"k\")", "0" },
		{ "void soundStop( string index, fadetime ) = e2function void soundStop( index, fadetime )", "soundPlay(\"k\", 0, \"a.wav\") soundStop(\"k\", -2) S = \"\" + soundPlaying(\"k\")", "1" },
		{ "void soundVolume( index, volume )", Play + "soundVolume(1, 0.5) S = \"\" + soundVolume(1)", "0.5" },
		{ "void soundVolume( index, volume )", Play + "soundVolume(1, 3) S = \"\" + soundVolume(1)", "1" },
		{ "void soundVolume( index, volume )", "!soundVolume(9, 1)", "error: Invalid sound: 9" },
		{ "void soundVolume( index, volume, fadetime )", Play + "soundVolume(1, -1, 4) S = \"\" + soundVolume(1)", "0" },
		{ "void soundVolume( string index, volume ) = e2function void soundVolume( index, volume )", "soundPlay(\"k\", 0, \"a.wav\") soundVolume(\"k\", 0.25) S = \"\" + soundVolume(\"k\")", "0.25" },
		{ "void soundVolume( string index, volume ) = e2function void soundVolume( index, volume )", "!soundVolume(\"zz\", 1)", "error: Invalid sound: zz" },
		{ "void soundVolume( string index, volume, fadetime ) = e2function void soundVolume( index, volume, fadetime )", "soundPlay(\"k\", 0, \"a.wav\") soundVolume(\"k\", 0.75, 1) S = \"\" + soundVolume(\"k\")", "0.75" },
		{ "void soundPitch( index, pitch )", Play + "soundPitch(1, 300) S = \"\" + soundPitch(1)", "255" },
		{ "void soundPitch( index, pitch, fadetime )", Play + "soundPitch(1, -5, 2) S = \"\" + soundPitch(1)", "0" },
		{ "void soundPitch( string index, pitch ) = e2function void soundPitch( index, pitch )", "soundPlay(\"k\", 0, \"a.wav\") soundPitch(\"k\", 50) S = \"\" + soundPitch(\"k\")", "50" },
		{ "void soundPitch( string index, pitch, fadetime ) = e2function void soundPitch( index, pitch, fadetime )", "soundPlay(\"k\", 0, \"a.wav\") soundPitch(\"k\", 150, 1) S = \"\" + soundPitch(\"k\")", "150" },
		{ "void soundPurge()", "soundPlay(1, 0, \"a.wav\") soundPlay(\"k\", 0, \"b.wav\") soundPurge() S = \"\" + soundPlaying(1) + soundPlaying(\"k\")", "00" },
		{ "number soundDuration(string sound)", "S = \"\" + soundDuration(\"known\") + \",\" + soundDuration(\"other\")", "2.5,0" },
		{ "void soundDSP( index, dsp )", Play + "soundDSP(1, 50) S = \"\" + soundDSP(1) + soundPlaying(1)", "341" },
		{ "void soundDSP( index, dsp )", "soundDSP(4, 5) S = \"ok\"", "ok" },
		{ "void soundDSP( string index, dsp ) = e2function void soundDSP( index, dsp )", "soundPlay(\"k\", 0, \"a.wav\") soundDSP(\"k\", -3) S = \"\" + soundDSP(\"k\")", "0" },
		{ "void soundLevel( index, level )", Play + "soundLevel(1, 300) S = \"\" + soundLevel(1) + \",\" + soundPlaying(1)", "100,1" },
		{ "void soundLevel( index, level )", Play + "soundLevel(1, 0) S = \"\" + soundLevel(1)", "100" },
		{ "void soundLevel( string index, level ) = e2function void soundLevel( index, level )", "soundPlay(\"k\", 0, \"a.wav\") soundLevel(\"k\", 60) S = \"\" + soundLevel(\"k\")", "60" },
		{ "number soundDSP( index )", "S = \"\" + soundDSP(1)", "0" },
		{ "number soundDSP( string index ) = e2function number soundDSP( index )", "S = \"\" + soundDSP(\"nope\")", "0" },
		{ "number soundLevel( index )", "S = \"\" + soundLevel(1) + soundLevel(\"k\")", "00" },
		{ "number soundLevel( index )", Play + "S = \"\" + soundLevel(1)", "75" },
		{ "number soundLevel( string index ) = e2function number soundLevel( index )", "soundPlay(\"k\", 0, \"a.wav\") S = \"\" + soundLevel(\"k\")", "75" },
		{ "number soundPitch( index )", "S = \"\" + soundPitch(1)", "0" },
		{ "number soundPitch( index )", Play + "S = \"\" + soundPitch(1)", "100" },
		{ "number soundPitch( string index ) = e2function number soundPitch( index )", "soundPlay(\"k\", 0, \"a.wav\") S = \"\" + soundPitch(\"k\")", "100" },
		{ "number soundVolume( index )", "S = \"\" + soundVolume(1)", "0" },
		{ "number soundVolume( index )", Play + "S = \"\" + soundVolume(1)", "1" },
		{ "number soundVolume( string index ) = e2function number soundVolume( index )", "soundPlay(\"k\", 0, \"a.wav\") S = \"\" + soundVolume(\"k\")", "1" },
		{ "number soundPlaying( index )", "S = \"\" + soundPlaying(1)", "0" },
		{ "number soundPlaying( string index ) = e2function number soundPlaying( index )", "S = \"\" + soundPlaying(\"k\")", "0" },
		{ "void entity:emitSound(string soundName, number soundLevel, number pitchPercent, number volume)", "P:emitSound(\"x.wav\", 80, 120, 0.5) S = \"ok\"", "ok" },
		{ "void entity:emitSound(string soundName, number soundLevel, number pitchPercent)", "P:emitSound(\"x.wav\", 80, 120) S = \"ok\"", "ok" },
		{ "void entity:emitSound(string soundName, number soundLevel)", "P:emitSound(\"x.wav\", 80) S = \"ok\"", "ok" },
		{ "void entity:emitSound(string soundName)", "P:emitSound(\"x.wav\") S = \"ok\"", "ok" },
		{ "void entity:emitSound(string soundName)", "!F:emitSound(\"x.wav\")", "error: You do not own this entity!" },
		{ "void entity:emitSound(string soundName)", "!noentity():emitSound(\"x.wav\")", "error: Invalid entity!" },
		{ "void entity:emitSoundStop(string soundName)", "P:emitSoundStop(\"x.wav\") S = \"ok\"", "ok" },
		{ "void entity:emitSoundStop(string soundName)", "!F:emitSoundStop(\"x.wav\")", "error: You do not own this entity!" },
		{ "void entity:emitSoundStop(string soundName)", "!noentity():emitSoundStop(\"x.wav\")", "error: Invalid entity!" },
	};

	static (GameScene Sc, string Result) Go( string code, double step = 0 )
	{
		var sc = new GameScene();
		string r = sc.Run( code.StartsWith( "!" ) ? "!" + Branch( code.Substring( 1 ) ) : Branch( code ), step == 0 ? null : () =>
		{
			sc.Wire.SetTime( sc.Wire.CurTime + step );
			sc.Wire.Timers.Run();
			WireLib.TriggerInput( sc.Chip, "Q", 2.0 );
		} );
		return (sc, r);
	}

	/// <summary>Code running on Q == 1; a second trigger (Q == 2) only reads the state back.</summary>
	static string Branch( string code ) => code.Contains( "@@" )
		? "if (Q == 1) {" + code.Substring( 0, code.IndexOf( "@@" ) ) + "} else {" + code.Substring( code.IndexOf( "@@" ) + 2 ) + "}"
		: code;

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( code ).Result );
	}

	[Fact]
	public void PlayCreatesAnAttachedSoundAndAsksForPermission()
	{
		var (sc, _) = Go( "soundPlay(1, 0, \"bad.wav\") soundPlay(2, 0, \"a~b.wav\") P:soundPlay(3, 0, \"c.wav\") S = \"ok\"" );
		Assert.Equal( new[] { "a!b.wav", "c.wav" }, sc.World.Sounds.Select( x => x.Path ) );
		Assert.Equal( new[] { 100, 21 }, sc.World.Sounds.Select( x => x.Entity.EntIndex ) );
		Assert.Equal( new[] { "play" }, sc.World.Sounds[0].Log );
		Assert.Equal( new[] { "bad.wav", "a~b.wav", "c.wav" }, sc.World.SoundPaths );
	}

	[Fact]
	public void ReplayingAnIndexStopsTheOldSound()
	{
		var (sc, r) = Go( "soundPlay(1, 0, \"a.wav\") soundPlay(1.5, 0, \"b.wav\") S = \"\" + soundPlaying(1)" );
		Assert.Equal( "1", r );
		Assert.Equal( new[] { "play", "stop" }, sc.World.Sounds[0].Log );
		Assert.Equal( new[] { "play" }, sc.World.Sounds[1].Log );
	}

	[Fact]
	public void TheBurstLimitRefusesTheNinthSoundUntilTheTimerRefills()
	{
		var (sc, r) = Go( "for (I = 1, 9) { soundPlay(I, 0, \"a.wav\") } S = \"\" + soundPlaying(8) + soundPlaying(9)" );
		Assert.Equal( "10", r );
		Assert.Equal( 8, sc.World.Sounds.Count );
	}

	[Fact]
	public void BurstTokenIsRestoredByTheTimer()
	{
		var sc = new GameScene();
		sc.Run( "if (Q == 1) { for (I = 1, 9) { soundPlay(I, 0, \"a.wav\") } } else { soundPlay(9, 0, \"a.wav\") }", () =>
		{
			sc.Wire.SetTime( sc.Wire.CurTime + 0.2 ); sc.Wire.Timers.Run();
			WireLib.TriggerInput( sc.Chip, "Q", 2.0 );
		} );
		Assert.Equal( 9, sc.World.Sounds.Count );
	}

	[Fact]
	public void TheDurationTimerFadesAndStops()
	{
		var (sc, r) = Go( "soundPlay(1, 2, \"a.wav\", 1) S = \"\" + soundPlaying(1) @@ S = \"\" + soundPlaying(1)", 0 );
		Assert.Equal( "1", r );
		sc.Wire.SetTime( sc.Wire.CurTime + 2.5 ); sc.Wire.Timers.Run();
		Assert.Equal( new[] { "play", "fade 1" }, sc.World.Sounds[0].Log );
		sc.Wire.SetTime( sc.Wire.CurTime + 1.5 ); sc.Wire.Timers.Run();
		Assert.Equal( new[] { "play", "fade 1", "stop" }, sc.World.Sounds[0].Log );
		WireLib.TriggerInput( sc.Chip, "Q", 2.0 );
		Assert.Equal( "0", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void TheDurationTimerStopsWithoutFade()
	{
		var (sc, _) = Go( "soundPlay(1, -2, \"a.wav\") S = \"x\"" );
		sc.Wire.SetTime( sc.Wire.CurTime + 3 ); sc.Wire.Timers.Run();
		Assert.Equal( new[] { "play", "stop" }, sc.World.Sounds[0].Log );
	}

	[Fact]
	public void ModifiersPassTheirFadeTimes()
	{
		var (sc, _) = Go( "soundPlay(1, 0, \"a.wav\") soundVolume(1, 0.5) soundVolume(1, 2, -3) soundPitch(1, 10) soundPitch(1, 20, -4) S = \"ok\"" );
		Assert.Equal( new[] { "play", "vol 0.5 0", "vol 1 3", "pitch 10 0", "pitch 20 4" }, sc.World.Sounds[0].Log );
	}

	[Fact]
	public void DspAndLevelRestartTheSound()
	{
		var (sc, _) = Go( "soundPlay(1, 0, \"a.wav\") soundDSP(1, 99) soundLevel(1, 0) S = \"ok\"" );
		Assert.Equal( new[] { "play", "stop", "dsp 34", "play", "stop", "level 100", "play" }, sc.World.Sounds[0].Log );
	}

	[Fact]
	public void RemovingTheEntityStopsItsSound()
	{
		var (sc, _) = Go( "P:soundPlay(1, 0, \"a.wav\") S = \"ok\"" );
		EntityLib.EntityRemoved( sc.Wire, sc.Prop );
		Assert.Equal( new[] { "play", "stop" }, sc.World.Sounds[0].Log );
	}

	[Fact]
	public void RemovingTheChipPurgesItsSounds()
	{
		var (sc, _) = Go( "soundPlay(1, 0, \"a.wav\") soundPlay(2, 0, \"b.wav\") S = \"ok\"" );
		sc.Chip.Remove();
		Assert.All( sc.World.Sounds, x => Assert.Equal( "stop", x.Log.Last() ) );
	}

	[Fact]
	public void EmitSoundPassesTheArgumentsAndClampsTheLevel()
	{
		var (sc, _) = Go( "P:emitSound(\"x.wav\", 80, 120, 0.5) P:emitSound(\"x.wav\", 80, 120) P:emitSound(\"x.wav\", 500) P:emitSound(\"x.wav\") P:emitSound(\"bad.wav\") P:emitSoundStop(\"x.wav\") S = \"ok\"" );
		Assert.Equal( new[]
		{
			"emit x.wav 80 120 0.5", "emit x.wav 80 120 -", "emit x.wav 100 - -", "emit x.wav 75 - -", "stopsound x.wav",
		}, sc.Prop.Log );
		Assert.Contains( "x.wav|noply", sc.World.SoundPaths );
	}
}
