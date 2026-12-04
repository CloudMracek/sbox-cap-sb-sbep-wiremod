using System.Linq;
using Wire.Gmod;
using Wire.Source;
using Xunit;

namespace Wire.Tests.Source;

/// <summary>particle_system.cpp / c_particle_system.cpp: info_particle_system.</summary>
[Xunit.Collection( "ParticleMgr" )]
public class ParticleSystemTests
{
	static (WireWorld w, GmodWorld g, System.Collections.Generic.List<CBaseEntity> ents) Load( string lump )
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		var g = GmodWorld.For( w );
		g.Enter();
		CParticleSystem.OnNetworkCreated += ClientEffects.CreateParticleSystem;
		CParticleSystem.OnNetworkRemoved += ClientEffects.RemoveParticleSystem;
		return (w, g, MapEntitiesSrc.MapEntity_ParseAllEntities( MapEntities.Parse( lump ), null, true ));
	}

	static void Unhook( GmodWorld g )
	{
		CParticleSystem.OnNetworkCreated -= ClientEffects.CreateParticleSystem;
		CParticleSystem.OnNetworkRemoved -= ClientEffects.RemoveParticleSystem;
		ClientEffects.Shutdown( g );
	}

	[Fact]
	public void KeyfieldsStartActiveControlPointsAndInputs()
	{
		var (w, g, ents) = Load( "{\n\"classname\" \"info_particle_system\"\n\"targetname\" \"fx\"\n\"start_active\" \"1\"\n\"effect_name\" \"[8]magic_portal\"\n\"cpoint1\" \"tgt\"\n\"cpoint2\" \"nobody\"\n\"cpoint7_parent\" \"3\"\n}\n{\n\"classname\" \"info_target\"\n\"targetname\" \"tgt\"\n}\n" );
		try
		{
			var p = Assert.IsType<CParticleSystem>( ents.First( e => e.GetEntityName() == "fx" ) );
			Assert.True( p.m_bActive );	// Activate: start_active
			Assert.Equal( ents.First( e => e.GetEntityName() == "tgt" ), p.m_hControlPointEnts[0] );
			Assert.Null( p.m_hControlPointEnts[1] );	// "could not find control point entity"
			Assert.Equal( 3, p.m_iControlPointParents[6] );
			Assert.Equal( "[8]magic_portal", ParticleSystemStringTable.GetParticleSystemNameFromIndex( p.m_iEffectIndex ) );
			p.AcceptInput( "Stop", null, null, new variant_t(), 0 );
			Assert.False( p.m_bActive );
			p.AcceptInput( "Start", null, null, new variant_t(), 0 );
			Assert.True( p.m_bActive );
		}
		finally { Unhook( g ); }
	}

	[Fact]
	public void TheClientAsksForTheEffectOnceTheServerIsActiveAndStopsEmissionWhenStopped()
	{
		var (w, g, ents) = Load( "{\n\"classname\" \"info_particle_system\"\n\"targetname\" \"fx\"\n\"effect_name\" \"[4]electric_beam\"\n}\n" );
		try
		{
			var p = (CParticleSystem)ents[0];
			var c = Assert.Single( ClientEffects.Clients.OfType<C_ParticleSystem>() );
			ClientEffects.Frame( 0.01f );
			Assert.Empty( c.m_ParticleProp.Calls );	// not active: nothing
			p.AcceptInput( "Start", null, null, new variant_t(), 0 );
			ClientEffects.Frame( 0.01f );
			Assert.Equal( "Create( \"[4]electric_beam\", PATTACH_ABSORIGIN_FOLLOW )", Assert.Single( c.m_ParticleProp.Calls ) );
			p.AcceptInput( "Stop", null, null, new variant_t(), 0 );
			ClientEffects.Frame( 0.01f );
			Assert.Equal( "StopEmission()", c.m_ParticleProp.Calls.Last() );
		}
		finally { Unhook( g ); }
	}
}
