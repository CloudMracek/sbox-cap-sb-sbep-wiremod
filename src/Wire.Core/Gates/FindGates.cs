using System;
using System.Collections.Generic;
using static Wire.Gates.G;
using static Wire.Gates.Ents;

namespace Wire.Gates;

/// <summary>lua/wire/gates/find.lua</summary>
static class FindGates
{
	static readonly HashSet<string> ForbiddenClasses = new()
	{
		"info_player_allies", "info_player_axis", "info_player_combine", "info_player_counterterrorist",
		"info_player_deathmatch", "info_player_logo", "info_player_rebel", "info_player_start",
		"info_player_terrorist", "info_player_blu", "info_player_red", "prop_dynamic", "physgun_beam",
		"player_manager", "predicted_viewmodel", "gmod_ghost",
	};

	/// <summary>FIND_RATE: seconds between allowed searches.</summary>
	const double FindRate = 1;

	static readonly string[] Outs = { "Entities", "Count" };
	static readonly string[] OutTypes = { "ARRAY", "NORMAL" };

	/// <summary>pcall(string.match, lower(class), lower(filter)): a malformed pattern is no match.</summary>
	static bool SafeClassMatch( string cls, string filter )
	{
		if ( filter == "" ) return true;
		try { return LuaPattern.Matches( Lua.Lower( cls ), Lua.Lower( filter ) ); }
		catch ( WireException ) { return false; }
	}

	/// <summary>
	/// The shared head of both gates: Clk == 0 or the rate limit keep the current outputs (returned as
	/// they are, so the array output re-fires); otherwise null after arming the next allowed time.
	/// </summary>
	static object?[]? Hold( WireGate gate, double clk )
	{
		object?[] Current() => new[] { gate.Outputs!["Entities"].Value, gate.Outputs["Count"].Value };
		if ( clk == 0 ) return Current();
		double now = gate.World.CurTime;
		if ( gate["_findNextTime"] is double next && now < next ) return Current();
		gate["_findNextTime"] = now + FindRate;
		return null;
	}

	/// <summary>The ignore lookup: identities of the valid entries of the Ignore array.</summary>
	static HashSet<IWireEntity> IgnoreSet( WireGate gate, object? ignore )
	{
		var set = new HashSet<IWireEntity>();
		foreach ( var e in ValidEntities( ignore ) )
		{
			set.Add( e );
			if ( E( gate, e ) is { } ge ) set.Add( ge );
		}
		return set;
	}

	static object?[] Result( List<object> result ) => new object?[] { result, (double)result.Count };

	public static void Register( GateGroup g )
	{
		g.Category( "Find" );

		g.Add( new GateAction
		{
			Key = "find_incone", Name = "Find In Cone",
			Description = "Finds all entities within a spherical cone. Returns an array of entities. Filter accepts a Lua pattern for class name. Ignore is an array of entities to exclude. Updates at most once per second.",
			Inputs = new[] { "Clk", "Position", "Direction", "Length", "Degrees", "Filter", "Ignore" },
			InputTypes = new[] { "NORMAL", "VECTOR", "VECTOR", "NORMAL", "NORMAL", "STRING", "ARRAY" },
			Outputs = Outs, OutputTypes = OutTypes, Timed = true,
			OutputMulti = ( gate, a ) =>
			{
				if ( Hold( gate, N( a[0] ) ) is { } held ) return held;
				Vec3 position = V( a[1] ), direction = V( a[2] );
				double length = N( a[3] ), degrees = N( a[4] );
				string filter = Str( a[5] );
				if ( length <= 0 ) length = 1024;
				if ( degrees <= 0 ) degrees = 45;
				direction = Normalized( direction );
				var ignore = IgnoreSet( gate, a[6] );

				double cosDegrees = Math.Cos( Rad( degrees ) );
				var result = new List<object>();
				foreach ( var ent in Game( gate ).FindInSphere( position, length ) )
				{
					if ( !Valid( ent ) || ignore.Contains( ent ) || ForbiddenClasses.Contains( ent.ClassName ) ) continue;
					double dot = direction.Dot( Normalized( ent.GetPos() - position ) );
					if ( dot > cosDegrees && SafeClassMatch( ent.ClassName, filter ) ) result.Add( Ref( ent ) );
				}
				return Result( result );
			},
			Label = ( o, a ) => Fmt( "findInCone(%s, len=%s, deg=%s, filter=%q) = %d",
				Tostr( a[1] ), Tostr( a[3] ), Tostr( a[4] ), Tostr( a[5] ), O( o, "Count" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "find_inbox", Name = "Find In Box",
			Description = "Finds all entities within an axis-aligned box. Returns an array of entities. Filter accepts a Lua pattern for class name. Ignore is an array of entities to exclude. Updates at most once per second.",
			Inputs = new[] { "Clk", "Min", "Max", "Filter", "Ignore" },
			InputTypes = new[] { "NORMAL", "VECTOR", "VECTOR", "STRING", "ARRAY" },
			Outputs = Outs, OutputTypes = OutTypes, Timed = true,
			OutputMulti = ( gate, a ) =>
			{
				if ( Hold( gate, N( a[0] ) ) is { } held ) return held;
				Vec3 min = V( a[1] ), max = V( a[2] );
				string filter = Str( a[3] );
				var rMin = new Vec3( Lua.Min( min.X, max.X ), Lua.Min( min.Y, max.Y ), Lua.Min( min.Z, max.Z ) );
				var rMax = new Vec3( Lua.Max( min.X, max.X ), Lua.Max( min.Y, max.Y ), Lua.Max( min.Z, max.Z ) );
				var ignore = IgnoreSet( gate, a[4] );

				var result = new List<object>();
				foreach ( var ent in Game( gate ).FindInBox( rMin, rMax ) )
				{
					if ( !Valid( ent ) || ignore.Contains( ent ) || ForbiddenClasses.Contains( ent.ClassName ) ) continue;
					if ( SafeClassMatch( ent.ClassName, filter ) ) result.Add( Ref( ent ) );
				}
				return Result( result );
			},
			Label = ( o, a ) => Fmt( "findInBox(%s -> %s, filter=%q) = %d", Tostr( a[1] ), Tostr( a[2] ), Tostr( a[3] ), O( o, "Count" ) ),
		} );

		g.Category();
	}
}
