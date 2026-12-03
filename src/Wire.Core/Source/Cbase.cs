using System;
using System.Collections.Generic;
using System.Globalization;
using Wire.Gmod;

namespace Wire.Source;

// cbase.cpp (Source SDK 2013 server): entity I/O. CEventAction (one "target,input,parameter,delay,times" connection of an output),
// CBaseEntityOutput / COutputEvent (an output and its list of actions), CEventQueue (the prioritized queue of pending inputs,
// serviced once per server frame), variant_t (the value an input carries).
// GAP: save/restore (CEventsSaveDataOps, CEventQueue::Save/Restore) has no counterpart; DevMsg / ADD_DEBUG_HISTORY go to Log.

public enum fieldtype_t
{
	FIELD_VOID = 0, FIELD_FLOAT, FIELD_STRING, FIELD_VECTOR, FIELD_QUATERNION, FIELD_INTEGER, FIELD_BOOLEAN, FIELD_SHORT, FIELD_CHARACTER,
	FIELD_COLOR32, FIELD_EMBEDDED, FIELD_CUSTOM, FIELD_CLASSPTR, FIELD_EHANDLE, FIELD_EDICT, FIELD_POSITION_VECTOR, FIELD_TIME, FIELD_TICK,
	FIELD_MODELNAME, FIELD_SOUNDNAME, FIELD_INPUT, FIELD_FUNCTION, FIELD_VMATRIX, FIELD_VMATRIX_WORLDSPACE, FIELD_MATRIX3X4_WORLDSPACE,
	FIELD_INTERVAL, FIELD_MODELINDEX, FIELD_MATERIALINDEX, FIELD_VECTOR2D,
}

/// <summary>color32.</summary>
public readonly record struct color32( byte r, byte g, byte b, byte a );

/// <summary>variant_t: a value of one of the I/O field types.</summary>
public struct variant_t
{
	bool bVal; string? iszVal; int iVal; float flVal; Vec3 vecVal; color32 rgbaVal; CBaseEntity? eVal;
	fieldtype_t fieldType;

	public fieldtype_t FieldType() => fieldType;
	public bool Bool() => fieldType == fieldtype_t.FIELD_BOOLEAN && bVal;
	public string String() => fieldType == fieldtype_t.FIELD_STRING ? iszVal ?? "" : ToString();
	public int Int() => fieldType == fieldtype_t.FIELD_INTEGER ? iVal : 0;
	public float Float() => fieldType == fieldtype_t.FIELD_FLOAT ? flVal : 0;
	public CBaseEntity? Entity() => fieldType == fieldtype_t.FIELD_EHANDLE ? eVal : null;
	public color32 Color32() => rgbaVal;
	public Vec3 Vector3D() => fieldType is fieldtype_t.FIELD_VECTOR or fieldtype_t.FIELD_POSITION_VECTOR ? vecVal : Vec3.Zero;
	/// <summary>The string a FIELD_STRING holds, null for NULL_STRING.</summary>
	public string? StringT() => iszVal;

	public void SetBool( bool b ) { bVal = b; fieldType = fieldtype_t.FIELD_BOOLEAN; }
	public void SetString( string? str ) { iszVal = str; fieldType = fieldtype_t.FIELD_STRING; }
	public void SetInt( int val ) { iVal = val; fieldType = fieldtype_t.FIELD_INTEGER; }
	public void SetFloat( float val ) { flVal = val; fieldType = fieldtype_t.FIELD_FLOAT; }
	public void SetEntity( CBaseEntity? val ) { eVal = val; fieldType = fieldtype_t.FIELD_EHANDLE; }
	public void SetVector3D( Vec3 val ) { vecVal = val; fieldType = fieldtype_t.FIELD_VECTOR; }
	public void SetColor32( int r, int g, int b, int a = 0 ) { rgbaVal = new color32( (byte)r, (byte)g, (byte)b, (byte)a ); fieldType = fieldtype_t.FIELD_COLOR32; }
	/// <summary>Set( FIELD_VOID, NULL ).</summary>
	public void SetVoid() { fieldType = fieldtype_t.FIELD_VOID; }

	/// <summary>
	/// Converts the variant to a new type. This function defines which I/O types can be automatically converted between. Connections that
	/// require an unsupported conversion will cause an error message at runtime. -> true on success, false if the conversion is not legal.
	/// </summary>
	public bool Convert( fieldtype_t newType, CGlobalEntityList? entList = null )
	{
		if ( newType == fieldType ) return true;

		// Converting to a null value is easy.
		if ( newType == fieldtype_t.FIELD_VOID ) { SetVoid(); return true; }

		// FIELD_INPUT accepts the variant type directly.
		if ( newType == fieldtype_t.FIELD_INPUT ) return true;

		switch ( fieldType )
		{
			case fieldtype_t.FIELD_INTEGER:
				switch ( newType )
				{
					case fieldtype_t.FIELD_FLOAT: SetFloat( iVal ); return true;
					case fieldtype_t.FIELD_BOOLEAN: SetBool( iVal != 0 ); return true;
				}
				break;
			case fieldtype_t.FIELD_FLOAT:
				switch ( newType )
				{
					case fieldtype_t.FIELD_INTEGER: SetInt( (int)flVal ); return true;
					case fieldtype_t.FIELD_BOOLEAN: SetBool( flVal != 0 ); return true;
				}
				break;
			// Everyone must convert from FIELD_STRING if possible, since parameter overrides are always passed as strings.
			case fieldtype_t.FIELD_STRING:
				switch ( newType )
				{
					case fieldtype_t.FIELD_INTEGER: SetInt( iszVal != null ? MapEntities.Atoi( iszVal ) : 0 ); return true;
					case fieldtype_t.FIELD_FLOAT: SetFloat( iszVal != null ? (float)MapEntities.Atof( iszVal ) : 0 ); return true;
					case fieldtype_t.FIELD_BOOLEAN: SetBool( iszVal != null && MapEntities.Atoi( iszVal ) != 0 ); return true;
					case fieldtype_t.FIELD_VECTOR:
					{
						var tmpVec = Vec3.Zero;
						if ( !Cbase.SscanfFloats( iszVal ?? "", true, out tmpVec ) )
						{
							// Try sucking out 3 floats with no []s
							Cbase.SscanfFloats( iszVal ?? "", false, out tmpVec );
						}
						SetVector3D( tmpVec );
						return true;
					}
					case fieldtype_t.FIELD_COLOR32:
					{
						int nRed = 0, nGreen = 0, nBlue = 0, nAlpha = 255;
						var got = Cbase.SscanfInts( iszVal ?? "", 4 );
						if ( got.Count > 0 ) nRed = got[0];
						if ( got.Count > 1 ) nGreen = got[1];
						if ( got.Count > 2 ) nBlue = got[2];
						if ( got.Count > 3 ) nAlpha = got[3];
						SetColor32( nRed, nGreen, nBlue, nAlpha );
						return true;
					}
					case fieldtype_t.FIELD_EHANDLE:
					{
						// convert the string to an entity by locating it by classname
						CBaseEntity? ent = null;
						if ( iszVal != null )
						{
							// FIXME: do we need to pass an activator in here?
							ent = entList?.FindEntityByName( null, iszVal );
						}
						SetEntity( ent );
						return true;
					}
				}
				break;
			case fieldtype_t.FIELD_EHANDLE:
				switch ( newType )
				{
					case fieldtype_t.FIELD_STRING:
						// take the entities targetname as the string
						if ( eVal != null ) SetString( eVal.GetEntityName() );
						return true;
				}
				break;
		}

		// invalid conversion
		return false;
	}

	/// <summary>All types must be able to display as strings for debugging purposes.</summary>
	public override string ToString()
	{
		switch ( fieldType )
		{
			case fieldtype_t.FIELD_STRING: return iszVal ?? "";
			case fieldtype_t.FIELD_BOOLEAN: return bVal ? "true" : "false";
			case fieldtype_t.FIELD_INTEGER: return iVal.ToString( CultureInfo.InvariantCulture );
			case fieldtype_t.FIELD_FLOAT: return Cbase.G( flVal );
			case fieldtype_t.FIELD_COLOR32: return $"{rgbaVal.r} {rgbaVal.g} {rgbaVal.b} {rgbaVal.a}";
			case fieldtype_t.FIELD_VECTOR: return $"[{Cbase.G( vecVal.X )} {Cbase.G( vecVal.Y )} {Cbase.G( vecVal.Z )}]";
			case fieldtype_t.FIELD_VOID: return "";
			case fieldtype_t.FIELD_EHANDLE: return eVal != null ? eVal.GetEntityName() : "<<null entity>>";
		}
		return "No conversion to string";
	}
}

/// <summary>inputdata_t: what an input handler is given.</summary>
public sealed class inputdata_t
{
	public Entity? pActivator;
	public Entity? pCaller;
	public variant_t value;
	public int nOutputID;
}

/// <summary>CEventAction: one connection of an output ("target,input,parameter,delay,times to fire").</summary>
public sealed class CEventAction
{
	public const int EVENT_FIRE_ALWAYS = -1;
	/// <summary>VMF_IOPARAM_STRING_DELIMITER: the separator newer compilers write between the fields of a connection.</summary>
	public const char VMF_IOPARAM_STRING_DELIMITER = (char)0x1b;

	public string? m_iTarget; // name of the entity(s) to cause the action in
	public string? m_iTargetInput; // the name of the action to fire
	public string? m_iParameter; // parameter to send, 0 if none
	public float m_flDelay; // the number of seconds to wait before firing the action
	public int m_nTimesToFire; // The number of times to fire this event, or EVENT_FIRE_ALWAYS.
	public int m_iIDStamp; // unique identifier stamp
	public static int s_iNextIDStamp = 0;
	public CEventAction? m_pNext;

	/// <summary>Creates an event action and assigns it an unique ID stamp. ActionData - the map file data block descibing the event action.</summary>
	public CEventAction( string? ActionData )
	{
		m_pNext = null;
		m_iIDStamp = ++s_iNextIDStamp;

		m_flDelay = 0;
		m_iTarget = null;
		m_iParameter = null;
		m_iTargetInput = null;
		m_nTimesToFire = EVENT_FIRE_ALWAYS;

		if ( ActionData == null ) return;

		char chDelim = VMF_IOPARAM_STRING_DELIMITER;
		if ( ActionData.IndexOf( VMF_IOPARAM_STRING_DELIMITER ) < 0 ) chDelim = ',';

		// Parse the target name.
		int psz = Cbase.nexttoken( out var szToken, ActionData, 0, chDelim );
		if ( szToken.Length > 0 ) m_iTarget = szToken;

		// Parse the input name.
		psz = Cbase.nexttoken( out szToken, ActionData, psz, chDelim );
		if ( szToken.Length > 0 ) m_iTargetInput = szToken;
		else m_iTargetInput = "Use";

		// Parse the parameter override.
		psz = Cbase.nexttoken( out szToken, ActionData, psz, chDelim );
		if ( szToken.Length > 0 ) m_iParameter = szToken;

		// Parse the delay.
		psz = Cbase.nexttoken( out szToken, ActionData, psz, chDelim );
		if ( szToken.Length > 0 ) m_flDelay = (float)MapEntities.Atof( szToken );

		// Parse the number of times to fire.
		Cbase.nexttoken( out szToken, ActionData, psz, chDelim );
		if ( szToken.Length > 0 )
		{
			m_nTimesToFire = MapEntities.Atoi( szToken );
			if ( m_nTimesToFire == 0 ) m_nTimesToFire = EVENT_FIRE_ALWAYS;
		}
	}
}

/// <summary>CBaseEntityOutput: an output of an entity and the actions connected to it.</summary>
public class CBaseEntityOutput
{
	protected variant_t m_Value;
	protected CEventAction? m_ActionList;

	/// <summary>Returns the highest-valued delay in our list of event actions.</summary>
	public float GetMaxDelay()
	{
		float flMaxDelay = 0;
		var ev = m_ActionList;
		while ( ev != null )
		{
			if ( ev.m_flDelay > flMaxDelay ) flMaxDelay = ev.m_flDelay;
			ev = ev.m_pNext;
		}
		return flMaxDelay;
	}

	/// <summary>
	/// Fires the event, causing a sequence of action to occur in other ents. pActivator - Entity that initiated this sequence of actions.
	/// pCaller - Entity that is actually causing the event.
	/// </summary>
	public void FireOutput( variant_t Value, Entity? pActivator, Entity? pCaller, float fDelay = 0 )
	{
		var queue = CEventQueue.Of( pCaller );

		// Iterate through all eventactions and fire them off.
		var ev = m_ActionList;
		CEventAction? prev = null;

		while ( ev != null )
		{
			if ( ev.m_iParameter == null )
			{
				// Post the event with the default parameter.
				queue.AddEvent( ev.m_iTarget, ev.m_iTargetInput!, Value, ev.m_flDelay + fDelay, pActivator, pCaller, ev.m_iIDStamp );
			}
			else
			{
				// Post the event with a parameter override.
				var ValueOverride = new variant_t();
				ValueOverride.SetString( ev.m_iParameter );
				queue.AddEvent( ev.m_iTarget, ev.m_iTargetInput!, ValueOverride, ev.m_flDelay, pActivator, pCaller, ev.m_iIDStamp );
			}

			if ( ev.m_flDelay != 0 )
				queue.DevMsg( $"({Cbase.F2( queue.curtime )}) output: ({(pCaller != null ? pCaller.GetClass() : "NULL")},{(pCaller != null ? pCaller.GetName() : "NULL")}) -> ({ev.m_iTarget},{ev.m_iTargetInput},{ev.m_flDelay.ToString( "0.0", CultureInfo.InvariantCulture )})({ev.m_iParameter})" );
			else
				queue.DevMsg( $"({Cbase.F2( queue.curtime )}) output: ({(pCaller != null ? pCaller.GetClass() : "NULL")},{(pCaller != null ? pCaller.GetName() : "NULL")}) -> ({ev.m_iTarget},{ev.m_iTargetInput})({ev.m_iParameter})" );

			// Remove the event action from the list if it was set to be fired a finite number of times (and has been).
			bool bRemove = false;
			if ( ev.m_nTimesToFire != CEventAction.EVENT_FIRE_ALWAYS )
			{
				ev.m_nTimesToFire--;
				if ( ev.m_nTimesToFire == 0 )
				{
					queue.DevMsg( $"Removing from action list: ({(pCaller != null ? pCaller.GetClass() : "NULL")},{(pCaller != null ? pCaller.GetName() : "NULL")}) -> ({ev.m_iTarget},{ev.m_iTargetInput})" );
					bRemove = true;
				}
			}

			if ( !bRemove )
			{
				prev = ev;
				ev = ev.m_pNext;
			}
			else
			{
				if ( prev != null ) prev.m_pNext = ev.m_pNext;
				else m_ActionList = ev.m_pNext;
				ev = ev.m_pNext;
			}
		}
	}

	public void ParseEventAction( string EventData ) => AddEventAction( new CEventAction( EventData ) );

	public void AddEventAction( CEventAction pEventAction )
	{
		pEventAction.m_pNext = m_ActionList;
		m_ActionList = pEventAction;
	}

	public CEventAction? GetFirstAction() => m_ActionList;

	public int NumberOfElements()
	{
		int count = 0;
		for ( var ev = m_ActionList; ev != null; ev = ev.m_pNext ) count++;
		return count;
	}
}

/// <summary>COutputEvent: an output without a value.</summary>
public sealed class COutputEvent : CBaseEntityOutput
{
	/// <summary>Parameterless firing of an event.</summary>
	public void FireOutput( Entity? pActivator, Entity? pCaller, float fDelay = 0 )
	{
		var Val = new variant_t();
		Val.SetVoid();
		FireOutput( Val, pActivator, pCaller, fDelay );
	}
}

/// <summary>COutputVariable&lt;T&gt; (entityoutput.h): an output that carries a value (COutputInt, COutputFloat, COutputString ...).</summary>
public sealed class COutputVariable : CBaseEntityOutput
{
	readonly fieldtype_t type;
	public COutputVariable( fieldtype_t type ) { this.type = type; m_Value.SetVoid(); }

	public void Set( variant_t value, Entity? pActivator, Entity? pCaller )
	{
		m_Value = value;
		FireOutput( m_Value, pActivator, pCaller );
	}
	public void Set( int value, Entity? pActivator, Entity? pCaller ) { var v = new variant_t(); v.SetInt( value ); Set( v, pActivator, pCaller ); }
	public void Set( float value, Entity? pActivator, Entity? pCaller ) { var v = new variant_t(); v.SetFloat( value ); Set( v, pActivator, pCaller ); }
	public void Set( string? value, Entity? pActivator, Entity? pCaller ) { var v = new variant_t(); v.SetString( value ); Set( v, pActivator, pCaller ); }
	public fieldtype_t ValueFieldType => type;
}

/// <summary>EventQueuePrioritizedEvent_t (eventqueue.h).</summary>
sealed class EventQueuePrioritizedEvent_t
{
	public float m_flFireTime;
	public string? m_iTarget;
	public string m_iTargetInput = "";
	public Entity? m_pActivator;
	public Entity? m_pCaller;
	public int m_iOutputID;
	public CBaseEntity? m_pEntTarget; // a pointer to the entity to target; overrides m_iTarget
	public variant_t m_VariantValue; // variable-type parameter
	public EventQueuePrioritizedEvent_t? m_pNext;
	public EventQueuePrioritizedEvent_t? m_pPrev;
}

/// <summary>
/// CEventQueue (eventqueue.h): a prioritized queue of entity I/O events. Events can be posted with a nonzero delay, which determines how long
/// they are held before being dispatched to their recipients. The queue is serviced once per server frame (after the entities think).
/// GAP (shim): g_EventQueue is one per <see cref="GmodWorld"/> (one GMod server); the engine's frame is the world's tick.
/// </summary>
public sealed class CEventQueue
{
	readonly EventQueuePrioritizedEvent_t m_Events = new();
	public readonly CGlobalEntityList gEntList;
	readonly GmodWorld world;
	/// <summary>DevMsg( 2, ... ) of the I/O system (developer 2), null to drop.</summary>
	public Action<string>? Log;

	static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GmodWorld, CEventQueue> queues = new();

	/// <summary>g_EventQueue of the world.</summary>
	public static CEventQueue For( GmodWorld w ) => queues.GetValue( w, x => new CEventQueue( x ) );
	internal static CEventQueue Of( Entity? e ) => For( e?.World ?? GmodWorld.Current );

	CEventQueue( GmodWorld w )
	{
		world = w;
		gEntList = new CGlobalEntityList( w );
		// ServiceEventQueue runs in the server frame after the entities have thought (GmodWorld's think hook was added first)
		w.Wire.AddThinkHook( "source.eventqueue." + w.GetHashCode(), ServiceEvents );
	}

	/// <summary>gpGlobals->curtime.</summary>
	public float curtime => (float)world.CurTime;
	internal void DevMsg( string s ) => Log?.Invoke( s );

	/// <summary>A sound a map entity emits or stops (CBaseEntity::EmitSound / StopSound): the engine layer plays it.</summary>
	public event Action<CBaseEntity, EmitSound_t>? OnSound;
	internal void RaiseSound( CBaseEntity e, EmitSound_t ep ) => OnSound?.Invoke( e, ep );
	/// <summary>CBaseEntity::GetSoundDuration( name, NULL ) (enginesound->GetSoundDuration): the engine layer answers; 0 without one.</summary>
	public Func<string, float>? SoundDuration;
	public float GetSoundDuration( string name ) => SoundDuration?.Invoke( name ) ?? 0;
	/// <summary>DoSpark( ent, location, nMagnitude, nTrailLength, bPlaySound, vecDir ) (spark.h): GAP, the engine layer draws and plays it; nothing without one.</summary>
	public event Action<CBaseEntity, Vec3, int, int, bool, Vec3>? OnSpark;
	internal void DoSpark( CBaseEntity e, Vec3 origin, int nMagnitude, int nTrailLength, bool bPlaySound, Vec3 direction ) => OnSpark?.Invoke( e, origin, nMagnitude, nTrailLength, bPlaySound, direction );
	/// <summary>CBaseAnimating::Dissolve( pMaterialName, flStartTime, bNPCOnly, nDissolveType ): GAP, the engine layer runs env_entity_dissolver; nothing without one.</summary>
	public event Action<Entity, float, bool, int>? OnDissolve;
	internal void Dissolve( Entity e, float flStartTime, bool bNPCOnly, int nDissolveType ) => OnDissolve?.Invoke( e, flStartTime, bNPCOnly, nDissolveType );
	/// <summary>enginesound->GetDistGainFromSoundLevel( soundlevel, dist ): GAP, the engine's falloff; 0 (inaudible) without one.</summary>
	public Func<int, float, float>? DistGainFromSoundLevel;
	public float GetDistGainFromSoundLevel( int soundlevel, float dist ) => DistGainFromSoundLevel?.Invoke( soundlevel, dist ) ?? 0;
	/// <summary>g_pFullFileSystem->FileExists( path ): GAP, the engine layer's mounted file system; false without one.</summary>
	public Func<string, bool>? FileExists;
	public bool SoundFileExists( string path ) => FileExists?.Invoke( path ) ?? false;
	/// <summary>random->RandomFloat( lo, hi ) (vstdlib uniform stream).</summary>
	public float RandomFloat( float flMinVal, float flMaxVal ) => flMinVal + (float)Random.Shared.NextDouble() * (flMaxVal - flMinVal);
	public int RandomInt( int iMinVal, int iMaxVal ) => Random.Shared.Next( iMinVal, iMaxVal + 1 );

	public void Clear() { m_Events.m_pNext = null; }

	/// <summary>adds the action into the correct spot in the priority queue, targeting entity via string name</summary>
	public void AddEvent( string? target, string targetInput, variant_t Value, float fireDelay, Entity? pActivator, Entity? pCaller, int outputID = 0 )
	{
		// build the new event
		var newEvent = new EventQueuePrioritizedEvent_t
		{
			m_flFireTime = curtime + fireDelay, // priority key in the priority queue
			m_iTarget = target,
			m_pEntTarget = null,
			m_iTargetInput = targetInput,
			m_pActivator = pActivator,
			m_pCaller = pCaller,
			m_VariantValue = Value,
			m_iOutputID = outputID,
		};
		AddEvent( newEvent );
	}

	/// <summary>adds the action into the correct spot in the priority queue, targeting entity via pointer</summary>
	public void AddEvent( CBaseEntity target, string targetInput, variant_t Value, float fireDelay, Entity? pActivator, Entity? pCaller, int outputID = 0 )
	{
		// build the new event
		var newEvent = new EventQueuePrioritizedEvent_t
		{
			m_flFireTime = curtime + fireDelay, // primary priority key in the priority queue
			m_iTarget = null,
			m_pEntTarget = target,
			m_iTargetInput = targetInput,
			m_pActivator = pActivator,
			m_pCaller = pCaller,
			m_VariantValue = Value,
			m_iOutputID = outputID,
		};
		AddEvent( newEvent );
	}

	public void AddEvent( CBaseEntity target, string action, float fireDelay, Entity? pActivator, Entity? pCaller, int outputID = 0 )
	{
		var Value = new variant_t();
		Value.SetVoid();
		AddEvent( target, action, Value, fireDelay, pActivator, pCaller, outputID );
	}

	/// <summary>private function, adds an event into the list. newEvent - the (already built) event to add</summary>
	void AddEvent( EventQueuePrioritizedEvent_t newEvent )
	{
		// loop through the actions looking for a place to insert
		EventQueuePrioritizedEvent_t pe;
		for ( pe = m_Events; pe.m_pNext != null; pe = pe.m_pNext )
		{
			if ( pe.m_pNext.m_flFireTime > newEvent.m_flFireTime ) break;
		}

		// insert
		newEvent.m_pNext = pe.m_pNext;
		newEvent.m_pPrev = pe;
		pe.m_pNext = newEvent;
		if ( newEvent.m_pNext != null ) newEvent.m_pNext.m_pPrev = newEvent;
	}

	void RemoveEvent( EventQueuePrioritizedEvent_t pe )
	{
		pe.m_pPrev!.m_pNext = pe.m_pNext;
		if ( pe.m_pNext != null ) pe.m_pNext.m_pPrev = pe.m_pPrev;
	}

	/// <summary>fires off any events in the queue who's fire time is (or before) the present time</summary>
	public void ServiceEvents()
	{
		world.Enter();
		var pe = m_Events.m_pNext;

		while ( pe != null && pe.m_flFireTime <= curtime )
		{
			bool targetFound = false;

			// find the targets
			if ( pe.m_iTarget != null )
			{
				// In the context the event, the searching entity is also the caller
				var pSearchingEntity = pe.m_pCaller;
				CBaseEntity? target = null;
				while ( true )
				{
					target = gEntList.FindEntityByName( target, pe.m_iTarget, pSearchingEntity, pe.m_pActivator, pe.m_pCaller );
					if ( target == null ) break;

					// pump the action into the target
					target.AcceptInput( pe.m_iTargetInput, pe.m_pActivator, pe.m_pCaller, pe.m_VariantValue, pe.m_iOutputID );
					targetFound = true;
				}
			}

			// direct pointer
			if ( pe.m_pEntTarget != null && pe.m_pEntTarget.IsValid() )
			{
				pe.m_pEntTarget.AcceptInput( pe.m_iTargetInput, pe.m_pActivator, pe.m_pCaller, pe.m_VariantValue, pe.m_iOutputID );
				targetFound = true;
			}

			if ( !targetFound )
			{
				// See if we can find a target if we treat the target as a classname
				if ( pe.m_iTarget != null )
				{
					CBaseEntity? target = null;
					while ( true )
					{
						target = gEntList.FindEntityByClassname( target, pe.m_iTarget );
						if ( target == null ) break;

						// pump the action into the target
						target.AcceptInput( pe.m_iTargetInput, pe.m_pActivator, pe.m_pCaller, pe.m_VariantValue, pe.m_iOutputID );
						targetFound = true;
					}
				}
			}

			if ( !targetFound )
			{
				string pClass = "", pName = "";
				// might be NULL
				if ( pe.m_pCaller != null )
				{
					pClass = pe.m_pCaller.GetClass();
					pName = pe.m_pCaller.GetName();
				}
				DevMsg( $"unhandled input: ({pe.m_iTargetInput}) -> ({pe.m_iTarget}), from ({pClass},{pName}); target entity not found" );
			}

			// remove the event from the list (remembering that the queue may have been added to)
			RemoveEvent( pe );

			// restart the list (to catch any new items have probably been added to the queue)
			pe = m_Events.m_pNext;
		}
	}

	/// <summary>Removes all pending events from the I/O queue that were added by the given caller.</summary>
	public void CancelEvents( Entity? pCaller )
	{
		if ( pCaller == null ) return;

		var pCur = m_Events.m_pNext;
		while ( pCur != null )
		{
			bool bDelete = false;
			if ( pCur.m_pCaller == pCaller )
			{
				// Pointers match; make sure everything else matches.
				if ( string.Equals( pCur.m_pCaller.GetName(), pCaller.GetName(), StringComparison.OrdinalIgnoreCase ) &&
					string.Equals( pCur.m_pCaller.GetClass(), pCaller.GetClass(), StringComparison.OrdinalIgnoreCase ) )
				{
					// Found a matching event; delete it from the queue.
					bDelete = true;
				}
			}

			var pCurSave = pCur;
			pCur = pCur.m_pNext;
			if ( bDelete ) RemoveEvent( pCurSave );
		}
	}

	/// <summary>Removes all pending events of the specified type from the I/O queue of the specified target</summary>
	public void CancelEventOn( CBaseEntity? pTarget, string sInputName )
	{
		if ( pTarget == null ) return;

		var pCur = m_Events.m_pNext;
		while ( pCur != null )
		{
			bool bDelete = false;
			if ( pCur.m_pEntTarget == pTarget )
			{
				if ( pCur.m_iTargetInput.StartsWith( sInputName, StringComparison.Ordinal ) )
				{
					// Found a matching event; delete it from the queue.
					bDelete = true;
				}
			}

			var pCurSave = pCur;
			pCur = pCur.m_pNext;
			if ( bDelete ) RemoveEvent( pCurSave );
		}
	}

	/// <summary>Return true if the target has any pending inputs. sInputName - NULL for any input, or a specified one</summary>
	public bool HasEventPending( CBaseEntity? pTarget, string? sInputName )
	{
		if ( pTarget == null ) return false;

		var pCur = m_Events.m_pNext;
		while ( pCur != null )
		{
			if ( pCur.m_pEntTarget == pTarget )
			{
				if ( sInputName == null ) return true;
				if ( pCur.m_iTargetInput.StartsWith( sInputName, StringComparison.Ordinal ) ) return true;
			}
			pCur = pCur.m_pNext;
		}
		return false;
	}

	/// <summary>The pending events (dumpeventqueue): fire time, target, input, parameter.</summary>
	public List<(float Time, string Target, string Input, string Param)> Dump()
	{
		var l = new List<(float, string, string, string)>();
		for ( var pe = m_Events.m_pNext; pe != null; pe = pe.m_pNext )
			l.Add( (pe.m_flFireTime, pe.m_iTarget ?? pe.m_pEntTarget?.GetEntityName() ?? "", pe.m_iTargetInput, pe.m_VariantValue.ToString()) );
		return l;
	}
}

static class Cbase
{
	/// <summary>
	/// nexttoken (tier1 strtools): copies the characters up to the delimiter into token and returns the position after the delimiter
	/// (the end of the string when there is none).
	/// </summary>
	public static int nexttoken( out string token, string str, int pos, char sep )
	{
		if ( pos >= str.Length ) { token = ""; return str.Length; }
		int end = str.IndexOf( sep, pos );
		if ( end < 0 ) { token = str[pos..]; return str.Length; }
		token = str[pos..end];
		return end + 1;
	}

	/// <summary>sscanf "%f %f %f" (bracketed: "[%f %f %f]"): -> false when nothing was read (sscanf returned 0).</summary>
	public static bool SscanfFloats( string s, bool bracketed, out Vec3 v )
	{
		v = Vec3.Zero;
		int i = 0;
		while ( i < s.Length && char.IsWhiteSpace( s[i] ) ) i++;
		if ( bracketed ) { if ( i >= s.Length || s[i] != '[' ) return false; i++; }
		var f = new double[3]; int n = 0;
		while ( n < 3 )
		{
			while ( i < s.Length && char.IsWhiteSpace( s[i] ) ) i++;
			int start = i;
			while ( i < s.Length && (char.IsDigit( s[i] ) || s[i] is '.' or '-' or '+' or 'e' or 'E') ) i++;
			if ( start == i || !double.TryParse( s[start..i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[n] ) ) break;
			n++;
		}
		v = new Vec3( f[0], f[1], f[2] );
		return n > 0;
	}

	/// <summary>sscanf "%d %d %d %d": the integers read until the first that does not parse.</summary>
	public static List<int> SscanfInts( string s, int max )
	{
		var l = new List<int>();
		foreach ( var part in s.Split( (char[]?)null, StringSplitOptions.RemoveEmptyEntries ) )
		{
			if ( l.Count == max ) break;
			int i = 0; if ( i < part.Length && part[i] is '-' or '+' ) i++;
			while ( i < part.Length && char.IsDigit( part[i] ) ) i++;
			if ( i == 0 || (i == 1 && part[0] is '-' or '+') ) break;
			l.Add( int.Parse( part[..i], CultureInfo.InvariantCulture ) );
			if ( i < part.Length ) break;
		}
		return l;
	}

	/// <summary>printf %g.</summary>
	public static string G( double v ) => v.ToString( "G6", CultureInfo.InvariantCulture );
	/// <summary>printf %0.2f.</summary>
	public static string F2( double v ) => v.ToString( "0.00", CultureInfo.InvariantCulture );
}
