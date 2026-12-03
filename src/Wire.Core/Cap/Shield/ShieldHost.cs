using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Cap.Shield;

public enum ShieldShape { Sphere, Box }

/// <summary>What the engine layer (sbox/Code/CapFx.cs) reads of a shield: a snapshot of the translated entities, no logic of its own.</summary>
public sealed class ShieldView
{
	public bool Enabled, Depleted;
	public ShieldShape Shape;
	public Vec3 Extent;
	public double Size, Strength, Energy;
}

/// <summary>
/// The engine glue of the shield port. All behaviour lives in the translated entities (Shield, ShipShield, ShieldGenerator, ShieldCore ...,
/// one C# file per Lua file); this class only (1) attaches those entities to the CapEntityDevice engine entities, (2) forwards the wire
/// inputs and the use key to them, (3) turns the shim events (wire outputs, effects, sounds) into the engine's, (4) answers the shim's
/// touch probe, and (5) offers <see cref="Intercept"/> to the engine weapons, which asks <c>StarGate.Trace.New</c> as the Lua weapons do.
/// </summary>
public sealed class ShieldHost
{
	const string Key = "cap.shield.host";
	readonly WireWorld world;
	readonly GmodWorld gmod;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, Entity> ents = new();
	readonly Dictionary<Entity, CapEntityDevice> owners = new();
	public int Hits;

	ShieldHost( WireWorld w )
	{
		world = w;
		gmod = GmodWorld.For( w );
		RegisterAll( gmod );
		// the shim's default probe (model radius, rings) stays for the other classes; the shield entities are probed by their bounds
		var previous = gmod.TouchProbe;
		gmod.TouchProbe = self => previous == null || !(self.GetClass().StartsWith( "ring_" ) || self.GetClass() == "energy_laser") ? TouchProbe( self ) : previous( self );
		gmod.OnSetWire += ( e, name, value ) => { if ( OwnerOf( e ) is { } d && d.HasPort( name, true ) ) WireLib.TriggerOutput( d, name, value ); };
		gmod.OnEffect += OnEffect;
		gmod.OnEmitSound += OnSound;
	}

	public static ShieldHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (ShieldHost)h;
		var host = new ShieldHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>scripted_ents.Register of every shield entity file.</summary>
	public static void RegisterAll( GmodWorld g )
	{
		Shield.Register( g );
		ShipShield.Register( g );
		ShieldGenerator.Register( g );
		ShipShieldGenerator.Register( g );
		ShieldIdentifier.Register( g );
		ShieldCoreButton.Register( g );
		ShieldCore.Register( g );
		ShieldCoreBuble.Register( g );
		TokraShield.Register( g );
		TokraEmmiter.Register( g );
		TokraKey.Register( g );
	}

	public static bool Handles( CapEntityDevice d ) => d.ClassName is "shield_generator" or "shield_core" or "shield_identifier";
	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d )
	{
		devices.Remove( d );
		if ( ents.Remove( d, out var e ) ) { owners.Remove( e ); if ( e.IsValid() ) e.Remove(); }
	}

	CapEntityDevice? OwnerOf( Entity e ) => owners.TryGetValue( e, out var d ) ? d : null;

	/// <summary>The translated entity that stands on the engine entity of <paramref name="d"/> (spawned on first use).</summary>
	public Entity? EntityOf( CapEntityDevice d )
	{
		if ( !Live ) return null;
		gmod.Enter();
		if ( ents.TryGetValue( d, out var e ) ) return e.IsValid() ? e : null;
		if ( !d.IsValid || d.GameEntity is not { IsValid: true } g ) return null;
		if ( gmod.MadeOn( g ) is { } made ) { ents[d] = made; owners[made] = d; return made; } // ENT:SpawnFunction made it on this engine entity (CAP_Spawn_SENT of the spawn menu): book it, do not stand a second one
		e = d.ClassName switch
		{
			"shield_generator" => gmod.Attach<ShieldGenerator>( "shield_generator", g ),
			"shield_core" => gmod.Attach<ShieldCore>( "shield_core", g ),
			"shield_identifier" => gmod.Attach<ShieldIdentifier>( "shield_identifier", g ),
			_ => null!,
		};
		if ( e == null ) return null;
		ents[d] = e;
		owners[e] = d;
		e.Owner = d.Ply is { } p ? gmod.Wrap( (IGameEntity)p ) : null;
		e.Spawn();
		return e;
	}

	public ShieldView? Of( CapEntityDevice d )
	{
		if ( d.ClassName == "shield_identifier" || EntityOf( d ) is not ShieldParent p ) return null;
		var v = new ShieldView { Enabled = p.Enabled(), Depleted = p.Depleted ?? false, Strength = p.Strength, Size = p.Size };
		if ( p is ShieldCore core && core.Buble as IShieldCoreShape is { } b )
		{
			v.Extent = b.CoreSize; v.Size = Math.Max( b.CoreSize.X, Math.Max( b.CoreSize.Y, b.CoreSize.Z ) );
			v.Shape = b.ShShap == 2 ? ShieldShape.Box : ShieldShape.Sphere;
		}
		else
		{
			var s = (p.Shield as Shield)?.Size ?? p.Size;
			v.Extent = new Vec3( s, s, s ); v.Size = s; v.Shape = ShieldShape.Sphere;
		}
		return v;
	}

	/// <summary>The wire inputs of the shield entities; true when handled.</summary>
	public bool Input( CapEntityDevice d, string name, object value )
	{
		if ( EntityOf( d ) is not { } e ) return false;
		e.TriggerInputFromWire( name, value );
		return true;
	}

	/// <summary>ENT:Use of the generator (the player's use key).</summary>
	public void Toggle( CapEntityDevice d )
	{
		if ( EntityOf( d ) is { } e ) e.Use( e.Owner );
	}

	/// <summary>
	/// The engine side of StartTouch/Touch/EndTouch: the entities touching a trigger (the bounding box of the shield entity).
	/// GMod's physics raises these; the shim asks the engine for the entities in the sphere around the bounds.
	/// </summary>
	IEnumerable<Entity> TouchProbe( Entity self )
	{
		if ( !Live ) return Array.Empty<Entity>();
		var m = self.OBBMaxs();
		var r = Math.Max( m.X, Math.Max( m.Y, m.Z ) );
		if ( r <= 0 ) return Array.Empty<Entity>();
		return world.GameOrEmpty.FindInSphere( self.GetPos(), r )
			.Where( g => g.IsValid && !ReferenceEquals( g, self.Backing ) )
			.Select( g => gmod.Wrap( g ) )
			.Where( e => e != self );
	}

	/// <summary>util.Effect of the shield scripts as the engine's bus carries it (the visuals of sbox/Code/CapFx.cs).</summary>
	void OnEffect( string name, EffectData ed )
	{
		if ( name != "shield_hit" || ed.Entity is not { } sh ) return;
		var src = SourceOf( sh );
		if ( src != null ) CapFxBus.For( world ).Raise( src, "shield_hit", ed.Origin, sh.GetPos(), ed.Scale );
	}

	/// <summary>Entity:EmitSound of the generator: the engine plays the path and pitch of the Lua through the bus ("snd:path", f = pitch / 100).</summary>
	void OnSound( Entity e, string path, double level, double pitch )
	{
		if ( OwnerOf( e ) is not { } d ) return;
		CapFxBus.For( world ).Raise( d, "snd:" + path, e.GetPos(), default, pitch / 100 );
	}

	CapEntityDevice? SourceOf( Entity shield )
	{
		var p = (shield as Shield)?.Parent ?? (shield as ShipShield)?.Parent;
		return p != null ? OwnerOf( p ) : null;
	}

	/// <summary>
	/// A shot from <paramref name="a"/> to <paramref name="b"/> of an engine weapon: the Lua weapons call StarGate.Trace.New and, on a shield,
	/// the shield's ENT:Hit (modules/bullets.lua); so does this. <paramref name="at"/> is where the shot ended.
	/// </summary>
	public bool Intercept( Vec3 a, Vec3 b, double strength, double fireFrequency, out Vec3 at )
	{
		at = b;
		if ( !Live ) return false;
		gmod.Enter();
		var dir = b - a;
		if ( dir.Length <= 0 ) return false;
		var trace = StarGate.Trace.New( a, dir, (Entity?)null );
		if ( trace.Entity is not { } e || e.GetClass() is not ("shield" or "ship_shield" or "shield_core_buble" or "tokra_shield") ) return false;
		e.Hit( null, trace.HitPos, strength, -1 * SourceMath.Normalized( dir ), fireFrequency );
		Hits++;
		at = trace.HitPos;
		return true;
	}
}
