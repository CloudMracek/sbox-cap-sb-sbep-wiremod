using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>What a Carter Addon Pack effect (lua/effects/*.lua) is made of; the client draws it, the data says what it needs.</summary>
public sealed record CapEffectSpec( string Name, double? Life, string[] Materials, string[] Sounds, string[] Spawns, string[] Draws );

/// <summary>The CAP effects: lifetime, materials, sounds and the child effects an effect raises (util.Effect from inside an effect).</summary>
public static partial class CapEffects
{
	static readonly Dictionary<string, CapEffectSpec> all = new( StringComparer.OrdinalIgnoreCase );
	static bool loaded;

	static void Fx( string name, double? life, string[] materials, string[] sounds, string[] spawns, string[] draws )
		=> all[name] = new CapEffectSpec( name, life, materials, sounds, spawns, draws );

	static void Ensure() { if ( loaded ) return; loaded = true; Load(); }

	public static IReadOnlyCollection<string> Names { get { Ensure(); return all.Keys.ToList(); } }
	public static CapEffectSpec? Get( string name ) { Ensure(); return all.TryGetValue( name, out var s ) ? s : null; }
	public static bool Has( string name ) => Get( name ) != null;

	/// <summary>EFFECT:Think: an effect with a lifetime lives while its age is within it; one without lives until it removes itself.</summary>
	public static bool Alive( string name, double age ) => Get( name ) is { } s && (s.Life == null || age <= s.Life);

	/// <summary>The effect and every effect it raises (depth first, each once), the way util.Effect chains play out.</summary>
	public static IReadOnlyList<string> Chain( string name )
	{
		var list = new List<string>();
		void Walk( string n )
		{
			var s = Get( n );
			if ( s == null || list.Contains( s.Name ) ) return;
			list.Add( s.Name );
			foreach ( var k in s.Spawns ) Walk( k );
		}
		Walk( name );
		return list;
	}

	/// <summary>All materials and sounds an effect and its children need loaded.</summary>
	public static (IReadOnlyList<string> Materials, IReadOnlyList<string> Sounds) Resources( string name )
	{
		var m = new List<string>();
		var s = new List<string>();
		foreach ( var n in Chain( name ) )
		{
			var e = Get( n )!;
			foreach ( var x in e.Materials ) if ( !m.Contains( x ) ) m.Add( x );
			foreach ( var x in e.Sounds ) if ( !s.Contains( x ) ) s.Add( x );
		}
		return (m, s);
	}
}
