using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire;

/// <summary>
/// The HL-ZASM compiler of wire/client/hlzasm: the Lua files translated by tools/lua2cs.py (HcCompiler, HcOpcodes, HcExpression, HcPreprocess,
/// HcSyntax, HcCodetree, HcOptimize, HcOutput, HcTokenizer) plus the ZCPU editor mode (ModeZcpu) whose keyword tables the tokenizer reads,
/// and the GMod/Lua globals those files call. Load() runs them in the order the game does: cpulib (instruction table), the editor mode,
/// then hc_compiler.lua, whose include() calls pull in the rest.
/// </summary>
public static class Hlzasm
{
	static bool loaded;

	public static LuaT HCOMP => (LuaT)Lx.G["HCOMP"]!;

	public static void Load()
	{
		if ( loaded ) return;
		loaded = true;
		InstallGlobals();
		CpuLibLua.Install();
		foreach ( var (path, load) in new (string, Action)[]
		{
			("wire/client/hlzasm/hc_opcodes.lua", HcOpcodes.Load),
			("wire/client/hlzasm/hc_expression.lua", HcExpression.Load),
			("wire/client/hlzasm/hc_preprocess.lua", HcPreprocess.Load),
			("wire/client/hlzasm/hc_syntax.lua", HcSyntax.Load),
			("wire/client/hlzasm/hc_codetree.lua", HcCodetree.Load),
			("wire/client/hlzasm/hc_optimize.lua", HcOptimize.Load),
			("wire/client/hlzasm/hc_output.lua", HcOutput.Load),
			("wire/client/hlzasm/hc_tokenizer.lua", HcTokenizer.Load),
		} ) Lx.Includes[path] = load;
		ModeZcpu.Load();
		HcCompiler.Load();
	}

	/// <summary>The outcome of Compile: the bytes by address, or the error message and position HCOMP reports.</summary>
	public sealed class Result
	{
		public bool Ok;
		public SortedDictionary<int, double> Bytes = new();
		public string? Error;
		/// <summary>The C# stack of a Lua error: the frames name lines of the generated Hc*.cs files.</summary>
		public string? Trace;
		public (double Line, double Col, string File)? ErrorPosition;
		public List<string> Warnings = new();
		public double WritePointer;
	}

	/// <summary>
	/// CPULib.Compile (cpulib.lua): HCOMP:StartCompile with a write callback, the platform and location, then HCOMP:Compile until it
	/// returns false. Lua errors end the compile; HCOMP.ErrorMessage / ErrorPosition carry the report.
	/// </summary>
	public static Result Compile( string source, string fileName = "source", string platform = "CPU", string? sourceDirectory = null )
	{
		Load();
		CpuLibLua.Sync();
		var r = new Result();
		var onWrite = new LuaFn( a => { r.Bytes[(int)Lx.N( a[1] )] = Lx.N( a[2] ); return Lx.None; } );
		try
		{
			var warnings = Lx.First( Lx.CallM( HCOMP, "StartCompile", source, fileName, onWrite, null ) ) as LuaT;
			var settings = (LuaT)HCOMP["Settings"]!;
			settings["CurrentPlatform"] = platform;
			HCOMP["Location"] = sourceDirectory ?? platform + "chip";
			while ( Lx.Truthy( Lx.First( Lx.CallM( HCOMP, "Compile" ) ) ) ) { }
			r.Ok = true;
			if ( warnings != null ) foreach ( var (_, w) in warnings.IPairs() ) r.Warnings.Add( Lx.S( Lx.Index( w, "message" ) ) );
		}
		catch ( LuaError e )
		{
			r.Trace = e.StackTrace;
			r.Error = HCOMP["ErrorMessage"] as string ?? "Internal error: " + e.Message;
			if ( HCOMP["ErrorPosition"] is LuaT p ) r.ErrorPosition = (Lx.N( p["Line"] ), Lx.N( p["Col"] ), (string)p["File"]!);
		}
		r.WritePointer = HCOMP["WritePointer"] is double wp ? wp : 0;
		return r;
	}

	static void InstallGlobals()
	{
		var G = Lx.G;
		G["isnumber"] = Lx.Fn1( a => Lx.IsNum( Lx.Arg( a, 0 ) ) );
		G["istable"] = Lx.Fn1( a => Lx.Arg( a, 0 ) is LuaT );
		G["setmetatable"] = new LuaFn( a => { ((LuaT)a[0]!).Meta = a[1] as LuaT; return new[] { a[0] }; } );
		G["Color"] = Lx.Fn1( a => Lx.Tbl( ("r", Lx.Arg( a, 0 )), ("g", Lx.Arg( a, 1 )), ("b", Lx.Arg( a, 2 )), ("a", Lx.Arg( a, 3 ) ?? 255.0) ) );
		( (LuaT)G["table"]! )["Copy"] = Lx.Fn1( a => CopyTable( (LuaT)a[0]! ) );

		// GAP: the editor's draw and timer libraries (zcpu.lua Think/Paint use them; the compiler never calls those)
		G["draw"] = Lx.Tbl( ("WordBox", new LuaFn( _ => throw new LuaError( "draw.WordBox: the editor layer draws the hint box" ) )) );
		G["timer"] = Lx.Tbl( ("Simple", new LuaFn( _ => throw new LuaError( "timer.Simple: the editor layer owns the hint box timer" ) )) );
		G["WireLib"] = Lx.Tbl( ("Trim", Lx.Fn1( a => Lx.Arg( a, 0 ) is string s ? LuaPattern.Gsub( s, "^%s*(.-)%s*$", "%1" ).Result : null )) );
		G["WireTextEditor"] = Lx.Tbl( ("Modes", new LuaT()) );
	}

	static LuaT CopyTable( LuaT t )
	{
		var c = new LuaT();
		foreach ( var kv in t.Pairs() ) c[kv.Key] = kv.Value is LuaT sub ? CopyTable( sub ) : kv.Value;
		return c;
	}
}
