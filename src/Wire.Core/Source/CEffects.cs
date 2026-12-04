using System;
using System.Collections.Generic;
using Wire.Gmod;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// c_effects.cpp (Source SDK 2013 client): CClient_Precipitation (rain, snow, ash), AshDebrisEffect, SnowFallEffect, CSnowFallManager.
// Not translated (no instance on sb_caexian, and they are not precipitation): C_EnvWind, C_Embers, C_QuadraticBeam, CEmberEmitter.
// GAPs (each isolated, the C++ beside it):
//  - C_BaseEntity networking: the client classes read the server CPrecipitation directly (DT_Precipitation m_nPrecipType, the render colour alpha,
//    the model bounds). ClientEffects.Create stands for DATA_UPDATE_CREATED; ClientEffects.Frame for the client think list.
//  - FX_WaterRipple( vSplash, g_flSplashScale, &g_vSplashColor, g_flSplashLifetime, g_flSplashAlpha ): fx_water.cpp is not translated, rain splashes are dropped.
//  - g_pClientLeafSystem->IsRenderableInPVS: always true. UTIL_TraceModel hull of -1..1 (the ash trace): a line.
//  - materials->FindMaterial( "particle/rain" ): the material is not converted (rain / snow tracers draw "particle/snow" and "particle/rain" by name).
//  - CPrecipHack / r_RainHack: the cvar is 0 and never changes, so the hack entity is never created (GetClientWorldEntity() is not translated).
//  - pPlayer->GetDefaultFOV(): the shim has no default FOV, the one of the player at spawn is 75 (default_fov).

/// <summary>ConVar of the client effects: name, default, current value.</summary>
public sealed class SrcConVar
{
	public readonly string name;
	public float value;
	public SrcConVar( string name, string value ) { this.name = name; this.value = float.Parse( value.TrimEnd( 'f' ), System.Globalization.CultureInfo.InvariantCulture ); }
	public float GetFloat() => value;
	public int GetInt() => (int)value;
	public bool GetBool() => value != 0;
}

public static class CEffectsVars
{
	public static readonly SrcConVar cl_winddir = new( "cl_winddir", "0" );
	public static readonly SrcConVar cl_windspeed = new( "cl_windspeed", "0" );
	public static readonly SrcConVar r_RainSplashPercentage = new( "r_RainSplashPercentage", "20" ); // N% chance of a rain particle making a splash.
	public static readonly SrcConVar r_RainHack = new( "r_RainHack", "0" );
	public static readonly SrcConVar r_RainRadius = new( "r_RainRadius", "1500" );
	public static readonly SrcConVar r_RainSideVel = new( "r_RainSideVel", "130" ); // How much sideways velocity rain gets.
	public static readonly SrcConVar r_RainSimulate = new( "r_RainSimulate", "1" );
	public static readonly SrcConVar r_DrawRain = new( "r_DrawRain", "1" );
	public static readonly SrcConVar r_RainProfile = new( "r_RainProfile", "0" );

	public static readonly SrcConVar r_SnowEnable = new( "r_SnowEnable", "1" );
	public static readonly SrcConVar r_SnowParticles = new( "r_SnowParticles", "500" );
	public static readonly SrcConVar r_SnowInsideRadius = new( "r_SnowInsideRadius", "256" );
	public static readonly SrcConVar r_SnowOutsideRadius = new( "r_SnowOutsideRadius", "1024" );
	public static readonly SrcConVar r_SnowSpeedScale = new( "r_SnowSpeedScale", "1" );
	public static readonly SrcConVar r_SnowPosScale = new( "r_SnowPosScale", "1" );
	public static readonly SrcConVar r_SnowFallSpeed = new( "r_SnowFallSpeed", "1.5" );
	public static readonly SrcConVar r_SnowWindScale = new( "r_SnowWindScale", "0.0035" );
	public static readonly SrcConVar r_SnowDebugBox = new( "r_SnowDebugBox", "0" );
	public static readonly SrcConVar r_SnowZoomOffset = new( "r_SnowZoomOffset", "384.0f" );
	public static readonly SrcConVar r_SnowZoomRadius = new( "r_SnowZoomRadius", "512.0f" );
	public static readonly SrcConVar r_SnowStartAlpha = new( "r_SnowStartAlpha", "25" );
	public static readonly SrcConVar r_SnowEndAlpha = new( "r_SnowEndAlpha", "255" );
	public static readonly SrcConVar r_SnowColorRed = new( "r_SnowColorRed", "150" );
	public static readonly SrcConVar r_SnowColorGreen = new( "r_SnowColorGreen", "175" );
	public static readonly SrcConVar r_SnowColorBlue = new( "r_SnowColorBlue", "200" );
	public static readonly SrcConVar r_SnowStartSize = new( "r_SnowStartSize", "1" );
	public static readonly SrcConVar r_SnowEndSize = new( "r_SnowEndSize", "0" );
	public static readonly SrcConVar r_SnowRayLength = new( "r_SnowRayLength", "8192.0f" );
	public static readonly SrcConVar r_SnowRayRadius = new( "r_SnowRayRadius", "256" );
	public static readonly SrcConVar r_SnowRayEnable = new( "r_SnowRayEnable", "1" );

	// CClient_Precipitation::s_raindensity ...
	public static readonly SrcConVar s_raindensity = new( "r_raindensity", "0.001" );
	public static readonly SrcConVar s_rainwidth = new( "r_rainwidth", "0.5" );
	public static readonly SrcConVar s_rainlength = new( "r_rainlength", "0.1f" );
	public static readonly SrcConVar s_rainspeed = new( "r_rainspeed", "600.0f" );
	public static readonly SrcConVar r_rainalpha = new( "r_rainalpha", "0.4" );
	public static readonly SrcConVar r_rainalphapow = new( "r_rainalphapow", "0.8" );
}

/// <summary>The engine calls the effects code makes on the local player and the world, through the shim.</summary>
public static class ClientView
{
	public const float MAX_TRACE_LENGTH = 56755.840862417f; // const.h: 1.732050807569 * 2 * MAX_COORD_INTEGER (16384)
	public const int MASK_SHOT_HULL = 0x600400B, MASK_SOLID_BRUSHONLY = 0x400B, MASK_WATER = 0x4030;

	public static Vector V( Vec3 v ) => new( (float)v.X, (float)v.Y, (float)v.Z );
	public static Vec3 V( Vector v ) => new( v.X, v.Y, v.Z );

	public static Entity? GetLocalPlayer() => Gmod.Gmod.LocalPlayerOrNULL();
	public static Vector EyePosition( Entity p ) => V( p.GetShootPos() );
	/// <summary>pPlayer->GetVectors( &vForward, NULL, NULL )</summary>
	public static Vector Forward( Entity p ) => V( p.GetAimVector() );
	public static Vector GetAbsVelocity( Entity p ) => V( p.GetVelocity() );
	public static Vector GetAbsOrigin( Entity p ) => V( p.GetPos() );
	public static Vector WorldSpaceCenter( Entity p ) => V( p.LocalToWorld( p.OBBCenter() ) );
	public static float GetFOV( Entity p ) => (float)(p.AsPlayer?.GetFOV() ?? 75);
	public static float GetDefaultFOV( Entity p ) => 75; // GAP, see the header
	public static float ScreenWidth() => (float)Gmod.Gmod.ScrW();

	public struct Trace { public float fraction; public Vector endpos; public bool sky; }

	/// <summary>UTIL_TraceLine( start, end, mask, ignore, COLLISION_GROUP_NONE, &tr )</summary>
	public static Trace UTIL_TraceLine( Vector start, Vector end, int mask, Entity? ignore )
	{
		var r = GmodWorld.Current.Game.TraceLine( new TraceData
		{
			Start = V( start ),
			EndPos = V( end ),
			Mask = mask,
			Filter = ignore?.Backing != null ? new[] { ignore.Backing } : null,
		} );
		return new Trace { fraction = (float)r.Fraction, endpos = V( r.HitPos ), sky = r.HitSky };
	}
}

public class CPrecipitationParticle
{
	public Vector m_Pos;
	public Vector m_Velocity;
	public float m_SpawnTime;				// Note: Tweak with this to change lifetime
	public float m_Mass;
	public float m_Ramp;

	public float m_flCurLifetime;
	public float m_flMaxLifetime;
}

public class AshDebrisEffect : CSimpleEmitter
{
	public const int ASH_PARTICLE_NOISE = 0x4;

	public AshDebrisEffect( string pDebugName ) : base( pDebugName ) { }

	public static new AshDebrisEffect Create( string pDebugName )
	{
		return new AshDebrisEffect( pDebugName );
	}

	protected override float UpdateAlpha( SimpleParticle pParticle )
	{
		return ((float)pParticle.m_uchStartAlpha / 255.0f) * (float)Math.Sin( Math.PI * (pParticle.m_flLifetime / pParticle.m_flDieTime) );
	}

	protected override float UpdateRoll( SimpleParticle pParticle, float timeDelta )
	{
		float flRoll = base.UpdateRoll( pParticle, timeDelta );

		if ( (pParticle.m_iFlags & ASH_PARTICLE_NOISE) != 0 )
		{
			Vector vTempEntVel = pParticle.m_vecVelocity;
			float fastFreq = (float)Wire.Gmod.GmodWorld.Current.CurTime * 1.5f;

			float s = MathF.Sin( fastFreq );

			pParticle.m_Pos = pParticle.m_Pos + new Vector(
				vTempEntVel.X * timeDelta * s,
				vTempEntVel.Y * timeDelta * s, 0 );
		}

		return flRoll;
	}
}

public class SnowFallEffect : CSimpleEmitter
{
	public SnowFallEffect( string pDebugName ) : base( pDebugName ) { }
	public static new SnowFallEffect Create( string pDebugName )
	{
		return new SnowFallEffect( pDebugName );
	}

	protected override void UpdateVelocity( SimpleParticle pParticle, float timeDelta )
	{
		float flSpeed = pParticle.m_vecVelocity.Length();
		pParticle.m_vecVelocity = flSpeed > 0 ? pParticle.m_vecVelocity / flSpeed : pParticle.m_vecVelocity; // VectorNormalize
		flSpeed -= timeDelta;

		pParticle.m_vecVelocity.X += ClientRandom.RandomFloat( -0.025f, 0.025f );
		pParticle.m_vecVelocity.Y += ClientRandom.RandomFloat( -0.025f, 0.025f );
		float l = pParticle.m_vecVelocity.Length();
		if ( l > 0 ) pParticle.m_vecVelocity /= l; // VectorNormalize

		pParticle.m_vecVelocity *= flSpeed;

		EnvWindShared.GetWindspeedAtTime( (float)Wire.Gmod.GmodWorld.Current.CurTime, out Vector vecWindVelocity );
		pParticle.m_vecVelocity += (vecWindVelocity * CEffectsVars.r_SnowWindScale.GetFloat());
	}

	public override void SimulateParticles( CParticleSimulateIterator pIterator )
	{
		float timeDelta = pIterator.GetTimeDelta();

		SimpleParticle pParticle = (SimpleParticle)pIterator.GetFirst();
		while ( pParticle != null )
		{
			//Update velocity
			UpdateVelocity( pParticle, timeDelta );
			pParticle.m_Pos += pParticle.m_vecVelocity * timeDelta;

			//Should this particle die?
			pParticle.m_flLifetime += timeDelta;
			UpdateRoll( pParticle, timeDelta );

			if ( pParticle.m_flLifetime >= pParticle.m_flDieTime )
			{
				pIterator.RemoveParticle( pParticle );
			}
			else if ( !CClient_Precipitation.IsInAir( pParticle.m_Pos ) )
			{
				pIterator.RemoveParticle( pParticle );
			}

			pParticle = (SimpleParticle)pIterator.GetNext();
		}
	}

	public int GetParticleCount()
	{
		return GetBinding().GetNumActiveParticles();
	}

	public void SetBounds( Vector vecMin, Vector vecMax )
	{
		GetBinding().SetBBox( vecMin, vecMax, true );
	}

	public bool IsTransparent() { return false; }
}

public class CClient_Precipitation
{
	public const float SNOW_SPEED = 80.0f;
	public const float RAIN_SPEED = 425.0f;

	public const float RAIN_TRACER_WIDTH = 0.35f;
	public const float SNOW_TRACER_WIDTH = 0.7f;

	public static Vector g_vSplashColor = new( 0.5f, 0.5f, 0.5f );
	public static float g_flSplashScale = 0.15f;
	public static float g_flSplashLifetime = 0.5f;
	public static float g_flSplashAlpha = 0.3f;

	public static float GUST_INTERVAL_MIN = 1;
	public static float GUST_INTERVAL_MAX = 2;

	public static float GUST_LIFETIME_MIN = 1;
	public static float GUST_LIFETIME_MAX = 3;

	public static float MIN_SCREENSPACE_RAIN_WIDTH = 1;

	public static readonly List<CClient_Precipitation> g_Precipitations = new();

	static Vector s_WindVector;			// Stores the wind speed vector

	readonly CPrecipitation m_pServer;	// DT_Precipitation: the entity the client class receives
	string m_MatHandle;	// material used (name)

	float[] m_Color = new float[4];		// precip color
	float m_Lifetime;		// Precip lifetime
	float m_InitialRamp;	// Initial ramp value
	float m_Speed;		// Precip speed
	float m_Width;		// Tracer width
	float m_Remainder;	// particles we should render next time
	PrecipitationType_t m_nPrecipType => m_pServer.m_nPrecipType;	// Precip type
	float m_flHalfScreenWidth;	// Precalculated each frame.

	float m_flDensity;

	readonly List<CPrecipitationParticle> m_Particles = new();
	readonly List<Vector> m_Splashes = new();

	AshDebrisEffect m_pAshEmitter;
	readonly TimedEvent m_tAshParticleTimer = new();
	readonly TimedEvent m_tAshParticleTraceTimer = new();
	bool m_bActiveAshEmitter;
	Vector m_vAshSpawnOrigin;

	int m_iAshCount;

	public CClient_Precipitation( CPrecipitation server )
	{
		m_pServer = server;
		m_MatHandle = null;
		m_flHalfScreenWidth = 1;

		g_Precipitations.Add( this );
	}

	// ~CClient_Precipitation
	public void Release()
	{
		g_Precipitations.Remove( this );
		CSnowFallManager.SnowFallManagerDestroy();
	}

	public Vector WorldAlignMins() => ClientView.V( m_pServer.GetAbsOrigin() + m_pServer.OBBMins() );
	public Vector WorldAlignMaxs() => ClientView.V( m_pServer.GetAbsOrigin() + m_pServer.OBBMaxs() );
	public CPrecipitation ServerEntity => m_pServer;

	// determines if a weather particle has hit something other than air
	public static bool IsInAir( Vector position )
	{
		int contents = ClientEngineTrace.GetPointContents( position );
		return (contents & ClientEngineTrace.CONTENTS_SOLID) == 0;
	}

	public void OnDataChanged( bool created )
	{
		// Simulate every frame.
		if ( created )
		{
			// SetNextClientThink( CLIENT_THINK_ALWAYS ): ClientEffects.Frame thinks every registered entity every frame.
			if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_SNOWFALL )
			{
				CSnowFallManager.SnowFallManagerCreate( this );
			}
		}

		m_flDensity = RemapVal( m_pServer.m_clrRender.a, 0, 255, 0, 0.001f );
	}

	public static float RemapVal( float val, float A, float B, float C, float D )
	{
		if ( A == B )
			return val >= B ? D : C;
		return C + (D - C) * (val - A) / (B - A);
	}

	public void ClientThink( float frametime )
	{
		Simulate( frametime );
	}

	//
	// Utility methods for the various simulation functions
	//
	bool SimulateRain( CPrecipitationParticle pParticle, float dt )
	{
		if ( GetRemainingLifetime( pParticle ) < 0.0f )
			return false;

		Vector vOldPos = pParticle.m_Pos;

		// Update position
		pParticle.m_Pos += dt * pParticle.m_Velocity;

		// wind blows rain around
		for ( int i = 0; i < 2; i++ )
		{
			float vel = i == 0 ? pParticle.m_Velocity.X : pParticle.m_Velocity.Y;
			float wind = i == 0 ? s_WindVector.X : s_WindVector.Y;
			if ( vel < wind )
			{
				vel += (5 / pParticle.m_Mass);

				// clamp
				if ( vel > wind )
					vel = wind;
			}
			else if ( vel > wind )
			{
				vel -= (5 / pParticle.m_Mass);

				// clamp.
				if ( vel < wind )
					vel = wind;
			}
			if ( i == 0 ) pParticle.m_Velocity.X = vel; else pParticle.m_Velocity.Y = vel;
		}

		// No longer in the air? punt.
		if ( !IsInAir( pParticle.m_Pos ) )
		{
			// Possibly make a splash if we hit a water surface and it's in front of the view.
			if ( m_Splashes.Count < 20 )
			{
				if ( ClientRandom.RandomInt( 0, 100 ) < CEffectsVars.r_RainSplashPercentage.GetInt() )
				{
					var trace = ClientView.UTIL_TraceLine( vOldPos, pParticle.m_Pos, ClientView.MASK_WATER, null );
					if ( trace.fraction < 1 )
					{
						m_Splashes.Add( trace.endpos );
					}
				}
			}

			// Tell the framework it's time to remove the particle from the list
			return false;
		}

		// We still want this particle
		return true;
	}

	bool SimulateSnow( CPrecipitationParticle pParticle, float dt )
	{
		if ( IsInAir( pParticle.m_Pos ) )
		{
			// Update position
			pParticle.m_Pos += dt * pParticle.m_Velocity;

			// wind blows rain around
			for ( int i = 0; i < 2; i++ )
			{
				float vel = i == 0 ? pParticle.m_Velocity.X : pParticle.m_Velocity.Y;
				float wind = i == 0 ? s_WindVector.X : s_WindVector.Y;
				if ( vel < wind )
				{
					vel += (5.0f / pParticle.m_Mass);

					// accelerating flakes get a trail
					pParticle.m_Ramp = 0.5f;

					// clamp
					if ( vel > wind )
						vel = wind;
				}
				else if ( vel > wind )
				{
					vel -= (5.0f / pParticle.m_Mass);

					// accelerating flakes get a trail
					pParticle.m_Ramp = 0.5f;

					// clamp.
					if ( vel < wind )
						vel = wind;
				}
				if ( i == 0 ) pParticle.m_Velocity.X = vel; else pParticle.m_Velocity.Y = vel;
			}

			return true;
		}

		// Kill the particle immediately!
		return false;
	}

	public void Simulate( float dt )
	{
		// NOTE: When client-side prechaching works, we need to remove this
		Precache();

		m_flHalfScreenWidth = ClientView.ScreenWidth() / 2;

		// Our sim methods needs dt	and wind vector
		if ( dt != 0 )
		{
			ComputeWindVector();
		}

		if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_ASH )
		{
			CreateAshParticle();
			return;
		}

		// The snow fall manager handles the simulation.
		if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_SNOWFALL )
			return;

		// calculate the max amount of time it will take this flake to fall.
		// This works if we assume the wind doesn't have a z component
		// (r_RainHack is 0, see the header: GetClientWorldEntity()->m_WorldMaxs / m_WorldMins is the other branch)
		m_Lifetime = (WorldAlignMaxs().Z - WorldAlignMins().Z) / m_Speed;

		if ( CEffectsVars.r_RainSimulate.GetInt() == 0 )
			return;

		// Emit new particles
		EmitParticles( dt );

		// Simulate all the particles.
		if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_RAIN )
		{
			for ( int i = 0; i < m_Particles.Count; )
			{
				if ( !SimulateRain( m_Particles[i], dt ) )
					m_Particles.RemoveAt( i );
				else
					i++;
			}
		}
		else if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_SNOW )
		{
			for ( int i = 0; i < m_Particles.Count; )
			{
				if ( !SimulateSnow( m_Particles[i], dt ) )
					m_Particles.RemoveAt( i );
				else
					i++;
			}
		}
	}

	// tracer rendering
	void RenderParticle( CPrecipitationParticle pParticle, CMeshBuilder mb )
	{
		float scale;

		if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_ASH )
			return;

		if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_SNOWFALL )
			return;

		var mgr = CParticleMgr.ParticleMgr();

		// make streaks 0.1 seconds long, but prevent from going past end
		float lifetimeRemaining = GetRemainingLifetime( pParticle );
		if ( lifetimeRemaining >= GetLength() )
			scale = GetLength() * pParticle.m_Ramp;
		else
			scale = lifetimeRemaining * pParticle.m_Ramp;

		// NOTE: We need to do everything in screen space
		Vector start = mgr.TransformToView( pParticle.m_Pos );
		if ( start.Z > -1 )
			return;

		Vector delta = mgr.TransformDirToView( pParticle.m_Velocity );

		// give a spiraling pattern to snow particles
		if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_SNOW )
		{
			if ( pParticle.m_Mass > 1.0f )
			{
				float ang = (float)Wire.Gmod.GmodWorld.Current.CurTime * MathF.PI * (1 + pParticle.m_Mass * 0.1f) + pParticle.m_Mass * 5.0f;
				float s = MathF.Sin( ang ), c = MathF.Cos( ang );

				// only spiral particles with a mass > 1, so some fall straight down
				Vector spiral = new( 28 * c, 28 * s, 0.0f );

				Vector camSpiral = mgr.TransformDirToView( spiral );

				// X and Y are measured in world space; need to convert to camera space
				start += camSpiral;
				delta += camSpiral;
			}

			// shrink the trails on spiraling flakes.
			pParticle.m_Ramp = 0.3f;
		}

		delta.X *= scale;
		delta.Y *= scale;
		delta.Z *= scale;

		// See c_tracer.* for this method
		float flAlpha = CEffectsVars.r_rainalpha.GetFloat();
		float flWidth = GetWidth();

		float flScreenSpaceWidth = flWidth * m_flHalfScreenWidth / -start.Z;
		if ( flScreenSpaceWidth < MIN_SCREENSPACE_RAIN_WIDTH )
		{
			// Make the rain tracer at least the min size, but fade its alpha the smaller it gets.
			flAlpha *= flScreenSpaceWidth / MIN_SCREENSPACE_RAIN_WIDTH;
			flWidth = MIN_SCREENSPACE_RAIN_WIDTH * -start.Z / m_flHalfScreenWidth;
		}
		flAlpha = MathF.Pow( flAlpha, CEffectsVars.r_rainalphapow.GetFloat() );

		float[] flColor = { 1, 1, 1, flAlpha };
		CTracer.Tracer_Draw( mb, start, delta, flWidth, flColor, 1 );
	}

	void CreateWaterSplashes()
	{
		var mgr = CParticleMgr.ParticleMgr();
		for ( int i = 0; i < m_Splashes.Count; i++ )
		{
			Vector vSplash = m_Splashes[i];

			if ( Vector.Dot( mgr.m_ViewForward, vSplash - mgr.m_ViewOrigin ) > 1 )
			{
				// FX_WaterRipple( vSplash, g_flSplashScale, &g_vSplashColor, g_flSplashLifetime, g_flSplashAlpha ); GAP, see the header
			}
		}
		m_Splashes.Clear();
	}

	/// <summary>Render(): the tracer quads of this entity in view space, added to the vertex list of its material.</summary>
	public void Render( Func<string, List<ParticleVertex>> sink )
	{
		if ( CEffectsVars.r_DrawRain.GetInt() == 0 )
			return;

		// (CurrentViewID() == VIEW_MONITOR, reflection / refraction draw flags: the client glue draws the main view only.)

		if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_ASH )
			return;

		if ( m_nPrecipType == PrecipitationType_t.PRECIPITATION_TYPE_SNOWFALL )
			return;

		// Create any queued up water splashes.
		CreateWaterSplashes();

		// Draw all the rain tracers.
		var mb = new CMeshBuilder( sink( m_MatHandle ) );
		foreach ( var p in m_Particles )
		{
			RenderParticle( p, mb );
		}
	}

	public static void DrawPrecipitation( Func<string, List<ParticleVertex>> sink )
	{
		for ( int i = 0; i < g_Precipitations.Count; i++ )
		{
			g_Precipitations[i].Render( sink );
		}
	}

	// Precache data
	void Precache()
	{
		if ( m_MatHandle == null )
		{
			// Compute precipitation emission speed
			switch ( m_nPrecipType )
			{
				case PrecipitationType_t.PRECIPITATION_TYPE_SNOW:
					m_Speed = SNOW_SPEED;
					m_MatHandle = "particle/snow";
					m_InitialRamp = 0.6f;
					m_Width = SNOW_TRACER_WIDTH;
					break;

				case PrecipitationType_t.PRECIPITATION_TYPE_RAIN:
					m_Speed = RAIN_SPEED;
					m_MatHandle = "particle/rain";
					m_InitialRamp = 1.0f;
					m_Color[3] = 1.0f;	// make translucent
					m_Width = RAIN_TRACER_WIDTH;
					break;
				default:
					m_MatHandle = ""; // (the C++ leaves m_MatHandle NULL and runs Precache again each frame: nothing else is set)
					m_InitialRamp = 1.0f;
					m_Color[3] = 1.0f;	// make translucent
					break;
			}

			// Store off the color
			m_Color[0] = 1.0f;
			m_Color[1] = 1.0f;
			m_Color[2] = 1.0f;
		}
	}

	// Gets the tracer width and speed
	float GetWidth() => CEffectsVars.s_rainwidth.GetFloat();
	float GetLength() => CEffectsVars.s_rainlength.GetFloat();
	float GetSpeed() => CEffectsVars.s_rainspeed.GetFloat();

	// Gets the remaining lifetime of the particle
	float GetRemainingLifetime( CPrecipitationParticle pParticle )
	{
		float timeSinceSpawn = (float)Wire.Gmod.GmodWorld.Current.CurTime - pParticle.m_SpawnTime;
		return m_Lifetime - timeSinceSpawn;
	}

	// Creates a particle
	CPrecipitationParticle CreateParticle()
	{
		var pParticle = new CPrecipitationParticle();
		m_Particles.Add( pParticle );

		pParticle.m_SpawnTime = (float)Wire.Gmod.GmodWorld.Current.CurTime;
		pParticle.m_Ramp = m_InitialRamp;

		return pParticle;
	}

	// Compute the emission area
	bool ComputeEmissionArea( out Vector origin, out Vector size )
	{
		origin = default;
		size = default; // Vector2D in the C++: X, Y

		// FIXME: Compute the precipitation area based on computational power
		float emissionSize = CEffectsVars.r_RainRadius.GetFloat();	// size of box to emit particles in

		Vector vMins = WorldAlignMins();
		Vector vMaxs = WorldAlignMaxs();

		// calculate a volume around the player to snow in. Intersect this big magic
		// box around the player with the volume of the current environmental ent.
		Entity pPlayer = ClientView.GetLocalPlayer();
		if ( pPlayer == null )
			return false;

		// Determine how much time it'll take a falling particle to hit the player
		Vector playerOrigin = ClientView.GetAbsOrigin( pPlayer );
		float emissionHeight = MathF.Min( vMaxs.Z, playerOrigin.Z + 512 );
		float distToFall = emissionHeight - playerOrigin.Z;
		float fallTime = distToFall / GetSpeed();

		// Based on the windspeed, figure out the center point of the emission
		float cx = playerOrigin.X - fallTime * s_WindVector.X;
		float cy = playerOrigin.Y - fallTime * s_WindVector.Y;

		float lox = cx - emissionSize * 0.5f;
		float loy = cy - emissionSize * 0.5f;
		float hix = lox + emissionSize;
		float hiy = loy + emissionSize;

		// Cull non-intersecting.
		if ( (vMaxs.X < lox) || (vMaxs.Y < loy) ||
			 (vMins.X > hix) || (vMins.Y > hiy) )
			return false;

		origin.X = MathF.Max( vMins.X, lox );
		origin.Y = MathF.Max( vMins.Y, loy );
		origin.Z = emissionHeight;

		hix = MathF.Min( vMaxs.X, hix );
		hiy = MathF.Min( vMaxs.Y, hiy );

		size.X = hix - origin.X;
		size.Y = hiy - origin.Y;

		return true;
	}

	static Vector RandomVector( float minVal, float maxVal )
	{
		return new Vector( ClientRandom.RandomFloat( minVal, maxVal ), ClientRandom.RandomFloat( minVal, maxVal ), ClientRandom.RandomFloat( minVal, maxVal ) );
	}

	void CreateAshParticle()
	{
		// Make sure the emitter is setup
		if ( m_pAshEmitter == null )
		{
			if ( (m_pAshEmitter = AshDebrisEffect.Create( "ashtray" )) == null )
				return;

			m_tAshParticleTimer.Init( 192 );
			m_tAshParticleTraceTimer.Init( 15 );
			m_bActiveAshEmitter = false;
			m_iAshCount = 0;
		}

		Entity pPlayer = ClientView.GetLocalPlayer();

		if ( pPlayer == null )
			return;

		Vector vForward = ClientView.Forward( pPlayer );
		vForward.Z = 0.0f;

		float curTime = (float)Gmod.Gmod.FrameTime();

		Vector absmins = WorldAlignMins();
		Vector absmaxs = WorldAlignMaxs();

		//15 Traces a second.
		while ( m_tAshParticleTraceTimer.NextEvent( ref curTime ) )
		{
			Vector vTraceStart = ClientView.EyePosition( pPlayer );
			Vector vTraceEnd = ClientView.EyePosition( pPlayer ) + vForward * ClientView.MAX_TRACE_LENGTH;

			var tr = ClientView.UTIL_TraceLine( vTraceStart, vTraceEnd, ClientView.MASK_SHOT_HULL & (~ClientEngineTrace.CONTENTS_GRATE), pPlayer );

			//debugoverlay->AddLineOverlay( vTraceStart, tr.endpos, 255, 0, 0, 0, 0.2 );

			if ( tr.fraction != 1.0f )
			{
				// UTIL_TraceModel( vTraceStart, tr.endpos, Vector( -1, -1, -1 ), Vector( 1, 1, 1 ), this, COLLISION_GROUP_NONE, &tr2 ); GAP: the hull is a line
				var tr2 = ClientEngineTrace.TraceModel( ModelIndex(), vTraceStart, tr.endpos );
				bool tr2_m_pEnt_is_this = tr2.fraction < 1 || tr2.startsolid;

				if ( tr2_m_pEnt_is_this )
				{
					m_bActiveAshEmitter = true;

					if ( tr2.startsolid == false )
					{
						m_vAshSpawnOrigin = vTraceStart + (tr.endpos - vTraceStart) * tr2.fraction + vForward * 256; // tr2.endpos + vForward * 256
					}
					else
					{
						m_vAshSpawnOrigin = vTraceStart;
					}
				}
				else
				{
					m_bActiveAshEmitter = false;
				}
			}
		}

		if ( m_bActiveAshEmitter == false )
			return;

		Vector vecVelocity = ClientView.GetAbsVelocity( pPlayer );

		float flVelocity = vecVelocity.Length();
		if ( flVelocity > 0 ) vecVelocity /= flVelocity; // VectorNormalize
		Vector offset = m_vAshSpawnOrigin;

		m_pAshEmitter.SetSortOrigin( offset );

		PMaterialHandle[] hMaterial = new PMaterialHandle[4];
		hMaterial[0] = CParticleMgr.ParticleMgr().GetPMaterial( "effects/fleck_ash1" );
		hMaterial[1] = CParticleMgr.ParticleMgr().GetPMaterial( "effects/fleck_ash2" );
		hMaterial[2] = CParticleMgr.ParticleMgr().GetPMaterial( "effects/fleck_ash3" );
		hMaterial[3] = CParticleMgr.ParticleMgr().GetPMaterial( "effects/ember_swirling001" );

		SimpleParticle pParticle;

		Vector vSpawnOrigin = Vector.Zero;

		if ( flVelocity > 0 )
		{
			vSpawnOrigin = (vForward * 256) + (vecVelocity * (flVelocity * 2));
		}

		// Add as many particles as we need
		while ( m_tAshParticleTimer.NextEvent( ref curTime ) )
		{
			int iRandomAltitude = ClientRandom.RandomInt( 0, 128 );

			offset = m_vAshSpawnOrigin + vSpawnOrigin + RandomVector( -256, 256 );
			offset.Z = m_vAshSpawnOrigin.Z + iRandomAltitude;

			if ( offset.X > absmaxs.X
				|| offset.Y > absmaxs.Y
				|| offset.Z > absmaxs.Z
				|| offset.X < absmins.X
				|| offset.Y < absmins.Y
				|| offset.Z < absmins.Z )
				continue;

			m_iAshCount++;

			bool bEmberTime = false;

			if ( m_iAshCount >= 250 )
			{
				bEmberTime = true;
				m_iAshCount = 0;
			}

			int iRandom = ClientRandom.RandomInt( 0, 2 );

			if ( bEmberTime == true )
			{
				offset = m_vAshSpawnOrigin + (vForward * 256) + RandomVector( -128, 128 );
				offset.Z = ClientView.EyePosition( pPlayer ).Z + ClientRandom.RandomFloat( -16, 64 );

				iRandom = 3;
			}

			pParticle = (SimpleParticle)m_pAshEmitter.AddParticle( CParticleMgr.PARTICLE_SIZE, hMaterial[iRandom], offset, () => new SimpleParticle() );

			if ( pParticle == null )
				continue;

			pParticle.m_flLifetime = 0.0f;
			pParticle.m_flDieTime = RemapVal( iRandomAltitude, 0, 128, 4, 8 );

			if ( bEmberTime == true )
			{
				Vector vGoal = ClientView.EyePosition( pPlayer ) + RandomVector( -64, 64 );
				Vector vDir = vGoal - offset;
				float dl = vDir.Length();
				if ( dl > 0 ) vDir /= dl; // VectorNormalize

				pParticle.m_vecVelocity = vDir * 75;
				pParticle.m_flDieTime = 2.5f;
			}
			else
			{
				pParticle.m_vecVelocity = new Vector( ClientRandom.RandomFloat( -20.0f, 20.0f ), ClientRandom.RandomFloat( -20.0f, 20.0f ), ClientRandom.RandomFloat( -10, -15 ) );
			}

			float color = ClientRandom.RandomInt( 125, 225 );
			pParticle.m_uchColor[0] = (byte)color;
			pParticle.m_uchColor[1] = (byte)color;
			pParticle.m_uchColor[2] = (byte)color;

			pParticle.m_uchStartSize = 1;
			pParticle.m_uchEndSize = 1;

			pParticle.m_uchStartAlpha = 255;

			pParticle.m_flRoll = ClientRandom.RandomInt( 0, 360 );
			pParticle.m_flRollDelta = ClientRandom.RandomFloat( -0.15f, 0.15f );

			pParticle.m_iFlags = (byte)SimpleParticleFlag_t.SIMPLE_PARTICLE_FLAG_WINDBLOWN;

			if ( ClientRandom.RandomInt( 0, 10 ) <= 1 )
			{
				pParticle.m_iFlags |= AshDebrisEffect.ASH_PARTICLE_NOISE;
			}
		}
	}

	/// <summary>The "*N" index of the entity's brush model (what UTIL_TraceModel clips against).</summary>
	public int ModelIndex()
	{
		var n = m_pServer.GetModelName();
		return n != null && n.StartsWith( '*' ) && int.TryParse( n.AsSpan( 1 ), out var i ) ? i : -1;
	}

	void CreateRainOrSnowParticle( Vector vSpawnPosition, Vector vVelocity )
	{
		// Create the particle
		CPrecipitationParticle p = CreateParticle();
		if ( p == null )
			return;

		p.m_Velocity = vVelocity;
		p.m_Pos = vSpawnPosition;

		p.m_Velocity.X += ClientRandom.RandomFloat( -CEffectsVars.r_RainSideVel.GetInt(), CEffectsVars.r_RainSideVel.GetInt() );
		p.m_Velocity.Y += ClientRandom.RandomFloat( -CEffectsVars.r_RainSideVel.GetInt(), CEffectsVars.r_RainSideVel.GetInt() );

		p.m_Mass = ClientRandom.RandomFloat( 0.5f, 1.5f );
	}

	// emit the precipitation particles
	void EmitParticles( float fTimeDelta )
	{
		Entity pPlayer = ClientView.GetLocalPlayer();
		if ( pPlayer == null )
			return;
		Vector vPlayerCenter = ClientView.WorldSpaceCenter( pPlayer );

		// Compute where to emit
		if ( !ComputeEmissionArea( out Vector org, out Vector size ) )
			return;

		// clamp this to prevent creating a bunch of rain or snow at one time.
		if ( fTimeDelta > 0.075f )
			fTimeDelta = 0.075f;

		// FIXME: Compute the precipitation density based on computational power
		float density = m_flDensity;

		if ( density > 0.01f )
			density = 0.01f;

		// Compute number of particles to emit based on precip density and emission area and dt
		float fParticles = size.X * size.Y * density * fTimeDelta + m_Remainder;
		int cParticles = (int)fParticles;
		m_Remainder = fParticles - cParticles;

		// calculate the max amount of time it will take this flake to fall.
		// This works if we assume the wind doesn't have a z component
		Vector vel = s_WindVector;
		vel.Z -= GetSpeed();

		// Emit all the particles
		for ( int i = 0; i < cParticles; i++ )
		{
			Vector vParticlePos = org;
			vParticlePos.X += size.X * ClientRandom.RandomFloat( 0, 1 );
			vParticlePos.Y += size.Y * ClientRandom.RandomFloat( 0, 1 );

			// Figure out where the particle should lie in Z by tracing a line from the player's height up to the
			// desired height and making sure it doesn't hit a wall.
			Vector vPlayerHeight = vParticlePos;
			vPlayerHeight.Z = vPlayerCenter.Z;

			var trace = ClientView.UTIL_TraceLine( vPlayerHeight, vParticlePos, ClientView.MASK_SOLID_BRUSHONLY, null );
			if ( trace.fraction < 1 )
			{
				// If we hit a brush, then don't spawn the particle.
				if ( trace.sky )	// trace.surface.flags & SURF_SKY
				{
					vParticlePos = trace.endpos;
				}
				else
				{
					continue;
				}
			}

			CreateRainOrSnowParticle( vParticlePos, vel );
		}
	}

	// Computes the wind vector
	static void ComputeWindVector()
	{
		// Compute the wind direction
		float yaw = CEffectsVars.cl_winddir.GetFloat();	// used to turn wind yaw direction into a vector

		// Randomize the wind angle and speed slightly to get us a little variation
		yaw = yaw + ClientRandom.RandomFloat( -10, 10 );
		float windspeed = CEffectsVars.cl_windspeed.GetFloat() * (1.0f + ClientRandom.RandomFloat( -0.2f, 0.2f ));

		// AngleVectors( QAngle( 0, yaw, 0 ), &s_WindVector ) * windspeed
		float yr = yaw * MathF.PI / 180.0f;
		s_WindVector = new Vector( MathF.Cos( yr ), MathF.Sin( yr ), 0 ) * windspeed;
	}
}

public class CSnowFallManager
{
	// Snow Effect
	const int SNOWFALL_NONE = 0, SNOWFALL_AROUND_PLAYER = 1, SNOWFALL_IN_ENTITY = 2;

	const int MAX_SNOW_PARTICLES = 500;
	const int MAX_SNOW_LIST = 32;

	static CSnowFallManager s_pSnowFallMgr = null;

	readonly TimedEvent m_tSnowFallParticleTimer = new();
	readonly TimedEvent m_tSnowFallParticleTraceTimer = new();

	int m_iSnowFallArea;
	SnowFallEffect m_pSnowFallEmitter;
	Vector m_vecSnowFallEmitOrigin;
	float m_flSnowRadius;

	Vector m_vecMin;
	Vector m_vecMax;

	int m_nActiveSnowCount;
	readonly int[] m_aActiveSnow = new int[MAX_SNOW_LIST];

	bool m_bRayParticles;

	class SnowFall_t
	{
		public PMaterialHandle m_hMaterial;
		public CClient_Precipitation m_pEntity;
		public SnowFallEffect m_pEffect;
		public Vector m_vecMin;
		public Vector m_vecMax;
	}

	readonly List<SnowFall_t> m_aSnow = new();

	public bool IsTransparent() { return false; }

	public CSnowFallManager()
	{
		m_iSnowFallArea = SNOWFALL_NONE;
		m_pSnowFallEmitter = null;
		m_vecSnowFallEmitOrigin = Vector.Zero;
		m_flSnowRadius = 0.0f;
		m_vecMin = new Vector( float.MaxValue );
		m_vecMax = new Vector( float.Epsilon ); // FLT_MIN is the smallest positive float: the C++ initialises the max with it (not -FLT_MAX)
		m_nActiveSnowCount = 0;
		m_aSnow.Clear();
	}

	public bool CreateEmitter()
	{
		return CreateSnowFallEmitter();
	}

	public void SpawnClientEntity()
	{
		m_tSnowFallParticleTimer.Init( 500 );
		m_tSnowFallParticleTraceTimer.Init( 6 );
		m_iSnowFallArea = SNOWFALL_NONE;

		// Have the Snow Fall Manager think for all the snow fall entities.
		// SetNextClientThink( CLIENT_THINK_ALWAYS ): ClientEffects.Frame
	}

	bool CreateSnowFallEmitter()
	{
		if ( (m_pSnowFallEmitter = SnowFallEffect.Create( "snowfall" )) == null )
			return false;

		return true;
	}

	public void ClientThink( float frametime )
	{
		if ( !CEffectsVars.r_SnowEnable.GetBool() )
			return;

		// Make sure we have a snow fall emitter.
		if ( m_pSnowFallEmitter == null )
		{
			if ( !CreateSnowFallEmitter() )
				return;
		}

		CreateSnowFall( frametime );
	}

	public void AddSnowFallEntity( CClient_Precipitation pSnowEntity )
	{
		if ( pSnowEntity == null )
			return;

		int nSnowCount = m_aSnow.Count;
		int iSnow;
		for ( iSnow = 0; iSnow < nSnowCount; ++iSnow )
		{
			if ( m_aSnow[iSnow].m_pEntity == pSnowEntity )
				break;
		}

		if ( iSnow != nSnowCount )
			return;

		var snow = new SnowFall_t();
		m_aSnow.Add( snow );
		iSnow = m_aSnow.Count - 1;
		snow.m_pEntity = pSnowEntity;
		snow.m_pEffect = SnowFallEffect.Create( "snowfall" );
		snow.m_hMaterial = CParticleMgr.ParticleMgr().GetPMaterial( "particle/snow" );

		snow.m_vecMin = pSnowEntity.WorldAlignMins();
		snow.m_vecMax = pSnowEntity.WorldAlignMaxs();

		UpdateBounds( snow.m_vecMin, snow.m_vecMax );
	}

	void UpdateBounds( Vector vecSnowMin, Vector vecSnowMax )
	{
		if ( vecSnowMin.X < m_vecMin.X ) m_vecMin.X = vecSnowMin.X;
		if ( vecSnowMax.X > m_vecMax.X ) m_vecMax.X = vecSnowMax.X;
		if ( vecSnowMin.Y < m_vecMin.Y ) m_vecMin.Y = vecSnowMin.Y;
		if ( vecSnowMax.Y > m_vecMax.Y ) m_vecMax.Y = vecSnowMax.Y;
		if ( vecSnowMin.Z < m_vecMin.Z ) m_vecMin.Z = vecSnowMin.Z;
		if ( vecSnowMax.Z > m_vecMax.Z ) m_vecMax.Z = vecSnowMax.Z;

		m_pSnowFallEmitter.SetBounds( m_vecMin, m_vecMax );
	}

	int StandingInSnowVolume( Vector vecPoint )
	{
		int nSnowCount = m_aSnow.Count;
		for ( int iSnow = 0; iSnow < nSnowCount; ++iSnow )
		{
			// UTIL_TraceModel( vecPoint, vecPoint, vec3_origin, vec3_origin, m_aSnow[iSnow].m_pEntity, COLLISION_GROUP_NONE, &traceSnow );
			var traceSnow = ClientEngineTrace.TraceModel( m_aSnow[iSnow].m_pEntity.ModelIndex(), vecPoint, vecPoint );
			if ( traceSnow.startsolid )
				return iSnow;
		}

		return -1;
	}

	// collisionutils.h
	static bool IsBoxIntersectingSphere( Vector boxMin, Vector boxMax, Vector center, float radius )
	{
		// Find the point on the box closest to the sphere center.
		float dmin = 0;
		for ( int i = 0; i < 3; i++ )
		{
			float c = i == 0 ? center.X : i == 1 ? center.Y : center.Z;
			float lo = i == 0 ? boxMin.X : i == 1 ? boxMin.Y : boxMin.Z;
			float hi = i == 0 ? boxMax.X : i == 1 ? boxMax.Y : boxMax.Z;
			if ( c < lo ) dmin += (c - lo) * (c - lo);
			else if ( c > hi ) dmin += (c - hi) * (c - hi);
		}
		return dmin <= radius * radius;
	}

	// IntersectRayWithBox( vecEyePos, vecNewForward, mins, maxs, 0.325f, &trace ): trace.fraction < 1 when the ray enters the box (collisionutils.cpp)
	static float IntersectRayWithBoxFraction( Vector origin, Vector delta, Vector boxMin, Vector boxMax, float flTolerance )
	{
		float tmin = -1e30f, tmax = 1e30f;
		for ( int i = 0; i < 3; i++ )
		{
			float o = i == 0 ? origin.X : i == 1 ? origin.Y : origin.Z;
			float d = i == 0 ? delta.X : i == 1 ? delta.Y : delta.Z;
			float lo = (i == 0 ? boxMin.X : i == 1 ? boxMin.Y : boxMin.Z) - flTolerance;
			float hi = (i == 0 ? boxMax.X : i == 1 ? boxMax.Y : boxMax.Z) + flTolerance;
			if ( MathF.Abs( d ) < 1e-8f )
			{
				if ( o < lo || o > hi ) return 1.0f;
				continue;
			}
			float t1 = (lo - o) / d, t2 = (hi - o) / d;
			if ( t1 > t2 ) (t1, t2) = (t2, t1);
			tmin = MathF.Max( tmin, t1 );
			tmax = MathF.Min( tmax, t2 );
			if ( tmin > tmax ) return 1.0f;
		}
		if ( tmax < 0 ) return 1.0f;
		return tmin < 0 ? 0.0f : tmin; // the ray starts inside: fraction 0
	}

	void FindSnowVolumes( Vector vecCenter, float flRadius, Vector vecEyePos, Vector vecForward )
	{
		// Reset.
		m_nActiveSnowCount = 0;
		m_bRayParticles = false;

		int nSnowCount = m_aSnow.Count;
		for ( int iSnow = 0; iSnow < nSnowCount; ++iSnow )
		{
			// Check to see if the volume is in the PVS.
			bool bInPVS = true; // g_pClientLeafSystem->IsRenderableInPVS( ... ) GAP
			if ( !bInPVS )
				continue;

			// Check to see if a snow volume is inside the given radius.
			if ( IsBoxIntersectingSphere( m_aSnow[iSnow].m_vecMin, m_aSnow[iSnow].m_vecMax, vecCenter, flRadius ) )
			{
				m_aActiveSnow[m_nActiveSnowCount] = iSnow;
				++m_nActiveSnowCount;
				if ( m_nActiveSnowCount >= MAX_SNOW_LIST )
				{
					break;	// DevWarning( 1, "Max Active Snow Volume Count!\n" )
				}
			}
			// Check to see if a snow volume is outside of the sphere radius, but is along line-of-sight.
			else
			{
				Vector vecNewForward = vecForward * CEffectsVars.r_SnowRayLength.GetFloat();
				vecNewForward.Z = 0.0f;
				float fraction = IntersectRayWithBoxFraction( vecEyePos, vecNewForward, m_aSnow[iSnow].m_vecMin, m_aSnow[iSnow].m_vecMax, 0.325f );
				if ( fraction < 1.0f )
				{
					m_aActiveSnow[m_nActiveSnowCount] = iSnow;
					++m_nActiveSnowCount;
					if ( m_nActiveSnowCount >= MAX_SNOW_LIST )
					{
						break;	// DevWarning( 1, "Max Active Snow Volume Count!\n" )
					}

					m_bRayParticles = true;
				}
			}
		}
	}

	void CreateSnowFall( float frametime )
	{
		// Check to see if we have a local player before starting the snow around a local player.
		Entity pPlayer = ClientView.GetLocalPlayer();
		if ( pPlayer == null )
			return;

		// Get the current frame time.
		float flCurrentTime = frametime;

		// Get the players data to determine where the snow emitter should reside.
		m_vecSnowFallEmitOrigin = ClientView.EyePosition( pPlayer );
		Vector vecForward = ClientView.Forward( pPlayer );
		vecForward.Z = 0.0f;
		Vector vecVelocity = ClientView.GetAbsVelocity( pPlayer );
		float flSpeed = vecVelocity.Length();
		if ( flSpeed > 0 ) vecVelocity /= flSpeed; // VectorNormalize
		m_vecSnowFallEmitOrigin += (vecForward * (64.0f + (flSpeed * 0.4f * CEffectsVars.r_SnowPosScale.GetFloat())));
		m_vecSnowFallEmitOrigin += (vecVelocity * (flSpeed * 1.25f * CEffectsVars.r_SnowSpeedScale.GetFloat()));

		// Check to see if the player is zoomed.
		bool bZoomed = (ClientView.GetFOV( pPlayer ) != ClientView.GetDefaultFOV( pPlayer ));
		float flZoomScale = 1.0f;
		if ( bZoomed )
		{
			flZoomScale = ClientView.GetDefaultFOV( pPlayer ) / ClientView.GetFOV( pPlayer );
			flZoomScale *= 0.5f;
		}

		// Time to test for a snow volume yet?  (Only do this 6 times a second!)
		if ( m_tSnowFallParticleTraceTimer.NextEvent( ref flCurrentTime ) )
		{
			// Reset the active snow emitter.
			m_iSnowFallArea = SNOWFALL_NONE;

			// Set the trace start and the emit origin.
			Vector vecTraceStart = ClientView.EyePosition( pPlayer );

			int iSnowVolume = StandingInSnowVolume( vecTraceStart );
			if ( iSnowVolume != -1 )
			{
				m_flSnowRadius = CEffectsVars.r_SnowInsideRadius.GetFloat() + (flSpeed * 0.5f);
				m_iSnowFallArea = SNOWFALL_AROUND_PLAYER;
			}
			else
			{
				m_flSnowRadius = CEffectsVars.r_SnowOutsideRadius.GetFloat();
			}

			float flRadius = m_flSnowRadius;
			if ( bZoomed )
			{
				if ( m_iSnowFallArea == SNOWFALL_AROUND_PLAYER )
				{
					flRadius = CEffectsVars.r_SnowOutsideRadius.GetFloat() * flZoomScale;
				}
				else
				{
					flRadius *= flZoomScale;
				}
			}

			Vector vecEyePos = ClientView.EyePosition( pPlayer );
			FindSnowVolumes( m_vecSnowFallEmitOrigin, flRadius, vecEyePos, vecForward );
			if ( m_nActiveSnowCount != 0 && m_iSnowFallArea != SNOWFALL_AROUND_PLAYER )
			{
				// We found an active snow emitter.
				m_iSnowFallArea = SNOWFALL_IN_ENTITY;
			}
		}

		if ( m_iSnowFallArea == SNOWFALL_NONE )
			return;

		// Set the origin in the snow emitter.
		m_pSnowFallEmitter.SetSortOrigin( m_vecSnowFallEmitOrigin );

		// Create snow fall particles.
		CreateSnowFallParticles( flCurrentTime, m_flSnowRadius, ClientView.EyePosition( pPlayer ), vecForward, flZoomScale );
	}

	void CreateSnowFallParticles( float flCurrentTime, float flRadius, Vector vecEyePos, Vector vecForward, float flZoomScale )
	{
		// Outside of a snow volume.
		if ( m_iSnowFallArea == SNOWFALL_IN_ENTITY )
		{
			CreateOutsideVolumeSnowParticles( flCurrentTime, flRadius, flZoomScale );
		}
		// Inside of a snow volume.
		else
		{
			CreateInsideVolumeSnowParticles( flCurrentTime, flRadius, vecEyePos, vecForward, flZoomScale );
		}
	}

	void CreateOutsideVolumeSnowParticles( float flCurrentTime, float flRadius, float flZoomScale )
	{
		Vector vecParticleSpawn;

		// Outside of a snow volume.
		int iSnow = 0;
		float flRadiusScaled = flRadius * flZoomScale;
		float flRadius2 = flRadiusScaled * flRadiusScaled;

		// Add as many particles as we need
		while ( m_tSnowFallParticleTimer.NextEvent( ref flCurrentTime ) )
		{
			// Check for a max particle count.
			if ( m_pSnowFallEmitter.GetParticleCount() >= CEffectsVars.r_SnowParticles.GetInt() )
				continue;

			var s = m_aSnow[m_aActiveSnow[iSnow]];
			vecParticleSpawn.X = ClientRandom.RandomFloat( s.m_vecMin.X, s.m_vecMax.X );
			vecParticleSpawn.Y = ClientRandom.RandomFloat( s.m_vecMin.Y, s.m_vecMax.Y );
			vecParticleSpawn.Z = ClientRandom.RandomFloat( s.m_vecMin.Z, s.m_vecMax.Z );

			float flDistance2 = (m_vecSnowFallEmitOrigin - vecParticleSpawn).LengthSquared();
			if ( flDistance2 < flRadius2 )
			{
				CreateSnowFallParticle( vecParticleSpawn, m_aActiveSnow[iSnow] );
			}

			iSnow = (iSnow + 1) % m_nActiveSnowCount;
		}
	}

	void CreateInsideVolumeSnowParticles( float flCurrentTime, float flRadius, Vector vecEyePos, Vector vecForward, float flZoomScale )
	{
		// Check/Setup for zoom.
		bool bZoomed = (flZoomScale > 1.0f);
		float flZoomRadius = 0.0f;
		Vector vecZoomEmitOrigin;
		if ( bZoomed )
		{
			vecZoomEmitOrigin = m_vecSnowFallEmitOrigin + (vecForward * (CEffectsVars.r_SnowZoomOffset.GetFloat() * flZoomScale));
			flZoomRadius = flRadius * flZoomScale;
		}

		int iIndex = 0;

		// Add as many particles as we need
		while ( m_tSnowFallParticleTimer.NextEvent( ref flCurrentTime ) )
		{
			// Check for a max particle count.
			if ( m_pSnowFallEmitter.GetParticleCount() >= CEffectsVars.r_SnowParticles.GetInt() )
				continue;

			// Create particle inside of sphere.
			if ( iIndex > 0 )
			{
				CreateSnowParticlesSphere( flZoomRadius );
				CreateSnowParticlesRay( flZoomRadius, vecEyePos, vecForward );
			}
			else
			{
				CreateSnowParticlesSphere( flRadius );
				CreateSnowParticlesRay( flRadius, vecEyePos, vecForward );
			}

			// Increment if zoomed.
			if ( bZoomed )
			{
				iIndex = (iIndex + 1) % 3;
			}
		}
	}

	int FindVolumeContaining( Vector vecParticleSpawn )
	{
		int iSnow;
		for ( iSnow = 0; iSnow < m_nActiveSnowCount; ++iSnow )
		{
			var s = m_aSnow[m_aActiveSnow[iSnow]];
			if ( (vecParticleSpawn.X < s.m_vecMin.X) || (vecParticleSpawn.X > s.m_vecMax.X) )
				continue;
			if ( (vecParticleSpawn.Y < s.m_vecMin.Y) || (vecParticleSpawn.Y > s.m_vecMax.Y) )
				continue;
			if ( (vecParticleSpawn.Z < s.m_vecMin.Z) || (vecParticleSpawn.Z > s.m_vecMax.Z) )
				continue;

			break;
		}
		return iSnow;
	}

	void CreateSnowParticlesSphere( float flRadius )
	{
		Vector vecParticleSpawn;

		vecParticleSpawn.X = m_vecSnowFallEmitOrigin.X + ClientRandom.RandomFloat( -flRadius, flRadius );
		vecParticleSpawn.Y = m_vecSnowFallEmitOrigin.Y + ClientRandom.RandomFloat( -flRadius, flRadius );
		vecParticleSpawn.Z = m_vecSnowFallEmitOrigin.Z + ClientRandom.RandomFloat( -flRadius, flRadius );

		int iSnow = FindVolumeContaining( vecParticleSpawn );
		if ( iSnow == m_nActiveSnowCount )
			return;

		CreateSnowFallParticle( vecParticleSpawn, m_aActiveSnow[iSnow] );
	}

	void CreateSnowParticlesRay( float flRadius, Vector vecEyePos, Vector vecForward )
	{
		// Check to see if we should create particles along line-of-sight.
		if ( !m_bRayParticles && CEffectsVars.r_SnowRayEnable.GetBool() )
			return;

		Vector vecParticleSpawn;

		// Create a particle down the player's view beyond the radius.
		float flRayRadius = CEffectsVars.r_SnowRayRadius.GetFloat();

		Vector vecNewForward = vecForward * ClientRandom.RandomFloat( flRadius, CEffectsVars.r_SnowRayLength.GetFloat() );

		vecParticleSpawn.X = vecEyePos.X + vecNewForward.X;
		vecParticleSpawn.Y = vecEyePos.Y + vecNewForward.Y;
		vecParticleSpawn.Z = vecEyePos.Z + ClientRandom.RandomFloat( 72, flRayRadius );
		vecParticleSpawn.X += ClientRandom.RandomFloat( -flRayRadius, flRayRadius );
		vecParticleSpawn.Y += ClientRandom.RandomFloat( -flRayRadius, flRayRadius );

		int iSnow = FindVolumeContaining( vecParticleSpawn );
		if ( iSnow == m_nActiveSnowCount )
			return;

		CreateSnowFallParticle( vecParticleSpawn, m_aActiveSnow[iSnow] );
	}

	void CreateSnowFallParticle( Vector vecParticleSpawn, int iSnow )
	{
		SimpleParticle pParticle = (SimpleParticle)m_pSnowFallEmitter.AddParticle( CParticleMgr.PARTICLE_SIZE, m_aSnow[iSnow].m_hMaterial, vecParticleSpawn, () => new SimpleParticle() );
		if ( pParticle == null )
			return;

		pParticle.m_flLifetime = 0.0f;
		pParticle.m_vecVelocity = new Vector( ClientRandom.RandomFloat( -5.0f, 5.0f ), ClientRandom.RandomFloat( -5.0f, 5.0f ), (ClientRandom.RandomFloat( -25, -35 ) * CEffectsVars.r_SnowFallSpeed.GetFloat()) );
		pParticle.m_flDieTime = MathF.Abs( (vecParticleSpawn.Z - m_aSnow[iSnow].m_vecMin.Z) / (pParticle.m_vecVelocity.Z - 0.1f) );

		// Probably want to put the color in the snow entity.
		pParticle.m_uchColor[0] = (byte)CEffectsVars.r_SnowColorRed.GetInt();
		pParticle.m_uchColor[1] = (byte)CEffectsVars.r_SnowColorGreen.GetInt();
		pParticle.m_uchColor[2] = (byte)CEffectsVars.r_SnowColorBlue.GetInt();

		pParticle.m_uchStartSize = (byte)CEffectsVars.r_SnowStartSize.GetInt();
		pParticle.m_uchEndSize = (byte)CEffectsVars.r_SnowEndSize.GetInt();

		pParticle.m_uchStartAlpha = (byte)CEffectsVars.r_SnowStartAlpha.GetInt();
		pParticle.m_uchEndAlpha = (byte)CEffectsVars.r_SnowEndAlpha.GetInt();

		pParticle.m_flRoll = ClientRandom.RandomInt( 0, 360 );
		pParticle.m_flRollDelta = ClientRandom.RandomFloat( -0.15f, 0.15f );

		pParticle.m_iFlags = (byte)SimpleParticleFlag_t.SIMPLE_PARTICLE_FLAG_WINDBLOWN;
	}

	public static bool SnowFallManagerCreate( CClient_Precipitation pSnowEntity )
	{
		if ( s_pSnowFallMgr == null )
		{
			s_pSnowFallMgr = new CSnowFallManager();
			s_pSnowFallMgr.CreateEmitter();
			s_pSnowFallMgr.SpawnClientEntity(); // InitializeAsClientEntity( NULL, RENDER_GROUP_OTHER ) calls SpawnClientEntity
			ClientEffects.Manager = s_pSnowFallMgr;
		}

		s_pSnowFallMgr.AddSnowFallEntity( pSnowEntity );
		return true;
	}

	public static void SnowFallManagerDestroy()
	{
		if ( s_pSnowFallMgr != null )
		{
			// delete s_pSnowFallMgr: its emitters stop being thought for; the particle effects are released with it
			ClientEffects.Manager = null;
			s_pSnowFallMgr = null;
		}
	}
}

/// <summary>The client frame for the effects above: the client think list (every registered entity thinks every frame), then the particle manager.</summary>
public static class ClientEffects
{
	public static CSnowFallManager Manager;

	/// <summary>DATA_UPDATE_CREATED of a CPrecipitation on the client.</summary>
	public static void Create( CPrecipitation e )
	{
		var c = new CClient_Precipitation( e );
		c.OnDataChanged( true );
	}

	/// <summary>DATA_UPDATE_CREATED of a C_ParticleSystem on the client.</summary>
	public static void CreateParticleSystem( CParticleSystem e ) => Clients.Add( new C_ParticleSystem( e ) );

	/// <summary>~C_ParticleSystem</summary>
	public static void RemoveParticleSystem( CParticleSystem e )
	{
		foreach ( var c in Clients.ToArray() )
			if ( c.ServerEntity == e ) { c.Release(); Clients.Remove( c ); }
	}

	/// <summary>DATA_UPDATE_CREATED of a C_Tesla on the client.</summary>
	public static void CreateTesla( CTesla e ) => Clients.Add( new C_Tesla( e ) );

	/// <summary>DATA_UPDATE_CREATED of a C_RopeKeyframe on the client.</summary>
	public static void CreateRope( CRopeKeyframe e ) => Clients.Add( new C_RopeKeyframe( e ) );

	/// <summary>DATA_UPDATE_CREATED of a C_FireSmoke on the client.</summary>
	public static void CreateFireSmoke( CFireSmoke e ) => Clients.Add( new C_FireSmoke( e ) );

	/// <summary>~C_FireSmoke</summary>
	public static void RemoveFireSmoke( CFireSmoke e )
	{
		foreach ( var c in Clients.ToArray() )
			if ( c.ServerEntity == e ) { c.Release(); Clients.Remove( c ); }
	}

	/// <summary>~C_RopeKeyframe</summary>
	public static void RemoveRope( CRopeKeyframe e )
	{
		foreach ( var c in Clients.ToArray() )
			if ( c.ServerEntity == e ) { c.Release(); Clients.Remove( c ); }
	}

	/// <summary>~C_Tesla</summary>
	public static void RemoveTesla( CTesla e )
	{
		foreach ( var c in Clients.ToArray() )
			if ( c.ServerEntity == e ) { c.Release(); Clients.Remove( c ); }
	}

	/// <summary>The client entities of the particle entities (C_BaseParticleEntity and its subclasses): the client think list.</summary>
	public static readonly List<IClientEntity> Clients = new();

	/// <summary>The client class of each server class (IMPLEMENT_CLIENTCLASS_DT( C_SteamJet, DT_SteamJet, CSteamJet ) ...).</summary>
	static readonly Dictionary<Type, Func<CBaseParticleEntity, C_BaseParticleEntity>> s_ClientClasses = new()
	{
		[typeof( CSteamJet )] = e => new C_SteamJet( (CSteamJet)e ),
		[typeof( CSmokeStack )] = e => new C_SmokeStack( (CSmokeStack)e ),
	};

	/// <summary>DATA_UPDATE_CREATED of a CBaseParticleEntity on the client: its client class, put on the client think list.</summary>
	public static void CreateParticleEntity( CBaseParticleEntity e )
	{
		if ( !s_ClientClasses.TryGetValue( e.GetType(), out var make ) )
			return;
		if ( Clients.Count == 0 )
			ImpactEffects.FX_CacheMaterialHandles();	// the client's level init
		var c = make( e );
		Clients.Add( c );
		c.ClientThink( 0 );	// the first update: DATA_UPDATE_CREATED
	}

	/// <summary>The destructor of the client class of a particle entity.</summary>
	public static void RemoveParticleEntity( CBaseParticleEntity e )
	{
		foreach ( var c in Clients.ToArray() )
			if ( c.ServerEntity == e ) { c.Release(); Clients.Remove( c ); }
	}

	/// <summary>~CClient_Precipitation</summary>
	public static void Remove( CPrecipitation e )
	{
		foreach ( var c in CClient_Precipitation.g_Precipitations.ToArray() )
			if ( c.ServerEntity == e ) c.Release();
	}

	/// <summary>
	/// The client of one world going away (the engine's client shutdown: the entity list is freed, so every ~CClient_Precipitation runs, and
	/// CParticleMgr::Term frees the effects). The client state above is static for the whole process, so only the clients of the given world
	/// are released; the particle manager is terminated once no client of any world is left.
	/// </summary>
	public static void Shutdown( GmodWorld world )
	{
		foreach ( var c in CClient_Precipitation.g_Precipitations.ToArray() )
			if ( c.ServerEntity.World == world ) c.Release();
		foreach ( var c in Clients.ToArray() )
			if ( c.ServerEntity.World == world ) { c.Release(); Clients.Remove( c ); }
		if ( CClient_Precipitation.g_Precipitations.Count == 0 && Clients.Count == 0 )
		{
			CSnowFallManager.SnowFallManagerDestroy();
			CParticleMgr.ParticleMgr().Term();
		}
	}

	/// <summary>gpGlobals->frametime of the client frame in progress (Helper_GetFrameTime of particlemgr.cpp).</summary>
	public static float FrameTime;

	/// <summary>gpGlobals->tickcount of the client frame in progress (only the sphere renderer's debug check reads it).</summary>
	public static int TickCount;

	/// <summary>Helper_GetFrameTime (particlemgr.cpp)</summary>
	public static float Helper_GetFrameTime() => FrameTime;

	public static void Frame( float frametime )
	{
		FrameTime = frametime;
		foreach ( var c in CClient_Precipitation.g_Precipitations.ToArray() )
			c.ClientThink( frametime );
		Manager?.ClientThink( frametime );
		C_RopeKeyframe.RopeManager().ResetRenderCache();	// CRopeManager::ResetRenderCache: the renderer's frame start
		foreach ( var c in Clients.ToArray() )
			c.ClientThink( frametime );
		MeshSink.Reset();
		var pm = CParticleMgr.ParticleMgr();
		CBeamSegDraw.s_CurrentViewOrigin = pm.m_ViewOrigin;	// CurrentViewOrigin() / CurrentViewForward() of view.cpp
		CBeamSegDraw.s_CurrentViewForward = pm.m_ViewForward;
		CBeamSegDraw.s_CurrentViewRight = pm.m_ViewRight;
		CBeamSegDraw.s_CurrentViewUp = pm.m_ViewUp;
		C_RopeKeyframe.RopeManager().m_ViewOrigin = pm.m_ViewOrigin;
		C_RopeKeyframe.RopeManager().m_ViewForward = pm.m_ViewForward;
		C_RopeKeyframe.RopeManager().DrawRenderCache( false );	// the renderer's rope pass (CRopeManager::DrawRenderCache( bShadowDepth ))
		ViewBeams.DrawAll();	// the renderer's translucent pass for the beams: temp entity beams and the C_Beam entities
		pm.UpdateAllEffects( frametime );
	}

	/// <summary>DATA_UPDATE_CREATED of a C_Beam on the client.</summary>
	public static void CreateBeam( CBeam e ) => new C_Beam( e );

	/// <summary>~C_Beam</summary>
	public static void RemoveBeam( CBeam e )
	{
		foreach ( var c in C_Beam.s_Beams.ToArray() )
			if ( c.ServerEntity == e ) c.Release();
	}
}
