using System.Linq;
using Wire.Gmod;
using Wire.Source;
using Xunit;

namespace Wire.Tests.Source;

/// <summary>c_tesla.cpp / FX_Tesla (fx.cpp): the client half of point_tesla.</summary>
[Xunit.Collection( "ParticleMgr" )]
public class TeslaClientTests
{
	[Fact]
	public void TheMessageIsQueuedAndTheNextClientThinkSendsTheArcs()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		var g = GmodWorld.For( w );
		g.Enter();
		CTesla.OnNetworkCreated += ClientEffects.CreateTesla;
		CTesla.OnNetworkRemoved += ClientEffects.RemoveTesla;
		try
		{
			var ents = MapEntitiesSrc.MapEntity_ParseAllEntities( MapEntities.Parse( "{\n\"classname\" \"point_tesla\"\n\"targetname\" \"t\"\n\"origin\" \"1 2 3\"\n\"m_Color\" \"255 128 0\"\n\"m_flRadius\" \"90\"\n\"beamcount_min\" \"6\"\n\"beamcount_max\" \"6\"\n\"thick_min\" \"4\"\n\"thick_max\" \"4\"\n\"lifetime_min\" \"0.4\"\n\"lifetime_max\" \"0.4\"\n\"texture\" \"sprites/lgtning.vmt\"\n}\n" ), null, true );
			var t = Assert.IsType<CTesla>( Assert.Single( ents ) );
			Assert.Single( ClientEffects.Clients.OfType<C_Tesla>().Where( c => c.Tesla == t ) );
			ViewRenderBeams.Created.Clear();

			t.AcceptInput( "DoSpark", null, null, new variant_t(), 0 );
			Assert.Empty( ViewRenderBeams.Created );	// queued until the client think
			ClientEffects.Frame( 0.01f );
			Assert.Equal( 6, ViewRenderBeams.Created.Count );
			var b = ViewRenderBeams.Created[0];
			Assert.Equal( BeamInfo_t.TE_BEAMTESLA, b.m_nType );
			Assert.Equal( "sprites/lgtning.vmt", b.m_pszModelName );
			Assert.Equal( 4f, b.m_flWidth );
			Assert.Equal( 0.4f, b.m_flLife );
			Assert.Equal( 255f, b.m_flRed );
			Assert.Equal( FBEAM.ONLYNOISEONCE, b.m_nFlags );
			Assert.Equal( 20, b.m_nSegments );

			ClientEffects.Frame( 0.01f );
			Assert.Equal( 6, ViewRenderBeams.Created.Count );	// SetNextClientThink( CLIENT_THINK_NEVER )

			ClientEffects.RemoveTesla( t );
			Assert.Empty( ClientEffects.Clients.OfType<C_Tesla>().Where( c => c.Tesla == t ) );
		}
		finally { CTesla.OnNetworkCreated -= ClientEffects.CreateTesla; CTesla.OnNetworkRemoved -= ClientEffects.RemoveTesla; ClientEffects.Shutdown( g ); }
	}
}
