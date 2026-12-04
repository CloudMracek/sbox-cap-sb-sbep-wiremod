using System;
using Wire.Gmod;

namespace Wire.Source;

// sound.cpp (Source SDK 2013 server): CAmbientGeneric (ambient_generic, 20 on sb_caexian). The sentence groups (SENTENCEG_*),
// UTIL_EmitSoundSuit and TEXTURETYPE_Find of this file are not translated (HL2 sentences have no S&box counterpart; see Doors.cs).
// GAP: UTIL_EmitAmbientSound goes to the engine layer as an EmitSound_t at the source's origin (g_EventQueue.OnSound);
// enginesound->GetDistGainFromSoundLevel is the engine's (g_EventQueue.DistGainFromSoundLevel), and m_flMaxRadius it feeds is only
// read by SetTransmit (PVS transmit rules), which has no counterpart. The "vo" .wav -> .mp3 fixup of ValidateSoundFile needs
// g_pFullFileSystem->FileExists (g_EventQueue.SoundFileExists).

/// <summary>dynpitchvol_t: runtime pitch shift and volume fadein/out structure.</summary>
public struct dynpitchvol_t
{
	// NOTE: do not change the order of these parameters
	// NOTE: unless you also change order of rgdpvpreset array elements!
	public int preset;

	public int pitchrun;     // pitch shift % when sound is running 0 - 255
	public int pitchstart;   // pitch shift % when sound stops or starts 0 - 255
	public int spinup;       // spinup time 0 - 100
	public int spindown;     // spindown time 0 - 100

	public int volrun;       // volume change % when sound is running 0 - 10
	public int volstart;     // volume change % when sound stops or starts 0 - 10
	public int fadein;       // volume fade in time 0 - 100
	public int fadeout;      // volume fade out time 0 - 100

	// Low Frequency Oscillator
	public int lfotype;      // 0) off 1) square 2) triangle 3) random
	public int lforate;      // 0 - 1000, how fast lfo osciallates

	public int lfomodpitch;  // 0-100 mod of current pitch. 0 is off.
	public int lfomodvol;    // 0-100 mod of current volume. 0 is off.

	public int cspinup;      // each trigger hit increments counter and spinup pitch

	public int cspincount;

	public int pitch;
	public int spinupsav;
	public int spindownsav;
	public int pitchfrac;

	public int vol;
	public int fadeinsav;
	public int fadeoutsav;
	public int volfrac;

	public int lfofrac;
	public int lfomult;

	public dynpitchvol_t( int preset, int pitchrun, int pitchstart, int spinup, int spindown, int volrun, int volstart, int fadein, int fadeout,
		int lfotype, int lforate, int lfomodpitch, int lfomodvol, int cspinup )
	{
		this.preset = preset; this.pitchrun = pitchrun; this.pitchstart = pitchstart; this.spinup = spinup; this.spindown = spindown;
		this.volrun = volrun; this.volstart = volstart; this.fadein = fadein; this.fadeout = fadeout; this.lfotype = lfotype;
		this.lforate = lforate; this.lfomodpitch = lfomodpitch; this.lfomodvol = lfomodvol; this.cspinup = cspinup;
	}
}

public class CAmbientGeneric : CPointEntity
{
	//-----------------------------------------------------------------------------
	// Purpose: Compute a suitable attenuation value given an audible radius
	// Input  : radius -
	//			playEverywhere - (disable attenuation)
	//-----------------------------------------------------------------------------
	const double REFERENCE_dB = 60.0;

	const int AMBIENT_GENERIC_UPDATE_RATE = 5;   // update at 5hz
	const float AMBIENT_GENERIC_THINK_DELAY = 1.0f / (float)AMBIENT_GENERIC_UPDATE_RATE;

	const double REFERENCE_dB_DISTANCE = 36.0;

	static int ComputeSoundlevel( float radius, bool playEverywhere )
	{
		int soundlevel = EmitSound_t.SNDLVL_NONE;

		if ( radius > 0 && !playEverywhere )
		{
			// attenuation is set to a distance, compute falloff

			float dB_loss = (float)(20 * Math.Log10( radius / REFERENCE_dB_DISTANCE ));

			soundlevel = (int)(40 + dB_loss); // sound at 40dB at reference distance
		}

		return soundlevel;
	}

	// util.h
	public const int LFO_SQUARE = 1, LFO_TRIANGLE = 2, LFO_RANDOM = 3;

	const int CDPVPRESETMAX = 27;

	// presets for runtime pitch and vol modulation of ambient sounds
	static readonly dynpitchvol_t[] rgdpvpreset =
	{
		// pitch	pstart	spinup	spindwn	volrun	volstrt	fadein	fadeout	lfotype	lforate	modptch modvol	cspnup
		new( 1,  255,  75, 95, 95, 10, 1, 50, 95, 0,   0,  0,   0, 0 ),
		new( 2,  255,  85, 70, 88, 10, 1, 20, 88, 0,   0,  0,   0, 0 ),
		new( 3,  255, 100, 50, 75, 10, 1, 10, 75, 0,   0,  0,   0, 0 ),
		new( 4,  100, 100,  0,  0, 10, 1, 90, 90, 0,   0,  0,   0, 0 ),
		new( 5,  100, 100,  0,  0, 10, 1, 80, 80, 0,   0,  0,   0, 0 ),
		new( 6,  100, 100,  0,  0, 10, 1, 50, 70, 0,   0,  0,   0, 0 ),
		new( 7,  100, 100,  0,  0,  5, 1, 40, 50, 1,  50,  0,  10, 0 ),
		new( 8,  100, 100,  0,  0,  5, 1, 40, 50, 1, 150,  0,  10, 0 ),
		new( 9,  100, 100,  0,  0,  5, 1, 40, 50, 1, 750,  0,  10, 0 ),
		new( 10, 128, 100, 50, 75, 10, 1, 30, 40, 2,   8, 20,   0, 0 ),
		new( 11, 128, 100, 50, 75, 10, 1, 30, 40, 2,  25, 20,   0, 0 ),
		new( 12, 128, 100, 50, 75, 10, 1, 30, 40, 2,  70, 20,   0, 0 ),
		new( 13,  50,  50,  0,  0, 10, 1, 20, 50, 0,   0,  0,   0, 0 ),
		new( 14,  70,  70,  0,  0, 10, 1, 20, 50, 0,   0,  0,   0, 0 ),
		new( 15,  90,  90,  0,  0, 10, 1, 20, 50, 0,   0,  0,   0, 0 ),
		new( 16, 120, 120,  0,  0, 10, 1, 20, 50, 0,   0,  0,   0, 0 ),
		new( 17, 180, 180,  0,  0, 10, 1, 20, 50, 0,   0,  0,   0, 0 ),
		new( 18, 255, 255,  0,  0, 10, 1, 20, 50, 0,   0,  0,   0, 0 ),
		new( 19, 200,  75, 90, 90, 10, 1, 50, 90, 2, 100, 20,   0, 0 ),
		new( 20, 255,  75, 97, 90, 10, 1, 50, 90, 1,  40, 50,   0, 0 ),
		new( 21, 100, 100,  0,  0, 10, 1, 30, 50, 3,  15, 20,   0, 0 ),
		new( 22, 160, 160,  0,  0, 10, 1, 50, 50, 3, 500, 25,   0, 0 ),
		new( 23, 255,  75, 88,  0, 10, 1, 40,  0, 0,   0,  0,   0, 5 ),
		new( 24, 200,  20, 95, 70, 10, 1, 70, 70, 3,  20, 50,   0, 0 ),
		new( 25, 180, 100, 50, 60, 10, 1, 40, 60, 2,  90, 100, 100, 0 ),
		new( 26,  60,  60,  0,  0, 10, 1, 40, 70, 3,  80, 20,  50, 0 ),
		new( 27, 128,  90, 10, 10, 10, 1, 20, 40, 1,   5, 10,  20, 0 ),
	};

	public float m_radius;
	public float m_flMaxRadius;
	public int m_iSoundLevel;      // dB value
	public dynpitchvol_t m_dpv;

	public bool m_fActive;     // only true when the entity is playing a looping sound
	public bool m_fLooping;    // true when the sound played will loop

	public string m_szSoundFile = "";  // Path/filename of WAV or MP3 file to play.
	public string? m_sSourceEntName;
	public Entity? m_hSoundSource;     // entity from which the sound comes
	public int m_nSoundSourceEntIndex; // In case the entity goes away before we finish stopping the sound...

	string? m_iszSound;
	string? m_iszPrevSound; // track if the sound has changed and we need to re-Validate

	static readonly datamap_t s_DataDesc = new( "CAmbientGeneric", CPointEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CAmbientGeneric>( fieldtype_t.FIELD_SOUNDNAME, "message", ( e, v ) => e.m_iszSound = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CAmbientGeneric>( fieldtype_t.FIELD_FLOAT, "radius", ( e, v ) => e.m_radius = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CAmbientGeneric>( fieldtype_t.FIELD_STRING, "SourceEntityName", ( e, v ) => e.m_sSourceEntName = v.StringT() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CAmbientGeneric>( fieldtype_t.FIELD_VOID, "PlaySound", ( e, d ) => e.InputPlaySound( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CAmbientGeneric>( fieldtype_t.FIELD_VOID, "StopSound", ( e, d ) => e.InputStopSound( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CAmbientGeneric>( fieldtype_t.FIELD_VOID, "ToggleSound", ( e, d ) => e.InputToggleSound( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CAmbientGeneric>( fieldtype_t.FIELD_FLOAT, "Pitch", ( e, d ) => e.InputPitch( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CAmbientGeneric>( fieldtype_t.FIELD_FLOAT, "Volume", ( e, d ) => e.InputVolume( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CAmbientGeneric>( fieldtype_t.FIELD_FLOAT, "FadeIn", ( e, d ) => e.InputFadeIn( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CAmbientGeneric>( fieldtype_t.FIELD_FLOAT, "FadeOut", ( e, d ) => e.InputFadeOut( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public const int SF_AMBIENT_SOUND_EVERYWHERE = 1;
	public const int SF_AMBIENT_SOUND_START_SILENT = 16;
	public const int SF_AMBIENT_SOUND_NOT_LOOPING = 32;

	static bool FBitSet( int flags, int bit ) => (flags & bit) != 0;

	/// <summary>FastFloatToSmallInt / RoundFloatToInt: the FPU's round to nearest (even).</summary>
	static int FastFloatToSmallInt( float f ) => (int)MathF.Round( f, MidpointRounding.ToEven );
	static int RoundFloatToInt( float f ) => (int)MathF.Round( f, MidpointRounding.ToEven );

	public CAmbientGeneric()
	{
		m_szSoundFile = "";
		m_iszSound = null;
		m_iszPrevSound = null;
	}

	public override void SpawnSrc()
	{
		m_iSoundLevel = ComputeSoundlevel( m_radius, FBitSet( m_spawnflags, SF_AMBIENT_SOUND_EVERYWHERE ) ? true : false );
		ComputeMaxAudibleDistance();

		ValidateSoundFile();

		if ( m_szSoundFile.Length < 1 )
		{
			var o = GetAbsOrigin();
			g_EventQueue.DevMsg( $"Empty {GetClassname()} ({GetDebugName()}) at {Cbase.F2( o.X )}, {Cbase.F2( o.Y )}, {Cbase.F2( o.Z )}" );
			UTIL_Remove( this );
			return;
		}

		SetSolidSrc( SOLID_NONE );
		SetMoveTypeSrc( MOVETYPE_NONE );

		// Set up think function for dynamic modification
		// of ambient sound's pitch or volume. Don't
		// start thinking yet.

		SetThink( RampThink );
		SetNextThink( TICK_NEVER_THINK );

		m_fActive = false;

		if ( FBitSet( m_spawnflags, SF_AMBIENT_SOUND_NOT_LOOPING ) )
		{
			m_fLooping = false;
		}
		else
		{
			m_fLooping = true;
		}

		m_hSoundSource = null;
		m_nSoundSourceEntIndex = -1;

		Precache();

		// init all dynamic modulation parms
		InitModulationParms();
	}

	//-----------------------------------------------------------------------------
	// Computes the max audible radius for a given sound level
	//-----------------------------------------------------------------------------
	const double MIN_AUDIBLE_VOLUME = 1.01e-3;

	public void ComputeMaxAudibleDistance()
	{
		if ( (m_iSoundLevel == EmitSound_t.SNDLVL_NONE) || (m_radius == 0.0f) )
		{
			m_flMaxRadius = -1.0f;
			return;
		}

		// Sadly, there's no direct way of getting at this.
		// We have to do an interative computation.
		float flGain = g_EventQueue.GetDistGainFromSoundLevel( m_iSoundLevel, m_radius );
		if ( flGain <= MIN_AUDIBLE_VOLUME )
		{
			m_flMaxRadius = m_radius;
			return;
		}

		float flMinRadius = m_radius;
		float flMaxRadius = m_radius * 2;
		while ( true )
		{
			// First, find a min + max range surrounding the desired distance gain
			float flGain2 = g_EventQueue.GetDistGainFromSoundLevel( m_iSoundLevel, flMaxRadius );
			if ( flGain2 <= MIN_AUDIBLE_VOLUME )
				break;

			// Always audible.
			if ( flMaxRadius > 1e5 )
			{
				m_flMaxRadius = -1.0f;
				return;
			}

			flMinRadius = flMaxRadius;
			flMaxRadius *= 2.0f;
		}

		// Now home in a little bit
		int nInterations = 4;
		while ( --nInterations >= 0 )
		{
			float flTestRadius = (flMinRadius + flMaxRadius) * 0.5f;
			float flGain3 = g_EventQueue.GetDistGainFromSoundLevel( m_iSoundLevel, flTestRadius );
			if ( flGain3 <= MIN_AUDIBLE_VOLUME )
			{
				flMaxRadius = flTestRadius;
			}
			else
			{
				flMinRadius = flTestRadius;
			}
		}

		m_flMaxRadius = flMaxRadius;
	}

	/// <summary>Input handler for changing pitch. Float new pitch from 0 - 255 (100 = as recorded).</summary>
	public void InputPitch( inputdata_t inputdata )
	{
		m_dpv.pitch = Math.Clamp( FastFloatToSmallInt( inputdata.value.Float() ), 0, 255 );

		SendSound( EmitSound_t.SND_CHANGE_PITCH );
	}

	/// <summary>Input handler for changing volume. Float new volume, from 0 - 10.</summary>
	public void InputVolume( inputdata_t inputdata )
	{
		//
		// Multiply the input value by ten since volumes are expected to be from 0 - 100.
		//
		m_dpv.vol = Math.Clamp( RoundFloatToInt( inputdata.value.Float() * 10.0f ), 0, 100 );
		m_dpv.volfrac = m_dpv.vol << 8;

		SendSound( EmitSound_t.SND_CHANGE_VOL );
	}

	/// <summary>Input handler for fading in volume over time. Float volume fade in time 0 - 100 seconds</summary>
	public void InputFadeIn( inputdata_t inputdata )
	{
		// cancel any fade out that might be happening
		m_dpv.fadeout = 0;

		m_dpv.fadein = (int)inputdata.value.Float();
		if ( m_dpv.fadein > 100 ) m_dpv.fadein = 100;
		if ( m_dpv.fadein < 0 ) m_dpv.fadein = 0;

		if ( m_dpv.fadein > 0 )
			m_dpv.fadein = (100 << 8) / (m_dpv.fadein * AMBIENT_GENERIC_UPDATE_RATE);

		SetNextThink( curtime + 0.1f );
	}

	/// <summary>Input handler for fading out volume over time. Float volume fade out time 0 - 100 seconds</summary>
	public void InputFadeOut( inputdata_t inputdata )
	{
		// cancel any fade in that might be happening
		m_dpv.fadein = 0;

		m_dpv.fadeout = (int)inputdata.value.Float();

		if ( m_dpv.fadeout > 100 ) m_dpv.fadeout = 100;
		if ( m_dpv.fadeout < 0 ) m_dpv.fadeout = 0;

		if ( m_dpv.fadeout > 0 )
			m_dpv.fadeout = (100 << 8) / (m_dpv.fadeout * AMBIENT_GENERIC_UPDATE_RATE);

		SetNextThink( curtime + 0.1f );
	}

	void ValidateSoundFile()
	{
		if ( m_iszSound == null )
		{
			m_iszPrevSound = null;
			m_szSoundFile = "";
			return;
		}

		if ( ReferenceEquals( m_iszSound, m_iszPrevSound ) || m_iszSound == m_iszPrevSound )
			return;

		m_iszPrevSound = m_iszSound;

		string szSoundFile = m_iszSound;
		if ( szSoundFile.Length < 1 )
			return;

		// try to fix some legacy ambient generic entities that still use .wav file references for vo sounds instead of .mp3
		if ( string.CompareOrdinal( szSoundFile, 0, "vo", 0, 2 ) == 0 )
		{
			int dot = szSoundFile.LastIndexOf( '.' );
			string? pszExt = dot >= 0 && dot > szSoundFile.LastIndexOfAny( new[] { '/', '\\' } ) ? szSoundFile[(dot + 1)..] : null;
			if ( !string.IsNullOrEmpty( pszExt ) && FStrEq( pszExt, "wav" ) )
			{
				string szPathTest = $"sound/{szSoundFile}";
				if ( !g_EventQueue.SoundFileExists( szPathTest ) )
				{
					string szNewSoundFile = szSoundFile[..dot] + ".mp3";
					szPathTest = $"sound/{szNewSoundFile}";
					if ( g_EventQueue.SoundFileExists( szPathTest ) )
					{
						szSoundFile = szNewSoundFile;
					}
				}
			}
		}

		m_szSoundFile = szSoundFile;
	}

	public void Precache()
	{
		if ( m_szSoundFile.Length > 1 )
		{
			if ( m_szSoundFile[0] != '!' )
			{
				PrecacheScriptSound( m_szSoundFile );
			}
		}

		if ( !FBitSet( m_spawnflags, SF_AMBIENT_SOUND_START_SILENT ) )
		{
			// start the sound ASAP
			if ( m_fLooping )
				m_fActive = true;
		}
	}

	public override void ActivateSrc()
	{
		base.ActivateSrc();

		// Initialize sound source.  If no source was given, or source can't be found
		// then this is the source
		if ( m_hSoundSource == null )
		{
			if ( m_sSourceEntName != null )
			{
				m_hSoundSource = gEntList.FindEntityByName( null, m_sSourceEntName );
				if ( m_hSoundSource != null )
				{
					m_nSoundSourceEntIndex = m_hSoundSource.EntIndex();
				}
			}

			if ( m_hSoundSource == null )
			{
				m_hSoundSource = this;
				m_nSoundSourceEntIndex = EntIndex();
			}
			else
			{
				if ( !FBitSet( m_spawnflags, SF_AMBIENT_SOUND_EVERYWHERE ) )
				{
					// AddEFlags( EFL_FORCE_CHECK_TRANSMIT ); (PVS transmit, no counterpart)
				}
			}
		}

		// If active start the sound
		if ( m_fActive )
		{
			int flags = EmitSound_t.SND_SPAWNING;
			// If we are loading a saved game, we can't write into the init/signon buffer here, so just issue
			//  as a regular sound message...
			if ( CLogicAuto.eLoadType == CLogicAuto.MapLoadType_t.MapLoad_Transition ||
				CLogicAuto.eLoadType == CLogicAuto.MapLoadType_t.MapLoad_LoadGame ||
				CLogicAuto.InRoundRestart )
			{
				flags = EmitSound_t.SND_NOFLAGS;
			}

			// Tracker 76119:  8/12/07 ywb:
			//  Make sure pitch and volume are set up to the correct value (especially after restoring a .sav file)
			flags |= (EmitSound_t.SND_CHANGE_PITCH | EmitSound_t.SND_CHANGE_VOL);

			// Don't bother sending over to client if volume is zero, though
			if ( m_dpv.vol > 0 )
			{
				SendSound( flags );
			}

			SetNextThink( curtime + 0.1f );
		}
	}

	public override void UpdateOnRemove()
	{
		if ( m_fActive )
		{
			// Stop the sound we're generating
			SendSound( EmitSound_t.SND_STOP );
		}

		base.UpdateOnRemove();
	}

	/// <summary>
	/// Think at 5hz if we are dynamically modifying pitch or volume of the playing sound. This function will ramp pitch and/or
	/// volume up or down, modify pitch/volume with lfo if active.
	/// </summary>
	public void RampThink()
	{
		int pitch = m_dpv.pitch;
		int vol = m_dpv.vol;
		int flags = 0;
		bool fChanged = false;     // false if pitch and vol remain unchanged this round
		int prev;

		if ( m_dpv.spinup == 0 && m_dpv.spindown == 0 && m_dpv.fadein == 0 && m_dpv.fadeout == 0 && m_dpv.lfotype == 0 )
			return;                     // no ramps or lfo, stop thinking

		// ==============
		// pitch envelope
		// ==============
		if ( m_dpv.spinup != 0 || m_dpv.spindown != 0 )
		{
			prev = m_dpv.pitchfrac >> 8;

			if ( m_dpv.spinup > 0 )
				m_dpv.pitchfrac += m_dpv.spinup;
			else if ( m_dpv.spindown > 0 )
				m_dpv.pitchfrac -= m_dpv.spindown;

			pitch = m_dpv.pitchfrac >> 8;

			if ( pitch > m_dpv.pitchrun )
			{
				pitch = m_dpv.pitchrun;
				m_dpv.spinup = 0;               // done with ramp up
			}

			if ( pitch < m_dpv.pitchstart )
			{
				pitch = m_dpv.pitchstart;
				m_dpv.spindown = 0;             // done with ramp down

				// shut sound off
				SendSound( EmitSound_t.SND_STOP );

				// return without setting m_flNextThink
				return;
			}

			if ( pitch > 255 ) pitch = 255;
			if ( pitch < 1 ) pitch = 1;

			m_dpv.pitch = pitch;

			fChanged |= (prev != pitch);
			flags |= EmitSound_t.SND_CHANGE_PITCH;
		}

		// ==================
		// amplitude envelope
		// ==================
		if ( m_dpv.fadein != 0 || m_dpv.fadeout != 0 )
		{
			prev = m_dpv.volfrac >> 8;

			if ( m_dpv.fadein > 0 )
				m_dpv.volfrac += m_dpv.fadein;
			else if ( m_dpv.fadeout > 0 )
				m_dpv.volfrac -= m_dpv.fadeout;

			vol = m_dpv.volfrac >> 8;

			if ( vol > m_dpv.volrun )
			{
				vol = m_dpv.volrun;
				m_dpv.volfrac = vol << 8;
				m_dpv.fadein = 0;               // done with ramp up
			}

			if ( vol < m_dpv.volstart )
			{
				vol = m_dpv.volstart;
				m_dpv.vol = vol;
				m_dpv.volfrac = vol << 8;
				m_dpv.fadeout = 0;              // done with ramp down

				// shut sound off
				SendSound( EmitSound_t.SND_STOP );

				// return without setting m_flNextThink
				return;
			}

			if ( vol > 100 )
			{
				vol = 100;
				m_dpv.volfrac = vol << 8;
			}
			if ( vol < 1 )
			{
				vol = 1;
				m_dpv.volfrac = vol << 8;
			}

			m_dpv.vol = vol;

			fChanged |= (prev != vol);
			flags |= EmitSound_t.SND_CHANGE_VOL;
		}

		// ===================
		// pitch/amplitude LFO
		// ===================
		if ( m_dpv.lfotype != 0 )
		{
			int pos;

			if ( m_dpv.lfofrac > 0x6fffffff )
				m_dpv.lfofrac = 0;

			// update lfo, lfofrac/255 makes a triangle wave 0-255
			m_dpv.lfofrac += m_dpv.lforate;
			pos = m_dpv.lfofrac >> 8;

			if ( m_dpv.lfofrac < 0 )
			{
				m_dpv.lfofrac = 0;
				m_dpv.lforate = Math.Abs( m_dpv.lforate );
				pos = 0;
			}
			else if ( pos > 255 )
			{
				pos = 255;
				m_dpv.lfofrac = (255 << 8);
				m_dpv.lforate = -Math.Abs( m_dpv.lforate );
			}

			switch ( m_dpv.lfotype )
			{
				case LFO_SQUARE:
					if ( pos < 128 )
						m_dpv.lfomult = 255;
					else
						m_dpv.lfomult = 0;

					break;
				case LFO_RANDOM:
					if ( pos == 255 )
						m_dpv.lfomult = g_EventQueue.RandomInt( 0, 255 );
					break;
				case LFO_TRIANGLE:
				default:
					m_dpv.lfomult = pos;
					break;
			}

			if ( m_dpv.lfomodpitch != 0 )
			{
				prev = pitch;

				// pitch 0-255
				pitch += ((m_dpv.lfomult - 128) * m_dpv.lfomodpitch) / 100;

				if ( pitch > 255 ) pitch = 255;
				if ( pitch < 1 ) pitch = 1;

				fChanged |= (prev != pitch);
				flags |= EmitSound_t.SND_CHANGE_PITCH;
			}

			if ( m_dpv.lfomodvol != 0 )
			{
				// vol 0-100
				prev = vol;

				vol += ((m_dpv.lfomult - 128) * m_dpv.lfomodvol) / 100;

				if ( vol > 100 ) vol = 100;
				if ( vol < 0 ) vol = 0;

				fChanged |= (prev != vol);
				flags |= EmitSound_t.SND_CHANGE_VOL;
			}
		}

		// Send update to playing sound only if we actually changed
		// pitch or volume in this routine.

		if ( flags != 0 && fChanged )
		{
			if ( pitch == EmitSound_t.PITCH_NORM )
				pitch = EmitSound_t.PITCH_NORM + 1; // don't send 'no pitch' !

			var pSoundSource = m_hSoundSource;
			if ( pSoundSource != null && pSoundSource.IsValid() )
			{
				ValidateSoundFile();

				UTIL_EmitAmbientSound( pSoundSource.GetPos(), m_szSoundFile, (float)(vol * 0.01), m_iSoundLevel, flags, pitch );
			}
		}

		// update ramps at 5hz
		SetNextThink( curtime + AMBIENT_GENERIC_THINK_DELAY );
	}

	/// <summary>Init all ramp params in preparation to play a new sound.</summary>
	public void InitModulationParms()
	{
		int pitchinc;

		m_dpv.volrun = m_iHealth * 10;  // 0 - 100
		if ( m_dpv.volrun > 100 ) m_dpv.volrun = 100;
		if ( m_dpv.volrun < 0 ) m_dpv.volrun = 0;

		// get presets
		if ( m_dpv.preset != 0 && m_dpv.preset <= CDPVPRESETMAX )
		{
			// load preset values
			m_dpv = rgdpvpreset[m_dpv.preset - 1];

			// fixup preset values, just like
			// fixups in KeyValue routine.
			if ( m_dpv.spindown > 0 )
				m_dpv.spindown = (101 - m_dpv.spindown) * 64;
			if ( m_dpv.spinup > 0 )
				m_dpv.spinup = (101 - m_dpv.spinup) * 64;

			m_dpv.volstart *= 10;
			m_dpv.volrun *= 10;

			if ( m_dpv.fadein > 0 )
				m_dpv.fadein = (101 - m_dpv.fadein) * 64;
			if ( m_dpv.fadeout > 0 )
				m_dpv.fadeout = (101 - m_dpv.fadeout) * 64;

			m_dpv.lforate *= 256;

			m_dpv.fadeinsav = m_dpv.fadein;
			m_dpv.fadeoutsav = m_dpv.fadeout;
			m_dpv.spinupsav = m_dpv.spinup;
			m_dpv.spindownsav = m_dpv.spindown;
		}

		m_dpv.fadein = m_dpv.fadeinsav;
		m_dpv.fadeout = 0;

		if ( m_dpv.fadein != 0 )
			m_dpv.vol = m_dpv.volstart;
		else
			m_dpv.vol = m_dpv.volrun;

		m_dpv.spinup = m_dpv.spinupsav;
		m_dpv.spindown = 0;

		if ( m_dpv.spinup != 0 )
			m_dpv.pitch = m_dpv.pitchstart;
		else
			m_dpv.pitch = m_dpv.pitchrun;

		if ( m_dpv.pitch == 0 )
			m_dpv.pitch = EmitSound_t.PITCH_NORM;

		m_dpv.pitchfrac = m_dpv.pitch << 8;
		m_dpv.volfrac = m_dpv.vol << 8;

		m_dpv.lfofrac = 0;
		m_dpv.lforate = Math.Abs( m_dpv.lforate );

		m_dpv.cspincount = 1;

		if ( m_dpv.cspinup != 0 )
		{
			pitchinc = (255 - m_dpv.pitchstart) / m_dpv.cspinup;

			m_dpv.pitchrun = m_dpv.pitchstart + pitchinc;
			if ( m_dpv.pitchrun > 255 ) m_dpv.pitchrun = 255;
		}

		if ( (m_dpv.spinupsav != 0 || m_dpv.spindownsav != 0 || (m_dpv.lfotype != 0 && m_dpv.lfomodpitch != 0))
			&& (m_dpv.pitch == EmitSound_t.PITCH_NORM) )
			m_dpv.pitch = EmitSound_t.PITCH_NORM + 1; // must never send 'no pitch' as first pitch
		// if we intend to pitch shift later!
	}

	/// <summary>Input handler that begins playing the sound.</summary>
	public void InputPlaySound( inputdata_t inputdata )
	{
		if ( !m_fActive )
		{
			//Adrian: Stop our current sound before starting a new one!
			SendSound( EmitSound_t.SND_STOP );

			ToggleSound();
		}
	}

	/// <summary>Input handler that stops playing the sound.</summary>
	public void InputStopSound( inputdata_t inputdata )
	{
		if ( m_fActive )
		{
			ToggleSound();
		}
	}

	public void SendSound( int flags )
	{
		ValidateSoundFile();

		var pSoundSource = m_hSoundSource;
		if ( pSoundSource != null && pSoundSource.IsValid() )
		{
			if ( flags == EmitSound_t.SND_STOP )
			{
				UTIL_EmitAmbientSound( pSoundSource.GetPos(), m_szSoundFile, 0, EmitSound_t.SNDLVL_NONE, flags, 0 );
			}
			else
			{
				UTIL_EmitAmbientSound( pSoundSource.GetPos(), m_szSoundFile, (float)(m_dpv.vol * 0.01), m_iSoundLevel, flags, m_dpv.pitch );
			}
		}
		else
		{
			if ( (flags == EmitSound_t.SND_STOP) &&
				(m_nSoundSourceEntIndex != -1) )
			{
				UTIL_EmitAmbientSound( GetAbsOrigin(), m_szSoundFile, 0, EmitSound_t.SNDLVL_NONE, flags, 0 );
			}
		}
	}

	/// <summary>
	/// UTIL_EmitAmbientSound( entindex, vecOrigin, samp, vol, soundlevel, fFlags, pitch ): the sound of this ambient_generic at the
	/// source's origin; the engine layer keys the playing sound by this entity (the source index of the original).
	/// </summary>
	void UTIL_EmitAmbientSound( Vec3 vecOrigin, string samp, float vol, int soundlevel, int fFlags, int pitch )
	{
		EmitSound( new EmitSound_t { m_nChannel = EmitSound_t.CHAN_STATIC, m_pSoundName = samp, m_flVolume = vol, m_SoundLevel = soundlevel,
			m_nFlags = fFlags, m_nPitch = pitch, m_pOrigin = vecOrigin } );
	}

	/// <summary>Input handler that stops playing the sound.</summary>
	public void InputToggleSound( inputdata_t inputdata ) => ToggleSound();

	/// <summary>
	/// Turns an ambient sound on or off.  If the ambient is a looping sound, mark sound as active (m_fActive) if it's playing,
	/// innactive if not. If the sound is not a looping sound, never mark it as active.
	/// </summary>
	public void ToggleSound()
	{
		// m_fActive is true only if a looping sound is playing.

		if ( m_fActive )
		{// turn sound off

			if ( m_dpv.cspinup != 0 )
			{
				// Don't actually shut off. Each toggle causes
				// incremental spinup to max pitch

				if ( m_dpv.cspincount <= m_dpv.cspinup )
				{
					int pitchinc;

					// start a new spinup
					m_dpv.cspincount++;

					pitchinc = (255 - m_dpv.pitchstart) / m_dpv.cspinup;

					m_dpv.spinup = m_dpv.spinupsav;
					m_dpv.spindown = 0;

					m_dpv.pitchrun = m_dpv.pitchstart + pitchinc * m_dpv.cspincount;
					if ( m_dpv.pitchrun > 255 ) m_dpv.pitchrun = 255;

					SetNextThink( curtime + 0.1f );
				}
			}
			else
			{
				m_fActive = false;

				// HACKHACK - this makes the code in Precache() work properly after a save/restore
				m_spawnflags |= SF_AMBIENT_SOUND_START_SILENT;

				if ( m_dpv.spindownsav != 0 || m_dpv.fadeoutsav != 0 )
				{
					// spin it down (or fade it) before shutoff if spindown is set
					m_dpv.spindown = m_dpv.spindownsav;
					m_dpv.spinup = 0;

					m_dpv.fadeout = m_dpv.fadeoutsav;
					m_dpv.fadein = 0;
					SetNextThink( curtime + 0.1f );
				}
				else
				{
					SendSound( EmitSound_t.SND_STOP ); // stop sound
				}
			}
		}
		else
		{// turn sound on

			// only toggle if this is a looping sound.  If not looping, each
			// trigger will cause the sound to play.  If the sound is still
			// playing from a previous trigger press, it will be shut off
			// and then restarted.

			if ( m_fLooping )
				m_fActive = true;
			else
			{
				// shut sound off now - may be interrupting a long non-looping sound
				SendSound( EmitSound_t.SND_STOP ); // stop sound
			}

			// init all ramp params for startup

			InitModulationParms();

			SendSound( EmitSound_t.SND_NOFLAGS ); // send sound

			SetNextThink( curtime + 0.1f );
		}
	}

	/// <summary>KeyValue - load keyvalue pairs into member data of the ambient generic. NOTE: called BEFORE spawn!</summary>
	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		// NOTE: changing any of the modifiers in this code
		// NOTE: also requires changing InitModulationParms code.

		// preset
		if ( FStrEq( szKeyName, "preset" ) )
		{
			m_dpv.preset = MapEntities.Atoi( szValue );
		}
		// pitchrun
		else if ( FStrEq( szKeyName, "pitch" ) )
		{
			m_dpv.pitchrun = MapEntities.Atoi( szValue );

			if ( m_dpv.pitchrun > 255 ) m_dpv.pitchrun = 255;
			if ( m_dpv.pitchrun < 0 ) m_dpv.pitchrun = 0;
		}
		// pitchstart
		else if ( FStrEq( szKeyName, "pitchstart" ) )
		{
			m_dpv.pitchstart = MapEntities.Atoi( szValue );

			if ( m_dpv.pitchstart > 255 ) m_dpv.pitchstart = 255;
			if ( m_dpv.pitchstart < 0 ) m_dpv.pitchstart = 0;
		}
		// spinup
		else if ( FStrEq( szKeyName, "spinup" ) )
		{
			m_dpv.spinup = MapEntities.Atoi( szValue );

			if ( m_dpv.spinup > 100 ) m_dpv.spinup = 100;
			if ( m_dpv.spinup < 0 ) m_dpv.spinup = 0;

			if ( m_dpv.spinup > 0 )
				m_dpv.spinup = (101 - m_dpv.spinup) * 64;
			m_dpv.spinupsav = m_dpv.spinup;
		}
		// spindown
		else if ( FStrEq( szKeyName, "spindown" ) )
		{
			m_dpv.spindown = MapEntities.Atoi( szValue );

			if ( m_dpv.spindown > 100 ) m_dpv.spindown = 100;
			if ( m_dpv.spindown < 0 ) m_dpv.spindown = 0;

			if ( m_dpv.spindown > 0 )
				m_dpv.spindown = (101 - m_dpv.spindown) * 64;
			m_dpv.spindownsav = m_dpv.spindown;
		}
		// volstart
		else if ( FStrEq( szKeyName, "volstart" ) )
		{
			m_dpv.volstart = MapEntities.Atoi( szValue );

			if ( m_dpv.volstart > 10 ) m_dpv.volstart = 10;
			if ( m_dpv.volstart < 0 ) m_dpv.volstart = 0;

			m_dpv.volstart *= 10;   // 0 - 100
		}
		// legacy fadein
		else if ( FStrEq( szKeyName, "fadein" ) )
		{
			m_dpv.fadein = MapEntities.Atoi( szValue );

			if ( m_dpv.fadein > 100 ) m_dpv.fadein = 100;
			if ( m_dpv.fadein < 0 ) m_dpv.fadein = 0;

			if ( m_dpv.fadein > 0 )
				m_dpv.fadein = (101 - m_dpv.fadein) * 64;
			m_dpv.fadeinsav = m_dpv.fadein;
		}
		// legacy fadeout
		else if ( FStrEq( szKeyName, "fadeout" ) )
		{
			m_dpv.fadeout = MapEntities.Atoi( szValue );

			if ( m_dpv.fadeout > 100 ) m_dpv.fadeout = 100;
			if ( m_dpv.fadeout < 0 ) m_dpv.fadeout = 0;

			if ( m_dpv.fadeout > 0 )
				m_dpv.fadeout = (101 - m_dpv.fadeout) * 64;
			m_dpv.fadeoutsav = m_dpv.fadeout;
		}
		// fadeinsecs
		else if ( FStrEq( szKeyName, "fadeinsecs" ) )
		{
			m_dpv.fadein = MapEntities.Atoi( szValue );

			if ( m_dpv.fadein > 100 ) m_dpv.fadein = 100;
			if ( m_dpv.fadein < 0 ) m_dpv.fadein = 0;

			if ( m_dpv.fadein > 0 )
				m_dpv.fadein = (100 << 8) / (m_dpv.fadein * AMBIENT_GENERIC_UPDATE_RATE);
			m_dpv.fadeinsav = m_dpv.fadein;
		}
		// fadeoutsecs
		else if ( FStrEq( szKeyName, "fadeoutsecs" ) )
		{
			m_dpv.fadeout = MapEntities.Atoi( szValue );

			if ( m_dpv.fadeout > 100 ) m_dpv.fadeout = 100;
			if ( m_dpv.fadeout < 0 ) m_dpv.fadeout = 0;

			if ( m_dpv.fadeout > 0 )
				m_dpv.fadeout = (100 << 8) / (m_dpv.fadeout * AMBIENT_GENERIC_UPDATE_RATE);
			m_dpv.fadeoutsav = m_dpv.fadeout;
		}
		// lfotype
		else if ( FStrEq( szKeyName, "lfotype" ) )
		{
			m_dpv.lfotype = MapEntities.Atoi( szValue );
			if ( m_dpv.lfotype > 4 ) m_dpv.lfotype = LFO_TRIANGLE;
		}
		// lforate
		else if ( FStrEq( szKeyName, "lforate" ) )
		{
			m_dpv.lforate = MapEntities.Atoi( szValue );

			if ( m_dpv.lforate > 1000 ) m_dpv.lforate = 1000;
			if ( m_dpv.lforate < 0 ) m_dpv.lforate = 0;

			m_dpv.lforate *= 256;
		}
		// lfomodpitch
		else if ( FStrEq( szKeyName, "lfomodpitch" ) )
		{
			m_dpv.lfomodpitch = MapEntities.Atoi( szValue );
			if ( m_dpv.lfomodpitch > 100 ) m_dpv.lfomodpitch = 100;
			if ( m_dpv.lfomodpitch < 0 ) m_dpv.lfomodpitch = 0;
		}

		// lfomodvol
		else if ( FStrEq( szKeyName, "lfomodvol" ) )
		{
			m_dpv.lfomodvol = MapEntities.Atoi( szValue );
			if ( m_dpv.lfomodvol > 100 ) m_dpv.lfomodvol = 100;
			if ( m_dpv.lfomodvol < 0 ) m_dpv.lfomodvol = 0;
		}
		// cspinup
		else if ( FStrEq( szKeyName, "cspinup" ) )
		{
			m_dpv.cspinup = MapEntities.Atoi( szValue );
			if ( m_dpv.cspinup > 100 ) m_dpv.cspinup = 100;
			if ( m_dpv.cspinup < 0 ) m_dpv.cspinup = 0;
		}
		else
			return base.KeyValueSrc( szKeyName, szValue );

		return true;
	}
}
