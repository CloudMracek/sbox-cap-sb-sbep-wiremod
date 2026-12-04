using System;
using System.Collections.Generic;
using Wire.Gmod;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// c_tesla.cpp / c_tesla.h (client) and FX_Tesla, FX_BuildTesla of fx.cpp (client), CTeslaInfo of fx.h, BeamInfo_t of iviewrender_beams.h, beam_flags.h
// of the Source SDK 2013: the client half of point_tesla. C_Tesla receives the entity message of CTesla::DoSpark, plays m_SoundName and, on its next
// client think, sends out the arcs (FX_Tesla).
// GAP: IMPLEMENT_CLIENTCLASS_DT( C_Tesla, DT_Tesla ) and entity messages: no DT networking. ReceiveMessage is called with the fields of the
// CTesla.DoSparkMessage (the same fields in the same order as the bf_read it reads), and the recv table (m_SoundName, m_iszSpriteName) is read
// from the server entity when the message arrives.
// GAP: beams->CreateBeamPoints (view_beams.cpp, CViewRenderBeams, 2358 lines, the TE_BEAMTESLA noise beam drawn by beamdraw.cpp) is not translated:
// ViewRenderBeams.CreateBeamPoints stores the BeamInfo_t it is given (and raises OnCreateBeamPoints), so the arcs are made with every parameter
// of the SDK but nothing draws them.
// GAP: g_pEffects->EnergySplash( vecFlash, -vecForward, false ) (CEffectsClient, the engine "EnergySplash" effect) and EffectOccluded
// (the engine's occlusion query): EnergySplash is raised as OnEnergySplash, EffectOccluded is false.
// GAP: the material "effects/tesla_glow_noz" and "sprites/physbeam" are not in the gmod content addon, the glow quad is made but not drawn.

public static class FBEAM
{
	public const int STARTENTITY = 0x00000001, ENDENTITY = 0x00000002, FADEIN = 0x00000004, FADEOUT = 0x00000008, SINENOISE = 0x00000010, SOLID = 0x00000020,
		SHADEIN = 0x00000040, SHADEOUT = 0x00000080, ONLYNOISEONCE = 0x00000100, NOTILE = 0x00000200, USE_HITBOXES = 0x00000400, STARTVISIBLE = 0x00000800,
		ENDVISIBLE = 0x00001000, ISACTIVE = 0x00002000, FOREVER = 0x00004000, HALOBEAM = 0x00008000, REVERSED = 0x00010000;
}

public class BeamInfo_t
{
	public const int TE_BEAMPOINTS = 0, TE_BEAMTESLA = 24;	// te_shared / const.h temp entity types used here

	public int m_nType;

	// Entities
	public CBaseEntity? m_pStartEnt;
	public int m_nStartAttachment;
	public CBaseEntity? m_pEndEnt;
	public int m_nEndAttachment;

	// Points
	public Vector m_vecStart;
	public Vector m_vecEnd;

	public int m_nModelIndex;
	public string? m_pszModelName;

	public int m_nHaloIndex;
	public string? m_pszHaloName;
	public float m_flHaloScale;

	public float m_flLife;
	public float m_flWidth;
	public float m_flEndWidth;
	public float m_flFadeLength;
	public float m_flAmplitude;

	public float m_flBrightness;
	public float m_flSpeed;

	public int m_nStartFrame;
	public float m_flFrameRate;

	public float m_flRed;
	public float m_flGreen;
	public float m_flBlue;

	public bool m_bRenderable;

	public int m_nSegments;

	public int m_nFlags;

	// Rings
	public Vector m_vecCenter;
	public float m_flStartRadius;
	public float m_flEndRadius;

	public BeamInfo_t()
	{
		m_nType = TE_BEAMPOINTS;
		m_nSegments = -1;
		m_pszModelName = null;
		m_pszHaloName = null;
		m_nModelIndex = -1;
		m_nHaloIndex = -1;
		m_bRenderable = true;
		m_nFlags = 0;
	}
}

/// <summary>The `beams` global (IViewRenderBeams *beams), see the GAP above.</summary>
public static class ViewRenderBeams
{
	public static readonly List<BeamInfo_t> Created = new();
	public static event Action<BeamInfo_t>? OnCreateBeamPoints;

	/// <summary>beams->CreateBeamPoints( beamInfo ): GAP, the beam list of CViewRenderBeams is not translated.</summary>
	public static void CreateBeamPoints( BeamInfo_t beamInfo )
	{
		Created.Add( beamInfo );
		if ( Created.Count > 256 ) Created.RemoveAt( 0 );
		OnCreateBeamPoints?.Invoke( beamInfo );
	}
}

public class CTeslaInfo
{
	public Vector m_vPos;
	public Vector m_vAngles;	// QAngle
	public int m_nEntIndex;
	public CBaseEntity? m_pEntity;	// ClientEntityList().GetEnt( m_nEntIndex ): the entity itself stands for the index
	public string? m_pszSpriteName;
	public float m_flBeamWidth;
	public int m_nBeams;
	public Vector m_vColor;
	public float m_flTimeVisible;
	public float m_flRadius;
}

public static class FXTesla
{
	/// <summary>g_pEffects->EnergySplash( pos, dir, bExplosive ): GAP, see the header.</summary>
	public static event Action<Vector, Vector, bool>? OnEnergySplash;

	const int MASK_SHOT = 0x46004003;	// CONTENTS_SOLID | MOVEABLE | MONSTER | WINDOW | DEBRIS | HITBOX

	static Vector RandomVector( float minVal, float maxVal )
		=> new( ClientRandom.RandomFloat( minVal, maxVal ), ClientRandom.RandomFloat( minVal, maxVal ), ClientRandom.RandomFloat( minVal, maxVal ) );

	static float anglemod( float a ) => (360.0f / 65536) * ((int)(a * (65536.0f / 360.0f)) & 65535);

	/// <summary>EffectOccluded( pos, 0 ): GAP, no occlusion query.</summary>
	static bool EffectOccluded( Vector pos ) => false;

	/// <summary>The view angles of the main view (MainViewAngles()): the manager's view basis, the same one the particles are sorted by.</summary>
	static Vector MainViewForward() => CParticleMgr.ParticleMgr().m_ViewForward;

	//-----------------------------------------------------------------------------
	// Purpose: Create a tesla effect between two points
	//-----------------------------------------------------------------------------
	public static void FX_BuildTesla( CBaseEntity? pEntity, Vector vecOrigin, Vector vecEnd, string? pModelName, float flBeamWidth, Vector vColor, int nFlags, float flTimeVisible )
	{
		BeamInfo_t beamInfo = new();
		beamInfo.m_nType = BeamInfo_t.TE_BEAMTESLA;
		beamInfo.m_vecStart = vecOrigin;
		beamInfo.m_vecEnd = vecEnd;
		beamInfo.m_pszModelName = pModelName;
		beamInfo.m_flHaloScale = 0.0f;
		beamInfo.m_flLife = flTimeVisible;
		beamInfo.m_flWidth = flBeamWidth;
		beamInfo.m_flEndWidth = 1;
		beamInfo.m_flFadeLength = 0.3f;
		beamInfo.m_flAmplitude = 16;
		beamInfo.m_flBrightness = 200.0f;
		beamInfo.m_flSpeed = 0.0f;
		beamInfo.m_nStartFrame = 0;
		beamInfo.m_flFrameRate = 1.0f;
		beamInfo.m_flRed = vColor.X * 255.0f;
		beamInfo.m_flGreen = vColor.Y * 255.0f;
		beamInfo.m_flBlue = vColor.Z * 255.0f;
		beamInfo.m_nSegments = 20;
		beamInfo.m_bRenderable = true;
		beamInfo.m_nFlags = nFlags;

		ViewRenderBeams.CreateBeamPoints( beamInfo );
	}

	public static void FX_Tesla( CTeslaInfo teslaInfo )
	{
		CBaseEntity? pEntity = teslaInfo.m_pEntity;

		// Send out beams around us
		int iNumBeamsAround = (teslaInfo.m_nBeams * 2) / 3; // (2/3 of the beams are placed around in a circle)
		int iNumRandomBeams = teslaInfo.m_nBeams - iNumBeamsAround;
		int iTotalBeams = iNumBeamsAround + iNumRandomBeams;
		float flYawOffset = ClientRandom.RandomFloat( 0, 360 );
		for ( int i = 0; i < iTotalBeams; i++ )
		{
			// Make a couple of tries at it
			int iTries = -1;
			Vector vecForward;
			ClientView.Trace tr;
			do
			{
				iTries++;

				// Some beams are deliberatly aimed around the point, the rest are random.
				if ( i < iNumBeamsAround )
				{
					Vector vecTemp = teslaInfo.m_vAngles;	// QAngle: X pitch, Y yaw, Z roll
					vecTemp.Y += anglemod( flYawOffset + ((360 / iTotalBeams) * i) );
					vecForward = ClientView.V( SourceMath.AngleVectors( new Ang( vecTemp.X, vecTemp.Y, vecTemp.Z ) ).Forward );

					// Randomly angle it up or down
					vecForward.Z = ClientRandom.RandomFloat( -1, 1 );
				}
				else
				{
					vecForward = RandomVector( -1, 1 );
				}
				vecForward = Vector.Normalize( vecForward );

				tr = ClientView.UTIL_TraceLine( teslaInfo.m_vPos, teslaInfo.m_vPos + (vecForward * teslaInfo.m_flRadius), MASK_SHOT, pEntity );
			} while ( tr.fraction >= 1.0 && iTries < 3 );

			Vector vecEnd = tr.endpos - (vecForward * 8);

			// Only spark & glow if we hit something
			if ( tr.fraction < 1.0 )
			{
				if ( !EffectOccluded( tr.endpos ) )
				{
					// Move it towards the camera
					Vector vecFlash = tr.endpos;
					vecForward = MainViewForward();
					vecFlash -= (vecForward * 8);

					OnEnergySplash?.Invoke( vecFlash, -vecForward, false );

					// End glow
					CSimpleEmitter pSimple = CSimpleEmitter.Create( "dust" );
					pSimple.SetSortOrigin( vecFlash );
					SimpleParticle? pParticle;
					pParticle = (SimpleParticle?)pSimple.AddParticle( CParticleMgr.PARTICLE_SIZE, pSimple.GetPMaterial( "effects/tesla_glow_noz" ), vecFlash, () => new SimpleParticle() );
					if ( pParticle != null )
					{
						pParticle.m_flLifetime = 0.0f;
						pParticle.m_flDieTime = ClientRandom.RandomFloat( 0.5f, 1 );
						pParticle.m_vecVelocity = Vector.Zero;
						Vector color = new( 1, 1, 1 );
						float colorRamp = ClientRandom.RandomFloat( 0.75f, 1.25f );
						pParticle.m_uchColor[0] = (byte)(MathF.Min( 1.0f, color.X * colorRamp ) * 255.0f);
						pParticle.m_uchColor[1] = (byte)(MathF.Min( 1.0f, color.Y * colorRamp ) * 255.0f);
						pParticle.m_uchColor[2] = (byte)(MathF.Min( 1.0f, color.Z * colorRamp ) * 255.0f);
						pParticle.m_uchStartSize = (byte)ClientRandom.RandomFloat( 6, 13 );
						pParticle.m_uchEndSize = (byte)(pParticle.m_uchStartSize - 2);
						pParticle.m_uchStartAlpha = 255;
						pParticle.m_uchEndAlpha = 10;
						pParticle.m_flRoll = ClientRandom.RandomFloat( 0, 360 );
						pParticle.m_flRollDelta = 0;
					}
				}
			}

			// Build the tesla
			FX_BuildTesla( pEntity, teslaInfo.m_vPos, tr.endpos, teslaInfo.m_pszSpriteName, teslaInfo.m_flBeamWidth, teslaInfo.m_vColor, FBEAM.ONLYNOISEONCE, teslaInfo.m_flTimeVisible );
		}
	}
}

/// <summary>C_Tesla: CTesla on the client.</summary>
public class C_Tesla : IClientEntity
{
	public readonly CTesla Tesla;
	public CBaseEntity ServerEntity => Tesla;

	// the recv table
	public string? m_SoundName;
	public string? m_iszSpriteName;

	readonly List<CTeslaInfo> m_QueuedCommands = new();	// CUtlLinkedList<CTeslaInfo, int>
	bool m_bThink;	// SetNextClientThink( CLIENT_THINK_ALWAYS ) / ( CLIENT_THINK_NEVER )

	public C_Tesla( CTesla tesla )
	{
		Tesla = tesla;
		CTesla.OnDoSpark += OnDoSpark;
	}

	void OnDoSpark( CTesla.DoSparkMessage m )
	{
		if ( m.Tesla == Tesla )
			ReceiveMessage( m );
	}

	public void ReceiveMessage( CTesla.DoSparkMessage msg )
	{
		CTeslaInfo teslaInfo = new();

		// DT_Tesla, read when the entity is updated
		m_SoundName = Tesla.m_SoundName;
		m_iszSpriteName = Tesla.m_iszSpriteName;

		teslaInfo.m_vPos = ClientView.V( msg.Origin );	// msg.ReadBitVec3Coord( teslaInfo.m_vPos )
		teslaInfo.m_vAngles = Vector.Zero;

		teslaInfo.m_nEntIndex = msg.Source.EntIndex();	// msg.ReadShort()
		teslaInfo.m_pEntity = msg.Source;
		teslaInfo.m_flRadius = msg.Radius;	// msg.ReadFloat()

		teslaInfo.m_vColor.X = msg.Color.r / 255.0f;	// ((unsigned char)msg.ReadChar()) / 255.0f
		teslaInfo.m_vColor.Y = msg.Color.g / 255.0f;
		teslaInfo.m_vColor.Z = msg.Color.b / 255.0f;

		float flAlpha = 0;
		flAlpha = msg.Color.a / 255.0f;

		teslaInfo.m_nBeams = (sbyte)msg.NumBeams;	// msg.ReadChar()

		teslaInfo.m_flBeamWidth = msg.Thickness;	// msg.ReadFloat()
		teslaInfo.m_flTimeVisible = msg.TimeVisible;
		teslaInfo.m_pszSpriteName = m_iszSpriteName;

		Tesla.EmitSoundSrc( m_SoundName );

		m_QueuedCommands.Add( teslaInfo );
		m_bThink = true;	// SetNextClientThink( CLIENT_THINK_ALWAYS )
	}

	public void ClientThink( float frametime )
	{
		if ( !m_bThink )
			return;

		foreach ( var info in m_QueuedCommands )
		{
			FXTesla.FX_Tesla( info );
		}
		m_QueuedCommands.Clear();
		m_bThink = false;	// SetNextClientThink( CLIENT_THINK_NEVER )
	}

	public void Release() => CTesla.OnDoSpark -= OnDoSpark;
}
