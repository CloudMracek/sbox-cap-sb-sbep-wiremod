using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap.Rings;

/// <summary>What using a ring panel did.</summary>
public enum RingPanelUse { None, Pressed, Menu }

/// <summary>
/// The engine glue of the rings. The Lua entities (ring_base_*, ring_ring, energy_laser, ring_panel_*; src/Wire.Core/Cap/Rings/*) run on the
/// GMod shim (<see cref="GmodWorld"/>); this host stands each spawned ring_base_* / ring_panel_* device (<see cref="CapEntityDevice"/>) on one
/// scripted entity (<see cref="GmodWorld.Attach{T}"/>), feeds the engine into the shim (traces, touch, shields, players) and turns what the
/// translated code raises (sounds, effects, usermessages, wire outputs, networked strings) into wire outputs and <see cref="CapFxBus"/> effects.
/// It contains no ring logic.
/// </summary>
public sealed class RingsHost
{
	const string Key = "cap.rings.host";
	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, Entity> scripted = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();
	readonly Dictionary<Entity, int> teleported = new();
	readonly HashSet<CapEntityDevice> countedPair = new();
	double nextLaserPoll;
	/// <summary>Set while PanelUse runs: what the translated code did.</summary>
	RingPanelUse useResult = RingPanelUse.None;
	bool inUse;

	RingsHost( WireWorld w )
	{
		world = w;
		gw = RingClasses.Register( w );
		gw.OnEmitSound += OnEmitSound;
		gw.OnEffect += OnEffect;
		gw.OnUmsg += OnUmsg;
		gw.OnSetWire += OnSetWire;
		gw.OnNetworked += OnNetworked;
		gw.OnSequence += ( e, name ) => Raise( e, "seq:" + name );
		gw.OnAppearance += OnAppearance;
		gw.OnSoundPatch += OnSoundPatch;
		gw.OnBlastDamage += OnBlastDamage;
		// the engine side of the shim: the model radius touches, the iris of a gate
		gw.ModelRadius ??= e => e.Backing?.GetModelRadius();
		gw.IsBlocked ??= e => e.Backing != null && w.Game?.NodeOf( e.Backing ) is CapEntityDevice d && ((ICapDevice)d).IrisClosed ? true : null;
		gw.IsSinglePlayer ??= () => false;
		w.AddThinkHook( Key, Tick );
	}

	public static RingsHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (RingsHost)h;
		var host = new RingsHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d )
	{
		devices.Remove( d );
		if ( scripted.Remove( d, out var e ) )
		{
			owners.Remove( e );
			gw.Enter();
			if ( e.IsValid() ) e.Remove(); // ENT:OnRemove of the scripted entity
		}
	}

	/// <summary>The scripted entity (ring_base_* or ring_panel_*) standing on the device.</summary>
	public Entity? EntityOf( CapEntityDevice d ) { Sync(); return scripted.TryGetValue( d, out var e ) ? e : null; }
	public RingBase? BaseOf( CapEntityDevice d ) => EntityOf( d ) as RingBase;
	public RingPanel? PanelOf( CapEntityDevice d ) => EntityOf( d ) as RingPanel;
	public CapEntityDevice? OwnerOf( Entity e ) => owners.TryGetValue( e, out var d ) ? d : null;

	// ---- the calls of the devices and the client ----

	/// <summary>ENT:Dial(address) (the device input and the panel).</summary>
	public bool Dial( CapEntityDevice d, string address )
	{
		if ( BaseOf( d ) is not { } rb ) return false;
		gw.Enter();
		rb.Dial( address );
		Publish();
		return true;
	}

	/// <summary>ENT:TriggerInput of the base (Dial Closest, Set Range, UnUsable, Dial Address).</summary>
	public void WireInput( CapEntityDevice d, string name, object? value )
	{
		if ( BaseOf( d ) is not { } rb ) return;
		gw.Enter();
		WireLib.TriggerInput( rb, name, value ); // the wire layer sets the port's Value, then ENT:TriggerInput
		Publish();
		if ( name == "UnUsable" ) d.Refresh();
	}

	/// <summary>ENT:Use of a ring panel with the player aiming at <paramref name="button"/> (null: at nothing).</summary>
	public RingPanelUse PanelUse( CapEntityDevice panel, IGamePlayer? ply, string? button )
	{
		if ( PanelOf( panel ) is not { } p || ply == null ) return RingPanelUse.None;
		gw.Enter();
		var pl = gw.Wrap( ply );
		var pos = button != null && ParseButton( p, button ) is { } key ? p.LocalToWorld( p.ButtonPos[key] ) : p.GetPos() + new Vec3( 0, 0, 100000 );
		var old = gw.EyeTrace;
		// Player:GetEyeTrace() of the one using: the engine layer answers with the button the client picked
		gw.EyeTrace = who => who == pl ? new TraceRes { Hit = true, HitPos = pos, StartPos = pl.GetShootPos(), Entity = p } : null;
		useResult = RingPanelUse.None; inUse = true;
		try { p.Use( pl ); }
		finally { inUse = false; gw.EyeTrace = old; }
		Publish();
		return useResult;
	}

	/// <summary>The panel used by the nearest player.</summary>
	public RingPanelUse PanelUse( CapEntityDevice panel, string? button )
	{
		var ge = panel.GameEntity;
		if ( ge == null || !Live ) return RingPanelUse.None;
		var near = world.GameOrEmpty.GetAllPlayers().OrderBy( p => (p.GetPos() - ge.GetPos()).Length ).FirstOrDefault();
		return PanelUse( panel, near, button );
	}

	/// <summary>The dial window of the panel: the console command "doringsdial" with the typed address.</summary>
	public bool PanelDial( CapEntityDevice panel, IGamePlayer? ply, string address )
	{
		if ( PanelOf( panel ) is not { } p ) return false;
		ply ??= panel.GameEntity is { } ge ? world.GameOrEmpty.GetAllPlayers().OrderBy( x => (x.GetPos() - ge.GetPos()).Length ).FirstOrDefault() : null;
		if ( ply == null ) return false;
		gw.Enter();
		var pl = gw.Wrap( ply );
		pl["RingDialEnt"] = p;
		gw.RunConCommand( pl, "doringsdial", address );
		Publish();
		return true;
	}
	public bool PanelDial( CapEntityDevice panel, string address ) => PanelDial( panel, null, address );

	public void Flush() => Publish();

	static object? ParseButton( RingPanel p, string button )
	{
		foreach ( var k in p.ButtonPos.Keys ) if ( k.ToString() == button ) return k;
		return null;
	}

	// ---- the tick ----

	void Tick()
	{
		if ( !Live ) return;
		gw.Enter();
		AdoptScripted();
		Sync();
		PollLasers();
		Publish();
	}

	static readonly HashSet<string> Scripted = new() { "ring_base_ancient", "ring_base_goauld", "ring_base_ori", "ring_panel_ancient", "ring_panel_goauld", "ring_panel_ori" };

	/// <summary>A ring base or panel the gatespawner made with ents.Create: the engine stands a device on it (<see cref="ScriptedAdoption"/>), the Lua entity stays.</summary>
	void AdoptScripted()
	{
		foreach ( var (e, d) in ScriptedAdoption.Stand( world, gw, Scripted, owners.ContainsKey ) )
		{
			scripted[d] = e; owners[e] = d;
			if ( e is RingBase rb ) d.RingAddr = rb.Address ?? "";
		}
	}

	void Sync()
	{
		if ( !Live ) return;
		gw.Enter();
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in scripted.Keys.Where( d => !d.IsValid ).ToList() ) Untrack( d );
		foreach ( var d in devices.ToList() )
		{
			if ( scripted.ContainsKey( d ) || d.GameEntity is not { IsValid: true } ge ) continue;
			Entity? e = d.ClassName switch
			{
				"ring_base_ancient" => gw.Attach<RingBaseAncient>( d.ClassName, ge ),
				"ring_base_goauld" => gw.Attach<RingBaseGoauld>( d.ClassName, ge ),
				"ring_base_ori" => gw.Attach<RingBaseOri>( d.ClassName, ge ),
				"ring_panel_ancient" => gw.Attach<RingPanelAncient>( d.ClassName, ge ),
				"ring_panel_goauld" => gw.Attach<RingPanelGoauld>( d.ClassName, ge ),
				"ring_panel" => gw.Attach<RingPanelGoauld>( "ring_panel_goauld", ge ), // ring_panel.lua is the Base (Spawnable=false), only the three panels are registered
				"ring_panel_ori" => gw.Attach<RingPanelOri>( d.ClassName, ge ),
				_ => d.Kind == CapKind.Rings ? gw.Attach<RingBaseGoauld>( "ring_base_goauld", ge ) : null, // ring_base.lua is the Base: only the three ring_base_* are registered
			};
			if ( e == null ) continue;
			scripted[d] = e; owners[e] = d;
			e.Spawn();
			if ( e is RingBase rb && d.RingAddr.Length > 0 ) rb.SetRingAddress( d.RingAddr );
		}
		// the address the owner typed on the device goes through ENT:SetRingAddress (it refuses a taken one)
		foreach ( var (d, e) in scripted )
			if ( e is RingBase rb && d.RingAddr != (rb.Address ?? "") )
			{
				rb.SetRingAddress( d.RingAddr );
				if ( (rb.Address ?? "") != d.RingAddr ) d.RingAddr = rb.Address ?? "";
			}
	}

	void Publish()
	{
		foreach ( var (d, e) in scripted )
		{
			if ( e is not RingBase rb ) continue;
			d.Busy = rb.Busy;
			d.ActiveFlag = util.tobool( rb.GetWire( "Active", null, true ) );
			if ( d.HasPort( "Usable", true ) ) WireLib.TriggerOutput( d, "Usable", util.tobool( rb.GetWire( "Usable", null, true ) ) ? 1.0 : 0.0 );
			if ( d.HasPort( "Active", true ) ) WireLib.TriggerOutput( d, "Active", util.tobool( rb.GetWire( "Active", null, true ) ) ? 1.0 : 0.0 );
			if ( !rb.Busy ) d.Dialling = "";
		}
	}

	/// <summary>The beam of an energy_laser (the easter egg): the client draws it from the ring to its end.</summary>
	void PollLasers()
	{
		if ( world.CurTime < nextLaserPoll ) return;
		nextLaserPoll = world.CurTime + 0.1;
		foreach ( var l in ents.FindByClass( "energy_laser" ).OfType<EnergyLaser>() )
			if ( l.OwnerField is { } o && owners.TryGetValue( o, out var d ) ) CapFxBus.For( world ).Raise( d, "ring_laser", l.GetPos(), l.EndPos, 3 );
	}

	// ---- what the translated code raises ----

	void Raise( Entity e, string name, Vec3 a = default, Vec3 b = default, double f = 0 )
	{
		var d = DeviceOf( e );
		if ( d != null ) CapFxBus.For( world ).Raise( d, name, a, b, f );
	}

	CapEntityDevice? DeviceOf( Entity e )
	{
		if ( owners.TryGetValue( e, out var d ) ) return d;
		if ( e is RingRing rr && rr.Parent != null && owners.TryGetValue( rr.Parent, out d ) ) return d;
		if ( e is EnergyLaser l && l.OwnerField != null && owners.TryGetValue( l.OwnerField, out d ) ) return d;
		return null;
	}

	void OnEmitSound( Entity e, string path, double level, double pitch )
	{
		if ( inUse && e is RingPanel ) useResult = RingPanelUse.Pressed;
		Raise( e, "snd:" + path, f: pitch / 100 );
	}

	void OnEffect( string name, EffectData fx )
	{
		switch ( name )
		{
			case "transportcore":
				// two effects per teleport (both ends): the device that owns the effect origin counts it once
				var owner = scripted.Where( kv => kv.Value is RingBase rb && (rb.LocalToWorld( rb.EndPos ) - fx.Origin).Length < 1 ).Select( kv => kv.Key ).FirstOrDefault();
				if ( owner != null ) { if ( countedPair.Add( owner ) ) owner.Teleports++; else countedPair.Remove( owner ); }
				if ( owner != null ) CapFxBus.For( world ).Raise( owner, "ring_core", fx.Origin, fx.Origin );
				break;
			case "ONeillBeam":
			case "GateWeapon_Out":
				if ( fx.Entity != null && DeviceOf( fx.Entity ) is { } d ) CapFxBus.For( world ).Raise( d, "fx:" + name, fx.Start, fx.Origin, fx.Magnitude );
				break;
		}
	}

	void OnUmsg( string name, Entity? ply, IReadOnlyList<object> args )
	{
		switch ( name )
		{
			case "RingTransporterTele":
				// usermessage "RingTransporterTele" to the teleported player: the white screen flash (client)
				if ( ply != null && scripted.Where( kv => kv.Value is RingBase ).OrderBy( kv => (kv.Value.GetPos() - ply.GetPos()).Length ).Select( kv => kv.Key ).FirstOrDefault() is { } near )
					CapFxBus.For( world ).Raise( near, "ring_flash", ply.GetPos() );
				break;
			case "RingTransporterShowWindowCap":
				if ( inUse ) useResult = RingPanelUse.Menu;
				break;
		}
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || !d.HasPort( name, true ) ) return;
		WireLib.TriggerOutput( d, name, value is bool b ? ( b ? 1.0 : 0.0 ) : Convert.ToDouble( value ?? 0.0 ) );
	}

	void OnNetworked( Entity e, string key, object? value )
	{
		if ( key == "address" && owners.TryGetValue( e, out var d ) ) d.RingAddr = value as string ?? "";
	}

	/// <summary>Entity:SetMaterial of a ring_ring (ChangeMaterial): "ringmat:&lt;ring number&gt;:&lt;material&gt;" (an empty material is the model's own).</summary>
	void OnAppearance( Entity e, string key, object? value )
	{
		if ( key != "material" || e is not RingRing rr || rr.Parent == null || DeviceOf( rr ) is not { } d ) return;
		foreach ( var (i, r) in ((RingBase)rr.Parent).Rings )
			if ( r == rr ) CapFxBus.For( world ).Raise( d, "ringmat:" + i + ":" + (value as string ?? ""), rr.GetPos() );
	}

	void OnSoundPatch( CSoundPatch p, string action ) => Raise( p.Ent, "loop:" + action + ":" + p.Path, f: p.Pitch / 100 );

	void OnBlastDamage( Entity? inflictor, Entity? attacker, Vec3 pos, double radius, double damage )
	{
		var owner = (attacker ?? (inflictor is EnergyLaser l ? l.OwnerField : null));
		var d = owner != null ? DeviceOf( owner ) : null;
		world.GameOrEmpty.BlastDamage( inflictor?.Backing ?? d?.GameEntity, d?.Ply, pos, radius, damage );
	}
}
