using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Cap;
using Wire.Cap.Rings;
using Wire.Cap.Shield;
using Wire.Entities;

namespace Wire.Sbox;

/// <summary>
/// The visible side of the CAP simulations that run on the host (rings, shields, turret pulses, transporters): the host copies the state
/// into synced fields and relays the simulation's one-shot events (<see cref="CapFxBus"/>) with a broadcast; every machine animates and plays them.
/// </summary>
public sealed partial class CapVisual
{
	// ---- synced: rings and shields ----
	[Sync] public Vector3 RingUp { get; set; } = Vector3.Up;
	/// <summary>ring_base: the positions of the ring_ring entities Rings[1..5] the host runs (bit i of RingMask is Rings[i + 1] being valid).</summary>
	[Sync] public int RingMask { get; set; }
	[Sync] public Vector3 Ring1 { get; set; }
	[Sync] public Vector3 Ring2 { get; set; }
	[Sync] public Vector3 Ring3 { get; set; }
	[Sync] public Vector3 Ring4 { get; set; }
	[Sync] public Vector3 Ring5 { get; set; }
	/// <summary>ring_panel: the networked "ADDRESS" string and the model skin the Lua sets.</summary>
	[Sync] public string PanelAddr { get; set; } = "";
	[Sync] public int PanelSkin { get; set; }
	[Sync] public bool ShieldOn { get; set; }
	[Sync] public bool ShieldDead { get; set; }
	[Sync] public bool ShieldBox { get; set; }
	[Sync] public Vector3 ShieldExt { get; set; }
	[Sync] public float ShieldStr { get; set; } = 100;

	WireWorld busWorld;

	void HostFx( CapEntityDevice d )
	{
		if ( busWorld == null ) { busWorld = d.World; CapFxBus.For( busWorld ).Raised += OnBus; }
		if ( d.Kind == CapKind.Rings && RingsHost.For( d.World ).BaseOf( d ) is { } rb && d.GameEntity is { IsValid: true } e )
		{
			if ( !rb.Busy ) RingUp = SboxConvert.ToS( e.GetUp() );
			var mask = 0;
			var pos = new Vector3[5];
			for ( var i = 1; i <= 5; i++ )
				if ( rb.Rings.TryGetValue( i, out var r ) && r.IsValid() ) { mask |= 1 << (i - 1); pos[i - 1] = SboxConvert.ToS( r.GetPos() ); }
			RingMask = mask; Ring1 = pos[0]; Ring2 = pos[1]; Ring3 = pos[2]; Ring4 = pos[3]; Ring5 = pos[4];
		}
		if ( d.Kind == CapKind.RingPanel && RingsHost.For( d.World ).PanelOf( d ) is { } rp )
		{
			PanelAddr = rp.GetNetworkedString( "ADDRESS", "" ); // SetNetworkedString("ADDRESS", ...) of the Lua
			PanelSkin = rp.GetSkin();                           // Fire("skin", n) of the Lua
		}
		if ( ShieldHost.Handles( d ) && d.ClassName != "shield_identifier" && ShieldHost.For( d.World ).Of( d ) is { } s )
		{
			ShieldOn = s.Enabled && !s.Depleted;
			ShieldDead = s.Depleted;
			ShieldBox = s.Shape == ShieldShape.Box;
			ShieldExt = SboxConvert.ToS( s.Extent );
			ShieldStr = (float)s.Strength;
		}
	}

	void OnBus( CapFxBus.Fx f )
	{
		if ( !this.IsValid() || DeviceComp?.Device is not { } dev || !ReferenceEquals( f.Source, dev ) ) return;
		FxRpc( f.Name, SboxConvert.ToS( f.A ), SboxConvert.ToS( f.B ), (float)f.F, f.Id );
	}

	[Rpc.Broadcast]
	void FxRpc( string name, Vector3 a, Vector3 b, float f, int id )
	{
		switch ( name )
		{
			case "bolt": BoltSpawn( a, b, f, id ); break;
			case "drone": DroneSpawn( a, b, id ); break;
			case "drone_upd": if ( bolts.TryGetValue( id, out var dv ) && dv.Go.IsValid() ) { dv.Go.WorldPosition = a; dv.Vel = b; if ( b.Length > 1 ) dv.Go.WorldRotation = Rotation.LookAt( b.Normal ); } break;
			case "drone_end": DroneEnd( id, a, f > 0 ); break;
			case "bolt_end": BoltEnd( id, a, false ); break;
			case "bolt_shield": BoltEnd( id, a, true ); break;
			case "tracer": Tracer( a, b ); break;
			case "shield_hit": ShieldHitFx( a, b, f ); break;
			case "shield_engage": CapSound.Play( "shields/shield_engage.mp3", WorldPosition, 0.9f, Rand( 0.9f, 1.1f ) ); break;
			case "shield_disengage": CapSound.Play( "shields/shield_disengage.mp3", WorldPosition, 0.9f, Rand( 0.9f, 1.1f ) ); break;
			case "shield_fail": CapSound.Play( "button/ring_button2.mp3", WorldPosition, 0.8f, 0.8f ); break;
			case "shield_depleted": CapSound.Play( "shields/shield_disengage.mp3", WorldPosition, 1f, 0.7f ); break;
			case "atl_start": CapSound.Play( "tech/atlantis_transport.wav", WorldPosition ); Flash( WorldPosition + Vector3.Up * 60, 160, new Color( 0.6f, 0.85f, 1f ), 1.4f ); break;
			case "eh_tp": if ( Scene.Camera is { } cam && (cam.WorldPosition - a).Length < 250 ) CapScreenFx.Teleport(); break;
			case "eh_enter": EnterEffect( a, f, id, b.x > 0 ); break;
			case "sg_super": SuperSegments( 0 ); CapSound.Play( "stargate/supergate/supergate.wav", WorldPosition, 1f ); break;
			case "sg_segment": SuperSegments( id ); break;
			case "sg_ring": RingSound( f ); break;
			case "sg_ringstop": RingSoundStop(); break;
			case "sg_ringpitch": RingSoundPitch( f ); break;
			case "sg_chev9": CapSound.Play( "stargate/universe/fail3.wav", WorldPosition, 1f, 1.08f ); break;
			case "dhd_snd": DhdSound( id == 1 ); break;
			case "sg_chev":
				// ChevronSound: slow dial chevron / chevron2, DHD (fast) chevron_dhd, lock chevron_lock, inbound chevron_incoming; pitch 97..104
				CapSound.Play( f switch { 1 => "stargate/chevron_dhd.mp3", 2 => "stargate/chevron_lock.mp3", 3 => "stargate/chevron_incoming.mp3", 5 => Game.Random.Int( 1, 2 ) == 1 ? "stargate/sgc_chevron.mp3" : "stargate/sgc_chevron2.mp3", 6 => Game.Random.Int( 1, 3 ) switch { 1 => "stargate/sg1/lock.mp3", 2 => "stargate/sg1/lock_2.mp3", _ => "stargate/sg1/lock_3.mp3" }, 4 => $"stargate/chevron/chev_usual_{Game.Random.Int( 1, 7 )}.wav", _ => Game.Random.Int( 1, 2 ) == 1 ? "stargate/chevron.mp3" : "stargate/chevron2.mp3" }, WorldPosition, 1f, Game.Random.Float( 0.97f, 1.04f ) );
				break;
			case "asgard_tp": AsgardFx( a, b ); break;
			// the sounds the translated Lua emits (Entity:EmitSound): "snd:<path>", f = pitch / 100
			// CSoundPatch of the translated Lua (CreateSound): "loop:<action>:<path>", f = pitch / 100
			// GAP: only the irises play them; the loops of the gates are still those of GateTick (hand written), playing both would double them
			case var n when n.StartsWith( "loop:" ): if ( Kind == nameof( CapKind.Iris ) ) SoundPatch( n, f ); break;
			case var n when n.StartsWith( "snd:" ): CapSound.Play( n.Substring( 4 ), WorldPosition, 1f, f ); break;
			case "ring_core": Flash( a, 600, new Color( 244 / 255f, 247 / 255f, 172 / 255f ), 1.0f, 1f ); break; // util.Effect("transportcore")
			case var n when n.StartsWith( "ringmat:" ): RingMaterial( n ); break; // ring_ring:ChangeMaterial
			case "ring_flash": if ( Scene.Camera is { } rcam && (rcam.WorldPosition - a).Length < 250 ) CapScreenFx.Teleport(); break;
			case "ring_laser": RingLaser( a, b, f ); break;
		}
	}

	readonly Dictionary<string, SoundHandle> patches = new();

	/// <summary>CSoundPatch:Play / PlayEx / Stop / FadeOut / ChangePitch of a patch the Lua made on this device's entity.</summary>
	void SoundPatch( string name, float pitch )
	{
		var rest = name.Substring( 5 );
		var colon = rest.IndexOf( ':' );
		if ( colon < 0 ) return;
		string action = rest.Substring( 0, colon ), path = rest.Substring( colon + 1 );
		patches.TryGetValue( path, out var h );
		switch ( action )
		{
			case "play":
				h?.Stop( 0.05f );
				patches[path] = CapSound.Play( path, WorldPosition, 1f, pitch );
				break;
			case "stop": h?.Stop( 0.05f ); patches.Remove( path ); break;
			case "fadeout": h?.Stop( 0.2f ); patches.Remove( path ); break; // CSoundPatch:FadeOut(0.2)
			case "pitch": if ( h.IsValid() ) h.Pitch = pitch; break;
		}
	}

	static float Rand( float lo, float hi ) => lo + (hi - lo) * Game.Random.Float();

	// ---- one-shot glows ----

	readonly List<(GameObject Go, SpriteRenderer Sp, float Born, float Life, float Size, Color Col, float Grow)> flashes = new();

	/// <summary>A short additive glow at a point: it swells and fades over <paramref name="life"/> seconds.</summary>
	void Flash( Vector3 pos, float size, Color col, float life, float grow = 1.6f )
	{
		var go = new GameObject( true, "cap flash" ) { WorldPosition = pos };
		var sp = go.AddComponent<SpriteRenderer>();
		sp.Sprite = Sprite.FromTexture( Glow() );
		sp.Additive = true; sp.Lighting = false; sp.Shadows = false; sp.IsSorted = true;
		sp.Billboard = SpriteRenderer.BillboardMode.Always;
		sp.Size = new Vector2( size ); sp.Color = col;
		flashes.Add( (go, sp, Time.Now, life, size, col, grow) );
	}

	void AsgardFx( Vector3 from, Vector3 to )
	{
		CapSound.Play( "tech/asgard_teleport.mp3", from );
		CapSound.Play( "tech/asgard_teleport.mp3", to );
		Flash( from + Vector3.Up * 40, 110, new Color( 0.7f, 0.9f, 1f ), 1f );
		Flash( to + Vector3.Up * 40, 110, new Color( 0.7f, 0.9f, 1f ), 1f );
	}

	// ---- rings: the ring_ring entities of ring_base run on the host (RingRing.cs, ComputeShadowControl); here they are only shown ----

	readonly GameObject[] ringObjs = new GameObject[5];
	readonly string[] ringMat = new string[5];

	string RingModelPath => Class switch
	{
		"ring_base_ori" => "models/Boba_Fett/rings/ori_ring.mdl",
		_ => "models/Madman07/ancient_rings/ring.mdl",
	};

	/// <summary>"ringmat:&lt;ring number&gt;:&lt;material&gt;": Entity:SetMaterial of the ring (ChangeMaterial sets "Boba_Fett/rings/ori_ring_on", then "").</summary>
	void RingMaterial( string name )
	{
		var parts = name.Split( ':', 3 );
		if ( parts.Length < 3 || !int.TryParse( parts[1], out var i ) || i < 1 || i > 5 ) return;
		ringMat[i - 1] = parts[2];
		if ( ringObjs[i - 1].IsValid() && ringObjs[i - 1].GetComponent<ModelRenderer>() is { } mr )
			mr.MaterialOverride = parts[2] == "" ? null : Material.Load( Wire.Menu.AssetManifest.Resolve( parts[2] ) ?? parts[2] );
	}

	void RingsFx()
	{
		var pos = new[] { Ring1, Ring2, Ring3, Ring4, Ring5 };
		for ( int i = 0; i < 5; i++ )
		{
			if ( (RingMask & (1 << i)) == 0 ) { if ( ringObjs[i].IsValid() ) ringObjs[i].Destroy(); ringObjs[i] = null; continue; }
			if ( !ringObjs[i].IsValid() )
			{
				var path = Wire.Menu.AssetManifest.Resolve( RingModelPath );
				var mdl = path != null ? Model.Load( path ) : null;
				if ( mdl == null || mdl.IsError ) continue;
				var go = new GameObject( true, "ring " + (i + 1) ) { WorldPosition = pos[i], WorldRotation = WorldRotation, WorldScale = WorldScale };
				go.AddComponent<ModelRenderer>().Model = mdl;
				ringObjs[i] = go;
			}
			ringObjs[i].WorldPosition = pos[i];
		}
	}

	/// <summary>energy_laser of the O'Neill easter egg: a beam from the ring straight up, refreshed every 0.1 s while it fires.</summary>
	void RingLaser( Vector3 a, Vector3 b, float f )
	{
		if ( f < 2 ) return;
		var go = new GameObject( true, "ring laser" ) { WorldPosition = a };
		var lr = go.AddComponent<LineRenderer>();
		lr.UseVectorPoints = true;
		lr.VectorPoints = new List<Vector3> { a, b };
		lr.Width = 14f;
		lr.Color = new Color( 0.5f, 0.75f, 1f );
		lr.Lighting = false; lr.Opaque = false; lr.CastShadows = false;
		timed.Add( (go, Time.Now + 0.15f) );
	}

	// ---- shields: a bubble with a rim, flashing where it takes a hit ----

	GameObject bubble;
	SpriteRenderer bubbleSp;
	float hitGlow;

	void ShieldFxTick()
	{
		if ( Class is not ("shield_generator" or "shield_core") ) return;
		bool show = ShieldOn;
		if ( show && bubble == null )
		{
			bubble = new GameObject( true, "shield" ) { Parent = GameObject };
			bubbleSp = bubble.AddComponent<SpriteRenderer>();
			bubbleSp.Sprite = Sprite.FromTexture( BubbleTex() );
			bubbleSp.Additive = true; bubbleSp.Lighting = false; bubbleSp.Shadows = false; bubbleSp.IsSorted = true;
			bubbleSp.Billboard = SpriteRenderer.BillboardMode.Always;
		}
		if ( bubble == null ) return;
		bubble.Enabled = show;
		if ( !show ) return;
		bubble.WorldPosition = WorldPosition;
		float r = Math.Max( ShieldExt.x, Math.Max( ShieldExt.y, ShieldExt.z ) );
		bubbleSp.Size = new Vector2( r * 2.05f );
		hitGlow = Math.Max( 0, hitGlow - Time.Delta * 3f );
		float s = Math.Clamp( ShieldStr / 100f, 0f, 1f );
		// strong: pale blue; weak: red
		bubbleSp.Color = new Color( 0.35f + 0.5f * (1 - s) + hitGlow * 0.4f, 0.6f * s + 0.2f + hitGlow * 0.4f, 1f * s + 0.2f, 0.22f + 0.5f * hitGlow );
	}

	static Texture bubbleTex;
	static Texture BubbleTex()
	{
		if ( bubbleTex != null ) return bubbleTex;
		const int n = 128;
		var data = new byte[n * n * 4];
		for ( int y = 0; y < n; y++ )
			for ( int x = 0; x < n; x++ )
			{
				float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
				float r = MathF.Sqrt( dx * dx + dy * dy );
				float rim = MathF.Exp( -MathF.Pow( (r - 0.96f) / 0.05f, 2 ) );
				float body = r < 1 ? 0.12f + 0.25f * r * r : 0;
				float a = Math.Clamp( rim * 0.9f + body, 0, 1 );
				int i = (y * n + x) * 4;
				data[i] = 150; data[i + 1] = 210; data[i + 2] = 255; data[i + 3] = (byte)(a * 255);
			}
		bubbleTex = Texture.Create( n, n ).WithData( data ).WithMips().Finish();
		return bubbleTex;
	}

	void ShieldHitFx( Vector3 at, Vector3 center, float strength )
	{
		hitGlow = 1f;
		CapSound.Play( "shields/shield_hit.mp3", at, 0.8f, Rand( 0.9f, 1.1f ) );
		Flash( at, 60, new Color( 0.7f, 0.9f, 1f ), 0.5f );
	}

	// ---- turret pulses: a glowing point that flies at the sim's speed until the host says it ended ----

	sealed class BoltVis { public GameObject Go; public Vector3 Vel; public float Born; }
	readonly Dictionary<int, BoltVis> bolts = new();

	void BoltSpawn( Vector3 pos, Vector3 vel, float size, int id )
	{
		var tollan = Class == "sg_turret_tollan";
		var col = tollan ? new Color( 0.2f, 0.4f, 1f ) : new Color( 1f, 0.8f, 0.45f );
		var go = new GameObject( true, "pulse" ) { WorldPosition = pos };
		var sp = go.AddComponent<SpriteRenderer>();
		sp.Sprite = Sprite.FromTexture( Glow() );
		sp.Additive = true; sp.Lighting = false; sp.Shadows = false; sp.IsSorted = true;
		sp.Billboard = SpriteRenderer.BillboardMode.Always;
		sp.Size = new Vector2( 14 + size * 2.2f ); sp.Color = col;
		var pl = go.AddComponent<PointLight>(); pl.LightColor = col; pl.Radius = 120;
		bolts[id] = new BoltVis { Go = go, Vel = vel, Born = Time.Now };
		var snd = Class switch
		{
			"sg_turret_destmain" => "weapons/dest_main_cannon.wav",
			"sg_turret_tollan" => "weapons/tollana_fire.wav",
			_ => "weapons/dest_single.wav",
		};
		CapSound.Play( snd, pos, 0.9f, Rand( 0.95f, 1.05f ) );
	}

	readonly List<GameObject> superSeg = new();

	/// <summary>Supergate segments (stargate_supergate): 72 pieces of radius 2375 around the gate, lit one by one; 0 starts a new run and clears the old.</summary>
	void SuperSegments( int i )
	{
		if ( i == 0 ) { foreach ( var o in superSeg ) if ( o.IsValid() ) o.Destroy(); superSeg.Clear(); return; }
		var path = Wire.Menu.AssetManifest.Resolve( "models/iziraider/supergate/segment.mdl" );
		var rot = WorldRotation * Rotation.FromAxis( Vector3.Forward, 5f * i );
		float a = 5f * i * MathF.PI / 180f;
		var pos = WorldPosition + WorldRotation * (Vector3.Forward * 10 + Vector3.Up * MathF.Cos( a ) * 2375 + Vector3.Left * -MathF.Sin( a ) * 2375);
		var go = new GameObject( true, "segment" ) { WorldPosition = pos, WorldRotation = rot };
		if ( !string.IsNullOrEmpty( path ) )
		{
			var m = Model.Load( path );
			if ( m != null && !m.IsError ) go.AddComponent<ModelRenderer>().Model = m;
		}
		superSeg.Add( go );
	}

	void DroneSpawn( Vector3 pos, Vector3 vel, int id )
	{
		var col = new Color( 1f, 0.75f, 0.35f );
		var go = new GameObject( true, "drone" ) { WorldPosition = pos, WorldRotation = Rotation.LookAt( vel.Normal ) };
		var path = Wire.Menu.AssetManifest.Resolve( "models/zup/drone/drone.mdl" );
		if ( !string.IsNullOrEmpty( path ) )
		{
			var m = Model.Load( path );
			if ( m != null && !m.IsError ) { var mr = go.AddComponent<ModelRenderer>(); mr.Model = m; }
		}
		var glow = new GameObject( true, "glow" ) { Parent = go, LocalPosition = Vector3.Backward * 20 };
		var sp = glow.AddComponent<SpriteRenderer>();
		sp.Sprite = Sprite.FromTexture( Glow() );
		sp.Additive = true; sp.Lighting = false; sp.Shadows = false; sp.IsSorted = true;
		sp.Billboard = SpriteRenderer.BillboardMode.Always;
		sp.Size = new Vector2( 40 ); sp.Color = col;
		var pl = go.AddComponent<PointLight>(); pl.LightColor = col; pl.Radius = 160;
		bolts[id] = new BoltVis { Go = go, Vel = vel, Born = Time.Now };
		CapSound.Play( "weapons/drone_shot.mp3", pos, 0.9f, Rand( 0.95f, 1.05f ) );
	}

	void DroneEnd( int id, Vector3 at, bool boom )
	{
		if ( bolts.Remove( id, out var b ) && b.Go.IsValid() ) b.Go.Destroy();
		if ( !boom ) return;
		Flash( at, 320, new Color( 1f, 0.6f, 0.2f ), 0.7f, 2.4f );
		Flash( at, 160, new Color( 1f, 0.95f, 0.8f ), 0.35f, 1.6f );
	}

	void BoltEnd( int id, Vector3 at, bool shield )
	{
		if ( !bolts.Remove( id, out var b ) ) return;
		if ( b.Go.IsValid() ) b.Go.Destroy();
		var tollan = Class == "sg_turret_tollan";
		Flash( at, 90, tollan ? new Color( 0.3f, 0.5f, 1f ) : new Color( 1f, 0.7f, 0.3f ), 0.45f, 2.2f );
	}

	readonly List<(GameObject Go, float Die)> timed = new();

	void Tracer( Vector3 a, Vector3 b )
	{
		CapSound.Play( "weapons/railgun_shoot.wav", a, 0.6f, 1.4f );
		var go = new GameObject( true, "tracer" ) { WorldPosition = a };
		var lr = go.AddComponent<LineRenderer>();
		lr.UseVectorPoints = true;
		lr.VectorPoints = new List<Vector3> { a, b };
		lr.Width = 1.5f;
		lr.Color = new Color( 1f, 0.9f, 0.5f );
		lr.Lighting = false; lr.Opaque = false; lr.CastShadows = false;
		timed.Add( (go, Time.Now + 0.08f) );
		Flash( b, 24, new Color( 1f, 0.85f, 0.5f ), 0.2f, 1.5f );
	}

	void FxTick()
	{
		ShieldFxTick();
		for ( int i = timed.Count - 1; i >= 0; i-- ) if ( Time.Now >= timed[i].Die || !timed[i].Go.IsValid() ) { if ( timed[i].Go.IsValid() ) timed[i].Go.Destroy(); timed.RemoveAt( i ); }
		foreach ( var (id, b) in bolts.ToArray() )
		{
			if ( !b.Go.IsValid() || Time.Now - b.Born > 11f ) { if ( b.Go.IsValid() ) b.Go.Destroy(); bolts.Remove( id ); continue; }
			b.Go.WorldPosition += b.Vel * Time.Delta;
		}
		for ( int i = flashes.Count - 1; i >= 0; i-- )
		{
			var f = flashes[i];
			float k = (Time.Now - f.Born) / f.Life;
			if ( k >= 1 || !f.Go.IsValid() ) { if ( f.Go.IsValid() ) f.Go.Destroy(); flashes.RemoveAt( i ); continue; }
			f.Sp.Size = new Vector2( f.Size * (1 + (f.Grow - 1) * k) );
			f.Sp.Color = f.Col.WithAlpha( (1 - k) * (1 - k) );
		}
	}

	void FxDestroy()
	{
		if ( busWorld != null ) CapFxBus.For( busWorld ).Raised -= OnBus;
		foreach ( var g in ringObjs ) if ( g.IsValid() ) g.Destroy();
		foreach ( var b in bolts.Values ) if ( b.Go.IsValid() ) b.Go.Destroy();
		foreach ( var f in flashes ) if ( f.Go.IsValid() ) f.Go.Destroy();
		if ( bubble.IsValid() ) bubble.Destroy();
	}
}
