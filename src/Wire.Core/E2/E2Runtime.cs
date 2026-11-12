using System;
using System.Collections.Generic;

namespace Wire.E2;

/// <summary>A compiled runtime operator (RuntimeOperator upstream): statements return null.</summary>
public delegate object? E2Op( E2Context ctx );

/// <summary>
/// A builtin or user function as the compiler calls it: fn(state, args, types). For methods args[0] is `this`;
/// types never include `this`. Operators get their operands in args.
/// </summary>
public delegate object? E2Fn( E2Context ctx, object?[] args, string[] types );

/// <summary>A legacy function that evaluates its own arguments (largs upstream): select().</summary>
public delegate object? E2LazyFn( E2Context ctx, E2Op[] args, string[] types );

/// <summary>Quotas (the e2_* globals of init.lua, from the wire_expression2_quota* convar defaults).</summary>
public static class E2Quota
{
	public static double SoftQuota = 10000;
	public static double HardQuota = 100000;
	public static double TickQuota = 25000;
	/// <summary>wire_expression2_quotatime * 0.001</summary>
	public static double TimeQuota = -1 * 0.001;
	/// <summary>1 / wire_expression2_quota_average</summary>
	public static double TimeAverage = 1.0 / 100;

	/// <summary>updateQuotas() with wire_expression2_unlimited set (true) or the defaults (false).</summary>
	public static void SetUnlimited( bool unlimited )
	{
		if ( unlimited ) { SoftQuota = 1000000; HardQuota = 1000000; TickQuota = 100000; TimeQuota = -1; }
		else { SoftQuota = 10000; HardQuota = 100000; TickQuota = 25000; TimeQuota = -1 * 0.001; }
	}
}

/// <summary>
/// A Lua error raised at runtime. Upstream raises either a plain string (error("perf", 0), error("exit", 0),
/// Lua runtime errors) or a Debug.Error table with userdata.catchable (RuntimeContext:throw).
/// </summary>
public sealed class E2RuntimeException : Exception
{
	/// <summary>The trace of an Error table; null for strings (and for errors thrown before any statement ran).</summary>
	public Trace? Trace { get; }
	public bool Catchable { get; }
	/// <summary>True when the Lua error value is a string rather than an Error table.</summary>
	public bool IsString { get; }

	E2RuntimeException( string message, Trace? trace, bool catchable, bool isString ) : base( message )
	{
		Trace = trace; Catchable = catchable; IsString = isString;
	}

	/// <summary>error(message, 0)</summary>
	public static E2RuntimeException Str( string message ) => new( message, null, false, true );

	/// <summary>error(Error.new(message, trace, { catchable = true }))</summary>
	public static E2RuntimeException Error( string message, Trace? trace, bool catchable = true ) => new( message, trace, catchable, false );

	/// <summary>
	/// E2Lib.unpackException(err): strings are uncatchable with trace { start_line = -1, start_col = -1 }.
	/// Any other exception stands for a Lua runtime error (a string upstream).
	/// </summary>
	public static (bool Catchable, string Message, Trace? Trace) Unpack( Exception ex )
	{
		if ( ex is E2RuntimeException e && !e.IsString ) return (e.Catchable, e.Message, e.Trace);
		return (false, ex.Message, new Trace( -1, -1, -1, -1 ));
	}
}

/// <summary>A runtime scope: variables by name plus vclk (and lookup for the global scope).</summary>
public sealed class E2Scope : Dictionary<string, object?>
{
	/// <summary>vclk: changed variable names, and table/array objects changed in place (vclk[tbl] = true).</summary>
	public HashSet<object> Vclk { get; set; } = new();
	/// <summary>GlobalScope.lookup: table value -> variable names (IOTableTypes assignments).</summary>
	public Dictionary<object, HashSet<string>>? Lookup { get; set; }

	public object? Get( string name ) => TryGetValue( name, out var v ) ? v : null;
	public void Set( string name, object? value ) { if ( value == null ) Remove( name ); else this[name] = value; }
}

/// <summary>The Scopes table: { [0] = global, [1] = ..., }; indices past the end read as nil.</summary>
public sealed class E2ScopeList
{
	E2Scope?[] items = new E2Scope?[16];

	public E2Scope? this[int i]
	{
		get => i >= 0 && i < items.Length ? items[i] : null;
		set
		{
			if ( i >= items.Length ) Array.Resize( ref items, Math.Max( items.Length * 2, i + 1 ) );
			items[i] = value;
		}
	}

	public static E2ScopeList Of( E2Scope global ) { var l = new E2ScopeList(); l[0] = global; return l; }
}

/// <summary>E2Lib.Lambda: { arg_sig, ret, fn }.</summary>
public sealed class E2Lambda
{
	public string ArgSig { get; }
	public string? Ret { get; }
	public Func<object?[], object?> Fn { get; }

	public E2Lambda( string argSig, string? ret, Func<object?[], object?> fn ) { ArgSig = argSig; Ret = ret; Fn = fn; }

	/// <summary>Function:__tostring()</summary>
	public override string ToString() => "function(" + ArgSig + ")" + (Ret != null ? ": " + Ret : "");

	/// <summary>Function:Unwrap(arg_sig, ctx)</summary>
	public Func<object?[], object?> Unwrap( string argSig, E2Context ctx )
	{
		if ( ArgSig == argSig ) return Fn;
		throw ctx.ForceThrow( "Incorrect function signature passed, expected (" + argSig + ") got (" + ArgSig + ")" );
	}
}

/// <summary>E2Lib.RuntimeContext: the state every compiled operator gets.</summary>
public sealed class E2Context
{
	public E2Registry Registry { get; }
	public E2Scope GlobalScope { get; }
	public E2ScopeList Scopes;
	public int ScopeID;
	public E2Scope Scope;

	public double Prf, PrfCount, PrfBench, Time, TimeBench;
	public int StackDepth;
	/// <summary>Nesting of user function / lambda / include calls, guarding the C# stack (upstream: Lua "stack overflow").</summary>
	public int CallDepth;
	public const int MaxCallDepth = 400;

	/// <summary>The chip running this context (game.GetWorld() upstream when there is none).</summary>
	public E2Chip? Entity;
	public object? Player;

	public Trace? Trace;
	public bool Break, Continue, Return;
	public object? ReturnVal;

	public Dictionary<string, E2Fn> Funcs = new();
	public Dictionary<string, string?> FuncsRet = new();
	public Dictionary<string, object?> Data = new();
	public bool Strict;
	public string? TriggerInput;
	/// <summary>context.resetting</summary>
	public bool Resetting;

	public E2Context( E2Registry registry )
	{
		Registry = registry;
		GlobalScope = new E2Scope { Lookup = new( ReferenceEqualityComparer.Instance ) };
		Scopes = E2ScopeList.Of( GlobalScope );
		ScopeID = 0;
		Scope = GlobalScope;
	}

	/// <summary>RuntimeContextBuilder:withInputs / withOutputs / withPersists.</summary>
	public E2Context WithIO( IReadOnlyDictionary<string, string> vars, bool vclk )
	{
		foreach ( var (k, v) in vars )
		{
			GlobalScope.Set( k, Registry.DefaultFor( v ) );
			if ( vclk ) GlobalScope.Vclk.Add( k );
		}
		return this;
	}

	/// <summary>RuntimeContextBuilder:withDeltaVars</summary>
	public E2Context WithDeltaVars( IEnumerable<string> vars )
	{
		foreach ( var k in vars ) GlobalScope.Set( "$" + k, GlobalScope.Get( k ) );
		return this;
	}

	/// <summary>
	/// RuntimeContext:throw(message, default): returns the default unless @strict, where it raises a catchable error.
	/// </summary>
	public T Throw<T>( string message, T @default )
	{
		if ( !Strict ) return @default;
		throw E2RuntimeException.Error( message, Trace );
	}

	/// <summary>RuntimeContext:forceThrow(message). Returns the exception so callers can write `throw ctx.ForceThrow(...)`.</summary>
	public E2RuntimeException ForceThrow( string message ) => E2RuntimeException.Error( message, Trace );

	public void PushScope()
	{
		var scope = new E2Scope();
		Scope = scope;
		ScopeID++;
		Scopes[ScopeID] = scope;
	}

	public void PopScope()
	{
		Scopes[ScopeID] = null;
		ScopeID--;
		Scope = Scopes[ScopeID]!;
	}

	/// <summary>Enters a user function, lambda or include body.</summary>
	internal void EnterCall()
	{
		if ( ++CallDepth > MaxCallDepth ) { CallDepth--; throw E2RuntimeException.Str( "stack overflow" ); }
	}

	internal void LeaveCall() => CallDepth--;
}
