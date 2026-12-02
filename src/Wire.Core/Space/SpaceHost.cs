using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space.Caf;
using Wire.Space.Ent;

namespace Wire.Space;

/// <summary>
/// The engine glue of Spacebuild. The Lua entities (Space/Ent and Space/Sb, 1:1 of lua/entities/*) run on the GMod shim
/// (<see cref="GmodWorld"/>); this host stands each spawned <see cref="SpaceDevice"/> on one scripted entity (<see cref="GmodWorld.Attach(string, IGameEntity)"/>),
/// and turns what the translated code raises (sounds, wire outputs) into wire outputs and engine sounds. It contains no Spacebuild logic.
/// Without a game world the scripted entity is made at once (ents.Create + Spawn); with one, once the engine entity exists.
/// </summary>
public sealed class SpaceHost
{
	const string Key = "space.host";
	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<SpaceDevice> devices = new();
	readonly Dictionary<SpaceDevice, Entity> scripted = new();
	readonly Dictionary<Entity, SpaceDevice> owners = new();
	/// <summary>GAP: the Lua sets fields on the entity between ents.Create and :Spawn(); the host spawns the scripted entity itself, so a tool leaves what it sets here by class name (run once, just before the Spawn).</summary>
	public readonly Dictionary<string, Action<Entity>> PreSpawn = new();

	SpaceHost( WireWorld w )
	{
		world = w;
		gw = GmodWorld.For( w );
		CAF2.Of( w );
		gw.OnEmitSound += OnEmitSound;
		gw.OnSetWire += OnSetWire;
		gw.OnWirePorts += OnWirePorts;
		// hook.Run( "KeyPress", ply, key ) / hook.Run( "KeyRelease", ply, key ): the engine layer's key events reach the hooks of the shim
		if ( w.Globals.TryAdd( "gmod.hook.KeyPress", true ) ) // the GateHost registers the same for the world, with its Publish
			w.Hooks.OnKey( "gmod.hook.KeyPress", ( ply, inKey, down ) =>
			{
				gw.Enter();
				hook.Call( down ? "KeyPress" : "KeyRelease", gw.Wrap( ply ), (double)inKey );
			} );
		w.AddThinkHook( Key, Sync );
	}

	public static SpaceHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (SpaceHost)h;
		var host = new SpaceHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public void Track( SpaceDevice d )
	{
		if ( !devices.Contains( d ) ) devices.Add( d );
		if ( world.Game == null ) Sync();
	}

	public void Untrack( SpaceDevice d )
	{
		devices.Remove( d );
		if ( scripted.Remove( d, out var e ) )
		{
			owners.Remove( e );
			gw.Enter();
			if ( e.IsValid() ) e.Remove(); // ENT:OnRemove of the scripted entity
		}
	}

	public Entity? EntityOf( SpaceDevice d ) { Sync(); return scripted.TryGetValue( d, out var e ) ? e : null; }
	public SpaceDevice? OwnerOf( Entity e ) => owners.TryGetValue( e, out var d ) ? d : null;

	/// <summary>ENT:TriggerInput(name, value) of the scripted entity.</summary>
	public void WireInput( SpaceDevice d, string name, object? value )
	{
		if ( EntityOf( d ) is not { } e ) return;
		gw.Enter();
		// the wire layer sets the port's Value, then ENT:TriggerInput (a function set on the instance, autorun/inputs.lua, answers before the class method)
		WireLib.TriggerInput( e, name, value );
	}

	/// <summary>ENT:Use(ply).</summary>
	public void Use( SpaceDevice d, IGamePlayer? ply )
	{
		if ( ply == null || EntityOf( d ) is not { } e ) return;
		gw.Enter();
		e.Use( gw.Wrap( ply ) );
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
			scripted.Remove( d, out var gone ); owners.Remove( gone! );
			d.Remove();
		}
		foreach ( var d in devices.ToList() )
		{
			if ( scripted.ContainsKey( d ) ) continue;
			Entity e;
			if ( world.Game == null ) e = (gw.EntsCreate ?? gw.Create)( d.ClassName ); // ents.Create(class), CAF's override included
			else if ( d.GameEntity is { IsValid: true } ge )
			{
				e = gw.Attach( d.ClassName, ge );
				if ( gw.EntsCreate != null ) CAF2.Of( world ).EntsCreated( e ); // the engine made the entity: the tail of CAF's ents.Create override
			}
			else continue;
			scripted[d] = e; owners[e] = d;
			if ( d.Ply is { } ply ) e.SetPlayer( gw.Wrap( ply ) );
			if ( PreSpawn.TryGetValue( d.ClassName, out var pre ) ) pre( e );
			e.Spawn();
			d.SetPrintName( e switch { BaseRd3Entity r => r.PrintName, BaseSbEnvironment s => s.PrintName, _ => d.ClassName } );
			// Wire_CreateInputs / Wire_CreateOutputs of ENT:Initialize
			if ( e.WireInputNames.Count > 0 ) WireLib.CreateInputs( d, e.WireInputNames );
			if ( e.WireOutputNames.Count > 0 ) WireLib.CreateOutputs( d, e.WireOutputNames );
		}
	}

	void OnEmitSound( Entity e, string path, double level, double pitch )
	{
		if ( owners.ContainsKey( e ) ) e.Backing?.EmitSound( path, (int)level, pitch, null );
	}

	/// <summary>Wire_CreateInputs / Wire_AdjustInputs and the outputs ones, called after the entity was spawned (the door controller does when its doors change).</summary>
	void OnWirePorts( Entity e, bool outputs, bool adjust )
	{
		if ( !owners.TryGetValue( e, out var d ) ) return;
		if ( outputs ) { if ( adjust ) WireLib.AdjustOutputs( d, e.WireOutputNames ); else WireLib.CreateOutputs( d, e.WireOutputNames ); }
		else { if ( adjust ) WireLib.AdjustInputs( d, e.WireInputNames ); else WireLib.CreateInputs( d, e.WireInputNames ); }
	}

	void OnSetWire( Entity e, string name, object? value )
	{
		if ( !owners.TryGetValue( e, out var d ) || d.Outputs?.TryGetValue( name, out var port ) != true ) return;
		if ( port!.Type != "NORMAL" || value is not (null or bool or IConvertible) ) { WireLib.TriggerOutput( d, name, value! ); return; }
		WireLib.TriggerOutput( d, name, value is bool b ? ( b ? 1.0 : 0.0 ) : Convert.ToDouble( value ?? 0.0 ) );
	}
}
