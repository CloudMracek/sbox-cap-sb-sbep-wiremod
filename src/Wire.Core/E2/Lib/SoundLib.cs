using System;
using System.Collections.Generic;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/sound.lua: CreateSound patches attached to entities, kept per chip under a number (floored) or string index.
/// The three server cvars are static fields; the burst limiter and the stop timers run on <see cref="WireWorld.Timers"/>.
/// </summary>
public static class SoundLib
{
	/// <summary>wire_expression2_maxsounds.</summary>
	public static int MaxSounds = 16;
	/// <summary>wire_expression2_sound_burst_max.</summary>
	public static int BurstMax = 8;
	/// <summary>wire_expression2_sound_burst_rate.</summary>
	public static double BurstRate = 0.1;

	sealed class SoundData
	{
		public int Burst = BurstMax;
		public int Count;
		public Dictionary<object, IGameSound> Sounds = new();
	}

	static SoundData D( E2Context s ) => (SoundData)s.Data["sound_data"]!;
	static double N( object? v ) => (double)v!;
	static string Str( object? v ) => (string)v!;
	static int Idx( E2Context s ) => s.Entity?.EntIndex ?? 0;
	static string Name( object index ) => index is double d ? Lua.Num( d ) : (string)index;

	static object Key( object? index ) => index is double d ? Math.Floor( d ) : index!;

	static bool IsAllowed( E2Context s )
	{
		var data = D( s );
		if ( data.Count == MaxSounds ) return false;
		if ( data.Burst == 0 ) return false;
		data.Burst--;

		var timers = World( s ).Timers;
		string timerid = "E2_sound_burst_count_" + Idx( s );
		if ( !timers.Exists( timerid ) )
		{
			timers.Create( timerid, BurstRate, 0, () =>
			{
				if ( !Valid( ChipEntity( s ) ) ) { timers.Remove( timerid ); return; }
				data.Burst++;
				if ( data.Burst == BurstMax ) timers.Remove( timerid );
			} );
		}
		return true;
	}

	static IGameSound? GetSound( E2Context s, object? index )
		=> D( s ).Sounds.TryGetValue( Key( index ), out var snd ) ? snd : null;

	static void SoundStop( E2Context s, object index, double fade )
	{
		var sound = GetSound( s, index );
		if ( sound == null ) return;
		fade = Math.Abs( fade );
		var timers = World( s ).Timers;
		string name;
		if ( fade == 0 )
		{
			sound.Stop();
			index = Key( index );
			D( s ).Sounds.Remove( index );
			D( s ).Count--;
			name = Name( index );
		}
		else
		{
			sound.FadeOut( fade );
			timers.Simple( fade, () => SoundStop( s, index, 0 ) );
			name = Name( index );
		}
		timers.Remove( "E2_sound_stop_" + Idx( s ) + "_" + name );
	}

	static void SoundCreate( E2Context s, IGameEntity entity, object index, double time, string path, double fade )
	{
		var game = Game( s );
		string? p = game.SoundExists( path, Player( s ) );
		if ( p == null ) return;
		var data = D( s );
		if ( !IsAllowed( s ) ) return;

		index = Key( index );
		var timers = World( s ).Timers;
		string timerid = "E2_sound_stop_" + Idx( s ) + "_" + Name( index );

		var old = GetSound( s, index );
		if ( old != null ) { old.Stop(); timers.Remove( timerid ); }
		else data.Count++;

		var sound = game.CreateSound( entity, p );
		if ( sound == null ) { if ( old == null ) data.Count--; data.Sounds.Remove( index ); return; }
		data.Sounds[index] = sound;
		sound.Play();

		var captured = index;
		CallOnRemove( World( s ), entity, "E2_stopsound", _ => SoundStop( s, captured, 0 ) );

		if ( time == 0 && fade == 0 ) return;
		time = Math.Abs( time );
		timers.Create( timerid, time, 1, () =>
		{
			if ( !Valid( ChipEntity( s ) ) || !Valid( entity ) ) return;
			SoundStop( s, captured, fade );
		} );
	}

	static void SoundPurge( E2Context s )
	{
		var data = D( s );
		var timers = World( s ).Timers;
		foreach ( var kv in data.Sounds )
		{
			kv.Value.Stop();
			timers.Remove( "E2_sound_stop_" + Idx( s ) + "_" + Name( kv.Key ) );
		}
		data.Sounds = new();
		data.Count = 0;
	}

	static void Emit( E2Context s, object? ent, string path, double? level, double? pitch, double? volume )
	{
		if ( !IsAllowed( s ) ) return;
		var e = Resolve( ent );
		if ( !Valid( e ) ) { s.Throw<object?>( "Invalid entity!", null ); return; }
		if ( !IsOwner( s, e ) ) { s.Throw<object?>( "You do not own this entity!", null ); return; }
		string? p = Game( s ).SoundExists( path, null );
		if ( p == null ) return;
		e!.EmitSound( p, Game( s ).ClampSoundLevel( level ?? 75 ), pitch, volume );
	}

	static void Play( E2Context s, object? ent, object? index, object? duration, object? path, double fade )
	{
		var e = Resolve( ent );
		if ( !Valid( e ) ) { s.Throw<object?>( "Invalid entity!", null ); return; }
		if ( !IsOwner( s, e ) ) { s.Throw<object?>( "You do not own this entity!", null ); return; }
		SoundCreate( s, e!, index!, N( duration ), Str( path ), fade );
	}

	static void SelfPlay( E2Context s, object? index, object? duration, object? path, double fade )
	{
		var e = ChipEntity( s );
		if ( e == null ) return;
		SoundCreate( s, e, index!, N( duration ), Str( path ), fade );
	}

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "sound", true );

		r.RegisterCallback( "construct", s => { s.Data["sound_data"] = new SoundData(); return null; } );
		r.RegisterCallback( "destruct", s => { SoundPurge( s ); return null; } );

		r.SetCost( 25 );
		r.Def( "void soundPlay( index, duration, string path )", ( s, a, t ) => { SelfPlay( s, a[0], a[1], a[2], 0 ); return null; } );
		r.Def( "void entity:soundPlay( index, duration, string path)", ( s, a, t ) => { Play( s, a[0], a[1], a[2], a[3], 0 ); return null; } );
		r.Def( "void soundPlay( index, duration, string path, fade )", ( s, a, t ) => { SelfPlay( s, a[0], a[1], a[2], N( a[3] ) ); return null; } );
		r.Def( "void entity:soundPlay( index, duration, string path, fade )", ( s, a, t ) => { Play( s, a[0], a[1], a[2], a[3], N( a[4] ) ); return null; } );
		r.Def( "void soundPlay( string index, duration, string path ) = e2function void soundPlay( index, duration, string path )", ( s, a, t ) => { SelfPlay( s, a[0], a[1], a[2], 0 ); return null; } );
		r.Def( "void entity:soundPlay( string index, duration, string path ) = e2function void entity:soundPlay( index, duration, string path )", ( s, a, t ) => { Play( s, a[0], a[1], a[2], a[3], 0 ); return null; } );
		r.Def( "void soundPlay( string index, duration, string path, fade ) = e2function void soundPlay( index, duration, string path, fade )", ( s, a, t ) => { SelfPlay( s, a[0], a[1], a[2], N( a[3] ) ); return null; } );
		r.Def( "void entity:soundPlay( string index, duration, string path, fade ) = e2function void entity:soundPlay( index, duration, string path, fade )", ( s, a, t ) => { Play( s, a[0], a[1], a[2], a[3], N( a[4] ) ); return null; } );

		r.SetCost( 5 );
		r.Def( "void soundStop( index )", ( s, a, t ) => { SoundStop( s, a[0]!, 0 ); return null; } );
		r.Def( "void soundStop( index, fadetime )", ( s, a, t ) => { SoundStop( s, a[0]!, N( a[1] ) ); return null; } );

		E2Fn Mod( Action<IGameSound, object?[]> fn ) => ( s, a, t ) =>
		{
			var snd = GetSound( s, a[0] );
			if ( snd == null ) return s.Throw<object?>( "Invalid sound: " + Name( a[0]! ), null );
			fn( snd, a );
			return null;
		};
		r.Def( "void soundVolume( index, volume )", Mod( ( snd, a ) => snd.ChangeVolume( Math.Clamp( N( a[1] ), 0, 1 ), 0 ) ) );
		r.Def( "void soundVolume( index, volume, fadetime )", Mod( ( snd, a ) => snd.ChangeVolume( Math.Clamp( N( a[1] ), 0, 1 ), Math.Abs( N( a[2] ) ) ) ) );
		r.Def( "void soundPitch( index, pitch )", Mod( ( snd, a ) => snd.ChangePitch( Math.Clamp( N( a[1] ), 0, 255 ), 0 ) ) );
		r.Def( "void soundPitch( index, pitch, fadetime )", Mod( ( snd, a ) => snd.ChangePitch( Math.Clamp( N( a[1] ), 0, 255 ), Math.Abs( N( a[2] ) ) ) ) );

		r.Def( "void soundStop( string index ) = e2function void soundStop( index )", ( s, a, t ) => { SoundStop( s, a[0]!, 0 ); return null; } );
		r.Def( "void soundStop( string index, fadetime ) = e2function void soundStop( index, fadetime )", ( s, a, t ) => { SoundStop( s, a[0]!, N( a[1] ) ); return null; } );
		r.Def( "void soundVolume( string index, volume ) = e2function void soundVolume( index, volume )", Mod( ( snd, a ) => snd.ChangeVolume( Math.Clamp( N( a[1] ), 0, 1 ), 0 ) ) );
		r.Def( "void soundVolume( string index, volume, fadetime ) = e2function void soundVolume( index, volume, fadetime )", Mod( ( snd, a ) => snd.ChangeVolume( Math.Clamp( N( a[1] ), 0, 1 ), Math.Abs( N( a[2] ) ) ) ) );
		r.Def( "void soundPitch( string index, pitch ) = e2function void soundPitch( index, pitch )", Mod( ( snd, a ) => snd.ChangePitch( Math.Clamp( N( a[1] ), 0, 255 ), 0 ) ) );
		r.Def( "void soundPitch( string index, pitch, fadetime ) = e2function void soundPitch( index, pitch, fadetime )", Mod( ( snd, a ) => snd.ChangePitch( Math.Clamp( N( a[1] ), 0, 255 ), Math.Abs( N( a[2] ) ) ) ) );

		r.Def( "void soundPurge()", ( s, a, t ) => { SoundPurge( s ); return null; } );

		r.SetCost( 5000 );
		r.Def( "number soundDuration(string sound)", ( s, a, t ) => Game( s ).SoundDuration( Str( a[0] ) ) ?? 0.0 );
		r.SetCost( 5 );

		E2Fn Dsp() => ( s, a, t ) =>
		{
			var snd = GetSound( s, a[0] );
			if ( snd == null ) return null;
			// the DSP can only be applied while the sound is stopped
			snd.Stop();
			snd.SetDSP( Math.Clamp( N( a[1] ), 0, 34 ) );
			snd.Play();
			return null;
		};
		r.Def( "void soundDSP( index, dsp )", Dsp() );
		r.Def( "void soundDSP( string index, dsp ) = e2function void soundDSP( index, dsp )", Dsp() );

		E2Fn Level() => ( s, a, t ) =>
		{
			var snd = GetSound( s, a[0] );
			if ( snd == null ) return null;
			snd.Stop();
			snd.SetSoundLevel( Game( s ).ClampSoundLevel( N( a[1] ) ) );
			snd.Play();
			return null;
		};
		r.Def( "void soundLevel( index, level )", Level() );
		r.Def( "void soundLevel( string index, level ) = e2function void soundLevel( index, level )", Level() );

		r.SetCost( 2 );
		E2Fn Get( Func<IGameSound, double> fn ) => ( s, a, t ) =>
		{
			var snd = GetSound( s, a[0] );
			return snd == null ? 0.0 : fn( snd );
		};
		r.Def( "number soundDSP( index )", Get( x => x.GetDSP() ) );
		r.Def( "number soundDSP( string index ) = e2function number soundDSP( index )", Get( x => x.GetDSP() ) );
		r.Def( "number soundLevel( index )", Get( x => x.GetSoundLevel() ) );
		r.Def( "number soundLevel( string index ) = e2function number soundLevel( index )", Get( x => x.GetSoundLevel() ) );
		r.Def( "number soundPitch( index )", Get( x => x.GetPitch() ) );
		r.Def( "number soundPitch( string index ) = e2function number soundPitch( index )", Get( x => x.GetPitch() ) );
		r.Def( "number soundVolume( index )", Get( x => x.GetVolume() ) );
		r.Def( "number soundVolume( string index ) = e2function number soundVolume( index )", Get( x => x.GetVolume() ) );
		r.Def( "number soundPlaying( index )", Get( x => x.IsPlaying() ? 1 : 0 ) );
		r.Def( "number soundPlaying( string index ) = e2function number soundPlaying( index )", Get( x => x.IsPlaying() ? 1 : 0 ) );

		r.SetCost( 20 );
		r.Def( "void entity:emitSound(string soundName, number soundLevel, number pitchPercent, number volume)", ( s, a, t ) => { Emit( s, a[0], Str( a[1] ), N( a[2] ), N( a[3] ), N( a[4] ) ); return null; } );
		r.Def( "void entity:emitSound(string soundName, number soundLevel, number pitchPercent)", ( s, a, t ) => { Emit( s, a[0], Str( a[1] ), N( a[2] ), N( a[3] ), null ); return null; } );
		r.Def( "void entity:emitSound(string soundName, number soundLevel)", ( s, a, t ) => { Emit( s, a[0], Str( a[1] ), N( a[2] ), null, null ); return null; } );
		r.Def( "void entity:emitSound(string soundName)", ( s, a, t ) => { Emit( s, a[0], Str( a[1] ), null, null, null ); return null; } );
		r.Def( "void entity:emitSoundStop(string soundName)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
			e!.StopSound( Str( a[1] ) );
			return null;
		} );
	}
}
