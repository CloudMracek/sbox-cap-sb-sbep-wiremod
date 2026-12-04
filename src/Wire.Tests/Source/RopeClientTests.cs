using System.Linq;
using Wire.Gmod;
using Wire.Source;
using Xunit;
using static Wire.Source.RopeShared;

namespace Wire.Tests.Source;

/// <summary>rope.cpp (server) and c_rope.cpp (client): move_rope and keyframe_rope.</summary>
[Xunit.Collection( "ParticleMgr" )]
public class RopeClientTests
{
	[Fact]
	public void ActivateLinksTheChainAndTheClientSagsTheRopeAfterTheInitialHang()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		var g = GmodWorld.For( w );
		g.Enter();
		CRopeKeyframe.OnNetworkCreated += ClientEffects.CreateRope;
		CRopeKeyframe.OnNetworkRemoved += ClientEffects.RemoveRope;
		try
		{
			var ents = MapEntitiesSrc.MapEntity_ParseAllEntities( MapEntities.Parse(
				"{\n\"classname\" \"move_rope\"\n\"targetname\" \"a\"\n\"origin\" \"0 0 100\"\n\"NextKey\" \"b\"\n\"Slack\" \"300\"\n\"Width\" \"3\"\n\"RopeMaterial\" \"cable/cable\"\n}\n"
				+ "{\n\"classname\" \"keyframe_rope\"\n\"targetname\" \"b\"\n\"origin\" \"200 0 100\"\n}\n" ), null, true );
			var a = ents.OfType<CRopeKeyframe>().Single( e => e.GetEntityName() == "a" );
			var b = ents.OfType<CRopeKeyframe>().Single( e => e.GetEntityName() == "b" );

			Assert.Same( a, a.m_hStartPoint );
			Assert.Same( b, a.m_hEndPoint );
			Assert.Equal( 200, a.m_RopeLength );
			Assert.Equal( 300, a.m_Slack );
			Assert.Equal( "cable/cable.vmt", a.m_strRopeMaterialModel );
			Assert.NotEqual( 0, a.m_RopeFlags & ROPE_SIMULATE );
			Assert.NotEqual( 0, a.m_RopeFlags & ROPE_INITIAL_HANG );
			Assert.Equal( 0, b.m_RopeFlags & ROPE_SIMULATE );	// last link: nothing comes out of it (end point locked, no target)
			var ca = ClientEffects.Clients.OfType<C_RopeKeyframe>().Single( c => c.Server == a );

			ClientEffects.Frame( 0.015f );
			Assert.Equal( 5, ca.m_RopePhysics.NumNodes() );
			var first = ca.m_RopePhysics.GetFirstNode().m_vPos;
			var last = ca.m_RopePhysics.GetLastNode().m_vPos;
			Assert.Equal( 0, first.X, 1 );
			Assert.Equal( 200, last.X, 1 );
			Assert.True( ca.m_RopePhysics.GetNode( 2 ).m_vPos.Z < 95, "the 5 s initial hang sags the middle" );

			// DrawModel built the render cache entry and BuildRope subdivides with Catmull-Rom (rope_subdiv 2 -> 4 nodes * 2 + 5)
			var cache = C_RopeKeyframe.RopeManager().m_aRenderCache.Single();
			Assert.Contains( ca, cache.m_aCache );
			var seg = new RopeSegData_t();
			ca.BuildRope( seg, System.Numerics.Vector3.UnitX, System.Numerics.Vector3.Zero, ca.MakeQueuedData(), false );
			Assert.Equal( 5 + 4 * 2, seg.m_nSegmentCount );
			Assert.Equal( 3f, seg.m_Segments[0].m_flWidth );

			ClientEffects.RemoveRope( a );
			Assert.Empty( ClientEffects.Clients.OfType<C_RopeKeyframe>().Where( c => c.Server == a ) );
		}
		finally { CRopeKeyframe.OnNetworkCreated -= ClientEffects.CreateRope; CRopeKeyframe.OnNetworkRemoved -= ClientEffects.RemoveRope; ClientEffects.Shutdown( g ); }
	}
}
