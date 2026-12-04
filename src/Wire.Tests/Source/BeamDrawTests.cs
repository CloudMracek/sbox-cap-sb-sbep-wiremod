using System.Linq;
using Wire.Gmod;
using Wire.Source;
using Xunit;
using Vector = System.Numerics.Vector3;

namespace Wire.Tests.Source;

/// <summary>view_beams.cpp / beamdraw.cpp: the beam list and the strips it draws.</summary>
[Xunit.Collection( "ParticleMgr" )]
public class BeamDrawTests
{
	static BeamInfo_t Info( int type, string sprite, Vector a, Vector b, float amplitude = 0 ) => new()
	{
		m_nType = type, m_vecStart = a, m_vecEnd = b, m_pszModelName = sprite, m_flLife = 0, m_flWidth = 4, m_flEndWidth = 4, m_flAmplitude = amplitude,
		m_flBrightness = 255, m_flRed = 255, m_flGreen = 128, m_flBlue = 0, m_flSpeed = 1,
	};

	static void View()
	{
		CBeamSegDraw.s_CurrentViewOrigin = new Vector( -100, 0, 0 );
		CBeamSegDraw.s_CurrentViewForward = new Vector( 1, 0, 0 );
		CBeamSegDraw.s_CurrentViewRight = new Vector( 0, -1, 0 );
		CBeamSegDraw.s_CurrentViewUp = new Vector( 0, 0, 1 );
	}

	[Fact]
	public void APointsBeamDrawsOneStripOfItsSpriteAndAddsInTransAddMode()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		GmodWorld.For( w ).Enter();
		View();
		MeshSink.Reset();
		var info = Info( BeamDraw.TE_BEAMPOINTS, "sprites/physbeam.vmt", new Vector( 0, 0, 0 ), new Vector( 0, 0, 100 ) );
		info.m_nSegments = 2;
		var beam = ViewBeams.s_ViewRenderBeams.CreateBeamPoints( info );
		Assert.NotNull( beam );
		ViewBeams.s_ViewRenderBeams.DrawBeam( beam! );
		var mesh = Assert.Single( MeshSink.Drawn );
		Assert.Equal( "sprites/physbeam", mesh.m_pMaterial );
		Assert.True( mesh.m_bAdditive );
		Assert.Equal( 4, mesh.m_Verts.Count );
		Assert.Equal( 6, mesh.m_Indices.Count );
		// DrawSegs hands CBeamSegDraw a width of startWidth*2 (8) and the strip's edges are +-m_flWidth on the view's right axis (CBeamSegDraw is a reconstruction, see BeamSegDraw.cs)
		Assert.Equal( 16f, System.Math.Abs( mesh.m_Verts[0].pos.Y - mesh.m_Verts[1].pos.Y ), 3 );
		ViewBeams.s_ViewRenderBeams.FreeBeam( beam! );
	}

	[Fact]
	public void BeamCreateNetworksTheBeamSoItsClientHalfDraws()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		GmodWorld.For( w ).Enter();
		View();
		MeshSink.Reset();
		C_Beam.s_Beams.Clear();
		CBeam.OnNetworkCreated += ClientEffects.CreateBeam;
		try
		{
			var beam = CBeam.BeamCreate( "sprites/physbeam.vmt", 4 );
			beam.PointsInit( new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 100 ) );
			var c = Assert.Single( C_Beam.s_Beams );
			Assert.Same( beam, c.ServerEntity );
			c.DrawModel( 0 );
			Assert.Equal( "sprites/physbeam", Assert.Single( MeshSink.Drawn ).m_pMaterial );
		}
		finally { CBeam.OnNetworkCreated -= ClientEffects.CreateBeam; C_Beam.s_Beams.Clear(); }
	}

	[Fact]
	public void ASolidBeamDoesNotAdd()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		GmodWorld.For( w ).Enter();
		View();
		MeshSink.Reset();
		var info = Info( BeamDraw.TE_BEAMPOINTS, "sprites/physbeam.vmt", new Vector( 0, 0, 0 ), new Vector( 0, 0, 100 ) );
		info.m_nFlags = FBEAM.SOLID;
		var beam = ViewBeams.s_ViewRenderBeams.CreateBeamPoints( info )!;
		ViewBeams.s_ViewRenderBeams.DrawBeam( beam );
		Assert.False( Assert.Single( MeshSink.Drawn ).m_bAdditive );
		ViewBeams.s_ViewRenderBeams.FreeBeam( beam );
	}

	[Fact]
	public void ATeslaBeamBranchesIntoASecondStrip()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		GmodWorld.For( w ).Enter();
		View();
		MeshSink.Reset();
		var info = Info( BeamDraw.TE_BEAMTESLA, "sprites/physbeam.vmt", new Vector( 0, 0, 0 ), new Vector( 0, 0, 200 ), 20 );
		info.m_nSegments = 20;
		var beam = ViewBeams.s_ViewRenderBeams.CreateBeamPoints( info )!;
		ViewBeams.s_ViewRenderBeams.DrawBeam( beam );
		Assert.Equal( 2, MeshSink.Drawn.Count );	// the arc and its one branch (DrawTeslaSegs recurses once)
		Assert.Equal( 40, MeshSink.Drawn[0].m_Verts.Count );
		ViewBeams.s_ViewRenderBeams.FreeBeam( beam );
	}

	[Fact]
	public void AMissingSpriteDrawsNothingAndATempBeamExpires()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		GmodWorld.For( w ).Enter();
		View();
		MeshSink.Reset();
		var info = Info( BeamDraw.TE_BEAMPOINTS, "sprites/physbeam.vmt", new Vector( 0, 0, 0 ), new Vector( 0, 0, 100 ) );
		info.m_flLife = 0.1f;
		var beam = ViewBeams.s_ViewRenderBeams.CreateBeamPoints( info )!;
		Assert.Contains( beam, ViewBeams.s_ViewRenderBeams.ActiveBeams() );
		beam.modelIndex = 9999;	// no such model in the string table
		ViewBeams.s_ViewRenderBeams.DrawBeam( beam );
		Assert.Empty( MeshSink.Drawn );
		beam.die = ViewBeams.curtime - 1;
		ClientEffects.FrameTime = 0.01f;
		ViewBeams.s_ViewRenderBeams.UpdateTempEntBeams();
		Assert.DoesNotContain( beam, ViewBeams.s_ViewRenderBeams.ActiveBeams() );
	}
}
