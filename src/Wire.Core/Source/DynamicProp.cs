using System;
using Wire.Gmod;

namespace Wire.Source;

// baseanimating.cpp (BEGIN_DATADESC( CBaseAnimating )) and props.cpp (CBaseProp, CBreakableProp, CDynamicProp) of the Source SDK 2013: prop_dynamic.
// Only the parts a map's prop_dynamic reaches are translated: the datadescs, CBaseProp::Spawn / KeyValue, CBreakableProp::Spawn's takedamage, and
// CDynamicProp::Spawn, its inputs and its animation think.
// GAP: studio animation (CStudioHdr, LookupSequence, ResetSequence, StudioFrameAdvance, DispatchAnimEvents, GotoSequence, SelectWeightedSequence):
// the port has no studio sequences, so PropSetAnim / AnimThink keep their control flow and the engine calls sit beside it as comments; a prop
// with DefaultAnim or RandomAnimation holds its sequence number but does not animate. The sbox model's animgraph is not driven from here.
// GAP: ParsePropData / propdata.txt (no data: PARSE_FAILED_NO_DATA, which is allowed for a prop_dynamic), PrecacheModel, CBreakableProp's
// chunks/interactions/physgun states (m_iNumBreakableChunks 0 and no interaction: health 0 and DAMAGE_EVENTS_ONLY), CreateVPhysics /
// CreateBoneFollowers (the sbox layer gives the object its collider: MapLoader.Collide), CalculateBlockLOS, FL_STATICPROP bookkeeping is kept.
// GAP: CCollisionProperty's DEFINE_KEYFIELD( m_nSolidType, FIELD_CHARACTER, "solid" ) is embedded in the datadesc of CBaseEntity there; it is
// declared on CDynamicProp here because no other translated class reads a "solid" key.
// GAP: the skin: m_nSkin is the engine's model skin; MapSourceSync applies it to the renderer's material group (Fire("skin", 1) of the shim does the same).

public class CBaseAnimating : CBaseEntity
{
	public int m_nBody, m_nHitboxSet, m_nSequence;
	public float m_flPlaybackRate, m_flCycle, m_flModelScale = 1, m_fadeMinDist, m_fadeMaxDist, m_flFadeScale;
	public string? m_iszLightingOriginRelative, m_iszLightingOrigin;
	public COutputEvent m_OnIgnite = new();

	static readonly datamap_t s_DataDesc = new( "CBaseAnimating", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_INTEGER, "skin", ( e, v ) => e.m_nSkin = v.Int() ),
		DataDesc.DEFINE_INPUTFUNC<CBaseAnimating>( fieldtype_t.FIELD_INTEGER, "skin", ( e, d ) => e.m_nSkin = d.value.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_INTEGER, "body", ( e, v ) => e.m_nBody = v.Int() ),
		DataDesc.DEFINE_INPUTFUNC<CBaseAnimating>( fieldtype_t.FIELD_INTEGER, "SetBodyGroup", ( e, d ) => e.m_nBody = d.value.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_INTEGER, "hitboxset", ( e, v ) => e.m_nHitboxSet = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_INTEGER, "sequence", ( e, v ) => e.m_nSequence = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "playbackrate", ( e, v ) => e.m_flPlaybackRate = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "cycle", ( e, v ) => e.m_flCycle = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_STRING, "LightingOriginHack", ( e, v ) => e.m_iszLightingOriginRelative = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_STRING, "LightingOrigin", ( e, v ) => e.m_iszLightingOrigin = v.StringT() ),
		DataDesc.DEFINE_OUTPUT<CBaseAnimating>( e => e.m_OnIgnite, "OnIgnite" ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "fademindist", ( e, v ) => e.m_fadeMinDist = v.Float() ),
		DataDesc.DEFINE_INPUTFUNC<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "fademindist", ( e, d ) => e.m_fadeMinDist = d.value.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "fademaxdist", ( e, v ) => e.m_fadeMaxDist = v.Float() ),
		DataDesc.DEFINE_INPUTFUNC<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "fademaxdist", ( e, d ) => e.m_fadeMaxDist = d.value.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "fadescale", ( e, v ) => e.m_flFadeScale = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "modelscale", ( e, v ) => e.m_flModelScale = v.Float() ),
		DataDesc.DEFINE_INPUTFUNC<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "SetCycle", ( e, d ) => e.m_flCycle = d.value.Float() ),
		DataDesc.DEFINE_INPUTFUNC<CBaseAnimating>( fieldtype_t.FIELD_FLOAT, "SetPlaybackRate", ( e, d ) => e.m_flPlaybackRate = d.value.Float() )
		// GAP: Ignite*, BecomeRagdoll, SetLightingOrigin*, SetModelScale (vector), SetModel: no studio / fire / ragdoll in the port
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;
	public new static datamap_t BaseDataDesc => s_DataDesc;

	public int GetSkin() => m_nSkin;
	public int GetSequence() => m_nSequence;
	public float GetCycle() => m_flCycle;
	public void SetCycle( float flCycle ) => m_flCycle = flCycle;
	public float GetPlaybackRate() => m_flPlaybackRate;
	public void SetPlaybackRate( float rate ) => m_flPlaybackRate = rate;
	public void SetSequence( int nSequence ) => m_nSequence = nSequence;
}

public class CBaseProp : CBaseAnimating
{
	public float m_flAnimTime;

	static readonly datamap_t s_DataDesc = new( "CBaseProp", CBaseAnimating.BaseDataDesc );
	public override datamap_t GetDataDescMap() => s_DataDesc;
	public new static datamap_t BaseDataDesc => s_DataDesc;

	// CBaseProp::Spawn
	public override void SpawnSrc()
	{
		var szModel = GetModelName();
		if ( string.IsNullOrEmpty( szModel ) )
		{
			var o = GetAbsOrigin();
			SrcLog.Warning( $"prop at {o.X:F0} {o.Y:F0} {o.Z:F0} missing modelname" );
			UTIL_Remove( this );
			return;
		}

		// PrecacheModel( szModel ); Precache(); GAP: no precache
		SetModel( szModel );

		// Load this prop's data from the propdata file: int iResult = ParsePropData(); GAP: no propdata, PARSE_FAILED_NO_DATA is fine for a non prop_physics
		if ( GetClassname() == "prop_physics" )
		{
			// iResult == PARSE_FAILED_NO_DATA && FClassnameIs( this, "prop_physics" ): "uses model ..., which has no propdata which means it must be used on a prop_static. DELETED."
			// GAP: no propdata to tell; prop_physics is not made by this class here
		}

		SetMoveTypeSrc( MOVETYPE_PUSH );
		m_takedamage = DAMAGE_NO;
		SetNextThink( TICK_NEVER_THINK );

		m_flAnimTime = curtime;
		m_flPlaybackRate = 0.0f;
		SetCycle( 0 );
	}

	// CBaseProp::KeyValue
	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		if ( FStrEq( szKeyName, "health" ) )
		{
			// Only override props are allowed to override health.
			if ( GetClassname() == "prop_physics_override" || GetClassname() == "prop_dynamic_override" )
				return base.KeyValueSrc( szKeyName, szValue );

			return true;
		}
		else
		{
			return base.KeyValueSrc( szKeyName, szValue );
		}
	}
}

public class CBreakableProp : CBaseProp
{
	public float m_flDefaultFadeScale;

	static readonly datamap_t s_DataDesc = new( "CBreakableProp", CBaseProp.BaseDataDesc );
	public override datamap_t GetDataDescMap() => s_DataDesc;
	public new static datamap_t BaseDataDesc => s_DataDesc;

	// CBreakableProp::Spawn
	public override void SpawnSrc()
	{
		// Starts out as the default fade scale value
		m_flDefaultFadeScale = m_flFadeScale;

		base.SpawnSrc();

		if ( IsMarkedForDeletion() )
			return;

		// pStudioHdr->flags() & STUDIOHDR_FLAGS_NO_FORCED_FADE -> DisableAutoFade(); GAP: no studio header, the else branch runs
		m_flFadeScale = m_flDefaultFadeScale;

		// m_iNumBreakableChunks is 0 and no HasInteraction( PROPINTER_* ) holds without propdata (GAP): health 0, events only
		m_iHealth = 0;
		m_takedamage = DAMAGE_EVENTS_ONLY;

		m_iMaxHealth = ( m_iHealth > 0 ) ? m_iHealth : 1;

		// m_createTick, m_impactEnergyScale, m_preferredCarryAngles, the PHYSGUN_* state and SetTouch( BreakablePropTouch ): GAP, no physgun / breaking
	}
}

public class CDynamicProp : CBreakableProp
{
	public const int SF_DYNAMICPROP_USEHITBOX_FOR_RENDERBOX = 8, SF_DYNAMICPROP_DISABLE_COLLISION = 16;
	const int FL_STATICPROP = 1 << 20;

	string? m_iszDefaultAnim;
	int m_iGoalSequence, m_iTransitionDirection, m_nPendingSequence;
	bool m_bRandomAnimator, m_bStartDisabled, m_bDisableBoneFollowers, m_bUseHitboxesForRenderBox;
	float m_flNextRandAnim, m_flMinRandAnimTime, m_flMaxRandAnimTime;
	public COutputEvent m_pOutputAnimBegun = new(), m_pOutputAnimOver = new();

	static readonly datamap_t s_DataDesc = new( "CDynamicProp", CBreakableProp.BaseDataDesc,
		// Fields
		DataDesc.DEFINE_KEYFIELD<CDynamicProp>( fieldtype_t.FIELD_CHARACTER, "solid", ( e, v ) => e.m_nSolidType = (sbyte)v.Int() ), // CCollisionProperty, see the header
		DataDesc.DEFINE_KEYFIELD<CDynamicProp>( fieldtype_t.FIELD_STRING, "DefaultAnim", ( e, v ) => e.m_iszDefaultAnim = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CDynamicProp>( fieldtype_t.FIELD_BOOLEAN, "RandomAnimation", ( e, v ) => e.m_bRandomAnimator = v.Bool() ),
		DataDesc.DEFINE_KEYFIELD<CDynamicProp>( fieldtype_t.FIELD_FLOAT, "MinAnimTime", ( e, v ) => e.m_flMinRandAnimTime = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CDynamicProp>( fieldtype_t.FIELD_FLOAT, "MaxAnimTime", ( e, v ) => e.m_flMaxRandAnimTime = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CDynamicProp>( fieldtype_t.FIELD_BOOLEAN, "StartDisabled", ( e, v ) => e.m_bStartDisabled = v.Bool() ),
		DataDesc.DEFINE_KEYFIELD<CDynamicProp>( fieldtype_t.FIELD_BOOLEAN, "DisableBoneFollowers", ( e, v ) => e.m_bDisableBoneFollowers = v.Bool() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CDynamicProp>( fieldtype_t.FIELD_STRING, "SetAnimation", ( e, d ) => e.InputSetAnimation( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CDynamicProp>( fieldtype_t.FIELD_STRING, "SetDefaultAnimation", ( e, d ) => e.InputSetDefaultAnimation( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CDynamicProp>( fieldtype_t.FIELD_VOID, "TurnOn", ( e, d ) => e.InputTurnOn( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CDynamicProp>( fieldtype_t.FIELD_VOID, "TurnOff", ( e, d ) => e.InputTurnOff( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CDynamicProp>( fieldtype_t.FIELD_VOID, "Enable", ( e, d ) => e.InputTurnOn( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CDynamicProp>( fieldtype_t.FIELD_VOID, "Disable", ( e, d ) => e.InputTurnOff( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CDynamicProp>( fieldtype_t.FIELD_VOID, "EnableCollision", ( e, d ) => e.InputEnableCollision( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CDynamicProp>( fieldtype_t.FIELD_VOID, "DisableCollision", ( e, d ) => e.InputDisableCollision( d ) ),

		// Outputs
		DataDesc.DEFINE_OUTPUT<CDynamicProp>( e => e.m_pOutputAnimBegun, "OnAnimationBegun" ),
		DataDesc.DEFINE_OUTPUT<CDynamicProp>( e => e.m_pOutputAnimOver, "OnAnimationDone" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;
	public new static datamap_t BaseDataDesc => s_DataDesc;

	public CDynamicProp()
	{
		m_nPendingSequence = -1;
		// if ( g_pGameRules->IsMultiplayer() ) UseClientSideAnimation(); GAP: no client side animation
		m_iGoalSequence = -1;
	}

	public override void SpawnSrc()
	{
		// Condense classname's to one, except for "prop_dynamic_override"
		if ( FClassnameIs( this, "dynamic_prop" ) )
		{
			m_iClassname = "prop_dynamic";
		}

		// If the prop is not-solid, the bounding box needs to be
		// OBB to correctly surround the prop as it rotates.
		// Check the classname so we don't mess with doors & other derived classes.
		if ( GetSolid() == SOLID_NONE && FClassnameIs( this, "prop_dynamic" ) )
		{
			SetSolidSrc( SOLID_OBB );
			AddSolidFlags( FSOLID_NOT_SOLID );
		}

		base.SpawnSrc();

		if ( IsMarkedForDeletion() )
			return;

		// Now condense all classnames to one
		if ( FClassnameIs( this, "dynamic_prop" ) || FClassnameIs( this, "prop_dynamic_override" ) )
		{
			m_iClassname = "prop_dynamic";
		}

		AddFlag( FL_STATICPROP );

		if ( m_bRandomAnimator || !string.IsNullOrEmpty( m_iszDefaultAnim ) )
		{
			RemoveFlag( FL_STATICPROP );

			if ( m_bRandomAnimator )
			{
				SetThink( AnimThink );
				m_flNextRandAnim = curtime + g_EventQueue.RandomFloat( m_flMinRandAnimTime, m_flMaxRandAnimTime ); // random->RandomFloat( m_flMinRandAnimTime, m_flMaxRandAnimTime )
				SetNextThink( curtime + m_flNextRandAnim + 0.1f );
			}
			else
			{
				PropSetAnim( m_iszDefaultAnim );
			}
		}

		// CreateVPhysics(); BoneFollowerHierarchyChanged(); GAP: the sbox layer builds the collider

		if ( m_bStartDisabled )
		{
			AddEffects( EF_NODRAW );
		}

		// if ( !PropDataOverrodeBlockLOS() ) CalculateBlockLOS(); GAP: no LOS blocking

		m_bUseHitboxesForRenderBox = HasSpawnFlags( SF_DYNAMICPROP_USEHITBOX_FOR_RENDERBOX );

		if ( HasSpawnFlags( SF_DYNAMICPROP_DISABLE_COLLISION ) )
		{
			AddSolidFlags( FSOLID_NOT_SOLID );
		}
	}

	// CDynamicProp::AnimThink
	void AnimThink()
	{
		if ( m_nPendingSequence != -1 )
		{
			FinishSetSequence( m_nPendingSequence );
			m_nPendingSequence = -1;
		}

		if ( m_bRandomAnimator && m_flNextRandAnim < curtime )
		{
			// ResetSequence( SelectWeightedSequence( ACT_IDLE ) ); ResetClientsideFrame(); GAP: no studio sequences

			// Fire output
			m_pOutputAnimBegun.FireOutput( null, this );

			m_flNextRandAnim = curtime + g_EventQueue.RandomFloat( m_flMinRandAnimTime, m_flMaxRandAnimTime );
		}

		// SequenceLoops() is the studio sequence's looping flag: GAP, taken as false
		if ( ((m_iTransitionDirection > 0 && GetCycle() >= 0.999f) || (m_iTransitionDirection < 0 && GetCycle() <= 0.0f)) )
		{
			if ( GetSequence() != m_iGoalSequence )
			{
				PropSetSequence( m_iGoalSequence );
			}
			else
			{
				// Fire output
				m_pOutputAnimOver.FireOutput( null, this );

				// If I'm a random animator, think again when it's time to change sequence
				if ( m_bRandomAnimator )
				{
					SetNextThink( curtime + m_flNextRandAnim + 0.1f );
				}
				else
				{
					if ( !string.IsNullOrEmpty( m_iszDefaultAnim ) )
					{
						PropSetAnim( m_iszDefaultAnim );
					}
				}
			}
		}
		else
		{
			SetNextThink( curtime + 0.1f );
		}

		// StudioFrameAdvance(); DispatchAnimEvents( this ); m_BoneFollowerManager.UpdateBoneFollowers( this ); GAP: no studio
	}

	// Sets an animation by sequence name or activity name.
	void PropSetAnim( string? szAnim )
	{
		if ( szAnim == null )
			return;

		// int nSequence = LookupSequence( szAnim ); GAP: no studio sequences, the name never resolves
		int nSequence = -1;

		// Set to the desired anim, or default anim if the desired is not present
		if ( nSequence > -1 ) // ACTIVITY_NOT_AVAILABLE
		{
			PropSetSequence( nSequence );

			// Fire output
			m_pOutputAnimBegun.FireOutput( null, this );
		}
		else
		{
			// Not available try to get default anim
			SrcLog.Warning( $"Dynamic prop {GetDebugName()}: no sequence named:{szAnim}" );
			SetSequence( 0 );
		}
	}

	void InputSetAnimation( inputdata_t inputdata ) => PropSetAnim( inputdata.value.String() );

	void InputSetDefaultAnimation( inputdata_t inputdata ) => m_iszDefaultAnim = inputdata.value.StringT();

	// Helper in case we have to async load the sequence
	void FinishSetSequence( int nSequence )
	{
		SetCycle( 0 );
		m_flAnimTime = curtime;
		// ResetSequence( nSequence ); ResetClientsideFrame(); GAP: no studio sequences
		SetSequence( nSequence );
		RemoveFlag( FL_STATICPROP );
		SetPlaybackRate( m_iTransitionDirection > 0 ? 1.0f : -1.0f );
		SetCycle( m_iTransitionDirection > 0 ? 0.0f : 0.999f );
	}

	// Sets the sequence and starts thinking.
	void PropSetSequence( int nSequence )
	{
		m_iGoalSequence = nSequence;

		float flInterval = 0.1f;

		// if ( GotoSequence( GetSequence(), GetCycle(), GetPlaybackRate(), m_iGoalSequence, nNextSequence, nextCycle, m_iTransitionDirection ) ) FinishSetSequence( nNextSequence );
		// GAP: GotoSequence reads the studio's sequence transitions; with none, the goal is entered directly
		m_iTransitionDirection = 1;
		FinishSetSequence( nSequence );

		SetThink( AnimThink );
		if ( GetNextThink() <= curtime )
			SetNextThink( curtime + flInterval );
	}

	// NOTE: To avoid risk, currently these do nothing about collisions, only visually on/off
	void InputTurnOn( inputdata_t inputdata ) => RemoveEffects( EF_NODRAW );

	void InputTurnOff( inputdata_t inputdata ) => AddEffects( EF_NODRAW );

	void InputDisableCollision( inputdata_t inputdata ) => AddSolidFlags( FSOLID_NOT_SOLID );

	void InputEnableCollision( inputdata_t inputdata ) => RemoveSolidFlags( FSOLID_NOT_SOLID );
}
