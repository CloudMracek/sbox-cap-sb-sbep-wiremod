using System;
using System.Collections.Generic;
using System.Diagnostics;
using Wire.Gates;

namespace Wire.E2;

/// <summary>
/// gmod_wire_expression2 (entities/gmod_wire_expression2/init.lua): compiles E2 code, maps @inputs/@outputs to
/// wire ports, runs the script on triggers and keeps the ops / quota bookkeeping.
/// </summary>
public class E2Chip : WireNode, IWireMemory
{
	public E2Registry Registry { get; }

	public E2Chip( WireWorld world, E2Registry? registry = null ) : base( world )
	{
		Registry = registry ?? E2Registry.Standard;
		// ENT:Initialize
		WireLib.CreateInputs( this, Array.Empty<string>() );
		WireLib.CreateOutputs( this, Array.Empty<string>() );
	}

	public override string ClassName => "gmod_wire_expression2";
	string debugName = "Expression 2";
	public override string WireDebugName => debugName;
	public override bool WantsThink => true;

	/// <summary>self.name</summary>
	public string Name { get; private set; } = "(generic)";
	/// <summary>self.error</summary>
	public bool HasError { get; private set; } = true;
	/// <summary>The last message passed to <see cref="Error"/>.</summary>
	public string? LastError { get; private set; }
	public E2Context? Context { get; private set; }
	public E2Op? Script { get; private set; }
	public PPDirectives? Directives { get; private set; }
	public Dictionary<string, Dictionary<string, Action<E2Context, object?[]>>>? RegisteredEvents { get; private set; }
	public bool First { get; internal set; }
	public bool Duped { get; internal set; }
	public bool DupeFinished { get; internal set; }
	public bool Removing { get; private set; }
	/// <summary>self.lastResetOrError</summary>
	public double? LastReset { get; internal set; }
	/// <summary>self.original</summary>
	public string? Original { get; private set; }
	/// <summary>self.buffer: the preprocessed code.</summary>
	public string? Buffer { get; private set; }
	public Dictionary<string, string> IncludeFiles { get; private set; } = new();

	E2Scope? globalScope;
	HashSet<string> dvars = new();
	Dictionary<string, E2Include>? includes;
	Dictionary<string, string> globvarsMut = new();
	bool pendingReset;

	static double SysTime() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

	void SetOverlay( string text ) => OverlayText = text;

	/// <summary>selfaware.lua: this.name = name; this.WireDebugName = debugName (unchanged when null).</summary>
	internal void SetName( string name, string? wireDebugName = null )
	{
		Name = name;
		if ( wireDebugName != null ) debugName = wireDebugName;
	}

	/// <summary>ENT:SetOverlayText(text), as selfaware.lua calls it.</summary>
	internal void SetOverlayText( string text ) => SetOverlay( text );

	/// <summary>
	/// self.entity.Use, as player.lua sets it (runOnUse, the chipUsed event): called with the activator when a player
	/// uses the chip (through <see cref="Lib.PlayerLib.ChipUse"/>); null when the chip does not handle use.
	/// </summary>
	public Action<IGameEntity?>? Use { get; internal set; }
	/// <summary>Entity:SetUseType(): 0 CONTINUOUS_USE (the default), 3 SIMPLE_USE (once per key press).</summary>
	public int UseType { get; internal set; }

	// ---- hooks ----

	void CallHook( string hook )
	{
		if ( Context == null ) return;
		Registry.CallHook( hook, Context );
	}

	/// <summary>ENT:PCallHook(name)</summary>
	void PCallHook( string hook )
	{
		try { CallHook( hook ); }
		catch ( Exception ex ) { Error( "Expression 2 (" + Name + "): " + E2RuntimeException.Unpack( ex ).Message ); }
	}

	/// <summary>ENT:Destruct()</summary>
	public void Destruct()
	{
		PCallHook( "destruct" );
		if ( RegisteredEvents == null ) return;
		foreach ( var evt in RegisteredEvents.Keys )
		{
			if ( !Registry.Events.TryGetValue( evt, out var e ) ) continue;
			if ( e.Destructor != null && Context != null ) e.Destructor( Context );
			e.Listening.Remove( this );
		}
	}

	// ---- perf ----

	/// <summary>ENT:UpdatePerf()</summary>
	public void UpdatePerf()
	{
		var context = Context;
		if ( context == null || HasError ) return;
		double averageWeight = 1 - E2Quota.TimeAverage;
		context.PrfBench = context.PrfBench * averageWeight + context.Prf * E2Quota.TimeAverage;
		context.PrfCount = context.PrfCount + context.Prf - E2Quota.SoftQuota;
		context.TimeBench = context.TimeBench * averageWeight + context.Time * E2Quota.TimeAverage;
		if ( context.PrfCount < 0 ) context.PrfCount = 0;
		context.Prf = 0;
		context.Time = 0;
	}

	string At( Trace? t ) => t == null ? "" : " (at line " + t.StartLine + ", char " + t.StartCol + ")";

	/// <summary>The error handling after pcall(script, context) in ENT:Execute / ENT:ExecuteEvent.</summary>
	void HandleScriptError( Exception ex )
	{
		var context = Context!;
		var (_, msg, trace) = E2RuntimeException.Unpack( ex );
		if ( msg == "perf" )
		{
			trace = context.Trace ?? trace;
			UpdatePerf();
			Error( "Expression 2 (" + Name + "): tick quota exceeded" + At( trace ), "tick quota exceeded" );
		}
		else if ( msg != "exit" )
		{
			if ( trace != null )
				Error( "Expression 2 (" + Name + "): Runtime error '" + msg + "' at line " + trace.StartLine + ", char " + trace.StartCol, "script error" );
			else
			{
				trace = context.Trace;
				Error( "Expression 2 (" + Name + "): Internal error '" + msg + "'" + (trace == null ? "" : " at line " + trace.StartLine + ", char " + trace.StartCol), "script error" );
			}
		}
	}

	bool EnterStack()
	{
		var context = Context!;
		context.StackDepth++;
		if ( context.StackDepth >= 150 )
		{
			Error( "Expression 2 (" + Name + "): stack quota exceeded", "stack quota exceeded" );
			return true;
		}
		return true;
	}

	void ResetMutGlobals()
	{
		if ( Directives!.Strict ) return;
		foreach ( var (k, type) in globvarsMut ) globalScope!.Set( k, Registry.DefaultFor( type ) );
	}

	void CheckHardQuota()
	{
		var context = Context!;
		if ( context.PrfCount + context.Prf - E2Quota.SoftQuota > E2Quota.HardQuota )
			Error( "Expression 2 (" + Name + "): tick quota exceeded" + At( context.Trace ), "hard quota exceeded" );
	}

	// ---- execution ----

	/// <summary>ENT:Execute(script): runs the main script, or another one (a timer callback) the same way.</summary>
	public void Execute( E2Op? script = null )
	{
		var context = Context;
		script ??= Script;
		if ( context == null || script == null || HasError || context.Resetting ) return;

		double bench = SysTime();
		PCallHook( "preexecute" );

		EnterStack();
		try { script( context ); }
		catch ( Exception ex ) { HandleScriptError( ex ); }
		context.StackDepth--;

		bool forceTriggerOutputs = First || Duped;
		First = false;
		Duped = false;
		context.TriggerInput = null;

		PCallHook( "postexecute" );

		TriggerOutputs( forceTriggerOutputs );

		// Refresh input values (the script may have assigned to them)
		foreach ( var k in Directives!.Inputs.Lookup.Keys )
		{
			if ( globalScope!.Get( k ) != null && Inputs != null && Inputs.TryGetValue( k, out var input ) )
				globalScope.Set( k, InputValue( input ) );
		}

		globalScope!.Vclk = new();
		ResetMutGlobals();

		context.Time += SysTime() - bench;
		CheckHardQuota();

		if ( HasError ) Destruct();
	}

	/// <summary>Runs <paramref name="body"/> inside the chip as UnsafeExtCall does: a script error stops the chip like any other.</summary>
	public void RunProtected( Action body )
	{
		if ( Context == null || HasError ) return;
		try { body(); }
		catch ( Exception ex ) { HandleScriptError( ex ); }
		if ( HasError ) Destruct();
	}

	/// <summary>ENT:ExecuteEvent(evt, args)</summary>
	public void ExecuteEvent( string evt, object?[] args )
	{
		var context = Context;
		if ( context == null || HasError || context.Resetting ) return;
		if ( RegisteredEvents == null || !RegisteredEvents.TryGetValue( evt, out var handlers ) ) return;

		double bench = SysTime();
		PCallHook( "preexecute" );

		foreach ( var handler in new List<Action<E2Context, object?[]>>( handlers.Values ) )
		{
			EnterStack();
			try { handler( context, args ); }
			catch ( Exception ex ) { HandleScriptError( ex ); }
			context.StackDepth--;
		}

		context.TriggerInput = null;

		PCallHook( "postexecute" );
		TriggerOutputs();

		globalScope!.Vclk = new();
		ResetMutGlobals();

		context.Time += SysTime() - bench;
		CheckHardQuota();

		if ( HasError ) Destruct();
	}

	// ---- hi-speed memory (ENT:ReadCell / ENT:WriteCell): the readCell / writeCell events ----

	/// <summary>A chip always has the methods; they return nil without the event (wirelink.lua's isHiSpeed relies on it).</summary>
	public bool HasReadCell => true;
	public bool HasWriteCell => true;

	/// <summary>ENT:ReadCell(Address): runs the readCell event; nil on hispeedSetError, an error or no handler.</summary>
	public double? ReadCell( double address )
	{
		if ( HasError || Context == null || RegisteredEvents == null || !RegisteredEvents.ContainsKey( "readCell" ) ) return null;
		var ctx = Context;
		ctx.Data["hispeedIOError"] = false;
		ctx.Data["readCellValue"] = 0.0;
		ExecuteEvent( "readCell", new object?[] { address } );
		if ( ctx.Data["hispeedIOError"] is true || HasError ) return null;
		return ctx.Data["readCellValue"] as double?;
	}

	/// <summary>ENT:WriteCell(addr, value): runs the writeCell event; false (nil) on hispeedSetError, an error or no handler.</summary>
	public bool WriteCell( double address, double value )
	{
		if ( HasError || Context == null || RegisteredEvents == null || !RegisteredEvents.ContainsKey( "writeCell" ) ) return false;
		var ctx = Context;
		ctx.Data["hispeedIOError"] = false;
		ExecuteEvent( "writeCell", new object?[] { address, value } );
		return !(ctx.Data["hispeedIOError"] is true || HasError);
	}

	/// <summary>ENT:Think()</summary>
	public override bool Think()
	{
		NextThink( World.CurTime + 0.030303 );
		if ( pendingReset )
		{
			// timer.Simple(0, function() self:Setup(self.original, self.inc_files) end)
			pendingReset = false;
			Setup( Original ?? "", IncludeFiles );
			return true;
		}
		var context = Context;
		if ( context == null || HasError ) return true;
		UpdatePerf();
		if ( context.PrfCount < 0 ) context.PrfCount = 0;
		context.Prf = 0;
		context.Time = 0;
		return true;
	}

	// ---- errors ----

	/// <summary>ENT:Error(message, overlaytext)</summary>
	public void Error( string message, string? overlay = null )
	{
		SetOverlay( Name + "\n(" + (overlay ?? "script error") + ")" );
		HasError = true;
		LastError = message;
		LastReset = World.CurTime;
		World.OnError?.Invoke( this, message );
	}

	// ---- compiling ----

	/// <summary>ENT:CompileCode(buffer, files)</summary>
	void CompileCode( string buffer, Dictionary<string, string> files )
	{
		Original = buffer;

		var (ppOk, directives, code, pp) = PreProcessor.Execute( buffer, Registry );
		if ( !ppOk ) { Error( pp.Errors[0].Message ); return; }

		Buffer = code;
		HasError = false;

		Name = directives.Name ?? "";
		if ( Name == "" )
		{
			Name = "generic";
			debugName = "Expression 2";
		}
		else debugName = "E2 - " + Name;

		Directives = directives;

		var (tokOk, tokens, tokenizer) = Tokenizer.Execute( code );
		if ( !tokOk ) { Error( tokenizer.Errors[0].Message ); return; }

		var (parseOk, tree, perr, parser) = Parser.Execute( tokens );
		if ( !parseOk ) { Error( perr!.Message ); return; }

		if ( !PrepareIncludes( files ) ) return;

		var (ok, script, cerr, inst) = E2Compiler.Execute( Registry, tree!, directives, parser.DeltaVars, includes, World.GameOrEmpty );
		if ( !ok ) { Error( cerr!.Message ); return; }

		Script = script;
		RegisteredEvents = inst.RegisteredEvents;
		dvars = parser.DeltaVars;
		globvarsMut = new();
		foreach ( var (k, v) in inst.GlobalVars ) globvarsMut[k] = v.Type;

		ResetContext();
	}

	/// <summary>ENT:PrepareIncludes(files)</summary>
	bool PrepareIncludes( Dictionary<string, string> files )
	{
		IncludeFiles = files;
		includes = new();
		foreach ( var (file, buf) in files )
		{
			var (ppOk, _, code, pp) = PreProcessor.Execute( buf, Registry, Directives );
			if ( !ppOk ) { Error( "(" + file + ") " + pp.Errors[0].Message ); return false; }
			var (tokOk, tokens, tokenizer) = Tokenizer.Execute( code );
			if ( !tokOk ) { Error( "(" + file + ") " + tokenizer.Errors[0].Message ); return false; }
			var (parseOk, tree, perr, parser) = Parser.Execute( tokens );
			if ( !parseOk ) { Error( "(" + file + ") " + perr!.Message ); return false; }
			includes[file] = new E2Include( tree!, parser.DeltaVars );
		}
		return true;
	}

	object? InputValue( WireInput input )
	{
		var t = Registry.TypeByName( input.Type );
		return t?.InputSerialize != null ? t.InputSerialize( Context, input.Value ) : input.Value;
	}

	string WireType( string id ) => Registry.TypeById( id )?.Name ?? WireTypes.Normal;

	/// <summary>ENT:ResetContext()</summary>
	void ResetContext()
	{
		var d = Directives!;
		double resetPrfMult = 1;
		if ( LastReset is double last )
		{
			double passed = World.CurTime - last;
			resetPrfMult = Math.Max( 0.1, (30 - passed) / 30 );
		}
		LastReset = World.CurTime;

		var old = Context;
		var context = new E2Context( Registry ) { Entity = this, Player = Owner, Strict = d.Strict };
		if ( old != null )
		{
			context.Prf = old.Prf * resetPrfMult;
			context.PrfCount = old.PrfCount * resetPrfMult;
			context.PrfBench = old.PrfBench * resetPrfMult;
			context.Time = old.Time * resetPrfMult;
			context.TimeBench = old.TimeBench * resetPrfMult;
		}
		Context = context;
		globalScope = context.GlobalScope;

		var convInputs = new List<string>();
		foreach ( var t in d.Inputs.Types ) convInputs.Add( WireType( t! ) );
		var convOutputs = new List<string>();
		foreach ( var t in d.Outputs.Types ) convOutputs.Add( WireType( t! ) );

		WireLib.AdjustInputs( this, d.Inputs.Names, convInputs, d.Inputs.Descriptions );
		WireLib.AdjustOutputs( this, d.Outputs.Names, convOutputs, d.Outputs.Descriptions );

		foreach ( var (k, v) in d.Inputs.Lookup )
		{
			globalScope.Set( k, Registry.DefaultFor( v ) );
			globvarsMut.Remove( k );
		}
		foreach ( var (k, v) in d.Outputs.Lookup )
		{
			globalScope.Set( k, Registry.DefaultFor( v ) );
			globalScope.Vclk.Add( k );
			globvarsMut.Remove( k );
		}
		foreach ( var (k, v) in d.Persist.Lookup )
		{
			globalScope.Set( k, Registry.DefaultFor( v ) );
			globvarsMut.Remove( k );
		}

		ResetMutGlobals();

		foreach ( var (k, input) in Inputs! ) globalScope.Set( k, InputValue( input ) );

		foreach ( var k in dvars ) globalScope.Set( "$" + k, globalScope.Get( k ) );

		HasError = false;
	}

	static bool SameFiles( Dictionary<string, string> a, Dictionary<string, string> b )
	{
		foreach ( var (k, v) in a ) if ( !b.TryGetValue( k, out var w ) || w != v ) return false;
		foreach ( var (k, v) in b ) if ( !a.TryGetValue( k, out var w ) || w != v ) return false;
		return true;
	}

	/// <summary>ENT:Setup(buffer, includes, restore, forcecompile)</summary>
	public void Setup( string buffer, Dictionary<string, string>? includeFiles = null, bool restore = false, bool forceCompile = false )
	{
		includeFiles ??= new();
		if ( Script != null ) Destruct();

		if ( forceCompile || Original != buffer || !SameFiles( IncludeFiles, includeFiles ) || Directives == null )
		{
			Script = null;
			RegisteredEvents = null;
			CompileCode( buffer, includeFiles );
		}
		else ResetContext();

		SetOverlay( Name );

		if ( Context != null )
		{
			try { CallHook( "construct" ); }
			catch ( Exception ex )
			{
				var msg = E2RuntimeException.Unpack( ex ).Message;
				try
				{
					CallHook( "destruct" );
					Error( msg + "\nDestruct hooks succeeded." );
				}
				catch ( Exception ex2 ) { Error( msg + "\n" + E2RuntimeException.Unpack( ex2 ).Message ); }
				return;
			}
		}

		Duped = false;

		if ( !restore )
		{
			First = true;
			Execute();
			Think();
		}

		if ( RegisteredEvents != null && Context != null )
		{
			foreach ( var evt in RegisteredEvents.Keys )
			{
				if ( !Registry.Events.TryGetValue( evt, out var e ) ) continue;
				e.Constructor?.Invoke( Context );
				e.Listening.Add( this );
			}
		}

		NextThink( World.CurTime );
	}

	/// <summary>ENT:Reset(): stops execution now and sets the chip up again on the next tick.</summary>
	public void Reset()
	{
		if ( Context != null ) Context.Resetting = true;
		pendingReset = true;
		NextThink( World.CurTime );
	}

	/// <summary>`self.entity.trigger = { false, {} }`: while set, input changes do not execute the chip (wiring.lua).</summary>
	public bool SuppressTrigger { get; set; }

	/// <summary>ENT:TriggerInput(key, value)</summary>
	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( HasError || Directives == null || globalScope == null ) return;
		if ( !Directives.Inputs.Lookup.TryGetValue( name, out var t ) ) return;

		globalScope.Set( "$" + name, globalScope.Get( name ) );
		var type = Registry.TypeById( t );
		globalScope.Set( name, type?.InputSerialize != null ? type.InputSerialize( Context, value ) : value );

		ExecuteEvent( "input", new object?[] { name } );

		if ( !SuppressTrigger && (Directives.TriggerAll == true || Directives.TriggerNames.Contains( name )) )
		{
			Context!.TriggerInput = name;
			Execute();
			if ( Context != null ) Context.TriggerInput = null;
		}
	}

	/// <summary>ENT:TriggerOutputs(force)</summary>
	public void TriggerOutputs( bool force = false )
	{
		if ( Directives == null || globalScope == null ) return;
		foreach ( var (key, t) in Directives.Outputs.Lookup )
		{
			if ( !globalScope.Vclk.Contains( key ) && !force ) continue;
			var type = Registry.TypeById( t );
			var value = type?.OutputSerialize != null ? type.OutputSerialize( Context, globalScope.Get( key ) ) : globalScope.Get( key );
			if ( value == null || Outputs == null || !Outputs.ContainsKey( key ) ) continue;
			WireLib.TriggerOutput( this, key, value );
		}
	}

	/// <summary>ENT:OnRemove()</summary>
	protected override void OnRemove()
	{
		if ( !HasError && !Removing )
		{
			Removing = true;
			Destruct();
		}
	}

	/// <summary>The value of a global variable (inputs, outputs, persists and globals), for tests and tools.</summary>
	public object? GetVar( string name ) => globalScope?.Get( name );
}

/// <summary>E2Lib.compileScript(code): compiles a script into a runner, as data_static/expression2/tests uses.</summary>
public static class E2Script
{
	/// <summary>
	/// Returns (true, run) or (false, error message). run() executes construct hooks, the script and destruct hooks
	/// in a fresh context and returns (true, null) or (false, error), with exit() counting as success.
	/// </summary>
	public static (bool Ok, string? Error, Func<(bool Ok, string? Error)>? Run) Compile( string code, E2Registry? registry = null )
	{
		var (ok, error, run, _) = CompileWithUsage( code, registry );
		return (ok, error, run);
	}

	/// <summary><see cref="Compile"/>, also returning the builtins the script resolved (null if compiling failed).</summary>
	public static (bool Ok, string? Error, Func<(bool Ok, string? Error)>? Run, IReadOnlyCollection<E2Function>? Used) CompileWithUsage( string code, E2Registry? registry = null )
	{
		registry ??= E2Registry.Standard;

		var (ppOk, directives, processed, pp) = PreProcessor.Execute( code, registry );
		if ( !ppOk ) return (false, pp.Errors[0].Message, null, null);

		var (tokOk, tokens, tokenizer) = Tokenizer.Execute( processed );
		if ( !tokOk ) return (false, tokenizer.Errors[0].Message, null, null);

		var (parseOk, tree, perr, parser) = Parser.Execute( tokens );
		if ( !parseOk ) return (false, perr!.Message, null, null);

		var (ok, script, cerr, compiler) = E2Compiler.Execute( registry, tree!, directives, parser.DeltaVars, new() );
		if ( !ok ) return (false, cerr!.Message, null, null);

		var ctx = new E2Context( registry ) { Strict = directives.Strict }
			.WithIO( directives.Inputs.Lookup, false )
			.WithIO( directives.Outputs.Lookup, true )
			.WithIO( directives.Persist.Lookup, false )
			.WithDeltaVars( parser.DeltaVars );

		return (true, null, () =>
		{
			Exception? why = null;
			try { registry.CallHook( "construct", ctx ); }
			catch ( Exception ex ) { why = ex; }
			if ( why == null )
			{
				try { script!( ctx ); }
				catch ( Exception ex ) { why = ex; }
			}

			try { registry.CallHook( "destruct", ctx ); }
			catch ( Exception ) { }

			if ( why == null ) return (true, null);
			var (_, msg, trace) = E2RuntimeException.Unpack( why );
			if ( msg == "exit" ) return (true, null);
			if ( msg == "perf" )
			{
				// Upstream indexes the (missing) trace of the "perf" string error; use the context's.
				var t = trace ?? ctx.Trace;
				return (false, "tick quota exceeded" + (t == null ? "" : " (at line " + t.StartLine + ", char " + t.StartCol + ")"));
			}
			if ( trace != null ) return (false, "Runtime error: '" + msg + "' at line " + trace.StartLine + ", col " + trace.StartCol);
			return (false, msg);
		}, compiler.UsedFunctions);
	}
}
