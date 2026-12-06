using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

/// <summary>Global functions of GMod (CurTime(), IsValid(), ...); use with <c>using static Wire.Gmod.Gmod;</c>.</summary>
public static partial class Gmod
{
	public static double CurTime() => GmodWorld.Current.CurTime;
	public static bool IsValid( Entity? e ) => e != null && e.IsValid();
	public static ConVar CreateConVar( string name, string value )
	{
		var w = GmodWorld.Current;
		if ( !w.ConVars.TryGetValue( name, out var c ) ) w.ConVars[name] = c = new ConVar( value );
		return c;
	}
	public static Vec3 Vector( double x, double y, double z ) => new( x, y, z );
	/// <summary>tobool(val): false for nil, false, 0, "0" and "false" (GMod util.lua); true for everything else, "" too.</summary>
	public static bool tobool( object? v ) => v switch { null => false, bool b => b, double d => d != 0, int i => i != 0, string s => s != "0" && s != "false", _ => true };
}

public sealed class ConVar
{
	string value;
	public ConVar( string v ) { value = v; }
	public bool GetBool() => value != "0" && value != "" && value != "false";
	public int GetInt() => int.TryParse( value, out var i ) ? i : 0;
	public double GetFloat() => double.TryParse( value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d ) ? d : 0;
	public string GetString() => value;
	/// <summary>ConVar:SetFloat(v): the value as the string Lua makes of the number.</summary>
	public void SetFloat( double v ) => SetString( Wire.Gates.G.Tostr( v ) );
	public void SetString( string v ) { var old = value; value = v; foreach ( var cb in ChangeCallbacks.ToArray() ) cb( this, old, v ); }
	/// <summary>cvars.AddChangeCallback(name, fn): fn(convar, oldValue, newValue) when the value is set.</summary>
	public readonly List<Action<ConVar, string, string>> ChangeCallbacks = new();
}

/// <summary>timer.* of GMod (names, creation order and semantics of <see cref="WireTimers"/>).</summary>
public static partial class timer
{
	/// <summary>
	/// A timer callback runs in the WireWorld's timer pass, where <see cref="GmodWorld.Current"/> is whatever world entered last (any other world on the
	/// thread: a throwaway world of the catalog, another scene). CurTime() / timer.* / ents.* inside the callback then read the wrong world (the
	/// ring_base ReadyChecks saw a later clock, so WaitTime had run out and the rings went straight back). The callback re-enters the world it was set in.
	/// </summary>
	static Action InWorld( Action fn )
	{
		var gw = GmodWorld.Current;
		return () => { gw.Enter(); fn(); };
	}
	public static void Simple( double delay, Action fn ) => GmodWorld.Current.Wire.Timers.Simple( delay, InWorld( fn ) );
	public static void Create( string name, double delay, double reps, Action fn ) => GmodWorld.Current.Wire.Timers.Create( name, delay, reps, InWorld( fn ) );
	public static bool Exists( string name ) => GmodWorld.Current.Wire.Timers.Exists( name );
	/// <summary>timer.TimeLeft(name): seconds until the timer fires; the Lua returns nil for an unknown timer, here null.</summary>
	public static double? TimeLeft( string name ) => GmodWorld.Current.Wire.Timers.TimeLeft( name );
	public static void Destroy( string name ) => GmodWorld.Current.Wire.Timers.Remove( name );
	public static void Remove( string name ) => Destroy( name );
	/// <summary>timer.Stop(name): the timer does not run until timer.Start. GAP: WireTimers pauses it; the reset of its repetitions is not modelled.</summary>
	public static bool Stop( string name ) => GmodWorld.Current.Wire.Timers.Pause( name );
	public static bool Adjust( string name, double delay, double? reps = null, Action? fn = null ) => GmodWorld.Current.Wire.Timers.Adjust( name, delay, reps, fn == null ? null : InWorld( fn ) );
}

/// <summary>ents.* of GMod.</summary>
public static partial class ents
{
	public static Entity Create( string className ) => (GmodWorld.Current.EntsCreate ?? GmodWorld.Current.Create)( className );

	/// <summary>ents.FindByClass: a trailing "*" is a wildcard.</summary>
	public static List<Entity> FindByClass( string pattern )
	{
		var w = GmodWorld.Current;
		var ret = new List<Entity>();
		foreach ( var e in w.All ) if ( e.IsValid() && Match( e.GetClass(), pattern ) ) ret.Add( e );
		foreach ( var g in w.Game.FindByClass( pattern ) ) { var e = w.Wrap( g ); if ( e.IsValid() && !ret.Contains( e ) ) ret.Add( e ); }
		return ret;
	}

	/// <summary>ents.FindInSphere: the scripted entities and the engine's.</summary>
	public static List<Entity> FindInSphere( Vec3 center, double radius )
	{
		var w = GmodWorld.Current;
		var ret = new List<Entity>();
		foreach ( var e in w.All ) if ( e.Backing == null && e.IsValid() && (e.GetPos() - center).Length <= radius ) ret.Add( e );
		foreach ( var g in w.Game.FindInSphere( center, radius ) ) { var e = w.Wrap( g ); if ( e.IsValid() && !ret.Contains( e ) ) ret.Add( e ); }
		return ret;
	}

	/// <summary>
	/// NamesMatch( pszQuery, nameToMatch ) of Source (baseentity.cpp), which CBaseEntity::ClassMatches runs: the names are compared ASCII case
	/// insensitively up to the first difference, and a '*' in the query at that point matches the rest. So a trailing "*" is the prefix match,
	/// and a query that starts with "*" ("*_iris") matches every class ("Right now, only thing supported is trailing *").
	/// Inferred: GMod's ents.FindByClass is closed source; the Source SDK 2013 matcher is assumed to be the one it calls.
	/// </summary>
	static bool Match( string cls, string pattern )
	{
		int i = 0;
		while ( i < cls.Length && i < pattern.Length )
		{
			char cName = cls[i], cQuery = pattern[i];
			// simple ascii case conversion
			if ( cName == cQuery ) { }
			else if ( cName >= 'A' && cName <= 'Z' && cName - 'A' + 'a' == cQuery ) { }
			else if ( cName >= 'a' && cName <= 'z' && cName - 'a' + 'A' == cQuery ) { }
			else break;
			i++;
		}
		if ( i == pattern.Length && i == cls.Length ) return true;
		return i < pattern.Length && pattern[i] == '*';
	}
}

/// <summary>player.GetAll().</summary>
public static partial class player
{
	/// <summary>player.GetHumans(): the players that are not bots.</summary>
	public static List<Entity> GetHumans() => GetAll().Where( p => !(p.AsPlayer?.IsBot() ?? false) ).ToList();
	public static List<Entity> GetAll() { var w = GmodWorld.Current; return w.Game.GetAllPlayers().Select( p => w.Wrap( p ) ).ToList(); }
}

/// <summary>game.GetWorld().</summary>
public static partial class game
{
	public static Entity GetWorld() { var w = GmodWorld.Current; return w.WorldEntity ??= new Entity { World = w, ClassName = "worldspawn", Backing = null, IsWorldEntity = true }; }
}

/// <summary>The trace table of util.TraceLine (trace.start / endpos / filter).</summary>
public sealed class Trace
{
	public Vec3 start, endpos;
	public List<Entity> filter = new();
	/// <summary>tracedata.mask (CONTENTS_*): the engine layer's trace does not take it.</summary>
	public int mask;
	/// <summary>tracedata.ignoreworld: the trace passes through the world.</summary>
	public bool ignoreworld;
	/// <summary>tracedata.mins / maxs / collision (util.TraceHull): the engine layer traces a line, see <see cref="util.TraceHull"/>.</summary>
	public Vec3 mins, maxs;
	public int collision;
}

/// <summary>The TraceResult of util.TraceLine, with entities as the shim has them.</summary>
public sealed partial class TraceRes
{
	public bool Hit, HitWorld, HitNonWorld;
	public Vec3 StartPos, HitPos, HitNormal;
	public Entity? Entity;
	public double Fraction;
}

/// <summary>util.* of GMod.</summary>
public static partial class util
{
	public static TraceRes TraceLine( Trace t )
	{
		var w = GmodWorld.Current;
		if ( w.Tracer != null ) { var tr = w.Tracer( t ); tr.StartPos = t.start; tr.Normal = SourceMath.Normalized( t.endpos - t.start ); return tr; }
		var data = new TraceData { Start = t.start, EndPos = t.endpos, Filter = t.filter.Where( e => e?.Backing != null ).Select( e => e.Backing! ).ToList(), IgnoreWorld = t.ignoreworld };
		var r = w.Game.TraceLine( data );
		return new TraceRes { StartPos = t.start, Hit = r.Hit, HitWorld = r.HitWorld, HitNonWorld = r.Hit && !r.HitWorld, HitPos = r.HitPos, HitNormal = r.HitNormal, Entity = w.WrapOrNull( r.Entity ), Fraction = r.Fraction, Normal = SourceMath.Normalized( t.endpos - t.start ) };
	}
	/// <summary>
	/// util.TraceHull(tracedata): the engine layer sweeps the box from mins to maxs (IGameWorld.TraceHull). GAP: a world with a test tracer (<see cref="GmodWorld.Tracer"/>)
	/// answers a hull as the line of the same start and end, and the collision group of the table is not passed on.
	/// </summary>
	public static TraceRes TraceHull( Trace t )
	{
		var w = GmodWorld.Current;
		if ( w.Tracer != null ) return TraceLine( t );
		var data = new TraceData { Start = t.start, EndPos = t.endpos, Mins = t.mins, Maxs = t.maxs, Filter = t.filter.Where( e => e?.Backing != null ).Select( e => e.Backing! ).ToList(), IgnoreWorld = t.ignoreworld, Mask = t.mask != 0 ? t.mask : null };
		var r = w.Game.TraceHull( data );
		return new TraceRes { StartPos = t.start, Hit = r.Hit, HitWorld = r.HitWorld, HitNonWorld = r.Hit && !r.HitWorld, HitPos = r.HitPos, HitNormal = r.HitNormal, Entity = w.WrapOrNull( r.Entity ), Fraction = r.Fraction, Normal = SourceMath.Normalized( t.endpos - t.start ) };
	}
	public static void Effect( string name, EffectData d ) => GmodWorld.Current.RaiseEffect( name, d.Clone() );
	public static void PrecacheModel( string model ) { }
	public static void BlastDamage( Entity? inflictor, Entity? attacker, Vec3 pos, double radius, double damage ) => GmodWorld.Current.RaiseBlast( inflictor, attacker, pos, radius, damage );
}

/// <summary>hook.Call / hook.Add of the GAMEMODE hooks the addon fires.</summary>
public static partial class hook
{
	public static void Add( string name, string id, Func<object?[], object?> fn )
	{
		var w = GmodWorld.Current;
		if ( !w.Hooks.TryGetValue( name, out var l ) ) w.Hooks[name] = l = new();
		l.RemoveAll( h => h.Id == id );
		l.Add( (id, fn) );
	}
	/// <summary>hook.Call: the first non-nil result, nil when no hook answers.</summary>
	public static object? Call( string name, params object?[] args )
	{
		if ( !GmodWorld.Current.Hooks.TryGetValue( name, out var l ) ) return null;
		foreach ( var h in l.ToArray() ) { var r = h.Fn( args ); if ( r != null ) return r; }
		return null;
	}
}

/// <summary>umsg.Start(name, ply) ... umsg.End(): the message goes to the engine layer as one call.</summary>
public static class umsg
{
	[ThreadStatic] static string? name;
	[ThreadStatic] static Entity? target;
	[ThreadStatic] static List<object>? args;
	public static void Start( string n, Entity? ply = null ) { name = n; target = ply; args = new(); }
	public static void Entity( Entity e ) => args?.Add( e );
	public static void Bool( bool b ) => args?.Add( b );
	public static void Float( double f ) => args?.Add( f );
	/// <summary>umsg.Vector(v).</summary>
	public static void Vector( Vec3 v ) => args?.Add( v );
	public static void Long( int i ) => args?.Add( i );
	/// <summary>umsg.Short(n).</summary>
	public static void Short( int i ) => args?.Add( i );
	public static void String( string s ) => args?.Add( s );
	public static void End()
	{
		if ( name == null ) return;
		GmodWorld.Current.RaiseUmsg( name, target, args ?? new() );
		name = null; target = null; args = null;
	}
}

/// <summary>StarGate.CFG:Get(section, key, default).</summary>
public static class StarGateCfg
{
	public static T Get<T>( string section, string key, T def )
	{
		var w = GmodWorld.Current;
		return w.Cfg.TryGetValue( section + "." + key, out var v ) && v is T t ? t : def;
	}
	/// <summary>string:TrimExplode(","): split, every part trimmed.</summary>
	public static string[] TrimExplode( string s, string sep ) => s.Split( sep ).Select( p => p.Trim() ).ToArray();
}

/// <summary>duplicator.* of GMod: entity modifiers are stored on the entity and applied by the engine layer on a paste.</summary>
public static partial class duplicator
{
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Action<Entity?, Entity, object?>> Modifiers = new();
	public static void RegisterEntityModifier( string name, Action<Entity?, Entity, object?> fn ) => Modifiers[name] = fn;
	public static void StoreEntityModifier( Entity e, string name, object? data ) => e.EntityMods[name] = data;
	/// <summary>The paste: every stored modifier runs.</summary>
	public static void ApplyEntityModifiers( Entity? ply, Entity e )
	{
		foreach ( var (name, data) in e.EntityMods.ToArray() ) if ( Modifiers.TryGetValue( name, out var fn ) ) fn( ply, e, data );
	}
}

/// <summary>The StarGate.* helpers the Lua calls (lua/stargate/shared and server).</summary>
public static partial class StarGate
{
	/// <summary>StarGate.RampOffset.Ring / RingP (lua/stargate/shared/init.lua): ramp model -> (offset, optional angle).</summary>
	public static readonly Dictionary<string, (Vec3 Pos, Ang? Ang)> RampOffsetRing = new()
	{
		["models/madman07/spawn_ramp/spawn_ring.mdl"] = (new Vec3( 8, 0, 12 ), null),
		["models/boba_fett/rings/ring_platform.mdl"] = (new Vec3( 0, 0, 20 ), null),
		["models/boba_fett/ramps/ring_ramps/ring_ramp.mdl"] = (new Vec3( 0, 0, 23 ), null),
		["models/boba_fett/ramps/ring_ramps/ring_ramp2.mdl"] = (new Vec3( 0, 0, 20 ), null),
		["models/boba_fett/ramps/ring_ramps/ring_ramp3.mdl"] = (new Vec3( 0, 0, 14 ), null),
		["models/boba_fett/catwalk_build/hover_ramp.mdl"] = (new Vec3( 270, 0, 112.5 ), null),
		["models/boba_fett/catwalk_build/hiding_circle_rings.mdl"] = (new Vec3( 0, 0, 0 ), null),
	};
	public static readonly Dictionary<string, (Vec3 Pos, Ang? Ang)> RampOffsetRingP = new()
	{
		["models/madman07/spawn_ramp/spawn_ring.mdl"] = (new Vec3( -98, 0, 57.5 ), null),
		["models/boba_fett/ramps/ring_ramps/ring_ramp.mdl"] = (new Vec3( 0, -96.5, 69 ), new Ang( 0, 90, 0 )),
		["models/boba_fett/ramps/ring_ramps/ring_ramp2.mdl"] = (new Vec3( -98.5, 0, 58 ), null),
		["models/boba_fett/ramps/ring_ramps/ring_ramp3.mdl"] = (new Vec3( -88.5, 0, 47 ), null),
		["models/boba_fett/catwalk_build/hover_ramp.mdl"] = (new Vec3( 369.5, 0, 162.5 ), new Ang( 0, 180, 0 )),
		["models/boba_fett/catwalk_build/hiding_circle_rings.mdl"] = (new Vec3( 88, 0, 21 ), new Ang( 0, 180, 0 )),
	};
	/// <summary>StarGate.Ramps.Ring.</summary>
	public static readonly HashSet<string> RampsRing = new()
	{
		"models/madman07/spawn_ramp/spawn_ring.mdl", "models/boba_fett/rings/ring_platform.mdl", "models/boba_fett/ramps/ring_ramps/ring_ramp.mdl",
		"models/boba_fett/ramps/ring_ramps/ring_ramp2.mdl", "models/boba_fett/ramps/ring_ramps/ring_ramp3.mdl",
	};
	/// <summary>StarGate.NotSpawnable(class,player,mode,nomsg) (lua/stargate/server/init.lua): the disabled classes and the group restrictions of the config.</summary>
	public static bool NotSpawnable( string cls, Entity? player, string? mode = null, bool nomsg = false )
	{
		if ( mode == null ) mode = "ent";
		if ( StarGateCfg.Get<bool>( "cap_disabled_" + mode, cls, false ) )
		{
			if ( !nomsg && Gmod.IsValid( player ) )
			{
				player!.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"cap_disabled_" + mode + "\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			}
			return true;
		}
		if ( !Gmod.IsValid( player ) ) return false;
		if ( StarGateCfg.Get<bool>( mode + "_groups_only", cls, false ) )
		{
			var tbl = StarGateCfg.TrimExplode( StarGateCfg.Get<string>( mode + "_groups_only", cls, "" ), "," ); // a plain "true" in the config is a bool, on which the Lua :TrimExplode errors; here it reads as ""
			var disallow = true;
			var exclude = false;
			if ( Array.IndexOf( tbl, "exclude_mod" ) >= 0 ) { exclude = true; disallow = false; }
			foreach ( var v in tbl )
			{
				if ( v == "add_shield" || v == "exclude_mod" ) continue;
				if ( player!.IsUserGroup( v ) )
				{
					disallow = exclude;
					break;
				}
			}
			if ( tbl.Length == 0 ) disallow = false;
			if ( disallow )
			{
				if ( !nomsg )
				{
					player!.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"cap_group_" + mode + "\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				}
				return true;
			}
		}
		return false;
	}
	/// <summary>StarGate.WireRD.PostEntityPaste(self, ply, ent, created): GAP, the wire / resource distribution paste hook is the engine layer's.</summary>
	public static void WireRDPostEntityPaste( Entity self, Entity? ply, Entity ent, object? created ) { }
}
