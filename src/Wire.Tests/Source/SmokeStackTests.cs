using System;
using System.Linq;
using Wire.Gmod;
using Wire.Source;
using Xunit;
using Vector = System.Numerics.Vector3;

namespace Wire.Tests.Source;

/// <summary>env_smokestack / env_particlelight (smokestack.cpp, particle_light.cpp, c_smokestack.cpp, particlesphererenderer.*): server entity, light lookup and the client's particles.</summary>
[Collection( "ParticleMgr" )]
public class SmokeStackTests
{
	static WireWorld? s_w;

	static (GmodWorld g, System.Collections.Generic.List<CBaseEntity> ents) Make( string lump )
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		var g = GmodWorld.For( w );
		g.Enter();
		s_w = w;
		var q = CEventQueue.For( g );
		q.gEntList.BrushModels.Add( new MapEntities.BrushModel( new Vec3( -1, -1, -1 ), new Vec3( 1, 1, 1 ), new Vec3( 0, 0, 0 ) ) );
		ClientEffects.Shutdown( g );
		var ents = MapEntitiesSrc.MapEntity_ParseAllEntities( MapEntities.Parse( lump ), null, true );
		return (g, ents.ToList());
	}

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
	public void KeyfieldsWindMaterialAndInputs()
	{
		var (g, ents) = Make( "{\n\"classname\" \"env_smokestack\"\n\"StartSize\" \"7\"\n\"EndSize\" \"30\"\n\"BaseSpread\" \"11\"\n\"Twist\" \"4\"\n\"Roll\" \"2\"\n\"InitialState\" \"1\"\n\"WindAngle\" \"90\"\n\"WindSpeed\" \"10\"\n\"SmokeMaterial\" \"particle/smokestack\"\n\"rendercolor\" \"185 134 85\"\n}\n" );
		var e = (CSmokeStack)ents.Single();
		Assert.Equal( 7f, e.m_StartSize );
		Assert.Equal( 30f, e.m_EndSize );
		Assert.Equal( 11f, e.m_flBaseSpread );
		Assert.Equal( 4f, e.m_flTwist );
		Assert.Equal( 2f, e.m_flRollSpeed );
		Assert.True( e.m_bEmit );
		Assert.Equal( 10f, e.m_vWind.Y, 3 ); // (cos 90 * 10, sin 90 * 10, 0)
		Assert.Equal( 0f, e.m_vWind.X, 3 );
		Assert.Equal( "particle/smokestack.vmt", e.m_strMaterialModel ); // ".vmt" appended
		Assert.Equal( "particle/smokestack.vmt", ModelStringTable.GetModelName( e.m_iMaterialModel )?.ToLowerInvariant() ); // the table is case insensitive, the first spelling stays
		Assert.Equal( 185, e.m_clrRender.r );

		e.AcceptInput( "TurnOff", null, null, new variant_t(), 0 );
		Assert.False( e.m_bEmit );
		e.AcceptInput( "Toggle", null, null, new variant_t(), 0 );
		Assert.True( e.m_bEmit );
		e.AcceptInput( "Speed", null, null, Str( "55" ), 0 );
		Assert.Equal( 55f, e.m_Speed );

		var (_, w) = Make( "{\n\"classname\" \"env_smokestack\"\n\"Wind\" \"1 2 3\"\n}\n" );
		Assert.Equal( new Vector( 1, 2, 3 ), ((CSmokeStack)w.Single()).m_vWind );
		Assert.Equal( 0, ((CSmokeStack)w.Single()).m_clrRender.r ); // the constructor's SetRenderColor( 0, 0, 0, 255 )
		Assert.Equal( 255, ((CSmokeStack)w.Single()).m_clrRender.a );
	}

	[Fact]
	public void TheLegacyStackWithoutAMaterialGetsSmokeStackVmt()
	{
		var (g, ents) = Make( "{\n\"classname\" \"env_smokestack\"\n}\n" );
		var e = (CSmokeStack)ents.Single();
		Assert.Equal( "particle/smokestack.vmt", ModelStringTable.GetModelName( e.m_iMaterialModel )?.ToLowerInvariant() ); // the table is case insensitive, the first spelling stays
	}

	[Fact]
	public void ParticleLightsOfTheSameNameLightTheStackIn0To1Space()
	{
		var (g, ents) = Make(
			"{\n\"classname\" \"env_smokestack\"\n\"targetname\" \"stk\"\n}\n" +
			"{\n\"classname\" \"env_particlelight\"\n\"PSName\" \"stk\"\n\"Color\" \"255 127.5 0\"\n\"Intensity\" \"900\"\n\"origin\" \"1 2 3\"\n}\n" +
			"{\n\"classname\" \"env_particlelight\"\n\"PSName\" \"stk\"\n\"Directional\" \"1\"\n\"Color\" \"0 255 0\"\n\"origin\" \"4 5 6\"\n}\n" +
			"{\n\"classname\" \"env_particlelight\"\n\"PSName\" \"other\"\n\"Color\" \"9 9 9\"\n\"origin\" \"7 8 9\"\n}\n" );
		var e = ents.OfType<CSmokeStack>().Single();
		Assert.Equal( 900f, e.m_AmbientLight.m_flIntensity );
		Assert.Equal( new Vector( 1, 2, 3 ), e.m_AmbientLight.m_vPos );
		Assert.Equal( 1f, e.m_AmbientLight.m_vColor.X, 4 );
		Assert.Equal( 0.5f, e.m_AmbientLight.m_vColor.Y, 4 );
		Assert.Equal( new Vector( 4, 5, 6 ), e.m_DirLight.m_vPos );
		Assert.Equal( 5000f, e.m_DirLight.m_flIntensity ); // CParticleLight's default
		Assert.Equal( 1f, e.m_DirLight.m_vColor.Y, 4 );
	}

	[Fact]
	public void TableCosIsTheTableLookup()
	{
		Assert.Equal( 1f, MathLibTable.TableCos( 0 ), 5 );
		Assert.Equal( -1f, MathLibTable.TableCos( MathF.PI ), 5 );
		Assert.InRange( MathLibTable.TableCos( 1.0f ), MathF.Cos( 1.0f ) - 0.03f, MathF.Cos( 1.0f ) + 0.03f ); // 256 steps per turn
		Assert.Equal( MathLibTable.SinCosTable[64], MathLibTable.TableSin( MathF.PI / 2 ) );
	}

	[Fact]
	public void TheClientEmitsRisingParticlesBlownByTheWindAndLitBySphereRenderer()
	{
		Hook();
		var (g, ents) = Make( "{\n\"classname\" \"env_smokestack\"\n\"origin\" \"10 20 30\"\n\"InitialState\" \"1\"\n\"Rate\" \"20\"\n\"Speed\" \"100\"\n\"JetLength\" \"100\"\n\"SpreadSpeed\" \"0\"\n\"BaseSpread\" \"0\"\n\"StartSize\" \"10\"\n\"EndSize\" \"20\"\n\"WindAngle\" \"0\"\n\"WindSpeed\" \"50\"\n\"SmokeMaterial\" \"particle/SmokeStack\"\n\"rendercolor\" \"200 100 50\"\n}\n" );
		try
		{
			var client = Assert.IsType<C_SmokeStack>( ClientEffects.Clients.Single() );
			var binding = client.m_ParticleEffect;
			Assert.True( binding.GetAlwaysSimulate() ); // for the first 5 s it simulates unseen so the stack builds up
			Frame( 0.05f );
			for ( int i = 0; i < 10; i++ ) Frame( 0.05f );
			Assert.True( binding.GetNumActiveParticles() > 0 );
			var verts = CParticleMgr.ParticleMgr().DrawAllEffects();
			var quads = verts.Single( kv => string.Equals( kv.Key, "particle/SmokeStack", StringComparison.OrdinalIgnoreCase ) ).Value; // the material of the model string table, without ".vmt"
			Assert.NotEmpty( quads );
			// base colour (200 100 50)/255 plus the ambient light ( 40, 40, 40 at 8000 / dist^2 below the origin, clamped), alpha scale 255
			Assert.All( quads, v => Assert.True( v.r >= 200 ) );

			// the stack stands still after the 5 s of "always simulate" when nobody draws it
			for ( var t = 0.0; t < 5.5; t += s_w!.TickInterval ) s_w.Tick();	// SetNextClientThink( curtime + 5 ) comes due
			ClientEffects.Frame( 0.05f );
			Assert.False( binding.GetAlwaysSimulate() );
		}
		finally { Unhook(); ClientEffects.Shutdown( g ); }
		Assert.Empty( ClientEffects.Clients );
	}
}
