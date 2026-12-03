using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap.Asuran;

/// <summary>
/// The engine glue of the Asuran satellite. The Lua (<see cref="StargateAsuran"/>) runs on the GMod shim (<see cref="GmodWorld"/>); this host stands each
/// spawned stargate_asuran device (<see cref="CapEntityDevice"/>) on one scripted entity (<see cref="GmodWorld.Attach{T}"/>), does the SpawnFunction
/// tail for it (the gate it carries, welded), hands the entity to <see cref="GateHost"/> so the child gate, the shield and their effects reach the engine
/// layer like those of the other gates, and forwards the wire inputs. It holds no satellite logic.
/// </summary>
public sealed class AsuranHost
{
	const string Key = "cap.asuran.host";
	readonly WireWorld world;
	readonly GmodWorld gw;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, StargateAsuran> scripted = new();

	AsuranHost( WireWorld w )
	{
		world = w;
		gw = AsuranClasses.Register( w );
		w.AddThinkHook( Key, Tick );
	}

	public static AsuranHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (AsuranHost)h;
		var host = new AsuranHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.ClassName == "stargate_asuran";
	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d )
	{
		devices.Remove( d );
		if ( scripted.Remove( d, out var e ) )
		{
			gw.Enter();
			if ( e.IsValid() ) e.Remove(); // ENT:OnRemove of the satellite: its shield, its gate
		}
	}

	/// <summary>The SpawnFunction of stargate_asuran from the position on: the satellite and its gate, welded.</summary>
	public StargateAsuran Create( Vec3 pos, Ang ang, IGameEntity? backing = null )
	{
		gw.Enter();
		return StargateAsuran.SpawnFunctionAt( pos, ang, null, backing );
	}

	/// <summary>The scripted stargate_asuran standing on the device.</summary>
	public StargateAsuran? Of( CapEntityDevice d ) { Sync(); return scripted.TryGetValue( d, out var e ) ? e : null; }

	/// <summary>ENT:TriggerInput of the satellite; true when the device is one.</summary>
	public bool Input( CapEntityDevice d, string name, object? value )
	{
		if ( Of( d ) is not { } sat ) return false;
		gw.Enter();
		if ( name == "Entity" ) value = value is WireEntityRef { Target: IGameEntity ge } ? gw.Wrap( ge ) : value is IGameEntity g2 ? gw.Wrap( g2 ) : null;
		WireLib.TriggerInput( sat, name, value ); // the wire layer sets the port's Value, then ENT:TriggerInput
		return true;
	}

	void Tick()
	{
		if ( !Live ) return;
		gw.Enter();
		Sync();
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
			if ( gw.MadeOn( ge ) is StargateAsuran made ) { scripted[d] = made; GateHost.For( world ).Adopt( d, made ); continue; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
			var ply = d.Ply is { } p ? gw.Wrap( (IGameEntity)p ) : null;
			// ENT:SpawnFunction from the trace on, on the engine entity the device stands on
			var e = StargateAsuran.SpawnFunctionAt( ge.GetPos(), ge.GetAngles(), ply, ge );
			e.Owner = ply;
			scripted[d] = e;
			GateHost.For( world ).Adopt( d, e );
		}
	}
}
