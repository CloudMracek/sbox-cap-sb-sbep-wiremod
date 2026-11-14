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
	[Sync] public string DhdLit { get; set; } = "";
	[Sync] public int DhdFlags { get; set; }
	[Sync] public float Radius { get; set; } = 150;
	[Sync] public float OpenDelay { get; set; } = 1.5f;
	[Sync] public float OpenTime { get; set; } = 2.2f;
	[Sync] public string KawooshKind { get; set; } = "sg1";
	/// <summary>The line of the stargate info HUD (HUDPaint ShowAddressAndGroupAndName): empty when the gate has no address; blocked gates draw it red.</summary>
	[Sync] public string GateInfo { get; set; } = "";
	[Sync] public bool GateBlockedFlag { get; set; }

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
		DhdLit = d.DhdLit ?? ""; DhdFlags = d.DhdFlags;
		HostFx( d );
		if ( d.Kind == CapKind.Gate && Wire.Cap.Stargate.GateHost.For( d.World ).GateOf( d ) is { } g )
		{
			// ENT.EventHorizonData of the translated gate (shared.lua) and the BoundingRadius the horizon is sized by
			Radius = (float)g.BoundingRadius(); OpenDelay = (float)g.EventHorizonData.OpeningDelay; OpenTime = (float)g.EventHorizonData.OpenTime; KawooshKind = g.EventHorizonData.Kawoosh ?? "sg1";
			GateInfo = GateInfoLine( d, g ); GateBlockedFlag = d.BlockedGate;
		}
	}

	/// <summary>HUDPaint ShowAddressAndGroupAndName (cl_init of stargate_base) for the gate that is aimed at.</summary>
	static string GateInfoLine( CapEntityDevice d, Wire.Cap.Stargate.StargateBase g )
	{
		var address = g.GetGateAddress(); var group = g.GetGateGroup(); var name = g.GetGateName();
		bool isGroup = g.IsGroupStargate, sgu = g.GetClass() == "stargate_universe";
		if ( isGroup && g.GetNWBool( "SG_GROUP_SYSTEM" ) )
		{
			if ( address == "" || group == "" ) return "";
			return $"Address: {address} - {(sgu ? "Type" : "Group")}: {group} - Name: {(name == "" ? "N/A" : name)}";
		}
		if ( address == "" ) return "";
		if ( isGroup && !sgu ) return $"Address: {address} - Name: {(name == "" ? "N/A" : name)} - Is Galaxy: {(g.GetGalaxy() ? "Yes" : "No")}";
		return $"Address: {address} - Name: {(name == "" ? "N/A" : name)}";
	}

	/// <summary>The player of the machine that sent the RPC, as the shim's player.</summary>
	static IGamePlayer CallerPlayer( CapEntityDevice d )
		=> ( (SboxGameWorld)d.World.Game! ).Wrap( Player.FindForConnection( Rpc.Caller )?.GameObject ) as IGamePlayer;

	/// <summary>The dial menu's DIAL: the host dials the listed address on this DHD's gate (DHD-like fast dial when checked, else the slow dialling computer).</summary>
	[Rpc.Host]
	public void DialFromMenu( string address, bool fast )
	{
		if ( DeviceComp?.Device is not CapEntityDevice { Kind: CapKind.Dhd } d ) return;
		Wire.Cap.Stargate.GateHost.For( d.World ).DialFromPanel( d, CallerPlayer( d ), DhdMenu.DialString( address ), fast );
	}

	/// <summary>The menu's abort button: stops the dialling or closes the gate.</summary>
	[Rpc.Host]
	public void AbortFromMenu()
	{
		if ( DeviceComp?.Device is not CapEntityDevice { Kind: CapKind.Dhd } d ) return;
		Wire.Cap.Stargate.GateHost.For( d.World ).AbortFromDhd( d, CallerPlayer( d ) );
	}

	/// <summary>The address book of the DHD's gate (the host knows every gate); the answer goes to the asking machine only.</summary>
	[Rpc.Host]
	public void RequestMenuRows( string search )
	{
		if ( DeviceComp?.Device is not CapEntityDevice { Kind: CapKind.Dhd } d || Rpc.Caller is not { } caller ) return;
		var rows = Wire.Cap.Stargate.GateHost.For( d.World ).MenuRows( d, search );
		var text = string.Join( "\n", rows.Select( r => string.Join( "\t", r.Glyphs, r.Address, r.Group, r.Name, r.Blocked ? "1" : "0" ) ) );
		using ( Rpc.FilterInclude( caller ) ) MenuRowsRpc( text, GroupSystem, (DhdFlags & 256) != 0 );
	}

	public event Action<List<DhdMenuRow>, bool, bool> MenuRows;

	[Rpc.Broadcast]
	void MenuRowsRpc( string text, bool groupSystem, bool local )
	{
		var rows = new List<DhdMenuRow>();
		foreach ( var line in text.Split( '\n', StringSplitOptions.RemoveEmptyEntries ) )
		{
			var p = line.Split( '\t' );
			if ( p.Length >= 5 ) rows.Add( new DhdMenuRow( p[0], p[1], p[2], p[3], p[4] == "1" ) );
		}
		MenuRows?.Invoke( rows, groupSystem, local );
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
		if ( Kind == "Gate" && GateInfo.Length > 0 ) GateInfoHud.Ensure();
		if ( !seeded )
		{
			// A device that appears already open (late join, reload): show it without the transition sounds.
			seeded = true;
			wasActive = Active; wasOpen = Open; wasIris = Kind == nameof( CapKind.Iris ) ? Active : IrisOn; wasBusy = Busy; lastChevron = Chevron; lastEntered = Entered;
			if ( Open ) sinceOpen = 999;
		}
		switch ( Kind )
		{
			case nameof( CapKind.Gate ): GateTick(); break;
			case nameof( CapKind.Dhd ): DhdTick(); break;
			case nameof( CapKind.Iris ): IrisTick( Active ); break;
			case nameof( CapKind.Rings ): RingsTick(); break;
			case nameof( CapKind.RingPanel ): PanelTick(); break;
		}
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

	// ---- stargate_iris / goauld_iris: sounds of modules/iris.lua and modules/shield.lua ----
	SoundHandle irisIdle;
	TimeSince sinceIrisClose = 999;
	float irisHideAt = -1;
	ModelRenderer[] irisMeshes;

	bool IrisShield => Class == "goauld_iris";

	string IrisSnd( string kind ) => IrisShield
		? kind switch { "open" => "stargate/iris_atlantis_open.mp3", "close" => "stargate/iris_atlantis_close.mp3", "hit" => "stargate/iris_atlantis_hit.mp3", _ => "stargate/iris_open_atlantis.mp3" }
		: kind switch { "open" => "stargate/iris_open.mp3", "close" => "stargate/iris_close.mp3", _ => "stargate/iris_hit.mp3" };

	void IrisTick( bool on )
	{
		irisMeshes ??= Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ).ToArray();
		if ( on != wasIris )
		{
			wasIris = on;
			if ( on )
			{
				// ANIM:Close: the model draws again, the close sound pitched 98..103 %
				CapSound.Play( IrisSnd( "close" ), WorldPosition, 1f, Rand( 0.98f, 1.03f ) );
				irisHideAt = -1;
				foreach ( var m in irisMeshes ) if ( m.IsValid() ) m.Enabled = true;
				sinceIrisClose = 0;
			}
			else
			{
				// ANIM:Open: the stargate_iris model hides after 3.6 s (animation), the shield at once; the shield idle loop fades out in 0.2 s
				CapSound.Play( IrisSnd( IrisShield ? "energy" : "open" ), WorldPosition, 1f, Rand( 0.98f, 1.03f ) );
				irisHideAt = IrisShield ? Time.Now : Time.Now + 3.6f;
				irisIdle?.Stop( 0.2f ); irisIdle = null;
			}
		}
		if ( irisHideAt >= 0 && Time.Now >= irisHideAt )
		{
			irisHideAt = -1;
			foreach ( var m in irisMeshes ) if ( m.IsValid() ) m.Enabled = false;
		}
		// shield: the idle loop starts 1.5 s after closing
		if ( on && IrisShield && irisIdle == null && sinceIrisClose > 1.5f && sinceIrisClose < 100f )
		{
			irisIdle = CapSound.Play( "stargate/iris_atlantis_loop.wav", WorldPosition, 1f, Rand( 0.98f, 1.03f ) );
		}
		if ( irisIdle.IsValid() ) irisIdle.Position = WorldPosition;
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
		irisIdle?.Stop( 0.1f );
		HorizonDestroy();
		if ( iris.IsValid() ) iris.Destroy();
	}
}
