using System;
using System.Collections.Generic;

using Wire.Gates;

namespace Wire.E2.Lib;

/// <summary>core/core.lua: core language support (first, exit, error, reset, quota functions, select).</summary>
public static class CoreLib
{
	static double N( object? v ) => (double)v!;
	static double B( bool b ) => b ? 1.0 : 0.0;

	/// <summary>Wire.Gmod.math.Round(x) with no decimals: floor(x + 0.5).</summary>
	static double Round( double x ) => Math.Floor( x + 0.5 );

	static E2Context? ChipContext( object? ent ) =>
		ent is WireEntityRef { Target: E2Chip { IsValid: true } chip } ? chip.Context : null;

	/// <summary>self.Scope, self.ScopeID, self.Scopes = self.GlobalScope, 0, { [0] = self.GlobalScope }</summary>
	static void ResetScopes( E2Context ctx )
	{
		ctx.Scope = ctx.GlobalScope;
		ctx.ScopeID = 0;
		ctx.Scopes = E2ScopeList.Of( ctx.GlobalScope );
	}

	static bool DataFlag( E2Context ctx, string key ) => ctx.Data.TryGetValue( key, out var v ) && Lua.Truthy( v );

	public static void Register( E2Registry r )
	{
		r.SetCost( 0 );

		r.Def( "number operator_is(number this)", ( s, a, t ) => B( N( a[0] ) != 0 ) );

		r.SetCost( 1 );

		r.Def( "number first()", ( s, a, t ) => B( s.Entity?.First == true ), "[nodiscard]" );
		r.Def( "number duped()", ( s, a, t ) => B( s.Entity?.Duped == true ), "[nodiscard]" );
		r.Def( "number inputClk()", ( s, a, t ) => B( s.TriggerInput != null ), "[nodiscard, deprecated = \"Use the input event instead\"]" );
		r.Def( "string inputClkName()", ( s, a, t ) => s.TriggerInput ?? "", "[nodiscard, deprecated = \"Use the input event instead\"]" );

		r.RegisterEvent( "input", new[] { ("InputName", "s") } );

		// This MUST be the first destruct hook!
		r.RegisterCallback( "destruct", self =>
		{
			var entity = self.Entity;
			if ( entity == null || entity.HasError ) return null;
			if ( entity.Script == null ) return null;

			self.Resetting = false;
			entity.ExecuteEvent( "removed", new object?[] { entity.Removing ? 0.0 : 1.0 } );

			if ( !DataFlag( self, "runOnLast" ) ) return null;
			self.Data["runOnLast"] = false;

			self.Data["last"] = true;
			entity.Execute();
			self.Data["last"] = false;
			return null;
		} );

		r.Def( "number last()", ( s, a, t ) => B( DataFlag( s, "last" ) ), "[nodiscard, deprecated = \"Use the removed event instead\"]" );

		r.RegisterEvent( "removed", new[] { ("Resetting", "n") } );

		r.Def( "number dupefinished()", ( s, a, t ) => B( s.Entity?.DupeFinished == true ), "[nodiscard]" );
		r.Def( "number removing()", ( s, a, t ) => B( s.Entity?.Removing == true ), "[nodiscard, deprecated = \"Use the removed event instead\"]" );
		r.Def( "void runOnLast(activate)", ( s, a, t ) =>
		{
			if ( DataFlag( s, "last" ) ) return null;
			s.Data["runOnLast"] = N( a[0] ) != 0;
			return null;
		}, "[nodiscard, deprecated = \"Use the removed event instead\"]" );

		r.SetCost( 2 );

		r.Def( "void exit()", ( s, a, t ) =>
		{
			ResetScopes( s );
			throw E2RuntimeException.Str( "exit" );
		} );

		r.Def( "void error( string reason )", ( s, a, t ) => throw s.ForceThrow( (string)a[0]! ), "[noreturn]" );
		r.Def( "void assert(condition)", ( s, a, t ) =>
		{
			if ( N( a[0] ) == 0 ) throw s.ForceThrow( "assert failed" );
			return null;
		} );
		r.Def( "void assert(condition, string reason)", ( s, a, t ) =>
		{
			if ( N( a[0] ) == 0 ) throw s.ForceThrow( (string)a[1]! );
			return null;
		} );
		r.Def( "void assertSoft(condition)", ( s, a, t ) =>
		{
			if ( N( a[0] ) == 0 ) s.Throw<object?>( "assert failed", null );
			return null;
		} );
		r.Def( "void assertSoft(condition, string reason)", ( s, a, t ) =>
		{
			if ( N( a[0] ) == 0 ) s.Throw<object?>( (string)a[1]!, null );
			return null;
		} );
		r.Def( "number isStrict()", ( s, a, t ) => B( s.Strict ), "[nodiscard]" );

		r.SetCost( 100 );

		r.Def( "void reset()", ( s, a, t ) =>
		{
			ResetScopes( s );
			var entity = s.Entity;
			if ( DataFlag( s, "last" ) || entity?.First == true ) throw E2RuntimeException.Str( "exit" );

			double now = entity?.World.CurTime ?? 0;
			if ( entity?.LastReset is double lr && lr == now )
				throw E2RuntimeException.Str( "Attempted to reset the E2 twice in the same tick!" );
			if ( entity != null ) entity.LastReset = now;

			s.Data["reset"] = true;
			throw E2RuntimeException.Str( "exit" );
		}, "[noreturn]" );

		r.SetCost( 1 );

		r.Def( "number ops()", ( s, a, t ) => Round( s.PrfBench ), "[nodiscard]" );
		r.Def( "number entity:ops()", ( s, a, t ) => ChipContext( a[0] ) is { } c ? Round( c.PrfBench ) : 0.0, "[nodiscard]" );
		r.Def( "number opcounter()", ( s, a, t ) => Math.Ceiling( s.Prf + s.PrfCount ), "[nodiscard]" );
		r.Def( "number cpuUsage()", ( s, a, t ) => s.TimeBench, "[nodiscard]" );
		r.Def( "number entity:cpuUsage()", ( s, a, t ) => ChipContext( a[0] ) is { } c ? c.TimeBench : 0.0, "[nodiscard]" );

		r.SetCost( 100 );

		// Without player chip bookkeeping (E2Lib.PlayerChips) every chip counts as its owner's only one.
		r.Def( "number totalCpuUsage()", ( s, a, t ) => s.TimeBench, "[nodiscard]" );
		// Upstream indexes E2Lib.PlayerChips with an undefined global (owner), so this always returns 0.
		r.Def( "number entity:totalCpuUsage()", ( s, a, t ) => 0.0, "[nodiscard]" );

		r.SetCost( 1 );

		r.Def( "number perf()", ( s, a, t ) =>
		{
			if ( s.Prf >= E2Quota.TickQuota * 0.95 - 200 ) return 0.0;
			if ( s.Prf + s.PrfCount >= E2Quota.HardQuota ) return 0.0;
			if ( s.Prf >= E2Quota.SoftQuota * 2 ) return 0.0;
			return 1.0;
		}, "[nodiscard]" );

		r.Def( "number perf(number n)", ( s, a, t ) =>
		{
			var n = G.Clamp( N( a[0] ), 0, 100 );
			if ( s.Prf >= E2Quota.TickQuota * n * 0.01 ) return 0.0;
			if ( s.Prf + s.PrfCount >= E2Quota.HardQuota * n * 0.01 ) return 0.0;
			if ( n == 100 )
			{
				if ( s.Prf >= E2Quota.SoftQuota * 2 ) return 0.0;
			}
			else if ( s.Prf >= E2Quota.SoftQuota * n * 0.01 ) return 0.0;
			return 1.0;
		}, "[nodiscard]" );

		r.Def( "number minquota()", ( s, a, t ) => s.Prf < E2Quota.SoftQuota ? Math.Floor( E2Quota.SoftQuota - s.Prf ) : 0.0, "[nodiscard]" );

		r.Def( "number maxquota()", ( s, a, t ) =>
		{
			if ( s.Prf < E2Quota.TickQuota )
			{
				var tickquota = E2Quota.TickQuota - s.Prf;
				var hardquota = E2Quota.HardQuota - s.PrfCount - s.Prf + E2Quota.SoftQuota;
				return hardquota < tickquota ? Math.Floor( hardquota ) : Math.Floor( tickquota );
			}
			return 0.0;
		}, "[nodiscard]" );

		r.Def( "number softQuota()", ( s, a, t ) => E2Quota.SoftQuota, "[nodiscard]" );
		r.Def( "number hardQuota()", ( s, a, t ) => E2Quota.HardQuota, "[nodiscard]" );
		r.Def( "number timeQuota()", ( s, a, t ) => E2Quota.TimeQuota, "[nodiscard]" );

		r.SetCost( null );
	}

	/// <summary>The "postinit" callbacks of core.lua, run after every extension registered.</summary>
	public static void PostInit( E2Registry r )
	{
		// handle reset(): the last postexecute hook
		r.RegisterCallback( "postexecute", self =>
		{
			if ( DataFlag( self, "reset" ) )
			{
				self.Entity?.Reset();
				self.Data["reset"] = false;
				// do not execute any other postexecute hooks after this one.
				throw E2RuntimeException.Str( "cancelhook" );
			}
			return null;
		} );

		// select(index, ...): the Nth value after the index, the type's zero element otherwise.
		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			var zero = type.Default;
			r.RegisterFunction( "select", "n" + id + "...", id, null, 5, new[] { "index", "argument1" }, lazy: ( s, args, types ) =>
			{
				var index = N( args[0]( s ) );
				index = G.Clamp( Math.Floor( index ), 1, args.Length - 1 );
				int i = (int)index;
				if ( i != 1 && types[i] != id ) return zero();
				return args[i]( s );
			} );
		}
	}
}
