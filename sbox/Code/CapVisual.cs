using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Cap.Stargate;
using Wire.Entities;

namespace Wire.Sbox;

/// <summary>
/// What a player sees and hears of a CAP device. The host copies the simulated state (stargate, DHD, iris, rings) into synced fields;
/// every machine reacts to the changes: chevron / lock / open / close / fail sounds, the event horizon disc with its kawoosh burst
/// and light, the iris disc, the DHD button sound. The horizon is a sprite from a generated texture (the originals are zup's
/// event_horizon model with a refraction material, not available in S&amp;box).
/// </summary>
public sealed partial class CapVisual : Component
{
	[Sync] public string Kind { get; set; } = "";
	[Sync] public string Class { get; set; } = "";
	[Sync] public bool Active { get; set; }
	[Sync] public bool Open { get; set; }
	[Sync] public bool Inbound { get; set; }
	[Sync] public bool IrisOn { get; set; }
	[Sync] public bool Busy { get; set; }
	[Sync] public int Chevron { get; set; }
	[Sync] public string Dialling { get; set; } = "";
	[Sync] public string Entered { get; set; } = "";
	[Sync] public float Radius { get; set; } = 150;
	[Sync] public float OpenDelay { get; set; } = 1.5f;
	[Sync] public float OpenTime { get; set; } = 2.2f;
	[Sync] public string KawooshKind { get; set; } = "sg1";

	DeviceEntity DeviceComp => GetComponent<DeviceEntity>();

	// ---- host: copy the simulation into the synced fields ----

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || DeviceComp?.Device is not CapEntityDevice d ) return;
		Kind = d.Kind.ToString();
		Class = d.ClassName;
		Active = d.ActiveFlag;
		Open = d.OpenFlag;
		Inbound = d.InboundFlag;
		IrisOn = d.IrisOn;
		Busy = d.Busy;
		Chevron = d.Chevron;
		ChevMask = d.ChevMask; ChevTotal = d.ChevTotal; RingAng = (float)d.RingAngle; RingSpd = (float)d.RingSpeed;
		Dialling = d.Dialling ?? "";
		Entered = d.DialString ?? "";
		HostFx( d );
		if ( d.Kind == CapKind.Gate && Wire.Cap.Stargate.StargateHost.For( d.World ).GateOf( d ) is { } g ) { Radius = (float)g.Radius; OpenDelay = (float)g.Data.OpeningDelay; OpenTime = (float)g.Data.OpenTime; KawooshKind = g.Data.Kawoosh; }
	}

	/// <summary>The DHD panel's button (the host runs it): the ASCII code of the glyph, 13 is the red dial button.</summary>
	[Rpc.Host]
	public void PressButton( int code )
	{
		if ( DeviceComp?.Device is not CapEntityDevice { Kind: CapKind.Dhd } d ) return;
		Wire.Cap.Stargate.StargateHost.For( d.World ).Press( d, code );
	}

	/// <summary>The dial menu's DIAL: the host dials the address on this DHD's gate.</summary>
	[Rpc.Host]
	public void DialFromMenu( string address )
	{
		if ( DeviceComp?.Device is not CapEntityDevice { Kind: CapKind.Dhd } d ) return;
		Wire.Cap.Stargate.StargateHost.For( d.World ).DialFromPanel( d, address );
	}

	/// <summary>Use on a DHD: the central button. With nothing entered and an idle gate it opens the dial menu (this machine only).</summary>
	public bool OpenMenuIfIdle()
	{
		if ( Kind != nameof( CapKind.Dhd ) || Active || Open || Entered.Length > 0 ) return false;
		DhdDialPanel.Open( this );
		return true;
	}

	// ---- every machine: sounds and visuals from the changes ----

	bool seeded, wasActive, wasOpen, wasIris, wasBusy;
	int lastChevron;
	string lastEntered = "";
	bool everOpened;
	SoundHandle loop, rollLoop;
	GameObject iris;
	SpriteRenderer irisSprite;
	TimeSince sinceOpen = 999, sinceClose = 999;

	void Snd( string path, float vol = 1f, float pitch = 1f ) => CapSound.Play( path, WorldPosition, vol, pitch );

	protected override void OnUpdate()
	{
		if ( Kind.Length == 0 ) return;
		if ( !seeded )
		{
			// A device that appears already open (late join, reload): show it without the transition sounds.
			seeded = true;
			wasActive = Active; wasOpen = Open; wasIris = IrisOn; wasBusy = Busy; lastChevron = Chevron; lastEntered = Entered;
			if ( Open ) sinceOpen = 999;
		}
		switch ( Kind )
		{
			case nameof( CapKind.Gate ): GateTick(); break;
			case nameof( CapKind.Dhd ): DhdTick(); break;
			case nameof( CapKind.Iris ): IrisTick( Active ); break;
			case nameof( CapKind.Rings ): RingsTick(); break;
		}
		if ( Kind == nameof( CapKind.Dhd ) ) DhdPartsTick();
		ExtraPartsTick();
		FxTick();
		if ( Kind != nameof( CapKind.Gate ) ) return;
		PartsTick();
		HorizonTick();
		IrisDiscTick();
	}

	bool RingClass => Class is "stargate_sg1" or "stargate_infinity" or "stargate_movie";

	void GateTick()
	{
		// the ring of sg1 / infinity / movie rolls with Sounds.Slow (sg_ring event); the other classes keep the generic roll
		if ( Active && !wasActive && !Inbound ) { everOpened = false; if ( !RingClass ) Snd( "stargate/gate_roll.mp3" ); }
		lastChevron = Chevron;
		if ( Open && !wasOpen )
		{
			Snd( "stargate/gate_open.mp3" );
			sinceOpen = 0;
			everOpened = true;
			idleStarted = false; kawooshStarted = false; backStarted = false;
		}
		else if ( !Open && wasOpen )
		{
			Snd( "stargate/gate_close.mp3" );
			sinceClose = 0;
			collapseSeeded = false;
			loop?.Stop( 0.3f );
			loop = null;
		}
		if ( !Active && wasActive && !wasOpen && !everOpened && !Open ) Snd( RingClass ? "stargate/dial_fail_sg1.mp3" : "stargate/dial_fail.mp3" );
		if ( IrisOn != wasIris ) { Snd( IrisOn ? "stargate/iris_close.mp3" : "stargate/iris_open.mp3" ); }
		wasActive = Active; wasOpen = Open; wasIris = IrisOn;
	}

	void DhdTick()
	{
		if ( Entered != lastEntered )
		{
			if ( Entered.Length > lastEntered.Length ) Snd( "stargate/dhd/sg1/press.mp3" );
			lastEntered = Entered;
		}
		if ( Open && !wasOpen ) Snd( "stargate/sg1/lock_dhd.mp3", 0.7f );
		wasOpen = Open;
	}

	void IrisTick( bool on )
	{
		if ( on != wasIris ) { Snd( on ? "stargate/iris_close.mp3" : "stargate/iris_open.mp3" ); wasIris = on; }
	}

	void RingsTick() => RingsFx();

	// ---- gate parts: the Lua gate is the base plus a rotating ring and nine chevron props (AddRing / AddChevron) ----

	static readonly Dictionary<string, (string Ring, string Chev)> GateParts = new()
	{
		["stargate_sg1"] = ("models/madman07/stargate/ring_sg1.mdl", "models/madman07/stargate/chevron.mdl"),
		["stargate_infinity"] = ("models/madman07/stargate/ring_sg1.mdl", "models/madman07/stargate/chevron.mdl"),
		["stargate_movie"] = ("models/madman07/stargate/ring_sg1.mdl", "models/madman07/stargate/chevron.mdl"),
		["stargate_atlantis"] = (null, "models/madman07/stargate/chevron.mdl"),
		["stargate_tollan"] = (null, "models/alexalx/stargate_cebt/sgtchev.mdl"),
	};

	bool partsMade;
	readonly GameObject[] chevParts = new GameObject[9];
	GameObject ringPart;
	float ringAngle;
	Vector3 ringAxis = Vector3.Forward;

	GameObject MakePart( string name, string source, Rotation rot )
	{
		var path = Wire.Menu.AssetManifest.Resolve( source );
		var mdl = path != null ? Model.Load( path ) : null;
		if ( mdl == null || mdl.IsError ) return null;
		var go = new GameObject( true, name ) { Parent = GameObject };
		go.LocalPosition = Vector3.Zero;
		go.LocalRotation = rot;
		go.LocalScale = 1;
		go.AddComponent<ModelRenderer>().Model = mdl;
		return go;
	}

	bool dhdPartsMade, extraMade;

	/// <summary>The props a class adds besides its base (turret barrels, weapon sockets, glyph rings): only when the base is the converted model.</summary>
	void ExtraPartsTick()
	{
		if ( extraMade || Class.Length == 0 ) return;
		extraMade = true;
		if ( GetComponent<ModelRenderer>()?.Model is not { IsError: false } bm || !bm.ResourcePath.Contains( "gmod/models" ) ) return;
		foreach ( var p in CapParts.Extra( Class ) )
		{
			var go = MakePart( "part", p.Model, p.Rot );
			if ( go != null ) go.LocalPosition = p.Pos;
		}
	}

	/// <summary>The DHD's button props (SpawnChevron: one prop_dynamic per model at the DHD's own origin and angles).</summary>
	void DhdPartsTick()
	{
		if ( dhdPartsMade || Class.Length == 0 ) return;
		dhdPartsMade = true;
		var n = 0;
		foreach ( var m in CapParts.DhdButtons( Class ) )
			if ( MakePart( "button " + ++n, m, Rotation.Identity ) is null ) { }
	}

	void PartsTick()
	{
		if ( !partsMade && Class.Length > 0 )
		{
			partsMade = true;
			// Only when the base is the converted model (a dev-shape stand-in scales by itself and has no places for the parts).
			if ( GateParts.TryGetValue( Class, out var parts ) && GetComponent<ModelRenderer>()?.Model is { IsError: false } bm && bm.ResourcePath.Contains( "stargate" ) )
			{
				// The gate axis is the thin axis of the base model (the Lua rolls about the entity's forward; whatever axis the model
				// import gives the ring plane, the parts turn about the axis perpendicular to it).
				var sz = bm.Bounds.Size;
				ringAxis = sz.x <= sz.y && sz.x <= sz.z ? Vector3.Forward : sz.y <= sz.z ? Vector3.Left : Vector3.Up;
				if ( parts.Ring != null ) ringPart = MakePart( "ring", parts.Ring, Rotation.Identity );
				// chevron i sits at -i*40 degrees around the gate axis (Lua: ang - Angle(Up * i * 40))
				for ( int i = 1; i <= 9; i++ ) chevParts[i - 1] = MakePart( "chevron " + i, parts.Chev, Rotation.FromAxis( ringAxis, -i * 40 ) );
			}
		}
		RingChevronAnim();
	}

	// ---- event horizon ----

	static Texture glow;

	/// <summary>A soft disc: bright core, blue body, ripples, a fading rim (the "puddle" look of the SG1 horizon).</summary>
	static Texture Glow()
	{
		if ( glow != null ) return glow;
		const int n = 128;
		var data = new byte[n * n * 4];
		for ( int y = 0; y < n; y++ )
			for ( int x = 0; x < n; x++ )
			{
				float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
				float r = MathF.Sqrt( dx * dx + dy * dy );
				float edge = Math.Clamp( (1 - r) / 0.12f, 0, 1 );
				float ripple = 0.5f + 0.5f * MathF.Cos( r * 38f );
				float core = MathF.Exp( -r * r * 3.5f );
				float rr = 0.25f + 0.55f * core + 0.10f * ripple, gg = 0.55f + 0.40f * core + 0.15f * ripple, bb = 0.95f + 0.05f * core;
				float a = edge * (0.55f + 0.35f * core);
				int i = (y * n + x) * 4;
				data[i] = (byte)(Math.Clamp( rr, 0, 1 ) * 255); data[i + 1] = (byte)(Math.Clamp( gg, 0, 1 ) * 255); data[i + 2] = (byte)(Math.Clamp( bb, 0, 1 ) * 255); data[i + 3] = (byte)(a * 255);
			}
		glow = Texture.Create( n, n ).WithData( data ).WithMips().Finish();
		return glow;
	}

	SpriteRenderer MakeSprite( ref GameObject go, string name, Color tint, bool additive, bool billboard )
	{
		go = new GameObject( true, name ) { Parent = GameObject };
		go.LocalPosition = Vector3.Zero;
		go.LocalScale = 1;
		var sp = go.AddComponent<SpriteRenderer>();
		sp.Sprite = Sprite.FromTexture( Glow() );
		sp.Color = tint;
		sp.Additive = additive;
		sp.Lighting = false;
		sp.Shadows = false;
		sp.Billboard = billboard ? SpriteRenderer.BillboardMode.Always : SpriteRenderer.BillboardMode.None;
		sp.IsSorted = true;
		return sp;
	}

	void IrisDiscTick()
	{
		float full = Radius * 1.75f;     // sprite size across: the horizon fills the inner ring
		if ( IrisOn && iris == null )
		{
			irisSprite = MakeSprite( ref iris, "iris", new Color( 0.45f, 0.47f, 0.5f, 1f ), false, false );
			iris.LocalPosition = Vector3.Forward * (0.5f / Math.Max( 0.0001f, WorldScale.x ));
		}
		if ( iris != null )
		{
			iris.Enabled = IrisOn;
			irisSprite.Size = new Vector2( full * 1.02f );
		}
	}

	protected override void OnDisabled()
	{
		loop?.Stop( 0.1f );
		loop = null;
	}

	protected override void OnDestroy()
	{
		FxDestroy();
		loop?.Stop( 0.1f );
		HorizonDestroy();
		if ( iris.IsValid() ) iris.Destroy();
	}
}
