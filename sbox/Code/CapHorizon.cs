using System;
using System.Collections.Generic;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// The event horizon as the original draws it (entities/event_horizon, effects/eventhorizon_open, _stabilize, _collapse, stargate_kawoosh):
/// the animated horizon texture (zup sgorlin/horizon_new, 46 frames at 15 fps), the reversed eh_closing frames while it forms, the additive
/// "establish" overlay, the kawoosh smoke vortex, the flickering dynamic light, the 18 frame collapse on closing.
/// The textures are the original ones, converted by tools/cap/cap-assets.py into Assets/cap.
/// </summary>
public sealed partial class CapVisual
{
	const float FrameRate = 25f, CollapseFrames = 17;

	static Sprite[] horizonFrames, closingFrames;
	static Sprite establishSprite, smokeSprite, smokeUniSprite;
	static bool texTried;

	static Sprite LoadSprite( string name )
	{
		try
		{
			var t = Texture.LoadFromFileSystem( "cap/" + name + ".png", FileSystem.Mounted, false );
			return t != null && t.IsValid() ? Sprite.FromTexture( t ) : null;
		}
		catch ( Exception ) { return null; }
	}

	static void LoadTextures()
	{
		if ( texTried ) return;
		texTried = true;
		horizonFrames = new Sprite[46];
		for ( int i = 0; i < 46; i++ ) horizonFrames[i] = LoadSprite( $"horizon_{i:00}" );
		closingFrames = new Sprite[18];
		for ( int i = 0; i < 18; i++ ) closingFrames[i] = LoadSprite( $"eh_closing_{i:00}" );
		establishSprite = LoadSprite( "establish_disc" );
		smokeSprite = LoadSprite( "smoke_l" );
		smokeUniSprite = LoadSprite( "smoke_u" );
		if ( horizonFrames[0] == null ) Log.Warning( "CAP horizon textures missing (run tools/cap/cap-assets.py): using the generated disc" );
	}

	GameObject ehGo, closeGo, openFxGo, stab1Go, stab2Go, lightGo;
	SpriteRenderer ehSp, closeSp, openFxSp, stab1Sp, stab2Sp;
	PointLight ehLight;
	bool kawooshStarted, backStarted, idleStarted, collapseSeeded;
	float closeAngle;
	float lightFade;

	SpriteRenderer Quad( ref GameObject go, string name, bool additive, float fwdOffset )
	{
		var sp = MakeSprite( ref go, name, Color.White, additive, false );
		go.LocalPosition = Vector3.Forward * (fwdOffset / Math.Max( 0.0001f, WorldScale.x ));
		return sp;
	}

	void HorizonEnsure()
	{
		if ( ehGo != null ) return;
		LoadTextures();
		ehSp = Quad( ref ehGo, "event horizon", false, 0 );
		closeSp = Quad( ref closeGo, "eh closing", false, 0.4f );
		openFxSp = Quad( ref openFxGo, "eh open", true, 0.1f );
		stab1Sp = Quad( ref stab1Go, "eh stabilize 1", true, 0.3f );
		stab2Sp = Quad( ref stab2Go, "eh stabilize 2", true, -0.3f );
		if ( horizonFrames[0] == null ) ehSp.Sprite = Sprite.FromTexture( Glow() );
		lightGo = new GameObject( true, "horizon light" ) { Parent = GameObject };
		lightGo.LocalPosition = Vector3.Forward * (50f / Math.Max( 0.0001f, WorldScale.x ));
		ehLight = lightGo.AddComponent<PointLight>();
		ehLight.Radius = 725;
		ehLight.LightColor = Color.Black;
	}

	/// <summary>Frame texture index for the eh_closing material ($frame).</summary>
	static Sprite Closing( int frame ) => closingFrames != null && frame >= 0 && frame < closingFrames.Length ? closingFrames[frame] : null;

	// ---- gate_enter (lua/effects/gate_enter.lua): the gulp sound and a ring that grows over one second at the horizon ----
	sealed class EnterRing { public GameObject Go; public SpriteRenderer Sp; public float T, Start; }
	readonly List<EnterRing> enterRings = new();
	static Texture ringTex;

	static Texture RingTex()
	{
		if ( ringTex != null ) return ringTex;
		const int n = 128;
		var data = new byte[n * n * 4];
		for ( int y = 0; y < n; y++ )
			for ( int x = 0; x < n; x++ )
			{
				float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
				float r = MathF.Sqrt( dx * dx + dy * dy );
				// a soft ring near the border (refract_ring is a distortion ring; the shader cannot refract here, so it is drawn as a faint bright ring)
				float a = MathF.Exp( -MathF.Pow( (r - 0.82f) / 0.09f, 2 ) ) * Math.Clamp( (1 - r) / 0.08f, 0, 1 );
				int i = (y * n + x) * 4;
				data[i] = 190; data[i + 1] = 225; data[i + 2] = 255; data[i + 3] = (byte)(Math.Clamp( a, 0, 1 ) * 255);
			}
		ringTex = Texture.Create( n, n ).WithData( data ).WithMips().Finish();
		return ringTex;
	}

	/// <summary>ENT:EnterEffect + the teleport gulp (random of 8, pitch 90..110): pos is the entering entity, size its bounding radius.</summary>
	void EnterEffect( Vector3 pos, float size, int sound, bool delayed )
	{
		_ = EnterEffectAsync( pos, size, sound, delayed );
	}

	async System.Threading.Tasks.Task EnterEffectAsync( Vector3 pos, float size, int sound, bool delayed )
	{
		if ( delayed ) await GameTask.DelaySeconds( 0.05f );
		if ( !this.IsValid() ) return;
		CapSound.Play( sound <= 1 ? "stargate/teleport.mp3" : $"stargate/teleport_{sound}.mp3", pos, 1f, Rand( 0.9f, 1.1f ) );
		var n = WorldRotation.Forward;
		var rel = pos - WorldPosition;
		var off = rel - n * Vector3.Dot( rel, n );               // distance from the gate axis (diff with x = 0)
		var radius = Radius * WorldScale.x;
		var thresold = radius - off.Length / 1.3f;
		var effect = Math.Clamp( size * 2, 0, Math.Max( 0, thresold ) );
		var go = new GameObject( true, "gate_enter" );
		go.WorldPosition = WorldPosition + off + n * 3;           // the nearest point on the front face of the horizon
		go.WorldRotation = WorldRotation;
		var sp = go.AddComponent<SpriteRenderer>();
		sp.Sprite = Sprite.FromTexture( RingTex() );
		sp.Additive = false; sp.Lighting = false; sp.Shadows = false; sp.IsSorted = true;
		sp.Billboard = SpriteRenderer.BillboardMode.None;
		enterRings.Add( new EnterRing { Go = go, Sp = sp, Start = Math.Clamp( effect - 10, 0, 1337 ) } );
	}

	void EnterRingsTick()
	{
		for ( int i = enterRings.Count - 1; i >= 0; i-- )
		{
			var r = enterRings[i];
			r.T += Time.Delta;
			if ( r.T >= 1f || !r.Go.IsValid() ) { if ( r.Go.IsValid() ) r.Go.Destroy(); enterRings.RemoveAt( i ); continue; }
			// EFFECT:Think: Size = 20 * t^0.2 + StartSize; the refract amount is sin(t pi) * 0.1, here the ring's opacity
			r.Sp.Size = new Vector2( 20f * MathF.Pow( r.T, 0.2f ) + r.Start ) * 1.2f;
			r.Sp.Color = new Color( 1, 1, 1, MathF.Sin( r.T * MathF.PI ) * 0.8f );
		}
	}

	void HorizonTick()
	{
		EnterRingsTick();
		float t = Open ? sinceOpen : 0;
		float closeT = sinceClose;
		// opening: from the open sound to the establish; closing: the white fade then the 18 collapse frames
		const float closeLife = 3.3f;
		float collapseAt = closeLife * 0.5f;
		float collapseEnd = collapseAt + 18 / FrameRate + 0.05f;
		bool closing = !Open && closeT < collapseEnd;
		bool show = Open || closing;
		if ( !show )
		{
			HorizonHide();
			kawooshStarted = backStarted = idleStarted = false;
			KawooshTick();
			return;
		}
		if ( PartsText.Length > 0 )
		{
			// a device of the translated Lua draws all of it itself through GateClient: the event_horizon entity with its own material, the
			// eventhorizon_open / _stabilize / _collapse effects, the stargate_kawoosh(_movie) particles and the DynamicLight of event_horizon/cl_init.
			// The stand-in sprites below are only for a device without the Lua; here they would be drawn twice (the white border and the blocky smoke).
			HorizonHide();
			if ( Open && t >= OpenDelay && !idleStarted )
			{
				idleStarted = true;
				if ( !Inbound ) CapScreenFx.Shake( WorldPosition, 2f, 2.5f, 3f, 1000f );
			}
			return;
		}
		HorizonEnsure();
		float hr = Radius * 0.875f;                    // the horizon model's radius
		bool nn = Class == "stargate_infinity";        // EventHorizonData.NNFix
		float delay = OpenDelay, openTime = OpenTime;
		float lifeOpen = delay + 0.2f;
		float now = Time.Now;

		ehGo.Enabled = true; lightGo.Enabled = true;
		float full = hr * 2;

		// ---- main horizon disc ----
		float mainAlpha = 0; bool collapseFrames = false;
		if ( Open )
		{
			if ( t >= delay ) mainAlpha = 1;
		}
		else
		{
			// eventhorizon_collapse: mul = sin(pi*t/life); the horizon fades into the white overlay, then the frames play
			float mul = MathF.Sin( MathF.PI * closeT / closeLife );
			if ( closeT < collapseAt && mul > 0 ) mainAlpha = MathF.Pow( 1 - MathF.Pow( mul, 10 ), 0.4f );
			collapseFrames = closeT >= collapseAt;
		}
		if ( horizonFrames != null && horizonFrames[0] != null ) ehSp.Sprite = horizonFrames[(int)(now * 15f) % 46];
		ehSp.Size = new Vector2( full );
		ehSp.Color = new Color( 1, 1, 1, mainAlpha );
		// the second side is dimmer (alpha clamped to 150 seen from behind)
		var cam = Scene.Camera;
		if ( cam != null && mainAlpha > 0 && Vector3.Dot( cam.WorldPosition - WorldPosition, WorldRotation.Forward ) < 0 )
			ehSp.Color = new Color( 1, 1, 1, mainAlpha * 150f / 255f );
		// the event_horizon entity of the Lua draws the horizon itself when the device has one (GateClientSystem): the generated disc is only for devices without it
		ehGo.Enabled = mainAlpha > 0 && !RealHorizon;

		// ---- eventhorizon_open: reversed eh_closing frames, then the establish overlay ----
		float effDelay = nn ? 0.76f : 0.16f, ovDelay = nn ? 1.26f : 0.5f;
		bool oq = false;
		if ( Open && t < lifeOpen )
		{
			int frame = (int)MathF.Floor( (t - effDelay) * FrameRate );
			int frm = 17 - frame;
			if ( frame <= 17 && frm >= 0 && frm <= 17 && Closing( frm ) is { } cs )
			{
				closeSp.Sprite = cs; closeSp.Size = new Vector2( hr * 1.4f ); closeSp.Color = Color.White; oq = true;
			}
		}
		else if ( !Open && collapseFrames )
		{
			// eventhorizon_collapse: frames 0..17 forward from the moment the white fade peaks
			int frame = (int)MathF.Floor( (closeT - collapseAt) * FrameRate );
			if ( frame >= 0 && frame <= 17 && Closing( frame ) is { } cs )
			{
				if ( !collapseSeeded ) { collapseSeeded = true; closeAngle = Rand( -20f, 20f ); }
				closeSp.Sprite = cs; closeSp.Size = new Vector2( hr * 1.4f ); closeSp.Color = Color.White; oq = true;
			}
		}
		else if ( Open ) collapseSeeded = false;
		if ( oq && closeAngle != 0 ) closeGo.LocalRotation = Rotation.FromAxis( Vector3.Forward, closeAngle );
		closeGo.Enabled = oq;
		// the establish overlay of the open effect (alpha 0..130 over the last part of the delay)
		bool ov = false;
		if ( Open && t > ovDelay && t < lifeOpen && establishSprite != null )
		{
			float mul = Math.Clamp( (t - ovDelay) / (lifeOpen - ovDelay), 0, 1 );
			openFxSp.Sprite = establishSprite; openFxSp.Size = new Vector2( full ); openFxSp.Color = new Color( 1, 1, 1, mul * 130f / 255f ); ov = true;
		}
		openFxGo.Enabled = ov;
		// eventhorizon_stabilize: two additive overlays for OpenTime, fading in the last 0.7 s; scrolled texture shown as a slow turn
		bool stab = false;
		if ( Open && t >= delay && t < delay + openTime && establishSprite != null )
		{
			float st = t - delay, fade = MathF.Min( 0.7f, openTime );
			float mul = st > openTime - fade ? 1 - Math.Clamp( (st - (openTime - fade)) / fade, 0, 1 ) : 1;
			var col = new Color( 1, 1, 1, mul * 130f / 255f );
			stab1Sp.Sprite = establishSprite; stab1Sp.Size = new Vector2( full ); stab1Sp.Color = col;
			stab2Sp.Sprite = establishSprite; stab2Sp.Size = new Vector2( full ); stab2Sp.Color = col;
			stab1Go.LocalRotation = Rotation.FromAxis( Vector3.Forward, st * 36f );
			stab2Go.LocalRotation = Rotation.FromAxis( Vector3.Forward, -st * 36f );
			stab = true;
		}
		stab1Go.Enabled = stab; stab2Go.Enabled = stab;

		// ---- the white fade of the collapse over the horizon ----
		if ( !Open && closeT < collapseAt && establishSprite != null )
		{
			float mul = MathF.Max( 0, MathF.Sin( MathF.PI * closeT / closeLife ) );
			float a = Math.Clamp( MathF.Pow( mul, 10 ), 0, 1 );
			openFxSp.Sprite = establishSprite; openFxSp.Size = new Vector2( full );
			openFxSp.Color = new Color( 185 / 255f, 185 / 255f, 205 / 255f, a );
			openFxGo.Enabled = a > 0.004f;
		}

		// ---- idle loop, kawoosh, light ----
		if ( Open && t >= delay && !idleStarted )
		{
			idleStarted = true;
			// the idle loop is the CreateSound(e, Sounds.Idle) of the translated event_horizon (CapFx "loop:")
			if ( !Inbound ) CapScreenFx.Shake( WorldPosition, 2f, 2.5f, 3f, 1000f );
		}
		bool lit = Open ? t >= delay : closeT < 2f;
		lightFade = lit ? Math.Clamp( lightFade + Time.Delta * 10f, 0, 1 ) : Math.Clamp( lightFade - Time.Delta * 1.2f, 0, 1 );
		// DynamicLight with random colour per frame: r 20..40, g 60..80, b 150..230
		ehLight.LightColor = new Color( Rand( 20, 40 ) / 255f, Rand( 60, 80 ) / 255f, Rand( 150, 230 ) / 255f ) * (lightFade * 1.4f);
		lightGo.Enabled = lightFade > 0.01f;

		if ( Open && t >= delay && t < delay + 0.5f && !kawooshStarted && !Inbound )
		{
			kawooshStarted = true;
			StartKawoosh( 1 );
		}
		if ( Open && !backStarted && !Inbound && KawooshKind == "movie" && t >= delay + 2.0f ) { backStarted = true; StartKawoosh( -1 ); }
		KawooshTick();
	}

	void HorizonHide()
	{
		if ( ehGo != null ) { ehGo.Enabled = false; closeGo.Enabled = false; openFxGo.Enabled = false; stab1Go.Enabled = false; stab2Go.Enabled = false; lightGo.Enabled = false; }
	}

	void HorizonDestroy()
	{
		foreach ( var g in new[] { ehGo, closeGo, openFxGo, stab1Go, stab2Go, lightGo } ) if ( g.IsValid() ) g.Destroy();
		foreach ( var k in kawooshes ) foreach ( var p in k.Parts ) if ( p.Go.IsValid() ) p.Go.Destroy();
		kawooshes.Clear();
	}

	// ---- kawoosh (effects/stargate_kawoosh, stargate_kawoosh_movie) ----

	readonly record struct KData( float Time, float Size, float Grow, float Length, int Density, float Radius, float DieAdj );

	static KData KawooshData( string kind, bool back ) => back ? new( 2.4f, 4, 3, 100, 200, 55, -0.05f ) : kind switch
	{
		"movie" => new( 2.1f, 4, 3.5f, 350, 500, 55, 0.05f ),
		"supergate" => new( 4.6f, 35, 4, 3600, 1800, 1600, 0.05f ),
		"orlin" => new( 1.6f, 2, 3.5f, 200, 500, 18, 0.05f ),
		_ => new( 1.6f, 4, 3.5f, 500, 500, 55, 0.05f ),
	};

	sealed class Particle
	{
		public GameObject Go;
		public SpriteRenderer Sp;
		public Vector3 Origin;      // gate local start (y, z plane plus the cone offset), Source units
		public float V0, SizeA, SizeB;
	}

	readonly List<(float Start, KData Data, Transform Frame, List<Particle> Parts)> kawooshes = new();

	void StartKawoosh( int dir )
	{
		var d = KawooshData( KawooshKind, dir < 0 );
		int n = Math.Min( d.Density + 1, 1900 );
		var parts = new List<Particle>( n );
		var frame = SboxConvert.Unscaled( GameObject );
		var sprite = (Class == "stargate_universe" ? smokeUniSprite : smokeSprite) ?? Sprite.FromTexture( Glow() );
		var col = Class == "stargate_universe" ? new Color( 209 / 255f, 218 / 255f, 234 / 255f, 1 ) : new Color( 180 / 255f, 225 / 255f, 1, 1 );
		// each particle: radius*(sin, cos) in the gate plane, the end of the vortex comes to a point (the cone), grows and fades
		float startSize = d.Size * MathF.Pow( d.Grow, 1.5f );
		for ( int i = 0; i < n; i++ )
		{
			var go = new GameObject( true, "kawoosh" ) { Flags = GameObjectFlags.NotSaved };
			var sp = go.AddComponent<SpriteRenderer>();
			sp.Lighting = false; sp.Shadows = false; sp.IsSorted = true; sp.Billboard = SpriteRenderer.BillboardMode.Always;
			sp.Sprite = sprite; sp.Color = col;
			float D = (float)i / d.Density;
			float ang = Rand( 0, MathF.PI * 2 ), rad = Rand( 0, d.Radius );
			parts.Add( new Particle
			{
				Go = go, Sp = sp,
				Origin = new Vector3( dir * i * (d.Radius - rad) / d.Density, rad * MathF.Sin( ang ), rad * MathF.Cos( ang ) ),
				V0 = d.Length * D * dir, SizeA = startSize, SizeB = d.Size * (D * (MathF.Pow( d.Grow, 2.2f ) - 1) + 1),
			} );
		}
		kawooshes.Add( (Time.Now, d, frame, parts) );
	}

	void KawooshTick()
	{
		for ( int k = kawooshes.Count - 1; k >= 0; k-- )
		{
			var (start, d, frame, parts) = kawooshes[k];
			float age = Time.Now - start, life = d.Time + d.DieAdj;
			if ( age >= life )
			{
				foreach ( var p in parts ) if ( p.Go.IsValid() ) p.Go.Destroy();
				kawooshes.RemoveAt( k );
				continue;
			}
			float f = age / life;
			float T = d.Time;
			foreach ( var p in parts )
			{
				// velocity v0, gravity -v0*2/T: x = v0*(age - age^2/T), back at the gate after T
				float x = p.V0 * (age - age * age / T);
				p.Go.WorldPosition = frame.PointToWorld( p.Origin + Vector3.Forward * x );
				p.Sp.Size = new Vector2( p.SizeA + (p.SizeB - p.SizeA) * f );
				p.Sp.Color = p.Sp.Color.WithAlpha( 1 - f );
			}
		}
	}
}
