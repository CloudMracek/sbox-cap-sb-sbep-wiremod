using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Wire.Gmod;

namespace Wire.Cap.Stargate;

/// <summary>
/// The client realm of the gates and DHDs on one machine. The scripted entities of the server (<see cref="GateHost"/>) are replicated as
/// <see cref="PartState"/> text; this world makes the clientside entity of each (the class registered as "&lt;class&gt;#cl" when the Lua has a
/// cl_init.lua, the plain entity otherwise: prop_dynamic_override, func_rotating), runs their Think every frame and calls ENT:Draw on the
/// visible ones. What Draw / Think ask for (Entity:DrawModel, render.SetMaterial + render.DrawSprite, DynamicLight, EmitSound) is recorded
/// by the shim (<see cref="GmodWorld.RenderCalls"/>, <see cref="GmodWorld.DynamicLights"/>); the engine layer replays it.
/// </summary>
public sealed class GateClient
{
	readonly WireWorld wire;
	readonly GmodWorld gw;
	readonly Dictionary<int, Entity> byId = new();
	readonly Dictionary<int, string> applied = new();
	/// <summary>The last server state of each part, to apply only what changed on the server (the client's own NoDraw, colour and alpha stay).</summary>
	readonly Dictionary<int, PartState> appliedState = new();
	readonly Dictionary<int, List<int>> deviceIds = new();
	/// <summary>The networked entity references of each entity (key, id): resolved again whenever an entity appears or goes.</summary>
	readonly Dictionary<int, List<(string Key, int Target)>> refs = new();
	bool refsDirty;

	public GateClient( IGameWorld? game, Func<IGameEntity?>? localPlayer = null )
	{
		var previous = GmodWorld.CurrentOrNull; // made on first use, which may be a net message of the server in place (see GmodWorld.EnterFrom)
		wire = new WireWorld { Game = game };
		gw = GateHost.RegisterAll( wire );
		gw.Enter();
		try { Load( localPlayer ); }
		finally { GmodWorld.Restore( previous ); }
	}

	void Load( Func<IGameEntity?>? localPlayer )
	{
		gw.IsClient = true;
		StarGateKeyBoard.LoadClient(); // the file level of stargate/client/keyboard.lua
		gw.EnableClientEffects();
		if ( localPlayer != null ) gw.LocalPlayerProvider = () => gw.Wrap( localPlayer()! );
		gw.OnEmitSound += ( e, path, level, pitch ) => Sound?.Invoke( e, path, level, pitch );
		// Player:ConCommand / net.SendToServer of the client go to the server (the engine layer's channel)
		gw.ForwardConCommand = ( cmd, args ) => ConCommandToServer?.Invoke( cmd, args );
		gw.OnNet += ( name, target, args ) => { if ( target == null ) NetToServer?.Invoke( name, NetWire.Encode( args ) ); };
		DTextEntry.Register(); // the file level of garrysmod/lua/vgui/dtextentry.lua (GMod loads its vgui folder before the addons)
		Wire.Gmod.Gmod.RegisterDermaMenus(); // the file level of garrysmod/lua/derma/derma_menus.lua
		StargateMenus.Load(); // the file level of lua/stargate/vgui/stargatemenus.lua (and vgui/init.lua)
		GmodLightCl.Register( gw ); // gamemodes/sandbox/entities/entities/gmod_light.lua (CLIENT), the lamp of brazier and goauld_ramp
		Wire.Cap.Effects.EffectClasses.Load( gw ); // lua/effects/*.lua: GMod registers the EFFECT tables on the client, where util.Effect runs them
		Wire.Cap.Rings.TransportCore.Load( gw ); // lua/effects/transportcore.lua, the light of a ring teleport
		Wire.Cap.Rings.RingBase.LoadClient(); // the file level of entities/ring_base/cl_init.lua: the white flash of a ring teleport
	}

	/// <summary>A console command of this client for the server: (cmd, args).</summary>
	public event Action<string, string[]>? ConCommandToServer;
	/// <summary>net.SendToServer of this client: (name, the values as <see cref="NetWire"/> text).</summary>
	public event Action<string, string>? NetToServer;

	/// <summary>The entity of a server EntIndex on this client (NULL when it has none).</summary>
	Entity? ByIndex( int index ) => byId.Values.FirstOrDefault( e => e.IsValid() && e.EntIndex() == index ) ?? GmodGlobals.Entity( index );

	/// <summary>net.Send / net.Broadcast of the server reached this machine: the client net.Receive handler reads the values.</summary>
	public void ReceiveNet( string name, string payload )
	{
		var previous = gw.EnterFrom(); // on the host the server's net.Send runs here in place (see GmodWorld.EnterFrom)
		try { gw.ReceiveNetClient( name, NetWire.Decode( payload, ByIndex ) ); }
		catch ( Exception ex ) { wire.Log?.Invoke( $"net.Receive {name} failed: {ex.Message}" ); }
		finally { GmodWorld.Restore( previous ); }
	}

	/// <summary>A usermessage of the server reached this machine: the usermessage.Hook function reads the values.</summary>
	public void ReceiveUmsg( string name, string payload )
	{
		var previous = gw.EnterFrom();
		try { gw.RunUserMessage( name, NetWire.Decode( payload, ByIndex )! ); }
		catch ( Exception ex ) { wire.Log?.Invoke( $"usermessage {name} failed: {ex.Message}" ); }
		finally { GmodWorld.Restore( previous ); }
	}

	/// <summary>
	/// util.Effect of the server reached this machine: the EFFECT table of that name runs here (EFFECT:Init with the data, then Think and
	/// Render every frame). Names the client has no EFFECT for do nothing, as in GMod.
	/// GMod's client reads the entities of a server update before the effects (temp entities) of the same tick, so an effect always finds the
	/// entity the server just made (eventhorizon_open names the new event_horizon). Here the effect and the parts of the device travel apart, so an
	/// effect naming an entity this client does not have yet waits until <see cref="Apply"/> makes it, at most <see cref="EffectWait"/> seconds,
	/// and then runs with what there is.
	/// </summary>
	public void ReceiveEffect( string name, string payload )
	{
		var previous = gw.EnterFrom();
		try
		{
			if ( EntityIndexOf( payload ) is int index && !Known( index ) )
			{
				pendingEffects.Add( (name, payload, index, gw.CurTime + EffectWait) );
				return;
			}
			RunEffect( name, payload );
		}
		finally { GmodWorld.Restore( previous ); }
	}

	/// <summary>How long an effect waits for its entity (<see cref="ReceiveEffect"/>).</summary>
	public const double EffectWait = 1;
	readonly List<(string Name, string Payload, int Index, double Until)> pendingEffects = new();

	/// <summary>The EntIndex of EffectData.Entity in the payload, null for NULL.</summary>
	static int? EntityIndexOf( string payload )
	{
		int? index = null;
		NetWire.Decode( payload, i => { index = i; return null; } );
		return index is > 0 ? index : null;
	}

	/// <summary>The entity of the index is on this client (a part of a device, or what the engine layer answers for, a player ...).</summary>
	bool Known( int index ) => ByIndex( index ) is { } e && e.IsValid();

	/// <summary>The effects whose entity arrived (or that waited long enough) run now, in the order they came.</summary>
	void RunPendingEffects()
	{
		if ( pendingEffects.Count == 0 ) return;
		var now = gw.CurTime;
		foreach ( var p in pendingEffects.ToArray() )
		{
			if ( !Known( p.Index ) && now < p.Until ) continue;
			pendingEffects.Remove( p );
			RunEffect( p.Name, p.Payload );
		}
	}

	void RunEffect( string name, string payload )
	{
		try
		{
			var v = NetWire.Decode( payload, ByIndex )!;
			var d = new EffectData
			{
				Origin = (Vec3)v[0]!, Start = (Vec3)v[1]!, Normal = (Vec3)v[2]!,
				Magnitude = Convert.ToDouble( v[3], CultureInfo.InvariantCulture ), Scale = Convert.ToDouble( v[4], CultureInfo.InvariantCulture ),
				Radius = Convert.ToDouble( v[5], CultureInfo.InvariantCulture ), Entity = v[6] as Entity, Flags = Convert.ToInt32( v[7], CultureInfo.InvariantCulture ),
				Angles = (Ang)v[8]!,
			};
			gw.StartClientEffect( name, d );
		}
		catch ( Exception ex ) { wire.Log?.Invoke( $"util.Effect {name} failed: {ex.Message}" ); }
	}

	public GmodWorld World => gw;
	/// <summary>Entity:EmitSound of a clientside entity: (entity, path, level, pitch).</summary>
	public event Action<Entity, string, double, double>? Sound;

	/// <summary>The clientside entity by the id of its <see cref="PartState"/>.</summary>
	public Entity? Get( int id ) => byId.TryGetValue( id, out var e ) && e.IsValid() ? e : null;
	/// <summary>The ids of the entities of the device (its root first).</summary>
	public IReadOnlyList<int> IdsOf( int rootId ) => deviceIds.TryGetValue( rootId, out var l ) ? l : Array.Empty<int>();
	public IEnumerable<Entity> Entities => byId.Values.Where( e => e.IsValid() );
	public bool IsRoot( Entity e ) => e.EntIndex() is var i && byId.TryGetValue( -( i + 1 ), out var r ) && r == e;

	/// <summary>The device is told its state again: entities that are new are made, the ones that changed take the new state, the ones that went are removed.</summary>
	public void Apply( string parts, string rolls )
	{
		gw.Enter();
		var states = PartState.DecodeAll( parts );
		if ( states.Count == 0 ) return;
		var key = states[0].Id;
		var ids = deviceIds.TryGetValue( key, out var l ) ? l : deviceIds[key] = new List<int>();
		// entities that went
		foreach ( var id in ids.Where( id => states.All( s => s.Id != id ) ).ToArray() ) Drop( id, ids );
		// entities that are new (first, so every parent and every networked reference can be found)
		foreach ( var s in states )
		{
			if ( byId.ContainsKey( s.Id ) ) continue;
			// the class of the cl_init.lua when there is one; the engine's own func_rotating; any other entity (prop_dynamic_override ...) is a plain model on the client
			var e = gw.Create( gw.HasClass( s.Class + "#cl" ) ? s.Class + "#cl" : s.Class == "func_rotating" ? s.Class : "" );
			e.ClassName = s.Class;
			e.Index = s.Id < 0 ? -s.Id - 1 : s.Id;
			byId[s.Id] = e;
			ids.Add( s.Id );
			refsDirty = true;
		}
		// the state of the ones that changed
		var fresh = new List<Entity>();
		foreach ( var s in states )
		{
			var line = s.Encode();
			var isNew = !applied.ContainsKey( s.Id );
			if ( !isNew && applied[s.Id] == line ) continue;
			applied[s.Id] = line;
			appliedState.TryGetValue( s.Id, out var prev );
			appliedState[s.Id] = s;
			Update( byId[s.Id], s, isNew ? null : prev );
			if ( isNew ) fresh.Add( byId[s.Id] );
		}
		ResolveRefs();
		// ENT:Initialize of the new clientside entities (the parents first, as the server made them)
		foreach ( var e in fresh ) e.Initialize();
		SetRolls( rolls );
		RunPendingEffects();
	}

	void Drop( int id, List<int> ids )
	{
		ids.Remove( id );
		applied.Remove( id );
		appliedState.Remove( id );
		refs.Remove( id );
		if ( byId.Remove( id, out var e ) ) e.Remove();
		refsDirty = true;
	}

	/// <summary>The device is gone.</summary>
	public void Remove( int rootId )
	{
		gw.Enter();
		if ( !deviceIds.Remove( rootId, out var ids ) ) return;
		foreach ( var id in ids.ToArray() ) Drop( id, ids );
	}

	/// <summary>
	/// Net update of one part: GMod's network tables send a variable when it changed on the server, so the fields the client Lua set itself
	/// (SetNoDraw and SetColor of the eventhorizon_collapse effect on its parent, a skin ...) are not written back by an unrelated change of
	/// the server entity. <paramref name="prev"/> is the state of the last update, null for a new part (everything is written).
	/// </summary>
	void Update( Entity e, PartState s, PartState? prev )
	{
		if ( prev == null || prev.Model != s.Model ) e.SetModel( s.Model );
		if ( prev == null || prev.Skin != s.Skin ) e.SetSkin( s.Skin );
		if ( prev == null || prev.Color.R != s.Color.R || prev.Color.G != s.Color.G || prev.Color.B != s.Color.B || prev.Color.A != s.Color.A ) e.__SetColor( s.Color );
		if ( prev == null || prev.Material != s.Material ) e.__SetMaterial( s.Material );
		if ( prev == null || prev.RenderMode != s.RenderMode ) e.__SetRenderMode( s.RenderMode );
		if ( prev == null || prev.NoDraw != s.NoDraw ) e.NoDraw = s.NoDraw;
		if ( prev == null || prev.Anim != s.Anim || prev.AnimSeq != s.AnimSeq ) { e.AnimName = s.Anim; e.AnimSeq = s.AnimSeq; }
		if ( prev == null || !prev.KeyValues.SequenceEqual( s.KeyValues ) )
		{
			e.KeyValues.Clear();
			foreach ( var (k, v) in s.KeyValues ) e.KeyValues[k] = v;
		}
		var r = new List<(string, int)>();
		foreach ( var (k, t) in s.Nw )
		{
			if ( t.Length > 0 && t[0] == 'e' ) { r.Add( (k, int.Parse( t.AsSpan( 1 ), NumberStyles.Integer, CultureInfo.InvariantCulture )) ); continue; }
			if ( prev != null && prev.Nw.TryGetValue( k, out var old ) && old == t ) continue;
			e.SetNWRaw( k, PartState.DecodeNw( t, _ => null ) );
		}
		refs[s.Id] = r;
		refsDirty = true;
		if ( prev != null && prev.Parent == s.Parent && prev.Pos.Equals( s.Pos ) && prev.Ang.Equals( s.Ang ) ) return;
		if ( s.Parent != 0 && byId.TryGetValue( s.Parent, out var p ) ) e.SetLocalPose( p, s.Pos, s.Ang );
		else if ( s.Parent == 0 && s.Id > 0 ) { e.SetPos( s.Pos ); e.SetAngles( s.Ang ); }
	}

	void ResolveRefs()
	{
		if ( !refsDirty ) return;
		refsDirty = false;
		foreach ( var (id, l) in refs )
			if ( byId.TryGetValue( id, out var e ) )
				foreach ( var (k, t) in l ) e.SetNWRaw( k, t != 0 && byId.TryGetValue( t, out var target ) ? target : null );
	}

	/// <summary>The roll of the func_rotating entities (the motor runs on the server).</summary>
	public void SetRolls( string rolls )
	{
		foreach ( var item in rolls.Split( ';', StringSplitOptions.RemoveEmptyEntries ) )
		{
			var c = item.Split( ':' );
			if ( int.TryParse( c[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var id ) && byId.TryGetValue( id, out var e ) )
				e.MotorRoll = double.Parse( c[1], NumberStyles.Float, CultureInfo.InvariantCulture );
		}
	}

	/// <summary>The engine places the device (its entity) on every machine.</summary>
	public void SetRootPose( int rootId, Vec3 pos, Ang ang )
	{
		if ( !byId.TryGetValue( rootId, out var e ) ) return;
		e.SetPos( pos );
		e.SetAngles( ang );
	}

	static bool Visible( Entity e ) => e.IsValid() && !e.NoDraw && e.GetRenderMode() != 10 && !( e.KeyValues.TryGetValue( "rendermode", out var rm ) && rm == "10" ); // kRenderNone

	/// <summary>
	/// One client frame: the clock and the timers, ENT:Think of every clientside entity, the client effects, then ENT:Draw of the visible ones in the order they were made.
	/// The calls the Lua made are in <see cref="GmodWorld.RenderCalls"/> and <see cref="GmodWorld.DynamicLights"/> until the next frame.
	/// </summary>
	public void Frame( double now, double frameTime )
	{
		gw.Enter();
		gw.RenderCalls.Clear();
		gw.DynamicLights.Clear();
		wire.TickInterval = frameTime;
		wire.SetTime( now );
		wire.Tick(); // timers, then Think of the entities (the shim's own Think hook)
		RunPendingEffects();
		gw.RunEffects( frameTime );
		foreach ( var e in byId.OrderBy( kv => kv.Key ).Select( kv => kv.Value ).ToArray() )
		{
			if ( !Visible( e ) ) continue;
			try { e.Draw(); }
			catch ( Exception ex ) { wire.Log?.Invoke( $"ENT:Draw of {e.ClassName} failed: {ex.Message}" ); }
		}
		// GAMEMODE:HUDPaint, after the world is drawn: the surface calls of the hooks are kept for the engine layer's HUD
		hudCalls.Clear();
		var old = vgui.PaintCalls;
		vgui.PaintCalls = hudCalls;
		try { hook.Call( "HUDPaint" ); }
		catch ( Exception ex ) { wire.Log?.Invoke( $"HUDPaint failed: {ex.Message}" ); }
		finally { vgui.PaintCalls = old; }
	}

	readonly List<RenderCall> hudCalls = new();
	/// <summary>The surface calls (DrawRect ...) the HUDPaint hooks made this frame, in screen pixels of ScrW() x ScrH().</summary>
	public IReadOnlyList<RenderCall> HudCalls => hudCalls;

	public IReadOnlyList<RenderCall> RenderCalls => gw.RenderCalls;
	public IReadOnlyList<DLight> DynamicLights => gw.DynamicLights;
	/// <summary>The live particles the client Lua added (ParticleEmitter:Add), for the engine layer to draw.</summary>
	public IReadOnlyList<Wire.Gmod.Particle> Particles => gw.Particles;
	/// <summary>CurTime of the client world (the particles' ages are measured against it).</summary>
	public double CurTime => gw.CurTime;
}
