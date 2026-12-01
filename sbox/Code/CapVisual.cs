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
	/// <summary>GateHost.Snapshot: one PartState line per scripted entity of the device (the root first) and the roll of its func_rotating entities.</summary>
	[Sync] public string PartsText { get; set; } = "";
	[Sync] public string RollsText { get; set; } = "";
	/// <summary>Set by GateClientSystem: the device shows the event_horizon entity of the Lua (the generated disc is not drawn then).</summary>
	internal bool RealHorizon;
	internal string AppliedParts = "";
	internal int RootId;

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
		Dialling = d.Dialling ?? "";
		Entered = d.DialString ?? "";
		DhdLit = d.DhdLit ?? ""; DhdFlags = d.DhdFlags;
		HostFx( d );
		// the scripted entities of the device (GateHost.PartsOf) as the clients rebuild them (GateClient)
		( PartsText, RollsText ) = Wire.Cap.Stargate.GateHost.For( d.World ).Snapshot( d );
		if ( d.Kind == CapKind.Gate && Wire.Cap.Stargate.GateHost.For( d.World ).GateOf( d ) is { } g )
		{
			// ENT.EventHorizonData of the translated gate (shared.lua) and the BoundingRadius the horizon is sized by
			Radius = (float)g.BoundingRadius(); OpenDelay = (float)g.EventHorizonData.OpeningDelay; OpenTime = (float)g.EventHorizonData.OpenTime; KawooshKind = g.EventHorizonData.Kawoosh ?? "sg1";
			GateInfo = GateInfoLine( d, g ); GateBlockedFlag = d.BlockedGate;
		}
	}

	/// <summary>The members HUDPaint ShowAddressAndGroupAndName (cl_init of stargate_base) reads off the aimed gate, tab separated; the client builds the text (StargateBaseCl.AddressMessage) in its language.</summary>
	static string GateInfoLine( CapEntityDevice d, Wire.Cap.Stargate.StargateBase g )
		=> string.Join( "\t", g.IsGroupStargate ? "1" : "0", g.GetNWBool( "SG_GROUP_SYSTEM" ) ? "1" : "0", g.GetClass(), g.GetGateAddress(), g.GetGateGroup(), g.GetGateName(), g.GetGalaxy() ? "1" : "0" );

	// ---- every machine: sounds and visuals from the changes ----

	bool seeded, wasActive, wasOpen, wasBusy;
	int lastChevron;
	string lastEntered = "";
	bool everOpened;
	SoundHandle loop, rollLoop;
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
			wasActive = Active; wasOpen = Open; wasBusy = Busy; lastChevron = Chevron; lastEntered = Entered;
			if ( Open ) sinceOpen = 999;
		}
		switch ( Kind )
		{
			case nameof( CapKind.Gate ): GateTick(); break;
			case nameof( CapKind.Rings ): RingsTick(); break;
			case nameof( CapKind.RingPanel ): PanelTick(); break;
		}
		ExtraPartsTick();
		FxTick();
		if ( Kind != nameof( CapKind.Gate ) ) return;
		HorizonTick();
	}

	bool RingClass => Class is "stargate_sg1" or "stargate_infinity" or "stargate_movie";

	void GateTick()
	{
		// the sounds of the gate (roll, open, close, fail) are the EmitSound / CreateSound calls of the translated stargate and event_horizon (CapFx "snd:" / "loop:")
		lastChevron = Chevron;
		if ( Open && !wasOpen )
		{
			sinceOpen = 0;
			everOpened = true;
			idleStarted = false; kawooshStarted = false; backStarted = false;
		}
		else if ( !Open && wasOpen )
		{
			sinceClose = 0;
			collapseSeeded = false;
		}
		wasActive = Active; wasOpen = Open;
	}

	void RingsTick() => RingsFx();

	// ---- props of the classes that are not translated yet (turrets, staff weapon, railgun) ----

	bool extraMade;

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

	// ---- event horizon ----

	static Texture glow;

	/// <summary>A soft disc: bright core, blue body, ripples, a fading rim (the "puddle" look of the SG1 horizon).</summary>
	internal static Texture Glow()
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
	}
}
