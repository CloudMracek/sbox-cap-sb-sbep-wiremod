using System;
using Wire.Gmod;

namespace Wire.Source;

// logicentities.cpp (Source SDK 2013 server): only CLogicCase (logic_case) is translated, the one logic entity of this file
// on sb_caexian (4 instances, read by Spacebuild's planet setup through GetKeyValues).

//-----------------------------------------------------------------------------
// Purpose: Compares a single string input to up to 16 case values, firing an
//			output corresponding to the case value that matched, or a default
//			output if the input value didn't match any of the case values.
//
//			This can also be used to fire a random output from a set of outputs.
//-----------------------------------------------------------------------------
public class CLogicCase : CLogicalEntity
{
	public const int MAX_LOGIC_CASES = 16;

	readonly string?[] m_nCase = new string?[MAX_LOGIC_CASES];

	int m_nShuffleCases;
	int m_nLastShuffleCase;
	readonly byte[] m_uchShuffleCaseMap = new byte[MAX_LOGIC_CASES];

	// Outputs
	readonly COutputEvent[] m_OnCase = new COutputEvent[MAX_LOGIC_CASES]; // Fired when the input value matches one of the case values.
	readonly COutputVariable m_OnDefault = new( fieldtype_t.FIELD_INPUT ); // Fired when no match was found.

	public CLogicCase()
	{
		for ( int i = 0; i < MAX_LOGIC_CASES; i++ ) m_OnCase[i] = new COutputEvent();
	}

	static typedescription_t CaseKey( int i ) => DataDesc.DEFINE_KEYFIELD<CLogicCase>( fieldtype_t.FIELD_STRING, $"Case{i + 1:00}", ( e, v ) => e.m_nCase[i] = v.StringT() );
	static typedescription_t CaseOutput( int i ) => DataDesc.DEFINE_OUTPUT<CLogicCase>( e => e.m_OnCase[i], $"OnCase{i + 1:00}" );

	static readonly datamap_t s_DataDesc = new( "CLogicCase", CLogicalEntity.BaseDataDesc,
		// Keys
		CaseKey( 0 ), CaseKey( 1 ), CaseKey( 2 ), CaseKey( 3 ), CaseKey( 4 ), CaseKey( 5 ), CaseKey( 6 ), CaseKey( 7 ),
		CaseKey( 8 ), CaseKey( 9 ), CaseKey( 10 ), CaseKey( 11 ), CaseKey( 12 ), CaseKey( 13 ), CaseKey( 14 ), CaseKey( 15 ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CLogicCase>( fieldtype_t.FIELD_INPUT, "InValue", ( e, d ) => e.InputValue( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CLogicCase>( fieldtype_t.FIELD_VOID, "PickRandom", ( e, d ) => e.InputPickRandom( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CLogicCase>( fieldtype_t.FIELD_VOID, "PickRandomShuffle", ( e, d ) => e.InputPickRandomShuffle( d ) ),

		// Outputs
		CaseOutput( 0 ), CaseOutput( 1 ), CaseOutput( 2 ), CaseOutput( 3 ), CaseOutput( 4 ), CaseOutput( 5 ), CaseOutput( 6 ), CaseOutput( 7 ),
		CaseOutput( 8 ), CaseOutput( 9 ), CaseOutput( 10 ), CaseOutput( 11 ), CaseOutput( 12 ), CaseOutput( 13 ), CaseOutput( 14 ), CaseOutput( 15 ),

		DataDesc.DEFINE_OUTPUT<CLogicCase>( e => e.m_OnDefault, "OnDefault" )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	/// <summary>Called before spawning, after key values have been set.</summary>
	public override void SpawnSrc()
	{
		m_nLastShuffleCase = -1;
	}

	/// <summary>
	/// Evaluates the new input value, firing the appropriate OnCaseX output if the input value matches one of the "CaseX" keys.
	/// Value - Variant value to compare against the values of the case fields. We use a variant so that we can convert any input type to a string.
	/// </summary>
	public void InputValue( inputdata_t inputdata )
	{
		string pszValue = inputdata.value.String();
		for ( int i = 0; i < MAX_LOGIC_CASES; i++ )
		{
			if ( (m_nCase[i] != null) && string.Equals( m_nCase[i], pszValue, StringComparison.OrdinalIgnoreCase ) )
			{
				m_OnCase[i].FireOutput( inputdata.pActivator, this );
				return;
			}
		}

		m_OnDefault.Set( inputdata.value, inputdata.pActivator, this );
	}

	/// <summary>
	/// Count the number of valid cases, building a packed array that maps 0..NumCases to the actual CaseX values.
	/// This allows our zany mappers to set up cases sparsely if they desire.
	/// NOTE: assumes pnMap points to an array of MAX_LOGIC_CASES
	/// </summary>
	int BuildCaseMap( byte[] puchCaseMap )
	{
		Array.Clear( puchCaseMap );

		int nNumCases = 0;
		for ( int i = 0; i < MAX_LOGIC_CASES; i++ )
		{
			if ( m_OnCase[i].NumberOfElements() > 0 )
			{
				puchCaseMap[nNumCases] = (byte)i;
				nNumCases++;
			}
		}

		return nNumCases;
	}

	/// <summary>Makes the case statement choose a case at random.</summary>
	public void InputPickRandom( inputdata_t inputdata )
	{
		var uchCaseMap = new byte[MAX_LOGIC_CASES];
		int nNumCases = BuildCaseMap( uchCaseMap );

		//
		// Choose a random case from the ones that were set up by the level designer.
		//
		if ( nNumCases > 0 )
		{
			int nRandom = g_EventQueue.RandomInt( 0, nNumCases - 1 );
			int nCase = uchCaseMap[nRandom];

			// Assert(nCase < MAX_LOGIC_CASES);

			if ( nCase < MAX_LOGIC_CASES )
			{
				m_OnCase[nCase].FireOutput( inputdata.pActivator, this );
			}
		}
		else
		{
			g_EventQueue.DevMsg( $"Firing PickRandom input on logic_case {GetDebugName()} with no cases set up" );
		}
	}

	/// <summary>Makes the case statement choose a case at random.</summary>
	public void InputPickRandomShuffle( inputdata_t inputdata )
	{
		int nAvoidCase = -1;
		int nCaseCount = m_nShuffleCases;

		if ( nCaseCount == 0 )
		{
			// Starting a new shuffle batch.
			nCaseCount = m_nShuffleCases = BuildCaseMap( m_uchShuffleCaseMap );

			if ( (m_nShuffleCases > 1) && (m_nLastShuffleCase != -1) )
			{
				// Remove the previously picked case from the case map for this pick only.
				// This avoids repeats across shuffle batch boundaries.
				nAvoidCase = m_nLastShuffleCase;

				for ( int i = 0; i < m_nShuffleCases; i++ )
				{
					if ( m_uchShuffleCaseMap[i] == nAvoidCase )
					{
						byte uchSwap = m_uchShuffleCaseMap[i];
						m_uchShuffleCaseMap[i] = m_uchShuffleCaseMap[nCaseCount - 1];
						m_uchShuffleCaseMap[nCaseCount - 1] = uchSwap;
						nCaseCount--;
						break;
					}
				}
			}
		}

		//
		// Choose a random case from the ones that were set up by the level designer.
		// Never repeat a case within a shuffle batch, nor consecutively across batches.
		//
		if ( nCaseCount > 0 )
		{
			int nRandom = g_EventQueue.RandomInt( 0, nCaseCount - 1 );

			int nCase = m_uchShuffleCaseMap[nRandom];
			// Assert(nCase < MAX_LOGIC_CASES);

			if ( nCase < MAX_LOGIC_CASES )
			{
				m_OnCase[nCase].FireOutput( inputdata.pActivator, this );
			}

			m_uchShuffleCaseMap[nRandom] = m_uchShuffleCaseMap[m_nShuffleCases - 1];
			m_nShuffleCases--;

			m_nLastShuffleCase = nCase;
		}
		else
		{
			g_EventQueue.DevMsg( $"Firing PickRandom input on logic_case {GetDebugName()} with no cases set up" );
		}
	}
}
