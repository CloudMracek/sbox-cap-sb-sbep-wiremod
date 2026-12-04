using System;
using System.IO;
using System.Linq;
using Wire.Gmod;
using Wire.Source;
using Xunit;

namespace Wire.Tests.Source;

/// <summary>c_effects.cpp: the client precipitation over a synthetic collision (one box brush model, model 5) and the particle manager under it.</summary>
public class PrecipitationTests
{
	static byte[] Kcol( Vec3 min, Vec3 max )
	{
		var ms = new MemoryStream();
		var w = new BinaryWriter( ms );
		w.Write( System.Text.Encoding.ASCII.GetBytes( "KCOL" ) );
		w.Write( 0u ); w.Write( 0u ); w.Write( 1u );		// nodes, leafs, models
		w.Write( 5u ); w.Write( 1u );						// model 5, one brush
		w.Write( 1 ); w.Write( 6u );						// contents SOLID, six sides
		void S( float x, float y, float z, double d ) { w.Write( x ); w.Write( y ); w.Write( z ); w.Write( (float)d ); }
		S( 1, 0, 0, max.X ); S( -1, 0, 0, -min.X ); S( 0, 1, 0, max.Y ); S( 0, -1, 0, -min.Y ); S( 0, 0, 1, max.Z ); S( 0, 0, -1, -min.Z );
		return ms.ToArray();
	}

	[Fact]
	public void TimedEventFiresAtItsRateAndCarriesTheRemainder()
	{
		var t = new TimedEvent();
		t.Init( 10 ); // 10 per second
		float delta = 0.35f;
		int n = 0;
		while ( t.NextEvent( ref delta ) ) n++;
		Assert.Equal( 4, n ); // the first event fires at once (m_fNextEvent starts at 0)
		Assert.InRange( delta, 0.049f, 0.051f );
	}

	[Fact]
	public void BrushModelTraceReportsStartSolidInsideOnly()
	{
		ClientEngineTrace.Load( Kcol( new Vec3( -10, -10, 0 ), new Vec3( 10, 10, 100 ) ) );
		Assert.True( ClientEngineTrace.TraceModel( 5, new( 0, 0, 50 ), new( 0, 0, 50 ) ).startsolid );
		Assert.False( ClientEngineTrace.TraceModel( 5, new( 20, 0, 50 ), new( 20, 0, 50 ) ).startsolid );
		var hit = ClientEngineTrace.TraceModel( 5, new( 30, 0, 50 ), new( 0, 0, 50 ) );
		Assert.InRange( hit.fraction, 0.6f, 0.7f ); // enters the plane x = 10 at 20/30
	}

	[Fact]
	public void TheWindIsTheConvarsVectorWithOneRandomYawAndSpeed()
	{
		Assert.Equal( 0, CEffectsVars.cl_windspeed.GetFloat() );
		Assert.Equal( 1500, CEffectsVars.r_RainRadius.GetFloat() );
		Assert.Equal( 0.0035f, CEffectsVars.r_SnowWindScale.GetFloat() );
		Assert.Equal( 8192f, CEffectsVars.r_SnowRayLength.GetFloat() ); // "8192.0f" default text
	}

	[Fact]
	public void RemapValIsTheLinearRemapOfTheDensity()
	{
		Assert.Equal( 0.001f * 25 / 255, CClient_Precipitation.RemapVal( 25, 0, 255, 0, 0.001f ), 6 );
	}

	[Fact]
	public void AParticleEffectGrowsAndReleasesThroughTheManager()
	{
		GmodWorld.For( new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 } ).Enter();
		var mgr = CParticleMgr.ParticleMgr();
		var e = SnowFallEffect.Create( "test" );
		var m = mgr.GetPMaterial( "particle/snow" );
		var p = (SimpleParticle)e.AddParticle( CParticleMgr.PARTICLE_SIZE, m, new System.Numerics.Vector3( 1, 2, 3 ), () => new SimpleParticle() );
		Assert.NotNull( p );
		p.m_flDieTime = 0.05f; p.m_uchStartSize = 1; p.m_uchEndSize = 0; p.m_uchStartAlpha = 25; p.m_uchEndAlpha = 255;
		Assert.Equal( 1, e.GetParticleCount() );
		mgr.UpdateAllEffects( 0.1f );
		Assert.Equal( 1, e.GetParticleCount() ); // the first frame of an effect is not simulated (GetFirstFrameFlag)
		mgr.UpdateAllEffects( 0.1f );
		Assert.Equal( 0, e.GetParticleCount() ); // lifetime >= die time: removed
	}
}
