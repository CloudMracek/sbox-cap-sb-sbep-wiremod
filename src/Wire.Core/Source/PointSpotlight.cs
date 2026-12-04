using System;
using Wire.Gmod;

namespace Wire.Source;

// point_spotlight.cpp, spotlightend.h / spotlightend.cpp (server) and c_spotlight_end.cpp (client) of the Source SDK 2013.
// GAP: DECLARE_SERVERCLASS / DT_SpotlightEnd (CNetworkVar m_flLightScale, m_Radius) and UpdateTransmitState / EFL_FORCE_CHECK_TRANSMIT: no DT networking, the
// client class reads the server entity's fields (ReceiveTable).
// GAP: OnEntityEvent( ENTITY_EVENT_PARENT_CHANGED ) and the CBaseEntity::SetParent override: CBaseEntity.SetParent of the shim is not virtual and raises no entity
// event, so a parent set after Activate is not seen; Activate's GetMoveParent() test and PassParentToChildren are translated and run from there.
// GAP: AddEFlags( EFL_FORCE_ALLOW_MOVEPARENT ), PrecacheModel of the sprites (ModelStringTable only), SetMoveType( MOVETYPE_FLY ) movement of the end point
// (the end point's velocity is set, the port's physics does not integrate a MOVETYPE_FLY entity without a body).
// the beam the spotlight makes is drawn by C_Beam::DrawModel -> beams->DrawBeam (ViewBeams.cs); its sprites sprites/glow_test02 and sprites/light_glow03 (HL2) are not in the content.
// GAP: effects->CL_AllocDlight( index ) of C_SpotlightEnd: the dlight is held in C_SpotlightEnd.m_pDynamicLight with the engine fields beside it.

public class CSpotlightEnd : CBaseEntity
{
	const int MOVETYPE_FLY_SRC = 4;	// const.h MOVETYPE_FLY
	public float m_flLightScale, m_Radius;
	public Vec3 m_vSpotlightDir, m_vSpotlightOrg;

	public static event Action<CSpotlightEnd>? OnNetworkCreated, OnNetworkRemoved;

	static readonly datamap_t s_DataDesc = new( "CSpotlightEnd", CBaseEntity.BaseDataDesc );
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public override int ObjectCaps()
	{
		// Don't save and don't go across transitions
		return (base.ObjectCaps() & ~FCAP_ACROSS_TRANSITION) | unchecked( (int)FCAP_DONT_SAVE );
	}

	public override void SpawnSrc()
	{
		// Precache();
		m_flLightScale = 100;
		SetSolidSrc( SOLID_NONE );
		SetMoveTypeSrc( MOVETYPE_FLY_SRC );
		m_vecMins = m_vecMaxs = new Vec3( 0, 0, 0 );	// UTIL_SetSize( this, vec3_origin, vec3_origin )
		// AddEFlags( EFL_FORCE_CHECK_TRANSMIT ); GAP: no transmit rules
		OnNetworkCreated?.Invoke( this );
	}

	public override void UpdateOnRemove()
	{
		OnNetworkRemoved?.Invoke( this );
		base.UpdateOnRemove();
	}
}

public class C_SpotlightEnd : IClientEntity
{
	public readonly CSpotlightEnd Server;
	public CBaseEntity ServerEntity => Server;

	public float m_flLightScale = 100;
	public float m_Radius;

	/// <summary>dlight_t: key, radius, origin, die, color (ColorRGBExp32 with exponent 0).</summary>
	public class dlight_t
	{
		public int key;
		public float radius, die;
		public Vec3 origin;
		public byte r, g, b;
		public sbyte exponent;
	}
	public dlight_t? m_pDynamicLight;
	public static readonly System.Collections.Generic.List<dlight_t> Dlights = new();

	bool m_bClientThink;

	public C_SpotlightEnd( CSpotlightEnd server )
	{
		Server = server;
		m_flLightScale = 100;
		// OnDataChanged( DATA_UPDATE_CREATED ): SetNextClientThink( CLIENT_THINK_ALWAYS )
		m_bClientThink = true;
	}

	public bool ShouldDraw() => false;
	public bool ShouldInterpolate() => true;

	public void ClientThink( float frametime )
	{
		if ( !m_bClientThink ) return;
		// the recv table
		m_flLightScale = Server.m_flLightScale;
		m_Radius = Server.m_Radius;

		// If light scale is zero, don't draw light
		if ( m_flLightScale <= 0 )
			return;

		var c = Server.m_clrRender;
		// color.r = m_clrRender->r * m_clrRender->a (ColorRGBExp32 bytes: the product wraps)
		byte r = unchecked( (byte)(c.r * c.a) ), g = unchecked( (byte)(c.g * c.a) ), b = unchecked( (byte)(c.b * c.a) );
		if ( r == 0 && g == 0 && b == 0 )
			return;

		// Deal with the environment light
		if ( m_pDynamicLight == null || m_pDynamicLight.key != Server.EntIndex() )
		{
			m_pDynamicLight = new dlight_t { key = Server.EntIndex() };	// effects->CL_AllocDlight( index )
			Dlights.Add( m_pDynamicLight );
		}

		m_pDynamicLight.radius = m_flLightScale * 3.0f;
		m_pDynamicLight.origin = Server.GetAbsOrigin() + new Vec3( 0, 0, 5 );
		m_pDynamicLight.die = (float)Server.World.CurTime + 0.05f;
		m_pDynamicLight.r = r; m_pDynamicLight.g = g; m_pDynamicLight.b = b; m_pDynamicLight.exponent = 0;
	}

	public void Release()
	{
		m_bClientThink = false;
		if ( m_pDynamicLight != null ) Dlights.Remove( m_pDynamicLight );
	}
}

public class CPointSpotlight : CServerOnlyPointEntity
{
	// Spawnflags
	const int SF_SPOTLIGHT_START_LIGHT_ON = 0x1;
	const int SF_SPOTLIGHT_NO_DYNAMIC_LIGHT = 0x2;
	// beam_flags.h
	const int FBEAM_SHADEOUT = 0x00000080, FBEAM_NOTILE = 0x00000200;

	bool m_bSpotlightOn;
	bool m_bEfficientSpotlight;
	bool m_bIgnoreSolid;
	Vec3 m_vSpotlightTargetPos;
	Vec3 m_vSpotlightCurrentPos;
	Vec3 m_vSpotlightDir;
	int m_nHaloSprite;
	public CBeam? m_hSpotlight;
	public CSpotlightEnd? m_hSpotlightTarget;

	float m_flSpotlightMaxLength;
	float m_flSpotlightCurLength;
	float m_flSpotlightGoalWidth;
	float m_flHDRColorScale;
	int m_nMinDXLevel;

	public COutputEvent m_OnOn = new(), m_OnOff = new();     ///< output fires when turned on, off

	static readonly datamap_t s_DataDesc = new( "CPointSpotlight", CServerOnlyPointEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CPointSpotlight>( fieldtype_t.FIELD_BOOLEAN, "IgnoreSolid", ( e, v ) => e.m_bIgnoreSolid = v.Bool() ),
		DataDesc.DEFINE_KEYFIELD<CPointSpotlight>( fieldtype_t.FIELD_FLOAT, "SpotlightLength", ( e, v ) => e.m_flSpotlightMaxLength = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CPointSpotlight>( fieldtype_t.FIELD_FLOAT, "SpotlightWidth", ( e, v ) => e.m_flSpotlightGoalWidth = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CPointSpotlight>( fieldtype_t.FIELD_FLOAT, "HDRColorScale", ( e, v ) => e.m_flHDRColorScale = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CPointSpotlight>( fieldtype_t.FIELD_INTEGER, "mindxlevel", ( e, v ) => e.m_nMinDXLevel = v.Int() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CPointSpotlight>( fieldtype_t.FIELD_VOID, "LightOn", ( e, d ) => e.InputLightOn( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CPointSpotlight>( fieldtype_t.FIELD_VOID, "LightOff", ( e, d ) => e.InputLightOff( d ) ),
		DataDesc.DEFINE_OUTPUT<CPointSpotlight>( e => e.m_OnOn, "OnLightOn" ),
		DataDesc.DEFINE_OUTPUT<CPointSpotlight>( e => e.m_OnOff, "OnLightOff" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CPointSpotlight()
	{
		m_flHDRColorScale = 1.0f;
		m_nMinDXLevel = 0;
		m_bIgnoreSolid = false;

		// AddEFlags( EFL_FORCE_ALLOW_MOVEPARENT ); GAP: see the header
	}

	public virtual void Precache()
	{
		// Sprites.
		m_nHaloSprite = PrecacheModel( "sprites/light_glow03.vmt" );
		PrecacheModel( "sprites/glow_test02.vmt" );
	}

	public override void SpawnSrc()
	{
		Precache();

		m_vecMins = m_vecMaxs = new Vec3( 0, 0, 0 );	// UTIL_SetSize( this,vec3_origin,vec3_origin )
		AddSolidFlags( FSOLID_NOT_SOLID );
		SetMoveTypeSrc( MOVETYPE_NONE );
		m_bEfficientSpotlight = true;

		// Check for user error
		if ( m_flSpotlightMaxLength <= 0 )
		{
			SrcLog.Warning( $"{GetClassname()} ({GetDebugName()}) has an invalid spotlight length <= 0, setting to 500" );
			m_flSpotlightMaxLength = 500;
		}
		if ( m_flSpotlightGoalWidth <= 0 )
		{
			SrcLog.Warning( $"{GetClassname()} ({GetDebugName()}) has an invalid spotlight width <= 0, setting to 10" );
			m_flSpotlightGoalWidth = 10;
		}

		if ( m_flSpotlightGoalWidth > CBeam.MAX_BEAM_WIDTH )
		{
			SrcLog.Warning( $"{GetClassname()} ({GetDebugName()}) has an invalid spotlight width {m_flSpotlightGoalWidth:F1} (max {CBeam.MAX_BEAM_WIDTH:F1})." );
			m_flSpotlightGoalWidth = CBeam.MAX_BEAM_WIDTH;
		}

		// ------------------------------------
		//	Init all class vars
		// ------------------------------------
		m_vSpotlightTargetPos = new Vec3( 0, 0, 0 );
		m_vSpotlightCurrentPos = new Vec3( 0, 0, 0 );
		m_hSpotlight = null;
		m_hSpotlightTarget = null;
		m_vSpotlightDir = new Vec3( 0, 0, 0 );
		m_flSpotlightCurLength = m_flSpotlightMaxLength;

		m_bSpotlightOn = HasSpawnFlags( SF_SPOTLIGHT_START_LIGHT_ON );

		SetThink( SpotlightThink );
		SetNextThink( curtime + 0.1f );
	}

	// Computes render info for a spotlight
	void ComputeRenderInfo()
	{
		// Fade out spotlight end if past max length.
		if ( m_flSpotlightCurLength > 2 * m_flSpotlightMaxLength )
		{
			m_hSpotlightTarget!.SetRenderColorA( 0 );
			m_hSpotlight!.SetFadeLength( m_flSpotlightMaxLength );
		}
		else if ( m_flSpotlightCurLength > m_flSpotlightMaxLength )
		{
			// SetRenderColorA( float ) of the SDK takes the int conversion of (1-((cur-max)/max))
			m_hSpotlightTarget!.SetRenderColorA( (int)(1 - ((m_flSpotlightCurLength - m_flSpotlightMaxLength) / m_flSpotlightMaxLength)) );
			m_hSpotlight!.SetFadeLength( m_flSpotlightMaxLength );
		}
		else
		{
			m_hSpotlightTarget!.SetRenderColorA( 1 );
			m_hSpotlight!.SetFadeLength( m_flSpotlightCurLength );
		}

		// Adjust end width to keep beam width constant
		float flNewWidth = m_flSpotlightGoalWidth * (m_flSpotlightCurLength / m_flSpotlightMaxLength);
		flNewWidth = Math.Clamp( flNewWidth, 0.0f, CBeam.MAX_BEAM_WIDTH );
		m_hSpotlight.SetEndWidth( flNewWidth );

		// Adjust width of light on the end.
		if ( (m_spawnflags & SF_SPOTLIGHT_NO_DYNAMIC_LIGHT) != 0 )
		{
			m_hSpotlightTarget.m_flLightScale = 0.0f;
		}
		else
		{
			// <<TODO>> - magic number 1.8 depends on sprite size
			m_hSpotlightTarget.m_flLightScale = 1.8f * flNewWidth;
		}
	}

	// Creates the efficient spotlight
	void CreateEfficientSpotlight()
	{
		if ( m_hSpotlightTarget != null )
			return;

		SpotlightCreate();
		m_vSpotlightCurrentPos = SpotlightCurrentPos();
		m_hSpotlightTarget!.SetAbsOrigin( m_vSpotlightCurrentPos );
		m_hSpotlightTarget.m_vSpotlightOrg = GetAbsOrigin();
		m_hSpotlightTarget.m_vSpotlightDir = m_hSpotlightTarget.GetAbsOrigin() - m_hSpotlightTarget.m_vSpotlightOrg;
		m_flSpotlightCurLength = (float)m_hSpotlightTarget.m_vSpotlightDir.Length;
		m_hSpotlightTarget.m_vSpotlightDir = Normalize( m_hSpotlightTarget.m_vSpotlightDir );	// VectorNormalize returns the length and normalizes in place
		m_hSpotlightTarget.SetMoveTypeSrc( MOVETYPE_NONE );
		ComputeRenderInfo();

		m_OnOn.FireOutput( this, this );
	}

	public override void ActivateSrc()
	{
		base.ActivateSrc();

		if ( GetMoveParent() != null )
		{
			m_bEfficientSpotlight = false;
		}

		if ( m_bEfficientSpotlight )
		{
			if ( m_bSpotlightOn )
			{
				CreateEfficientSpotlight();
			}

			// Don't think
			SetThink( null );

			// No targetname and no parent implies this is a static beam
			// Hence, we can kill off ourselves and the end point. The beam visual will remain fixed in place
			if ( string.IsNullOrEmpty( GetEntityName() ) )
			{
				if ( m_hSpotlightTarget != null ) UTIL_Remove( m_hSpotlightTarget );
				m_hSpotlightTarget = null;

				UTIL_Remove( this );
			}
		}
		else if ( GetMoveParent() is { } pParent )
		{
			// OnEntityEvent( ENTITY_EVENT_PARENT_CHANGED ) / SetParent: GAP, see the header
			PassParentToChildren( pParent );
		}
	}

	CBaseEntity? GetMoveParent() => GetParent() as CBaseEntity;

	static Vec3 Normalize( Vec3 v )
	{
		var len = v.Length;
		return len > 0 ? v * (1.0 / len) : v;
	}

	void SpotlightThink()
	{
		if ( GetMoveParent() != null )
		{
			SetNextThink( curtime + frametime );	// TICK_INTERVAL
		}
		else
		{
			SetNextThink( curtime + 0.1f );
		}

		SpotlightUpdate();
	}

	Vec3 TraceBrushOnly( Vec3 start, Vec3 end )
	{
		// UTIL_TraceLine( start, end, MASK_SOLID_BRUSHONLY, this, COLLISION_GROUP_NONE, &tr ); tr.endpos
		var r = GmodWorld.Current.Game.TraceLine( new TraceData
		{
			Start = start,
			EndPos = end,
			Mask = 0x400B,	// MASK_SOLID_BRUSHONLY
			Filter = Backing != null ? new[] { Backing } : null,
		} );
		return r.HitPos;
	}

	void SpotlightCreate()
	{
		if ( m_hSpotlightTarget != null )
			return;

		m_vSpotlightDir = SourceMath.AngleVectors( GetAbsAngles() ).Forward;

		Vec3 vTargetPos;
		if ( m_bIgnoreSolid )
		{
			vTargetPos = GetAbsOrigin() + m_vSpotlightDir * m_flSpotlightMaxLength;
		}
		else
		{
			vTargetPos = TraceBrushOnly( GetAbsOrigin(), GetAbsOrigin() + m_vSpotlightDir * m_flSpotlightMaxLength );
		}

		m_hSpotlightTarget = (CSpotlightEnd)MapEntitiesSrc.CreateEntityByName( "spotlight_end" )!;
		m_hSpotlightTarget.SpawnSrc();
		m_hSpotlightTarget.SetAbsOrigin( vTargetPos );
		m_hSpotlightTarget.SetOwner( this );
		m_hSpotlightTarget.m_clrRender = m_clrRender;
		m_hSpotlightTarget.m_Radius = m_flSpotlightMaxLength;

		if ( (m_spawnflags & SF_SPOTLIGHT_NO_DYNAMIC_LIGHT) != 0 )
		{
			m_hSpotlightTarget.m_flLightScale = 0.0f;
		}

		//m_hSpotlight = CBeam::BeamCreate( "sprites/spotlight.vmt", m_flSpotlightGoalWidth );
		m_hSpotlight = CBeam.BeamCreate( "sprites/glow_test02.vmt", m_flSpotlightGoalWidth );
		// Set the temporary spawnflag on the beam so it doesn't save (we'll recreate it on restore)
		m_hSpotlight.SetHDRColorScale( m_flHDRColorScale );
		m_hSpotlight.AddSpawnFlags( CBeam.SF_BEAM_TEMPORARY );
		m_hSpotlight.SetColor( m_clrRender.r, m_clrRender.g, m_clrRender.b );
		m_hSpotlight.SetHaloTexture( m_nHaloSprite );
		m_hSpotlight.SetHaloScale( 60 );
		m_hSpotlight.SetEndWidth( m_flSpotlightGoalWidth );
		m_hSpotlight.SetBeamFlags( FBEAM_SHADEOUT | FBEAM_NOTILE );
		m_hSpotlight.SetBrightness( 64 );
		m_hSpotlight.SetNoise( 0 );
		m_hSpotlight.SetMinDXLevel( m_nMinDXLevel );
		m_hSpotlight.SetAbsOrigin( GetAbsOrigin() );

		if ( m_bEfficientSpotlight )
		{
			m_hSpotlight.PointsInit( GetAbsOrigin(), m_hSpotlightTarget.GetAbsOrigin() );
		}
		else
		{
			m_hSpotlight.EntsInit( m_hSpotlight, m_hSpotlightTarget );
		}

		CBaseEntity? pParent = GetMoveParent();
		if ( pParent != null )
			PassParentToChildren( pParent );
	}

	Vec3 SpotlightCurrentPos()
	{
		m_vSpotlightDir = SourceMath.AngleVectors( GetAbsAngles() ).Forward;

		//	Get beam end point.  Only collide with solid objects, not npcs
		Vec3 vEndPos = GetAbsOrigin() + (m_vSpotlightDir * 2 * m_flSpotlightMaxLength);
		if ( m_bIgnoreSolid )
		{
			return vEndPos;
		}
		else
		{
			return TraceBrushOnly( GetAbsOrigin(), vEndPos );
		}
	}

	void SpotlightDestroy()
	{
		if ( m_hSpotlight != null )
		{
			m_OnOff.FireOutput( this, this );

			UTIL_Remove( m_hSpotlight );
			if ( m_hSpotlightTarget != null ) UTIL_Remove( m_hSpotlightTarget );
			m_hSpotlight = null;
			m_hSpotlightTarget = null;
		}
	}

	// Update the direction and position of my spotlight
	void SpotlightUpdate()
	{
		// ---------------------------------------------------
		//  If I don't have a spotlight attempt to create one
		// ---------------------------------------------------
		if ( m_hSpotlight == null )
		{
			if ( m_bSpotlightOn )
			{
				// Make the spotlight
				SpotlightCreate();
			}
			else
			{
				return;
			}
		}
		else if ( !m_bSpotlightOn )
		{
			SpotlightDestroy();
			return;
		}

		if ( m_hSpotlightTarget == null )
		{
			SrcLog.Warning( "**Attempting to update point_spotlight but target ent is NULL" );
			SpotlightDestroy();
			SpotlightCreate();
			if ( m_hSpotlightTarget == null )
				return;
		}

		m_vSpotlightCurrentPos = SpotlightCurrentPos();

		//  Update spotlight target velocity
		Vec3 vTargetDir = m_vSpotlightCurrentPos - m_hSpotlightTarget.GetAbsOrigin();
		float vTargetDist = (float)vTargetDir.Length;

		// If we haven't moved at all, don't recompute
		if ( vTargetDist < 1 )
		{
			m_hSpotlightTarget.SetAbsVelocity( new Vec3( 0, 0, 0 ) );
			return;
		}

		Vec3 vecNewVelocity = Normalize( vTargetDir );
		vecNewVelocity *= (10 * vTargetDist);

		// If a large move is requested, just jump to final spot as we probably hit a discontinuity
		if ( vecNewVelocity.Length > 200 )
		{
			vecNewVelocity = Normalize( vecNewVelocity );
			vecNewVelocity *= 200;
			vTargetDir = Normalize( vTargetDir );
			m_hSpotlightTarget.SetAbsOrigin( m_vSpotlightCurrentPos );
		}
		m_hSpotlightTarget.SetAbsVelocity( vecNewVelocity );
		m_hSpotlightTarget.m_vSpotlightOrg = GetAbsOrigin();

		// Avoid sudden change in where beam fades out when cross disconinuities
		m_hSpotlightTarget.m_vSpotlightDir = m_hSpotlightTarget.GetAbsOrigin() - m_hSpotlightTarget.m_vSpotlightOrg;
		float flBeamLength = (float)m_hSpotlightTarget.m_vSpotlightDir.Length;
		m_hSpotlightTarget.m_vSpotlightDir = Normalize( m_hSpotlightTarget.m_vSpotlightDir );
		m_flSpotlightCurLength = (0.60f * m_flSpotlightCurLength) + (0.4f * flBeamLength);

		ComputeRenderInfo();

		//NDebugOverlay::Cross3D(...) GAP: no debug overlays
	}

	void InputLightOn( inputdata_t inputdata )
	{
		if ( !m_bSpotlightOn )
		{
			m_bSpotlightOn = true;
			if ( m_bEfficientSpotlight )
			{
				CreateEfficientSpotlight();
			}
		}
	}

	void InputLightOff( inputdata_t inputdata )
	{
		if ( m_bSpotlightOn )
		{
			m_bSpotlightOn = false;
			if ( m_bEfficientSpotlight )
			{
				SpotlightDestroy();
			}
		}
	}

	void PassParentToChildren( CBaseEntity pParent )
	{
		// Since the spotlight itself is server-only, parenting wouldn't look correct on the client
		// Instead, pass the parent entity down to our beams

		if ( m_hSpotlight != null )
		{
			// Ensure we are at the most up-to-date position
			m_hSpotlight.SetAbsOrigin( GetAbsOrigin() );

			m_hSpotlight.SetParent( pParent );
			// SetParent can change our solidity state
			m_hSpotlight.SetSolidSrc( SOLID_NONE );
			m_hSpotlight.SetMoveTypeSrc( MOVETYPE_NONE );

			if ( m_hSpotlightTarget != null )
			{
				m_hSpotlightTarget.SetParent( pParent );
				m_hSpotlightTarget.SetSolidSrc( SOLID_NONE );
				m_hSpotlightTarget.SetMoveTypeSrc( MOVETYPE_NONE );
			}
		}
	}
}
