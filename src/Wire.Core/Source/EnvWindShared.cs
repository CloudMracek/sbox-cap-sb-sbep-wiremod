using System.Collections.Generic;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// env_wind_shared.cpp (Source SDK 2013 shared): the wind controller registry and the two samplers the client particle code calls.
// GAP: CEnvWindShared itself (WindThink, gusts, tree sway, the wind sound) is not translated: sb_caexian has no env_wind, so the
// registry stays empty and GetWindspeedAtTime answers the "no controller" branch (0, 0, 0). A controller added to s_windControllers
// (CEnvWindShared in the C++) answers m_currentWindVector and m_location / m_windRadius as below.

/// <summary>The fields of CEnvWindShared the samplers read.</summary>
public class CEnvWindShared
{
	public Vector m_location;
	public int m_windRadius;
	public Vector m_currentWindVector;
}

public static class EnvWindShared
{
	// static CUtlLinkedList<CEnvWindShared *> s_windControllers
	public static readonly List<CEnvWindShared> s_windControllers = new();

	//-----------------------------------------------------------------------------
	// GetWindspeedAtTime was never finished to actually take time in to consideration.  We don't need
	// features that aren't written, but we do need to have multiple wind controllers on a map, so
	// we need to find the one that is affecting the given location and return its speed.
	//-----------------------------------------------------------------------------
	public static Vector GetWindspeedAtLocation( Vector location )
	{
		foreach ( var thisWindController in s_windControllers )
		{
			float distance = (thisWindController.m_location - location).Length();

			if ( distance < thisWindController.m_windRadius )
			{
				// This location is within our area of influence, so return our computer wind vector
				return thisWindController.m_currentWindVector;
			}
		}

		foreach ( var thisWindController in s_windControllers )
		{
			if ( thisWindController.m_windRadius == -1.0f )
			{
				// We do a second search for a global controller so you don't have to worry about order in the list.
				return thisWindController.m_currentWindVector;
			}
		}

		return Vector.Zero;// No wind
	}

	//-----------------------------------------------------------------------------
	// Method to sample the windspeed at a particular time
	//-----------------------------------------------------------------------------
	public static void GetWindspeedAtTime( float flTime, out Vector vecVelocity )
	{
		// For now, ignore history and time.. fix later when we use wind to affect
		// client-side prediction
		if ( s_windControllers.Count == 0 )
		{
			vecVelocity = Vector.Zero;
		}
		else
		{
			vecVelocity = s_windControllers[0].m_currentWindVector;
		}
	}
}
