using System;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// rope_shared.h, simple_physics.h/.cpp, rope_physics.h/.cpp (public/) and rope_helpers.cpp (game/shared) of the Source SDK 2013.
// Positions are floats (System.Numerics.Vector3) like the SDK's Vector, the entity layer converts with ClientView.V.
// GAP: CRopeSpring holds Vector pointers into the node array (m_pNode1 = &m_pNodes[i].m_vPos); C# has no pointer to a field of a class, so the spring
// holds the node indexes and reads/writes m_pNodes[i].m_vPos.

public static class RopeShared
{
	// Shared definitions for rope.
	public const int ROPE_MAX_SEGMENTS = 10;
	public const int ROPE_TYPE1_NUMSEGMENTS = 4;
	public const int ROPE_TYPE2_NUMSEGMENTS = 2;

	// Default rope gravity vector.
	public static readonly Vector ROPE_GRAVITY = new( 0, 0, -1500 );

	// Rope flags.
	public const int ROPE_RESIZE = 1 << 0,			// Try to keep the rope dangling the same amount even as the rope length changes.
		ROPE_BARBED = 1 << 1,						// Hack option to draw like a barbed wire.
		ROPE_COLLIDE = 1 << 2,						// Collide with the world?
		ROPE_SIMULATE = 1 << 3,						// Is the rope valid?
		ROPE_BREAKABLE = 1 << 4,					// Can the endpoints detach?
		ROPE_NO_WIND = 1 << 5,						// No wind simulation on this rope.
		ROPE_INITIAL_HANG = 1 << 6,					// By default, ropes will simulate for a bit internally when they are created so they sag, but dynamically created ropes for things like harpoons don't want this.
		ROPE_PLAYER_WPN_ATTACH = 1 << 7,			// If this flag is set, then the second attachment must be a player. The rope will attach to "buff_attach" on the player's active weapon.
		ROPE_NO_GRAVITY = 1 << 8,					// Disable gravity on this rope.
		ROPE_NUMFLAGS = 9;

	// This is added to all rope slacks so when a level designer enters a slack of zero in the entity, it doesn't dangle so low.
	public const int ROPESLACK_FUDGEFACTOR = -100;

	// Rope shader IDs.
	public const int ROPESHADER_BLACKCABLE = 0, ROPESHADER_ROPE = 1, ROPESHADER_CHAIN = 2;

	// Rope locked points
	public const int ROPE_LOCK_START_POINT = 0x1, ROPE_LOCK_END_POINT = 0x2, ROPE_LOCK_START_DIRECTION = 0x4, ROPE_LOCK_END_DIRECTION = 0x8;

	// Rope attachment points.
	public const int ROPE_ATTACHMENT_START_POINT = 1, ROPE_ATTACHMENT_END_POINT = 2;

	public static Vector VectorLerp( Vector src1, Vector src2, float t ) => src1 + (src2 - src1) * t;
}

// CSimplePhysics is a framework for simplified physics simulation.
// It simulates at a fixed timestep and uses the Verlet integrator.
//
// To use it, create your nodes and implement your constraints and
// forces in an IHelper, then call Simulate each frame.
// CSimplePhysics will figure out how many timesteps to run and will
// provide predicted positions of things for you.
public class CSimplePhysics
{
	public class CNode
	{
		// Call this when initializing the nodes with their starting positions.
		public void Init( Vector vPos )
		{
			m_vPos = m_vPrevPos = m_vPredicted = vPos;
		}

		public Vector m_vPos;			// At time t
		public Vector m_vPrevPos;		// At time t - m_flTimeStep
		public Vector m_vPredicted;		// Predicted position
	}

	public interface IHelper
	{
		void GetNodeForces( CNode[] pNodes, int iNode, out Vector pAccel );
		void ApplyConstraints( CNode[] pNodes, int nNodes );
	}

	double m_flPredictedTime;	// (GetCurTime()-m_flTimeStep) <= m_flPredictedTime <= GetCurTime()
	int m_iCurTimeStep;

	float m_flTimeStep;
	float m_flTimeStepMul;	// dt*dt*0.5

	public CSimplePhysics()
	{
		Init( 1.0f / 30.0f ); // default is 30 steps per second
	}

	public void Init( float flTimeStep )
	{
		m_flPredictedTime = 0;
		m_iCurTimeStep = 0;
		m_flTimeStep = flTimeStep;
		m_flTimeStepMul = m_flTimeStep * m_flTimeStep * 0.5f;
	}

	double GetCurTime() { return m_flTimeStep * m_iCurTimeStep; }

	public void Simulate( CNode[] pNodes, int nNodes, IHelper pHelper, float dt, float flDamp )
	{
		// Figure out how many time steps to run.
		m_flPredictedTime += dt;
		int newTimeStep = (int)Math.Ceiling( m_flPredictedTime / m_flTimeStep );
		int nTimeSteps = newTimeStep - m_iCurTimeStep;

		for ( int iTimeStep = 0; iTimeStep < nTimeSteps; iTimeStep++ )
		{
			// Simulate everything..
			for ( int iNode = 0; iNode < nNodes; iNode++ )
			{
				CNode pNode = pNodes[iNode];

				// Apply forces.
				pHelper.GetNodeForces( pNodes, iNode, out Vector vAccel );

				Vector vPrevPos = pNode.m_vPos;
				pNode.m_vPos = pNode.m_vPos + (pNode.m_vPos - pNode.m_vPrevPos) * flDamp + vAccel * m_flTimeStepMul;
				pNode.m_vPrevPos = vPrevPos;
			}

			// Apply constraints.
			pHelper.ApplyConstraints( pNodes, nNodes );
		}

		m_iCurTimeStep = newTimeStep;

		// Setup predicted positions.
		float flInterpolant = (float)((m_flPredictedTime - (GetCurTime() - m_flTimeStep)) / m_flTimeStep);
		for ( int iNode = 0; iNode < nNodes; iNode++ )
		{
			CNode pNode = pNodes[iNode];
			pNode.m_vPredicted = RopeShared.VectorLerp( pNode.m_vPrevPos, pNode.m_vPos, flInterpolant );
		}
	}
}

public class CRopeSpring
{
	public int m_pNode1;	// index of the node whose m_vPos is the SDK's Vector *m_pNode1
	public int m_pNode2;
}

public class CBaseRopePhysics : CSimplePhysics.IHelper
{
	protected CSimplePhysics.IHelper? m_pDelegate;

	protected CSimplePhysics.CNode[] m_pNodes;
	protected int m_nNodes;
	protected CRopeSpring[] m_pSprings;
	protected float m_flSpringDist;
	protected float m_flSpringDistSqr;

	// Spring lengths per node
	protected float[] m_flNodeSpringDistsSqr;

	protected CSimplePhysics m_Physics = new();

	public CBaseRopePhysics( CSimplePhysics.CNode[] pNodes, int nNodes, CRopeSpring[] pSprings, float[] flSpringDistsSqr )
	{
		m_pNodes = pNodes;
		m_pSprings = pSprings;
		m_flNodeSpringDistsSqr = flSpringDistsSqr;
		m_flSpringDist = m_flSpringDistSqr = 1;
		Restart();

		// Initialize the nodes.
		for ( int i = 0; i < nNodes; i++ )
		{
			pNodes[i].m_vPos = Vector.Zero;
			pNodes[i].m_vPrevPos = Vector.Zero;
			pNodes[i].m_vPredicted = Vector.Zero;
		}

		SetNumNodes( nNodes );
		m_pDelegate = null;
	}

	int NumSprings() { return m_nNodes - 1; }

	// nNodes should be less than or equal to what you passed into the constructor.
	public void SetNumNodes( int nNodes )
	{
		m_nNodes = nNodes;

		// Setup the springs.
		for ( int i = 0; i < NumSprings(); i++ )
		{
			m_pSprings[i].m_pNode1 = i;
			m_pSprings[i].m_pNode2 = i + 1;

			m_flNodeSpringDistsSqr[i] = m_flSpringDistSqr / NumSprings();
		}
	}

	// Restart timers and such.
	public void Restart()
	{
		m_Physics.Init( 1.0f / 50 );
	}

	public void ResetSpringLength( float flSpringDist )
	{
		m_flSpringDist = Math.Max( flSpringDist, 0.0f );
		m_flSpringDistSqr = m_flSpringDist * m_flSpringDist;

		for ( int i = 0; i < NumSprings(); i++ )
		{
			m_flNodeSpringDistsSqr[i] = m_flSpringDistSqr / NumSprings();
		}
	}

	public float GetSpringLength() { return m_flSpringDist; }

	public void ResetNodeSpringLength( int iStartNode, float flSpringDist )
	{
		m_flNodeSpringDistsSqr[iStartNode] = flSpringDist * flSpringDist;
	}

	// Set simulation parameters.
	// If you pass in a delegate, you can be called to apply constraints.
	public void SetupSimulation( float flSpringDist, CSimplePhysics.IHelper? pDelegate = null )
	{
		ResetSpringLength( flSpringDist );
		SetDelegate( pDelegate );
	}

	// Set the physics delegate.
	public void SetDelegate( CSimplePhysics.IHelper? pDelegate )
	{
		m_pDelegate = pDelegate;
	}

	public void Simulate( float dt )
	{
		const float flEnergy = 0.98f;	// static float flEnergy = 0.98;
		m_Physics.Simulate( m_pNodes, m_nNodes, this, dt, flEnergy );
	}

	public int NumNodes() { return m_nNodes; }
	public CSimplePhysics.CNode GetNode( int iNode ) { return m_pNodes[iNode]; }
	public CSimplePhysics.CNode GetFirstNode() { return m_pNodes[0]; }
	public CSimplePhysics.CNode GetLastNode() { return m_pNodes[m_nNodes - 1]; }

	public virtual void GetNodeForces( CSimplePhysics.CNode[] pNodes, int iNode, out Vector pAccel )
	{
		if ( m_pDelegate != null )
			m_pDelegate.GetNodeForces( pNodes, iNode, out pAccel );
		else
			pAccel = new Vector( 0, 0, 0 );
	}

	public virtual void ApplyConstraints( CSimplePhysics.CNode[] pNodes, int nNodes )
	{
		// Handle springs..
		//
		// Iterate multiple times here. If we don't, then gravity tends to
		// win over the constraint solver and it's impossible to get straight ropes.
		const int nIterations = 3;
		for ( int iIteration = 0; iIteration < nIterations; iIteration++ )
		{
			for ( int i = 0; i < NumSprings(); i++ )
			{
				CRopeSpring s = m_pSprings[i];

				Vector vTo = m_pNodes[s.m_pNode1].m_vPos - m_pNodes[s.m_pNode2].m_vPos;
				float flDistSqr = vTo.LengthSquared();

				// If we don't have an overall spring distance, see if we have a per-node one
				float flSpringDist = m_flSpringDistSqr;
				if ( flSpringDist == 0 )
				{
					// TODO: This still isn't enough. Ropes with different spring lengths
					// per-node will oscillate forever.
					flSpringDist = m_flNodeSpringDistsSqr[i];
				}

				if ( flDistSqr > flSpringDist )
				{
					float flDist = (float)Math.Sqrt( flDistSqr );
					vTo *= 1 - (m_flSpringDist / flDist);

					m_pNodes[s.m_pNode1].m_vPos -= vTo * 0.5f;
					m_pNodes[s.m_pNode2].m_vPos += vTo * 0.5f;
				}
			}

			if ( m_pDelegate != null )
				m_pDelegate.ApplyConstraints( pNodes, nNodes );
		}
	}
}

/// <summary>template&lt; int NUM_NODES &gt; class CRopePhysics : public CBaseRopePhysics</summary>
public class CRopePhysics : CBaseRopePhysics
{
	static CSimplePhysics.CNode[] MakeNodes( int n )
	{
		var a = new CSimplePhysics.CNode[n];
		for ( int i = 0; i < n; i++ ) a[i] = new CSimplePhysics.CNode();
		return a;
	}

	static CRopeSpring[] MakeSprings( int n )
	{
		var a = new CRopeSpring[n - 1];
		for ( int i = 0; i < a.Length; i++ ) a[i] = new CRopeSpring();
		return a;
	}

	public CRopePhysics( int NUM_NODES ) : base( MakeNodes( NUM_NODES ), NUM_NODES, MakeSprings( NUM_NODES ), new float[NUM_NODES - 1] )
	{
	}
}

// rope_helpers.cpp
public static class RopeHelpers
{
	class CHangRope : CRopePhysics
	{
		public CHangRope() : base( 512 ) { }

		// CRopePhysics overrides.
		public override void GetNodeForces( CSimplePhysics.CNode[] pNodes, int iNode, out Vector pAccel )
		{
			pAccel = RopeShared.ROPE_GRAVITY;
		}

		public override void ApplyConstraints( CSimplePhysics.CNode[] pNodes, int nNodes )
		{
			// Apply spring forces.
			base.ApplyConstraints( pNodes, nNodes );

			// Lock the endpoints.
			pNodes[0].m_vPos = m_vEndPoints[0];
			pNodes[nNodes - 1].m_vPos = m_vEndPoints[1];

			// Calculate how far it is hanging down and adjust if necessary.
			float flCurHangDist = 0;
			for ( int i = 0; i < NumNodes(); i++ )
			{
				float hang = Math.Abs( m_flStartZ - GetNode( i ).m_vPos.Z );
				if ( hang > flCurHangDist )
					flCurHangDist = hang;
			}

			// Adjust our spring length accordingly.
			if ( flCurHangDist < m_flWantedHangDist )
				m_flCurSlack += 1;
			else
				m_flCurSlack -= 1;

			ApplyNewSpringLength();
		}

		// Helpers.
		public void ApplyNewSpringLength()
		{
			ResetSpringLength( (m_flRopeLength + m_flCurSlack + RopeShared.ROPESLACK_FUDGEFACTOR) / (NumNodes() - 1) );
		}

		// Variables used to adjust the rope slack.
		public Vector[] m_vEndPoints = new Vector[2];
		public bool m_bAdjustSlack;

		public float m_flRopeLength;
		public float m_flCurSlack;

		public float m_flWantedHangDist;
		public float m_flStartZ;
	}

	//
	// This function can help you choose starting conditions for your rope. It is fairly
	// expensive (slightly less than 0.5ms for a 10-node rope), but it's within reason for the
	// frequency we create ropes at.
	//
	// Input:
	//    - rope endpoints
	//    - the number of nodes the client will be simulating (CRopeKeyframe::m_nSegments)
	//    - how low you want the rope to hang (below the lowest of the two endpoints)
	//
	// Output:
	//	  - pOutputLength = length of the rope
	//    - pOutputSlack  = slack you should set to produce the desired hang
	//
	public static void CalcRopeStartingConditions( Vector vStartPos, Vector vEndPos, int nNodes, float desiredHang, out float pOutputLength, out float pOutputSlack )
	{
		CHangRope rope = new();

		// Initialize the rope as a straight line with no slack as our first approximation.
		// We then relax the rope by adding slack until it hangs to the desired height.
		//
		// The spring length equation is:
		// springLength = (ropeLength + slack + ROPESLACK_FUDGEFACTOR) / (nNodes - 1)
		//
		// We want our rope to be a straight line, so:
		// springLength = ropeLength / (nNodes-1)
		//
		// Therefore our initial slack is -ROPESLACK_FUDGEFACTOR
		rope.m_flCurSlack = -RopeShared.ROPESLACK_FUDGEFACTOR;

		rope.m_vEndPoints[0] = vStartPos;
		rope.m_vEndPoints[1] = vEndPos;

		rope.m_flRopeLength = (vEndPos - vStartPos).Length();
		rope.m_flWantedHangDist = desiredHang;

		rope.m_flStartZ = Math.Min( vStartPos.Z, vEndPos.Z );	// Calculate hang as the Z distance from the
																// lowest endpoint to the bottom of the rope.

		rope.SetNumNodes( nNodes );

		// Set the node positions.
		for ( int i = 0; i < rope.NumNodes(); i++ )
		{
			CSimplePhysics.CNode pNode = rope.GetNode( i );

			float t = (float)i / (rope.NumNodes() - 1);
			pNode.m_vPos = RopeShared.VectorLerp( vStartPos, vEndPos, t );
			pNode.m_vPrevPos = pNode.m_vPos;
		}

		// Now simulate a little and stretch out to let it hang down.
		rope.Restart();
		rope.Simulate( 3 );

		// Set outputs.
		pOutputLength = rope.m_flRopeLength;
		pOutputSlack = rope.m_flCurSlack;
	}
}
