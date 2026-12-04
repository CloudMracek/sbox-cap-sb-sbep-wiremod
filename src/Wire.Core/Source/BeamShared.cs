using System;
using Wire.Gmod;

namespace Wire.Source;

// beam_shared.cpp / beam_shared.h (Source SDK 2013, !CLIENT_DLL part): CInfoTarget and CBeam with its inline accessors.
// GAP: DECLARE_NETWORKCLASS / IMPLEMENT_NETWORKCLASS_ALIASED( Beam, DT_Beam ) / CNetworkVar, the predictable id (BeamCreatePredictable), UpdateTransmitState /
// SetTransmit / ShouldTransmit (FL_EDICT_FULLCHECK with a move parent) and EFL_FORCE_CHECK_TRANSMIT: no DT networking and no PVS transmit; the fields are plain members.
// the CLIENT_DLL half (C_Beam::DrawModel -> beams->DrawBeam( this )) is C_Beam in ViewBeams.cs.
// GAP: C_Beam::ShouldDraw's DX level, OnDataChanged, ComputeBounds, AddEntity (render bounds only).
// GAP: PrecacheModel of a sprite returns the string table index (ModelStringTable), the sprite itself is a client material the client has no loader for.
// GAP: BeamDamage's CTakeDamageInfo / CalculateMeleeDamageForce / DispatchTraceAttack / ApplyMultiDamage / UTIL_DecalTrace and DoSparks' g_pEffects->Sparks
// have no translated counterpart that the callers (env_beam, env_laser, not in the map) need: the calls sit beside the translated flow as comments.

/// <summary>Lightning target, just alias landmark</summary>
public class CInfoTarget : CPointEntity
{
	//info targets are like point entities except you can force them to spawn on the client
	public override void SpawnSrc()
	{
		base.SpawnSrc();

		if ( HasSpawnFlags( 0x01 ) )
		{
			// SetEFlags( EFL_FORCE_CHECK_TRANSMIT ); GAP: PVS transmit rules have no counterpart
		}
	}
}

public static class BeamFlags_t
{
	public const float MAX_BEAM_WIDTH = 102.3f, MAX_BEAM_SCROLLSPEED = 100.0f;
	public const int MAX_BEAM_NOISEAMPLITUDE = 64;
	public const int SF_BEAM_STARTON = 0x0001, SF_BEAM_TOGGLE = 0x0002, SF_BEAM_RANDOM = 0x0004, SF_BEAM_RING = 0x0008, SF_BEAM_SPARKSTART = 0x0010,
		SF_BEAM_SPARKEND = 0x0020, SF_BEAM_DECALS = 0x0040, SF_BEAM_SHADEIN = 0x0080, SF_BEAM_SHADEOUT = 0x0100, SF_BEAM_TAPEROUT = 0x0200, SF_BEAM_TEMPORARY = 0x8000;
	public const int ATTACHMENT_INDEX_BITS = 5, ATTACHMENT_INDEX_MASK = (1 << ATTACHMENT_INDEX_BITS) - 1;
	public const int MAX_BEAM_ENTS = 10;
	// beam_shared.h enum
	public const int BEAM_POINTS = 0, BEAM_ENTPOINT = 1, BEAM_ENTS = 2, BEAM_HOSE = 3, BEAM_SPLINE = 4, BEAM_LASER = 5, NUM_BEAM_TYPES = 6;
}

public class CBeam : CBaseEntity
{
	public const float MAX_BEAM_WIDTH = BeamFlags_t.MAX_BEAM_WIDTH;
	const int MAX_BEAM_ENTS = BeamFlags_t.MAX_BEAM_ENTS;
	const int BEAM_DEFAULT_HALO_SCALE = 10;
	public const int BEAM_POINTS = BeamFlags_t.BEAM_POINTS, BEAM_ENTPOINT = BeamFlags_t.BEAM_ENTPOINT, BEAM_ENTS = BeamFlags_t.BEAM_ENTS, BEAM_HOSE = BeamFlags_t.BEAM_HOSE,
		BEAM_SPLINE = BeamFlags_t.BEAM_SPLINE, BEAM_LASER = BeamFlags_t.BEAM_LASER;
	public const int SF_BEAM_TEMPORARY = BeamFlags_t.SF_BEAM_TEMPORARY, SF_BEAM_SPARKSTART = BeamFlags_t.SF_BEAM_SPARKSTART, SF_BEAM_SPARKEND = BeamFlags_t.SF_BEAM_SPARKEND, SF_BEAM_DECALS = BeamFlags_t.SF_BEAM_DECALS;
	public const int kRenderTransTexture = 2;

	protected float m_flFrameRate;
	protected float m_flHDRColorScale;
	protected float m_flFireTime;
	protected float m_flDamage;			// Damage per second to touchers.
	protected int m_nNumBeamEnts;

	int m_nHaloIndex;
	public int m_nBeamType;
	int m_nBeamFlags;
	readonly CBaseEntity?[] m_hAttachEntity = new CBaseEntity?[MAX_BEAM_ENTS];
	readonly int[] m_nAttachIndex = new int[MAX_BEAM_ENTS];
	float m_fWidth;
	float m_fEndWidth;
	float m_fFadeLength;
	float m_fHaloScale;
	float m_fAmplitude;
	float m_fStartFrame;
	float m_fSpeed;
	int m_nMinDXLevel;
	float m_flFrame;
	Vec3 m_vecEndPos;
	CBaseEntity? m_hEndEntity;
	int m_nDissolveType;
	int m_nModelIndex;

	static readonly datamap_t s_DataDesc = new( "CBeam", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CBeam>( fieldtype_t.FIELD_FLOAT, "HDRColorScale", ( e, v ) => e.m_flHDRColorScale = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBeam>( fieldtype_t.FIELD_FLOAT, "damage", ( e, v ) => e.m_flDamage = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBeam>( fieldtype_t.FIELD_INTEGER, "dissolvetype", ( e, v ) => e.m_nDissolveType = v.Int() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CBeam>( fieldtype_t.FIELD_FLOAT, "Width", ( e, d ) => e.InputWidth( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBeam>( fieldtype_t.FIELD_FLOAT, "Noise", ( e, d ) => e.InputNoise( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBeam>( fieldtype_t.FIELD_FLOAT, "ColorRedValue", ( e, d ) => e.InputColorRedValue( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBeam>( fieldtype_t.FIELD_FLOAT, "ColorGreenValue", ( e, d ) => e.InputColorGreenValue( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBeam>( fieldtype_t.FIELD_FLOAT, "ColorBlueValue", ( e, d ) => e.InputColorBlueValue( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBeam>( fieldtype_t.FIELD_FLOAT, "ScrollSpeed", ( e, d ) => e.m_fSpeed = d.value.Float() )	// DEFINE_INPUT( m_fSpeed, FIELD_FLOAT, "ScrollSpeed" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CBeam()
	{
		m_nMinDXLevel = 0;
		m_flHDRColorScale = 1.0f; // default value.
		m_nDissolveType = -1;
	}

	// CBeam::SetModel: Msg( "Setting CBeam to non-sprite model %s\n" ) needs modelinfo->GetModelType (GAP, no model info); UTIL_SetModel( this, szModelName )
	public new void SetModel( string? szModelName )
	{
		m_ModelName = szModelName;
	}

	public override void SpawnSrc()
	{
		SetMoveTypeSrc( MOVETYPE_NONE );
		SetSolidSrc( SOLID_NONE );							// Remove model & collisions
		SetRenderMode( kRenderTransTexture );

		// Opt out of all shadow routines
		AddEffects( EF_NOSHADOW | EF_NORECEIVESHADOW );

		Precache();
		Networked();
	}

	/// <summary>The entity becomes known to the client (DATA_UPDATE_CREATED of a C_Beam); the client reads the fields of this entity every frame.</summary>
	public static event Action<CBeam>? OnNetworkCreated, OnNetworkRemoved;
	bool m_bNetworked;

	void Networked()
	{
		if ( m_bNetworked ) return;
		m_bNetworked = true;
		OnNetworkCreated?.Invoke( this );
	}

	public override void UpdateOnRemove()
	{
		if ( m_bNetworked ) { m_bNetworked = false; OnNetworkRemoved?.Invoke( this ); }
		base.UpdateOnRemove();
	}

	// the recv table fields C_Beam reads (DT_Beam: m_nHaloIndex, m_fHaloScale, m_fStartFrame, m_flFrameRate, m_nNumBeamEnts, m_hAttachEntity, m_nAttachIndex, m_nMinDXLevel)
	public int GetNumBeamEnts() => m_nNumBeamEnts;
	public CBaseEntity? GetAttachEntity( int i ) => m_hAttachEntity[i];
	public int GetAttachIndex( int i ) => m_nAttachIndex[i];
	public float GetFrameRate() => m_flFrameRate;

	public virtual void Precache()
	{
		if ( GetOwnerEntity() != null )
		{
			SetStartEntity( GetOwnerEntity()! );
		}

		if ( m_hEndEntity != null )
		{
			SetEndEntity( m_hEndEntity );
		}
	}

	public override int ObjectCaps()
	{
		int flags = 0;
		if ( HasSpawnFlags( SF_BEAM_TEMPORARY ) )
			flags = unchecked( (int)FCAP_DONT_SAVE );
		return (base.ObjectCaps() & ~FCAP_ACROSS_TRANSITION) | flags;
	}

	public CBaseEntity? GetOwnerEntity() => GetOwner() as CBaseEntity;
	public void SetOwnerEntity( CBaseEntity? pOwner ) => SetOwner( pOwner );
	public void SetRenderMode( int nMode ) => m_nRenderMode = nMode;
	public void SetModelIndex( int index ) => m_nModelIndex = index;
	public int GetModelIndex() => m_nModelIndex;
	public void SetModelName( string? name ) => m_ModelName = name;
	public color32 GetRenderColor() => m_clrRender;
	public void SetRenderColor( int r, int g, int b, int a ) => m_clrRender = new color32( (byte)r, (byte)g, (byte)b, (byte)a );
	public CBaseEntity? GetMoveParent() => GetParent() as CBaseEntity;

	public void SetType( int type )
	{
		m_nBeamType = type;
	}

	public void SetBeamFlags( int flags )
	{
		m_nBeamFlags = flags;
	}

	public void SetBeamFlag( int flag )
	{
		m_nBeamFlags |= flag;
	}

	public int GetType() => m_nBeamType;

	public int GetBeamFlags() => m_nBeamFlags;

	public void SetStartEntity( CBaseEntity pEntity )
	{
		m_hAttachEntity[0] = pEntity;
		SetOwnerEntity( pEntity );
		RelinkBeam();
		// pEntity->AddEFlags( EFL_FORCE_CHECK_TRANSMIT ); GAP: no transmit rules
	}

	public void SetEndEntity( CBaseEntity pEntity )
	{
		m_hAttachEntity[m_nNumBeamEnts - 1] = pEntity;
		m_hEndEntity = pEntity;
		RelinkBeam();
		// pEntity->AddEFlags( EFL_FORCE_CHECK_TRANSMIT ); GAP: no transmit rules
	}

	//-----------------------------------------------------------------------------
	// This will change things so the abs position matches the requested spot
	//-----------------------------------------------------------------------------
	public void SetAbsStartPos( Vec3 pos )
	{
		if ( GetMoveParent() == null )
		{
			SetStartPos( pos );
			return;
		}

		// MatrixInvert( EntityToWorldTransform(), worldToBeam ); VectorTransform( pos, worldToBeam, vecLocalPos );
		SetStartPos( WorldToCollisionSpace( pos ) );
	}

	public void SetAbsEndPos( Vec3 pos )
	{
		if ( GetMoveParent() == null )
		{
			SetEndPos( pos );
			return;
		}

		SetEndPos( WorldToCollisionSpace( pos ) );
	}

	// These don't take attachments into account
	public Vec3 GetAbsStartPos()
	{
		if ( GetType() == BEAM_ENTS && GetStartEntityPtr() is { } ent )
		{
			return ent.GetAbsOrigin();
		}
		return GetAbsOrigin();
	}

	public Vec3 GetAbsEndPos()
	{
		if ( GetType() != BEAM_POINTS && GetType() != BEAM_HOSE && GetEndEntityPtr() is { } ent )
		{
			return ent.GetAbsOrigin();
		}

		if ( GetMoveParent() == null )
			return m_vecEndPos;

		// VectorTransform( m_vecEndPos, EntityToWorldTransform(), vecAbsPos );
		return CollisionToWorldSpace( m_vecEndPos );
	}

	public static CBeam BeamCreate( string pSpriteName, float width )
	{
		// Create a new entity with CBeam private data
		var pBeam = (CBeam)CEntityFactoryDictionary.EntityFactoryDictionary().Create( "beam" )!;
		pBeam.BeamInit( pSpriteName, width );
		pBeam.Networked();	// the engine networks the entity when it is created (no Spawn() on this path): the client C_Beam appears
		return pBeam;
	}

	// BeamCreatePredictable: GAP, no entity prediction (NO_ENTITY_PREDICTION path returns NULL)

	public void BeamInit( string pSpriteName, float width )
	{
		SetColor( 255, 255, 255 );
		SetBrightness( 255 );
		SetNoise( 0 );
		SetFrame( 0 );
		SetScrollRate( 0 );
		SetModelName( pSpriteName );
		SetRenderMode( kRenderTransTexture );
		SetTexture( PrecacheModel( pSpriteName ) );
		SetWidth( width );
		SetEndWidth( width );
		SetFadeLength( 0 );			// No fade

		for ( int i = 0; i < MAX_BEAM_ENTS; i++ )
		{
			m_hAttachEntity[i] = null;
			m_nAttachIndex[i] = 0;
		}

		m_nHaloIndex = 0;
		m_fHaloScale = BEAM_DEFAULT_HALO_SCALE;
		m_nBeamType = 0;
		m_nBeamFlags = 0;
	}

	public void PointsInit( Vec3 start, Vec3 end )
	{
		SetType( BEAM_POINTS );
		m_nNumBeamEnts = 2;
		SetStartPos( start );
		SetEndPos( end );
		SetStartAttachment( 0 );
		SetEndAttachment( 0 );
		RelinkBeam();
	}

	public void HoseInit( Vec3 start, Vec3 direction )
	{
		SetType( BEAM_HOSE );
		m_nNumBeamEnts = 2;
		SetStartPos( start );
		SetEndPos( direction );
		SetStartAttachment( 0 );
		SetEndAttachment( 0 );
		RelinkBeam();
	}

	public void PointEntInit( Vec3 start, CBaseEntity pEndEntity )
	{
		SetType( BEAM_ENTPOINT );
		m_nNumBeamEnts = 2;
		SetStartPos( start );
		SetEndEntity( pEndEntity );
		SetStartAttachment( 0 );
		SetEndAttachment( 0 );
		RelinkBeam();
	}

	public void EntsInit( CBaseEntity pStartEntity, CBaseEntity pEndEntity )
	{
		SetType( BEAM_ENTS );
		m_nNumBeamEnts = 2;
		SetStartEntity( pStartEntity );
		SetEndEntity( pEndEntity );
		SetStartAttachment( 0 );
		SetEndAttachment( 0 );
		RelinkBeam();
	}

	public void LaserInit( CBaseEntity pStartEntity, CBaseEntity pEndEntity )
	{
		SetType( BEAM_LASER );
		m_nNumBeamEnts = 2;
		SetStartEntity( pStartEntity );
		SetEndEntity( pEndEntity );
		SetStartAttachment( 0 );
		SetEndAttachment( 0 );
		RelinkBeam();
	}

	public void SplineInit( int nNumEnts, CBaseEntity[] pEntList, int[] attachment )
	{
		if ( nNumEnts < 2 )
		{
			SrcLog.Warning( "ERROR: Min of 2 ents required for spline beam." );
		}
		else if ( nNumEnts > MAX_BEAM_ENTS )
		{
			SrcLog.Warning( $"ERROR: Max of {MAX_BEAM_ENTS} ents allowed for spline beam." );
		}

		SetType( BEAM_SPLINE );
		for ( int i = 0; i < nNumEnts; i++ )
		{
			m_hAttachEntity[i] = pEntList[i];
			m_nAttachIndex[i] = attachment[i];
		}
		m_nNumBeamEnts = nNumEnts;
		RelinkBeam();
	}

	public void RelinkBeam()
	{
		// FIXME: Why doesn't this just define the absbox too?
		// It seems that we don't need to recompute the absbox
		// in CBaseEntity::SetObjectCollisionBox, in fact the absbox
		// computed there seems way too big
		Vec3 startPos = GetAbsStartPos(), endPos = GetAbsEndPos();

		// PORTAL: UTIL_Portal_Trace_Beam extra points are not part of this build
		// UNDONE: Should we do this to make the boxes smaller?
		//SetAbsOrigin( startPos );

		Vec3 vecBeamMin = new( Math.Min( startPos.X, endPos.X ), Math.Min( startPos.Y, endPos.Y ), Math.Min( startPos.Z, endPos.Z ) );
		Vec3 vecBeamMax = new( Math.Max( startPos.X, endPos.X ), Math.Max( startPos.Y, endPos.Y ), Math.Max( startPos.Z, endPos.Z ) );

		// SetCollisionBounds( vecBeamMin - GetAbsOrigin(), vecBeamMax - GetAbsOrigin() )
		m_vecMins = vecBeamMin - GetAbsOrigin();
		m_vecMaxs = vecBeamMax - GetAbsOrigin();
	}

	public CBaseEntity? RandomTargetname( string szName )
	{
		int total = 0;

		CBaseEntity? pEntity = null;
		CBaseEntity? pNewEntity = null;
		while ( (pNewEntity = gEntList.FindEntityByName( pNewEntity, szName )) != null )
		{
			total++;
			if ( g_EventQueue.RandomInt( 0, total - 1 ) < 1 )
				pEntity = pNewEntity;
		}
		return pEntity;
	}

	public void DoSparks( Vec3 start, Vec3 end )
	{
		if ( HasSpawnFlags( SF_BEAM_SPARKSTART | SF_BEAM_SPARKEND ) )
		{
			if ( HasSpawnFlags( SF_BEAM_SPARKSTART ) )
			{
				// g_pEffects->Sparks( start ); GAP: see the header
			}
			if ( HasSpawnFlags( SF_BEAM_SPARKEND ) )
			{
				// g_pEffects->Sparks( end );
			}
		}
	}

	// Damages anything in the beam. GAP: see the header, the damage dispatch is
	//   ClearMultiDamage(); dir = ptr->endpos - GetAbsOrigin(); VectorNormalize( dir ); nDamageType = DMG_ENERGYBEAM, DMG_DISSOLVE for m_nDissolveType == 0,
	//   DMG_DISSOLVE | DMG_SHOCK for > 0; CTakeDamageInfo info( this, this, m_flDamage * (gpGlobals->curtime - m_flFireTime), nDamageType );
	//   CalculateMeleeDamageForce( &info, dir, ptr->endpos ); pHit->DispatchTraceAttack( info, dir, ptr ); ApplyMultiDamage();
	//   if ( HasSpawnFlags( SF_BEAM_DECALS ) && pHit->IsBSPModel() ) UTIL_DecalTrace( ptr, GetDecalName() );
	public void BeamDamage( float fraction, CBaseEntity? pHit )
	{
		RelinkBeam();
		if ( fraction != 1.0 && pHit != null )
		{
			// the damage dispatch above
		}

		m_flFireTime = curtime;
	}

	public void TurnOn()
	{
		AddEffects( EF_NODRAW );
	}

	public void TurnOff()
	{
		RemoveEffects( EF_NODRAW );
	}

	// Input handler for the beam width. Sets the end width based on the beam width.
	void InputWidth( inputdata_t inputdata )
	{
		SetWidth( inputdata.value.Float() );
		SetEndWidth( inputdata.value.Float() );
	}

	void InputColorRedValue( inputdata_t inputdata )
	{
		int nNewColor = Math.Clamp( (int)inputdata.value.Float(), 0, 255 );	// FastFloatToSmallInt
		SetColor( nNewColor, m_clrRender.g, m_clrRender.b );
	}

	void InputColorGreenValue( inputdata_t inputdata )
	{
		int nNewColor = Math.Clamp( (int)inputdata.value.Float(), 0, 255 );
		SetColor( m_clrRender.r, nNewColor, m_clrRender.b );
	}

	void InputColorBlueValue( inputdata_t inputdata )
	{
		int nNewColor = Math.Clamp( (int)inputdata.value.Float(), 0, 255 );
		SetColor( m_clrRender.r, m_clrRender.g, nNewColor );
	}

	void InputNoise( inputdata_t inputdata )
	{
		SetNoise( inputdata.value.Float() );
	}

	// beam_shared.h inline accessors
	public void SetFireTime( float flFireTime ) => m_flFireTime = flFireTime;
	public void SetStartPos( Vec3 pos ) => SetLocalOrigin( pos );
	public void SetEndPos( Vec3 pos ) => m_vecEndPos = pos;
	public Vec3 WorldSpaceCenterBeam() => (GetAbsStartPos() + GetAbsEndPos()) * 0.5;
	public void SetStartAttachment( int attachment ) => m_nAttachIndex[0] = attachment;
	public void SetEndAttachment( int attachment ) => m_nAttachIndex[m_nNumBeamEnts - 1] = attachment;
	public void SetTexture( int spriteIndex ) => SetModelIndex( spriteIndex );
	public void SetHaloTexture( int spriteIndex ) => m_nHaloIndex = spriteIndex;
	public void SetHaloScale( float haloScale ) => m_fHaloScale = haloScale;
	public void SetWidth( float width ) => m_fWidth = Math.Min( MAX_BEAM_WIDTH, width );
	public void SetEndWidth( float endWidth ) => m_fEndWidth = Math.Min( MAX_BEAM_WIDTH, endWidth );
	public void SetFadeLength( float fadeLength ) => m_fFadeLength = fadeLength;
	public void SetNoise( float amplitude ) => m_fAmplitude = amplitude;
	public void SetColor( int r, int g, int b ) => SetRenderColor( r, g, b, GetRenderColor().a );
	public void SetBrightness( int brightness ) => SetRenderColorA( brightness );
	public void SetFrame( float frame ) => m_fStartFrame = frame;
	public void SetScrollRate( int speed ) => m_fSpeed = speed;
	public void SetFrameRate( float flFrameRate ) => m_flFrameRate = flFrameRate;
	public void SetMinDXLevel( int nMinDXLevel ) => m_nMinDXLevel = nMinDXLevel;
	public CBaseEntity? GetStartEntityPtr() => m_hAttachEntity[0];
	public int GetStartEntity() => m_hAttachEntity[0] is { } e ? e.EntIndex() : 0;
	public CBaseEntity? GetEndEntityPtr() => m_hAttachEntity[1];
	public int GetEndEntity() => m_hAttachEntity[m_nNumBeamEnts - 1] is { } e ? e.EntIndex() : 0;
	public int GetStartAttachment() => m_nAttachIndex[0] & BeamFlags_t.ATTACHMENT_INDEX_MASK;
	public int GetEndAttachment() => m_nAttachIndex[m_nNumBeamEnts - 1] & BeamFlags_t.ATTACHMENT_INDEX_MASK;
	public int GetTexture() => GetModelIndex();
	public float GetWidth() => m_fWidth;
	public float GetEndWidth() => m_fEndWidth;
	public float GetFadeLength() => m_fFadeLength;
	public float GetNoise() => m_fAmplitude;
	public int GetBrightness() => GetRenderColor().a;
	public float GetFrame() => m_fStartFrame;
	public float GetScrollRate() => m_fSpeed;
	public float GetHDRColorScale() => m_flHDRColorScale;
	public void SetHDRColorScale( float flScale ) => m_flHDRColorScale = flScale;
	public int GetHaloIndex() => m_nHaloIndex;
	public float GetHaloScale() => m_fHaloScale;
	public int GetMinDXLevel() => m_nMinDXLevel;
	public virtual string GetDecalName() => "BigShot";

	public void LiveForTime( float time )
	{
		SetThink( SUB_Remove );
		SetNextThink( curtime + time );
	}

	public void BeamDamageInstant( float fraction, CBaseEntity? pHit, float damage )
	{
		m_flDamage = damage;
		m_flFireTime = curtime - 1;
		BeamDamage( fraction, pHit );
	}
}
