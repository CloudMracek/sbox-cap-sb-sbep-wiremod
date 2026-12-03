using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap.Transport;

/// <summary>
/// The engine glue of the translated transporters: puts the scripted <see cref="AtlantisTransporter"/> (atlantis_transporter) and
/// <see cref="Transporter"/> (transporter) on top of the engine devices of a world (<see cref="GmodWorld.Attach{T}"/>), forwards the wire inputs,
/// maps the shim's events to the engine (wire outputs, <see cref="CapFxBus"/> "atl_start" / "asgard_tp", notifications of the SendLua strings).
/// The transport itself is the Lua translation (transporter.lua, atlantis_transporter/*), not a simulation here.
/// </summary>
public sealed class TransportHost
{
	const string Key = "cap.transport.host";
	readonly WireWorld world;
	public readonly GmodWorld Gm;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, AtlantisTransporter> atl = new();
	readonly Dictionary<CapEntityDevice, Transporter> asgard = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();
	/// <summary>What the device fields held when last pushed to / pulled from the scripted entity (the device edits the name, the Lua net receiver edits the entity).</summary>
	readonly Dictionary<CapEntityDevice, (string Name, string Group, bool Priv, bool Loc)> synced = new();

	TransportHost( WireWorld w )
	{
		world = w;
		// One GmodWorld per WireWorld: the other translated hosts share it through the same key.
		Gm = GmodWorld.For( w );
		Gm.Enter();
		AtlantisTransporter.Register( Gm );
		AtlantisTransporterDoors.Register( Gm );
		CapDoorsContr.Register( Gm );
		Transporter.Register( Gm );
		Gm.OnSetWire += OnSetWire;
		Gm.OnEmitSound += OnEmitSound;
		Gm.OnSoundAt += OnSoundPlay;
		Gm.OnUmsg += OnUmsg;
		w.AddThinkHook( Key, Tick );
	}

	public static TransportHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (TransportHost)h;
		var host = new TransportHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.Kind == CapKind.AtlTransporter || d.ClassName == "transporter";

	public bool Live => world.Game != null;
	/// <summary>Jammers are tracked too (CapEntityDevice asks); the translated transporter finds them through the engine itself (ents.FindInSphere / CapDeviceOf).</summary>
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }

	public void Untrack( CapEntityDevice d )
	{
		devices.Remove( d );
		synced.Remove( d );
		Gm.Enter();
		if ( atl.Remove( d, out var a ) ) { owners.Remove( a ); if ( a.IsValid() ) a.Remove(); }
		if ( asgard.Remove( d, out var t ) ) { owners.Remove( t ); if ( t.IsValid() ) t.Remove(); }
	}

	public AtlantisTransporter? NodeOf( CapEntityDevice d ) { Sync(); return atl.TryGetValue( d, out var n ) ? n : null; }
	public Transporter? AsgardOf( CapEntityDevice d ) { Sync(); return asgard.TryGetValue( d, out var a ) ? a : null; }

	// ENT:TriggerInput names of atlantis_transporter/init.lua (the wire inputs the Lua handles)
	static readonly HashSet<string> atlInputs = new() { "Teleport", "Destination", "Toggle Doors", "Disable Dial Menu", "Disable Edit Menu", "Should be closed", "Disable auto-open", "Disable auto-close", "Lock Doors", "Lock Console" };
	static readonly HashSet<string> asgardInputs = new() { "Origin", "Dest", "Origin X", "Origin Y", "Origin Z", "Dest X", "Dest Y", "Dest Z", "Teleport Everything", "Send", "Retrieve" };

	/// <summary>ICapDevice.AtlTeleport: the dial menu sets the destination (net "atlantis_transport", bit 1) and teleports.</summary>
	public bool AtlTeleport( CapEntityDevice d )
	{
		var a = NodeOf( d );
		if ( a == null ) return false;
		Gm.Enter();
		PushState( d, a );
		a.Destination = d.AtlDest;
		a.Teleport();
		d.Busy = a.Busy;
		return a.Busy;
	}

	/// <summary>Wire inputs of both transporters (ENT:TriggerInput of the translation); true when the name was one of theirs.</summary>
	public bool Input( CapEntityDevice d, string name, object value )
	{
		Gm.Enter();
		if ( d.Kind == CapKind.AtlTransporter )
		{
			var a = NodeOf( d );
			if ( a == null || !atlInputs.Contains( name ) ) return false;
			if ( name == "Destination" ) d.AtlDest = value as string ?? "";
			WireLib.TriggerInput( a, name, value ); // the wire layer sets the port's Value, then ENT:TriggerInput
			d.Busy = a.Busy; d.OpenFlag = a.IsDoorsOpen();
			return true;
		}
		var t = AsgardOf( d );
		if ( t == null || !asgardInputs.Contains( name ) ) return false;
		WireLib.TriggerInput( t, name, value ); // the wire layer sets the port's Value, then ENT:TriggerInput
		return true;
	}

	/// <summary>The "Send" / "Retrieve" of the Asgard transporter: ENT:Teleport(from, to, ply).</summary>
	public bool AsgardTeleport( CapEntityDevice d, Vec3 from, Vec3 to )
	{
		var t = AsgardOf( d );
		if ( t == null ) return false;
		Gm.Enter();
		asgardFired = false;
		currentAsgard = d;
		try { t.Teleport( from, to, Gm.WrapOrNull( d.Ply ) ); } finally { currentAsgard = null; }
		return asgardFired;
	}

	bool asgardFired;

	void Tick()
	{
		if ( !Live ) return;
		AdoptScripted();
		Sync();
	}

	/// <summary>An atlantis_transporter the gatespawner made with ents.Create: the engine stands a device on it (<see cref="ScriptedAdoption"/>), the Lua entity (and its doors) stay.</summary>
	void AdoptScripted()
	{
		Gm.Enter();
		foreach ( var (e, d) in ScriptedAdoption.Stand( world, Gm, new[] { "atlantis_transporter" }, owners.ContainsKey ) )
		{
			if ( e is not AtlantisTransporter a ) continue;
			atl[d] = a; owners[a] = d;
			d.AtlNameValue = a.TName; d.AtlGroupValue = a.TGroup; d.AtlPriv = a.TPrivate; d.AtlLoc = a.TLocal;
			synced[d] = (a.TName, a.TGroup, a.TPrivate, a.TLocal);
		}
	}

	void Sync()
	{
		if ( !Live ) return;
		Gm.Enter();
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in new List<CapEntityDevice>( atl.Keys ) ) if ( !d.IsValid ) Untrack( d );
		foreach ( var d in new List<CapEntityDevice>( asgard.Keys ) ) if ( !d.IsValid ) Untrack( d );
		foreach ( var d in devices )
		{
			if ( d.GameEntity is not { IsValid: true } e ) continue;
			if ( d.Kind == CapKind.AtlTransporter )
			{
				if ( !atl.TryGetValue( d, out var a ) && Gm.MadeOn( e ) is AtlantisTransporter madeA )
				{
					atl[d] = a = madeA; owners[a] = d; // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
					synced[d] = (a.TName, a.TGroup, a.TPrivate, a.TLocal);
				}
				if ( a == null )
				{
					a = Gm.Attach<AtlantisTransporter>( "atlantis_transporter", e );
					atl[d] = a; owners[a] = d;
					a.Owner = Gm.WrapOrNull( d.Ply );
					a.Spawn(); // ENT:Initialize
					a.CreateDoors( a.Owner ); // ENT:SpawnFunction's e:CreateDoors(p); e:OnReloaded()
					a.OnReloaded();
					if ( d.AtlGroupValue.Length > 0 ) a.TGroup = d.AtlGroupValue;
					synced[d] = (a.TName, a.TGroup, a.TPrivate, a.TLocal);
				}
				PushState( d, a );
				d.Busy = a.Busy;
				d.OpenFlag = a.IsDoorsOpen();
			}
			else if ( d.ClassName == "transporter" )
			{
				if ( !asgard.TryGetValue( d, out var t ) && Gm.MadeOn( e ) is Transporter madeT ) { asgard[d] = t = madeT; owners[t] = d; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
				if ( t == null )
				{
					t = Gm.Attach<Transporter>( "transporter", e );
					asgard[d] = t; owners[t] = d;
					t.Owner = Gm.WrapOrNull( d.Ply );
					t.Spawn(); // ENT:Initialize
				}
			}
		}
	}

	/// <summary>The device's name / group / private / local (set from the tools and the console) reach the scripted entity through its own setters; what the entity changed (its net receiver) comes back.</summary>
	void PushState( CapEntityDevice d, AtlantisTransporter a )
	{
		if ( !synced.TryGetValue( d, out var s ) ) s = (a.TName, a.TGroup, a.TPrivate, a.TLocal);
		if ( d.AtlNameValue != s.Name ) { a.SetAtlName( d.AtlNameValue ); }
		if ( d.AtlGroupValue.Length > 0 && d.AtlGroupValue != s.Group ) { a.SetAtlGrp( d.AtlGroupValue ); }
		if ( d.AtlPriv != s.Priv ) a.SetAtlPrivate( d.AtlPriv );
		if ( d.AtlLoc != s.Loc ) a.SetAtlLocal( d.AtlLoc );
		d.AtlNameValue = a.TName; d.AtlGroupValue = a.TGroup; d.AtlPriv = a.TPrivate; d.AtlLoc = a.TLocal;
		synced[d] = (a.TName, a.TGroup, a.TPrivate, a.TLocal);
	}

	// ---- the shim's events to the engine ----

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) ) return;
		double v = value switch { bool b => b ? 1.0 : 0.0, int i => i, double x => x, _ => 0.0 };
		if ( e is AtlantisTransporter && name == "Active" )
		{
			d.ActiveFlag = v != 0;
			if ( v != 0 ) d.Teleports++;
		}
		if ( d.HasPort( name, true ) ) WireLib.TriggerOutput( d, name, value is string s ? s : v );
	}

	void OnEmitSound( Entity e, string path, double level, double pitch )
	{
		// ENT:EmitSound of the Atlantis transporter: the sound with the path and pitch of the Lua ("snd:"), and at both ends of a transport the energy flash of CapFx "atl_start".
		if ( e is AtlantisTransporter && owners.TryGetValue( e, out var d ) )
		{
			CapFxBus.For( world ).Raise( d, "snd:" + path, e.GetPos(), default, pitch / 100 );
			if ( path.EndsWith( "atlantis_transport.wav", StringComparison.OrdinalIgnoreCase ) ) CapFxBus.For( world ).Raise( d, "atl_start", e.GetPos() );
		}
	}

	Vec3? asgardFrom;

	void OnSoundPlay( string path, Vec3 pos, double level, double pitch )
	{
		// sound.Play(rnds, from) then sound.Play(rnds, to) of Transporter:Teleport: the pair is one teleport (CapFx "asgard_tp": a = from, b = to).
		if ( !path.StartsWith( "tech/asgard_", StringComparison.OrdinalIgnoreCase ) ) return;
		if ( asgardFrom is not { } from ) { asgardFrom = pos; return; }
		asgardFrom = null;
		asgardFired = true;
		// the source is the device that was told to teleport; a teleport from the Lua's own entry points (net receiver, Use) uses the first one
		var src = currentAsgard;
		if ( src == null ) foreach ( var d in asgard.Keys ) { src = d; break; }
		if ( src != null ) CapFxBus.For( world ).Raise( src, "asgard_tp", from, pos );
	}

	CapEntityDevice? currentAsgard;

	static readonly Regex notifyRx = new( @"AddNotify\(SGLanguage\.GetMessage\(""(\w+)""\),\s*NOTIFY_(\w+),\s*(\d+)\)", RegexOptions.Compiled );

	void OnUmsg( string name, Entity? ply, IReadOnlyList<object> args )
	{
		// ply:SendLua("GAMEMODE:AddNotify(SGLanguage.GetMessage(key), NOTIFY_*, secs); surface.PlaySound(...)"): the player's hint popup.
		if ( name != "SendLua" || ply?.Backing?.GetPlayer() is not { } p || args.Count == 0 || args[0] is not string code ) return;
		var m = notifyRx.Match( code );
		if ( !m.Success ) return;
		p.AddNotify( SGLanguage.GetMessage( m.Groups[1].Value ), m.Groups[2].Value == "ERROR" ? 1 : 0, double.Parse( m.Groups[3].Value ) );
	}
}
