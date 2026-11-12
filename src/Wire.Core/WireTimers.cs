using System;
using System.Collections.Generic;

namespace Wire;

/// <summary>
/// GMod's named timer library (timer.Create / Adjust / Start / Remove / Pause / UnPause / Toggle / RepsLeft / TimeLeft),
/// driven by <see cref="WireWorld.CurTime"/>: <see cref="WireWorld.Tick"/> runs every due timer once per tick, in
/// creation order. A timer is due when CurTime - last &gt;= delay; firing sets last = CurTime and counts one
/// repetition before the callback runs, so RepsLeft is 0 inside the last call. Repetitions 0 repeat forever; a timer
/// is removed once it has done all of its repetitions (unless its callback re-armed it).
/// </summary>
public sealed class WireTimers
{
	sealed class Entry
	{
		public double Delay, Last, PausedLeft;
		public int Reps, Done;
		public bool Paused;
		public Action Fn = null!;
	}

	readonly Dictionary<string, Entry> timers = new();
	readonly List<string> order = new();
	readonly Func<double> now;

	public WireTimers( Func<double> now ) => this.now = now;

	public int Count => timers.Count;

	/// <summary>The timer names in creation order (timer.Simple ones start with "\0simple").</summary>
	public IReadOnlyList<string> Names => order;

	/// <summary>(int) cast of a Lua number, as the C side reads repetitions.</summary>
	static int Int( double d ) => double.IsNaN( d ) ? 0 : d >= int.MaxValue ? int.MaxValue : d <= int.MinValue ? int.MinValue : (int)d;

	/// <summary>timer.Create: replaces a timer of the same name and starts it.</summary>
	public void Create( string name, double delay, double reps, Action fn )
	{
		Remove( name );
		timers[name] = new Entry { Delay = delay, Reps = Int( reps ), Fn = fn, Last = now() };
		order.Add( name );
	}

	int simple;

	/// <summary>timer.Simple: an anonymous one-shot timer.</summary>
	public void Simple( double delay, Action fn ) => Create( "\0simple" + simple++, delay, 1, fn );

	public bool Exists( string name ) => timers.ContainsKey( name );

	public void Remove( string name )
	{
		if ( timers.Remove( name ) ) order.Remove( name );
	}

	/// <summary>timer.Adjust: new delay (and repetitions / function when given); the countdown and repetitions start over.</summary>
	public bool Adjust( string name, double delay, double? reps = null, Action? fn = null )
	{
		if ( !timers.TryGetValue( name, out var t ) ) return false;
		t.Delay = delay;
		if ( reps.HasValue ) t.Reps = Int( reps.Value );
		if ( fn != null ) t.Fn = fn;
		t.Done = 0;
		t.Last = now();
		if ( t.Paused ) t.PausedLeft = delay;
		return true;
	}

	/// <summary>timer.Start: restarts the countdown and the repetitions, unpausing.</summary>
	public bool Start( string name )
	{
		if ( !timers.TryGetValue( name, out var t ) ) return false;
		t.Done = 0;
		t.Last = now();
		t.Paused = false;
		return true;
	}

	public bool Pause( string name )
	{
		if ( !timers.TryGetValue( name, out var t ) || t.Paused ) return false;
		t.Paused = true;
		t.PausedLeft = t.Delay - (now() - t.Last);
		return true;
	}

	public bool UnPause( string name )
	{
		if ( !timers.TryGetValue( name, out var t ) || !t.Paused ) return false;
		t.Paused = false;
		t.Last = now() - (t.Delay - t.PausedLeft);
		return true;
	}

	public bool Toggle( string name )
	{
		if ( !timers.TryGetValue( name, out var t ) ) return false;
		return t.Paused ? UnPause( name ) : Pause( name );
	}

	/// <summary>timer.RepsLeft: nil (null) for a missing timer; negative for endless ones once they fired.</summary>
	public double? RepsLeft( string name ) => timers.TryGetValue( name, out var t ) ? t.Reps - t.Done : null;

	/// <summary>timer.TimeLeft: negative while paused.</summary>
	public double? TimeLeft( string name ) =>
		timers.TryGetValue( name, out var t ) ? t.Paused ? -t.PausedLeft : t.Delay - (now() - t.Last) : null;

	/// <summary>Fires the due timers (one call each), in creation order.</summary>
	public void Run( Action<string, Exception>? onError = null )
	{
		if ( order.Count == 0 ) return;
		foreach ( var name in order.ToArray() )
		{
			if ( !timers.TryGetValue( name, out var t ) || t.Paused ) continue;
			double cur = now();
			if ( cur - t.Last < t.Delay ) continue;
			t.Done++;
			t.Last = cur;
			try { t.Fn(); }
			catch ( Exception e ) { onError?.Invoke( name, e ); }
			if ( timers.TryGetValue( name, out var after ) && after == t && t.Reps != 0 && t.Done >= t.Reps ) Remove( name );
		}
	}
}
