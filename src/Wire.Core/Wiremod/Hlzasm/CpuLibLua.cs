using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;

namespace Wire;

/// <summary>
/// CPULib as the Lua files of the HL-ZASM compiler see it: the table CPULib with InstructionTable (a 1-based array of rows with the
/// field names of the Lua Entry()), RemoveInstructionHooks and CreateInstructionHooks, CPUName. The data lives in the typed CPULib
/// (CpuLib.cs); this view is rebuilt from it before the hooks run and before a compile.
/// </summary>
public static class CpuLibLua
{
	public static LuaT Table => (LuaT)Lx.G["CPULib"]!;

	public static void Install()
	{
		var t = new LuaT();
		Lx.G["CPULib"] = t;
		t["InstructionTable"] = new LuaT();
		t["RemoveInstructionHooks"] = new LuaT();
		t["CreateInstructionHooks"] = new LuaT();
		t["Validate"] = new LuaFn( _ => throw new LuaError( "CPULib.Validate: the editor validator is client code" ) );
		Sync();
		CPULib.RemoveInstructionHooks.Add( idx => RunHooks( "RemoveInstructionHooks", idx ) );
		CPULib.CreateInstructionHooks.Add( idx => RunHooks( "CreateInstructionHooks", idx ) );
	}

	static void RunHooks( string which, List<int> indexes )
	{
		Sync();
		var list = new LuaT();
		foreach ( var i in indexes ) list.Insert( (double)i );
		foreach ( var (_, hook) in ((LuaT)Table[which]!).IPairs() ) Lx.Call( hook, list );
	}

	/// <summary>CPULib.InstructionTable as Lua rows, index n = position n - 1 of the typed table.</summary>
	public static void Sync()
	{
		var it = new LuaT();
		for ( var i = 0; i < CPULib.InstructionTable.Count; i++ )
		{
			var e = CPULib.InstructionTable[i];
			if ( e == null ) continue;
			var row = Lx.Tbl(
				("Set", e.Set), ("Opcode", (double)e.Opcode), ("Mnemonic", e.Mnemonic), ("OperandCount", (double)e.OperandCount),
				("Operand1", e.Operand1), ("Operand2", e.Operand2), ("Reference", e.Reference),
				("WritesFirstOperand", e.WritesFirstOperand), ("Privileged", e.Privileged), ("Obsolete", e.Obsolete),
				("UnconditionalBranching", e.UnconditionalBranching), ("ConditionalBranching", e.ConditionalBranching),
				("Trigonometric", e.Trigonometric), ("Old", e.Old), ("BlockPrefix", e.BlockPrefix), ("PrivilegedRequester", e.PrivilegedRequester) );
			if ( e.MinimumVersion != null ) row["MinimumVersion"] = e.MinimumVersion.Value;
			if ( e.Extension != null ) row["Extension"] = e.Extension;
			it[(double)( i + 1 )] = row;
		}
		Table["InstructionTable"] = it;
	}
}
