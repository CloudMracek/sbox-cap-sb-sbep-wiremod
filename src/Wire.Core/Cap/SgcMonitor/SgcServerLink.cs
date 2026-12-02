using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;

namespace Wire.Cap.SgcMonitor;

/// <summary>
/// What the monitor files reach on the sgc_server entity (lua/entities/sgc_server.lua, ported 1:1 in <see cref="SgcServer"/>). Its ENT fields are read
/// through the entity table (SgcServer exposes them there), its methods are called directly on an <see cref="SgcServer"/> and through
/// <c>World.EntityCall</c> with the Lua names on anything else (the gate's ActivateRing / AbortDialling). GAP: the host still spawns the simplified
/// CapSgcServer of Entities/Cap/CapEntities.cs for "sgc_server". ENT:SolveHook and ENT:BindNW2Hook of sgc_server.lua are here for a server that is no
/// <see cref="SgcServerCl"/>.
/// </summary>
public static class SgcServerLink
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static bool Bool( Entity s, string k ) => s[k] is true;
	public static double Num( Entity s, string k ) => s[k] is IConvertible c && s[k] is not string and not bool ? c.ToDouble( System.Globalization.CultureInfo.InvariantCulture ) : 0;
	public static Entity? Ent( Entity s, string k ) => s[k] as Entity;
	public static object? Get( Entity s, string k ) => s[k];
	/// <summary>server:Method(...): a method of sgc_server.lua.</summary>
	public static object? Call( Entity s, string method, params object?[] args )
	{
		if ( s is SgcServer srv )
		{
			switch ( method )
			{
				case "ToggleIris": srv.ToggleIris(); return null;
				case "Dial": srv.Dial( Lua.ToStr( args[0] ) ); return null;
			}
		}
		return s.World.EntityCall?.Invoke( s, method, args );
	}

	/// <summary>keyb.ActiveKeys: the keys held on the wire keyboard (keys of the table; the keyboard is a WireNode with the table as an output).</summary>
	public static HashSet<int> ActiveKeys( Entity keyb )
	{
		var t = keyb["ActiveKeys"];
		if ( t is IDictionary<int, bool> d ) return new HashSet<int>( d.Where( p => p.Value ).Select( p => p.Key ) );
		if ( t is IEnumerable<int> l ) return new HashSet<int>( l );
		return new HashSet<int>();
	}
	/// <summary>keyb:GetRemappedKey(k).</summary>
	public static int GetRemappedKey( Entity keyb, int k ) => Call( keyb, "GetRemappedKey", k ) is IConvertible c ? (int)c.ToDouble( System.Globalization.CultureInfo.InvariantCulture ) : k;

	class Bind { public Action<Entity, string, object?, object?> Func = null!; public Entity Ent = null!; }

	/// <summary>ENT:SolveHook(name, old, new) of sgc_server.lua.</summary>
	static void SolveHook( Entity self, string name, object? old, object? @new )
	{
		var binds = (Dictionary<string, Dictionary<string, Bind>>?)self["HookBinds"];
		if ( binds == null || !binds.TryGetValue( name, out var list ) ) return; // if not self.HookBinds[name] then return end
		foreach ( var (id, tbl) in new List<KeyValuePair<string, Bind>>( list ) )
		{
			if ( !IsValid( tbl.Ent ) )
			{
				//print("Removing hook",name,id)
				list.Remove( id );
				continue;
			}
			tbl.Func( self, name, old, @new );
		}
	}

	/// <summary>ENT:BindNW2Hook(ent, hookname, name, func) of sgc_server.lua.</summary>
	public static void BindNW2Hook( Entity self, Entity ent, string hookname, string name, Action<Entity, string, object?, object?> func )
	{
		if ( self is SgcServerCl cl ) { cl.BindNW2Hook( ent, hookname, name, func ); return; }
		if ( self["HookBinds"] == null )
		{
			self["HookBinds"] = new Dictionary<string, Dictionary<string, Bind>>();
			self["HookCleanups"] = new Dictionary<string, object?>();
		}
		var binds = (Dictionary<string, Dictionary<string, Bind>>)self["HookBinds"]!;
		if ( !binds.ContainsKey( hookname ) )
		{
			self.SetNWVarProxy( hookname, SolveHook );
			binds[hookname] = new(); //create table with funcs
		}
		binds[hookname][name + "." + ent.EntIndex()] = new Bind { Func = func, Ent = ent };
		//print(ent,hookname)
	}
}
