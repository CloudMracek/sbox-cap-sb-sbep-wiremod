using System;
using System.Collections.Generic;
using Wire.Gmod;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// baseparticleentity.cpp / baseparticleentity.h (shared), steamjet.cpp / steamjet.h (server), c_steamjet.cpp (client) of the Source SDK 2013.
// env_steam and env_steamjet: CSteamJet on the server, C_SteamJet on the client.
// GAP: DECLARE_SERVERCLASS / IMPLEMENT_SERVERCLASS_ST( DT_SteamJet ) and CNetworkVar: the port has no DT networking. The client class reads
// the server entity's fields each client frame (C_SteamJet.ReceiveTable, the recv table: the same 11 properties) and calls OnDataChanged
// when one changed, DATA_UPDATE_CREATED on the first frame.
// GAP: UpdateTransmitState (FL_EDICT_PVSCHECK): there is no PVS transmit, every particle entity is on the client from its spawn on.
// GAP: tool framework (AllocateToolParticleEffectId, ToolsEnabled / clienttools): none exists here.
// GAP: EXPOSE_PROTOTYPE_EFFECT / IPrototypeAppEffect / GetPropEditInfo (the particle prototype app): not in the game.
// GAP: the materials "particle/particle_smokegrenade" and "sprites/heatwave" are Half-Life 2 base content: they are not in the gmod content
// addon, so the quads are made and sorted but the client glue has no texture to draw them with. "sprites/heatwave" is a refract material
// (screen distortion by the per-vertex normal of RenderParticle_ColorSizePerturbNormal): the engine's Refract shader has no equivalent here.

public partial class CBaseEntity
{
	public const int EF_BONEMERGE = 0x001;	// const.h: Performs bone merge on client side

	/// <summary>CBaseEntity::FollowEntity (baseentity_shared.cpp): these methods encapsulate MOVETYPE_FOLLOW, which became obsolete.</summary>
	public void FollowEntity( CBaseEntity? pBaseEntity, bool bBoneMerge = true )
	{
		if ( pBaseEntity != null )
		{
			base.SetParent( pBaseEntity );
			SetMoveTypeSrc( MOVETYPE_NONE );

			if ( bBoneMerge )
				AddEffects( EF_BONEMERGE );

			AddSolidFlags( FSOLID_NOT_SOLID );
			SetLocalOrigin( new Vec3( 0, 0, 0 ) );
			SetLocalAngles( new Ang( 0, 0, 0 ) );
		}
		else
		{
			StopFollowingEntity();
		}
	}

	/// <summary>CBaseEntity::IsFollowingEntity (baseentity.cpp)</summary>
	public bool IsFollowingEntity() => IsEffectActive( EF_BONEMERGE ) && GetMoveTypeSrc() == MOVETYPE_NONE && GetParent() != null;

	/// <summary>CBaseEntity::StopFollowingEntity (baseentity.cpp). GAP: CollisionRulesChanged() (no vphysics collision cache).</summary>
	public void StopFollowingEntity()
	{
		if ( !IsFollowingEntity() )
		{
			return;
		}

		base.SetParent( null );
		RemoveEffects( EF_BONEMERGE );
		RemoveSolidFlags( FSOLID_NOT_SOLID );
		SetMoveTypeSrc( MOVETYPE_NONE );
	}
}

// Particle system entities can derive from this to handle some of the mundane
// functionality of hooking into the engine's entity system.
// This is the server class: the client class is C_BaseParticleEntity below.
public class CBaseParticleEntity : CBaseEntity
{
	public CBaseParticleEntity()
	{
	}

	/// <summary>The entity appearing on / leaving the client (DATA_UPDATE_CREATED / the client entity's destructor): ClientEffects.CreateParticleEntity / RemoveParticleEntity.</summary>
	public static event Action<CBaseParticleEntity>? OnNetworkCreated, OnNetworkRemoved;

	/// <summary>The server entity is sent to the client: raised by the spawn of every networked particle entity (UpdateTransmitState: not EF_NODRAW).</summary>
	protected void NetworkCreated()
	{
		OnNetworkCreated?.Invoke( this );
	}

	public override void UpdateOnRemove()
	{
		OnNetworkRemoved?.Invoke( this );
		base.UpdateOnRemove();
	}

	public override void ActivateSrc()
	{
		base.ActivateSrc();
	}

	public override void ThinkSrc()
	{
		Remove();
	}

	// BaseClass::FollowEntity( pEntity ); SetLocalOrigin( vec3_origin )
	public void FollowEntity( CBaseEntity pEntity )
	{
		base.FollowEntity( pEntity );
		SetLocalOrigin( new Vec3( 0, 0, 0 ) );
	}

	// UTIL_Remove will be called after the specified amount of time.
	// If you pass in -1, the entity will never go away automatically.
	public void SetLifetime( float lifetime )
	{
		if ( lifetime == -1 )
			SetNextThink( TICK_NEVER_THINK );
		else
			SetNextThink( curtime + lifetime );
	}
}

//==================================================
// CSteamJet
//==================================================

public class CSteamJet : CBaseParticleEntity
{
	//NOTENOTE: Mirrored in cl_dlls\c_steamjet.cpp
	public const int STEAM_NORMAL = 0;
	public const int STEAM_HEATWAVE = 1;

	// Stuff from the datatable.
	public float m_SpreadSpeed;
	public float m_Speed;
	public float m_StartSize;
	public float m_EndSize;
	public float m_Rate;
	public float m_JetLength;	// Length of the jet. Lifetime is derived from this.

	public int m_bEmit;			// Emit particles?
	public bool m_bFaceLeft;	// For support of legacy env_steamjet, which faced left instead of forward.
	public bool m_InitialState;

	public int m_nType;			// Type of steam (normal, heatwave)
	public float m_flRollSpeed;

	//Save/restore
	static readonly datamap_t s_DataDesc = new( "CSteamJet", CBaseParticleEntity.BaseDataDesc,
		//Keyvalue fields
		DataDesc.DEFINE_KEYFIELD<CSteamJet>( fieldtype_t.FIELD_FLOAT, "StartSize", ( e, v ) => e.m_StartSize = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CSteamJet>( fieldtype_t.FIELD_FLOAT, "EndSize", ( e, v ) => e.m_EndSize = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CSteamJet>( fieldtype_t.FIELD_BOOLEAN, "InitialState", ( e, v ) => e.m_InitialState = v.Bool() ),
		DataDesc.DEFINE_KEYFIELD<CSteamJet>( fieldtype_t.FIELD_INTEGER, "Type", ( e, v ) => e.m_nType = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CSteamJet>( fieldtype_t.FIELD_FLOAT, "RollSpeed", ( e, v ) => e.m_flRollSpeed = v.Float() ),

		// Inputs
		DataDesc.DEFINE_INPUT<CSteamJet>( fieldtype_t.FIELD_FLOAT, "JetLength", ( e, v ) => e.m_JetLength = v.Float() ),
		DataDesc.DEFINE_INPUT<CSteamJet>( fieldtype_t.FIELD_FLOAT, "SpreadSpeed", ( e, v ) => e.m_SpreadSpeed = v.Float() ),
		DataDesc.DEFINE_INPUT<CSteamJet>( fieldtype_t.FIELD_FLOAT, "Speed", ( e, v ) => e.m_Speed = v.Float() ),
		DataDesc.DEFINE_INPUT<CSteamJet>( fieldtype_t.FIELD_FLOAT, "Rate", ( e, v ) => e.m_Rate = v.Float() ),

		DataDesc.DEFINE_INPUTFUNC<CSteamJet>( fieldtype_t.FIELD_VOID, "TurnOn", ( e, d ) => e.InputTurnOn( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CSteamJet>( fieldtype_t.FIELD_VOID, "TurnOff", ( e, d ) => e.InputTurnOff( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CSteamJet>( fieldtype_t.FIELD_VOID, "Toggle", ( e, d ) => e.InputToggle( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CSteamJet()
	{
		m_flRollSpeed = 8.0f;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Called before spawning, after key values have been set.
	//-----------------------------------------------------------------------------
	public override void SpawnSrc()
	{
		Precache();

		//
		// Legacy env_steamjet pointed left instead of forward.
		//
		if ( FClassnameIs( this, "env_steamjet" ) )
		{
			m_bFaceLeft = true;
		}

		if ( m_InitialState )
		{
			m_bEmit = 1;
		}

		NetworkCreated();
	}

	public override void Precache()
	{
		PrecacheMaterial( "particle/particle_smokegrenade" );
		PrecacheMaterial( "sprites/heatwave" );
	}

	public override void Use( Entity? pActivator, Entity? pCaller, int useType, float value )
	{
		if ( pActivator == null || !pActivator.IsPlayer() )
		{
			if ( useType == USE_ON )
			{
				m_bEmit = 1;
			}
			else if ( useType == USE_OFF )
			{
				m_bEmit = 0;
			}
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Input handler for toggling the steam jet on/off.
	//-----------------------------------------------------------------------------
	void InputToggle( inputdata_t data )
	{
		m_bEmit = m_bEmit == 0 ? 1 : 0;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Input handler for turning on the steam jet.
	//-----------------------------------------------------------------------------
	void InputTurnOn( inputdata_t data )
	{
		m_bEmit = 1;
	}

	//-----------------------------------------------------------------------------
	// Purpose: Input handler for turning off the steam jet.
	//-----------------------------------------------------------------------------
	void InputTurnOff( inputdata_t data )
	{
		m_bEmit = 0;
	}
}

//==================================================
// C_BaseParticleEntity
//==================================================

/// <summary>
/// The client entity of the server entities that are particle systems: the client think list entry ClientEffects keeps for every one
/// (ReceiveTable is the recv table + OnDataChanged, ClientThink what the client entity does each frame).
/// </summary>
public interface IClientEntity
{
	CBaseEntity ServerEntity { get; }
	void ClientThink( float frametime );
	void Release();
}

public class C_BaseParticleEntity : IParticleEffect, IClientEntity
{
	public readonly CBaseParticleEntity m_pServer;
	public CParticleEffectBinding m_ParticleEffect = new();
	bool m_bSimulate;

	public CBaseEntity ServerEntity => m_pServer;

	public C_BaseParticleEntity( CBaseParticleEntity server )
	{
		m_pServer = server;
		m_bSimulate = true;
	}

	// Default IParticleEffect overrides.
	public bool ShouldSimulate() => m_bSimulate;
	public void SetShouldSimulate( bool bSim ) { m_bSimulate = bSim; }

	public virtual void Update( float flTimeDelta ) { }

	public virtual void SimulateParticles( CParticleSimulateIterator pIterator )
	{
		// If you derive from CBaseParticleEntity, you must implement simulation and rendering.
		throw new InvalidOperationException( "Assert( false )" );
	}

	public virtual void RenderParticles( CParticleRenderIterator pIterator )
	{
		// If you derive from CBaseParticleEntity, you must implement simulation and rendering.
		throw new InvalidOperationException( "Assert( false )" );
	}

	public virtual void NotifyRemove() { }
	public virtual void NotifyDestroyParticle( Particle pParticle ) { }
	public virtual void StartRender() { }

	public Vector GetSortOrigin()
	{
		// By default, we do the cheaper behavior of getting the root parent's abs origin, so we don't have to
		// setup any bones along the way. If this screws anything up, we can always make it an option.
		return ClientView.V( m_pServer.GetRootMoveParent().GetAbsOrigin() );
	}

	// NOTE: Ths enclosed particle effect binding will do all the drawing
	public bool ShouldDraw() => false;

	public virtual void ClientThink( float frametime ) { }
	public virtual void Release() { }
}

/// <summary>The engine calls the client entities here make: WorldGetLightForPoint. GAP, isolated: the light cache (R_LightingForPoint) is closed.</summary>
public static class ClientLight
{
	/// <summary>
	/// Set by the glue that can sample the lighting at a point; null until then.
	/// C++: Vector WorldGetLightForPoint( const Vector &vPos, bool bClamp ) { return engine->GetLightForPoint( vPos, bClamp ); }
	/// </summary>
	public static Func<Vector, bool, Vector>? LightForPoint;

	public static Vector WorldGetLightForPoint( Vector vPos, bool bClamp )
	{
		// GAP: without the hook the point is fully lit.
		return LightForPoint != null ? LightForPoint( vPos, bClamp ) : new Vector( 1, 1, 1 );
	}
}

/// <summary>c_impact_effects.cpp: the cached material handles of the client effects (FX_CacheMaterialHandles).</summary>
public static class ImpactEffects
{
	// Cached handles to commonly used materials
	public static PMaterialHandle[] g_Mat_DustPuff = { null, null };

	public static void FX_CacheMaterialHandles()
	{
		var mgr = CParticleMgr.ParticleMgr();
		g_Mat_DustPuff[0] = mgr.GetPMaterial( "particle/particle_smokegrenade" );
		g_Mat_DustPuff[1] = mgr.GetPMaterial( "particle/particle_noisesphere" );
	}
}

//==================================================
// C_SteamJet
//==================================================

public class C_SteamJet : C_BaseParticleEntity
{
	const int STEAMJET_NUMRAMPS = 5;
	const int SF_EMISSIVE = 0x00000001;

	public class SteamJetParticle : Particle
	{
		public Vector m_Velocity;
		public float m_flRoll;
		public float m_flRollDelta;
		public float m_Lifetime;
		public float m_DieTime;
		public byte m_uchStartSize;
		public byte m_uchEndSize;
	}

	public bool IsEmissive() => (m_spawnflags & SF_EMISSIVE) != 0;

	//Stuff from the datatable
	public float m_SpreadSpeed;
	public float m_Speed;
	public float m_StartSize;
	public float m_EndSize;
	public float m_Rate;
	public float m_JetLength;	// Length of the jet. Lifetime is derived from this.

	public int m_bEmit;			// Emit particles?
	public int m_nType;			// Type of particles to emit
	public bool m_bFaceLeft;	// For support of legacy env_steamjet entity, which faced left instead of forward.

	public int m_spawnflags;
	public float m_flRollSpeed;
	color32 m_clrRender;

	// Stored the last time it updates the lighting ramp, so it can cache the values.
	Vector m_vLastRampUpdatePos;
	Ang m_vLastRampUpdateAngles;

	float m_Lifetime;		// Calculated from m_JetLength / m_Speed;

	// We sample the world to get these colors and ramp the particles.
	readonly Vector[] m_Ramps = new Vector[STEAMJET_NUMRAMPS];

	CParticleMgr m_pParticleMgr;
	PMaterialHandle m_MaterialHandle;
	readonly TimedEvent m_ParticleSpawn = new();

	bool m_bReceived;

	// ------------------------------------------------------------------------- //
	// C_SteamJet implementation.
	// ------------------------------------------------------------------------- //
	public C_SteamJet( CSteamJet server ) : base( server )
	{
		m_pParticleMgr = null;
		m_MaterialHandle = null;

		m_SpreadSpeed = 15;
		m_Speed = 120;
		m_StartSize = 10;
		m_EndSize = 25;
		m_Rate = 26;
		m_JetLength = 80;
		m_bEmit = 1;
		m_bFaceLeft = false;
		m_ParticleEffect.SetAlwaysSimulate( false ); // Don't simulate outside the PVS or frustum.

		m_vLastRampUpdatePos = new Vector( 1e24f, 1e24f, 1e24f );
		m_vLastRampUpdateAngles = new Ang( 1e24, 1e24, 1e24 );
	}

	public override void Release()
	{
		if ( m_pParticleMgr != null )
			m_pParticleMgr.RemoveEffect( m_ParticleEffect );
		m_pParticleMgr = null;
	}

	CSteamJet Server => (CSteamJet)m_pServer;

	Vector GetAbsOrigin() => ClientView.V( m_pServer.GetAbsOrigin() );
	Ang GetAbsAngles() => m_pServer.GetAbsAngles();

	/// <summary>The recv table of DT_SteamJet: the server's values land in the client's fields, OnDataChanged follows (DATA_UPDATE_CREATED the first time).</summary>
	bool ReceiveTable()
	{
		var s = Server;
		bool changed = !m_bReceived
			|| m_SpreadSpeed != s.m_SpreadSpeed || m_Speed != s.m_Speed || m_StartSize != s.m_StartSize || m_EndSize != s.m_EndSize
			|| m_Rate != s.m_Rate || m_JetLength != s.m_JetLength || m_bEmit != s.m_bEmit || m_bFaceLeft != s.m_bFaceLeft
			|| m_nType != s.m_nType || m_spawnflags != s.m_spawnflags || m_flRollSpeed != s.m_flRollSpeed;

		m_SpreadSpeed = s.m_SpreadSpeed;
		m_Speed = s.m_Speed;
		m_StartSize = s.m_StartSize;
		m_EndSize = s.m_EndSize;
		m_Rate = s.m_Rate;
		m_JetLength = s.m_JetLength;
		m_bEmit = s.m_bEmit;
		m_bFaceLeft = s.m_bFaceLeft;
		m_nType = s.m_nType;
		m_spawnflags = s.m_spawnflags;
		m_flRollSpeed = s.m_flRollSpeed;
		m_clrRender = s.m_clrRender;	// the entity's networked render colour (m_clrRender, DT_BaseEntity)
		return changed;
	}

	public override void ClientThink( float frametime )
	{
		if ( ReceiveTable() )
		{
			OnDataChanged( !m_bReceived );
			m_bReceived = true;
		}
	}

	//-----------------------------------------------------------------------------
	// Purpose: Called after a data update has occured
	// Input  : bnewentity -
	//-----------------------------------------------------------------------------
	public void OnDataChanged( bool created )
	{
		if ( created )
		{
			Start( CParticleMgr.ParticleMgr() );
		}

		// Recalulate lifetime in case length or speed changed.
		m_Lifetime = m_JetLength / m_Speed;
		m_ParticleEffect.SetParticleCullRadius( MathF.Max( m_StartSize, m_EndSize ) );
	}

	//-----------------------------------------------------------------------------
	// Purpose: Starts the effect
	// Input  : *pParticleMgr -
	//-----------------------------------------------------------------------------
	void Start( CParticleMgr pParticleMgr )
	{
		pParticleMgr.AddEffect( m_ParticleEffect, this );

		switch ( m_nType )
		{
			case CSteamJet.STEAM_NORMAL:
			default:
				m_MaterialHandle = ImpactEffects.g_Mat_DustPuff[0];
				break;

			case CSteamJet.STEAM_HEATWAVE:
				m_MaterialHandle = m_ParticleEffect.FindOrAddMaterial( "sprites/heatwave" );
				break;
		}

		m_ParticleSpawn.Init( m_Rate );
		m_Lifetime = m_JetLength / m_Speed;
		m_pParticleMgr = pParticleMgr;

		UpdateLightingRamp();
	}

	//-----------------------------------------------------------------------------
	// Purpose:
	// Input  : fTimeDelta -
	//-----------------------------------------------------------------------------
	public override void Update( float fTimeDelta )
	{
		if ( m_pParticleMgr == null )
		{
			return;
		}

		if ( m_bEmit != 0 )
		{
			// Add new particles.
			int nToEmit = 0;
			float tempDelta = fTimeDelta;
			while ( m_ParticleSpawn.NextEvent( ref tempDelta ) )
				++nToEmit;

			if ( nToEmit > 0 )
			{
				var (f, r, u) = SourceMath.AngleVectors( GetAbsAngles() );
				Vector forward = ClientView.V( f ), right = ClientView.V( r ), up = ClientView.V( u );

				// Legacy env_steamjet entities faced left instead of forward.
				if ( m_bFaceLeft )
				{
					Vector temp = forward;
					forward = -right;
					right = temp;
				}

				// EVIL: Ideally, we could tell the renderer our OBB, and let it build a big box that encloses
				// the entity with its parent so it doesn't have to setup its parent's bones here.
				Vector vEndPoint = GetAbsOrigin() + forward * m_Speed;
				Vector vMin = Vector.Min( GetAbsOrigin(), vEndPoint );
				Vector vMax = Vector.Max( GetAbsOrigin(), vEndPoint );
				m_ParticleEffect.SetBBox( vMin, vMax, true );

				if ( m_ParticleEffect.WasDrawnPrevFrame() )
				{
					while ( nToEmit-- > 0 )
					{
						// Make a new particle.
						if ( m_ParticleEffect.AddParticle( CParticleMgr.PARTICLE_SIZE, m_MaterialHandle, () => new SteamJetParticle() ) is SteamJetParticle pParticle )
						{
							pParticle.m_Pos = GetAbsOrigin();

							pParticle.m_Velocity =
								ClientRandom.RandomFloat( -m_SpreadSpeed, m_SpreadSpeed ) * right +
								ClientRandom.RandomFloat( -m_SpreadSpeed, m_SpreadSpeed ) * up +
								m_Speed * forward;

							pParticle.m_Lifetime = 0;
							pParticle.m_DieTime = m_Lifetime;

							pParticle.m_uchStartSize = (byte)m_StartSize;
							pParticle.m_uchEndSize = (byte)m_EndSize;

							pParticle.m_flRoll = ClientRandom.RandomFloat( 0, 360 );
							pParticle.m_flRollDelta = ClientRandom.RandomFloat( -m_flRollSpeed, m_flRollSpeed );
						}
					}
				}

				UpdateLightingRamp();
			}
		}
	}

	// Render a quad on the screen where you pass in color and size.
	// Normal is random and "flutters"
	static void RenderParticle_ColorSizePerturbNormal( ParticleDraw pDraw, Vector pos, Vector color, float alpha, float size )
	{
		// Don't render totally transparent particles.
		if ( alpha < 0.001f )
			return;

		CMeshBuilder pBuilder = pDraw.GetMeshBuilder();
		if ( pBuilder == null )
			return;

		byte[] ubColor = new byte[4];
		ubColor[0] = (byte)(int)MathF.Round( color.X * 254.9f );
		ubColor[1] = (byte)(int)MathF.Round( color.Y * 254.9f );
		ubColor[2] = (byte)(int)MathF.Round( color.Z * 254.9f );
		ubColor[3] = (byte)(int)MathF.Round( alpha * 254.9f );

		Vector vNorm = new( ClientRandom.RandomFloat( -1.0f, 1.0f ), ClientRandom.RandomFloat( -1.0f, 1.0f ), ClientRandom.RandomFloat( -1.0f, 1.0f ) );	// vNorm.Random( -1.0f, 1.0f )

		// Add the 4 corner vertices.
		pBuilder.Position3f( pos.X - size, pos.Y - size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.Normal3fv( vNorm );
		pBuilder.TexCoord2f( 0, 0, 1.0f );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X - size, pos.Y + size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.Normal3fv( vNorm );
		pBuilder.TexCoord2f( 0, 0, 0 );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + size, pos.Y + size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.Normal3fv( vNorm );
		pBuilder.TexCoord2f( 0, 1.0f, 0 );
		pBuilder.AdvanceVertex();

		pBuilder.Position3f( pos.X + size, pos.Y - size, pos.Z );
		pBuilder.Color4ubv( ubColor );
		pBuilder.Normal3fv( vNorm );
		pBuilder.TexCoord2f( 0, 1.0f, 1.0f );
		pBuilder.AdvanceVertex();
	}

	static float FLerp( float minVal, float maxVal, float t ) => minVal + (maxVal - minVal) * t;	// particle_util.h

	public override void RenderParticles( CParticleRenderIterator pIterator )
	{
		var pParticle = (SteamJetParticle)pIterator.GetFirst();
		while ( pParticle != null )
		{
			// Render.
			ParticleUtil.TransformParticle( m_pParticleMgr, pParticle.m_Pos, out Vector tPos );
			float sortKey = tPos.Z;

			float lifetimeT = pParticle.m_Lifetime / (pParticle.m_DieTime + 0.001f);
			float fRamp = lifetimeT * (STEAMJET_NUMRAMPS - 1);
			int iRamp = (int)fRamp;
			float fraction = fRamp - iRamp;

			Vector vRampColor = m_Ramps[iRamp] + (m_Ramps[iRamp + 1] - m_Ramps[iRamp]) * fraction;

			vRampColor.X = MathF.Min( 1.0f, vRampColor.X );
			vRampColor.Y = MathF.Min( 1.0f, vRampColor.Y );
			vRampColor.Z = MathF.Min( 1.0f, vRampColor.Z );

			float sinLifetime = MathF.Sin( pParticle.m_Lifetime * 3.14159f / pParticle.m_DieTime );

			if ( m_nType == CSteamJet.STEAM_HEATWAVE )
			{
				RenderParticle_ColorSizePerturbNormal(
					pIterator.GetParticleDraw(),
					tPos,
					vRampColor,
					sinLifetime * (m_clrRender.a / 255.0f),
					FLerp( m_StartSize, m_EndSize, pParticle.m_Lifetime ) );
			}
			else
			{
				ParticleUtil.RenderParticle_ColorSizeAngle(
					pIterator.GetParticleDraw(),
					tPos,
					vRampColor,
					sinLifetime * (m_clrRender.a / 255.0f),
					FLerp( pParticle.m_uchStartSize, pParticle.m_uchEndSize, pParticle.m_Lifetime ),
					pParticle.m_flRoll );
			}

			pParticle = (SteamJetParticle)pIterator.GetNext( sortKey );
		}
	}

	public override void SimulateParticles( CParticleSimulateIterator pIterator )
	{
		//Don't simulate if we're emiting particles...
		//This fixes the cases where looking away from a steam jet and then looking back would cause a break on the stream.
		if ( m_ParticleEffect.WasDrawnPrevFrame() == false && m_bEmit != 0 )
			return;

		var pParticle = (SteamJetParticle)pIterator.GetFirst();
		while ( pParticle != null )
		{
			// Should this particle die?
			pParticle.m_Lifetime += pIterator.GetTimeDelta();

			if ( pParticle.m_Lifetime > pParticle.m_DieTime )
			{
				pIterator.RemoveParticle( pParticle );
			}
			else
			{
				pParticle.m_flRoll += pParticle.m_flRollDelta * pIterator.GetTimeDelta();
				pParticle.m_Pos = pParticle.m_Pos + pParticle.m_Velocity * pIterator.GetTimeDelta();
			}

			pParticle = (SteamJetParticle)pIterator.GetNext();
		}
	}

	static bool VectorsAreEqual( Vector a, Vector b, float tolerance ) // mathlib.h
		=> MathF.Abs( a.X - b.X ) < tolerance && MathF.Abs( a.Y - b.Y ) < tolerance && MathF.Abs( a.Z - b.Z ) < tolerance;

	static bool QAnglesAreEqual( Ang a, Ang b, float tolerance ) // mathlib.h
		=> Math.Abs( a.P - b.P ) < tolerance && Math.Abs( a.Y - b.Y ) < tolerance && Math.Abs( a.R - b.R ) < tolerance;

	void UpdateLightingRamp()
	{
		if ( VectorsAreEqual( m_vLastRampUpdatePos, GetAbsOrigin(), 0.1f ) &&
			QAnglesAreEqual( m_vLastRampUpdateAngles, GetAbsAngles(), 0.1f ) )
		{
			return;
		}

		m_vLastRampUpdatePos = GetAbsOrigin();
		m_vLastRampUpdateAngles = GetAbsAngles();

		// Sample the world lighting where we think the particles will be.
		var (f, r, u) = SourceMath.AngleVectors( GetAbsAngles() );
		Vector forward = ClientView.V( f ), right = ClientView.V( r );

		// Legacy env_steamjet entities faced left instead of forward.
		if ( m_bFaceLeft )
		{
			Vector temp = forward;
			forward = -right;
			right = temp;
		}

		Vector startPos = GetAbsOrigin();
		Vector endPos = GetAbsOrigin() + forward * (m_Speed * m_Lifetime);

		for ( int iRamp = 0; iRamp < STEAMJET_NUMRAMPS; iRamp++ )
		{
			float t = (float)iRamp / (STEAMJET_NUMRAMPS - 1);
			Vector vTestPos = startPos + (endPos - startPos) * t;

			Vector pRamp = ClientLight.WorldGetLightForPoint( vTestPos, false );

			if ( IsEmissive() )
			{
				pRamp.X += (m_clrRender.r / 255.0f);
				pRamp.Y += (m_clrRender.g / 255.0f);
				pRamp.Z += (m_clrRender.b / 255.0f);

				pRamp.X = Math.Clamp( pRamp.X, 0.0f, 1.0f );
				pRamp.Y = Math.Clamp( pRamp.Y, 0.0f, 1.0f );
				pRamp.Z = Math.Clamp( pRamp.Z, 0.0f, 1.0f );
			}
			else
			{
				pRamp.X *= (m_clrRender.r / 255.0f);
				pRamp.Y *= (m_clrRender.g / 255.0f);
				pRamp.Z *= (m_clrRender.b / 255.0f);
			}

			// Renormalize?
			float maxVal = MathF.Max( pRamp.X, MathF.Max( pRamp.Y, pRamp.Z ) );
			if ( maxVal > 1 )
			{
				pRamp = pRamp / maxVal;
			}

			m_Ramps[iRamp] = pRamp;
		}
	}
}
