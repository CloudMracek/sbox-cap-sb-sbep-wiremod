using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Gmod;
using Wire.Source;

namespace Wire.Sbox;

/// <summary>
/// The client half of c_effects.cpp (CClient_Precipitation, CSnowFallManager, the ash emitter) in this scene: the in-process stand-in for the
/// engine's client entity list and view. ClientEffects.Create/Remove on the CPrecipitation events (DATA_UPDATE_CREATED / removal), the frame
/// (client think, then CParticleMgr::UpdateAllEffects) every update, the view basis of the main camera for the view-space quads, and the quads
/// of CParticleMgr::DrawAllEffects / CClient_Precipitation::Render drawn per material by one SceneCustomObject (shaders/gmod_particle*.shader:
/// texture * vertex colour, depth tested, no depth write; "$additive" materials add). GAP: no sub-texture atlas, no FX_WaterRipple, see CEffects.cs.
/// </summary>
public sealed class ClientEffectsSystem : GameObjectSystem<ClientEffectsSystem>
{
	SceneCustomObject so;
	GmodWorld world;
	static Material alphaMat, addMat;
	readonly Dictionary<string, (Texture Tex, bool Add)> textures = new();
	List<(string Name, ParticleVertex[] V)> frame = new();
	List<DrawnMesh> meshes = new();
	readonly Dictionary<string, (Texture Tex, bool Translucent)> meshTextures = new();

	public ClientEffectsSystem( Scene scene ) : base( scene )
	{
		// subscribed afresh for every scene (-= first): a hotload keeps statics, so a flag could leave a new event unhooked
		CPrecipitation.OnNetworkCreated -= ClientEffects.Create;
		CPrecipitation.OnNetworkRemoved -= ClientEffects.Remove;
		CBaseParticleEntity.OnNetworkCreated -= ClientEffects.CreateParticleEntity;
		CBaseParticleEntity.OnNetworkRemoved -= ClientEffects.RemoveParticleEntity;
		CParticleSystem.OnNetworkCreated -= ClientEffects.CreateParticleSystem;
		CParticleSystem.OnNetworkRemoved -= ClientEffects.RemoveParticleSystem;
		CParticleSystem.OnNetworkCreated += ClientEffects.CreateParticleSystem;
		CParticleSystem.OnNetworkRemoved += ClientEffects.RemoveParticleSystem;
		CTesla.OnNetworkCreated -= ClientEffects.CreateTesla;
		CTesla.OnNetworkRemoved -= ClientEffects.RemoveTesla;
		CTesla.OnNetworkCreated += ClientEffects.CreateTesla;
		CTesla.OnNetworkRemoved += ClientEffects.RemoveTesla;
		CRopeKeyframe.OnNetworkCreated -= ClientEffects.CreateRope;
		CRopeKeyframe.OnNetworkRemoved -= ClientEffects.RemoveRope;
		CRopeKeyframe.OnNetworkCreated += ClientEffects.CreateRope;
		CRopeKeyframe.OnNetworkRemoved += ClientEffects.RemoveRope;
		CBeam.OnNetworkCreated -= ClientEffects.CreateBeam;
		CBeam.OnNetworkRemoved -= ClientEffects.RemoveBeam;
		CBeam.OnNetworkCreated += ClientEffects.CreateBeam;
		CBeam.OnNetworkRemoved += ClientEffects.RemoveBeam;
		CFireSmoke.OnNetworkCreated -= ClientEffects.CreateFireSmoke;
		CFireSmoke.OnNetworkRemoved -= ClientEffects.RemoveFireSmoke;
		CFireSmoke.OnNetworkCreated += ClientEffects.CreateFireSmoke;
		CFireSmoke.OnNetworkRemoved += ClientEffects.RemoveFireSmoke;
		CPrecipitation.OnNetworkCreated += ClientEffects.Create;
		CPrecipitation.OnNetworkRemoved += ClientEffects.Remove;
		CBaseParticleEntity.OnNetworkCreated += ClientEffects.CreateParticleEntity;
		CBaseParticleEntity.OnNetworkRemoved += ClientEffects.RemoveParticleEntity;
		Listen( Stage.FinishUpdate, 41, Tick, "ClientEffects" );
	}

	public override void Dispose()
	{
		if ( world != null ) ClientEffects.Shutdown( world );
		so?.Delete();
		so = null;
		base.Dispose();
	}

	(Texture Tex, bool Add) Tex( string name )
	{
		if ( textures.TryGetValue( name, out var m ) ) return m;
		Texture tex = null;
		var png = "gmod/materials/" + name + ".png";
		if ( FileSystem.Mounted.FileExists( png ) ) tex = Texture.Load( FileSystem.Mounted, png, false );
		var vmt = "gmod/materials/" + name + ".vmt";
		bool add = FileSystem.Mounted.FileExists( vmt ) && System.Text.RegularExpressions.Regex.IsMatch( FileSystem.Mounted.ReadAllText( vmt ), "\"\\$additive\"\\s+\"?1" );
		return textures[name] = (tex, add);
	}

	void Tick()
	{
		var system = Scene.GetSystem<WireSystem>();
		if ( system?.World == null || Scene.Camera is not { } cam ) return;
		var g = world = GmodWorld.For( system.World );
		g.Enter();
		if ( CClient_Precipitation.g_Precipitations.Count == 0 && ClientEffects.Clients.Count == 0 && ClientEffects.Manager == null ) { if ( so != null ) so.RenderingEnabled = false; return; }

		var mgr = CParticleMgr.ParticleMgr();
		var rot = cam.WorldRotation;
		mgr.m_ViewOrigin = Cv( cam.WorldPosition );
		mgr.m_ViewForward = Cv( rot.Forward );
		mgr.m_ViewRight = Cv( rot.Right );
		mgr.m_ViewUp = Cv( rot.Up );

		// engine->WorldToScreenMatrix() (FrustumTransform of view_scene.cpp): x, y and w rows of the camera's view-projection
		{
			float tx = MathF.Tan( cam.FieldOfView * MathF.PI / 360.0f ), ty = tx / MathF.Max( Screen.Aspect, 0.01f );
			void Row( int r, Vector3 axis, float scale )
			{
				BeamDraw.s_WorldToScreen[r, 0] = axis.x / scale; BeamDraw.s_WorldToScreen[r, 1] = axis.y / scale; BeamDraw.s_WorldToScreen[r, 2] = axis.z / scale;
				BeamDraw.s_WorldToScreen[r, 3] = -Vector3.Dot( axis, cam.WorldPosition ) / scale;
			}
			Row( 0, rot.Right, tx ); Row( 1, rot.Up, ty ); Row( 3, rot.Forward, 1.0f );
		}

		ClientEffects.Frame( (float)Time.Delta );

		var sets = new Dictionary<string, List<ParticleVertex>>();
		foreach ( var kv in mgr.DrawAllEffects() ) sets[kv.Key] = kv.Value;
		CClient_Precipitation.DrawPrecipitation( name =>
		{
			if ( !sets.TryGetValue( name, out var l ) ) sets[name] = l = new List<ParticleVertex>();
			return l;
		} );
		mgr.PostRender();	// CParticleMgr::PostRender: each effect learns whether it was drawn
		frame = sets.Where( kv => kv.Value.Count > 0 ).Select( kv => (kv.Key, kv.Value.ToArray()) ).ToList();
		meshes = MeshSink.Drawn.ToList();	// IMesh::Draw() of the rope strips (CRopeManager::DrawRenderCache) and the beams

		if ( frame.Count == 0 && meshes.Count == 0 ) { if ( so != null ) so.RenderingEnabled = false; return; }
		if ( so == null || !so.IsValid() )
		{
			alphaMat ??= Material.FromShader( "shaders/gmod_particle.shader" );
			addMat ??= Material.FromShader( "shaders/gmod_particle_add.shader" );
			so = new SceneCustomObject( Scene.SceneWorld ) { RenderOverride = Draw };
			so.Flags.IsTranslucent = true;
			so.Flags.IsOpaque = false;
			so.Flags.CastShadows = false;
		}
		so.Bounds = BBox.FromPositionAndSize( cam.WorldPosition, 100000 );
		so.RenderingEnabled = true;
	}

	/// <summary>The texture of a mesh material: the .vmt's $basetexture, and whether it is $translucent / $vertexalpha (materials->FindMaterial( name ) of the strips;
	/// GAP: no shader, the texture and the blend flag only: an opaque material ignores the vertex alpha, which BeamSeg_t::m_flAlpha is).</summary>
	(Texture Tex, bool Translucent) MeshTex( string name )
	{
		if ( meshTextures.TryGetValue( name, out var t ) ) return t;
		Texture tex = null;
		bool translucent = false;
		var vmt = "gmod/materials/" + name + ".vmt";
		if ( FileSystem.Mounted.FileExists( vmt ) )
		{
			var text = FileSystem.Mounted.ReadAllText( vmt );
			translucent = System.Text.RegularExpressions.Regex.IsMatch( text, "\"\\$(translucent|vertexalpha)\"\\s+\"?1" );
			var m = System.Text.RegularExpressions.Regex.Match( text, "\"\\$basetexture\"\\s+\"([^\"]+)\"" );
			if ( m.Success )
			{
				var png = "gmod/materials/" + m.Groups[1].Value.Replace( '\\', '/' ).ToLowerInvariant() + ".png";
				if ( FileSystem.Mounted.FileExists( png ) ) tex = Texture.Load( FileSystem.Mounted, png, false );
			}
		}
		return meshTextures[name] = (tex, translucent);
	}

	static System.Numerics.Vector3 Cv( Vector3 v ) => new( v.x, v.y, v.z );

	/// <summary>The view-space quads of the frame back to the world: eye + x*right + y*up + z*(-forward) (CParticleMgr::TransformToView inverted).</summary>
	void Draw( SceneObject _ )
	{
		var mgr = CParticleMgr.ParticleMgr();
		foreach ( var mesh in meshes )
		{
			var (mt, translucent) = mesh.m_pMaterial == null ? (null, false) : MeshTex( mesh.m_pMaterial );
			if ( mt == null || mesh.m_Indices.Count == 0 ) continue;
			var mv = new Vertex[mesh.m_Indices.Count];
			for ( int i = 0; i < mv.Length; i++ )
			{
				var v = mesh.m_Verts[mesh.m_Indices[i]];
				mv[i] = new Vertex( new Vector3( v.pos.X, v.pos.Y, v.pos.Z ), new Vector4( v.u, v.v, 0, 0 ), new Color32( v.r, v.g, v.b, translucent ? v.a : (byte)255 ) );
			}
			var mra = new RenderAttributes();
			mra.Set( "TextureColor", mt );
			Graphics.Draw( mv.AsSpan(), mv.Length, mesh.m_bAdditive ? addMat : alphaMat, mra, Graphics.PrimitiveType.Triangles );
		}
		foreach ( var (name, verts) in frame )
		{
			var (tex, add) = Tex( name );
			if ( tex == null ) continue;
			// MATERIAL_QUADS of 4 corners in perimeter order -> two triangles each
			var vs = new Vertex[verts.Length / 4 * 6];
			int n = 0;
			Vertex At( int i )
			{
				var p = verts[i].pos;
				var w = mgr.m_ViewOrigin + p.X * mgr.m_ViewRight + p.Y * mgr.m_ViewUp + p.Z * -mgr.m_ViewForward;
				return new Vertex( new Vector3( w.X, w.Y, w.Z ), new Vector4( verts[i].u, verts[i].v, 0, 0 ), new Color32( verts[i].r, verts[i].g, verts[i].b, verts[i].a ) );
			}
			for ( int q = 0; q + 3 < verts.Length; q += 4 )
			{
				vs[n++] = At( q ); vs[n++] = At( q + 1 ); vs[n++] = At( q + 2 );
				vs[n++] = At( q ); vs[n++] = At( q + 2 ); vs[n++] = At( q + 3 );
			}
			var ra = new RenderAttributes();
			ra.Set( "TextureColor", tex );
			Graphics.Draw( vs.AsSpan(), vs.Length, add ? addMat : alphaMat, ra, Graphics.PrimitiveType.Triangles );
		}
	}
}
