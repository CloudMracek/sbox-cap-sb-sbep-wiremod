using Wire.Gmod;

namespace Wire.Source;

// logicrelay.cpp / logicrelay.h (Source SDK 2013 server)
//
// A message forwarder. Fires an OnTrigger output when triggered, and can be
// disabled to prevent forwarding outputs.
//
// Useful as an intermediary between one entity and another for turning on or
// off an I/O connection, or as a container for holding a set of outputs that
// can be triggered from multiple places.

public class CLogicRelay : CLogicalEntity
{
	public const int SF_REMOVE_ON_FIRE = 0x001;        // Relay will remove itself after being triggered.
	public const int SF_ALLOW_FAST_RETRIGGER = 0x002;  // Unless set, relay will disable itself until the last output is sent.

	// Outputs
	public COutputEvent m_OnTrigger = new();
	public COutputEvent m_OnSpawn = new();

	public bool IsDisabled() => m_bDisabled;

	bool m_bDisabled;
	bool m_bWaitForRefire; // Set to disallow a refire while we are waiting for our outputs to finish firing.

	static readonly datamap_t s_DataDesc = new( "CLogicRelay", CLogicalEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CLogicRelay>( fieldtype_t.FIELD_BOOLEAN, "StartDisabled", ( e, v ) => e.m_bDisabled = v.Bool() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CLogicRelay>( fieldtype_t.FIELD_VOID, "Enable", ( e, d ) => e.InputEnable( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CLogicRelay>( fieldtype_t.FIELD_VOID, "EnableRefire", ( e, d ) => e.InputEnableRefire( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CLogicRelay>( fieldtype_t.FIELD_VOID, "Disable", ( e, d ) => e.InputDisable( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CLogicRelay>( fieldtype_t.FIELD_VOID, "Toggle", ( e, d ) => e.InputToggle( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CLogicRelay>( fieldtype_t.FIELD_VOID, "Trigger", ( e, d ) => e.InputTrigger( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CLogicRelay>( fieldtype_t.FIELD_VOID, "CancelPending", ( e, d ) => e.InputCancelPending( d ) ),

		// Outputs
		DataDesc.DEFINE_OUTPUT<CLogicRelay>( e => e.m_OnTrigger, "OnTrigger" ),
		DataDesc.DEFINE_OUTPUT<CLogicRelay>( e => e.m_OnSpawn, "OnSpawn" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	/// <summary>Kickstarts a think if we have OnSpawn connections.</summary>
	public override void ActivateSrc()
	{
		base.ActivateSrc();

		if ( m_OnSpawn.NumberOfElements() > 0 )
		{
			SetNextThink( curtime + 0.01f );
		}
	}

	/// <summary>If we have OnSpawn connections, this is called shortly after spawning to fire the OnSpawn output.</summary>
	public override void ThinkSrc()
	{
		// Fire an output when we spawn. This is used for self-starting an entity
		// template -- since the logic_relay is inside the template, it gets all the
		// name and I/O connection fixup, so can target other entities in the template.
		m_OnSpawn.FireOutput( this, this );

		// We only get here if we had OnSpawn connections, so this is safe.
		if ( (m_spawnflags & SF_REMOVE_ON_FIRE) != 0 )
		{
			UTIL_Remove( this );
		}
	}

	/// <summary>Turns on the relay, allowing it to fire outputs.</summary>
	public void InputEnable( inputdata_t inputdata ) => m_bDisabled = false;

	/// <summary>Enables us to fire again. This input is only posted from our Trigger function to prevent rapid refire.</summary>
	public void InputEnableRefire( inputdata_t inputdata ) => m_bWaitForRefire = false;

	/// <summary>Cancels any I/O events in the queue that were fired by us.</summary>
	public void InputCancelPending( inputdata_t inputdata )
	{
		g_EventQueue.CancelEvents( this );

		// Stop waiting; allow another Trigger.
		m_bWaitForRefire = false;
	}

	/// <summary>Turns off the relay, preventing it from firing outputs.</summary>
	public void InputDisable( inputdata_t inputdata ) => m_bDisabled = true;

	/// <summary>Toggles the enabled/disabled state of the relay.</summary>
	public void InputToggle( inputdata_t inputdata ) => m_bDisabled = !m_bDisabled;

	/// <summary>Input handler that triggers the relay.</summary>
	public void InputTrigger( inputdata_t inputdata )
	{
		if ( (!m_bDisabled) && (!m_bWaitForRefire) )
		{
			m_OnTrigger.FireOutput( inputdata.pActivator, this );

			if ( (m_spawnflags & SF_REMOVE_ON_FIRE) != 0 )
			{
				UTIL_Remove( this );
			}
			else if ( (m_spawnflags & SF_ALLOW_FAST_RETRIGGER) == 0 )
			{
				//
				// Disable the relay so that it cannot be refired until after the last output
				// has been fired and post an input to re-enable ourselves.
				//
				m_bWaitForRefire = true;
				g_EventQueue.AddEvent( this, "EnableRefire", m_OnTrigger.GetMaxDelay() + 0.001f, this, this );
			}
		}
	}
}
