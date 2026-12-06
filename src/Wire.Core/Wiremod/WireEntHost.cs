using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;

namespace Wire;

/// <summary>
/// The engine entity of one translated wire SEnt (lua/entities/gmod_wire_*.lua on <see cref="BaseWireEntity"/>): the wire device the engine
/// spawns through <see cref="EntityRegistry"/>. <see cref="WireEntHost"/> stands the translated entity on it. It contains no Wiremod logic.
/// </summary>
public sealed class WireEntDevice : WireDevice, IE2Linkable
{
	readonly string className;
	public WireEntDevice( WireWorld w, string className ) : base( w )
	{
		this.className = className;
		WireEntHost.For( w ).Track( this );
	}

	public override string ClassName => className;
	public override string PrintName => Scripted?.PrintName ?? className;
	public override string WireDebugName => Scripted?.WireDebugName ?? base.WireDebugName;

	/// <summary>The translated entity standing on the device (null until the host made it).</summary>
	public BaseWireEntity? Scripted => WireEntHost.For( World ).EntityOf( this );

	/// <summary>The ENT:LinkEnt / UnlinkEnt / ClearEntities of the scripted entity, as the wiring E2 extension and the link stools call them.</summary>
	public bool? E2Link( IGameEntity ent ) { var (h, r) = WireEntHost.For( World ).CallLua( this, "LinkEnt", ent ); return h ? Lua.Truthy( FirstOf( r ) ) : null; }
	public bool? E2Unlink( IGameEntity ent ) { var (h, r) = WireEntHost.For( World ).CallLua( this, "UnlinkEnt", ent ); return h ? Lua.Truthy( FirstOf( r ) ) : null; }
	/// <summary>ENT:LinkEnt(ent) / ENT:UnlinkEnt(ent) as the link stools call them: the entity's multiple results (success, message); null when the entity has no such function.</summary>
	public (bool Ok, string? Error)? CallLink( string fn, IGameEntity? ent )
	{
		var (has, r) = WireEntHost.For( World ).CallLua( this, fn, ent );
		if ( !has ) return null;
		return r is System.Collections.IList l ? (Lua.Truthy( l.Count > 0 ? l[0] : null ), l.Count > 1 ? l[1] as string : null) : (Lua.Truthy( r ), null);
	}
	public bool E2Clear()
	{
		var host = WireEntHost.For( World );
		if ( host.CallLua( this, "ClearEntities" ).Has ) return true;
		return host.CallLua( this, "UnlinkEnt" ).Has;
	}
	static object? FirstOf( object? r ) => r is System.Collections.IList l ? (l.Count > 0 ? l[0] : null) : r;

	/// <summary>The Setup values: given by the tool (MakeWireEnt's arguments) or by a paste (the keys duplicator.RegisterEntityClass named).</summary>
	internal Dictionary<string, object> Given = new();

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => WireEntHost.For( World ).Setup( this, s );
	public override Dictionary<string, object> Settings => WireEntHost.For( World ).DupeData( this );

	public override void TriggerInput( string name, object value, OutputIterator? iter ) => WireEntHost.For( World ).WireInput( this, name, value );
	public override void Use( IGamePlayer? activator, IGameEntity? caller ) => WireEntHost.For( World ).Use( this, activator, caller );

	/// <summary>The `ent.ReadCell` existence check and ent:ReadCell(Address) of a translated entity that has one (nil is null).</summary>
	public override bool HasReadCell => Scripted?.Has( "ReadCell" ) == true;
	public override double? ReadCell( double address ) => WireEntHost.For( World ).ReadCell( this, address );
	/// <summary>The `ent.WriteCell` existence check and ent:WriteCell(Address, value).</summary>
	public override bool HasWriteCell => Scripted?.Has( "WriteCell" ) == true;
	public override bool WriteCell( double address, double value ) => WireEntHost.For( World ).WriteCell( this, address, value );
	protected override void OnRemove() => WireEntHost.For( World ).Untrack( this );
}

/// <summary>
/// The engine glue of the translated wire entities, as <see cref="Wire.Space.SpaceHost"/> is for Spacebuild: each spawned <see cref="WireEntDevice"/> gets
/// its scripted entity (ents.Create without a game world, <see cref="GmodWorld.Attach(string, IGameEntity)"/> on the engine entity with one), the
/// wire ports, inputs, outputs and Use go between the two, and the overlay text the entity keeps is shown by the device.
/// GAPs (one process holds both realms): the client half of an entity (ENT:Initialize / ENT:Think of CLIENT) runs on the same instance, after the
/// server half, with its own NextThink; the overlay is the entity's OverlayData.txt, PrepareOverlayData runs on the 0.1 s cadence of the
/// WireOverlayUpdate timer as if a player looked at the entity; WireLib.MakeWireEnt's ents.Create / DoGeneric is the engine spawn, so the host runs
/// its Spawn, SetPlayer and ent:Setup(...) (the arguments in the order duplicator.RegisterEntityClass names them).
/// </summary>
public sealed class WireEntHost
{
	const string Key = "wire.enthost";
	/// <summary>The settings key of a saved network var (the DT field of a duplicator copy).</summary>
	public const string DtPrefix = "DT.";
	const double OverlayInterval = 0.1;

	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<WireEntDevice> devices = new();
	readonly HashSet<WireEntDevice> setupPending = new();
	readonly Dictionary<WireEntDevice, BaseWireEntity> scripted = new();
	readonly Dictionary<Entity, WireEntDevice> owners = new();
	readonly Dictionary<BaseWireEntity, double> clientNextThink = new();
	double nextOverlay;

	WireEntHost( WireWorld w )
	{
		world = w;
		gw = GmodWorld.For( w );
		gw.OnSetWire += OnSetWire;
		gw.OnWirePorts += OnWirePorts;
		gw.OnEmitSound += OnEmitSound;
		gw.OnEffect += OnEffect;
		gw.OnNet += OnNet;
		w.AddThinkHook( Key, Tick );
		w.Hooks.OnEntityRemoved( this, g => gw.EngineEntityRemoved( g ) ); // the Lua wrappers of engine entities (marks, targets) run their CallOnRemove callbacks
		// hook.Run("PlayerEnteredVehicle", ply, vehicle) / hook.Run("PlayerLeaveVehicle", ply, vehicle) for the scripted entities (the camera controller)
		w.Hooks.OnEnterVehicle( this, ( ply, veh ) => { gw.Enter(); Gmod.hook.Call( "PlayerEnteredVehicle", gw.Wrap( ply ), gw.Wrap( veh ) ); } );
		w.Hooks.OnLeaveVehicle( this, ( ply, veh ) => { gw.Enter(); Gmod.hook.Call( "PlayerLeaveVehicle", gw.Wrap( ply ), gw.Wrap( veh ) ); } );
	}

	public static WireEntHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (WireEntHost)h;
		var host = new WireEntHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>The classes whose Lua file is translated (registered with every world by <see cref="WireEntities.Load"/>).</summary>
	public static IEnumerable<string> ClassNames => WireEntities.Classes.Keys;

	public void Track( WireEntDevice d )
	{
		if ( !devices.Contains( d ) ) devices.Add( d );
		setupPending.Add( d );
	}

	public void Untrack( WireEntDevice d )
	{
		devices.Remove( d );
		setupPending.Remove( d );
		if ( scripted.Remove( d, out var e ) )
		{
			owners.Remove( e );
			clientNextThink.Remove( e );
			gw.Enter();
			if ( e.IsValid() ) e.Remove(); // ENT:OnRemove of the scripted entity
		}
	}

	/// <summary>The entity standing on the device; it does not make one (a name read while the engine spawns the device must not run ENT:Initialize and Setup early).</summary>
	public BaseWireEntity? EntityOf( WireEntDevice d ) => scripted.TryGetValue( d, out var e ) ? e : null;
	public WireEntDevice? OwnerOf( Entity e ) => owners.TryGetValue( e, out var d ) ? d : null;

	/// <summary>The tool's ent:Setup(self:GetConVars()) on an existing entity, or the values MakeWireEnt hands the one about to be made.</summary>
	public void Setup( WireEntDevice d, IReadOnlyDictionary<string, object> s )
	{
		d.Given = new Dictionary<string, object>( s );
		if ( scripted.TryGetValue( d, out var e ) )
		{
			gw.Enter();
			CallSetup( e, d.Given );
			Mirror( d, e );
			return;
		}
		Sync(); // MakeWireEnt makes the entity now; the engine layer may not have its engine entity yet, then the next tick does
	}

	/// <summary>What the duplicator copies of the entity: the table fields duplicator.RegisterEntityClass names, and the network vars (DT).</summary>
	public Dictionary<string, object> DupeData( WireEntDevice d )
	{
		if ( !scripted.TryGetValue( d, out var e ) ) return new Dictionary<string, object>( d.Given );
		var t = new Dictionary<string, object>();
		foreach ( var arg in DupeArgs( d.ClassName ) )
			if ( e[arg] is { } v ) t[arg] = v;
		foreach ( var (k, v) in e.GetNetworkVars() )
			if ( v != null ) t[DtPrefix + k] = v;
		return t;
	}

	static IEnumerable<string> DupeArgs( string cls )
		=> duplicator.EntityClasses.TryGetValue( cls, out var reg ) ? reg.Args.Where( a => a != "Data" ) : Enumerable.Empty<string>();

	/// <summary>ent:Setup( unpack(args) ): the values in the order duplicator.RegisterEntityClass names them; a key that is not there is nil.</summary>
	void CallSetup( BaseWireEntity e, IReadOnlyDictionary<string, object> s )
	{
		var dt = s.Where( kv => kv.Key.StartsWith( DtPrefix, StringComparison.Ordinal ) )
			.ToDictionary( kv => kv.Key[DtPrefix.Length..], kv => (object?)kv.Value );
		if ( dt.Count > 0 ) e.RestoreNetworkVars( dt ); // duplicator.DoGeneric: ent:RestoreNetworkVars( Data.DT )
		if ( !e.Has( "Setup" ) ) return;
		var args = DupeArgs( e.GetClass() ).Select( a => s.TryGetValue( a, out var v ) ? v : null ).ToArray();
		e.Call( "Setup", args );
	}

	/// <summary>ENT:TriggerInput(name, value) of the scripted entity.</summary>
	public void WireInput( WireEntDevice d, string name, object? value )
	{
		if ( EntityOf( d ) is not { } e ) return;
		gw.Enter();
		SyncSrc( d, e, name );
		WireLib.TriggerInput( e, name, ToLua( value ) );
	}

	/// <summary>The Entity of a wire entity value (the typed layer carries <see cref="WireEntityRef"/>), the Lua-shaped value of the others; arrays are converted element-wise.</summary>
	public object? ToLua( object? v )
	{
		if ( v is WireEntityRef r ) return EntityOf( r );
		if ( v is List<object> l && l.Any( x => x is WireEntityRef ) ) return l.Select( x => ToLua( x ) ).ToList();
		return v;
	}

	/// <summary>The Lua entity of a typed entity reference: the engine entity's wrapper (a scripted entity standing on it is that wrapper), the proxy of a typed node without one; null is NULL.</summary>
	public Entity? EntityOf( WireEntityRef r )
	{
		gw.Enter();
		if ( r.Target is IGameEntity g ) return gw.Wrap( g );
		if ( r.Target is WireNode n )
		{
			if ( n.GameEntity is { } ge ) return gw.Wrap( ge );
			return ProxyOf( n );
		}
		return null;
	}

	/// <summary>ent:Method(args) of the scripted entity of a device by name; entity arguments given as engine entities are wrapped. Null and false when it has no such method.</summary>
	public (bool Has, object? Result) CallLua( WireEntDevice d, string method, params object?[] args )
	{
		if ( EntityOf( d ) is not { } e || !e.Has( method ) ) return (false, null);
		gw.Enter();
		return (true, e.Call( method, args.Select( a => a is IGameEntity g ? ArgEntity( g ) : a ).ToArray() ));
	}

	/// <summary>An engine entity given to a Lua method: the translated entity standing on it, the wrapper, or the proxy when a typed device not yet translated stands on it (a beacon the sensor links to).</summary>
	Entity ArgEntity( IGameEntity g )
		=> world.Game?.NodeOf( g ) switch { WireEntDevice sd when EntityOf( sd ) is { } se => se, WireEntDevice => gw.Wrap( g ), WireNode n => ProxyOf( n ), _ => gw.Wrap( g ) };

	readonly Dictionary<WireNode, TypedDeviceEntity> proxies = new();

	TypedDeviceEntity ProxyOf( WireNode n )
	{
		if ( !proxies.TryGetValue( n, out var p ) || !p.IsValid() ) proxies[n] = p = (TypedDeviceEntity)gw.Create( n.ClassName, () => new TypedDeviceEntity( n ) );
		return p;
	}

	/// <summary>The Src of the typed input as the Lua-shaped self.Inputs[name].Src: the translated entity of a translated device, else a proxy of the typed one.</summary>
	void SyncSrc( WireEntDevice d, BaseWireEntity e, string name )
	{
		if ( e.Inputs?.GetValueOrDefault( name ) is not Dictionary<string, object?> port ) return;
		var typed = d.Inputs != null && d.Inputs.TryGetValue( name, out var ti ) ? ti : null;
		var src = typed?.Src;
		if ( src == null || !src.IsValid ) { port["Src"] = null; port["SrcId"] = null; return; }
		port["SrcId"] = typed!.SrcId;
		if ( src is WireEntDevice sd && EntityOf( sd ) is { } se ) { port["Src"] = se; return; }
		if ( !proxies.TryGetValue( src, out var p ) || !p.IsValid() )
		{
			p = gw.Create( src.ClassName, () => new TypedDeviceEntity( src ) ) as TypedDeviceEntity;
			proxies[src] = p!;
		}
		port["Src"] = p;
	}

	/// <summary>ENT:ReadCell(Address): a number, or null for nil (or an entity without one).</summary>
	public double? ReadCell( WireEntDevice d, double address )
	{
		if ( EntityOf( d ) is not { } e || !e.Has( "ReadCell" ) ) return null;
		gw.Enter();
		return e.Call( "ReadCell", address ) is { } v and (double or int or float or long) ? Convert.ToDouble( v ) : null;
	}

	/// <summary>ENT:WriteCell(Address, value): its answer as a Lua truth value (false for an entity without one).</summary>
	public bool WriteCell( WireEntDevice d, double address, double value )
	{
		if ( EntityOf( d ) is not { } e || !e.Has( "WriteCell" ) ) return false;
		gw.Enter();
		return Lua.Truthy( e.Call( "WriteCell", address, value ) );
	}

	/// <summary>ENT:Use(activator, caller).</summary>
	public void Use( WireEntDevice d, IGamePlayer? ply, IGameEntity? caller )
	{
		if ( ply == null || EntityOf( d ) is not { } e ) return;
		gw.Enter();
		e.Use( gw.Wrap( ply ), caller is { IsValid: true } ? gw.Wrap( caller ) : null );
	}

	public void Flush() => Sync();

	void Sync()
	{
		gw.Enter();
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in scripted.Keys.Where( d => !d.IsValid ).ToList() ) Untrack( d );
		foreach ( var d in scripted.Where( kv => !kv.Value.IsValid() ).Select( kv => kv.Key ).ToList() )
		{
			// the entity removed itself (self:Remove()): the engine entity goes too
			scripted.Remove( d, out var gone ); owners.Remove( gone! ); clientNextThink.Remove( gone! );
			d.Remove();
		}
		foreach ( var d in devices.ToList() )
		{
			if ( scripted.ContainsKey( d ) ) continue;
			Entity made;
			if ( world.Game == null ) made = gw.Create( d.ClassName ); // ents.Create( Data.Class )
			else if ( d.GameEntity is { IsValid: true } ge ) made = gw.Attach( d.ClassName, ge );
			else continue;
			if ( made is not BaseWireEntity e ) throw new InvalidOperationException( d.ClassName + " is not a translated wire entity" );
			scripted[d] = e; owners[e] = d;
			// the device is known before the Spawn, so the ports ENT:Initialize creates reach it through OnWirePorts
			e.Spawn();
			e.Activate();
			if ( d.Ply is { } ply ) e.SetPlayer( gw.Wrap( ply ) );
			if ( setupPending.Remove( d ) ) CallSetup( e, d.Given ); // if ent.Setup then ent:Setup( ... ) end
			e.InitializeClient(); // the CLIENT ENT:Initialize (GAP: same instance)
			Mirror( d, e );
		}
	}

	void Tick()
	{
		Sync();
		gw.Enter();
		bool overlay = world.CurTime >= nextOverlay;
		if ( overlay ) nextOverlay = world.CurTime + OverlayInterval;
		foreach ( var (d, e) in scripted.ToList() )
		{
			if ( !e.IsValid() ) continue;
			RunClientThink( e );
			if ( overlay && e.HasPrepareOverlayData ) e.PrepareOverlayData();
			Mirror( d, e );
		}
	}

	/// <summary>The CLIENT ENT:Think on its own schedule: a NextThink it sets is its own, the server's is kept.</summary>
	void RunClientThink( BaseWireEntity e )
	{
		if ( clientNextThink.TryGetValue( e, out var next ) && world.CurTime < next ) return;
		var serverNext = e.NextThinkTime;
		e.NextThinkTime = double.NegativeInfinity;
		try { e.ThinkClient(); }
		catch ( Exception ex ) { world.Log?.Invoke( $"ENT:Think (CLIENT) of {e.ClassName} failed: {ex.Message}" ); }
		clientNextThink[e] = e.NextThinkTime == double.NegativeInfinity ? world.CurTime + Entity.DefaultThinkInterval : e.NextThinkTime;
		e.NextThinkTime = serverNext;
	}

	static void Mirror( WireEntDevice d, BaseWireEntity e )
	{
		var data = e.GetOverlayData();
		d.SetOverlayText( data != null && data.TryGetValue( "txt", out var t ) && t != null ? Lua.ToStr( t ) : "" );
	}

	/// <summary>
	/// The server's WireLib.AddNotify reaches the player: net "wire_addnotify" (string, type, duration, sound) sent to one player ends in the client's
	/// notification there (wireshared.lua CLIENT net.Receive), a broadcast (no player) on every client; the engine player shows it.
	/// </summary>
	void OnNet( string name, Entity? ply, IReadOnlyList<object?> args )
	{
		if ( name is "wire_camera_controller_toggle" or "wire_camera_controller_sync" ) { CameraNet( name, ply, args ); return; }
		if ( name != "wire_addnotify" || args.Count < 3 ) return;
		var to = ply == null ? world.Game?.GetAllPlayers() ?? Array.Empty<IGamePlayer>() : ply.Backing is IGamePlayer p ? new[] { p } : Array.Empty<IGamePlayer>();
		foreach ( var t in to ) t.AddNotify( Lua.ToStr( args[0] ), Convert.ToInt32( args[1] ), Convert.ToDouble( args[2] ) );
	}

	/// <summary>
	/// The camera controller's net messages (SyncSettings, SyncPositions) reach the player: the engine layer's camera (IGameWorld.CameraSettings / CameraPositions)
	/// is the client half. The values come in the order the Lua writes them.
	/// </summary>
	void CameraNet( string name, Entity? ply, IReadOnlyList<object?> args )
	{
		if ( ply?.Backing is not IGamePlayer p ) return;
		var i = 0;
		bool Bit() => args[i++] is true;
		double Num() => Convert.ToDouble( args[i++] );
		GameCameraState Positions( GameCameraState st )
		{
			st.Position = new Vec3( Num(), Num(), Num() );
			st.Angle = new Ang( Num(), Num(), Num() );
			st.UnRoll = Bit();
			st.Distance = Math.Clamp( Num(), -16000, 16000 );
			st.MaxDistance = Num();
			var id = Convert.ToInt32( args[i++] );
			st.Parent = id != -1 ? world.Game?.GetEntity( id ) : null;
			return st;
		}
		if ( name == "wire_camera_controller_toggle" )
		{
			var enable = Bit();
			if ( args[i++] is not Entity { Backing: { } cam } ) return;
			GameCameraState? st = null;
			if ( args.Count > i )
				st = Positions( new GameCameraState
				{
					ParentLocal = Bit(), AutoMove = Bit(), FreeMove = Bit(), LocalMove = Bit(), AllowZoom = Bit(), AutoUnclip = Bit(),
					AutoUnclipIgnoreWater = Bit(), DrawPlayer = Bit(), DrawParent = Bit(),
				} );
			world.Game?.CameraSettings( new[] { p }, cam, enable, st );
		}
		else
		{
			if ( args[i++] is not Entity { Backing: { } cam } ) return;
			world.Game?.CameraPositions( new[] { p }, cam, Positions( new GameCameraState() ) );
		}
	}

	/// <summary>util.Effect("balloon_pop", effectdata) of the balloon deployer: the engine plays it at the origin. The other effects belong to the hosts of their own families.</summary>
	void OnEffect( string name, EffectData ed )
	{
		if ( name == "balloon_pop" ) world.Game?.Effect( name, ed.Origin );
	}

	void OnEmitSound( Entity e, string path, double level, double pitch )
	{
		if ( owners.ContainsKey( e ) ) e.Backing?.EmitSound( path, (int)level, pitch, null );
	}

	/// <summary>Wire_CreateInputs / WireLib.AdjustOutputs ... called after the spawn (Setup changes the ports).</summary>
	void OnWirePorts( Entity e, bool outputs, bool adjust )
	{
		if ( !owners.TryGetValue( e, out var d ) ) return;
		if ( outputs ) { if ( adjust ) WireLib.AdjustOutputs( d, e.WireOutputNames ); else WireLib.CreateOutputs( d, e.WireOutputNames ); }
		else { if ( adjust ) WireLib.AdjustInputs( d, e.WireInputNames ); else WireLib.CreateInputs( d, e.WireInputNames ); }
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || d.Outputs?.TryGetValue( name, out var port ) != true ) return;
		if ( port!.Type == "ENTITY" ) { WireLib.TriggerOutput( d, name, WireEntityRef.Of( (value as Entity)?.Backing ) ); return; } // the device carries the engine entity
		if ( port.Type == "ARRAY" && value is List<object?> arr ) // a Lua table of entities: the device carries the engine entities
		{
			WireLib.TriggerOutput( d, name, arr.Select( x => x is Entity en ? (object)WireEntityRef.Of( en.Backing ) : x! ).ToList() );
			return;
		}
		if ( port.Type is "VECTOR2" or "VECTOR4" && value is System.Collections.IList l ) // the Lua table {x, y[, z, w]}: the device carries double[] (a nil element is 0)
		{
			WireLib.TriggerOutput( d, name, l.Cast<object?>().Select( x => x == null ? 0.0 : Convert.ToDouble( x ) ).ToArray() );
			return;
		}
		if ( port.Type != "NORMAL" || value is not (null or bool or IConvertible) ) { WireLib.TriggerOutput( d, name, value! ); return; }
		WireLib.TriggerOutput( d, name, value is bool b ? (b ? 1.0 : 0.0) : Convert.ToDouble( value ?? 0.0 ) );
	}
}
