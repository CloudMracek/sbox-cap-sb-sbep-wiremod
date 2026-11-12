using System;
using System.Collections.Generic;

namespace Wire.E2.Lib;

/// <summary>
/// core/gametick.lua. The file-local registered_chips set is server-global, kept per world in
/// <see cref="WireWorld.Globals"/> (pairs in insertion order); the "Expression2TickClock" Think hook is added to a
/// chip's world when its context is constructed, and triggers the "tick" event for that world's listeners.
/// </summary>
public static class GameTickLib
{
	sealed class Store
	{
		public readonly List<E2Chip> Registered = new();
	}

	const string TickRun = "gametick.tickrun";

	static readonly WireWorld FallbackWorld = new();

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "gametick", out var st ) ) w.Globals["gametick"] = st = new Store();
		return (Store)st;
	}

	static void Think( E2Registry r, WireWorld w )
	{
		var registered = StoreOf( w ).Registered;
		foreach ( var chip in registered.ToArray() )
		{
			// unregistered during this traversal: next() does not visit it
			if ( !registered.Contains( chip ) ) continue;
			// "For some reason entity can be NULL?"
			if ( !chip.IsValid || chip.Context == null ) { registered.Remove( chip ); continue; }
			var data = chip.Context.Data;
			data[TickRun] = true;
			chip.Execute();
			data.Remove( TickRun );
		}

		// E2Lib.triggerEvent("tick"): the listeners from last to first (this world's chips)
		var listening = r.Events["tick"].Listening;
		for ( int i = listening.Count - 1; i >= 0; i-- )
		{
			if ( i >= listening.Count ) continue;
			var ent = listening[i];
			if ( ent.World == w ) ent.ExecuteEvent( "tick", Array.Empty<object?>() );
		}
	}

	public static void Register( E2Registry r )
	{
		r.RegisterCallback( "construct", s =>
		{
			if ( s.Entity?.World is { } w ) w.AddThinkHook( "Expression2TickClock", () => Think( r, w ) );
			return null;
		} );

		r.RegisterCallback( "destruct", s =>
		{
			var w = s.Entity?.World ?? FallbackWorld;
			if ( s.Entity != null ) StoreOf( w ).Registered.Remove( s.Entity );
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "void runOnTick(activate)", ( s, a, t ) =>
		{
			var registered = StoreOf( s.Entity?.World ?? FallbackWorld ).Registered;
			// registered_chips[self.entity]: a chipless context's nil key is a Lua error
			if ( s.Entity == null )
			{
				if ( (double)a[0]! != 0 ) throw new E2InternalException( "entities/gmod_wire_expression2/core/gametick.lua:17: table index is nil" );
				return null;
			}
			if ( (double)a[0]! != 0 ) { if ( !registered.Contains( s.Entity ) ) registered.Add( s.Entity ); }
			else registered.Remove( s.Entity );
			return null;
		}, "[deprecated = \"Use the tick event instead\"]" );

		r.Def( "number tickClk()", ( s, a, t ) => s.Data.TryGetValue( TickRun, out var v ) && v is true ? 1.0 : 0.0,
			"[nodiscard, deprecated = \"Use the tick event instead\"]" );

		r.RegisterEvent( "tick" );
	}
}
