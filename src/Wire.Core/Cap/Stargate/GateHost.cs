using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Cap.Dhd;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Stargate;

/// <summary>
/// The engine glue of the gates and DHDs. The Lua entities (stargate_base and the stargate_* gates, dhd_base and the dhd_* variants, event_horizon,
/// kawoosh_hurt; src/Wire.Core/Cap/{Stargate,Sg1,Atlantis,Infinity,Movie,Orlin,Supergate,Tollan,Universe,Dhd,EventHorizon}) run on the GMod shim
/// (<see cref="GmodWorld"/>); this host stands each spawned gate / DHD device (<see cref="CapEntityDevice"/>) on one scripted entity
/// (<see cref="GmodWorld.Attach{T}"/>, through the SpawnFunction tail of the class host), lets the translated gates find and dial each other (they
/// are all in the one <see cref="GmodWorld"/>), feeds the engine into the shim (touch of the event horizon, players, wire inputs) and turns what the
/// translated code raises (sounds, effects, usermessages, wire outputs, networked values) into wire outputs and <see cref="CapFxBus"/> effects.
/// The child props the Lua creates (ring, chevrons, symbols, event horizon, kawoosh_hurt) are scripted entities without an engine entity; they
/// are listed by <see cref="PartsOf"/> for the engine layer to show. It contains no gate logic.
/// </summary>
public sealed class GateHost
{
	const string Key = "cap.gate.host";
	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, Entity> scripted = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();
	/// <summary>What the device held when the scripted gate was last synced (a different value on the device is an edit of the menu).</summary>
	readonly Dictionary<CapEntityDevice, (string Addr, string Group, string Name, bool Private, bool Locale, bool Blocked, bool Galaxy)> last = new();

	GateHost( WireWorld w )
	{
		world = w;
		gw = RegisterAll( w );
		properties.Load(); // the SERVER block of includes/modules/properties.lua: net.Receive( "properties" ) runs the Receive of the named property
		Wire.Cap.Weapons.SwepHost.For( w ); // answers GmodWorld.StargateOf: e.IsIris / e.Stargate of the irises and of the gates for the translated code
		gw.OnEmitSound += OnEmitSound;
		gw.OnEffect += OnEffect;
		gw.OnUmsg += OnUmsg;
		gw.OnSetWire += OnSetWire;
		gw.OnSequence += ( e, name ) => Raise( e, "seq:" + name );
		gw.OnSoundPatch += ( p, action ) => Raise( p.Ent, "loop:" + action + ":" + p.Path, f: p.Pitch / 100 );
		gw.OnBlastDamage += OnBlastDamage;
		gw.OnNet += OnNet;
		gw.IsSinglePlayer ??= () => false;
		// the shim's default probe (model radius) stays for the other classes; the event horizon is probed as the disc it is
		var previous = gw.TouchProbe;
		gw.TouchProbe = self => self.GetClass() == "event_horizon" ? TouchProbe( self, previous ) : previous != null ? previous( self ) : Array.Empty<Entity>();
		// StarGate.IsIrisClosed(gate): gate:IsBlocked(true) of the translated gates; the other classes keep the previous answer
		var wasBlocked = gw.IsBlocked;
		gw.IsBlocked = e => e is StargateBase g ? g.IsBlocked( true ) : wasBlocked?.Invoke( e );
		// hook.Run( "KeyPress", ply, key ) / hook.Run( "KeyRelease", ply, key ): the engine layer's key events reach the hooks of the shim (StarGate.KeyPress.SendGateData ...)
		w.Globals["gmod.hook.KeyPress"] = true; // one registration for the world: the SpaceHost leaves it to this one
		w.Hooks.OnKey( "gmod.hook.KeyPress", ( ply, inKey, down ) =>
		{
			gw.Enter();
			hook.Call( down ? "KeyPress" : "KeyRelease", gw.Wrap( ply ), (double)inKey );
			Publish();
		} );
		// hook.Run( "PlayerInitialSpawn", ply )
		w.Hooks.OnPlayerPresence( Key, ( ply, joined ) =>
		{
			if ( !joined ) return;
			gw.Enter();
			hook.Call( "PlayerInitialSpawn", gw.Wrap( ply ) );
			Publish();
		} );
		w.AddThinkHook( Key, Tick );
	}

	public static GateHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (GateHost)h;
		var host = new GateHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>The file level registrations of every gate class (each makes the common stargate_base / event_horizon / dhd registrations first).</summary>
	public static GmodWorld RegisterAll( WireWorld w )
	{
		Wire.Cap.Sg1.Sg1Classes.Register( w );
		Wire.Cap.Atlantis.AtlantisClasses.Register( w );
		Wire.Cap.Infinity.InfinityClasses.Register( w );
		Wire.Cap.Movie.MovieClasses.Register( w );
		Wire.Cap.Orlin.OrlinClasses.Register( w );
		Wire.Cap.Supergate.SupergateClasses.Register( w );
		Wire.Cap.Tollan.TollanClasses.Register( w );
		var world = Wire.Cap.Universe.UniverseClasses.Register( w );
		Wire.Cap.Iris.StargateIris.Register( world ); // scripted_ents.Register of entities/stargate_iris and entities/goauld_iris
		Wire.Cap.Iris.GoauldIris.Register( world );
		world.Enter();
		StarGate.Misc(); // the file level of stargate/shared/misc.lua
		StarGateKeyBoard.Register(); // the file level of stargate/shared/keyboard.lua
		StarGate.RegisterServerCapHooks(); // the file level of stargate/server/cap.lua
		StargateServerInit.Register(); // the file level of stargate/server/init.lua (hooks, close_all ...)
		// the properties.Add calls of the shared.lua files (both realms: this runs for the server world and for GateClient's)
		StargateBase.AddProperties();
		Wire.Cap.Atlantis.StargateAtlantis.AddProperties();
		Wire.Cap.Universe.StargateUniverse.AddProperties();
		Wire.Cap.Movie.StargateMovie.AddProperties();
		return world;
	}

	/// <summary>The gate, DHD and iris classes this host stands scripted entities on.</summary>
	public static bool Handles( CapEntityDevice d ) => d.Kind is CapKind.Gate or CapKind.Dhd or CapKind.Iris;

	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d )
	{
		devices.Remove( d );
		last.Remove( d );
		if ( scripted.Remove( d, out var e ) )
		{
			owners.Remove( e );
			gw.Enter();
			if ( e.IsValid() ) e.NativeRemove(); // ENT:OnRemove of the scripted entity (removes its children too)
		}
	}

	/// <summary>
	/// An entity of another class host that carries scripted gates (stargate_asuran): its children are listed by <see cref="PartsOf"/> / <see cref="Snapshot"/>
	/// and their sounds and effects are raised for the device, as for a gate.
	/// </summary>
	public void Adopt( CapEntityDevice d, Entity root ) { scripted[d] = root; owners[root] = d; }

	/// <summary>The scripted entity (a stargate_* or dhd_*) standing on the device.</summary>
	public Entity? EntityOf( CapEntityDevice d ) { Sync(); return scripted.TryGetValue( d, out var e ) ? e : null; }
	public StargateBase? GateOf( CapEntityDevice d ) => EntityOf( d ) as StargateBase;
	public DhdBase? DhdOf( CapEntityDevice d ) => EntityOf( d ) as DhdBase;
	public CapEntityDevice? OwnerOf( Entity e ) => owners.TryGetValue( e, out var d ) ? d : null;
	public IEnumerable<(CapEntityDevice Device, Entity Entity)> Entities { get { foreach ( var (d, e) in scripted ) yield return (d, e); } }

	/// <summary>The device a scripted gate or DHD stands for.</summary>
	public CapEntityDevice? DeviceOf( Entity e )
	{
		for ( var p = e; p != null; p = p.GetParent() )
			if ( owners.TryGetValue( p, out var d ) ) return d;
		return null;
	}

	// ---- the calls of the devices and the client ----

	/// <summary>ENT:TriggerInput of the gate or DHD (the wire inputs; the Lua reads the value off the port, a number is a Lua number).</summary>
	public bool Input( CapEntityDevice d, string name, object? value )
	{
		if ( EntityOf( d ) is not { } e ) return false;
		gw.Enter();
		WireLib.TriggerInput( e, name, value ); // the wire layer sets the port's Value, then ENT:TriggerInput
		Publish();
		return true;
	}

	/// <summary>ENT:DialGate(address, mode) (stargate_base lib: the SWEPs, the menu, the device).</summary>
	public bool Dial( CapEntityDevice d, string address, bool mode )
	{
		if ( GateOf( d ) is not { } g ) return false;
		gw.Enter();
		g.DialGate( address, mode );
		Publish();
		return true;
	}

	/// <summary>StarGate.RandomGateName(nil, ent, nil, true, mode).</summary>
	public void RandomGateName( CapEntityDevice d, double mode )
	{
		if ( GateOf( d ) is not { } g ) return;
		gw.Enter();
		StarGate.RandomGateName( null, g, null, true, mode );
		Publish();
	}

	/// <summary>ENT:AbortDialling() of the gate (of the DHD's gate for a DHD).</summary>
	public void Abort( CapEntityDevice d )
	{
		gw.Enter();
		( GateOf( d ) ?? DhdOf( d )?.FindGate() )?.AbortDialling();
		Publish();
	}

	/// <summary>The console command "_StarGate.SetValue" a client sends (the dial menu: Dial, Address, Name ...) as the player.</summary>
	public bool SetValue( CapEntityDevice gate, IGamePlayer? ply, string command, string data, string data2 = "" )
	{
		if ( GateOf( gate ) is not { } g || ply == null ) return false;
		gw.Enter();
		var pl = gw.Wrap( ply );
		var args = data2 == "" ? new[] { g.EntIndex().ToString(), command, data } : new[] { g.EntIndex().ToString(), command, data, data2 };
		gw.RunConCommand( pl, "_StarGate.SetValue", args );
		Publish();
		return true;
	}

	bool menuOpened;
	int? menuType;

	/// <summary>
	/// The network channel of the server: (world, name, the player or null for every client, true for a usermessage, the values as <see cref="NetWire"/> text).
	/// The engine layer sends it to the machines; <see cref="GateClient.ReceiveNet"/> / <see cref="GateClient.ReceiveUmsg"/> read it there.
	/// </summary>
	public static event Action<WireWorld, string, IGamePlayer?, bool, string>? ToClients;

	void Send( string name, Entity? ply, bool umsg, IReadOnlyList<object?> args )
	{
		if ( ToClients == null ) return;
		// a message for an entity that is no player reaches nobody (net.Send(NULL))
		IGamePlayer? target = null;
		if ( ply != null && ( target = ply.Backing as IGamePlayer ) == null ) return;
		ToClients( world, name, target, umsg, NetWire.Encode( args ) );
	}

	/// <summary>Player:ConCommand of a client: the command runs here as that player.</summary>
	public void ClientConCommand( IGamePlayer ply, string cmd, string[] args )
	{
		var previous = gw.EnterFrom(); // on the host the client's Player:ConCommand runs here in place (see GmodWorld.EnterFrom)
		try { gw.RunConCommand( gw.Wrap( ply ), cmd, args ); Publish(); }
		finally { GmodWorld.Restore( previous ); }
	}

	/// <summary>net.SendToServer of a client: the net.Receive handler runs here with that player.</summary>
	public void ClientNet( IGamePlayer ply, string name, string payload )
	{
		var previous = gw.EnterFrom(); // on the host the client's net.SendToServer runs here in place
		try { gw.ReceiveNet( name, gw.Wrap( ply ), NetWire.Decode( payload, GmodGlobals.Entity ) ); Publish(); }
		finally { GmodWorld.Restore( previous ); }
	}

	/// <summary>net.Send / net.Broadcast: to the clients; "StarGate.VGUI.Menu" of the DHD / gate (WriteEntity, WriteInt(type, 8)) is also kept for the caller.</summary>
	void OnNet( string name, Entity? ply, IReadOnlyList<object?> args )
	{
		Send( name, ply, false, args );
		if ( name != "StarGate.VGUI.Menu" ) return;
		menuOpened = true;
		menuType = args.Count > 1 && args[1] is IConvertible c ? Convert.ToInt32( c ) : 0;
	}

	/// <summary>The gate a dial menu works on: the gate itself (stargate_base ENT:Use) or the one the DHD finds.</summary>
	StargateBase? MenuGateOf( CapEntityDevice d ) => GateOf( d ) ?? DhdOf( d )?.FindGate();

	/// <summary>ENT:Use(p) of a gate (stargate_base init.lua). The menu type the gate sent to the player (net.ReadInt(8) of "StarGate.VGUI.Menu": 0 menu, -1 alternate, 2 dial menu), null when it sent none.</summary>
	public int? UseGate( CapEntityDevice gate, IGamePlayer? ply )
	{
		if ( GateOf( gate ) is not { } g || ply == null ) return null;
		menuOpened = false; menuType = null;
		gw.Enter();
		g.Use( gw.Wrap( ply ) );
		Publish();
		return menuOpened ? menuType ?? 0 : null;
	}

	/// <summary>
	/// ENT:Use of a DHD (the +use key) with the player's eye trace meeting the DHD at <paramref name="hitLocal"/> (its local space; null: the player's
	/// own eye trace). The Lua picks the button from it (ENT:GetCurrentButton). True when the DHD sent the dial menu to the player.
	/// </summary>
	public bool Use( CapEntityDevice dhd, IGamePlayer? ply, Vec3? hitLocal )
	{
		if ( DhdOf( dhd ) is not { } d || ply == null ) return false;
		menuOpened = false;
		gw.Enter();
		var pl = gw.Wrap( ply );
		var old = gw.EyeTrace;
		// Player:GetEyeTrace() of the one using: the engine layer answers with the point of the DHD the client's aim met
		if ( hitLocal is { } local )
		{
			var pos = d.LocalToWorld( local );
			gw.EyeTrace = who => who == pl ? new TraceRes { Hit = true, HitPos = pos, StartPos = pl.GetShootPos(), Entity = d } : old?.Invoke( who );
		}
		try { d.Use( pl ); }
		finally { gw.EyeTrace = old; }
		Publish();
		return menuOpened;
	}

	/// <summary>The console command "_StarGate.DHD.AddSymbol_Group" (the dial menu of a DHD presses the buttons of the address by it).</summary>
	public void PressButton( CapEntityDevice dhd, IGamePlayer? ply, string button )
	{
		if ( DhdOf( dhd ) is not { } d || ply == null ) return;
		gw.Enter();
		gw.RunConCommand( gw.Wrap( ply ), "_StarGate.DHD.AddSymbol_Group", d.EntIndex().ToString(), button );
		Publish();
	}

	/// <summary>ENT:IrisToggle() of the gate (stargate_base lib): toggles the iris at the gate.</summary>
	public void IrisToggle( CapEntityDevice d )
	{
		if ( GateOf( d ) is not { } g ) return;
		gw.Enter();
		g.IrisToggle();
		Publish();
	}

	/// <summary>The dial menu's DIAL of a DHD: the console command "_StarGate.SetValue" "Dial" on the gate the DHD finds (fast is the checkbox: DHD-like dialling).</summary>
	public bool DialFromPanel( CapEntityDevice dhd, IGamePlayer? ply, string address, bool fast )
	{
		if ( MenuGateOf( dhd ) is not { } g || g.Active || g.IsOpen ) return false;
		return OwnerOf( g ) is { } gd && SetValue( gd, ply, "Dial", fast ? "1" : "0", address );
	}

	/// <summary>The dial menu's abort button of a DHD: "_StarGate.SetValue" "AbortDialling" on the gate the DHD finds.</summary>
	public bool AbortFromDhd( CapEntityDevice dhd, IGamePlayer? ply )
		=> MenuGateOf( dhd ) is { } g && OwnerOf( g ) is { } gd && SetValue( gd, ply, "AbortDialling", "" );

	/// <summary>ent:IsBlocked(1, 1) as the E2 lib reads it: the iris of the gate is up.</summary>
	public bool IrisActive( CapEntityDevice d ) => GateOf( d ) is { } g && g.GetIris() is { } i && i.IsActivated;

	public void Flush() => Publish();

	// ---- the tick ----

	void Tick()
	{
		if ( !Live ) return;
		gw.Enter();
		AdoptScripted();
		Sync();
		Publish();
	}

	/// <summary>The classes a script's ents.Create makes that this host stands a device on (the SpawnFunction tail of Make is the spawn menu's, not theirs).</summary>
	static readonly HashSet<string> Scripted = new()
	{
		"stargate_sg1", "stargate_atlantis", "stargate_infinity", "stargate_movie", "stargate_orlin", "stargate_supergate", "stargate_tollan", "stargate_universe",
		"stargate_iris", "goauld_iris", "dhd_sg1", "dhd_atlantis", "dhd_city", "dhd_concept", "dhd_infinity", "dhd_universe",
	};

	/// <summary>
	/// A gate, DHD or iris a script made with ents.Create (the gatespawner) has no engine entity: the engine layer stands one with a device at its pose
	/// (<see cref="WireWorld.SpawnDevice"/>) and the scripted entity stays the one the Lua made, with its children and timers. GAP: without that hook
	/// (no engine) it stays in the shim, dialable and not drawn.
	/// </summary>
	void AdoptScripted()
	{
		if ( world.SpawnDevice is not { } stand ) return;
		foreach ( var e in gw.All.ToList() )
		{
			if ( e.Backing != null || !e.Spawned || !e.IsValid() || e.GetParent() != null || owners.ContainsKey( e ) || !Scripted.Contains( e.ClassName ) ) continue;
			if ( stand( e.ClassName, e.GetPos(), e.GetAngles() ) is not CapEntityDevice d || d.GameEntity is not { IsValid: true } ge ) continue;
			gw.Adopt( e, ge );
			scripted[d] = e; owners[e] = d;
			Track( d );
		}
	}

	/// <summary>Stands the scripted entity on every device that has an engine entity yet; carries the menu edits of the device into it.</summary>
	void Sync()
	{
		if ( !Live ) return;
		gw.Enter();
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in scripted.Keys.Where( d => !d.IsValid ).ToList() ) Untrack( d );
		foreach ( var d in devices.ToList() )
		{
			if ( scripted.ContainsKey( d ) || !Handles( d ) || d.GameEntity is not { IsValid: true } ge ) continue;
			if ( gw.MadeOn( ge ) is { } made ) { scripted[d] = made; owners[made] = d; continue; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
			var e = Make( d, ge );
			if ( e == null ) continue;
			scripted[d] = e; owners[e] = d;
			e.Owner = d.Ply is { } p ? gw.Wrap( (IGameEntity)p ) : null;
			hook.Call( "PlayerSpawnedSENT", e.Owner, e ); // the sandbox spawn of the sent: cap.lua RandomGateName gives the gate its address and name
			if ( e is StargateBase g )
			{
				if ( d.GateAddr.Length > 0 ) g.SetGateAddress( d.GateAddr );
				if ( d.GateNm.Length > 0 ) g.SetGateName( d.GateNm );
			}
		}
		// the address, name, group and switches the owner changed on the device go through the setters of the gate
		foreach ( var (d, e) in scripted )
		{
			if ( e is not StargateBase g || !last.TryGetValue( d, out var l ) ) continue;
			if ( d.GateAddr != l.Addr && d.GateAddr != g.GetGateAddress() ) g.SetGateAddress( d.GateAddr );
			if ( d.GateGrp != l.Group && d.GateGrp != g.GetGateGroup() ) g.SetGateGroup( d.GateGrp );
			if ( d.GateNm != l.Name && d.GateNm != g.GetGateName() ) g.SetGateName( d.GateNm );
			if ( d.PrivateGate != l.Private && d.PrivateGate != g.GetPrivate() ) g.SetPrivate( d.PrivateGate );
			if ( d.LocaleGate != l.Locale && d.LocaleGate != g.GetLocale() ) g.SetLocale( d.LocaleGate );
			if ( d.BlockedGate != l.Blocked && d.BlockedGate != g.GetBlocked() ) g.SetBlocked( d.BlockedGate );
			if ( d.GalaxyGate != l.Galaxy && d.GalaxyGate != g.GetGalaxy() ) g.SetGalaxy( d.GalaxyGate );
		}
	}

	/// <summary>The class host's SpawnFunction tail on the engine entity of the device.</summary>
	Entity? Make( CapEntityDevice d, IGameEntity ge )
	{
		var pos = ge.GetPos();
		var ang = ge.GetAngles();
		switch ( d.ClassName )
		{
			case "stargate_sg1": return Wire.Cap.Sg1.Sg1Host.For( world ).Create( pos, ang, ge );
			case "stargate_atlantis": return Wire.Cap.Atlantis.AtlantisHost.For( world ).Create( pos, ang, ge );
			case "stargate_infinity": return Wire.Cap.Infinity.InfinityHost.For( world ).Create( pos, ang, ge );
			case "stargate_movie": return Wire.Cap.Movie.MovieHost.For( world ).Create( pos, ang, ge );
			case "stargate_orlin": return Wire.Cap.Orlin.OrlinHost.For( world ).Create( pos, ang, ge );
			case "stargate_supergate": return Wire.Cap.Supergate.SupergateHost.For( world ).Create( pos, ang, ge );
			case "stargate_tollan": return Wire.Cap.Tollan.TollanHost.For( world ).Create( pos, ang, ge );
			case "stargate_universe": return Wire.Cap.Universe.UniverseHost.For( world ).Create( pos, ang, ge );
		}
		gw.Enter();
		// the irises: SpawnFunction of the stool is the sandbox one, ents.Create + Spawn + Activate on the engine entity of the device
		if ( d.ClassName == "stargate_iris" || d.ClassName == "goauld_iris" )
		{
			Entity iris = d.ClassName == "stargate_iris" ? gw.Attach<Wire.Cap.Iris.StargateIris>( d.ClassName, ge ) : gw.Attach<Wire.Cap.Iris.GoauldIris>( d.ClassName, ge );
			iris.Spawn();
			iris.Activate();
			return iris.IsValid() ? iris : null;
		}
		DhdBase? dhd = d.ClassName switch
		{
			"dhd_sg1" => gw.Attach<Wire.Cap.Dhd.DhdSg1>( d.ClassName, ge ),
			"dhd_atlantis" => gw.Attach<Wire.Cap.Dhd.DhdAtlantis>( d.ClassName, ge ),
			"dhd_city" => gw.Attach<Wire.Cap.Dhd.DhdCity>( d.ClassName, ge ),
			"dhd_concept" => gw.Attach<Wire.Cap.Dhd.DhdConcept>( d.ClassName, ge ),
			"dhd_infinity" => gw.Attach<Wire.Cap.Dhd.DhdInfinity>( d.ClassName, ge ),
			"dhd_universe" => gw.Attach<Wire.Cap.Universe.DhdUniverse>( d.ClassName, ge ),
			_ => null,
		};
		if ( dhd == null ) return null;
		// SpawnFunction: e:Spawn(); e:Activate() (the pose is the engine entity's; e:CartersRampsDHD(tr) needs the player's trace: GAP, the engine snaps the placement)
		dhd.Spawn();
		dhd.Activate();
		return dhd;
	}

	/// <summary>Pushes the state of the scripted entities onto the device flags the engine layer and the wire read.</summary>
	void Publish()
	{
		foreach ( var (d, e) in scripted )
		{
			if ( e is StargateBase g )
			{
				d.ActiveFlag = g.Active; d.OpenFlag = g.IsOpen; d.InboundFlag = g.IsOpen && !g.Outbound;
				d.GateAddr = g.GetGateAddress(); d.GateGrp = g.GetGateGroup(); d.GateNm = g.GetGateName();
				d.PrivateGate = g.GetPrivate(); d.LocaleGate = g.GetLocale(); d.BlockedGate = g.GetBlocked(); d.GalaxyGate = g.GetGalaxy();
				d.Dialling = g.Active || g.Dialling ? string.Concat( g.DialledAddress.Where( s => s != "DIAL" ) ) : "";
				if ( g.IsOpen && g.Target != null && !g.Outbound ) d.Received = g.Target.GetGateAddress();
				last[d] = (d.GateAddr, d.GateGrp, d.GateNm, d.PrivateGate, d.LocaleGate, d.BlockedGate, d.GalaxyGate);
				d.IrisOn = g.GetIris() is { } iris && iris.IsActivated;
				// what the engine layer shows of the gate (CapGateAnim): the chevron skins (Fire("skin",1)) and the roll of the ring (func_rotating)
				int mask = 0;
				for ( int i = 1; i <= 9 && i < g.Chevron.Length; i++ ) if ( g.Chevron[i] is { } c && c.IsValid() && c.GetSkin() == 1 ) mask |= 1 << ( i - 1 );
				d.ChevMask = mask; d.ChevTotal = g.Chev9Special ? 9 : 7;
				if ( g.GetNWEntity( "EntRing" ) is FuncRotating ring ) { d.RingAngle = ring.Motor.Angle; d.RingSpeed = ring.Motor.Speed; }
				d.Chevron = d.Outputs != null && d.Outputs.TryGetValue( "Chevron", out var ch ) && ch.Value is double cv ? (int)cv : 0;
			}
			else if ( e is Wire.Cap.Iris.StargateIris or Wire.Cap.Iris.GoauldIris )
			{
				d.ActiveFlag = e.IsActivated; // self.IsActivated of the iris
			}
			else if ( e is DhdBase h )
			{
				var gate = h.FindGate();
				d.ActiveFlag = gate?.Active ?? false;
				d.OpenFlag = gate?.IsOpen ?? false;
				d.DialString = string.Join( "", h.DialledAddress );
				bool group = GetConVar( "stargate_group_system" ).GetInt() == 1;
				var lit = new List<string>();
				foreach ( var (btn, n) in h.ChevronNumber )
				{
					if ( group ? btn == "!" : btn == "0" ) continue;
					if ( n < h.Chevron.Length && h.Chevron[n] is { } c && c.IsValid() && c.GetSkin() == ( btn == "DIAL" ? 1 : h.SkinNumber + 1 ) ) lit.Add( btn );
				}
				d.DhdLit = string.Join( ",", lit );
				d.DhdFlags = ( h.Disabled ? 1 : 0 ) | ( h.ButtonsMode ? 2 : 0 ) | ( h.GetNWBool( "DisGlyphs" ) ? 4 : 0 ) | ( h.DisableBtns ? 8 : 0 ) | ( h.DisableMainBut ? 16 : 0 )
					| ( h.DisRingRotate ? 32 : 0 ) | ( h.DisMenu ? 64 : 0 ) | ( group ? 128 : 0 )
					| ( GetConVar( "stargate_candial_groups_dhd" ).GetInt() == 0 || ( gate?.GetLocale() ?? false ) ? 256 : 0 );
			}
		}
	}

	// ---- the engine side of the shim ----

	/// <summary>
	/// The engine side of StartTouch/Touch/EndTouch of the event horizon: the entities whose collision box meets the vphysics shape of its model
	/// (SOLID_VPHYSICS + SetTrigger), which is the convex piece(s) of the .phy file (<see cref="ModelHulls"/>), placed with the entity. Only players,
	/// NPCs and entities with a physics object are touched.
	/// GAP: the engine layer answers no shape of an engine entity, so what touches is its box (OBBMins / OBBMaxs, turned with the entity; a player's box
	/// does not turn) and not its own convex pieces. A model without a .phy in <see cref="ModelHulls"/> keeps the previous probe.
	/// The box is swept from where the entity was at the previous probe of this horizon to where it is now, as Source's
	/// PhysicsTouchTriggers(&amp;prevAbsOrigin) sweeps a moving physics object or pushed entity through the triggers (engine->SolidMoved). The
	/// .phy disc is 0.65 thick: a box tested only where it stands at each tick skips it once a tick moves it further than its own width,
	/// which in S&amp;box (50 ticks a second, a player body box 16 wide) is 800 u/s, while GMod's 32 wide hull at 66 ticks keeps touching up to
	/// about 2100 u/s, faster than anyone runs or noclips. A step longer than <see cref="MaxSweep"/> is a teleport (SetPos), not a movement,
	/// and is tested where the entity stands.
	/// </summary>
	IEnumerable<Entity> TouchProbe( Entity self, Func<Entity, IEnumerable<Entity>>? previous )
	{
		if ( !Live ) yield break;
		if ( !ModelHulls.Table.TryGetValue( self.GetModel(), out var pieces ) )
		{
			if ( previous != null ) foreach ( var e in previous( self ) ) yield return e;
			yield break;
		}
		var center = self.GetPos();
		var radius = 0.0;
		foreach ( var piece in pieces ) radius = Math.Max( radius, piece.Radius );
		if ( !lastProbePos.TryGetValue( self, out var last ) ) lastProbePos.AddOrUpdate( self, last = new Dictionary<Entity, Vec3>() );
		var seen = new Dictionary<Entity, Vec3>();
		foreach ( var e in ents.FindInSphere( center, radius + 512 ) )
		{
			if ( e == self || !e.IsValid() || gw.IsNoCollide( self, e ) ) continue;
			// only what the vphysics trigger can touch: players, NPCs and entities with a physics object (not the constraints, effects and unbacked props)
			if ( !( e.IsPlayer() || e.IsNPC() || e.GetPhysicsObject() is { } po && po.IsValid() ) ) continue;
			// the collision box of the entity in the frame of the horizon
			var ang = e.IsPlayer() || e.IsNPC() ? new Ang( 0, 0, 0 ) : e.GetAngles();
			var mins = e.OBBMins(); var maxs = e.OBBMaxs();
			var corners = new Vec3[8];
			for ( int i = 0; i < 8; i++ )
			{
				var local = new Vec3( ( i & 1 ) == 0 ? mins.X : maxs.X, ( i & 2 ) == 0 ? mins.Y : maxs.Y, ( i & 4 ) == 0 ? mins.Z : maxs.Z );
				corners[i] = self.WorldToLocal( SourceMath.LocalToWorld( local, Ang.Zero, e.GetPos(), ang ).Pos );
			}
			var axes = new List<Vec3> { corners[1] - corners[0], corners[2] - corners[0], corners[4] - corners[0] };
			for ( int i = 0; i < 3; i++ ) { var l = axes[i].Length; if ( l > 0 ) axes[i] /= l; }
			// the swept box: the hull of the box where it was and where it is; its faces are the box faces and the box edges times the motion
			var pos = e.GetPos();
			seen[e] = pos;
			var hull = corners;
			if ( last.TryGetValue( e, out var was ) )
			{
				var move = self.WorldToLocal( was ) - self.WorldToLocal( pos );
				var len = move.Length;
				if ( len > 1e-6 && len <= MaxSweep )
				{
					hull = new Vec3[16];
					for ( int i = 0; i < 8; i++ ) { hull[i] = corners[i]; hull[i + 8] = corners[i] + move; }
					var dir = move / len;
					for ( int i = 0; i < 3; i++ ) { var c = axes[i].Cross( dir ); var l = c.Length; if ( l > 1e-6 ) axes.Add( c / l ); }
					axes.Add( dir );
				}
			}
			foreach ( var piece in pieces )
				if ( piece.Intersects( hull, axes ) ) { yield return e; break; }
		}
		lastProbePos.AddOrUpdate( self, seen );
	}

	/// <summary>Where each entity near a horizon stood at that horizon's previous touch probe.</summary>
	readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, Dictionary<Entity, Vec3>> lastProbePos = new();
	/// <summary>The longest step between two probes that is swept (12800 u/s at 50 ticks); a longer one is a SetPos.</summary>
	const double MaxSweep = 256;

	// ---- what the translated code raises ----

	void Raise( Entity e, string name, Vec3 a = default, Vec3 b = default, double f = 0 )
	{
		if ( DeviceOf( e ) is { } d ) CapFxBus.For( world ).Raise( d, name, a, b, f );
	}

	void OnEmitSound( Entity e, string path, double level, double pitch ) => Raise( e, "snd:" + path, e.GetPos(), f: pitch / 100 );

	/// <summary>
	/// util.Effect of the server for the clients: (world, effect name, the EffectData as <see cref="NetWire"/> text: Origin, Start, Normal, Magnitude,
	/// Scale, Radius, Entity, Flags, Angles). <see cref="GateClient.ReceiveEffect"/> runs it there. GAP: GMod sends an effect to the clients whose
	/// PVS holds its origin; the engine layer sends it to every machine.
	/// </summary>
	public static event Action<WireWorld, string, string>? EffectToClients;

	void OnEffect( string name, EffectData fx )
	{
		EffectToClients?.Invoke( world, name, NetWire.Encode( new object?[] { fx.Origin, fx.Start, fx.Normal, fx.Magnitude, fx.Scale, fx.Radius, fx.Entity, fx.Flags, fx.Angles } ) );
		var src = fx.Entity;
		if ( src != null && DeviceOf( src ) is { } d ) CapFxBus.For( world ).Raise( d, "fx:" + name, fx.Origin, fx.Start, fx.Magnitude );
	}

	void OnUmsg( string name, Entity? ply, IReadOnlyList<object> args )
	{
		Send( name, ply, true, args );
		// usermessages to the client (StarGate.DialMenuDHDClose, the teleport view effects ...): the engine layer shows them
		if ( ply != null && DeviceOf( ply ) is null && scripted.Count > 0 )
			CapFxBus.For( world ).Raise( scripted.Keys.First(), "umsg:" + name, ply.GetPos() );
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || !d.HasPort( name, true ) ) return;
		WireLib.TriggerOutput( d, name, value switch { bool b => b ? 1.0 : 0.0, string s => s, double v => v, null => 0.0, _ => value } );
	}

	void OnBlastDamage( Entity? inflictor, Entity? attacker, Vec3 pos, double radius, double damage )
	{
		var d = attacker != null ? DeviceOf( attacker ) : inflictor != null ? DeviceOf( inflictor ) : null;
		world.GameOrEmpty.BlastDamage( inflictor?.Backing ?? d?.GameEntity, d?.Ply, pos, radius, damage );
	}

	// ---- the child props of the Lua entities ----

	/// <summary>The scripted entities without an engine entity that belong to the device (ring, chevrons, symbols, event horizon, kawoosh_hurt ...).</summary>
	public IEnumerable<Entity> PartsOf( CapEntityDevice d )
	{
		if ( !scripted.TryGetValue( d, out var root ) ) yield break;
		foreach ( var e in gw.All.ToArray() )
			if ( e != root && e.IsValid() && e.Backing == null && IsDescendant( e, root ) ) yield return e;
	}

	/// <summary>
	/// What every client is told of the device: the scripted entity itself (the first line, id <see cref="PartState.RootId"/>) and its <see cref="PartsOf"/>,
	/// one line each (<see cref="PartState.Encode"/>), and the roll of the motors (func_rotating) apart, as it changes every tick.
	/// </summary>
	public (string Parts, string Rolls) Snapshot( CapEntityDevice d )
	{
		if ( !scripted.TryGetValue( d, out var root ) || !root.IsValid() ) return ("", "");
		gw.Enter();
		bool IsRoot( Entity e ) => owners.ContainsKey( e );
		var lines = new List<string> { PartState.Of( root, PartState.RootId( root ), 0, IsRoot ).Encode() };
		var rolls = new List<string>();
		foreach ( var e in PartsOf( d ) )
		{
			var p = e.GetParent();
			var parent = p == null ? 0 : p == root ? PartState.RootId( root ) : p.Backing == null ? p.EntIndex() : 0;
			lines.Add( PartState.Of( e, e.EntIndex(), parent, IsRoot ).Encode() );
			if ( e is FuncRotating m ) rolls.Add( e.EntIndex().ToString( System.Globalization.CultureInfo.InvariantCulture ) + ":" + m.MotorRoll.ToString( "R", System.Globalization.CultureInfo.InvariantCulture ) );
		}
		return (string.Join( "\n", lines ), string.Join( ";", rolls ));
	}

	static bool IsDescendant( Entity e, Entity root )
	{
		for ( var p = e.GetParent(); p != null; p = p.GetParent() )
			if ( p == root ) return true;
		return false;
	}
}
