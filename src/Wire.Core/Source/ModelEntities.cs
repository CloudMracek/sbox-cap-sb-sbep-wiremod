using Wire.Gmod;

namespace Wire.Source;

// modelentities.cpp / modelentities.h (Source SDK 2013 server): CFuncBrush (func_brush). CTriggerBrush (trigger_brush, "DVS TODO:
// obsolete, remove") is not translated, no instance on sb_caexian.
// GAP: VPhysicsInitShadow and modelinfo->GetModelContents (CreateVPhysics) are the engine layer's: its collider follows the solid
// flags this class sets. DrawDebugTextOverlays has no counterpart.

public class CFuncBrush : CBaseEntity
{
	//!! replace this with generic start enabled/disabled
	public const int SF_WALL_START_OFF = 0x0001;
	public const int SF_IGNORE_PLAYERUSE = 0x0002;

	public override int ObjectCaps() => HasSpawnFlags( SF_IGNORE_PLAYERUSE ) ? base.ObjectCaps() : base.ObjectCaps() | FCAP_IMPULSE_USE;

	public enum BrushSolidities_e
	{
		BRUSHSOLID_TOGGLE = 0,
		BRUSHSOLID_NEVER = 1,
		BRUSHSOLID_ALWAYS = 2,
	}

	public BrushSolidities_e m_iSolidity;
	public int m_iDisabled;
	public bool m_bSolidBsp;
	public string? m_iszExcludedClass;
	public bool m_bInvertExclusion;

	static readonly datamap_t s_DataDesc = new( "CFuncBrush", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_INPUTFUNC<CFuncBrush>( fieldtype_t.FIELD_VOID, "Enable", ( e, d ) => e.InputTurnOn( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncBrush>( fieldtype_t.FIELD_VOID, "Disable", ( e, d ) => e.InputTurnOff( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncBrush>( fieldtype_t.FIELD_VOID, "Toggle", ( e, d ) => e.InputToggle( d ) ),
		DataDesc.DEFINE_KEYFIELD<CFuncBrush>( fieldtype_t.FIELD_INTEGER, "StartDisabled", ( e, v ) => e.m_iDisabled = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CFuncBrush>( fieldtype_t.FIELD_INTEGER, "Solidity", ( e, v ) => e.m_iSolidity = (BrushSolidities_e)v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CFuncBrush>( fieldtype_t.FIELD_BOOLEAN, "solidbsp", ( e, v ) => e.m_bSolidBsp = v.Bool() ),
		DataDesc.DEFINE_KEYFIELD<CFuncBrush>( fieldtype_t.FIELD_STRING, "excludednpc", ( e, v ) => e.m_iszExcludedClass = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CFuncBrush>( fieldtype_t.FIELD_BOOLEAN, "invert_exclusion", ( e, v ) => e.m_bInvertExclusion = v.Bool() ),

		DataDesc.DEFINE_INPUTFUNC<CFuncBrush>( fieldtype_t.FIELD_STRING, "SetExcluded", ( e, d ) => e.InputSetExcluded( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CFuncBrush>( fieldtype_t.FIELD_BOOLEAN, "SetInvert", ( e, d ) => e.InputSetInvert( d ) )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public override void SpawnSrc()
	{
		SetMoveTypeSrc( MOVETYPE_PUSH );  // so it doesn't get pushed by anything

		SetSolidSrc( SOLID_VPHYSICS );
		// AddEFlags( EFL_USE_PARTITION_WHEN_NOT_SOLID ); spatial partition flag, no counterpart

		if ( m_iSolidity == BrushSolidities_e.BRUSHSOLID_NEVER )
		{
			AddSolidFlags( FSOLID_NOT_SOLID );
		}

		SetModel( GetModelName() );

		if ( m_iDisabled != 0 )
			TurnOff();

		// If it can't move/go away, it's really part of the world
		if ( GetEntityName().Length == 0 || m_iParent == null )
			AddFlag( FL_WORLDBRUSH );

		CreateVPhysics();

		// Slam the object back to solid - if we really want it to be solid.
		if ( m_bSolidBsp )
		{
			SetSolidSrc( SOLID_BSP );
		}
	}

	public bool CreateVPhysics()
	{
		// NOTE: Don't init this static.  It's pretty common for these to be constrained
		// and dynamically parented.  Initing shadow avoids having to destroy the physics
		// object later and lose the constraints.
		// IPhysicsObject *pPhys = VPhysicsInitShadow(false, false); GAP: the engine layer's collider; a brush without solid contents
		// (MASK_SOLID|MASK_PLAYERSOLID|MASK_NPCSOLID) gets pPhys->EnableCollisions( false ) there.
		return true;
	}

	/// <summary>Input handler for toggling the hidden/shown state of the brush.</summary>
	public void InputToggle( inputdata_t inputdata )
	{
		if ( IsOn() )
		{
			TurnOff();
			return;
		}

		TurnOn();
	}

	/// <summary>Input handler for hiding the brush.</summary>
	public void InputTurnOff( inputdata_t inputdata ) => TurnOff();

	/// <summary>Input handler for showing the brush.</summary>
	public void InputTurnOn( inputdata_t inputdata ) => TurnOn();

	public void InputSetExcluded( inputdata_t inputdata ) => m_iszExcludedClass = inputdata.value.StringT();

	public void InputSetInvert( inputdata_t inputdata ) => m_bInvertExclusion = inputdata.value.Bool();

	/// <summary>Hides the brush.</summary>
	public virtual void TurnOff()
	{
		if ( !IsOn() )
			return;

		if ( m_iSolidity != BrushSolidities_e.BRUSHSOLID_ALWAYS )
		{
			AddSolidFlags( FSOLID_NOT_SOLID );
		}

		AddEffects( EF_NODRAW );
		m_iDisabled = 1;
	}

	/// <summary>Shows the brush.</summary>
	public virtual void TurnOn()
	{
		if ( IsOn() )
			return;

		if ( m_iSolidity != BrushSolidities_e.BRUSHSOLID_NEVER )
		{
			RemoveSolidFlags( FSOLID_NOT_SOLID );
		}

		RemoveEffects( EF_NODRAW );
	}

	public virtual bool IsOn() => !IsEffectActive( EF_NODRAW );
}
