using System.Linq;
using Wire.Gmod;
using Wire.Source;
using Xunit;
using Vector = System.Numerics.Vector3;

namespace Wire.Tests.Source;

/// <summary>The particle manager is one per process: the tests that use it run one after the other.</summary>
[CollectionDefinition( "ParticleMgr", DisableParallelization = true )]
public class ParticleMgrCollection { }

/// <summary>env_steam / env_steamjet (steamjet.cpp, c_steamjet.cpp): the server entity, its client class and the particles it emits.</summary>
[Collection( "ParticleMgr" )]
public class ParticleEntityTests
{
	static (GmodWorld g, CSteamJet e) Make( string kv )
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		var g = GmodWorld.For( w );
		g.Enter();
		var q = CEventQueue.For( g );
		q.gEntList.BrushModels.Add( new MapEntities.BrushModel( new Vec3( -1, -1, -1 ), new Vec3( 1, 1, 1 ), new Vec3( 0, 0, 0 ) ) );
		ClientEffects.Shutdown( g );
		var ents = MapEntitiesSrc.MapEntity_ParseAllEntities( MapEntities.Parse( "{\n" + kv + "}\n" ), null, true );
		return (g, (CSteamJet)ents.Single());
	}

	/// <summary>One client frame, then the draw and PostRender the view does (so the effect knows it was drawn).</summary>
	static void Frame( float dt )
	{
		ClientEffects.Frame( dt );
		var mgr = CParticleMgr.ParticleMgr();
		mgr.DrawAllEffects();
		mgr.PostRender();
	}

	static void Hook() { CBaseParticleEntity.OnNetworkCreated += ClientEffects.CreateParticleEntity; CBaseParticleEntity.OnNetworkRemoved += ClientEffects.RemoveParticleEntity; }
	static void Unhook() { CBaseParticleEntity.OnNetworkCreated -= ClientEffects.CreateParticleEntity; CBaseParticleEntity.OnNetworkRemoved -= ClientEffects.RemoveParticleEntity; }

	static variant_t Str( string x ) { var v = new variant_t(); v.SetString( x ); return v; }

	[Fact]
	public void SteamJetKeyfieldsInputsAndTheLegacyClassname()
	{
		var (g, e) = Make( "\"classname\" \"env_steam\"\n\"StartSize\" \"7\"\n\"EndSize\" \"30\"\n\"Type\" \"1\"\n\"InitialState\" \"1\"\n\"RollSpeed\" \"3\"\n\"targetname\" \"s\"\n" );
		Assert.Equal( 7f, e.m_StartSize );
		Assert.Equal( 30f, e.m_EndSize );
		Assert.Equal( CSteamJet.STEAM_HEATWAVE, e.m_nType );
		Assert.Equal( 3f, e.m_flRollSpeed );
		Assert.Equal( 1, e.m_bEmit );
		Assert.False( e.m_bFaceLeft );
		e.AcceptInput( "TurnOff", null, null, new variant_t(), 0 );
		Assert.Equal( 0, e.m_bEmit );
		e.AcceptInput( "Toggle", null, null, new variant_t(), 0 );
		Assert.Equal( 1, e.m_bEmit );
		e.AcceptInput( "Rate", null, null, Str( "40" ), 0 );
		Assert.Equal( 40f, e.m_Rate );
		e.AcceptInput( "JetLength", null, null, Str( "55" ), 0 );
		Assert.Equal( 55f, e.m_JetLength );

		var (_, legacy) = Make( "\"classname\" \"env_steamjet\"\n" );
		Assert.True( legacy.m_bFaceLeft );
		Assert.Equal( 8f, legacy.m_flRollSpeed ); // the constructor's default
		Assert.Equal( 0, legacy.m_bEmit );
	}

	[Fact]
	public void TheClientEmitsParticlesAlongForwardAndStopsWhenTurnedOff()
	{
		Hook();
		var (g, e) = Make( "\"classname\" \"env_steam\"\n\"origin\" \"10 20 30\"\n\"InitialState\" \"1\"\n\"Rate\" \"20\"\n\"Speed\" \"100\"\n\"JetLength\" \"100\"\n\"SpreadSpeed\" \"0\"\n\"StartSize\" \"10\"\n\"EndSize\" \"20\"\n" );
		try
		{
			var client = Assert.IsType<C_SteamJet>( ClientEffects.Clients.Single() );
			Frame( 0.05f ); // the first frame: not drawn yet, nothing is emitted (WasDrawnPrevFrame)
			var mgr = CParticleMgr.ParticleMgr();
			var binding = client.m_ParticleEffect;
			Assert.Equal( 0, binding.GetNumActiveParticles() );
			for ( int i = 0; i < 20; i++ ) Frame( 0.05f );
			int n = binding.GetNumActiveParticles();
			Assert.InRange( n, 8, 21 ); // rate 20/s, lifetime 1s: the stream of one second
			var verts = mgr.DrawAllEffects();
			Assert.NotEmpty( verts ); // quads of the material of g_Mat_DustPuff[0]
			Assert.True( verts.ContainsKey( "particle/particle_smokegrenade" ) );

			e.AcceptInput( "TurnOff", null, null, new variant_t(), 0 );
			for ( int i = 0; i < 40; i++ ) Frame( 0.05f );
			Assert.Equal( 0, binding.GetNumActiveParticles() ); // every particle has lived out its lifetime, none are made
		}
		finally { Unhook(); ClientEffects.Shutdown( g ); }
		Assert.Empty( ClientEffects.Clients );
	}

	[Fact]
	public void RemovingTheServerEntityRemovesTheClientEffect()
	{
		Hook();
		var (g, e) = Make( "\"classname\" \"env_steam\"\n\"InitialState\" \"1\"\n" );
		try
		{
			Assert.Single( ClientEffects.Clients );
			Assert.Single( CParticleMgr.ParticleMgr().m_Effects );
			e.Remove();
			Assert.Empty( ClientEffects.Clients );
			Frame( 0.05f );
			Assert.Empty( CParticleMgr.ParticleMgr().m_Effects );
		}
		finally { Unhook(); ClientEffects.Shutdown( g ); }
	}
}
